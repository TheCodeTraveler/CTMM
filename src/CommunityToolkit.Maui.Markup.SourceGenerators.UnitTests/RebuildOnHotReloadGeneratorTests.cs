using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests;

[TestFixture]
class RebuildOnHotReloadGeneratorTests
{
	static readonly CSharpParseOptions debugOptions = new(LanguageVersion.Preview, preprocessorSymbols: ["DEBUG"]);

	static readonly string usings =
		"""
		using System;
		using System.Linq;
		using CommunityToolkit.Maui.Markup;
		using Microsoft.Maui.Controls;
		using Aliased = Microsoft.Maui.Controls.Label;
		using static Demo.Helpers;

		""";

	// Each class is a Page, so that one test can name the class that gets the rebuild
	static IEnumerable<TestCaseData> RebuiltShapes()
	{
		yield return Shape("ParameterKeptInAField", "partial class Page : ContentPage { readonly string title; readonly Label label; public Page(string title) { this.title = title; Content = new Label().Text(this.title).Assign(out label); } }", "Content = new Label().Text(this.title).Assign(out label);");
		yield return Shape("ParameterKeptInAFieldWithAnotherName", "partial class Page : ContentPage { readonly string _vm; public Page(string vm) { _vm = vm; Content = new Label().Text(vm + vm.Length + nameof(vm)); } }", "Content = new Label().Text(this._vm + this._vm.Length + \"vm\");");
		yield return Shape("NamedArgumentWithTheNameOfTheParameter", "partial class Page : ContentPage { readonly string _text; public Page(string text) { _text = text; Content = Create(text: text); } static Label Create(string text) => new() { Text = text }; }", "Content = Create(text: this._text);");
		yield return Shape("ParameterKeptInAGetOnlyProperty", "partial class Page : ContentPage { string Title { get; } public Page(string title) { Title = title; Content = new Label().Text(title); } }", "Content = new Label().Text(this.Title);");
		yield return Shape("LambdaParametersNamedLikeTheParameter", "partial class Page : ContentPage { readonly string title; public Page(string title) { this.title = title; Content = new Label().Text(title).Invoke(title => title.Text += \"a\"); } }", "Content = new Label().Text(this.title).Invoke(title => title.Text += \"a\");");
		yield return Shape("MembersNamedValueAndField", "partial class Page : ContentPage { readonly string value = \"a\", @field = \"b\"; public Page() { Content = new Label().Text($\"{value}{@field}\"); } }", "Content = new Label().Text($\"{this.value}{@field}\");");
		yield return Shape("StaticMemberNamedValueInAnInterpolation", "partial class Page : ContentPage { static readonly string value = \"a\"; public Page() { Content = new Label().Text($\"{value}\"); } }", "$\"{(global::Demo.Page.value)}\"");
		yield return Shape("LocalNamedValue", "partial class Page : ContentPage { public Page() { var value = \"a\"; Content = new Label().Text(value + nameof(value)); } }", "var __value = \"a\";\nContent = new Label().Text(__value + \"value\");");
		yield return Shape("OutVariableNamedValue", "partial class Page : ContentPage { public Page() { Content = new VerticalStackLayout().Children(new Label().Assign(out Label value), new Label().Text(value.Text)); } }", "Assign(out Label __value)");
		yield return Shape("AliasAndStaticUsing", "partial class Page : ContentPage { public Page() { Content = new Aliased().Text(GetText()); } }", "using static Demo.Helpers;");
		yield return Shape("DirectivesAndComments", "partial class Page : ContentPage\n{\n\tpublic Page()\n\t{\n\t\tContent = new Label() // a comment; with a semicolon\n#if DEBUG\n\t\t\t.Text(\"debug\")\n#else\n\t\t\t.Text(\"release\")\n#endif\n\t\t\t;\n\t}\n}", ".Text(\"debug\")");
		yield return Shape("GenericPage", "partial class Page<T> : ContentPage where T : struct { readonly T item; public Page(T item) { this.item = item; Content = new Label().Text($\"{this.item}\"); } }", "static extern void __SetHotReloadContent(Page<T> element, byte ignored);");
		yield return Shape("NestedPage", "partial class Outer { public partial record class Middle { [RebuildOnHotReload] public partial class Page : ContentPage { public Page() => Content = new Label(); } } }", "partial record class Middle");
		yield return Shape("ConstructorsThatChain", "partial class Page : ContentPage { public Page() : this(1) { } public Page(int count) => Content = new Label(); }", "Content = new Label();");
		yield return Shape("SameStatementInTwoConstructors", "partial class Page : ContentPage { readonly string title; public Page(int count) { title = \"a\"; Content = new Label().Text(title); } public Page(string name) { title = name; Content = new Label().Text(title); /* again */ } }", "Content = new Label().Text(title);");
		yield return Shape("SameMethodCallInTwoConstructors", "partial class Page : ContentPage { public Page(int count) { Build(); } public Page(string name) => Build(); void Build() => Content = new Label(); }", "Build();");
		yield return Shape("LocalDeclaredBeforeTheStatement", "partial class Page : ContentPage { public Page() { var text = \"a\"; var label = new Label().Text(text); Content = label; } }", "var text = \"a\";\nvar label = new Label().Text(text);\nContent = label;");
		yield return Shape("LocalWithoutInitializer", "partial class Page : ContentPage { public Page() { Label label; Content = new Label().Assign(out label); } }", "Label label;\nContent = new Label().Assign(out label);");
		yield return Shape("LocalFunctionThatTheStatementUses", "partial class Page : ContentPage { public Page() { Content = Create(); static Label Create() => new(); } }", "Content = Create();\nstatic Label Create() => new();");
		yield return Shape("IfThatOnlySetsContent", "partial class Page : ContentPage { readonly bool isBig = true; public Page() { if (isBig) { Content = new Label(); } else { Content = new Button(); } } }", "if (isBig) { Content = new Label(); } else { Content = new Button(); }");
		yield return Shape("SwitchThatOnlySetsContent", "partial class Page : ContentPage { readonly int size; public Page() { switch (size) { case 1: Content = new Label(); break; default: { Content = new Button(); break; } } } }", "switch (size)");
		yield return Shape("IfThatCallsMethods", "partial class Page : ContentPage { public Page() { if (Width > 0) Build(); else this.Build(); } void Build() => Content = new Label(); }", "if (Width > 0) Build(); else this.Build();");
		yield return Shape("ContentAssignedWithThis", "partial class Page : ContentPage { public Page() => this.Content = new Label(); }", "this.Content = new Label();");
		yield return Shape("ContentFromAMethod", "partial class Page : ContentPage { public Page() { Content = Build(); } static Label Build() => new(); }", "Content = Build();");
		yield return Shape("MethodThatSetsContentInALoop", "partial class Page : ContentPage { public Page() { Build(); } void Build() { for (var i = 0; i < 1; i++) { if (i is 0) { Content = new Label(); } } } }", "Build();");
		yield return Shape("MethodThatCallsAMethodThatSetsContent", "partial class Page : ContentPage { public Page() { Build(); } void Build() => Create(); void Create() => Content = new Label(); }", "Build();");
		yield return Shape("BaseAndDerivedPageSetContent", "[RebuildOnHotReload] partial class BasePage : ContentPage { public BasePage() => Content = new Label(); }\n[RebuildOnHotReload] partial class Page : BasePage { public Page() => Content = new Button(); }", "Content = new Button();");
		yield return Shape("BaseConstructorCallsAnAbstractMethod", "abstract class BasePage : ContentPage { protected BasePage() { Build(); } protected abstract void Build(); }\n[RebuildOnHotReload] partial class Page : BasePage { protected override void Build() => Content = new Label(); }", "Build();");
		yield return Shape("ScrollViewSubclass", "partial class Page : ScrollView { public Page() => Content = new Label(); }", "Content = new Label();");
		yield return Shape("SetBindingInAMethod", "partial class Page : ContentPage { public Page() { Content = Build(); } static Label Build() => new Label().Invoke(static label => label.SetBinding(Label.TextProperty, static (string text) => text)); }", "Content = Build();");
		yield return Shape("MarkupBind", "partial class Page : ContentPage { public Page() => Content = new Label().Bind(Label.TextProperty, static (string text) => text); }", "Content = new Label().Bind(");

		yield return Shape("LambdaParametersNamedValueAndField", "partial class Page : ContentPage { public Page() => Content = new Label().Invoke(value => value.Text = \"a\").Invoke(field => field.Text += \"b\"); }", ".Invoke(@field => @field.Text += \"b\")");
		yield return Shape("LocalDeclaredInsideTheStatement", "partial class Page : ContentPage { public Page() => Content = new VerticalStackLayout().Children(new Label().Assign(out Label first), new Label().Text(first.Text)); }", "Assign(out Label first)");
		yield return Shape("LambdasThatUseAFieldAndLinq", "partial class Page : ContentPage { int clicks; public Page() => Content = new VerticalStackLayout().Children([.. Enumerable.Range(0, 3).Select(index => new Button().Text($\"{index}\").OnClicked(() => clicks++))]); }", "OnClicked(() => clicks++)");
		yield return Shape("BorderSubclass", "partial class Page : Border { public Page() => Content = new Label(); }", "Content = new Label();");

		static TestCaseData Shape(string name, string declarations, string expected) =>
			new TestCaseData(declarations.Contains("[RebuildOnHotReload]", StringComparison.Ordinal) ? declarations : Attribute(declarations), expected).SetArgDisplayNames(name);
	}

	[TestCaseSource(nameof(RebuiltShapes))]
	public void SupportedShape_GetsGeneratedCodeThatCompiles(string declarations, string expected)
	{
		// Arrange
		var source = Source(declarations);

		// Act
		var (errors, files) = Generate([source]);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(errors, Is.Empty);
			Assert.That(files.Where(static file => file.HintName.StartsWith("Demo.", StringComparison.Ordinal) && !file.HintName.StartsWith("Demo.BasePage", StringComparison.Ordinal))
				.Select(static file => file.Text.ReplaceLineEndings("\n")), Has.One.Contains(expected));
		});
	}

	static IEnumerable<TestCaseData> FailingShapes()
	{
		yield return Failure("NotPartial", RebuildFailureReason.NotPartial, "class Page : ContentPage { public Page() => Content = new Label(); }");
		yield return Failure("ContainingClassNotPartial", RebuildFailureReason.NotPartial, "class Outer { [RebuildOnHotReload] public partial class Page : ContentPage { public Page() => Content = new Label(); } }");
		yield return Failure("FileLocal", RebuildFailureReason.FileLocalClass, "file partial class Page : ContentPage { public Page() => Content = new Label(); }");
		yield return Failure("ParameterWithoutAMember", RebuildFailureReason.ConstructorParameter, "partial class Page : ContentPage { public Page(string title) => Content = new Label().Text(title); }");
		yield return Failure("ParameterKeptInAWritableField", RebuildFailureReason.ConstructorParameter, "partial class Page : ContentPage { string title; public Page(string title) { this.title = title; Content = new Label().Text(title); } }");
		yield return Failure("ParameterStoredAfterTheStatement", RebuildFailureReason.ConstructorParameter, "partial class Page : ContentPage { readonly string title; public Page(string title) { Content = new Label().Text(title); this.title = title; } }");
		yield return Failure("MemberAssignedTwice", RebuildFailureReason.ConstructorParameter, "partial class Page : ContentPage { readonly string title; public Page(string title) { this.title = title; this.title = \"a\"; Content = new Label().Text(title); } }");
		yield return Failure("MemberAssignedByAChainingConstructor", RebuildFailureReason.ConstructorParameter, "partial class Page : ContentPage { readonly string title; public Page(string title) { this.title = title; Content = new Label().Text(title); } public Page() : this(\"a\") { title = \"b\"; } }");
		yield return Failure("ParameterChangedAfterTheMember", RebuildFailureReason.ConstructorParameter, "partial class Page : ContentPage { readonly string title; public Page(string title) { this.title = title; title += \"a\"; Content = new Label().Text(title); } }");
		yield return Failure("MemberOfAnotherType", RebuildFailureReason.ConstructorParameter, "partial class Page : ContentPage { readonly object title; public Page(string title) { this.title = title; Content = new Label().Text(title); } }");
		yield return Failure("LocalUsedByALaterStatement", RebuildFailureReason.SharedLocal, "partial class Page : ContentPage { public Page() { var label = new Label(); Content = label; label.Text = \"a\"; } }");
		yield return Failure("LocalChangedByAnEarlierStatement", RebuildFailureReason.SharedLocal, "partial class Page : ContentPage { public Page() { var label = new Label(); label.Text = \"a\"; Content = label; } }");
		yield return Failure("LocalDeclaredByAnotherStatement", RebuildFailureReason.SharedLocal, "partial class Page : ContentPage { public Page() { int.TryParse(\"1\", out var count); Content = new Label().Text($\"{count}\"); } }");
		yield return Failure("OutVariableUsedByALaterStatement", RebuildFailureReason.SharedLocal, "partial class Page : ContentPage { public Page() { Content = new Label().Assign(out var label); label.Text = \"a\"; } }");
		yield return Failure("SetBinding", RebuildFailureReason.SetBindingWithLambda, "partial class Page : ContentPage { public Page() => Content = new Label().Invoke(static label => label.SetBinding(Label.TextProperty, static (string text) => text)); }");
		yield return Failure("BindingCreate", RebuildFailureReason.SetBindingWithLambda, "partial class Page : ContentPage { public Page() => Content = new Label().Invoke(static label => label.SetBinding(Label.TextProperty, Binding.Create(static (string text) => text))); }");
		yield return Failure("GetOnlyPropertyAssigned", RebuildFailureReason.GetOnlyPropertyAssigned, "partial class Page : ContentPage { Label Header { get; } public Page() => Content = Header = new Label(); }");
		yield return Failure("ContentInALoop", RebuildFailureReason.ContentInsideOtherCode, "partial class Page : ContentPage { public Page() { foreach (var i in new[] { 1 }) { Content = new Label(); } } }");
		yield return Failure("ContentInATry", RebuildFailureReason.ContentInsideOtherCode, "partial class Page : ContentPage { public Page() { try { Content = new Label(); } catch (Exception) { } } }");
		yield return Failure("IfThatAlsoDoesSomethingElse", RebuildFailureReason.ContentInsideOtherCode, "partial class Page : ContentPage { public Page() { if (Width > 0) { Content = new Label(); Title = \"a\"; } } }");
		yield return Failure("SwitchThatAlsoDoesSomethingElse", RebuildFailureReason.ContentInsideOtherCode, "partial class Page : ContentPage { public Page() { switch (Width) { case 0: Content = new Label(); break; default: Title = \"a\"; break; } } }");
		yield return Failure("MethodCallInALoop", RebuildFailureReason.ContentInsideOtherCode, "partial class Page : ContentPage { public Page() { while (Content is null) { Build(); } } void Build() => Content = new Label(); }");
		yield return Failure("TwoStatements", RebuildFailureReason.DifferentContent, "partial class Page : ContentPage { public Page() { Content = new Label(); Content = new Button(); } }");
		yield return Failure("TwoConstructors", RebuildFailureReason.DifferentContent, "partial class Page : ContentPage { public Page(int count) => Content = new Label(); public Page(string name) => Content = new Button(); }");
		yield return Failure("NoContent", RebuildFailureReason.NoContent, "partial class Page : ContentPage { }");
		yield return Failure("AbstractWithoutContent", RebuildFailureReason.NoContent, "abstract partial class Page : ContentPage { protected Page() { Build(); } protected abstract void Build(); }");
		yield return Failure("WithoutAContentProperty", RebuildFailureReason.NoContent, "partial class Page : Grid { public Page() => Children.Add(new Label()); }");
		yield return Failure("ContentOfAnotherObject", RebuildFailureReason.NoContent, "partial class Page : ContentPage { public Page() { var view = new ContentView(); view.Content = new ContentView { Content = new Label() }; } }");
		yield return Failure("ContentOnlyInALambda", RebuildFailureReason.NoContent, "partial class Page : ContentPage { public Page() => Loaded += (_, _) => Content = new Label(); }");
		yield return Failure("BasePageWithoutTheAttribute", RebuildFailureReason.NoContent, "class BasePage : ContentPage { public BasePage() => Content = new Label(); }\n[RebuildOnHotReload] partial class Page : BasePage { }");

		static TestCaseData Failure(string name, RebuildFailureReason reason, string declarations) =>
			new TestCaseData(declarations.Contains("[RebuildOnHotReload]", StringComparison.Ordinal) ? declarations : Attribute(declarations), reason).SetArgDisplayNames(name);
	}

	[TestCaseSource(nameof(FailingShapes))]
	public void UnsupportedShape_GetsItsReasonAndNoGeneratedCode(string declarations, RebuildFailureReason expected)
	{
		// Arrange
		var compilation = Compile([Source(declarations)], debugOptions);

		// Act
		var result = Analyze(compilation, "Page");
		var (_, files) = Generate([Source(declarations)]);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(result.Failure?.Reason, Is.EqualTo(expected));
			Assert.That(result.Failure?.Location.IsInSource, Is.True);
			Assert.That(result.Failure?.MessageArguments, Has.Some.Contains("Page").Or.Some.Contains("Outer"));
			Assert.That(files.Where(static file => file.HintName.Contains(".Page_", StringComparison.Ordinal)), Is.Empty);
		});
	}

	[TestCase("[RebuildOnHotReload] partial class BasePage : ContentPage { public BasePage() => Content = new Label(); }\n[RebuildOnHotReload] class Page : BasePage { }")]
	[TestCase("[RebuildOnHotReload] partial class BasePage : ContentPage { public BasePage() => Content = new Label(); }\nclass MiddlePage : BasePage { }\n[RebuildOnHotReload] class Page : MiddlePage { public Page() => Title = \"a\"; }")]
	public void DerivedPageWithoutContent_HasNothingToReportAndNothingGenerated(string declarations)
	{
		// Arrange
		var compilation = Compile([Source(declarations)], debugOptions);

		// Act
		var result = Analyze(compilation, "Page");
		var (errors, files) = Generate([Source(declarations)]);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(result, Is.EqualTo(new RebuildResult(null, null)));
			Assert.That(errors, Is.Empty);
			Assert.That(files, Has.Count.EqualTo(1));
		});
	}

	[Test]
	public void DerivedPageOfARebuiltPageInAnotherAssembly_HasNothingToReport()
	{
		// Arrange
		var (library, _) = Run(Compile([Source(Attribute("public partial class BasePage : ContentPage { public BasePage() => Content = new Label(); }"))], debugOptions, "Library"), debugOptions);
		using var assembly = new MemoryStream();
		Assert.That(library.Emit(assembly).Success, Is.True);
		var compilation = Compile([Source(Attribute("class Page : BasePage { }"))], debugOptions, references: MetadataReference.CreateFromImage(assembly.ToArray()));

		// Act
		var result = Analyze(compilation, "Page");

		// Assert
		Assert.That(result, Is.EqualTo(new RebuildResult(null, null)));
	}

	[Test]
	public void CompilationWithoutDebug_GetsNoGeneratedCode()
	{
		// Arrange
		var source = Source(Attribute("partial class Page : ContentPage { public Page() => Content = new Label(); }"));

		// Act
		var (errors, files) = Generate([source], GeneratorTestHost.ParseOptions);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(errors, Is.Empty);
			Assert.That(files, Is.Empty);
		});
	}

	[Test]
	public void StatementInAnotherPartialFile_IsCopiedWithTheUsingsOfThatFile()
	{
		// Arrange
		var attributed = Source(Attribute("partial class Page : ContentPage { }"));
		var constructor = "#nullable disable\nusing Other = Microsoft.Maui.Controls.Button;\nusing Microsoft.Maui.Controls;\nnamespace Demo;\npartial class Page { public Page() => Content = new Other(); }";

		// Act
		var (errors, files) = Generate([attributed, constructor]);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(errors, Is.Empty);
			Assert.That(files.Single().Text, Does.Contain("using Other = Microsoft.Maui.Controls.Button;").And.Contain("#nullable disable").And.Not.Contain("Aliased"));
		});
	}

	[Test]
	public void FileWithNullableAnnotations_GetsNullableEnabled()
	{
		// Arrange
		var source = Source(Attribute("partial class Page : ContentPage { public Page() => Content = new Label(); }"));

		// Act
		var (_, files) = Generate([source]);

		// Assert
		Assert.That(files.Single().Text, Does.Contain("#nullable enable"));
	}

	[Test]
	[SetCulture("tr-TR")]
	public void HintNames_DifferWithoutRegardToCaseAndFitAFileName()
	{
		// Arrange
		var longName = new string('I', 300);
		var source = Source(string.Join("\n", new[] { "Page", "PAGE", "Page<T>", longName }.Select(static name => Attribute($"partial class {name} : ContentPage {{ public {name.Split('<')[0]}() => Content = new Label(); }}"))));

		// Act
		var (_, files) = Generate([source]);
		var hintNames = files.Select(static file => file.HintName).ToArray();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(hintNames, Has.Length.EqualTo(4));
			Assert.That(hintNames.Distinct(StringComparer.OrdinalIgnoreCase).Count(), Is.EqualTo(4));
			Assert.That(hintNames, Has.All.Length.LessThan(200));
			Assert.That(hintNames, Does.Contain("Demo.Page_" + Hash("Demo.Page") + ".Rebuild.g.cs"));
		});

		static string Hash(string text) => text.Aggregate(2166136261u, static (value, character) => unchecked((value ^ character) * 16777619u)).ToString("x8", System.Globalization.CultureInfo.InvariantCulture);
	}

	[Test]
	public void CodeThatDoesNotCompile_DoesNotThrow()
	{
		// Arrange
		var compilation = Compile([Source(Attribute("partial class Page : ContentPage { public Page(string) { Content = new Label(.Text(missing); Build( } void Build() => Build(); }"))], debugOptions);

		// Act
		var (_, result) = Run(compilation, debugOptions);

		// Assert
		Assert.That(result.Results.Select(static generator => generator.Exception), Has.All.Null);
	}

	[Test]
	public void EditInAnotherFile_CreatesNoNewOutput()
	{
		// Arrange
		var page = GeneratorTestHost.Parse(Source(Attribute("partial class Page : ContentPage { public Page() => Content = new Label(); }")), "Page.cs", debugOptions);
		var unrelated = GeneratorTestHost.Parse("namespace Demo; class Unrelated { }", "Unrelated.cs", debugOptions);
		var compilation = GeneratorTestHost.CreateCompilation("App", [page, unrelated]);
		var driver = GeneratorTestHost.CreateDriver(debugOptions).RunGenerators(compilation);

		// Act
		var edited = compilation.ReplaceSyntaxTree(unrelated, GeneratorTestHost.Parse("namespace Demo; class Unrelated { int count; }", "Unrelated.cs", debugOptions));
		var result = driver.RunGenerators(edited).GetRunResult().Results.Single(static generator => generator.Generator.GetGeneratorType() == typeof(RebuildOnHotReloadGenerator));

		// Assert
		Assert.That(result.TrackedSteps["Rebuilds"].SelectMany(static step => step.Outputs).Select(static output => output.Reason),
			Is.Not.Empty.And.All.AnyOf(IncrementalStepRunReason.Unchanged, IncrementalStepRunReason.Cached));
	}

	[Test]
	public void UsingsInsideNamespacesAndTypesNamedLikeSystemOrMarkup_CompileInTheCopy()
	{
		// Arrange
		var source =
			"""
			namespace Demo.Names
			{
				using Text = global::System.Text.StringBuilder;
				class System; class CommunityToolkit; class __IRebuildOnHotReload; class RebuildOnHotReloadAttribute;
				[global::CommunityToolkit.Maui.Markup.RebuildOnHotReload]
				partial class Page : global::Microsoft.Maui.Controls.ContentPage
				{
					public Page() => Content = new global::Microsoft.Maui.Controls.Label { AutomationId = new Text("a").ToString() };
				}
			}
			""";

		// Act
		var (errors, files) = Generate([source]);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(errors, Is.Empty);
			Assert.That(files.Single().Text, Does.Contain("using Text = global::System.Text.StringBuilder;"));
		});
	}

	static string Attribute(string declarations) => $"[RebuildOnHotReload] {declarations}";

	static string Source(string declarations) => $"{usings}namespace Demo;\nstatic class Helpers {{ public static string GetText() => \"a\"; }}\n{declarations}\n";

	static CSharpCompilation Compile(string[] sources, CSharpParseOptions parseOptions, string assemblyName = "App", MetadataReference? references = null)
	{
		// The usings of the helper class are in the first file only
		var trees = sources.Select((source, index) => GeneratorTestHost.Parse(source, $"App{index}.cs", parseOptions));

		return GeneratorTestHost.CreateCompilation(assemblyName, trees, references is null ? null : [references]);
	}

	static (Compilation Output, GeneratorDriverRunResult Result) Run(CSharpCompilation compilation, CSharpParseOptions parseOptions) => GeneratorTestHost.Run(compilation, parseOptions);

	static (ImmutableArray<Diagnostic> Errors, List<(string HintName, string Text)> Files) Generate(string[] sources, CSharpParseOptions? parseOptions = null)
	{
		var (output, result) = Run(Compile(sources, parseOptions ?? debugOptions), parseOptions ?? debugOptions);
		var generator = result.Results.Single(static generator => generator.Generator.GetGeneratorType() == typeof(RebuildOnHotReloadGenerator));
		Assert.That(generator.Exception, Is.Null);

		return ([.. output.GetDiagnostics().Where(static diagnostic => diagnostic.Severity is DiagnosticSeverity.Error)],
			[.. generator.GeneratedSources.Select(static source => (source.HintName, source.SourceText.ToString()))]);
	}

	static RebuildResult Analyze(Compilation compilation, string className)
	{
		var type = compilation.GetSymbolsWithName(className, SymbolFilter.Type).OfType<INamedTypeSymbol>().First();

		return RebuildAnalysis.Analyze(type, compilation, CancellationToken.None);
	}
}
