using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests;

[TestFixture]
class TypedBindNothingGeneratedTests
{
	const string throughAnotherObject = "new Label().Bind(Label.TextProperty, static (Model m) => m.Item.Name)";

	// Every call here keeps the run-time path, with the same result
	[TestCase("new Label().Bind(Label.TextProperty, static (Model m) => m.Title)", TestName = "OneProperty")]
	[TestCase("new Label().Bind(Label.TextProperty, static (Model m) => m.Title, source: model)", TestName = "OnePropertyOfASource")]
	[TestCase("new Entry().BindTwoWay(Entry.TextProperty, static (Model m) => m.Title)", TestName = "OnePropertyBoundTwoWay")]
	[TestCase("new Label().Bind(Label.TextProperty, static (Model m) => m)", TestName = "IdentityGetter")]
	[TestCase("new Label().Bind(Label.TextProperty, static (Model m) => m.Items[0].Name)", TestName = "Indexer")]
	[TestCase("new Label().Bind(Label.TextProperty, static (Model m) => m.Item.Name + \"!\")", TestName = "GetterWithLogic")]
	[TestCase("new Label().Bind(Label.TextProperty, Getter)", TestName = "GetterInAVariable")]
	[TestCase("new Label().Bind(Label.TextProperty, (Model m) => model.Item.Name)", TestName = "CapturedVariable")]
	[TestCase("new[] { model }.Select(outer => new Label().Bind(Label.TextProperty, (Model m) => outer.Item.Name)).ToList()", TestName = "ParameterOfAnOuterLambda")]
	[TestCase("new Label().Bind(Label.TextProperty, static (Model m) => m.Title, convert: static (string? title) => title!.Length.ToString())", TestName = "ConverterThatReadsTwoMembers")]
	[TestCase("new Label().Bind(Label.TextProperty, static (string text) => text.Length.Missing)", TestName = "CallThatDoesNotCompile")]
	public void CallThatKeepsTheRunTimePath_GeneratesNothing(string call)
	{
		// Arrange
		var source = App(
			$$"""
			public static class Calls
			{
				static readonly System.Linq.Expressions.Expression<Func<Model, string>> Getter = static m => m.Item.Name;

				public static void Make(Model model)
				{
					_ = {{call}};
				}
			}
			""");

		// Act
		var (_, sources) = TypedBindHost.Run(source);

		// Assert
		Assert.That(sources, Is.Empty);
	}

	// Only BindTwoWay writes without a setter, so every other method has nothing to gain from knowing that the class can use its own
	[TestCase("new Entry().Bind(Entry.TextProperty, static (Page page) => page.Search, mode: BindingMode.TwoWay, source: this)", TestName = "OwnPrivateSetterOfABind")]
	[TestCase("new Button().BindCommand(static (Page page) => page.Save, mode: BindingMode.TwoWay, source: this)", TestName = "OwnPrivateSetterOfACommand")]
	[TestCase("new Label().BindTapGesture(static (Page page) => page.Save, mode: BindingMode.TwoWay, source: this)", TestName = "OwnPrivateSetterOfAGesture")]
	public void OwnPrivateSetterOfACallThatOnlyReads_GeneratesNothing(string call)
	{
		// Arrange
		var source = App(
			$$"""
			public class Page : ContentPage
			{
				public string Search { get; private set; } = "";

				public ICommand Save { get; private set; } = new Command(() => { });

				public object Make() => {{call}};
			}
			""");

		// Act
		var (output, sources) = TypedBindHost.Run(source);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(TypedBindHost.GetProblems(output), Is.Empty);
			Assert.That(sources, Is.Empty);
		}
	}

	// The control's type is unknown to Markup's generator, and there is nothing that generated code would do for these calls
	[TestCase("SearchEntry.Bind(Entry.TextProperty, static (Page page) => page.Search, mode: BindingMode.TwoWay, source: this)", TestName = "BindOfAControlNamedInXaml")]
	[TestCase("SearchEntry.Bind(Entry.TextProperty, static (Page page) => page.Place.Name, source: this)", TestName = "NestedGetterOfAControlNamedInXaml")]
	[TestCase("SearchEntry.BindTwoWay(Entry.TextProperty, static (Page page) => page.Title2, source: this)", TestName = "PublicSetterOfAControlNamedInXaml")]
	[TestCase("SearchEntry.BindTwoWay(Entry.TextProperty, static (Page page) => page.Place.Name, source: this)", TestName = "NestedPublicSetterOfAControlNamedInXaml")]
	public void CallOnAControlThatAnotherGeneratorAdds_GainsNothing_GeneratesNothing(string call)
	{
		// Arrange
		var compilation = TypedBindHost.CreateCompilation(null, ("Cases.cs", TypedBindOtherGenerator.CreatePage($"{call}; return Search;")));

		// Act
		var (output, sources) = TypedBindHost.Run(compilation, otherGenerators: new TypedBindOtherGenerator().AsSourceGenerator());

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(TypedBindHost.GetProblems(output), Is.Empty);
			Assert.That(sources, Is.Empty);
		}
	}

	// An interceptor for Markup's method wouldn't compile where the call runs the app's own
	[Test]
	public void AppWithItsOwnBindTwoWay_ControlThatAnotherGeneratorAdds_GeneratesNothing()
	{
		// Arrange
		const string ownMethod =
			"""
			public static class AppExtensions
			{
				public static Entry BindTwoWay<TSource>(this Entry entry, System.Linq.Expressions.Expression<Func<Page, TSource>> sourceProperty, BindingSource<Page>? source = null) => entry;
			}
			""";
		var compilation = TypedBindHost.CreateCompilation(null, ("Cases.cs", TypedBindOtherGenerator.CreatePage("SearchEntry.BindTwoWay(static (Page page) => page.Search, source: this); return Search;", ownMethod)));

		// Act
		var (output, sources) = TypedBindHost.Run(compilation, otherGenerators: new TypedBindOtherGenerator().AsSourceGenerator());

		// Assert
		using (Assert.EnterMultipleScope())
		{
			// C# checks an interceptor only when it writes the assembly, so the diagnostics alone wouldn't show a wrong one
			Assert.That(TypedBindHost.Execute(output)["Edit"], Is.Empty);
			Assert.That(sources, Is.Empty);
		}
	}

	[TestCase("BindTwoWay", true)]
	[TestCase("Bind", false)]
	public void OwnPrivateSetterThroughAStruct_IsOnlyPassedOnByBindTwoWay(string methodName, bool isPassedOn)
	{
		// Arrange
		var source = App(
			$$"""
			public struct Place { public string Name { get; set; } }

			public class Page : ContentPage
			{
				public Place Place { get; private set; }

				public Entry Make() => new Entry().{{methodName}}(Entry.TextProperty, static (Page page) => page.Place.Name, source: this);
			}
			""");

		// Act
		var (output, sources) = TypedBindHost.Run(source);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(TypedBindHost.GetProblems(output), Is.Empty);
			Assert.That(sources.Single().SourceText.ToString().Contains("IsSetterAccessible = true", StringComparison.Ordinal), Is.EqualTo(isPassedOn));
		}
	}

	[TestCase("private", TestName = "PrivateNestedViewModel")]
	[TestCase("file", TestName = "FileLocalViewModel")]
	public void ViewModelThatCannotBeNamed_GeneratesNothing(string modifier)
	{
		// Arrange
		var viewModel = $"{modifier} class Hidden {{ public Item Item {{ get; }} = new(); }}";
		const string call = "public static Label Make() => new Label().Bind(Label.TextProperty, static (Hidden h) => h.Item.Name);";
		var source = App(modifier is "file"
			? $"{viewModel}\npublic static class Calls {{ {call} }}"
			: $"public static class Calls {{ {viewModel}\n{call} }}");

		// Act
		var (output, sources) = TypedBindHost.Run(source);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(TypedBindHost.GetProblems(output), Is.Empty);
			Assert.That(sources, Is.Empty);
		}
	}

	[Test]
	public void ViewModelThatIsATypeParameter_GeneratesNothing()
	{
		// Arrange
		var source = App(
			"""
			public static class Calls
			{
				public static Label Make<TModel>() where TModel : Model => new Label().Bind(Label.TextProperty, static (TModel m) => m.Item.Name);
			}
			""");

		// Act
		var (output, sources) = TypedBindHost.Run(source);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(TypedBindHost.GetProblems(output), Is.Empty);
			Assert.That(sources, Is.Empty);
		}
	}

	// Generated code for these getters wouldn't compile, or would leave out the cast
	[TestCase(
		"""
		public class ListPage<TModel> : ContentPage where TModel : Model, new()
		{
			public TModel Model { get; } = new();

			public Label Make() => new Label().Bind(Label.TextProperty, static (ListPage<TModel> page) => page.Model.Title, source: this);
		}
		""", TestName = "PageWithATypeParameter")]
	[TestCase(
		"""
		public class ListPage<TModel> : ContentPage
		{
			public class Row { public Item Item { get; } = new(); }

			public Label Make() => new Label().Bind(Label.TextProperty, static (Row row) => row.Item.Name);
		}
		""", TestName = "ClassNestedInAPageWithATypeParameter")]
	[TestCase(
		"""
		public class Page : ContentPage
		{
			readonly Row[] rows = [new()];

			public Label Make() => new Label().Bind(Label.TextProperty, static (Page page) => page.rows.Length, source: this);

			class Row;
		}
		""", TestName = "PrivateArrayOfAPrivateNestedClass")]
	[TestCase(
		"""
		public class Page : ContentPage
		{
			public object Current { get; } = new State();

			public Label Make() => new Label().Bind(Label.TextProperty, static (Page page) => ((State)page.Current).Title, source: this);

			class State : Model;
		}
		""", TestName = "CastToAPrivateNestedClass")]
	[TestCase(
		"""
		public class Order : Model { public Item Product { get; } = new(); }

		public static class Calls
		{
			public static Label Make() => new Label().Bind(Label.TextProperty, static (Model m) => ((Order)m).Product.Name);
		}
		""", TestName = "CastOnTheBindingContextItself")]
	public void GetterThatGeneratedCodeCannotRead_GeneratesNothing(string code)
	{
		// Arrange
		var source = App(code);

		// Act
		var (output, sources) = TypedBindHost.Run(source);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(TypedBindHost.GetProblems(output), Is.Empty);
			Assert.That(sources, Is.Empty);
		}
	}

	[Test]
	public void CapturedVariableInTheSecondGetter_IsNeverReadFromTheBindingContext()
	{
		// Arrange
		var source = App(
			"""
			public class Shop { public Item Item { get; } = new(); public ICommand Save { get; } = new Command(static () => { }); public Shop Self => this; }

			public static class Calls
			{
				public static Button Make(Shop outer) => new Button().BindCommand(static (Shop shop) => shop.Self.Save, parameterGetter: (Shop shop) => outer.Item.Name);
			}
			""");

		// Act
		var (output, sources) = TypedBindHost.Run(source);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(TypedBindHost.GetProblems(output), Is.Empty);
			Assert.That(sources.Single().SourceText.ToString(), Does.Contain("bindingContext.Self.Save").And.Not.Contain("bindingContext.Item.Name"));
		}
	}

	[Test]
	public void CallingClassNamedThroughAnAlias_IsNotTakenByTheSyntaxFilter()
	{
		// Arrange
		var source = App(
			"""
			public class Calls
			{
				public string Own { get; private set; } = "";

				public static Entry Make() => new Entry().BindTwoWay(Entry.TextProperty, static (Alias page) => page.Own, source: (Alias?)null);
			}
			""", "using Alias = Cases.Calls;");

		// Act
		var (output, sources) = TypedBindHost.Run(source);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(TypedBindHost.GetProblems(output), Is.Empty);
			Assert.That(sources, Is.Empty);
		}
	}

	[TestCase(
		"""
		public class Details { [System.Diagnostics.CodeAnalysis.Experimental("APP001")] public string Name { get; set; } = ""; }

		public class Page : ContentPage
		{
			public Details Details { get; } = new();

			#pragma warning disable APP001
			public Label Make() => new Label().Bind(Label.TextProperty, static (Page page) => page.Details.Name, source: this);
			#pragma warning restore APP001
		}
		""", TestName = "ExperimentalMemberWhoseDiagnosticIsTurnedOff")]
	[TestCase(
		"""
		public class Details { public string Name { [System.Diagnostics.CodeAnalysis.Experimental("APP001")] get; set; } = ""; }

		public class Page : ContentPage
		{
			public Details Details { get; } = new();

			#pragma warning disable APP001
			public Label Make() => new Label().Bind(Label.TextProperty, static (Page page) => page.Details.Name, source: this);
			#pragma warning restore APP001
		}
		""", TestName = "ExperimentalGetAccessorWhoseDiagnosticIsTurnedOff")]
	[TestCase(
		"""
		public class Details { [System.Diagnostics.CodeAnalysis.Experimental("APP001")] public virtual string Name { get; set; } = ""; }

		#pragma warning disable APP001
		public class SpecialDetails : Details { public override string Name { get; set; } = ""; }

		public class Page : ContentPage
		{
			public SpecialDetails Details { get; } = new();

			public Label Make() => new Label().Bind(Label.TextProperty, static (Page page) => page.Details.Name, source: this);
		}
		#pragma warning restore APP001
		""", TestName = "OverrideOfAnExperimentalMemberWhoseDiagnosticIsTurnedOff")]
	[TestCase(
		"""
		public class Details { [Obsolete("Use Title", error: true)] public string Name { get; set; } = ""; }

		public class Page : ContentPage
		{
			public Details Details { get; } = new();

			[Obsolete("Use MakeTitle")]
			public Label Make() => new Label().Bind(Label.TextProperty, static (Page page) => page.Details.Name, source: this);
		}
		""", TestName = "MemberObsoleteAsAnErrorInAnObsoleteMethod")]
	[TestCase(
		"""
		[Obsolete("Use NewCard", error: true)]
		public class OldCard : ContentView
		{
			public Item Item { get; } = new();

			public Label Make() => new Label().Bind(Label.TextProperty, static (OldCard card) => card.Item.Name, source: this);
		}
		""", TestName = "ClassObsoleteAsAnErrorThatBindsItself")]
	public void CodeThatOnlyTheAppsOwnFileCanUse_GeneratesNothing(string code)
	{
		// Arrange
		var source = App(code);

		// Act
		var (output, sources) = TypedBindHost.Run(source);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(TypedBindHost.GetProblems(output), Is.Empty);
			Assert.That(sources, Is.Empty);
		}
	}

	[TestCase("""[assembly: System.Diagnostics.CodeAnalysis.Experimental("LIB001")]""", "#pragma warning disable LIB001", "global", "Models", TestName = "ExperimentalLibrary")]
	[TestCase("", "extern alias models;", "models", "models::Models", TestName = "LibraryBehindAnExternAlias")]
	public void LibraryThatTheGeneratedFileCannotUse_GeneratesNothing(string assemblyAttribute, string firstLine, string alias, string libraryNamespace)
	{
		// Arrange
		var library = GeneratorTestHost.CreateCompilation("Models", [TypedBindHost.Parse(
			$$"""
			{{assemblyAttribute}}
			namespace Models;
			public class Details { public string Name { get; set; } = ""; }
			public class Person { public Details Details { get; } = new(); }
			""", "Models.cs")]);
		using var libraryImage = new MemoryStream();
		Assert.That(library.Emit(libraryImage).Success, Is.True);

		var compilation = TypedBindHost.CreateCompilation(null, ("Cases.cs",
			$$"""
			{{firstLine}}
			{{TypedBindHost.Usings}}

			namespace Cases;

			public static class Calls
			{
				public static Label Make() => new Label().Bind(Label.TextProperty, static ({{libraryNamespace}}.Person person) => person.Details.Name);
			}
			"""))
			.AddReferences(MetadataReference.CreateFromImage(libraryImage.ToArray(), MetadataReferenceProperties.Assembly.WithAliases([alias])));

		// Act
		var (output, sources) = TypedBindHost.Run(compilation);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(TypedBindHost.GetProblems(output), Is.Empty);
			Assert.That(sources, Is.Empty);
		}
	}

	// ReactiveUI's Bind is a public generic extension method with expression getters too
	[Test]
	public void BindOfAnotherLibrary_IsNeverIntercepted()
	{
		// Arrange
		var source = App(
			"""
			public static class OtherBindings
			{
				public static TView Bind<TView, TViewModel, TValue>(this TView view, TViewModel? viewModel, System.Linq.Expressions.Expression<Func<TViewModel, TValue>> getter) where TView : class where TViewModel : class => view;
			}

			public class Page : ContentPage
			{
				public Page Make() => this.Bind(new Model(), static (Model m) => m.Item.Name);
			}
			""");

		// Act
		var (output, sources) = TypedBindHost.Run(source);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(TypedBindHost.GetProblems(output), Is.Empty);
			Assert.That(sources, Is.Empty);
		}
	}

	[Test]
	public void ObsoleteSignature_IsNeverIntercepted()
	{
		// Arrange
		var source = App(
			"""
			public static class Calls
			{
				public static Label Make(Model model) => new Label().Bind(Label.TextProperty, m => m.Item.Name, source: model);
			}
			""");

		// Act
		var (output, sources) = TypedBindHost.Run(source);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(TypedBindHost.GetProblems(output), Has.Exactly(1).Contains("MCTM104"));
			Assert.That(sources, Is.Empty);
		}
	}

	[Test]
	public void ObsoleteSignatureWithATypedFirstGetter_IsNeverIntercepted()
	{
		// Arrange
		var source = App(
			"""
			public class Shop { public ICommand Save { get; } = new Command(static () => { }); public Shop Self => this; }

			public static class Calls
			{
				public static Button Make(Model model) => new Button().BindCommand(static (Shop shop) => shop.Self.Save, parameterGetter: m => m.Title, parameterSource: model);
			}
			""");

		// Act
		var (output, sources) = TypedBindHost.Run(source);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(TypedBindHost.GetProblems(output), Has.Exactly(1).Contains("MCTM104"));
			Assert.That(sources, Is.Empty);
		}
	}

	[TestCase("InterceptorsNamespaces", "", TestName = "NoNamespace")]
	[TestCase("InterceptorsNamespaces", "Microsoft.Maui.Controls.Generated;CommunityToolkit.Maui.Markup.Other", TestName = "OtherNamespaces")]
	[TestCase("InterceptorsNamespaces", "CommunityToolkit.Mau", TestName = "PartOfAName")]
	[TestCase("SomethingElse", "CommunityToolkit.Maui.Markup.Generated", TestName = "OtherFeature")]
	// The compiler rejects an interceptor for both of these
	[TestCase("InterceptorsNamespaces", "Other; CommunityToolkit.Maui.Markup.Generated", TestName = "SpaceBeforeTheName")]
	[TestCase("InterceptorsPreviewNamespaces", "CommunityToolkit.Maui.Markup.Generated", TestName = "PreviewFeatureAlone")]
	public void AppThatCannotUseTheInterceptors_GeneratesNothing(string featureName, string namespaces)
	{
		// Arrange
		var parseOptions = TypedBindHost.WithInterceptors(LanguageVersion.Preview, featureName, namespaces);
		var source = TypedBindHost.Usings +
			"""

			namespace Cases
			{
				public class Item { public string Name { get; set; } = ""; }

				public class Model { public Item Item { get; } = new Item(); }

				public static class Calls
				{
					public static Label Make() => new Label().Bind(Label.TextProperty, static (Model m) => m.Item.Name);
				}
			}
			""";

		// Act
		var (output, sources) = TypedBindHost.Run(source, parseOptions);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(TypedBindHost.GetProblems(output), Is.Empty);
			Assert.That(sources, Is.Empty);
		}
	}

	[TestCase("Other;CommunityToolkit.Maui.Markup.Generated")]
	[TestCase("CommunityToolkit.Maui")]
	public void AppThatListsTheNamespaceOrAParent_GeneratesTheInterceptor(string namespaces)
	{
		// Arrange
		var parseOptions = TypedBindHost.WithInterceptors(LanguageVersion.Preview, "InterceptorsNamespaces", namespaces);

		// Act
		var (output, sources) = TypedBindHost.Run(App($"public static class Calls {{ public static Label Make() => {throughAnotherObject}; }}"), parseOptions);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(TypedBindHost.GetProblems(output), Is.Empty);
			Assert.That(TypedBindHost.CountInterceptedCalls(sources), Is.EqualTo(1));
		}
	}

	[Test]
	public void EqualCalls_ShareOneInterceptor()
	{
		// Arrange
		var source = App(
			$$"""
			public static class Calls
			{
				public static Label First() => {{throughAnotherObject}};

				public static Label Second() => {{throughAnotherObject}};
			}
			""");

		// Act
		var (output, sources) = TypedBindHost.Run(source);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(TypedBindHost.GetProblems(output), Is.Empty);
			Assert.That(TypedBindHost.CountInterceptedCalls(sources), Is.EqualTo(2));
			Assert.That(sources.Single().SourceText.ToString().Split("public static TBindable Bind"), Has.Length.EqualTo(2));
		}
	}

	static string App(string members, string usingDirective = "") => TypedBindHost.Usings +
		$$"""

		using System.Linq;
		{{usingDirective}}

		namespace Cases;

		public class Item { public string Name { get; set; } = ""; }

		public class Model
		{
			public string Title { get; set; } = "";

			public Item Item { get; } = new();

			public Item[] Items { get; } = [];
		}

		{{members}}
		""";
}