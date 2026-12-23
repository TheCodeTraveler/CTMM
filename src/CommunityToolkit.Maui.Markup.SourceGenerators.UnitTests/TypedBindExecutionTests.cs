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
			Assert.That(generated["Nested"], Is.EqualTo("z"));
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

	[Test]
	public void PrivateSetterOfACommand_IsWrittenByTheCommandAndGestureMethods()
	{
		// Arrange
		var source = TypedBindHost.Usings +
			"""

			namespace Cases;

			public class Page : ContentPage
			{
				public ICommand Save { get; private set; } = new Command(() => { });

				public string Run()
				{
					var original = Save;
					var button = new Button().BindCommand(static (Page page) => page.Save, mode: BindingMode.TwoWay, source: this);
					button.Command = new Command(() => { });
					var isWrittenByTheButton = !ReferenceEquals(original, Save);

					original = Save;
					var label = new Label().BindTapGesture(static (Page page) => page.Save, mode: BindingMode.TwoWay, source: this);
					((TapGestureRecognizer)label.GestureRecognizers[0]).Command = new Command(() => { });

					return $"{isWrittenByTheButton}|{!ReferenceEquals(original, Save)}";
				}
			}

			public static class All
			{
				public static string Commands() => new Page().Run();
			}
			""";
		var compilation = TypedBindHost.CreateCompilation(null, ("Cases.cs", source));
		var (output, _) = TypedBindHost.Run(compilation);

		// Act
		var problems = TypedBindHost.GetProblems(output);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(problems, Is.Empty);
			Assert.That(TypedBindHost.Execute(output)["Commands"], Is.EqualTo("True|True"));
			Assert.That(TypedBindHost.Execute(compilation)["Commands"], Is.EqualTo("False|False"));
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