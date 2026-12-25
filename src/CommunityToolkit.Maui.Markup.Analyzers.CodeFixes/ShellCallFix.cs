using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>One fix of an MCTM019 or MCTM020 diagnostic.</summary>
/// <param name="Changes">The exact changes of the text. Fix All needs them from every platform's project before it changes a file.</param>
sealed record ShellCallFix(string Title, string EquivalenceKey, ImmutableArray<(DocumentId DocumentId, TextChange Change)> Changes)
{
	/// <returns><see langword="null"/> when the changed code wouldn't compile, for example because a moved value uses something that only its own class has.</returns>
	public static async Task<Solution?> ApplyAsync(Solution solution, IEnumerable<(DocumentId DocumentId, TextChange Change)> changes, CancellationToken cancellationToken)
	{
		var changedSolution = solution;
		// In an app for several platforms, each file is in one project per platform, and the changed file has to compile in all of them
		var changedDocuments = changes
			.SelectMany(change => solution.GetDocument(change.DocumentId)!.GetLinkedDocumentIds().Add(change.DocumentId).Select(documentId => (DocumentId: documentId, change.Change)))
			.Distinct()
			.ToLookup(static change => change.DocumentId, static change => change.Change);
		foreach (var documentChanges in changedDocuments)
		{
			var text = await solution.GetDocument(documentChanges.Key)!.GetTextAsync(cancellationToken).ConfigureAwait(false);
			changedSolution = changedSolution.WithDocumentText(documentChanges.Key, text.WithChanges(documentChanges.OrderBy(static change => change.Span.Start)));
		}

		foreach (var documentId in changedDocuments.Select(static documentChanges => documentChanges.Key))
		{
			if (await CountErrorsAsync(changedSolution, documentId).ConfigureAwait(false) > await CountErrorsAsync(solution, documentId).ConfigureAwait(false))
			{
				return null;
			}
		}

		return changedSolution;

		async Task<int> CountErrorsAsync(Solution state, DocumentId documentId)
			=> (await state.GetDocument(documentId)!.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false))!.GetDiagnostics(cancellationToken: cancellationToken).Count(static diagnostic => diagnostic.Severity is DiagnosticSeverity.Error);
	}
}