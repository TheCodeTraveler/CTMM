using System.Collections.Immutable;
using System.Composition;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>
/// For a Shell setting that .NET MAUI ignores, offers to set it on the object that works, to limit the call to the platforms where it works, or to remove it.
/// For a call that makes .NET MAUI crash, offers to remove it, or the <c>NavigationPage</c> around a page.
/// It offers none where only the developer knows what was meant; the message then names the object that works.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(ShellCallCodeFixProvider)), Shared]
public sealed class ShellCallCodeFixProvider : CodeFixProvider
{
	public const string MoveCallEquivalenceKey = "MoveCall";
	public const string LimitCallEquivalenceKey = "LimitCall";
	public const string RemoveCallEquivalenceKey = "RemoveCall";
	public const string RemoveNavigationPageEquivalenceKey = "RemoveNavigationPage";

	const string settingPrefix = "Shell";

	public override ImmutableArray<string> FixableDiagnosticIds { get; } = [ShellCallAnalyzer.CrashDiagnosticId, ShellCallAnalyzer.IgnoredDiagnosticId];

	public override FixAllProvider GetFixAllProvider() => new ShellCallFixAllProvider();

	public override async Task RegisterCodeFixesAsync(CodeFixContext context)
	{
		foreach (var diagnostic in context.Diagnostics)
		{
			foreach (var fix in await FindFixesAsync(context.Document, diagnostic, context.CancellationToken).ConfigureAwait(false))
			{
				if (await ShellCallFix.ApplyAsync(context.Document.Project.Solution, fix.Changes, context.CancellationToken).ConfigureAwait(false) is Solution changedSolution)
				{
					context.RegisterCodeFix(CodeAction.Create(fix.Title, _ => Task.FromResult(changedSolution), fix.EquivalenceKey), diagnostic);
				}
			}
		}
	}

	internal static async Task<ImmutableArray<ShellCallFix>> FindFixesAsync(Document document, Diagnostic diagnostic, CancellationToken cancellationToken)
	{
		var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
		var semanticModel = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
		if (root is null || semanticModel is null || !MarkupSymbols.TryCreate(semanticModel.Compilation, out var symbols))
		{
			return [];
		}

		var reportedCode = root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true);
		if (reportedCode is ObjectCreationExpressionSyntax { Initializer: null, ArgumentList.Arguments: [ArgumentSyntax page], Parent: ArgumentSyntax } creation)
		{
			return symbols.FindControlsType("NavigationPage") is INamedTypeSymbol navigationPage && SymbolEqualityComparer.Default.Equals(semanticModel.GetTypeInfo(creation, cancellationToken).Type, navigationPage)
				? [new(CodeFixResources.RemoveNavigationPageTitle, RemoveNavigationPageEquivalenceKey, [(document.Id, new TextChange(creation.Span, page.ToString()))])]
				: [];
		}

		if (reportedCode is not SimpleNameSyntax { Parent.Parent: InvocationExpressionSyntax call } name
			|| semanticModel.GetSymbolInfo(call, cancellationToken).Symbol is not IMethodSymbol { ReducedFrom: not null, ReturnType: ITypeSymbol receiverType }
			|| !ShellSetting.TryFind(name.Identifier.ValueText, out var setting))
		{
			return [];
		}

		var fixes = ImmutableArray.CreateBuilder<ShellCallFix>();
		if (await FindMoveAsync(document, call, name, receiverType, setting, semanticModel, symbols, cancellationToken).ConfigureAwait(false) is ShellCallFix move)
		{
			fixes.Add(move);
		}

		if (diagnostic.Properties.TryGetValue(ShellCallAnalyzer.ConditionKey, out var condition) && condition is not null)
		{
			fixes.Add(new(Format(CodeFixResources.LimitCallTitle, name.Identifier.ValueText, condition), LimitCallEquivalenceKey, Limit(document.Id, call, name, receiverType, condition, semanticModel)));
		}
		// Even an ignored color or flyout size on a page or a Shell item changes a bar on iOS, so only the developer can say that it isn't needed
		else if (!(setting.NeedsElement && (symbols.DerivesFrom(receiverType, symbols.FindControlsType("Page")) || symbols.DerivesFrom(receiverType, symbols.FindControlsType("BaseShellItem"))))
			&& Remove(call) is TextChange removal)
		{
			fixes.Add(new(Format(CodeFixResources.RemoveShellCallTitle, name.Identifier.ValueText), RemoveCallEquivalenceKey, [(document.Id, removal)]));
		}

		return fixes.ToImmutable();
	}

	static string Format(string title, params object[] names) => string.Format(CultureInfo.InvariantCulture, title, names);

	static async Task<ShellCallFix?> FindMoveAsync(Document document, InvocationExpressionSyntax call, SimpleNameSyntax name, ITypeSymbol receiverType, ShellSetting setting, SemanticModel semanticModel, MarkupSymbols symbols, CancellationToken cancellationToken)
	{
		if (Remove(call) is not TextChange removal || symbols.FindControlsType("Shell") is not INamedTypeSymbol shell || symbols.FindControlsType("ShellContent") is not INamedTypeSymbol shellContent)
		{
			return null;
		}

		var chain = FluentChain.FromCall(call).Outermost;
		var placingCall = ShellPlacement.FindPlacingCall(chain, semanticModel, symbols);

		if (setting.WorksOnlyOnShell)
		{
			while (placingCall is not null && !symbols.DerivesFrom(GetReceiverType(placingCall), shell))
			{
				placingCall = ShellPlacement.FindPlacingCall(FluentChain.FromCall(placingCall).Outermost, semanticModel, symbols);
			}

			// Two items can have different values, and the Shell only one
			return placingCall is null || IsSetTwice(call.FirstAncestorOrSelf<MemberDeclarationSyntax>()!)
				? null
				: new(Format(CodeFixResources.MoveToShellTitle, FindNameOn(shell)), MoveCallEquivalenceKey, [(document.Id, removal), (document.Id, InsertBefore(placingCall, shell))]);
		}

		// The page's own ShellContent is the one place above a page that no other page shares
		if (!symbols.DerivesFrom(receiverType, symbols.ContentPage) || setting.FindPlatforms(shellContent, symbols) is not MauiPlatforms.All)
		{
			return null;
		}

		var title = Format(CodeFixResources.MoveToShellContentTitle, FindNameOn(shellContent));
		if (chain.Parent is CastExpressionSyntax { Parent: ParenthesizedExpressionSyntax convertedPage } cast)
		{
			var contentChain = FluentChain.FromRoot(cast);

			return SymbolEqualityComparer.Default.Equals(semanticModel.GetTypeInfo(cast, cancellationToken).Type, shellContent) && !IsSetTwice(contentChain.Outermost)
				? new(title, MoveCallEquivalenceKey, [(document.Id, removal), (document.Id, new TextChange(new TextSpan((contentChain.Calls.LastOrDefault() ?? (SyntaxNode)convertedPage).Span.End, 0), CallOn(shellContent)))])
				: null;
		}

		if (placingCall is not null && !symbols.DerivesFrom(GetReceiverType(placingCall), shellContent))
		{
			// .NET MAUI makes the same conversion when it adds the page. Fix All needs the brackets only once for a page with two calls, so they are changes of their own.
			return new(title, MoveCallEquivalenceKey,
			[
				(document.Id, new TextChange(new TextSpan(chain.SpanStart, 0), $"(({shellContent.ToMinimalDisplayString(semanticModel, chain.SpanStart)})")),
				(document.Id, removal),
				(document.Id, new TextChange(new TextSpan(chain.Span.End, 0), ")")),
				(document.Id, new TextChange(new TextSpan(chain.Span.End, 0), CallOn(shellContent)))
			]);
		}

		var placingDocument = document;
		if (placingCall is null && FluentChain.FromCall(call).Root is ThisExpressionSyntax
			&& chain.Parent is ExpressionStatementSyntax { Parent.Parent: ConstructorDeclarationSyntax } or ArrowExpressionClauseSyntax { Parent: ConstructorDeclarationSyntax }
			&& receiverType is INamedTypeSymbol { InstanceConstructors.Length: 1 })
		{
			(placingDocument, placingCall) = await FindContentTemplateAsync(document.Project, receiverType, cancellationToken).ConfigureAwait(false);
		}

		return placingCall is null || IsSetTwice(FluentChain.FromCall(placingCall).Outermost)
			? null
			: new(title, MoveCallEquivalenceKey, [(document.Id, removal), (placingDocument.Id, InsertBefore(placingCall, shellContent))]);

		ITypeSymbol? GetReceiverType(InvocationExpressionSyntax placing) => semanticModel.GetTypeInfo(((MemberAccessExpressionSyntax)placing.Expression).Expression, cancellationToken).Type;

		// The Shell has its own FlyoutWidth, which is the same setting as ShellFlyoutWidth
		string FindNameOn(INamedTypeSymbol type)
			=> name.Identifier.ValueText is string methodName && methodName.StartsWith(settingPrefix, StringComparison.Ordinal) && HasProperty(type, methodName.Substring(settingPrefix.Length)) ? methodName.Substring(settingPrefix.Length) : name.Identifier.ValueText;

		string CallOn(INamedTypeSymbol type) => $".{FindNameOn(type)}{call.ArgumentList}";

		TextChange InsertBefore(InvocationExpressionSyntax placing, INamedTypeSymbol type)
		{
			var access = (MemberAccessExpressionSyntax)placing.Expression;
			var trivia = access.Expression.GetTrailingTrivia().AddRange(access.OperatorToken.LeadingTrivia).ToString();

			// In a chain with one call per line, the new call gets a line too
			return new(new TextSpan(access.Expression.Span.End, 0), (string.IsNullOrWhiteSpace(trivia) ? trivia : string.Empty) + CallOn(type));
		}

		bool IsSetTwice(SyntaxNode code)
			=> code.DescendantNodesAndSelf().OfType<InvocationExpressionSyntax>().Any(other => other != call && other.Expression is MemberAccessExpressionSyntax { Name.Identifier.ValueText: string otherName }
				&& (string.Equals(otherName, name.Identifier.ValueText, StringComparison.Ordinal) || string.Equals(settingPrefix + otherName, name.Identifier.ValueText, StringComparison.Ordinal)));
	}

	static bool HasProperty(INamedTypeSymbol type, string name)
	{
		for (var current = type; current is not null; current = current.BaseType)
		{
			if (current.GetMembers(name).OfType<IPropertySymbol>().Any())
			{
				return true;
			}
		}

		return false;
	}

	/// <summary>Finds the one call in the project that shows a page from its constructor: <c>ContentTemplate&lt;LoginPage&gt;()</c>.</summary>
	static async Task<(Document Document, InvocationExpressionSyntax? Call)> FindContentTemplateAsync(Project project, ITypeSymbol page, CancellationToken cancellationToken)
	{
		var calls = new List<(Document Document, InvocationExpressionSyntax? Call)>();
		foreach (var document in project.Documents)
		{
			var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
			foreach (var name in root!.DescendantNodes().OfType<GenericNameSyntax>().Where(static name => name is { Identifier.ValueText: "ContentTemplate", TypeArgumentList.Arguments.Count: 1, Parent: MemberAccessExpressionSyntax { Parent: InvocationExpressionSyntax } }))
			{
				var semanticModel = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
				if (SymbolEqualityComparer.Default.Equals(semanticModel!.GetTypeInfo(name.TypeArgumentList.Arguments[0], cancellationToken).Type, page))
				{
					calls.Add((document, (InvocationExpressionSyntax)name.Parent!.Parent!));
				}
			}
		}

		return calls.Count is 1 ? calls[0] : (project.Documents.First(), null);
	}

	static ImmutableArray<(DocumentId, TextChange)> Limit(DocumentId documentId, InvocationExpressionSyntax call, SimpleNameSyntax name, ITypeSymbol receiverType, string condition, SemanticModel semanticModel)
	{
		if (semanticModel.LookupNamespacesAndTypes(call.SpanStart, name: nameof(OperatingSystem)).IsEmpty)
		{
			condition = condition.Replace(nameof(OperatingSystem), $"{nameof(System)}.{nameof(OperatingSystem)}");
		}

		if (FindStatement(call) is ExpressionStatementSyntax statement)
		{
			var text = call.SyntaxTree.GetText();
			var line = text.Lines.GetLineFromPosition(statement.SpanStart);
			var indentation = text.ToString(TextSpan.FromBounds(line.Start, statement.SpanStart));
			var isAloneOnItsLine = string.IsNullOrWhiteSpace(indentation) && statement.Span.End <= line.End;
			var lineBreak = isAloneOnItsLine ? text.ToString(TextSpan.FromBounds(line.End, line.EndIncludingLineBreak)) + indentation : " ";
			var innerIndentation = !isAloneOnItsLine ? string.Empty : indentation.StartsWith("\t", StringComparison.Ordinal) ? "\t" : "    ";

			return
			[
				(documentId, new TextChange(new TextSpan(statement.SpanStart, 0), $"if ({condition}){lineBreak}{{{lineBreak}{innerIndentation}")),
				(documentId, new TextChange(new TextSpan(statement.Span.End, 0), $"{lineBreak}}}"))
			];
		}

		// The value can use a variable of that name already
		var controlName = AsyncEventHandlerCodeFixProvider.GetUnusedName(char.ToLowerInvariant(receiverType.Name[0]) + receiverType.Name.Substring(1), call.ArgumentList);

		return
		[
			(documentId, new TextChange(new TextSpan(name.SpanStart, 0), $"Invoke({controlName} => {{ if ({condition}) {{ {controlName}.")),
			(documentId, new TextChange(new TextSpan(call.Span.End, 0), "; } })"))
		];
	}

	/// <returns><see langword="null"/> when an <c>#if</c>, or the comment of a whole statement, would go with the call.</returns>
	static TextChange? Remove(InvocationExpressionSyntax call)
	{
		if (FindStatement(call) is ExpressionStatementSyntax statement)
		{
			return statement.GetLeadingTrivia().AddRange(statement.GetTrailingTrivia()).All(IsSpace) && !statement.ContainsDirectives ? new TextChange(statement.FullSpan, string.Empty) : null;
		}

		if (call.Expression is not MemberAccessExpressionSyntax memberAccess)
		{
			return null;
		}

		// SyntaxTriviaList.AddRange would lose the positions
		SyntaxTrivia[] trivia = [.. memberAccess.Expression.GetTrailingTrivia(), .. memberAccess.OperatorToken.LeadingTrivia];
		// A value inside #if is for one platform, and it wouldn't be anywhere else
		if (trivia.LastOrDefault(static trivia => trivia.IsDirective).Kind() is not (SyntaxKind.None or SyntaxKind.EndIfDirectiveTrivia))
		{
			return null;
		}

		// A comment that stands before the call is about the call before it
		var start = trivia.All(IsSpace) ? memberAccess.Expression.Span.End : trivia.Last(static trivia => !IsSpace(trivia)).Span.End;

		return new TextChange(TextSpan.FromBounds(start, call.Span.End), string.Empty);
	}

	static bool IsSpace(SyntaxTrivia trivia) => trivia.IsKind(SyntaxKind.WhitespaceTrivia) || trivia.IsKind(SyntaxKind.EndOfLineTrivia);

	/// <summary>Finds the whole statement of a call such as <c>item.ShellFlyoutWidth(300);</c>. Without the call, nothing would be left of it.</summary>
	static ExpressionStatementSyntax? FindStatement(InvocationExpressionSyntax call)
		=> call is { Expression: MemberAccessExpressionSyntax { Expression: IdentifierNameSyntax or ThisExpressionSyntax }, Parent: ExpressionStatementSyntax { Parent: BlockSyntax } statement } ? statement : null;
}