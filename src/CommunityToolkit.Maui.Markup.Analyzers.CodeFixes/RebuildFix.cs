using CommunityToolkit.Maui.Markup.SourceGenerators;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>The change that gets a class with <c>[RebuildOnHotReload]</c> past the reason why it isn't rebuilt</summary>
sealed record RebuildFix(string Title, string EquivalenceKey, Solution ChangedSolution)
{
	public static async Task<RebuildFix?> TryCreateAsync(Project project, string classId, CancellationToken cancellationToken)
	{
		if (await project.GetCompilationAsync(cancellationToken).ConfigureAwait(false) is not Compilation compilation
			|| DocumentationCommentId.GetFirstSymbolForDeclarationId(classId, compilation) is not INamedTypeSymbol type
			|| RebuildAnalysis.Analyze(type, compilation, cancellationToken).Failure is not RebuildFailure failure)
		{
			return null;
		}

		var changes = new SourceChanges();
		var (title, equivalenceKey) = failure.Reason switch
		{
			RebuildFailureReason.NotPartial when TryAddPartial(type, changes, cancellationToken) => (CodeFixResources.AddPartialTitle, RebuildOnHotReloadCodeFixProvider.AddPartialEquivalenceKey),
			RebuildFailureReason.FileLocalClass when TryRemoveFile(type, changes, cancellationToken) => (CodeFixResources.RemoveFileTitle, RebuildOnHotReloadCodeFixProvider.RemoveFileEquivalenceKey),
			RebuildFailureReason.ConstructorParameter when ConstructorRewrite.TryKeepParameters(compilation, failure, changes, cancellationToken) => (CodeFixResources.KeepParameterInFieldTitle, RebuildOnHotReloadCodeFixProvider.KeepParameterEquivalenceKey),
			RebuildFailureReason.SetBindingWithLambda when ConstructorRewrite.TryMoveIntoMethod(compilation, failure, changes, cancellationToken) => (CodeFixResources.MoveContentIntoMethodTitle, RebuildOnHotReloadCodeFixProvider.MoveIntoMethodEquivalenceKey),
			RebuildFailureReason.GetOnlyPropertyAssigned when TryAddPrivateSetter(type, failure.MessageArguments[1], changes, cancellationToken) => (CodeFixResources.AddPrivateSetterTitle, RebuildOnHotReloadCodeFixProvider.AddPrivateSetterEquivalenceKey),
			_ => ("", "")
		};

		if (title.Length is 0 || await changes.ApplyAsync(project.Solution, cancellationToken).ConfigureAwait(false) is not Solution changedSolution)
		{
			return null;
		}

		if (changedSolution.GetProject(project.Id) is not Project changedProject
			|| await changedProject.GetCompilationAsync(cancellationToken).ConfigureAwait(false) is not Compilation changedCompilation
			|| DocumentationCommentId.GetFirstSymbolForDeclarationId(classId, changedCompilation) is not INamedTypeSymbol changedType
			|| await HasNewErrorsAsync(project.Solution, changedSolution, cancellationToken).ConfigureAwait(false))
		{
			return null;
		}

		var result = RebuildAnalysis.Analyze(changedType, changedCompilation, cancellationToken);
		var isFixed = failure.Reason is RebuildFailureReason.SetBindingWithLambda
			? result.Copy is not null
			: result.Failure?.Reason != failure.Reason;

		return isFixed ? new(title, equivalenceKey, changedSolution) : null;
	}

	static async Task<bool> HasNewErrorsAsync(Solution solution, Solution changedSolution, CancellationToken cancellationToken)
	{
		foreach (var documentId in changedSolution.GetChanges(solution).GetProjectChanges().SelectMany(static changes => changes.GetChangedDocuments()))
		{
			var errorCount = await CountErrorsAsync(solution, documentId, cancellationToken).ConfigureAwait(false);
			if (await CountErrorsAsync(changedSolution, documentId, cancellationToken).ConfigureAwait(false) > errorCount)
			{
				return true;
			}
		}

		return false;

		static async Task<int> CountErrorsAsync(Solution solution, DocumentId documentId, CancellationToken cancellationToken) =>
			solution.GetDocument(documentId) is Document document && await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false) is SemanticModel model
				? model.GetDiagnostics(cancellationToken: cancellationToken).Count(static diagnostic => diagnostic.Severity is DiagnosticSeverity.Error)
				: 0;
	}

	static IEnumerable<TypeDeclarationSyntax> GetDeclarations(INamedTypeSymbol type, CancellationToken cancellationToken)
	{
		for (var current = type; current is not null; current = current.ContainingType)
		{
			foreach (var reference in current.DeclaringSyntaxReferences)
			{
				if (reference.GetSyntax(cancellationToken) is TypeDeclarationSyntax declaration)
				{
					yield return declaration;
				}
			}
		}
	}

	static bool TryAddPartial(INamedTypeSymbol type, SourceChanges changes, CancellationToken cancellationToken)
	{
		foreach (var declaration in GetDeclarations(type, cancellationToken).Where(static declaration => !declaration.Modifiers.Any(SyntaxKind.PartialKeyword)))
		{
			changes.Add(declaration.SyntaxTree, new TextSpan(declaration.Keyword.SpanStart, 0), "partial ");
		}

		return true;
	}

	static bool TryRemoveFile(INamedTypeSymbol type, SourceChanges changes, CancellationToken cancellationToken)
	{
		for (var current = type; current is not null; current = current.ContainingType)
		{
			// Without file, two types of one name would be one type or wouldn't compile
			if (current.IsFileLocal && current.ContainingNamespace.GetTypeMembers(current.Name, current.Arity).Length > 1)
			{
				return false;
			}
		}

		foreach (var declaration in GetDeclarations(type, cancellationToken))
		{
			foreach (var modifier in declaration.Modifiers.Where(static modifier => modifier.IsKind(SyntaxKind.FileKeyword)))
			{
				changes.Add(declaration.SyntaxTree, TextSpan.FromBounds(modifier.SpanStart, modifier.GetNextToken().SpanStart), "");
			}
		}

		return true;
	}

	static bool TryAddPrivateSetter(INamedTypeSymbol type, string propertyName, SourceChanges changes, CancellationToken cancellationToken)
	{
		if (type.GetMembers(propertyName).FirstOrDefault()?.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax(cancellationToken)
			is not PropertyDeclarationSyntax { AccessorList.Accessors: [AccessorDeclarationSyntax { Body: null, ExpressionBody: null } getter] } property)
		{
			return false;
		}

		// C# refuses a private accessor on a property that is private already
		var setter = type.GetMembers(propertyName)[0].DeclaredAccessibility is Accessibility.Private ? " set;" : " private set;";
		changes.Add(property.SyntaxTree, new TextSpan(getter.Span.End, 0), setter);
		return true;
	}
}
