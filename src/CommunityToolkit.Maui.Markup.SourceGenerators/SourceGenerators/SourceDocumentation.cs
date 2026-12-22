using System.Xml;
using System.Xml.Linq;
using Microsoft.CodeAnalysis;

namespace CommunityToolkit.Maui.Markup.SourceGenerators;

// Read from the syntax, because the compiler only parses documentation comments when the app turns on GenerateDocumentationFile
static class SourceDocumentation
{
	/// <returns>The content of the property's summary on one line, or <see langword="null"/> when the app's source has none.</returns>
	public static string? GetSummary(IPropertySymbol property, CancellationToken token)
	{
		foreach (var reference in property.DeclaringSyntaxReferences)
		{
			var lines = reference.GetSyntax(token).GetLeadingTrivia().ToFullString()
				.Split('\n')
				.Select(static line => line.Trim())
				.Where(static line => line.StartsWith("///", StringComparison.Ordinal) && !line.StartsWith("////", StringComparison.Ordinal))
				.Select(static line => line.Substring(3));

			if (ParseSummary(string.Join("\n", lines)) is string summary)
			{
				return summary;
			}
		}

		return null;
	}

	static string? ParseSummary(string documentation)
	{
		try
		{
			var summary = XElement.Parse($"<documentation>{documentation}</documentation>", LoadOptions.PreserveWhitespace).Element("summary");
			if (summary is null)
			{
				return null;
			}

			var content = string.Concat(summary.Nodes().Select(static node => node.ToString(SaveOptions.DisableFormatting)));

			return string.Join(" ", content.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
		}
		catch (XmlException)
		{
			// The template summary is used instead
			return null;
		}
	}
}
