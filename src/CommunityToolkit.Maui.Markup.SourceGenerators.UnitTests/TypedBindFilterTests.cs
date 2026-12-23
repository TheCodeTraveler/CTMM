using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests;

// Roslyn resolves the overloads of each call that passes the syntax filter a second time, so the filter guards the build cost
[TestFixture]
class TypedBindFilterTests
{
	[Test]
	public void OnePropertyBindsWithConverters_NeverReachTheSemanticModel()
	{
		// Arrange
		var binds = string.Concat(Enumerable.Range(0, 150).Select(static index => string.Create(CultureInfo.InvariantCulture, $$"""
					new Label().Bind(Label.TextProperty, static (Model m) => m.Name{{index}},
						convert: static (string? text) => text?.Length,
						convertBack: static (int? length) => length.ToString());
					new Label().Bind(Label.TextProperty, static (Model m) => m.Name{{index}}, convert: static (DateTime date) => date.Date.Year);

			""")));

		// Act
		var count = CountCallsThatPass($"class Page {{ void Build(Model viewModel) {{ {binds} }} }}");

		// Assert
		Assert.That(count, Is.Zero);
	}

	[TestCase("label.Bind(Label.TextProperty, static (Model m) => m.Item.Name);", 1)]
	[TestCase("label.Bind(Label.TextProperty, getter: (static (Model m) => ((Item)m.Item!).Name));", 1)]
	[TestCase("label.Bind<Label, Model, string>(Label.TextProperty, static m => m.Item.Name);", 1)]
	[TestCase("label.Bind<Label, Model, string>(Label.TextProperty, static m => m.Name);", 0)]
	[TestCase("label.Bind(Label.TextProperty, static m => m.Item.Name, static (Model m, string name) => m.Item.Name = name);", 1)]
	[TestCase("label.Bind(Label.TextProperty, static m => m.Title, setter: static (Page page, string title) => page.Title = title);", 1)]
	[TestCase("label.Bind<Label, Page, string>(Label.TextProperty, static page => page.Title);", 1)]
	[TestCase("label.Bind(Label.TextProperty, static m => m.Name, source: viewModel);", 0)]
	[TestCase("label.Bind(Label.TextProperty, static m => m.Item.Name, source: this);", 0)]
	[TestCase("label.Bind(Label.TextProperty, static m => m.Name, source: this);", 0)]
	[TestCase("label.Bind(Label.TextProperty, static m => m.Item.Name, convert: static (string? name, int count) => name, converterParameter: 1);", 0)]
	[TestCase("button.BindCommand(static (Model m) => m.Save, parameterGetter: static (Model m) => m.Item.Name);", 1)]
	[TestCase("label.Bind(Label.TextProperty, static (Page page) => page.Title);", 1)]
	[TestCase("label.Bind(Label.TextProperty, static (Page? page) => page!.Title);", 1)]
	[TestCase("label.Bind(Label.TextProperty, static (Model m) => m.Name);", 0)]
	[TestCase("label.Bind(Label.TextProperty, static m => m.Name);", 0)]
	[TestCase("label.Bind(Label.TextProperty, static (Model m) => m.Item.ToString());", 0)]
	[TestCase("label.Bind(Label.TextProperty, static (Model m) => Model.Current.Item.Name);", 0)]
	[TestCase("label.Bind(Label.TextProperty, getter);", 0)]
	[TestCase("label?.Bind(Label.TextProperty, static (Model m) => m.Item.Name);", 0)]
	[TestCase("label.Configure(static (Model m) => m.Item.Name);", 0)]
	public void SyntaxFilter_TakesOnlyCallsThatCanGain(string statement, int expectedCount)
	{
		// Act
		var count = CountCallsThatPass($"class Page {{ void Build() {{ {statement} }} }}");

		// Assert
		Assert.That(count, Is.EqualTo(expectedCount));
	}

	// Both shapes are common in real apps: every app that upgrades has the first, and custom controls have the second
	[TestCase("new Label().Bind(Label.TextProperty, static label => label.Text, source: this);", 0, TestName = "UntypedGetterWithASource")]
	[TestCase("new Label().Bind(Label.TextProperty, getter: static page => page.Title, source: this);", 0, TestName = "UntypedGetterOfTheCallingClass")]
	[TestCase("new Label().Bind(Label.TextProperty, static (Page page) => page.IsSelected, source: this);", 0, TestName = "OwnPublicSetter")]
	[TestCase("new Label().Bind(Label.TextProperty, static (Page page) => page.Computed, source: this);", 0, TestName = "OwnPropertyWithoutASetter")]
	[TestCase("new Label().Bind(Label.TextProperty, static (Page page) => page.Inherited, source: this);", 0, TestName = "InheritedPublicSetter")]
	[TestCase("new Label().Bind(Label.TextProperty, static (Page page) => page.Title, source: this);", 1, TestName = "OwnPrivateSetter")]
	[TestCase("new Label().Bind(Label.TextProperty, static (Page page) => page.ProtectedSet, source: this);", 1, TestName = "InheritedProtectedSetter")]
	[TestCase("new Label().Bind(Label.TextProperty, static (Model m) => m.Item.Name);", 1, TestName = "ReadThroughAnotherObject")]
	public void OnlyCallsThatGain_ReachOverloadResolution(string statement, int expectedCount)
	{
		// Arrange
		var compilation = TypedBindHost.CreateCompilation(null, ("Page.cs", TypedBindHost.Usings +
			$$"""

			class Item { public string Name { get; set; } = ""; }
			class Model { public Item Item { get; } = new(); }
			class Base { public string Inherited { get; set; } = ""; public string ProtectedSet { get; protected set; } = ""; }
			class Page : Base
			{
				public string Title { get; private set; } = "";
				public bool IsSelected { get; set; }
				public string Computed => Title;

				void Build() { {{statement}} }
			}
			"""));
		var tree = compilation.SyntaxTrees.Single();
		var model = compilation.GetSemanticModel(tree);

		// Act
		var count = tree.GetRoot().DescendantNodes()
			.Where(TypedBindSyntax.CouldBeTypedBind)
			.Cast<InvocationExpressionSyntax>()
			.Count(call => TypedBindReader.CanGain(call, model, CancellationToken.None));

		// Assert
		Assert.That(count, Is.EqualTo(expectedCount));
	}

	static int CountCallsThatPass(string source) => TypedBindHost.Parse(source, "Page.cs").GetRoot().DescendantNodes().Count(TypedBindSyntax.CouldBeTypedBind);
}