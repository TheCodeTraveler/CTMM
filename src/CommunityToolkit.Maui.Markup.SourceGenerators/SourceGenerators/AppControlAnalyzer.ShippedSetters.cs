using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace CommunityToolkit.Maui.Markup.SourceGenerators;

sealed record ControlAnalysis(ImmutableArray<ControlContribution> Contributions, ImmutableArray<MarkupRegistrationModel> Registrations, ImmutableArray<MarkupDiagnosticModel> Diagnostics)
{
	public static ControlAnalysis Empty { get; } = new([], [], []);
}

// How the setters that ship in Markup meet the control's own properties: which to register, and which they can't set
sealed partial class AppControlAnalyzer
{
	const string invokeAlternative = ".Invoke(...)";

	ImmutableArray<MarkupRegistrationModel> GetRegistrations() =>
	[
		.. declarations.Values.SelectMany(static properties => properties)
			.Where(CanBeRegistered)
			.Select(static property => new MarkupRegistrationModel(MarkupPropertyRules.GetTypeName(property.ContainingType), property.Name))
	];

	// A property that hides a MAUI one stays unregistered, because Markup's setters already work for the MAUI property
	bool CanBeRegistered(IPropertySymbol property) =>
		RegisteredProperties.TryGet(property.Name, out var registeredProperty)
		&& HasType(property, registeredProperty)
		&& FindHiddenMauiMember(property.Name) is null
		&& MarkupPropertyRules.HasUsableSetter(property)
		&& MarkupPropertyRules.HasPublicBindableField(property)
		&& !MarkupPropertyRules.IsUnusableType(property.ContainingType)
		&& CanBeNamed(property.ContainingType, compilation);

	static bool HasType(IPropertySymbol property, RegisteredProperty registeredProperty) => MarkupPropertyRules.GetTypeName(property.Type) == registeredProperty.TypeName;

	ImmutableArray<MarkupDiagnosticModel> GetDiagnostics()
	{
		var diagnostics = ImmutableArray.CreateBuilder<MarkupDiagnosticModel>();

		foreach (var name in declarations.Keys.OrderBy(static name => name, StringComparer.Ordinal))
		{
			token.ThrowIfCancellationRequested();

			var diagnostic = FindHiddenMauiMember(name) is ISymbol hiddenMember
				? GetHiddenMemberDiagnostic(name, hiddenMember)
				: GetDoesNotSetDiagnostic(name);

			if (diagnostic is not null)
			{
				diagnostics.Add(diagnostic);
			}
		}

		return diagnostics.ToImmutable();
	}

	// Markup's method for the MAUI property sets the hidden property, and the control keeps its own value
	MarkupDiagnosticModel? GetHiddenMemberDiagnostic(string name, ISymbol hiddenMember)
	{
		if (hiddenMember is not IPropertySymbol hiddenProperty
			|| declarations[name].FirstOrDefault(static property => MarkupPropertyRules.CanBeSet(property) && MarkupPropertyRules.HasPublicBindableField(property)) is not IPropertySymbol property
			|| coverage.FindMethodForHiddenProperty(hiddenProperty, control) is not string methodName
			|| HasMethodOrEvent(methodName))
		{
			return null;
		}

		return new(MarkupDiagnosticIds.HiddenMemberSkipped, ImmutableArray.Create(property.ContainingType.Name, name, hiddenProperty.ContainingType.Name, methodName));
	}

	MarkupDiagnosticModel? GetDoesNotSetDiagnostic(string name)
	{
		var property = declarations[name][0];
		if (!MarkupPropertyRules.CanBeSet(property) || HasMethodOrEvent(name))
		{
			return null;
		}

		if (RegisteredProperties.TryGet(name, out var registeredProperty) && HasType(property, registeredProperty))
		{
			// A registered base declaration of the same type is the property that a declaration without a field wraps
			return !declarations[name].Any(CanBeRegistered)
				&& registeredProperty.SetterNames.FirstOrDefault(setterName => coverage.Applies(setterName, control) && !HasMethodOrEvent(setterName)) is string setterName
					? CreateDoesNotSetDiagnostic(setterName, property, invokeAlternative)
					: null;
		}

		if (!IsCovered(property))
		{
			return null;
		}

		var alternative = MarkupPropertyRules.HasPublicBindableField(property) ? $".Set({property.ContainingType.Name}.{name}Property, value)" : invokeAlternative;

		return CreateDoesNotSetDiagnostic(name, property, alternative);
	}

	static MarkupDiagnosticModel CreateDoesNotSetDiagnostic(string methodName, IPropertySymbol property, string alternative) =>
		new(MarkupDiagnosticIds.MarkupMethodDoesNotSetProperty, ImmutableArray.Create(methodName, property.ContainingType.Name, property.Name, alternative));
}
