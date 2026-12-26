using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>Text changes to one or more files of a solution</summary>
sealed class SourceChanges
{
	readonly Dictionary<SyntaxTree, List<TextChange>> changes = [];

	public void Add(SyntaxTree tree, TextSpan span, string newText)
	{
		if (!changes.TryGetValue(tree, out var treeChanges))
		{
			changes.Add(tree, treeChanges = []);
		}

		treeChanges.Add(new TextChange(span, newText));
	}

	/// <summary>Returns null when a file can't be changed, for example because it is generated.</summary>
	public async Task<Solution?> ApplyAsync(Solution solution, CancellationToken cancellationToken)
	{
		var changedSolution = solution;
		foreach (var file in changes)
		{
			if (solution.GetDocument(file.Key) is not Document document || document is SourceGeneratedDocument)
			{
				return null;
			}

			var text = await document.GetTextAsync(cancellationToken).ConfigureAwait(false);
			changedSolution = changedSolution.WithDocumentText(document.Id, text.WithChanges(file.Value.OrderBy(static change => change.Span.Start).ThenBy(static change => change.Span.Length)));
		}

		return changedSolution;
	}
}
