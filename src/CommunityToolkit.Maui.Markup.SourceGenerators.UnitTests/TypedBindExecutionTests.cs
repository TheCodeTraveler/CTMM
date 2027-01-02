using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests;

[TestFixture]
class TypedBindExecutionTests
{
	[Test]
	public void SixRepresentativeCalls_BehaveAsAtRunTimeExceptForThePrivateSetter()
	{
		// Arrange
		var compilation = TypedBindHost.CreateCompilation(null, ("Cases.cs", TypedBindSources.SixCalls));
		var (output, _) = TypedBindHost.Run(compilation);

		// Act
		var runTime = TypedBindHost.Execute(compilation);
		var generated = TypedBindHost.Execute(output);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(runTime["OwnSetter"], Is.EqualTo("s"));
			Assert.That(generated["OwnSetter"], Is.EqualTo("z"));
			Assert.That(generated["Nested"], Is.EqualTo("x>x"));
			Assert.That(generated["ProtectedViewModel"], Is.EqualTo("z"));
			Assert.That(generated["DefaultPropertyConvert"], Is.EqualTo("x!"));
			Assert.That(generated["Command"], Is.EqualTo("saved x"));
			Assert.That(generated.Where(static result => result.Key is not "OwnSetter"), Is.EquivalentTo(runTime.Where(static result => result.Key is not "OwnSetter")));
		}
	}

	[Test]
	public void OtherShapesOfGetters_BehaveAsAtRunTimeExceptForThePrivateSetters()
	{
		// Arrange
		var compilation = TypedBindHost.CreateCompilation(null, ("Cases.cs", TypedBindSources.Shapes));
		var (output, sources) = TypedBindHost.Run(compilation);

		// Act
		var runTime = TypedBindHost.Execute(compilation)["Holder"].Split('|');
		var generated = TypedBindHost.Execute(output)["Holder"].Split('|');

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(TypedBindHost.GetProblems(output), Is.Empty);
			Assert.That(TypedBindHost.CountInterceptedCalls(sources), Is.EqualTo(13));
			Assert.That(runTime, Is.EqualTo([
				"secret>secret", "name>2", "name>2", "keyword>2", "0>2", "name>2", "name>2", "name>2",
				"point>point", "maybe>maybe", "True>True", "title>2", "initial>initial", "old>2"]));
			Assert.That(generated, Is.EqualTo([
				"secret>2", "name>2", "name>2", "keyword>2", "0>2", "name>2", "name>2", "name>2",
				"point>2", "maybe>maybe", "True>True", "title>2", "initial>initial", "old>2"]));
		}
	}

	// .NET MAUI's SetBinding writes in all of these, although Markup's generator can't resolve the call: it doesn't see what another generator adds
	[TestCase("SearchEntry.BindTwoWay(Entry.TextProperty, static (Page page) => page.Search, source: this).Text = \"typed\"; return Search;", "typed", TestName = "ControlNamedInXaml")]
	[TestCase("SearchEntry.BindTwoWay(static (Page page) => page.Search, source: this).Text = \"typed\"; return Search;", "typed", TestName = "DefaultPropertyOfAControlNamedInXaml")]
	[TestCase("new RatingEntry().Stars(3).BindTwoWay(static (Page page) => page.Search, source: this).Text = \"typed\"; return Search;", "typed", TestName = "AfterAGeneratedMethod")]
	[TestCase("var entry = new RatingEntry().Stars(3); entry.BindTwoWay(static (Page page) => page.Search, source: this).Text = \"typed\"; return Search;", "typed", TestName = "AfterAGeneratedMethodThroughALocal")]
	[TestCase("new RatingEntry().BindTwoWay(RatingEntry.StarsProperty, static (Page page) => page.Rating, source: this).Stars = 5; return $\"{Rating}\";", "5", TestName = "GeneratedControlProperty")]
	[TestCase("new RatingEntry().BindTwoWay(RatingEntry.StarsProperty, static (Page page) => page.Rating, convert: static (int rating) => rating, convertBack: static (int stars) => stars + 1, source: this).Stars = 5; return $\"{Rating}\";", "6", TestName = "GeneratedControlPropertyWithConverters")]
	[TestCase("SearchEntry.BindTwoWay(source: this, sourceProperty: static (Page page) => page.Rating, targetProperty: RatingEntry.StarsProperty).Stars = 5; return $\"{Rating}\";", "5", TestName = "GeneratedPropertyOfAControlNamedInXaml")]
	[TestCase("new RatingEntry().Bind(RatingEntry.StarsProperty, static (Page page) => page.Rating, source: this).BindTwoWay(Entry.TextProperty, static (Page page) => page.Search, source: this).Text = \"typed\"; return Search;", "typed", TestName = "AfterABindOfAGeneratedProperty")]
	public void OwnPrivateSetterBesideWhatAnotherGeneratorAdds_IsWritten(string body, string expected)
	{
		foreach (var optimizationLevel in new[] { OptimizationLevel.Debug, OptimizationLevel.Release })
		{
			// Arrange
			var compilation = TypedBindHost.CreateCompilation(null, ("Cases.cs", TypedBindOtherGenerator.CreatePage(body)));
			compilation = compilation.WithOptions(compilation.Options.WithOptimizationLevel(optimizationLevel));
			CSharpGeneratorDriver.Create([new TypedBindOtherGenerator().AsSourceGenerator()], parseOptions: TypedBindHost.ParseOptions)
				.RunGeneratorsAndUpdateCompilation(compilation, out var withoutInterceptors, out _);

			// Act
			var (output, sources) = TypedBindHost.Run(compilation, otherGenerators: new TypedBindOtherGenerator().AsSourceGenerator());
			var runTime = TypedBindHost.Execute(withoutInterceptors)["Edit"];
			var generated = TypedBindHost.Execute(output)["Edit"];

			// Assert
			using (Assert.EnterMultipleScope())
			{
				Assert.That(TypedBindHost.GetProblems(output), Is.Empty, $"{optimizationLevel}");
				Assert.That(TypedBindHost.CountInterceptedCalls(sources), Is.EqualTo(1), $"{optimizationLevel}");
				Assert.That(runTime, Is.Not.EqualTo(expected), $"{optimizationLevel}");
				Assert.That(generated, Is.EqualTo(expected), $"{optimizationLevel}");
			}
		}
	}

	[TestCase("targetProperty: Entry.TextProperty, sourceProperty: static (Page page) => page.Search, source: this", TestName = "NamesInOrder")]
	[TestCase("source: this, sourceProperty: static (Page page) => page.Search, targetProperty: Entry.TextProperty", TestName = "SourceFirst")]
	[TestCase("source: this, sourceProperty: static (Page page) => page.Search", TestName = "DefaultProperty")]
	[TestCase("convertBack: static (string? text) => text ?? \"\", convert: static (string? search) => search ?? \"\", source: this, sourceProperty: static (Page page) => page.Search, targetProperty: Entry.TextProperty", TestName = "ConvertersFirst")]
	[TestCase("Entry.TextProperty, sourceProperty: static (Page page) => page.Search, static (string? search) => search ?? \"\", static (string? text) => text ?? \"\", this", TestName = "OnlySourcePropertyNamed")]
	public void SourcePropertyPassedByName_IsWritten(string arguments)
	{
		// Arrange
		var source = TypedBindHost.Usings +
			$$"""

			namespace Cases;

			public class Page : ContentPage
			{
				public string Search { get; private set; } = "";

				public string Run()
				{
					new Entry().BindTwoWay({{arguments}}).Text = "typed";

					return Search;
				}
			}

			public static class All
			{
				public static string NamedArguments() => new Page().Run();
			}
			""";
		var compilation = TypedBindHost.CreateCompilation(null, ("Cases.cs", source));

		// Act
		var (output, _) = TypedBindHost.Run(compilation);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(TypedBindHost.GetProblems(output), Is.Empty);
			Assert.That(TypedBindHost.Execute(compilation)["NamedArguments"], Is.Empty);
			Assert.That(TypedBindHost.Execute(output)["NamedArguments"], Is.EqualTo("typed"));
		}
	}

	// Around these binds are lambdas and methods with several overloads. The app's own list gets its method from a generator, so Markup's binding generator never sees that one
	[Test]
	public void BindsInsideTemplatesAndAfterOverloadedMethods_AreInterceptedAndBehaveAsAtRunTime()
	{
		// Arrange
		var source = TypedBindHost.Usings +
			"""

			using Microsoft.Maui.Graphics;

			namespace Cases;

			public class Item { public Owner Owner { get; } = new(); }

			public class Owner { public string Name { get; set; } = "name"; }

			[GenerateMarkupExtensions]
			public class CardList : ContentView { public DataTemplate? CardTemplate { get; set; } }

			public static class All
			{
				static string Edit(object? created)
				{
					var item = new Item();
					var entry = (Entry)(created ?? throw new InvalidOperationException());
					entry.BindingContext = item;
					var shown = entry.Text;
					entry.Text = "typed";

					return $"{shown}>{item.Owner.Name}";
				}

				public static string LambdaOfAList() => Edit(new CollectionView()
					.ItemTemplate(() => new Entry().BindTwoWay(Entry.TextProperty, static (Item item) => item.Owner.Name))
					.ItemTemplate.CreateContent());

				public static string LambdaOfTheAppsOwnList() => Edit(new CardList()
					.CardTemplate(() => new Entry().BindTwoWay(Entry.TextProperty, static (Item item) => item.Owner.Name))
					.CardTemplate?.CreateContent());

				public static string LambdaOfASelector() => Edit(new TemplateSelector<Item>()
					.Default(() => new Entry().BindTwoWay(Entry.TextProperty, static (Item item) => item.Owner.Name))
					.SelectTemplate(new Item(), new CollectionView()).CreateContent());

				public static string PageOfAShellContent() => Edit(((ContentPage)new ShellContent()
					.ContentTemplate(() => new ContentPage().Content(new Entry().BindTwoWay(Entry.TextProperty, static (Item item) => item.Owner.Name)))
					.ContentTemplate.CreateContent()).Content);

				public static string AfterALightAndADarkColor() => Edit(new Entry()
					.TextColor(light: Colors.Black, dark: Colors.White)
					.BindTwoWay(Entry.TextProperty, static (Item item) => item.Owner.Name));

				public static string AfterAnEventHandler() => Edit(new Entry()
					.OnCompleted(static () => { })
					.BindTwoWay(Entry.TextProperty, static (Item item) => item.Owner.Name));
			}
			""";
		var compilation = TypedBindHost.CreateCompilation(null, ("Cases.cs", source));
		var (withoutInterceptors, _) = GeneratorTestHost.Run(TypedBindHost.CreateCompilation(GeneratorTestHost.ParseOptions, ("Cases.cs", source)));

		// Act
		var (output, result) = GeneratorTestHost.Run(compilation, TypedBindHost.ParseOptions);
		var runTime = TypedBindHost.Execute(withoutInterceptors);
		var generated = TypedBindHost.Execute(output);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(TypedBindHost.GetProblems(output), Is.Empty);
			Assert.That(TypedBindHost.CountInterceptedCalls(result.Results.SelectMany(static generatorResult => generatorResult.GeneratedSources)), Is.EqualTo(6));
			Assert.That(runTime, Has.Count.EqualTo(6).And.All.Matches<KeyValuePair<string, string>>(static edit => edit.Value is "name>typed"));
			Assert.That(generated, Is.EquivalentTo(runTime));
		}
	}

	[Test]
	public void CallingClassNamedWithItsNamespace_IsWritten()
	{
		// Arrange
		var source = TypedBindHost.Usings +
			"""

			namespace Cases;

			public class Page : ContentPage
			{
				public string First { get; private set; } = "";

				public string Second { get; private set; } = "";

				public string Run()
				{
					new Entry().BindTwoWay(Entry.TextProperty, static (Cases.Page page) => page.First, source: this).Text = "first";
					new Entry().BindTwoWay(Entry.TextProperty, static (global::Cases.Page page) => page.Second, source: this).Text = "second";

					return $"{First}|{Second}";
				}
			}

			public static class All
			{
				public static string QualifiedNames() => new Page().Run();
			}
			""";

		// Act
		var (output, _) = TypedBindHost.Run(source);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(TypedBindHost.GetProblems(output), Is.Empty);
			Assert.That(TypedBindHost.Execute(output)["QualifiedNames"], Is.EqualTo("first|second"));
		}
	}

	[Test]
	public void PrivateMembersThroughAnotherObject_AreReadThroughAccessors()
	{
		// Arrange
		var source = TypedBindHost.Usings +
			"""

			namespace Cases;

			public class Details { public string Name { get; set; } = "name"; }

			public class Outer<T>
			{
				public class Middle
				{
					public class BasePage : ContentPage
					{
						protected Details Details { get; } = new();
					}
				}
			}

			public class DerivedPage : Outer<int>.Middle.BasePage
			{
				public string Run() => new Entry().Bind(Entry.TextProperty, static (DerivedPage page) => page.Details.Name, source: this).Text;
			}

			public class FieldPage : ContentPage
			{
				private readonly Details details = new();

				private System.Collections.Generic.List<Details> Many { get; } = [new()];

				private (Details First, int Count) Pair { get; } = (new(), 1);

				public string Run() => string.Join(
					"|",
					new Entry().Bind(Entry.TextProperty, static (FieldPage page) => page.details.Name, source: this).Text,
					new Entry().Bind(Entry.TextProperty, static (FieldPage page) => page.Many.Count, source: this).Text,
					new Entry().Bind(Entry.TextProperty, static (FieldPage page) => page.Pair.First.Name, source: this).Text);
			}

			public static class All
			{
				public static string Fields() => new FieldPage().Run();

				public static string InsideAGenericType() => new DerivedPage().Run();
			}
			""";
		var compilation = TypedBindHost.CreateCompilation(null, ("Cases.cs", source));

		// Act
		var (output, sources) = TypedBindHost.Run(compilation);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(TypedBindHost.GetProblems(output), Is.Empty);
			Assert.That(sources.Single().SourceText.ToString(), Does.Contain("UnsafeAccessorKind.Field, Name = \"details\""));
			Assert.That(TypedBindHost.Execute(output), Is.EquivalentTo(TypedBindHost.Execute(compilation)));
		}
	}
}