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
	[TestCase("new Label().Bind(Label.TextProperty, static (Model m) => m)", TestName = "IdentityGetter")]
	[TestCase("new Label().Bind(Label.TextProperty, static (Model m) => m.Items[0].Name)", TestName = "Indexer")]
	[TestCase("new Label().Bind(Label.TextProperty, static (Model m) => m.Item.Name + \"!\")", TestName = "GetterWithLogic")]
	[TestCase("new Label().Bind(Label.TextProperty, Getter)", TestName = "GetterInAVariable")]
	[TestCase("new Label().Bind(Label.TextProperty, (Model m) => model.Item.Name)", TestName = "CapturedVariable")]
	[TestCase("new[] { model }.Select(outer => new Label().Bind(Label.TextProperty, (Model m) => outer.Item.Name)).ToList()", TestName = "ParameterOfAnOuterLambda")]
	[TestCase("((Label?)new Label())?.Bind(Label.TextProperty, static (Model m) => m.Item.Name)", TestName = "ConditionalAccess")]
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

	[Test]
	public void CallingClassNamedThroughAnAlias_IsNotTakenByTheSyntaxFilter()
	{
		// Arrange
		var source = App(
			"""
			public class Calls
			{
				public string Own { get; private set; } = "";

				public static Label Make() => new Label().Bind(Label.TextProperty, static (Alias page) => page.Own, source: (Alias?)null);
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

	[TestCase(LanguageVersion.CSharp10, "InterceptorsNamespaces", "CommunityToolkit.Maui.Markup.Generated", TestName = "CSharp10")]
	[TestCase(LanguageVersion.Preview, "InterceptorsNamespaces", "", TestName = "NoNamespace")]
	[TestCase(LanguageVersion.Preview, "InterceptorsNamespaces", "Microsoft.Maui.Controls.Generated;CommunityToolkit.Maui.Markup.Other", TestName = "OtherNamespaces")]
	[TestCase(LanguageVersion.Preview, "InterceptorsNamespaces", "CommunityToolkit.Mau", TestName = "PartOfAName")]
	[TestCase(LanguageVersion.Preview, "SomethingElse", "CommunityToolkit.Maui.Markup.Generated", TestName = "OtherFeature")]
	// The compiler rejects an interceptor for both of these
	[TestCase(LanguageVersion.Preview, "InterceptorsNamespaces", "Other; CommunityToolkit.Maui.Markup.Generated", TestName = "SpaceBeforeTheName")]
	[TestCase(LanguageVersion.Preview, "InterceptorsPreviewNamespaces", "CommunityToolkit.Maui.Markup.Generated", TestName = "PreviewFeatureAlone")]
	public void AppThatCannotUseTheInterceptors_GeneratesNothing(LanguageVersion languageVersion, string featureName, string namespaces)
	{
		// Arrange
		var parseOptions = TypedBindHost.WithInterceptors(languageVersion, featureName, namespaces);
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