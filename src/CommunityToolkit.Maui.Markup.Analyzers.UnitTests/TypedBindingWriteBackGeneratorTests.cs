using System.Globalization;
using System.Runtime.Loader;
using System.Text;
using CommunityToolkit.Maui.Markup.SourceGenerators;
using CommunityToolkit.Maui.Markup.UnitTests.Mocks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

/// <summary>
/// Runs Markup's source generators on a call, analyzes the result as the build and as the editor see it, and edits the control. For a setter that only the calling class can use,
/// MCTM012 must be silent exactly where generated code writes the edit, and MCTM010 must advise BindTwoWay exactly there.
/// </summary>
[TestFixture(OptimizationLevel.Debug)]
[TestFixture(OptimizationLevel.Release)]
public class TypedBindingWriteBackGeneratorTests(OptimizationLevel optimizationLevel)
{
	static readonly string[] writtenCalls =
	[
		"return new Entry().BindTwoWay(Entry.TextProperty, static (ProfilePage page) => page.Search, source: this);",
		"return new Entry().BindTwoWay(static (ProfilePage page) => page.Search, source: this);",
		"return new Entry().BindTwoWay(Entry.TextProperty, static (ProfilePage page) => page.Search, convert: static search => search, convertBack: static text => text, source: this);",
		"return new Entry().BindTwoWay(source: this, sourceProperty: static (ProfilePage page) => page.Search, targetProperty: Entry.TextProperty);",
		"return new Entry().BindTwoWay<Entry, ProfilePage, string?>(Entry.TextProperty, page => page.Search, source: this);",
		"return new Entry().BindTwoWay(static (Sample.ProfilePage page) => page.Search);",
		"return new Entry().BindTwoWay(static (ProfilePage page) => page.Search, source: Relative.Ancestor<ProfilePage>());",
		"return new Entry().BindTwoWay(static (ProfilePage page) => page.Search, source: Relative.AncestorBindingContext<ProfilePage>());",
		"return new Entry().BindTwoWay(static (ProfilePage page) => page.Self.Search, source: this);",
		"return new Entry().BindTwoWay(static (ProfilePage page) => page.Status, source: this);",
		"return new Entry().TextCenter().BindTwoWay(static (ProfilePage page) => page.Search, source: this);",
		"return new RatingEntry().BindTwoWay(static (ProfilePage page) => page.Search, source: this).Stars(3);",
		"return new RatingEntry().Stars(3).BindTwoWay(static (ProfilePage page) => page.Search, source: this);",
		"return new RatingEntry().Stars(3).BindTwoWay(static (ProfilePage page) => page.Status, source: this);",
		"var entry = new RatingEntry().Stars(3); return entry.BindTwoWay(static (ProfilePage page) => page.Search, source: this);",
		"return NamedInXaml.BindTwoWay(static (ProfilePage page) => page.Search, source: this);",
		"return NamedInXaml.BindTwoWay(Entry.TextProperty, static (ProfilePage page) => page.Self.Search, source: this);",
		"return new RatingEntry().Bind(RatingEntry.AddedPlaceholderProperty, static (ProfilePage page) => page.GetOnly, source: this).BindTwoWay(static (ProfilePage page) => page.Search, source: this);",
		"Entry? entry = new(); return entry?.BindTwoWay(static (ProfilePage page) => page.Search, source: this)!;"
	];

	// Apart from the others, because MCTM010 can't know the default mode of a property that another generator adds
	static readonly string[] writtenCallsOfAGeneratedControlProperty =
	[
		"return new RatingEntry().BindTwoWay(RatingEntry.AddedTextProperty, static (ProfilePage page) => page.Search, source: this);",
		"return new RatingEntry().BindTwoWay(RatingEntry.AddedTextProperty, static (ProfilePage page) => page.Search, convert: static search => search, convertBack: static text => text, source: this);",
		"return new RatingEntry().BindTwoWay(source: this, sourceProperty: static (ProfilePage page) => page.Search, targetProperty: RatingEntry.AddedTextProperty);"
	];

	static readonly string[] onlyReadCalls =
	[
		"return new Entry().BindTwoWay(static (SamePage page) => page.Search, source: this);",
		"System.Linq.Expressions.Expression<Func<ProfilePage, string?>> getSearch = static page => page.Search; return new Entry().BindTwoWay(getSearch, source: this);",
		"BindingSource<ProfilePage>? source = this; return new Entry().BindTwoWay(Entry.TextProperty, page => page.Search, source: source);",
		"return new Entry().BindTwoWay(static (ProfilePage page) => page.Search, source: AddedByAGenerator);",
		"return new Entry().BindTwoWay(static (ProfilePage page) => page.AddedByAGenerator.Search, source: this);",
		"return NamedInXaml.BindTwoWay(static (SamePage page) => page.Search, source: this);",
		"System.Linq.Expressions.Expression<Func<ProfilePage, string?>> getSearch = static page => page.Search; return NamedInXaml.BindTwoWay(getSearch, source: this);",
		"return NamedInXaml.BindTwoWay(static (ProfilePage page) => page.Search, source: AddedByAGenerator);",
		"return NamedInXaml.BindTwoWay(static (ProfilePage page) => page.AddedByAGenerator.Search, source: this);"
	];

	[TestCaseSource(nameof(writtenCalls))]
	[TestCaseSource(nameof(writtenCallsOfAGeneratedControlProperty))]
	public async Task BindTwoWay_GeneratedCodeWritesTheOwnSetter_ReportsNothing(string call)
	{
		// Act
		var result = await GenerateAnalyzeAndEdit(call);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(result.IsEditWritten, Is.True);
			Assert.That(result.BuildMessages, Is.Empty);
			Assert.That(result.EditorMessages, Is.Empty);
		}
	}

	[TestCaseSource(nameof(onlyReadCalls))]
	public async Task BindTwoWay_CallThatTheGeneratorCannotRead_ReportsMCTM012(string call)
	{
		// Act
		var result = await GenerateAnalyzeAndEdit(call);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(result.IsEditWritten, Is.False);
			Assert.That(result.BuildMessages, Is.EqualTo([GetNotGeneratedMessage(call)]));
			Assert.That(result.EditorMessages, Is.EqualTo(result.BuildMessages));
		}
	}

	[TestCaseSource(nameof(writtenCalls))]
	[TestCaseSource(nameof(writtenCallsOfAGeneratedControlProperty))]
	public async Task BindTwoWay_ProjectWithoutTheInterceptorsNamespace_ReportsMCTM012(string call)
	{
		// Act
		var result = await GenerateAnalyzeAndEdit(call, hasInterceptorsNamespace: false);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(result.IsEditWritten, Is.False);
			Assert.That(result.BuildMessages, Is.EqualTo([GetNotGeneratedMessage(call)]));
			Assert.That(result.EditorMessages, Is.EqualTo(result.BuildMessages));
		}
	}

	[TestCaseSource(nameof(writtenCalls))]
	[TestCaseSource(nameof(onlyReadCalls))]
	public async Task Bind_OwnSetterWithoutASetterArgument_AdvisesBindTwoWayExactlyWhereItWouldWrite(string bindTwoWayCall)
	{
		// Arrange
		var bindCall = bindTwoWayCall.Replace("BindTwoWay", "Bind", StringComparison.Ordinal).Replace("sourceProperty:", "getter:", StringComparison.Ordinal);

		// Act
		var bind = await GenerateAnalyzeAndEdit(bindCall);
		var bindTwoWay = await GenerateAnalyzeAndEdit(bindTwoWayCall);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(bind.IsEditWritten, Is.False);
			Assert.That(bind.BuildMessages, Has.Length.EqualTo(1));
			Assert.That(bind.BuildMessages[0], Does.StartWith("MCTM010: ").And.EndsWith(bindTwoWay.IsEditWritten
				? "Use BindTwoWay, pass a setter, or only read with mode: BindingMode.OneWay."
				: "Pass a setter, or only read with mode: BindingMode.OneWay."));
			Assert.That(bind.EditorMessages, Is.EqualTo(bind.BuildMessages));
		}
	}

	[Test]
	public async Task Bind_TwoWayOnAPropertyThatAnotherGeneratorAdds_AdvisesBindTwoWay()
	{
		// Act
		var result = await GenerateAnalyzeAndEdit("return new RatingEntry().Bind(RatingEntry.AddedTextProperty, static (ProfilePage page) => page.Search, mode: BindingMode.TwoWay, source: this);");

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(result.IsEditWritten, Is.False);
			Assert.That(result.BuildMessages, Has.Length.EqualTo(1));
			Assert.That(result.BuildMessages[0], Does.StartWith("MCTM010: ").And.EndsWith("Use BindTwoWay, pass a setter, or only read with mode: BindingMode.OneWay."));
			Assert.That(result.EditorMessages, Is.EqualTo(result.BuildMessages));
		}
	}

	[TestCase("return new Entry().BindTwoWay(static (ProfilePage page) => page.GetOnly, source: this);", "'GetOnly': it has no setter")]
	[TestCase("return new Entry().BindTwoWay(static (ProfilePage page) => page.Init, source: this);", "'Init': its setter is init-only")]
	[TestCase("return new Entry().BindTwoWay(static (SearchViewModel vm) => vm.Query, source: new SearchViewModel());", "'Query': its setter is private")]
	[TestCase("return new Entry().BindTwoWay(static (ProfilePage page) => page.ViewModel.Query, source: this);", "'Query': its setter is private")]
	[TestCase("return new Entry().BindTwoWay(static (Library.BasePage page) => page.Status, source: this);", "'Status': the build sees no setter that this code can use")]
	public async Task BindTwoWay_SetterThatTheCallingClassCannotUse_SaysSo(string call, string problem)
	{
		// Act
		var result = await GenerateAnalyzeAndEdit(call);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(result.IsEditWritten, Is.False);
			Assert.That(result.BuildMessages, Has.Length.EqualTo(1));
			Assert.That(result.BuildMessages[0], Does.StartWith("MCTM012: ").And.EndsWith($"{problem}. Give it a setter that this code can use, or use Bind to only read it."));
			Assert.That(result.EditorMessages, Is.EqualTo(result.BuildMessages));
		}
	}

	[Test]
	public async Task BindTwoWay_AfterTheMCTM007FixCallsAGeneratedMethod_StillWritesTheOwnSetter()
	{
		// Arrange
		const string initializerCall = "return new RatingEntry { Stars = 3 }.BindTwoWay(static (ProfilePage page) => page.Search, source: this);";
		const string fixedCall = "return new RatingEntry().Stars(3).BindTwoWay(static (ProfilePage page) => page.Search, source: this);";
		using var workspace = await ObjectInitializerWorkspace.CreateAsync(
			SourceText.From(CreatePage(initializerCall)),
			SourceText.From(basePage),
			SourceText.From("global using global::Microsoft.Maui.Controls;"));
		await ObjectInitializerWorkspace.AddGeneratedDocumentsAsync(workspace, new GenerateMarkupExtensionsGenerator());

		// Act
		await ObjectInitializerWorkspace.FixAllAsync(workspace);
		var fixedPage = await workspace.CurrentSolution.Projects.Single().Documents.First().GetTextAsync(TestContext.CurrentContext.CancellationToken);
		var result = await GenerateAnalyzeAndEdit(fixedCall);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(fixedPage.ToString(), Does.Contain(fixedCall));
			Assert.That(result.IsEditWritten, Is.True);
			Assert.That(result.BuildMessages, Is.Empty);
		}
	}

	static string GetNotGeneratedMessage(string call)
	{
		var (property, accessibility, advice) = call.Contains("page.Status", StringComparison.Ordinal)
			? ("Status", "protected", "Use Bind with a setter.")
			: ("Search", "private", "Use Bind with a setter, or make the setter public or internal.");

		return $"MCTM012: BindTwoWay can't write to '{property}': its setter is {accessibility}, and Markup can't generate code for this call to use it. {advice}";
	}

	async Task<(bool IsEditWritten, string[] BuildMessages, string[] EditorMessages)> GenerateAnalyzeAndEdit(string call, bool hasInterceptorsNamespace = true)
	{
		DispatcherProvider.SetCurrent(new MockDispatcherProvider());
		var cancellationToken = TestContext.CurrentContext.CancellationToken;
		var parseOptions = new CSharpParseOptions().WithFeatures(hasInterceptorsNamespace ? [new("InterceptorsNamespaces", "CommunityToolkit.Maui.Markup.Generated")] : []);
		var options = new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, optimizationLevel: optimizationLevel, nullableContextOptions: NullableContextOptions.Enable);
		var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
			.Split(Path.PathSeparator)
			.Where(static path => !Path.GetFileName(path).StartsWith("CommunityToolkit.Maui.Markup.", StringComparison.Ordinal) || Path.GetFileName(path) is "CommunityToolkit.Maui.Markup.dll")
			.Select(static path => MetadataReference.CreateFromFile(path))
			.ToArray();

		var library = CSharpCompilation.Create(
			"Library",
			[Parse(basePage, "/library/BasePage.cs")],
			references,
			options);
		using var libraryImage = Emit(library);

		var app = CSharpCompilation.Create(
			"Sample",
			[
				Parse(CreatePage(call), "/app/ProfilePage.cs"),
				// The SDK's implicit usings, which every generator sees.
				Parse("global using global::Microsoft.Maui.Controls;", "/app/obj/Sample.GlobalUsings.g.cs")
			],
			[.. references, MetadataReference.CreateFromImage(libraryImage.ToArray())],
			options);

		CSharpGeneratorDriver.Create([new TypedBindGenerator().AsSourceGenerator(), new GenerateMarkupExtensionsGenerator().AsSourceGenerator()], parseOptions: parseOptions)
			.RunGeneratorsAndUpdateCompilation(app, out var generated, out _, cancellationToken);

		var build = generated.AddSyntaxTrees(Parse(addedByAnotherGenerator, "/app/obj/generated/Microsoft.Maui.Controls.SourceGen/Microsoft.Maui.Controls.SourceGen.XamlGenerator/ProfilePage.xaml.sg.cs"));
		// The generator adds its interceptors only when the app is built.
		var editor = build.RemoveSyntaxTrees(build.SyntaxTrees.Where(static tree => tree.FilePath.Contains("TypedBinds.", StringComparison.Ordinal)));
		using var appImage = Emit(build);

		return (IsEditWritten(libraryImage, appImage), await GetMessages(build), await GetMessages(editor));

		SyntaxTree Parse(string code, string path) => CSharpSyntaxTree.ParseText(code, parseOptions, path, Encoding.UTF8, cancellationToken);

		MemoryStream Emit(Compilation compilation)
		{
			var image = new MemoryStream();
			var result = compilation.Emit(image, cancellationToken: cancellationToken);
			Assert.That(result.Success, Is.True, () => string.Join(Environment.NewLine, result.Diagnostics));
			image.Position = 0;

			return image;
		}

		async Task<string[]> GetMessages(Compilation compilation)
		{
			var diagnostics = await compilation.WithAnalyzers([new TypedBindingWriteBackAnalyzer()]).GetAnalyzerDiagnosticsAsync(cancellationToken);

			return [.. diagnostics.Select(static diagnostic => $"{diagnostic.Id}: {diagnostic.GetMessage(CultureInfo.InvariantCulture)}")];
		}
	}

	static bool IsEditWritten(Stream libraryImage, Stream appImage)
	{
		var loadContext = new AssemblyLoadContext("Sample", isCollectible: true);
		libraryImage.Position = 0;
		loadContext.LoadFromStream(libraryImage);
		var isEditWritten = loadContext.LoadFromStream(appImage).GetType("Sample.ProfilePage")!.GetMethod("IsEditWritten")!.CreateDelegate<Func<bool>>()();
		loadContext.Unload();

		return isEditWritten;
	}

	const string basePage = "namespace Library { public class BasePage : Microsoft.Maui.Controls.ContentPage { public string? Status { get; protected set; } } }";

	// Markup's generator doesn't see what another one adds, such as the property for an x:Name or the field of a bindable property.
	const string addedByAnotherGenerator =
		"""
		namespace Sample;

		partial class ProfilePage
		{
			public ProfilePage AddedByAGenerator => this;
			public Microsoft.Maui.Controls.Entry NamedInXaml { get; } = new();
		}

		partial class RatingEntry
		{
			public static readonly Microsoft.Maui.Controls.BindableProperty AddedTextProperty = Microsoft.Maui.Controls.Entry.TextProperty;
			public static readonly Microsoft.Maui.Controls.BindableProperty AddedPlaceholderProperty = Microsoft.Maui.Controls.Entry.PlaceholderProperty;
		}
		""";

	static string CreatePage(string call) =>
		$$"""
		#nullable enable
		using System;
		using CommunityToolkit.Maui.Markup;
		using SamePage = Sample.ProfilePage;

		[assembly: GenerateMarkupExtensions(typeof(Sample.RatingEntry))]

		namespace Sample
		{
			public partial class ProfilePage : Library.BasePage
			{
				public string? Search { get; private set; }
				public string? Init { get; init; }
				public string? GetOnly { get; }
				public ProfilePage Self => this;
				public SearchViewModel ViewModel { get; } = new();

				public static bool IsEditWritten()
				{
					var page = new ProfilePage();
					page.BindingContext = page;
					var entry = page.CreateEntry();
					page.Content = entry;
					entry.Text = "typed";

					return page.Search is "typed" || page.Status is "typed" || page.ViewModel.Query is "typed";
				}

				Entry CreateEntry()
				{
					{{call}}
				}
			}

			public class SearchViewModel
			{
				public string? Query { get; private set; }
			}

			public partial class RatingEntry : Entry
			{
				public static readonly BindableProperty StarsProperty = BindableProperty.Create(nameof(Stars), typeof(int), typeof(RatingEntry), 0);

				public int Stars
				{
					get => (int)GetValue(StarsProperty);
					set => SetValue(StarsProperty, value);
				}
			}
		}
		""";
}