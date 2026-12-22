using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace CommunityToolkit.Maui.Markup.SourceGenerators;

// App mode: internal Markup methods in the app for every control that [GenerateMarkupExtensions] names
[Generator(LanguageNames.CSharp)]
class GenerateMarkupExtensionsGenerator : IIncrementalGenerator
{
	const string attributeName = "CommunityToolkit.Maui.Markup.GenerateMarkupExtensionsAttribute";

	// Leaves room for ".g.cs" within the file name limit of every file system
	const int maximumFileNameLength = 200;

	public void Initialize(IncrementalGeneratorInitializationContext context)
	{
		var controls = context.SyntaxProvider.ForAttributeWithMetadataName(attributeName, IsTarget, AnalyzeControls)
			.WithTrackingName("Controls");

		var classes = controls.Collect()
			.SelectMany(static (contributions, _) => Merge(contributions))
			.WithTrackingName("Classes");

		context.RegisterSourceOutput(classes, static (output, model) =>
			output.AddSource(GetHintName(model.ClassName), SourceText.From(MarkupEmitter.EmitClass(model, shouldDisableWarnings: true), Encoding.UTF8)));
	}

	// A class, or the file that holds [assembly: GenerateMarkupExtensions(...)]
	static bool IsTarget(SyntaxNode node, CancellationToken token) => node is TypeDeclarationSyntax or CompilationUnitSyntax;

	static EquatableArray<ControlContribution> AnalyzeControls(GeneratorAttributeSyntaxContext context, CancellationToken token)
	{
		var compilation = context.SemanticModel.Compilation;
		var contributions = ImmutableArray.CreateBuilder<ControlContribution>();
		MarkupCoverage? coverage = null;

		foreach (var attribute in context.Attributes)
		{
			var control = attribute.ConstructorArguments is [var argument] ? argument.Value as INamedTypeSymbol : context.TargetSymbol as INamedTypeSymbol;
			if (control is null || attribute.AttributeClass is null)
			{
				continue;
			}

			coverage ??= new MarkupCoverage(attribute.AttributeClass.ContainingNamespace, compilation);
			contributions.AddRange(AppControlAnalyzer.GetContributions(control, compilation, coverage, token));
		}

		return contributions.ToImmutable();
	}

	static ImmutableArray<MarkupClassModel> Merge(ImmutableArray<EquatableArray<ControlContribution>> contributions)
	{
		var classes = ImmutableArray.CreateBuilder<MarkupClassModel>();
		var classNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

		// Ordinal order, so that the output doesn't depend on the order of the files
		var contributionsByType = contributions.SelectMany(static item => item.AsImmutableArray())
			.GroupBy(static contribution => contribution.DeclaringTypeName, StringComparer.Ordinal)
			.OrderBy(static group => group.Key, StringComparer.Ordinal);

		foreach (var group in contributionsByType)
		{
			var setters = group.SelectMany(static contribution => contribution.Members.AsImmutableArray())
				.GroupBy(static member => (member.Setter.MethodName, ValueCount: member.Setter.Values.AsImmutableArray().Length))
				.Where(static overload => !overload.Any(static member => member.IsBlocked))
				.OrderBy(static overload => overload.Key.MethodName, StringComparer.Ordinal)
				.ThenBy(static overload => overload.Key.ValueCount)
				.Select(static overload => overload.First().Setter with { HidingTypes = MergeHidingTypes(overload) })
				.ToImmutableArray();

			if (setters.IsEmpty)
			{
				continue;
			}

			var contribution = group.First();
			classes.Add(new(GetUniqueName(contribution.ClassName, classNames), "internal", contribution.DeclaringTypeName, contribution.CrefTypeName, NeedsClassDocumentation: true, setters));
		}

		return classes.ToImmutable();
	}

	static ImmutableArray<HidingTypeModel> MergeHidingTypes(IEnumerable<MarkupMemberModel> members) =>
	[
		.. members.SelectMany(static member => member.Setter.HidingTypes.AsImmutableArray())
			.Distinct()
			.OrderByDescending(static hidingType => hidingType.InheritanceDepth)
			.ThenBy(static hidingType => hidingType.TypeName, StringComparer.Ordinal)
	];

	// File names that differ only by case would stop the generator
	static string GetUniqueName(string className, HashSet<string> classNames)
	{
		var uniqueName = className;
		for (var suffix = 2; !classNames.Add(uniqueName); suffix++)
		{
			uniqueName = className + "_" + suffix.ToString(CultureInfo.InvariantCulture);
		}

		return uniqueName;
	}

	// The class name of a generic type with long type arguments can be longer than a file name may be
	static string GetHintName(string className)
	{
		if (className.Length <= maximumFileNameLength)
		{
			return className + ".g.cs";
		}

		// FNV-1a, because string.GetHashCode differs between processes
		var hash = className.Aggregate(2166136261u, static (value, character) => unchecked((value ^ character) * 16777619u));

		return className.Substring(0, maximumFileNameLength) + "_" + hash.ToString("x8", CultureInfo.InvariantCulture) + ".g.cs";
	}
}
