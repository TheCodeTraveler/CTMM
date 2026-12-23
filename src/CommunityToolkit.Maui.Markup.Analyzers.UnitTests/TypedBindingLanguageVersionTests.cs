using System.Reflection;
using CommunityToolkit.Maui.Markup.UnitTests.Mocks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.Maui.Controls;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

// C# 12 ignores OverloadResolutionPriority and C# 13 and 14 have no unions, so the typed binding overloads resolve differently in each.
[TestFixture]
public class TypedBindingLanguageVersionTests
{
	const string appUsings =
		"""
		#nullable enable
		using System;
		using System.Globalization;
		using System.Windows.Input;
		using CommunityToolkit.Maui.Markup;
		using Microsoft.Maui;
		using Microsoft.Maui.Controls;

		class Vm
		{
			public string Name { get; set; } = "a";
			public ICommand Save { get; } = new Command(static () => { });
			public static readonly (Func<Vm, object?>, string)[] NameHandlers = [(static vm => vm, nameof(Name))];
			public static readonly (Func<Vm, object?>, string)[] SaveHandlers = [(static vm => vm, nameof(Save))];
		}

		class Describe : IValueConverter
		{
			public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => parameter is null ? "null" : parameter.GetType().Name;
			public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => value;
		}

		""";

	static readonly Dictionary<string, string> callsWithoutASource = new()
	{
		["Bind"] = "new Label().Bind(Label.TextProperty, static (Vm vm) => vm.Name)",
		["BindSetterModeAndFormat"] = "new Entry().Bind(Entry.TextProperty, static (Vm vm) => vm.Name, static (Vm vm, string? name) => vm.Name = name ?? \"\", BindingMode.TwoWay, \"{0}\")",
		["BindDefaultProperty"] = "new Label().Bind(static (Vm vm) => vm.Name)",
		["BindDefaultPropertyConvert"] = "new Label().Bind(static (Vm vm) => vm.Name, convert: static (string? name) => name)",
		["BindDefaultPropertyNullSource"] = "new Label().Bind(static (Vm vm) => vm.Name, source: null)",
		["BindNullSource"] = "new Label().Bind(Label.TextProperty, static (Vm vm) => vm.Name, source: null)",
		["BindConvert"] = "new Label().Bind(Label.TextProperty, static (Vm vm) => vm.Name, convert: static (string? name) => name)",
		["BindConvertParameter"] = "new Label().Bind(Label.TextProperty, static (Vm vm) => vm.Name, convert: static (string? name, int count) => name, converterParameter: 1)",
		["BindConverter"] = "new Label().Bind(Label.TextProperty, static (Vm vm) => vm.Name, converter: new Describe(), targetNullValue: \"\")",
		["BindHandlers"] = "new Label().Bind(Label.TextProperty, static (Vm vm) => vm.Name, Vm.NameHandlers)",
		["BindCommand"] = "new Button().BindCommand(static (Vm vm) => vm.Save)",
		["BindCommandHandlers"] = "new Button().BindCommand(static (Vm vm) => vm.Save, Vm.SaveHandlers)",
		["BindCommandParameter"] = "new Button().BindCommand(static (Vm vm) => vm.Save, parameterGetter: static (Vm vm) => vm.Name)",
		["BindTap"] = "new Label().BindTapGesture(static (Vm vm) => vm.Save, parameterGetter: static (Vm vm) => vm.Name)",
		["BindSwipe"] = "new Label().BindSwipeGesture(static (Vm vm) => vm.Save, direction: SwipeDirection.Up)"
	};

	// Where the getter or the handlers give the type, C# 13 and 14 pick the overload that takes a BindingSource and can't convert the view model to it
	static readonly Dictionary<string, string> callsWithAViewModelAsSource = new()
	{
		["Bind"] = "new Label().Bind(Label.TextProperty, static (Vm vm) => vm.Name, source: new Vm())",
		["BindConvert"] = "new Label().Bind(Label.TextProperty, static (Vm vm) => vm.Name, convert: static (string? name) => name, source: new Vm())",
		["BindCommand"] = "new Button().BindCommand(static (Vm vm) => vm.Save, source: new Vm())",
		["BindTap"] = "new Label().BindTapGesture(static (Vm vm) => vm.Save, source: new Vm())",
		["BindExplicitTypes"] = "new Label().Bind<Label, Vm, string>(Label.TextProperty, static vm => vm.Name, source: new Vm())",
		["BindHandlersUntypedGetter"] = "new Label().Bind(Label.TextProperty, static vm => vm.Name, Vm.NameHandlers, source: new Vm())",
		["BindTypedParameterGetter"] = "new Button().BindCommand(static (Vm vm) => vm.Save, parameterGetter: static (Vm vm) => vm.Name, parameterSource: new Vm())",
		["BindCommandHandlersUntypedParameterGetter"] = "new Button().BindCommand(static (Vm vm) => vm.Save, Vm.SaveHandlers, parameterGetter: static vm => vm.Name, parameterHandlers: Vm.NameHandlers, parameterSource: new Vm())",
		["BindTapHandlersUntypedParameterGetter"] = "new Label().BindTapGesture(static (Vm vm) => vm.Save, Vm.SaveHandlers, parameterGetter: static vm => vm.Name, parameterHandlers: Vm.NameHandlers, parameterSource: new Vm())",
		["BindSwipeHandlersUntypedParameterGetter"] = "new Label().BindSwipeGesture(static (Vm vm) => vm.Save, Vm.SaveHandlers, parameterGetter: static vm => vm.Name, parameterHandlers: Vm.NameHandlers, parameterSource: new Vm())"
	};

	static readonly Dictionary<string, string> callsThatCompileInEveryVersion = new()
	{
		["BindUntypedGetter"] = "new Label().Bind(Label.TextProperty, static vm => vm.Name, source: new Vm())",
		["BindCommandUntypedGetter"] = "new Button().BindCommand(static vm => vm.Save, source: new Vm())",
		["BindBindingSource"] = "new Label().Bind(Label.TextProperty, static (Vm vm) => vm.Name, source: new BindingSource<Vm>(new Vm()))",
		["BindDefaultPropertyBindingSource"] = "new Label().Bind(static (Vm vm) => vm.Name, source: new BindingSource<Vm>(new Vm()))",
		["BindCommandBindingSource"] = "new Button().BindCommand(static (Vm vm) => vm.Save, source: new BindingSource<Vm>(new Vm()))",
		["BindParameterSource"] = "new Button().BindCommand(static (Vm vm) => vm.Save, parameterGetter: static (Vm vm) => vm.Name, parameterSource: new BindingSource<Vm>(new Vm()))",
		["BindCommandUntypedParameterGetter"] = "new Button().BindCommand(static (Vm vm) => vm.Save, parameterGetter: static vm => vm.Name, parameterSource: new Vm())",
		["BindTapUntypedParameterGetter"] = "new Label().BindTapGesture(static (Vm vm) => vm.Save, parameterGetter: static vm => vm.Name, parameterSource: new Vm())",
		["BindSwipeUntypedParameterGetter"] = "new Label().BindSwipeGesture(static (Vm vm) => vm.Save, parameterGetter: static vm => vm.Name, parameterSource: new Vm())"
	};

	// The default property overloads are new, so no obsolete signature takes a view model for them before C# 15
	static readonly Dictionary<string, string> defaultPropertyCallsThatNeedUnions = new()
	{
		["BindDefaultPropertyViewModel"] = "new Label().Bind(static (Vm vm) => vm.Name, source: new Vm())",
		["BindDefaultPropertyConvertViewModel"] = "new Label().Bind(static (Vm vm) => vm.Name, convert: static (string? name) => name, source: new Vm())",
		["BindDefaultPropertyRelative"] = "new Label().Bind(static (Vm vm) => vm.Name, source: Relative.AncestorBindingContext<Vm>())"
	};

	[OneTimeSetUp]
	public void SetDispatcherProvider() => DispatcherProvider.SetCurrent(new MockDispatcherProvider());

	[OneTimeTearDown]
	public void ResetDispatcherProvider() => DispatcherProvider.SetCurrent(null);

	[TestCase(LanguageVersion.CSharp12)]
	[TestCase(LanguageVersion.CSharp13)]
	[TestCase(LanguageVersion.CSharp14)]
	[TestCase(LanguageVersion.CSharp15)]
	public void UsualCallWithoutASource_Compiles(LanguageVersion version)
	{
		// Arrange
		Dictionary<string, string> calls = new([.. callsWithoutASource, .. callsThatCompileInEveryVersion]);

		// Act
		var failed = FindCallsWithErrors(Compile(version, calls));

		// Assert
		Assert.That(failed, Is.Empty);
	}

	[TestCase(LanguageVersion.CSharp12, true)]
	[TestCase(LanguageVersion.CSharp13, false)]
	[TestCase(LanguageVersion.CSharp14, false)]
	[TestCase(LanguageVersion.CSharp15, true)]
	public void ViewModelAsSourceOfAnInferredType_CompilesWherePriorityAndUnionsAgree(LanguageVersion version, bool doesCompile)
	{
		// Arrange
		var expected = doesCompile ? [] : callsWithAViewModelAsSource.Keys.ToList();

		// Act
		var failed = FindCallsWithErrors(Compile(version, callsWithAViewModelAsSource));

		// Assert
		Assert.That(failed, Is.EquivalentTo(expected));
	}

	[TestCase(LanguageVersion.CSharp12, false)]
	[TestCase(LanguageVersion.CSharp13, false)]
	[TestCase(LanguageVersion.CSharp14, false)]
	[TestCase(LanguageVersion.CSharp15, true)]
	public void DefaultPropertyCallWithAViewModelOrRelativeSource_NeedsCSharp15(LanguageVersion version, bool doesCompile)
	{
		// Arrange
		var expected = doesCompile ? [] : defaultPropertyCallsThatNeedUnions.Keys.ToList();

		// Act
		var failed = FindCallsWithErrors(Compile(version, defaultPropertyCallsThatNeedUnions));

		// Assert
		Assert.That(failed, Is.EquivalentTo(expected));
	}

	// An untyped lambda has no type to infer through the BindingSource union, and there is no obsolete signature to infer it from the source
	[TestCase(LanguageVersion.CSharp12)]
	[TestCase(LanguageVersion.CSharp15)]
	public void DefaultPropertyCallWithAnUntypedGetter_DoesNotCompile(LanguageVersion version)
	{
		// Arrange
		Dictionary<string, string> calls = new()
		{
			["UntypedDefaultProperty"] = "new Label().Bind(static vm => vm.Name, source: new Vm())"
		};

		// Act
		var failed = FindCallsWithErrors(Compile(version, calls));

		// Assert
		Assert.That(failed, Is.EquivalentTo(calls.Keys));
	}

	[TestCase(LanguageVersion.CSharp12)]
	[TestCase(LanguageVersion.CSharp13)]
	[TestCase(LanguageVersion.CSharp14)]
	public void NewBindingSourceBeforeCSharp15_BindsToTheViewModel(LanguageVersion version)
	{
		// Arrange
		Dictionary<string, string> calls = new()
		{
			["ViewModel"] = "new Label().Bind(Label.TextProperty, static (Vm vm) => vm.Name, source: new BindingSource<Vm>(new Vm { Name = \"b\" })).Text"
		};

		// Act
		var texts = Run(Compile(version, calls), calls.Keys);

		// Assert
		Assert.That(texts, Is.EqualTo(new[] { "b" }));
	}

	// Only C# 12 reaches the old overloads with a converter and a typed getter, and only there can TParam be given without a converterParameter
	[Test]
	public void OmittedConverterParameterInCSharp12_PassesTheConverterTheDefault()
	{
		// Arrange
		Dictionary<string, string> calls = new()
		{
			["Convert"] = "new Label().Bind(Label.TextProperty, static (Vm vm) => vm.Name, convert: static (string? name, object? parameter) => parameter is null ? \"null\" : parameter.GetType().Name, source: new Vm()).Text",
			["Converter"] = "new Label().Bind<Label, Vm, string, object, string>(Label.TextProperty, static (Vm vm) => vm.Name, converter: new Describe(), source: new Vm()).Text",
			["HandlersConvert"] = "new Label().Bind(Label.TextProperty, static (Vm vm) => vm.Name, Vm.NameHandlers, convert: static (string? name, object? parameter) => parameter is null ? \"null\" : parameter.GetType().Name, source: new Vm()).Text",
			["HandlersConverter"] = "new Label().Bind<Label, Vm, string, object, string>(Label.TextProperty, static (Vm vm) => vm.Name, Vm.NameHandlers, converter: new Describe(), source: new Vm()).Text"
		};
		var compilation = Compile(LanguageVersion.CSharp12, calls);

		// Act
		var texts = Run(compilation, calls.Keys);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(FindObsoleteCalls(compilation), Is.EquivalentTo(calls.Keys));
			Assert.That(texts, Is.All.EqualTo("null"));
		}
	}

	static CSharpCompilation Compile(LanguageVersion version, Dictionary<string, string> calls)
	{
		var methods = calls.Select(static call => $"\tpublic static object? {call.Key}() => {call.Value};");
		var source = $"{appUsings}public static class Calls\n{{\n{string.Join("\n", methods)}\n}}";

		return CSharpCompilation.Create(
			$"App{Guid.NewGuid():N}",
			[CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(version))],
			((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(System.IO.Path.PathSeparator).Select(static path => MetadataReference.CreateFromFile(path)),
			new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
	}

	static List<object?> Run(CSharpCompilation compilation, IEnumerable<string> callNames)
	{
		using var stream = new MemoryStream();
		var result = compilation.Emit(stream);
		Assert.That(result.Success, Is.True, string.Join(Environment.NewLine, result.Diagnostics));

		var app = Assembly.Load(stream.ToArray()).GetType("Calls")!;

		return [.. callNames.Select(name => app.GetMethod(name)!.Invoke(null, null))];
	}

	static List<string> FindCallsWithErrors(CSharpCompilation compilation)
		=> FindMethodNames(compilation, static diagnostic => diagnostic.Severity is DiagnosticSeverity.Error);

	static List<string> FindObsoleteCalls(CSharpCompilation compilation)
		=> FindMethodNames(compilation, static diagnostic => diagnostic.Id is "MCTM104");

	static List<string> FindMethodNames(CSharpCompilation compilation, Func<Diagnostic, bool> isMatch)
		=> [.. compilation.GetDiagnostics()
			.Where(isMatch)
			.Select(static diagnostic => diagnostic.Location.SourceTree!.GetRoot().FindNode(diagnostic.Location.SourceSpan).FirstAncestorOrSelf<MethodDeclarationSyntax>()!.Identifier.Text)
			.Distinct(StringComparer.Ordinal)];
}