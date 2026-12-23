using System.Collections.Immutable;
using System.Composition;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>
/// Fixes MCTM008 and MCTM010: pass a setter that the calling code can use, remove a setter that can't write anything, or only read with BindingMode.OneWay.
/// A fix is offered only when the changed call compiles without new warnings and the analyzer no longer reports the binding.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(TypedBindingWriteBackCodeFixProvider)), Shared]
public sealed class TypedBindingWriteBackCodeFixProvider : CodeFixProvider
{
	public const string PassSetterEquivalenceKey = "PassSetter";
	public const string RemoveSetterEquivalenceKey = "RemoveSetter";
	public const string UseOneWayEquivalenceKey = "UseOneWay";

	public override ImmutableArray<string> FixableDiagnosticIds { get; } = [TypedBindingWriteBackAnalyzer.ItemItselfDiagnosticId, TypedBindingWriteBackAnalyzer.WriteBackDiagnosticId];

	public override FixAllProvider GetFixAllProvider() => FixAllProvider.Create(static async (context, document, diagnostics) =>
	{
		var equivalenceKey = context.CodeActionEquivalenceKey;
		return equivalenceKey is null
			? document
			: await FixAsync(document, diagnostics, equivalenceKey, context.CancellationToken).ConfigureAwait(false) ?? document;
	});

	public override async Task RegisterCodeFixesAsync(CodeFixContext context)
	{
		var cancellationToken = context.CancellationToken;

		foreach (var diagnostic in context.Diagnostics)
		{
			// The order is the order in the editor's menu: the fixes that keep writing back come first.
			foreach (var equivalenceKey in new[] { PassSetterEquivalenceKey, RemoveSetterEquivalenceKey, UseOneWayEquivalenceKey })
			{
				var fixedDocument = await FixAsync(context.Document, [diagnostic], equivalenceKey, cancellationToken).ConfigureAwait(false);
				if (fixedDocument is null)
				{
					continue;
				}

				var title = await GetTitleAsync(context.Document, diagnostic, equivalenceKey, cancellationToken).ConfigureAwait(false);
				context.RegisterCodeFix(CodeAction.Create(title, _ => Task.FromResult(fixedDocument), equivalenceKey), diagnostic);
			}
		}
	}

	static async Task<string> GetTitleAsync(Document document, Diagnostic diagnostic, string equivalenceKey, CancellationToken cancellationToken)
	{
		var (_, binding) = (await FindBindingsAsync(document, [diagnostic], cancellationToken).ConfigureAwait(false))[0];

		var (format, first, second) = equivalenceKey switch
		{
			PassSetterEquivalenceKey => (CodeFixResources.PassSetterTitle, binding.SetterParameterName, string.Empty),
			RemoveSetterEquivalenceKey when binding.WritesBack => (CodeFixResources.RemoveSetterAndUseOneWayTitle, binding.SetterParameterName, binding.ModeParameterName),
			RemoveSetterEquivalenceKey => (CodeFixResources.RemoveSetterTitle, binding.SetterParameterName, string.Empty),
			_ when binding.DoesControlKeepEditedValue => (CodeFixResources.UseOneWayKeepsEditedValueTitle, binding.ModeParameterName, string.Empty),
			_ => (CodeFixResources.UseOneWayTitle, binding.ModeParameterName, string.Empty)
		};

		return string.Format(CultureInfo.InvariantCulture, format, first, second);
	}

	static async Task<IReadOnlyList<(InvocationExpressionSyntax Invocation, UnwritableBinding Binding)>> FindBindingsAsync(Document document, IReadOnlyList<Diagnostic> diagnostics, CancellationToken cancellationToken)
	{
		var found = new List<(InvocationExpressionSyntax, UnwritableBinding)>();
		var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
		var semanticModel = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
		if (root is null || semanticModel is null || !MarkupSymbols.TryCreate(semanticModel.Compilation, out var symbols))
		{
			return found;
		}

		var registrations = new AppDefaultPropertyRegistrations(semanticModel.Compilation);
		var generatorInput = new TypedBindGeneratorInput(semanticModel.Compilation);

		foreach (var diagnostic in diagnostics)
		{
			if (diagnostic.Properties.TryGetValue(TypedBindingWriteBackAnalyzer.GetterParameterNameProperty, out var getterName)
				&& root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true).Ancestors().OfType<InvocationExpressionSyntax>().FirstOrDefault() is InvocationExpressionSyntax invocation
				&& TypedBindingWriteBack.Find(invocation, semanticModel, symbols, registrations, generatorInput, cancellationToken).FirstOrDefault(binding => string.Equals(binding.GetterParameterName, getterName, StringComparison.Ordinal)) is UnwritableBinding unwritable)
			{
				found.Add((invocation, unwritable));
			}
		}

		return found;
	}

	/// <summary>Applies one kind of fix to every binding it can fix. Returns null when it changes nothing.</summary>
	static async Task<Document?> FixAsync(Document document, IReadOnlyList<Diagnostic> diagnostics, string equivalenceKey, CancellationToken cancellationToken)
	{
		var bindings = await FindBindingsAsync(document, diagnostics, cancellationToken).ConfigureAwait(false);
		var semanticModel = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
		var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
		if (semanticModel is null || root is null)
		{
			return null;
		}

		var changes = new Dictionary<ArgumentListSyntax, ArgumentListSyntax>();

		foreach (var call in bindings.GroupBy(static found => found.Invocation, static found => found.Binding))
		{
			var invocation = call.Key;
			var method = (IMethodSymbol)semanticModel.GetSymbolInfo(invocation, cancellationToken).Symbol!;

			// An untyped getter can depend on the removed setter for its type, so the second attempt names it.
			foreach (var doesTypeGetter in new[] { false, true })
			{
				var argumentList = invocation.ArgumentList;
				var getterNames = new List<string>();

				foreach (var binding in call)
				{
					if (ChangeArguments(argumentList, method, binding, equivalenceKey, doesTypeGetter, semanticModel, invocation.SpanStart) is ArgumentListSyntax changed)
					{
						argumentList = changed;
						getterNames.Add(binding.GetterParameterName);
					}
				}

				if (getterNames.Count > 0 && await IsFixedAsync(document, root, invocation, argumentList, getterNames, cancellationToken).ConfigureAwait(false))
				{
					changes[invocation.ArgumentList] = argumentList;
					break;
				}
			}
		}

		return changes.Count is 0
			? null
			: document.WithSyntaxRoot(root.ReplaceNodes(changes.Keys, (original, _) => changes[original]));
	}

	static ArgumentListSyntax? ChangeArguments(ArgumentListSyntax argumentList, IMethodSymbol method, UnwritableBinding binding, string equivalenceKey, bool doesTypeGetter, SemanticModel semanticModel, int position)
	{
		ArgumentSyntax? Find(string parameterName) => TypedBindingCall.FindArgument(argumentList, method, parameterName);

		ArgumentListSyntax UseOneWay(ArgumentListSyntax list)
		{
			var modeType = method.Parameters.First(parameter => string.Equals(parameter.Name, binding.ModeParameterName, StringComparison.Ordinal)).Type;
			var oneWay = SyntaxFactory.ParseExpression($"{modeType.ToMinimalDisplayString(semanticModel, position)}.OneWay");

			return TypedBindingCall.FindArgument(list, method, binding.ModeParameterName) is ArgumentSyntax mode
				? ArgumentListEditor.Replace(list, mode, oneWay)
				: ArgumentListEditor.Insert(list, null, binding.ModeParameterName, oneWay);
		}

		switch (equivalenceKey)
		{
			case PassSetterEquivalenceKey when binding.PassSetterLambda is string lambda:
				var setter = SyntaxFactory.ParseExpression(lambda);
				return Find(binding.SetterParameterName) is ArgumentSyntax existing
					? ArgumentListEditor.Replace(argumentList, existing, setter)
					: ArgumentListEditor.Insert(argumentList, FindArgumentBeforeSetter(argumentList, Find(binding.GetterParameterName)!), binding.SetterParameterName, setter);

			case RemoveSetterEquivalenceKey when binding.Problem is WriteBackProblem.ItemItselfWithSetter:
				var changed = ArgumentListEditor.Remove(argumentList, Find(binding.SetterParameterName)!);
				if (binding.SetterParameterName is "setter" && TypedBindingCall.FindArgument(changed, method, "convertBack") is ArgumentSyntax convertBack
					&& !TypedBindingCall.IsNullOrDefaultLiteral(convertBack.Expression))
				{
					changed = ArgumentListEditor.Remove(changed, convertBack);
				}

				if (binding.WritesBack)
				{
					changed = UseOneWay(changed);
				}

				return doesTypeGetter ? TypeGetterParameter(changed, method, binding.GetterParameterName, semanticModel, position) : changed;

			case UseOneWayEquivalenceKey when binding.Problem is not WriteBackProblem.ItemItselfWithSetter && binding.CanUseOneWay:
				return UseOneWay(argumentList);

			default:
				return null;
		}
	}

	// A named argument can't stand before a positional one, such as the handlers.
	static ArgumentSyntax FindArgumentBeforeSetter(ArgumentListSyntax argumentList, ArgumentSyntax getter)
	{
		var lastPositional = argumentList.Arguments.LastOrDefault(static argument => argument.NameColon is null);

		return lastPositional is not null && argumentList.Arguments.IndexOf(lastPositional) > argumentList.Arguments.IndexOf(getter)
			? lastPositional
			: getter;
	}

	static ArgumentListSyntax? TypeGetterParameter(ArgumentListSyntax argumentList, IMethodSymbol method, string getterName, SemanticModel semanticModel, int position)
	{
		var getterType = (INamedTypeSymbol)method.Parameters.First(parameter => string.Equals(parameter.Name, getterName, StringComparison.Ordinal)).Type;
		if (getterType.TypeArguments is not [INamedTypeSymbol { TypeArguments: [ITypeSymbol itemType, ..] }]
			|| TypedBindingCall.FindArgument(argumentList, method, getterName) is not { Expression: LambdaExpressionSyntax lambda } getter)
		{
			return null;
		}

		var parameter = lambda switch
		{
			SimpleLambdaExpressionSyntax simple => simple.Parameter,
			ParenthesizedLambdaExpressionSyntax { ParameterList.Parameters: [{ Type: null } only] } => only,
			_ => null
		};

		if (parameter is null || lambda.ExpressionBody is not ExpressionSyntax body)
		{
			return null;
		}

		var typeName = itemType.ToMinimalDisplayString(semanticModel, position);
		var typed = SyntaxFactory.ParenthesizedLambdaExpression(
				SyntaxFactory.ParameterList(SyntaxFactory.SingletonSeparatedList(parameter.WithoutTrivia().WithType(SyntaxFactory.ParseTypeName(typeName).WithTrailingTrivia(SyntaxFactory.Space))))
					.WithTrailingTrivia(SyntaxFactory.Space),
				body)
			.WithModifiers(lambda.Modifiers)
			.WithArrowToken(lambda.ArrowToken)
			.WithTriviaFrom(lambda);

		return ArgumentListEditor.Replace(argumentList, getter, typed);
	}

	static async Task<bool> IsFixedAsync(Document document, SyntaxNode root, InvocationExpressionSyntax invocation, ArgumentListSyntax argumentList, IReadOnlyList<string> getterNames, CancellationToken cancellationToken)
	{
		var annotation = new SyntaxAnnotation();
		var changedDocument = document.WithSyntaxRoot(root.ReplaceNode(invocation, invocation.WithArgumentList(argumentList).WithAdditionalAnnotations(annotation)));
		var semanticModel = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
		var changedSemanticModel = await changedDocument.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
		var changedRoot = await changedDocument.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);

		if (semanticModel is null
			|| changedSemanticModel is null
			|| changedRoot?.GetAnnotatedNodes(annotation).FirstOrDefault() is not InvocationExpressionSyntax changedInvocation
			|| !MarkupSymbols.TryCreate(changedSemanticModel.Compilation, out var symbols)
			|| changedSemanticModel.GetSymbolInfo(changedInvocation, cancellationToken).Symbol is null)
		{
			return false;
		}

		var problems = CountProblems(semanticModel, invocation);
		if (CountProblems(changedSemanticModel, changedInvocation).Any(problem => !problems.TryGetValue(problem.Key, out var count) || problem.Value > count))
		{
			return false;
		}

		return !TypedBindingWriteBack.Find(changedInvocation, changedSemanticModel, symbols, new AppDefaultPropertyRegistrations(changedSemanticModel.Compilation), new TypedBindGeneratorInput(changedSemanticModel.Compilation), cancellationToken)
			.Any(binding => getterNames.Contains(binding.GetterParameterName));

		Dictionary<string, int> CountProblems(SemanticModel model, SyntaxNode node)
			=> model.GetDiagnostics(node.Span, cancellationToken)
				.Where(static diagnostic => diagnostic.Severity >= DiagnosticSeverity.Warning)
				.GroupBy(static diagnostic => diagnostic.Id, StringComparer.Ordinal)
				.ToDictionary(static group => group.Key, static group => group.Count(), StringComparer.Ordinal);
	}
}