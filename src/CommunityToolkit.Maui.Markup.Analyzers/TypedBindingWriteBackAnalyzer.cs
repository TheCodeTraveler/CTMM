using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>Reports a typed binding that is asked to write back and can't.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class TypedBindingWriteBackAnalyzer : DiagnosticAnalyzer
{
	public const string ItemItselfDiagnosticId = "MCTM008";
	public const string WriteBackDiagnosticId = "MCTM010";
	public const string GetterParameterNameProperty = "GetterParameterName";

	const string category = "Usage";
	const string helpLinkUri = "https://learn.microsoft.com/dotnet/communitytoolkit/maui/markup/diagnostics#";

	static readonly DiagnosticDescriptor itemItselfSetterRule = CreateRule(ItemItselfDiagnosticId, nameof(Resources.ItemItselfTitle), nameof(Resources.ItemItselfSetterMessageFormat), nameof(Resources.ItemItselfDescription), DiagnosticSeverity.Error);
	static readonly DiagnosticDescriptor itemItselfModeRule = CreateRule(ItemItselfDiagnosticId, nameof(Resources.ItemItselfTitle), nameof(Resources.ItemItselfModeMessageFormat), nameof(Resources.ItemItselfDescription), DiagnosticSeverity.Error);
	static readonly DiagnosticDescriptor writeBackRule = CreateRule(WriteBackDiagnosticId, nameof(Resources.WriteBackTitle), nameof(Resources.WriteBackMessageFormat), nameof(Resources.WriteBackDescription), DiagnosticSeverity.Warning);

	public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [itemItselfSetterRule, itemItselfModeRule, writeBackRule];

	public override void Initialize(AnalysisContext context)
	{
		context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
		context.EnableConcurrentExecution();
		context.RegisterCompilationStartAction(static compilationContext =>
		{
			if (!MarkupSymbols.TryCreate(compilationContext.Compilation, out var symbols))
			{
				return;
			}

			var registrations = new AppDefaultPropertyRegistrations(compilationContext.Compilation);
			var generatorInput = new TypedBindGeneratorInput(compilationContext.Compilation);
			compilationContext.RegisterSyntaxNodeAction(nodeContext => AnalyzeInvocation(nodeContext, symbols, registrations, generatorInput), SyntaxKind.InvocationExpression);
		});
	}

	static void AnalyzeInvocation(SyntaxNodeAnalysisContext context, MarkupSymbols symbols, AppDefaultPropertyRegistrations registrations, TypedBindGeneratorInput generatorInput)
	{
		var invocation = (InvocationExpressionSyntax)context.Node;
		var name = invocation.Expression switch
		{
			MemberAccessExpressionSyntax memberAccess => memberAccess.Name,
			MemberBindingExpressionSyntax memberBinding => memberBinding.Name,
			_ => invocation.Expression as SimpleNameSyntax
		};

		// Most invocations bind nothing, and asking for their symbol would slow every build.
		if (name is null || !TypedBindingCall.IsCandidateName(name.Identifier.ValueText))
		{
			return;
		}

		var bindings = TypedBindingWriteBack.Find(invocation, context.SemanticModel, symbols, registrations, generatorInput, context.CancellationToken);
		if (bindings.Count is 0)
		{
			return;
		}

		var methodName = ((IMethodSymbol)context.SemanticModel.GetSymbolInfo(invocation, context.CancellationToken).Symbol!).Name;

		foreach (var binding in bindings)
		{
			context.ReportDiagnostic(CreateDiagnostic(methodName, binding));
		}
	}

	static Diagnostic CreateDiagnostic(string methodName, UnwritableBinding binding)
	{
		var properties = ImmutableDictionary<string, string?>.Empty.Add(GetterParameterNameProperty, binding.GetterParameterName);
		var getter = $"{methodName} {binding.GetterParameterName}";
		var location = binding.Getter.Expression.GetLocation();
		var effect = (binding.Problem is WriteBackProblem.SetterOutOfReach, binding.DoesNothing) switch
		{
			(true, true) => Resources.WriteBackEffectMayDoNothing,
			(true, false) => Resources.WriteBackEffectMayOnlyShow,
			(false, true) => Resources.WriteBackEffectNothing,
			(false, false) => Resources.WriteBackEffectOnlyShows
		};

		if (binding.Problem is WriteBackProblem.ItemItselfWithSetter)
		{
			return Diagnostic.Create(itemItselfSetterRule, location, properties, getter, binding.SetterParameterName);
		}

		if (binding.Problem is WriteBackProblem.ItemItselfWithMode)
		{
			return Diagnostic.Create(itemItselfModeRule, location, properties, getter, effect, binding.ModeParameterName);
		}

		var memberName = binding.MemberName ?? Resources.WriteBackUnnamedMember;
		var setterAdvice = binding.CanTakeSetter ? Format(Resources.WriteBackAdviceSetter, binding.SetterParameterName) : Resources.WriteBackAdviceSetterAndParameterHandlers;

		var (reason, writeBackAdvice) = binding.Problem switch
		{
			WriteBackProblem.ItemItselfOnTwoWayProperty => (Resources.WriteBackReasonItemItself, null),
			WriteBackProblem.SetterNotGenerated => (Format(Resources.WriteBackReasonSetterNotGenerated, memberName), setterAdvice),
			WriteBackProblem.SetterOutOfReach => (Format(Resources.WriteBackReasonSetterOutOfReach, memberName), setterAdvice),
			WriteBackProblem.GetterConvertsMember => (Format(Resources.WriteBackReasonGetterConvertsMember, memberName), setterAdvice),
			WriteBackProblem.MissingSetter => (Resources.WriteBackReasonMissingSetter, setterAdvice),
			WriteBackProblem.MissingSetterAndConvertBack => (Resources.WriteBackReasonMissingSetterAndConvertBack, Resources.WriteBackAdviceSetterAndConvertBack),
			WriteBackProblem.MissingConvertBack => (Resources.WriteBackReasonMissingConvertBack, Resources.WriteBackAdviceConvertBack),
			WriteBackProblem.MissingConvertBackAndMaybeSetter => (Resources.WriteBackReasonMissingConvertBack, Resources.WriteBackAdviceConvertBackAndMaybeSetter),
			WriteBackProblem.UnwritableGetterAndMissingConvertBack => (
				Format(Resources.WriteBackReasonUnwritableGetterAndMissingConvertBack, memberName),
				binding.DoesGetterReadFromItem ? Resources.WriteBackAdviceSetterAndConvertBack : Resources.WriteBackAdviceReadFromParameterAndConvertBack),
			_ => (
				Format(Resources.WriteBackReasonUnwritableGetter, memberName),
				binding.DoesGetterReadFromItem ? setterAdvice : Resources.WriteBackAdviceReadFromParameter)
		};

		var readOnlyAdvice = binding.CanUseOneWay
			? Format(Resources.WriteBackAdviceOneWay, binding.ModeParameterName)
			: null;

		var advice = string.Join(" ", new[] { writeBackAdvice, readOnlyAdvice }.Where(static text => text is not null));

		return Diagnostic.Create(writeBackRule, location, properties, reason, effect, advice);
	}

	static string Format(string format, string argument) => string.Format(System.Globalization.CultureInfo.InvariantCulture, format, argument);

	static DiagnosticDescriptor CreateRule(string id, string titleName, string messageFormatName, string descriptionName, DiagnosticSeverity severity)
		=> new(
			id,
			new LocalizableResourceString(titleName, Resources.ResourceManager, typeof(Resources)),
			new LocalizableResourceString(messageFormatName, Resources.ResourceManager, typeof(Resources)),
			category,
			severity,
			isEnabledByDefault: true,
			description: new LocalizableResourceString(descriptionName, Resources.ResourceManager, typeof(Resources)),
			helpLinkUri: helpLinkUri + id.ToLowerInvariant());
}