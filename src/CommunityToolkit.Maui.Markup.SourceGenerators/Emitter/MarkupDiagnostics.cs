using Microsoft.CodeAnalysis;

namespace CommunityToolkit.Maui.Markup.SourceGenerators;

static class MarkupDiagnostics
{
	const string category = "CommunityToolkit.Maui.Markup";

	public static readonly DiagnosticDescriptor MarkupMethodDoesNotSetProperty = new(
		MarkupDiagnosticIds.MarkupMethodDoesNotSetProperty,
		"Markup's method doesn't set this property",
		"Markup's {0}() doesn't set '{1}.{2}'. Set the property directly or use {3}.",
		category,
		DiagnosticSeverity.Warning,
		isEnabledByDefault: true);

	public static readonly DiagnosticDescriptor HiddenMemberSkipped = new(
		MarkupDiagnosticIds.HiddenMemberSkipped,
		"No method was generated for a hidden member",
		"No method was generated for '{0}.{1}', because it hides '{2}.{1}' and Markup's {3}() sets the hidden property. Use .Set({0}.{1}Property, value).",
		category,
		DiagnosticSeverity.Info,
		isEnabledByDefault: true);
}
