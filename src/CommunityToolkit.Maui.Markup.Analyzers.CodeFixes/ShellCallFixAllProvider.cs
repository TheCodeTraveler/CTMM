using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.Text;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>Makes the changes of all MCTM019 and MCTM020 fixes of one kind at once. The batch fixer merges file by file: of a value that moves from a page to the Shell's file, it can keep the removal and lose the new call.</summary>
sealed class ShellCallFixAllProvider : FixAllProvider
{
	public override Task<CodeAction?> GetFixAsync(FixAllContext fixAllContext)
		=> Task.FromResult<CodeAction?>(CodeAction.Create(CodeFixResources.FixAllShellCallsTitle, cancellationToken => FixAsync(fixAllContext, cancellationToken), fixAllContext.CodeActionEquivalenceKey));

	static async Task<Solution> FixAsync(FixAllContext context, CancellationToken cancellationToken)
	{
		var solution = context.Solution;
		var documents = context switch
		{
			{ Scope: FixAllScope.Document, Document: Document document } => [document],
			{ Scope: FixAllScope.Project } => context.Project.Documents,
			_ => solution.Projects.SelectMany(static project => project.Documents)
		};

		// In an app for several platforms, each file is in one project per platform, and each project reports only its own platform's calls.
		// Roslyn writes conflict markers when their texts differ, so every project gets the changes of all of them.
		var reports = new List<(Document Document, Diagnostic Diagnostic)>();
		foreach (var document in documents.SelectMany(document => FindLinkedDocuments(document.Id)).Distinct().Select(documentId => solution.GetDocument(documentId)!))
		{
			reports.AddRange((await context.GetDocumentDiagnosticsAsync(document).ConfigureAwait(false)).Select(diagnostic => (document, diagnostic)));
		}

		var changes = new List<(DocumentId DocumentId, TextChange Change)>();
		foreach (var (document, diagnostic) in reports.OrderBy(static report => report.Diagnostic.Location.SourceSpan.Start))
		{
			var fixes = await ShellCallCodeFixProvider.FindFixesAsync(document, diagnostic, cancellationToken).ConfigureAwait(false);
			if (fixes.FirstOrDefault(fix => string.Equals(fix.EquivalenceKey, context.CodeActionEquivalenceKey, StringComparison.Ordinal)) is ShellCallFix fix
				&& await ShellCallFix.ApplyAsync(solution, fix.Changes, cancellationToken).ConfigureAwait(false) is not null)
			{
				changes.AddRange(fix.Changes.SelectMany(change => FindLinkedDocuments(change.DocumentId).Select(documentId => (documentId, change.Change))));
			}
		}

		return await ShellCallFix.ApplyAsync(solution, changes.Distinct(), cancellationToken).ConfigureAwait(false) ?? solution;

		IEnumerable<DocumentId> FindLinkedDocuments(DocumentId documentId) => solution.GetDocument(documentId)!.GetLinkedDocumentIds().Add(documentId);
	}
}