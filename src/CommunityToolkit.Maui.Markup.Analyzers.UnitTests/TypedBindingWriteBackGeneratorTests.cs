using System.Collections.Immutable;
using System.Globalization;
using CommunityToolkit.Maui.Markup.SourceGenerators;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

/// <summary>MCTM010 is silent about a setter that only the calling class can use exactly when the source generator writes back for the call.</summary>
[TestFixture]
public class TypedBindingWriteBackGeneratorTests
{
	const string bindSearch = "new Entry().Bind(Entry.TextProperty, static (ProfilePage page) => page.Search, source: this);";

	// What another source generator adds, which Markup's generator doesn't see
	const string otherGeneratorSource =
		"""
		namespace Sample;

		partial class ProfilePage
		{
			public ProfilePage Companion => this;
			public Microsoft.Maui.Controls.Entry CompanionEntry { get; } = new();
		}
		""";

	[TestCase(bindSearch)]
	[TestCase("new Entry().Bind(static (ProfilePage page) => page.Search, source: this);")]
	[TestCase("new Entry().Bind<Entry, ProfilePage, string>(Entry.TextProperty, page => page.Search, source: this);")]
	[TestCase("new Button().BindCommand(static (ProfilePage page) => page.Save, source: this, parameterGetter: static (ProfilePage page) => page.Search, parameterSource: this, parameterBindingMode: BindingMode.TwoWay);")]
	[TestCase("new Entry().Bind(Entry.TextProperty, static (ProfilePage page) => page.Self.Search, source: this);")]
	[TestCase("new RatingEntry().Bind(Entry.TextProperty, static (ProfilePage page) => page.Search, source: this).Stars(3);")]
	public async Task Bind_TheGeneratorUsesTheOwnClassSetter_ReportsNothing(string statement)
	{
		// Act
		var result = await Analyze(statement);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(result.DoesGeneratorWrite, Is.True);
			Assert.That(result.BuildMessages, Is.Empty);
			Assert.That(result.EditorMessages, Is.Empty);
		}
	}

	[TestCase("Entry? entry = new(); entry?.Bind(Entry.TextProperty, static (ProfilePage page) => page.Search, source: this);")]
	[TestCase("new Entry().Bind(Entry.TextProperty, static (AliasedPage page) => page.Search, source: this);")]
	[TestCase("Expression<Func<ProfilePage, string?>> getSearch = static page => page.Search; new Entry().Bind(Entry.TextProperty, getSearch, source: this);")]
	[TestCase("BindingSource<ProfilePage>? source = this; new Entry().Bind(Entry.TextProperty, page => page.Search, source: source);")]
	[TestCase("new RatingEntry().Stars(3).Bind(Entry.TextProperty, static (ProfilePage page) => page.Search, source: this);")]
	[TestCase("var entry = new RatingEntry().Stars(3); entry.Bind(Entry.TextProperty, static (ProfilePage page) => page.Search, source: this);")]
	[TestCase("new Entry().Bind(Entry.TextProperty, static (ProfilePage page) => page.Search, source: Companion);")]
	[TestCase("CompanionEntry.Bind(Entry.TextProperty, static (ProfilePage page) => page.Search, source: this);")]
	[TestCase("new Entry().Bind(Entry.TextProperty, static (ProfilePage page) => page.Companion.Search, source: this);")]
	public async Task Bind_TheGeneratorDoesNotWriteTheOwnClassSetter_ReportsMCTM010(string statement)
	{
		// Act
		var result = await Analyze(statement);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(result.DoesGeneratorWrite, Is.False);
			Assert.That(result.BuildMessages, Is.EqualTo([GetNotGeneratedMessage("ProfilePage.Search")]));
			Assert.That(result.EditorMessages, Is.EqualTo(result.BuildMessages));
		}
	}

	[Test]
	public async Task BindCommand_OnlyTheCommandGetterIsGenerated_ReportsTheParameterGetter()
	{
		// Act
		var result = await Analyze("Expression<Func<ProfilePage, string?>> getSearch = static page => page.Search; new Button().BindCommand(static (ProfilePage page) => page.OwnSave, source: this, commandBindingMode: BindingMode.TwoWay, parameterGetter: getSearch, parameterSource: this, parameterBindingMode: BindingMode.TwoWay);");

		// Assert
		Assert.That(result.BuildMessages, Has.Length.EqualTo(1).And.Some.Contain("ProfilePage.Search").And.Some.Contain("pass a parameterSetter"));
	}

	[Test]
	public async Task Bind_TheGeneratorWritesAProtectedSetterOfAnotherAssembly_ReportsNothing()
	{
		// Act
		var result = await Analyze("new Entry().Bind(Entry.TextProperty, static (ProfilePage page) => page.Status, source: this);");

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(result.DoesGeneratorWrite, Is.True);
			Assert.That(result.BuildMessages, Is.Empty);
			Assert.That(result.EditorMessages, Is.Empty);
		}
	}

	[Test]
	public async Task Bind_TheGeneratorDoesNotWriteAProtectedSetterOfAnotherAssembly_ReportsMCTM010()
	{
		// Act
		var result = await Analyze("Entry? entry = new(); entry?.Bind(Entry.TextProperty, static (ProfilePage page) => page.Status, source: this);");

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(result.DoesGeneratorWrite, Is.False);
			Assert.That(result.BuildMessages, Is.EqualTo([GetNotGeneratedMessage("BasePage.Status")]));
			Assert.That(result.EditorMessages, Is.EqualTo(result.BuildMessages));
		}
	}

	[TestCase(LanguageVersion.CSharp10, true)]
	[TestCase(LanguageVersion.Preview, false)]
	public async Task Bind_TheProjectCannotUseTheGenerator_ReportsMCTM010(LanguageVersion languageVersion, bool hasInterceptorsNamespace)
	{
		// Act
		var result = await Analyze(bindSearch, languageVersion, hasInterceptorsNamespace);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(result.DoesGeneratorWrite, Is.False);
			Assert.That(result.BuildMessages, Is.EqualTo([GetNotGeneratedMessage("ProfilePage.Search")]));
			Assert.That(result.EditorMessages, Is.EqualTo(result.BuildMessages));
		}
	}

	[TestCase("new Entry().Bind(Entry.TextProperty, static (ProfilePage page) => page.Id, source: this);", "ProfilePage.Id")]
	[TestCase("new Entry().Bind(Entry.TextProperty, static (ProfilePage page) => page.Name, source: this);", "ProfilePage.Name")]
	[TestCase("new Entry().Bind(Entry.TextProperty, static (PageViewModel vm) => vm.Email);", "PageViewModel.Email")]
	public async Task Bind_TheCallingClassCannotUseASetter_SaysMarkupCannotWriteTheMember(string statement, string memberName)
	{
		// Act
		var result = await Analyze(statement);

		// Assert
		Assert.That(result.BuildMessages, Is.EqualTo([$"This binding should write back, but Markup can't write to {memberName}, so the control only shows the value. To write back, pass a setter. To only read, use mode: BindingMode.OneWay."]));
	}

	static string GetNotGeneratedMessage(string memberName)
		=> $"This binding should write back, but Markup can't use the setter of {memberName} in this call, although this class can, so the control only shows the value. To write back, pass a setter. To only read, use mode: BindingMode.OneWay.";

	static async Task<(bool DoesGeneratorWrite, string[] BuildMessages, string[] EditorMessages)> Analyze(string statement, LanguageVersion languageVersion = LanguageVersion.Preview, bool hasInterceptorsNamespace = true)
	{
		var cancellationToken = TestContext.CurrentContext.CancellationToken;
		var parseOptions = new CSharpParseOptions(languageVersion);
		if (hasInterceptorsNamespace)
		{
			parseOptions = parseOptions.WithFeatures([new("InterceptorsNamespaces", "CommunityToolkit.Maui.Markup.Generated")]);
		}

		var source =
			$$"""
			#nullable enable
			using System;
			using System.Linq.Expressions;
			using System.Windows.Input;
			using CommunityToolkit.Maui.Markup;
			using AliasedPage = Sample.ProfilePage;

			[assembly: GenerateMarkupExtensions(typeof(Sample.RatingEntry))]

			namespace Sample
			{
				partial class ProfilePage : Library.BasePage
				{
					public string? Search { get; private set; }
					public new string? Id { get; init; }
					public string Name { get; } = "";
					public ICommand? Save { get; set; }
					public ICommand? OwnSave { get; private set; }
					public ProfilePage Self => this;

					void Create()
					{
						{{statement}}
					}
				}

				public class PageViewModel
				{
					public string? Email { get; private set; }
				}

				public class RatingEntry : Entry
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

		var references = await TestReferenceAssemblies.Current.ResolveAsync(LanguageNames.CSharp, cancellationToken);
		MetadataReference[] appReferences =
		[
			.. references,
			.. new[]
			{
				typeof(Microsoft.Maui.Controls.Application),
				typeof(Microsoft.Maui.IView),
				typeof(Microsoft.Maui.Graphics.Color),
				typeof(CommunityToolkit.Maui.Markup.TypedBindingExtensions)
			}.Select(static type => MetadataReference.CreateFromFile(type.Assembly.Location))
		];
		var library = CSharpCompilation.Create(
			"Library",
			[CSharpSyntaxTree.ParseText("#nullable enable\nnamespace Library { public class BasePage : Microsoft.Maui.Controls.ContentPage { public string? Status { get; protected set; } } }", parseOptions, "/library/BasePage.cs", System.Text.Encoding.UTF8, cancellationToken)],
			appReferences,
			new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
		using var libraryImage = new MemoryStream();
		Assert.That(library.Emit(libraryImage, cancellationToken: cancellationToken).Success, Is.True);

		var input = CSharpCompilation.Create(
			"Sample",
			[
				CSharpSyntaxTree.ParseText(source, parseOptions, "/app/ProfilePage.cs", System.Text.Encoding.UTF8, cancellationToken),
				// The SDK's implicit usings, which every generator sees
				CSharpSyntaxTree.ParseText("global using global::Microsoft.Maui.Controls;", parseOptions, "/app/obj/Sample.GlobalUsings.g.cs", System.Text.Encoding.UTF8, cancellationToken)
			],
			[.. appReferences, MetadataReference.CreateFromImage(libraryImage.ToArray())],
			new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

		CSharpGeneratorDriver.Create([new TypedBindGenerator().AsSourceGenerator(), new GenerateMarkupExtensionsGenerator().AsSourceGenerator()], parseOptions: parseOptions)
			.RunGeneratorsAndUpdateCompilation(input, out var output, out _, cancellationToken);

		var build = output.AddSyntaxTrees(CSharpSyntaxTree.ParseText(otherGeneratorSource, parseOptions, "/app/obj/generated/Microsoft.Maui.Controls.SourceGen/Microsoft.Maui.Controls.SourceGen.XamlGenerator/ProfilePage.xaml.sg.cs", System.Text.Encoding.UTF8, cancellationToken));
		var interceptors = build.SyntaxTrees.Where(static tree => tree.FilePath.Contains("TypedBinds.", StringComparison.Ordinal)).ToImmutableArray();

		// The editor's compilation has everything but the interceptors
		var editor = build.RemoveSyntaxTrees(interceptors);

		Assert.That(build.GetDiagnostics(cancellationToken).Where(static diagnostic => diagnostic.Severity is DiagnosticSeverity.Error), Is.Empty);

		return (
			interceptors.Any(tree => tree.ToString().Contains("isSetterAccessible: true", StringComparison.Ordinal)),
			await GetMessages(build),
			await GetMessages(editor));

		async Task<string[]> GetMessages(Compilation compilation)
		{
			var diagnostics = await compilation.WithAnalyzers([new TypedBindingWriteBackAnalyzer()]).GetAnalyzerDiagnosticsAsync(cancellationToken);

			return [.. diagnostics.Select(static diagnostic => diagnostic.GetMessage(CultureInfo.InvariantCulture))];
		}
	}
}