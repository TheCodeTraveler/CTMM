using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests;

[TestFixture]
class TypedBindBesideMauiTests
{
	[Test]
	public void MauisBindingGeneratorAndOurs_InterceptTheirOwnCalls()
	{
		// Arrange
		var parseOptions = TypedBindHost.WithInterceptors(LanguageVersion.Preview, "InterceptorsNamespaces", "Microsoft.Maui.Controls.Generated;" + InterceptorSupport.InterceptorsNamespace);
		var source = TypedBindHost.Usings +
			"""

			namespace Cases;

			public class Item { public string Name { get; set; } = ""; }

			public class Model { public Item Item { get; } = new(); }

			public static class Calls
			{
				public static void Make()
				{
					var label = new Label();
					label.SetBinding(Label.TextProperty, static (Model m) => m.Item.Name);
					label.Bind(Label.AutomationIdProperty, static (Model m) => m.Item.Name);
				}
			}
			""";
		var mauiGenerators = Assembly.LoadFrom(Path.Combine(AppContext.BaseDirectory, "MauiGenerators", "Microsoft.Maui.Controls.BindingSourceGen.dll"))
			.GetTypes()
			.Where(static type => type.IsDefined(typeof(GeneratorAttribute), false) && type.IsAssignableTo(typeof(IIncrementalGenerator)))
			.Select(static type => ((IIncrementalGenerator)Activator.CreateInstance(type)!).AsSourceGenerator());

		// Act
		var (output, result) = GeneratorTestHost.Run(TypedBindHost.CreateCompilation(parseOptions, ("Cases.cs", source)), parseOptions, mauiGenerators);
		var generated = result.GeneratedTrees.Select(static tree => tree.ToString()).ToArray();

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(TypedBindHost.GetProblems(output), Is.Empty);
			Assert.That(generated, Has.Exactly(1).Contains("namespace CommunityToolkit.Maui.Markup.Generated"));
			Assert.That(generated, Has.Exactly(1).Contains("namespace Microsoft.Maui.Controls.Generated").And.Contains("InterceptsLocationAttribute("));
		}
	}
}