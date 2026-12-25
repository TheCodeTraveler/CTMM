using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests;

[TestFixture]
class TypedBindFileNameTests
{
	[Test]
	public void FilesWhoseNamesWouldCollideOrAreNotAllowed_GetTheirOwnHintNames()
	{
		// Arrange
		string[] paths =
		[
			"/app/Pages/Page.cs",
			"/app/Views/Page.cs",
			"/app/Views/PAGE.cs",
			"/app/C# & more.cs",
			$"/app/{new string('I', 210)}.cs",
			""
		];
		var compilation = TypedBindHost.CreateCompilation(null, [.. paths.Select(static (path, index) => (path, CreateSource(index)))]);

		// Act
		var (output, sources) = TypedBindHost.Run(compilation);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(TypedBindHost.GetProblems(output), Is.Empty);
			Assert.That(sources.Select(static source => source.HintName).Distinct(StringComparer.OrdinalIgnoreCase).Count(), Is.EqualTo(paths.Length));
			Assert.That(sources.Select(static source => source.HintName), Has.Member("TypedBinds.C____more.g.cs"));
			Assert.That(sources, Has.All.Property("HintName").Length.LessThan(230));
		}
	}

	static string CreateSource(int index) => TypedBindHost.Usings +
		$$"""

		namespace Cases{{index}};

		public class Item { public string Name { get; set; } = ""; }

		public class Model { public Item Item { get; } = new(); }

		public static class Calls
		{
			public static Label Make() => new Label().Bind(Label.TextProperty, static (Model m) => m.Item.Name);
		}
		""";
}