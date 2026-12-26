using System.Collections.Immutable;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests;

/// <summary>Which pages run OnDisappearing and OnAppearing again. The classes are short versions of pages in public apps</summary>
[TestFixture]
class RebuildOnAppearingTests
{
	static readonly CSharpParseOptions debugOptions = new(LanguageVersion.Preview, preprocessorSymbols: ["DEBUG"]);

	const string usings =
		"""
		using System;
		using System.Collections.ObjectModel;
		using System.Threading.Tasks;
		using CommunityToolkit.Maui.Markup;
		using Microsoft.Maui.ApplicationModel;
		using Microsoft.Maui.Controls;

		namespace Demo;

		class Model { public Border? EnginePage { get; set; } public bool IsLoggedIn { get; set; } public event EventHandler? Loaded; public Task LoadAsync() { Loaded?.Invoke(this, EventArgs.Empty); return Task.CompletedTask; } }
		""";

	const string basePage = "[RebuildOnHotReload] partial class BasePage : ContentPage { protected Label Header { get; private set; } protected BasePage() { Header = new Label(); Content = new Grid { Header }; } }\n";

	static IEnumerable<TestCaseData> PagesThatUseARebuiltView()
	{
		yield return Page("OutArgument", """
			readonly RefreshView _refreshView;
			public Page() => Content = new RefreshView().Assign(out _refreshView);
			protected override void OnAppearing() { base.OnAppearing(); _refreshView.IsRefreshing = true; }
			""");
		yield return Page("AssignmentInTheConstructor", """
			readonly Image _image;
			public Page() { _image = new Image(); Content = new Grid { _image }; }
			protected override async void OnAppearing() => await _image.FadeToAsync(1);
			""");
		yield return Page("FieldWithAnInitializer", """
			readonly Label _balanceLabel = new();
			public Page() => Content = new Grid { _balanceLabel };
			protected override void OnAppearing() => _balanceLabel.Text = "1";
			""");
		yield return Page("AssignmentInAMethodThatTheConstructorCalls", """
			Label? _nameLabel;
			public Page() => Build();
			void Build() { _nameLabel = new Label(); Content = _nameLabel; }
			protected override void OnAppearing() => _nameLabel?.Focus();
			""");
		yield return Page("Content", """
			public Page() => Content = new RefreshView();
			protected override void OnAppearing() { base.OnAppearing(); if (Content is RefreshView refreshView) { refreshView.IsRefreshing = true; } }
			""");
		yield return Page("ContentThatOnAppearingReplaces", """
			readonly Model _model = new();
			public Page() => Content = new ActivityIndicator();
			protected override async void OnAppearing() { await _model.LoadAsync(); Content = new Label(); }
			""");
		yield return Page("ViewAfterAnAwait", """
			readonly Model _model = new();
			readonly Label _label = new();
			public Page() => Content = _label;
			protected override async void OnAppearing() { await _model.LoadAsync(); _label.Text = "a"; }
			""");
		yield return Page("ViewInALambda", """
			readonly Label _label = new();
			public Page() => Content = _label;
			protected override void OnAppearing() => Dispatcher.Dispatch(() => _label.Text = "a");
			""");
		yield return Page("ViewInAMethodThatAMethodCalls", """
			readonly VerticalStackLayout _friends = new();
			public Page() => Content = _friends;
			protected override async void OnAppearing() => await Task.Run(() => LoadFriends());
			async Task LoadFriends() { await Task.Delay(1); ShowFriends("a"); }
			void ShowFriends(string name) => _friends.Add(new Label { Text = name });
			""");
		yield return Page("ViewInAMethodThatIsHandedOver", """
			readonly VerticalStackLayout _friends = new();
			public Page() => Content = _friends;
			protected override void OnAppearing() { Task.Run(LoadFriends).Wait(); MainThread.BeginInvokeOnMainThread(this.ShowFriends); }
			async Task LoadFriends() => await Task.Delay(1);
			void ShowFriends() => _friends.Add(new Label());
			""");
		yield return Page("ViewInAnEventHandler", """
			readonly Model _model = new();
			readonly Label _label = new();
			public Page() => Content = _label;
			protected override void OnAppearing() => _model.Loaded += OnLoaded;
			protected override void OnDisappearing() => _model.Loaded -= OnLoaded;
			void OnLoaded(object? sender, EventArgs args) => _label.Text = "a";
			""");
		yield return Page("ViewInALocalFunction", """
			readonly Label _label = new();
			public Page() => Content = _label;
			protected override void OnAppearing() { MainThread.BeginInvokeOnMainThread(Show); void Show() => _label.Text = "a"; }
			""");
		yield return Page("ViewThroughAProperty", """
			readonly Label _label = new();
			public Page() => Content = _label;
			Label Status => _label;
			protected override void OnAppearing() => Status.Text = "a";
			""");
		yield return Page("ViewThatAMethodGets", """
			readonly Grid _titleGrid = new();
			public Page() { NavigationPage.SetTitleView(this, _titleGrid); Content = new Grid { new Label { BindingContext = _titleGrid } }; }
			protected override void OnAppearing() { NavigationPage.SetTitleView(this, null); NavigationPage.SetTitleView(this, _titleGrid); }
			""");
		yield return Page("ViewOfTheViewModel", """
			readonly Model _model;
			public Page(Model model) { _model = model; _model.EnginePage = new Border(); Content = new Grid { _model.EnginePage }; }
			protected override void OnAppearing() { if (_model.EnginePage is Border border) { border.Content = new Label(); } }
			""");
		yield return Page("CollectionThatTheMethodCreates", """
			ObservableCollection<string> _names = [];
			public Page() => Build();
			void Build() { _names = []; Content = new CollectionView { ItemsSource = _names }; }
			protected override void OnAppearing() => _names.Add("a");
			""");
		yield return Page("MethodThatTheConstructorCallsWithAnotherArgument", """
			readonly Label _label = new();
			public Page() { Content = _label; Show("Loading"); }
			void Show(string text) => _label.Text = text;
			protected override void OnAppearing() => Show("Loaded");
			""");
		yield return new TestCaseData("abstract class BasePage : ContentPage { protected override void OnAppearing() => Content.Scale = 1; }\n[RebuildOnHotReload] partial class Page : BasePage { public Page() => Content = new Label(); }").SetArgDisplayNames("OnAppearingOfTheBasePage");
		yield return new TestCaseData($"{basePage}[RebuildOnHotReload] partial class Page : BasePage {{ public Page() => Content.Scale = 2; protected override void OnAppearing() => Header.Text = \"a\"; }}").SetArgDisplayNames("ViewOfTheBasePage");
		yield return new TestCaseData($"{basePage}[RebuildOnHotReload] partial class Page : BasePage {{ protected override void OnAppearing() => Header.Text = \"a\"; }}").SetArgDisplayNames("InheritedRebuild");
	}

	[TestCaseSource(nameof(PagesThatUseARebuiltView))]
	public void OnAppearingThatUsesARebuiltView_RunsAgain(string declarations)
	{
		// Act
		var (problems, generated) = Generate(declarations);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(problems, Is.Empty);
			Assert.That(generated, Does.Contain("this.OnDisappearing();").And.Contain("this.OnAppearing();"));
		});
	}

	static IEnumerable<TestCaseData> PagesThatUseNoRebuiltView()
	{
		yield return Page("NoOnAppearing", "readonly Label _label = new(); public Page() => Content = _label;");
		yield return Page("ViewModelOnly", """
			readonly Model _model;
			public Page(Model model) { BindingContext = _model = model; Content = new Label(); }
			protected override async void OnAppearing() { base.OnAppearing(); await _model.LoadAsync(); Title = "a"; }
			""");
		yield return Page("AnalyticsOnly", """
			readonly Label _label = new();
			public Page() => Content = _label;
			protected override void OnAppearing() { base.OnAppearing(); Console.WriteLine($"{nameof(Page)} {nameof(_label)}"); }
			""");
		yield return Page("StateThatTheMethodOnlyAssignsAgain", """
			readonly Model _model = new();
			public Page() => Build();
			void Build() { BindingContext = _model; Content = new Label(); }
			protected override async void OnAppearing() => await ((Model)BindingContext).LoadAsync();
			""");
		yield return Page("NumberThatIsAssignedAgain", """
			readonly double _spacing = 10;
			public Page() => Content = new Grid { RowSpacing = _spacing };
			protected override void OnAppearing() => Console.WriteLine(_spacing);
			""");
		yield return Page("ViewThatTheUIDoesNotUse", """
			readonly Label _popup = new();
			public Page() => Content = new Label();
			protected override void OnAppearing() => _popup.Text = "a";
			""");
		yield return Page("ViewThatThePageGets", """
			readonly Label _header;
			public Page(Label header) { _header = header; Content = new Grid { _header }; }
			protected override void OnAppearing() => _header.Text = "a";
			""");
		yield return Page("OnAppearingThatBuildsTheSameUI", """
			Label? _label;
			public Page() { }
			void Build() { _label = new Label(); Content = _label; }
			protected override void OnAppearing() { base.OnAppearing(); Build(); }
			""");
		yield return Page("HandlerWithTheNameOfTheMethod", """
			readonly Label _label = new();
			public Page() { Content = _label; Appearing += OnAppearing; }
			void OnAppearing(object? sender, EventArgs args) => _label.Text = "a";
			""");
		yield return new TestCaseData("[RebuildOnHotReload] partial class Page : ContentView { readonly Label _label = new(); public Page() => Content = _label; public void OnAppearing() => _label.Text = \"a\"; }").SetArgDisplayNames("ViewWithAMethodOfThatName");
	}

	[TestCaseSource(nameof(PagesThatUseNoRebuiltView))]
	public void OnAppearingThatUsesNoRebuiltView_DoesNotRunAgain(string declarations)
	{
		// Act
		var (problems, generated) = Generate(declarations);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(problems, Is.Empty);
			Assert.That(generated, Does.Contain("__RebuildContent(bool shouldRunOnDisappearing, bool shouldRunOnAppearing)"));
			Assert.That(generated, Does.Not.Contain("OnAppearing();").And.Not.Contain("OnDisappearing();"));
		});
	}

	[TestCase("sealed ", """typeof(global::Demo.Page).GetProperty("__HotReloadContent", global::System.Reflection.BindingFlags.Instance | global::System.Reflection.BindingFlags.NonPublic).SetMethod.Invoke(this, global::System.Reflection.BindingFlags.DoNotWrapExceptions, null, new object[] { (byte)0 }, null);""")]
	[TestCase("", "this.__RebuildContent_Demo_Page_#();")]
	public void OnAppearing_RunsAfterTheRebuild_AlsoWhenOnDisappearingThrows(string modifier, string rebuild)
	{
		// Arrange
		var declarations = $"[RebuildOnHotReload] {modifier}partial class Page : ContentPage {{ public Page() => Content = new Label(); protected override void OnAppearing() => Content.Scale = 1; }}";
		var expected =
			$$"""
			public void __RebuildContent(bool shouldRunOnDisappearing, bool shouldRunOnAppearing)
			{
			try
			{
			if (shouldRunOnDisappearing)
			{
			this.OnDisappearing();
			}
			}
			finally
			{
			{{rebuild}}
			if (shouldRunOnAppearing)
			{
			this.OnAppearing();
			}
			}
			}
			""";

		// Act
		var (_, generated) = Generate(declarations);

		// Assert
		Assert.That(Regex.Replace(generated, "_[0-9a-f]{8}", "_#"), Does.Contain(expected.ReplaceLineEndings("\n")));
	}

	// So .NET Hot Reload has nothing but the attribute to change
	[Test]
	public void EditOfTheAttributesArguments_ChangesNoGeneratedCode()
	{
		// Arrange
		const string page = "partial class Page : ContentPage { public Page() => Content = new Label(); protected override void OnAppearing() => Content.Scale = 1; }";

		// Act
		var (_, before) = Generate($"[RebuildOnHotReload] {page}");
		var (_, after) = Generate($"[RebuildOnHotReload(shouldRunOnDisappearing: false, shouldRunOnAppearing: false)] {page}");

		// Assert
		Assert.That(after, Is.EqualTo(before));
	}

	[TestCase("[RebuildOnHotReload(shouldRunOnAppearing: false)] class Page : MiddlePage { }", TestName = "OnAppearingOfTheBasePage_NeedsNoCodeInTheDerivedPage")]
	[TestCase("[RebuildOnHotReload] class Page : MiddlePage { protected override void OnAppearing() { base.OnAppearing(); Content.Scale = 2; } }", TestName = "OnAppearingThatTheBasePageAlreadyRuns_NeedsNoCodeInTheDerivedPage")]
	[TestCase("[RebuildOnHotReload] class Page : BasePage { protected override void OnAppearing() => Title = \"a\"; }", TestName = "OnAppearingWithoutAView_NeedsNoCodeInTheDerivedPage")]
	public void DerivedPageThatInheritsEverything_HasNothingToReport(string page)
	{
		// Arrange
		var compilation = Compile($"{basePage}[RebuildOnHotReload] partial class MiddlePage : BasePage {{ public MiddlePage() => Content.Scale = 1; protected override void OnAppearing() => Header.Text = \"a\"; }}\n{page}");

		// Act
		var result = Analyze(compilation);

		// Assert
		Assert.That(result, Is.EqualTo(new RebuildResult(null, null, InheritsRebuild: true)));
	}

	[Test]
	public void DerivedPageThatIsNotPartialAndFillsTheViewOfItsBasePage_HasToBecomePartial()
	{
		// Act
		var result = Analyze(Compile($"{basePage}[RebuildOnHotReload] class Page : BasePage {{ protected override void OnAppearing() => Header.Text = \"a\"; }}"));

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(result.Copy, Is.Null);
			Assert.That(result.Failure?.Reason, Is.EqualTo(RebuildFailureReason.NotPartial));
		});
	}

	// The warning on the base page is enough
	[Test]
	public void DerivedPageThatFillsTheViewOfAPageWithAWarning_HasNothingToReport()
	{
		// Act
		var result = Analyze(Compile("[RebuildOnHotReload] class BasePage : ContentPage { public BasePage() => Content = new Label(); }\n[RebuildOnHotReload] class Page : BasePage { protected override void OnAppearing() => Content.Scale = 1; }"));

		// Assert
		Assert.That(result, Is.EqualTo(new RebuildResult(null, null, InheritsRebuild: true)));
	}

	[Test]
	public void DerivedPageThatFillsTheContentOfAPageInAnotherAssembly_RunsOnAppearingAgain()
	{
		// Arrange
		var library = GeneratorTestHost.CreateCompilation("Library", [GeneratorTestHost.Parse($"{usings}\n{basePage}".Replace("partial class BasePage", "public partial class BasePage", StringComparison.Ordinal), "Library.cs", debugOptions)]);
		using var assembly = new MemoryStream();
		var emitted = GeneratorTestHost.Run(library, debugOptions).Output.Emit(assembly);
		var page = GeneratorTestHost.Parse("using CommunityToolkit.Maui.Markup;\nnamespace Demo;\n[RebuildOnHotReload] partial class Page : BasePage { protected override void OnAppearing() => Content.Scale = 1; }", "Page.cs", debugOptions);

		// Act
		var (problems, generated) = Generate(GeneratorTestHost.CreateCompilation("App", [page], [MetadataReference.CreateFromImage(assembly.ToArray())]));

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(emitted.Success, Is.True, string.Join("\n", emitted.Diagnostics));
			Assert.That(problems, Is.Empty);
			Assert.That(generated, Does.Contain("this.__RebuildContent_Demo_BasePage_").And.Contain("this.OnAppearing();"));
		});
	}

	static TestCaseData Page(string name, string members) => new TestCaseData($"[RebuildOnHotReload] partial class Page : ContentPage\n{{\n{members}\n}}").SetArgDisplayNames(name);

	static CSharpCompilation Compile(string declarations) => GeneratorTestHost.CreateCompilation("App", [GeneratorTestHost.Parse($"{usings}\n{declarations}\n", "Page.cs", debugOptions)]);

	static (ImmutableArray<Diagnostic> Problems, string GeneratedPage) Generate(string declarations) => Generate(Compile(declarations));

	static (ImmutableArray<Diagnostic> Problems, string GeneratedPage) Generate(CSharpCompilation compilation)
	{
		var (output, run) = GeneratorTestHost.Run(compilation, debugOptions);
		var sources = run.Results.SelectMany(static generator => generator.GeneratedSources).Where(static source => source.HintName.StartsWith("Demo.Page_", StringComparison.Ordinal));

		return ([.. output.GetDiagnostics().Where(static diagnostic => diagnostic.Severity is DiagnosticSeverity.Error)], string.Join("\n", sources.Select(static source => source.SourceText)).ReplaceLineEndings("\n"));
	}

	static RebuildResult Analyze(Compilation compilation)
	{
		var type = compilation.GetSymbolsWithName("Page", SymbolFilter.Type).OfType<INamedTypeSymbol>().First();

		return RebuildAnalysis.Analyze(type, compilation, CancellationToken.None);
	}
}