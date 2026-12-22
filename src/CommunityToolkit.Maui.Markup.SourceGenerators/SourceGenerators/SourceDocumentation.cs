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

			if (ParseSummary(string.Join("\n", lines), property.ContainingType) is string summary)
			{
				return summary;
			}
		}

		return null;
	}

	static string? ParseSummary(string documentation, INamedTypeSymbol containingType)
	{
		try
		{
			var summary = XElement.Parse($"<documentation>{documentation}</documentation>", LoadOptions.PreserveWhitespace).Element("summary");
			if (summary is null)
			{
				return null;
			}

			QualifyMemberReferences(summary, containingType);

			return DocumentationText.GetContent(summary);
		}
		catch (XmlException)
		{
			// The template summary is used instead
			return null;
		}
	}

	// As written, a cref to a member of the control would bind to the generated method of the same name
	static void QualifyMemberReferences(XElement summary, INamedTypeSymbol containingType)
	{
		foreach (var cref in summary.Descendants().Attributes("cref"))
		{
			var memberName = cref.Value.Split('(', '{', '<')[0];

			if (FindDeclaringType(containingType, memberName) is INamedTypeSymbol declaringType)
			{
				cref.Value = $"{MarkupPropertyRules.GetCref(declaringType)}.{cref.Value}";
			}
		}
	}

	static INamedTypeSymbol? FindDeclaringType(INamedTypeSymbol type, string memberName)
	{
		for (var declaringType = type; declaringType is not null; declaringType = declaringType.BaseType)
		{
			if (!declaringType.GetMembers(memberName).IsEmpty)
			{
				return declaringType;
			}
		}

		return null;
	}
}