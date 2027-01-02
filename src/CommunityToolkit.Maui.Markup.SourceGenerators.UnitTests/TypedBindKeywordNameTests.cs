using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests;

[TestFixture]
class TypedBindKeywordNameTests
{
	// Stands in for Markup, whose generated methods name the receiver after the control
	const string markupLibrary =
		"""
		using System;
		using System.Linq.Expressions;

		namespace CommunityToolkit.Maui.Markup;

		public static class SwitchExtensions
		{
			public static @event BindIsToggled<@event, @class>(this @event @switch, Expression<Func<@class, bool>> getter) where @event : class where @class : class => @switch;
		}

		public sealed class GeneratedGetter<TBindingContext, TSource>(Func<TBindingContext, TSource>? getValue = null, params Func<TBindingContext, object?>[] getNestedOwners)
		{
			public Expression<T> WrapGetter<T>(Expression<T> getter) where T : Delegate => getter;
		}
		""";

	[Test]
	public void KeywordParameterAndTypeParameterNames_AreEscapedInTheGeneratedCode()
	{
		// Arrange
		const string source =
			"""
			using CommunityToolkit.Maui.Markup;

			public class Item { public bool IsOn { get; set; } }

			public class Model { public Item Item { get; } = new(); }

			public static class Calls
			{
				public static object Make() => new object().BindIsToggled(static (Model m) => m.Item.IsOn);
			}
			""";
		var references = GeneratorTestHost.References.Where(static reference => !(reference.Display ?? "").EndsWith("CommunityToolkit.Maui.Markup.dll", StringComparison.Ordinal)).ToList();
		var options = new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, optimizationLevel: OptimizationLevel.Release, nullableContextOptions: NullableContextOptions.Enable);
		var library = CSharpCompilation.Create("CommunityToolkit.Maui.Markup", [TypedBindHost.Parse(markupLibrary, "Library.cs")], references, options);
		var compilation = CSharpCompilation.Create("Cases", [TypedBindHost.Parse(source, "Cases.cs")], [.. references, library.ToMetadataReference()], options);

		// Act
		var (output, sources) = TypedBindHost.Run(compilation);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(TypedBindHost.CountInterceptedCalls(sources), Is.EqualTo(1));
			Assert.That(TypedBindHost.GetProblems(output), Is.Empty);
		}
	}
}