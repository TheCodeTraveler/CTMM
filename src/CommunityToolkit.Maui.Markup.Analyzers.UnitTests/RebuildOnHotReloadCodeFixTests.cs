using CommunityToolkit.Maui.Markup.SourceGenerators;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Testing;
using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.RebuildOnHotReloadAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.RebuildOnHotReloadCodeFixProvider>;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.RebuildOnHotReloadSources;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

[TestFixture]
public class RebuildOnHotReloadCodeFixTests
{
	[Test]
	public async Task NotPartialFix_MakesTheClassAndItsContainingTypesPartial()
	{
		// Arrange
		var source = Source("""
			public class Outer
			{
				[RebuildOnHotReload]
				public sealed class {|#0:Page|} : ContentPage
				{
					public Page() => Content = new Label();
				}
			}
			""");
		var fixedSource = Source("""
			public partial class Outer
			{
				[RebuildOnHotReload]
				public sealed partial class Page : ContentPage
				{
					public Page() => Content = new Label();
				}
			}
			""");

		// Act & Assert
		await VerifyFixAsync(source, fixedSource, Expected("NotPartial", 0, "Page", "Page"));
	}

	[Test]
	public async Task NotPartialFix_ChangesEveryFileOfTheClass()
	{
		// Arrange
		var page = Source("[RebuildOnHotReload] class {|#0:Page|} : ContentPage { }");
		var constructor = "using Microsoft.Maui.Controls;\nnamespace Demo;\nclass Page { public Page() => Content = new Label(); }";
		var fixedPage = Source("[RebuildOnHotReload] partial class Page : ContentPage { }");
		var fixedConstructor = "using Microsoft.Maui.Controls;\nnamespace Demo;\npartial class Page { public Page() => Content = new Label(); }";
		var test = new Test
		{
			TestCode = page,
			FixedCode = fixedPage,
			CompilerDiagnostics = CompilerDiagnostics.None
		};
		test.TestState.Sources.Add(constructor);
		test.FixedState.Sources.Add(fixedConstructor);
		test.ExpectedDiagnostics.Add(Expected("NotPartial", 0, "Page", "Page"));

		// Act
		await test.RunAsync(TestContext.CurrentContext.CancellationToken);

		// Assert
		await AssertGetsRebuildAsync(fixedPage, fixedConstructor);
	}

	[Test]
	public async Task NotPartialFix_FixesEveryClassAtOnce()
	{
		// Arrange
		var source = Source("""
			class Outer
			{
				[RebuildOnHotReload] public class {|#0:First|} : ContentPage { public First() => Content = new Label(); }
				[RebuildOnHotReload] public class {|#1:Second|} : ContentPage { public Second() => Content = new Label(); }
			}
			""");
		var fixedSource = Source("""
			partial class Outer
			{
				[RebuildOnHotReload] public partial class First : ContentPage { public First() => Content = new Label(); }
				[RebuildOnHotReload] public partial class Second : ContentPage { public Second() => Content = new Label(); }
			}
			""");

		// Act & Assert
		await VerifyFixAsync(source, fixedSource, Expected("NotPartial", 0, "First", "First"), Expected("NotPartial", 1, "Second", "Second"));
	}

	[Test]
	public async Task FileLocalFix_RemovesFile()
	{
		// Arrange
		var source = Source("""
			[RebuildOnHotReload]
			file partial class {|#0:Page|} : ContentPage
			{
				public Page() => Content = new Label();
			}
			""");
		var fixedSource = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				public Page() => Content = new Label();
			}
			""");

		// Act & Assert
		await VerifyFixAsync(source, fixedSource, Expected("FileLocalClass", 0, "Page"));
	}

	[Test]
	public async Task FileLocalFix_WithAnotherTypeOfThatName_IsNotOffered()
	{
		// Arrange
		var page = Source("[RebuildOnHotReload] file partial class {|#0:Page|} : ContentPage { public Page() => Content = new Label(); }");
		var other = "namespace Demo;\nclass Page { }";
		var test = new Test
		{
			TestCode = page,
			FixedCode = page
		};
		test.TestState.Sources.Add(other);
		test.FixedState.Sources.Add(other);
		test.ExpectedDiagnostics.Add(Expected("FileLocalClass", 0, "Page"));

		// Act & Assert
		await test.RunAsync(TestContext.CurrentContext.CancellationToken);
	}

	[Test]
	public async Task ParameterFix_KeepsEveryParameterInAField()
	{
		// Arrange
		var source = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				int clicks;

				public Page(string title, int count)
				{
					Title = title;
					var text = title + count;
					Content = new Label().Text({|#0:title|} + text + nameof(title));
				}
			}
			""");
		var fixedSource = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				int clicks;
				readonly string title;
				readonly int count;

				public Page(string title, int count)
				{
					this.title = title;
					this.count = count;
					Title = title;
					var text = this.title + this.count;
					Content = new Label().Text(this.title + text + nameof(title));
				}
			}
			""");

		// Act & Assert
		await VerifyFixAsync(source, fixedSource, Expected("ConstructorParameter", 0, "Page", "title"));
	}

	[Test]
	public async Task ParameterFix_TurnsAnExpressionBodyIntoABlock()
	{
		// Arrange
		var source = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				public Page(string title) => Content = new Label()
					.Text({|#0:title|});
			}
			""");
		var fixedSource = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				readonly string title;

				public Page(string title)
				{
					this.title = title;
					Content = new Label()
						.Text(this.title);
				}
			}
			""");

		// Act & Assert
		await VerifyFixAsync(source, fixedSource, Expected("ConstructorParameter", 0, "Page", "title"));
	}

	[Test]
	public async Task ParameterFix_FixesEveryClassAtOnce()
	{
		// Arrange
		var source = Source("""
			[RebuildOnHotReload]
			partial class First : ContentPage
			{
				public First(string title) => Content = new Label().Text({|#0:title|});
			}

			[RebuildOnHotReload]
			partial class Second : ContentPage
			{
				public Second(string title)
				{
					Content = new Label().Text({|#1:title|});
				}
			}
			""");
		var fixedSource = Source("""
			[RebuildOnHotReload]
			partial class First : ContentPage
			{
				readonly string title;

				public First(string title)
				{
					this.title = title;
					Content = new Label().Text(this.title);
				}
			}

			[RebuildOnHotReload]
			partial class Second : ContentPage
			{
				readonly string title;

				public Second(string title)
				{
					this.title = title;
					Content = new Label().Text(this.title);
				}
			}
			""");

		// Act & Assert
		await VerifyFixAsync(source, fixedSource, Expected("ConstructorParameter", 0, "First", "title"), Expected("ConstructorParameter", 1, "Second", "title"));
	}

	[TestCase("readonly object title = 1; public Page(string title) => Content = new Label().Text({|#0:title|});", TestName = "ParameterFix_WhenTheNameIsTaken_IsNotOffered")]
	[TestCase("public Page(string title) { title += \"a\"; Content = new Label().Text({|#0:title|}); }", TestName = "ParameterFix_WhenTheParameterChanges_IsNotOffered")]
	public async Task ParameterFix_ThatWouldChangeWhatTheAppDoes_IsNotOffered(string members)
	{
		// Act & Assert
		await VerifyNoCodeFixAsync(Source($"[RebuildOnHotReload] partial class Page : ContentPage {{ {members} }}"), Expected("ConstructorParameter", 0, "Page", "title"));
	}

	[Test]
	public async Task MoveFix_MovesTheContentIntoAMethod()
	{
		// Arrange
		var source = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				public Page()
				{
					Title = "a";
					// The label shows its BindingContext
					Content = new Label()
						.Invoke(static label => {|#0:label.SetBinding(Label.TextProperty, static (string text) => text)|});
				}
			}
			""");
		var fixedSource = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				public Page()
				{
					Title = "a";
					// The label shows its BindingContext
					Content = Build();
				}

				Label Build() => new Label()
					.Invoke(static label => label.SetBinding(Label.TextProperty, static (string text) => text));
			}
			""");

		// Act & Assert
		await VerifyFixAsync(source, fixedSource, Expected("SetBindingWithLambda", 0, "Page"));
	}

	[Test]
	[SetCulture("tr-TR")]
	public async Task MoveFix_TakesTheLocalsAndKeepsTheParameters()
	{
		// Arrange
		var source = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				readonly string _vm;

				public Page(string vm, string title)
				{
					_vm = vm;
					// Only the UI uses it
					var label = new Label().Text(vm + title);
					Content = label.Invoke(x => {|#0:x.SetBinding(Label.TextProperty, static (string text) => text)|});
				}

				void Build() { }
			}
			""");
		var fixedSource = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				readonly string _vm;
				readonly string title;

				public Page(string vm, string title)
				{
					this.title = title;
					_vm = vm;
					Content = Build1();
				}

				Label Build1()
				{
					// Only the UI uses it
					var label = new Label().Text(this._vm + this.title);
					return label.Invoke(x => x.SetBinding(Label.TextProperty, static (string text) => text));
				}

				void Build() { }
			}
			""");

		// Act & Assert
		await VerifyFixAsync(source, fixedSource, Expected("SetBindingWithLambda", 0, "Page"));
	}

	[Test]
	public async Task MoveFix_MovesAnIfIntoAMethod()
	{
		// Arrange
		var source = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				public Page(bool isLarge)
				{
					if (isLarge)
					{
						Content = new Label().Invoke(static x => {|#0:x.SetBinding(Label.TextProperty, static (string text) => text)|});
					}
				}
			}
			""");
		var fixedSource = Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				readonly bool isLarge;

				public Page(bool isLarge)
				{
					this.isLarge = isLarge;
					Build();
				}

				void Build()
				{
					if (this.isLarge)
					{
						Content = new Label().Invoke(static x => x.SetBinding(Label.TextProperty, static (string text) => text));
					}
				}
			}
			""");

		// Act & Assert
		await VerifyFixAsync(source, fixedSource, Expected("SetBindingWithLambda", 0, "Page"));
	}

	[TestCase("readonly Label label; public Page() => Content = new Label().Assign(out label).Invoke(static x => {|#0:x.SetBinding(Label.TextProperty, static (string text) => text)|});", TestName = "MoveFix_ThatAssignsAReadonlyField_IsNotOffered")]
	[TestCase("public Page(string title) { title += \"a\"; Content = new Label().Text(title).Invoke(static x => {|#0:x.SetBinding(Label.TextProperty, static (string text) => text)|}); }", TestName = "MoveFix_WhenTheParameterChanges_IsNotOffered")]
	public async Task MoveFix_ThatWouldNotCompileOrChangesWhatTheAppDoes_IsNotOffered(string members)
	{
		// Act & Assert
		await VerifyNoCodeFixAsync(Source($"[RebuildOnHotReload] partial class Page : ContentPage {{ {members} }}"), Expected("SetBindingWithLambda", 0, "Page"));
	}

	[TestCase("Label", "set;")]
	[TestCase("public Label", "private set;")]
	public async Task PrivateSetterFix_AddsASetterThatOnlyTheClassCanUse(string declaration, string setter)
	{
		// Arrange
		var source = Source($$"""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				{{declaration}} Header { get; }

				public Page() => Content = {|#0:Header|} = new Label();
			}
			""");
		var fixedSource = Source($$"""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				{{declaration}} Header { get; {{setter}} }

				public Page() => Content = Header = new Label();
			}
			""");

		// Act & Assert
		await VerifyFixAsync(source, fixedSource, Expected("GetOnlyPropertyAssigned", 0, "Page", "Header"));
	}

	[TestCase("SharedLocal", "public Page() { var label = new Label(); Content = {|#0:label|}; label.Text = \"a\"; }", "label")]
	[TestCase("ContentInsideOtherCode", "public Page() { try { {|#0:Content = new Label()|}; } catch (Exception) { } }", "")]
	[TestCase("DifferentContent", "public Page() { Content = new Label(); {|#0:Content = new Button()|}; }", "")]
	[TestCase("DifferentContent", "public Page(int count) => Content = new Label(); public Page(string name) => {|#0:Content = new Button()|};", "")]
	public async Task ReasonWithoutASafeFix_GetsNone(string reason, string members, string detail)
	{
		// Act & Assert
		await VerifyNoCodeFixAsync(Source($"[RebuildOnHotReload] partial class Page : ContentPage {{ {members} }}"), Expected(reason, 0, "Page", detail));
	}

	[Test]
	public async Task MoveFix_KeepsTheTextOfStringsAndNameof()
	{
		// Arrange
		var source = Source(""""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				readonly string _vm;

				public Page(string vm)
				{
					_vm = vm;
					Content = new Label()
						.Text(nameof(vm) + vm + @"first
					second")
						.Invoke(static x => {|#0:x.SetBinding(Label.TextProperty, static (string text) => text)|});
				}
			}
			"""");
		var fixedSource = Source(""""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				readonly string _vm;

				public Page(string vm)
				{
					_vm = vm;
					Content = Build();
				}

				Label Build() => new Label()
					.Text("vm" + this._vm + @"first
					second")
					.Invoke(static x => x.SetBinding(Label.TextProperty, static (string text) => text));
			}
			"""");

		// Act & Assert
		await VerifyFixAsync(source, fixedSource, Expected("SetBindingWithLambda", 0, "Page"));
	}

	[Test]
	public async Task MoveFix_KeepsTheLineEndingsAndSpacesOfTheFile()
	{
		// Arrange
		var source = WithSpacesAndCarriageReturns(Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				public Page(string title) => Content = new Label()
					.Text(title)
					.Invoke(static x => {|#0:x.SetBinding(Label.TextProperty, static (string text) => text)|});
			}
			"""));
		var fixedSource = WithSpacesAndCarriageReturns(Source("""
			[RebuildOnHotReload]
			partial class Page : ContentPage
			{
				readonly string title;

				public Page(string title)
				{
					this.title = title;
					Content = Build();
				}

				Label Build() => new Label()
					.Text(this.title)
					.Invoke(static x => x.SetBinding(Label.TextProperty, static (string text) => text));
			}
			"""));

		// Act & Assert
		await VerifyFixAsync(source, fixedSource, Expected("SetBindingWithLambda", 0, "Page"));

		static string WithSpacesAndCarriageReturns(string code) => code.Replace("\t", "    ", StringComparison.Ordinal).ReplaceLineEndings("\r\n");
	}

	[Test]
	public async Task NoContent_GetsNoFix()
	{
		// Act & Assert
		await VerifyNoCodeFixAsync(Source("[RebuildOnHotReload] partial class {|#0:Page|} : ContentPage { }"), Expected("NoContent", 0, "Page"));
	}

	// The testing library checks that the fixed code compiles and has no MCTM024 left
	static async Task VerifyFixAsync(string source, string fixedSource, params DiagnosticResult[] expected)
	{
		await VerifyCodeFixAsync(source, expected, fixedSource);
		await AssertGetsRebuildAsync(fixedSource);
	}

	// Compiles the sources as a Debug app does, with the real source generator
	static async Task AssertGetsRebuildAsync(params string[] sources)
	{
		var cancellationToken = TestContext.CurrentContext.CancellationToken;
		var test = new Test();
		var references = await test.ReferenceAssemblies.ResolveAsync(LanguageNames.CSharp, cancellationToken);
		var parseOptions = new CSharpParseOptions(LanguageVersion.Preview, preprocessorSymbols: ["DEBUG"]);
		var compilation = CSharpCompilation.Create(
			"App",
			sources.Select(source => CSharpSyntaxTree.ParseText(source, parseOptions, cancellationToken: cancellationToken)),
			[.. references, .. test.TestState.AdditionalReferences],
			new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

		CSharpGeneratorDriver.Create([new RebuildOnHotReloadGenerator().AsSourceGenerator()], parseOptions: parseOptions).RunGeneratorsAndUpdateCompilation(compilation, out var output, out _, cancellationToken);

		var attributedClasses = output.GetSymbolsWithName(static _ => true, SymbolFilter.Type, cancellationToken)
			.OfType<INamedTypeSymbol>()
			.Where(static type => type.GetAttributes().Any(static attribute => attribute.AttributeClass?.Name is "RebuildOnHotReloadAttribute"))
			.ToList();

		Assert.Multiple(() =>
		{
			Assert.That(output.GetDiagnostics(cancellationToken).Where(static diagnostic => diagnostic.Severity is DiagnosticSeverity.Error), Is.Empty);
			Assert.That(attributedClasses, Is.Not.Empty);
			Assert.That(attributedClasses.Select(static type => type.AllInterfaces.Any(static implemented => implemented.Name is "__IRebuildOnHotReload")), Has.All.True);
		});
	}
}
