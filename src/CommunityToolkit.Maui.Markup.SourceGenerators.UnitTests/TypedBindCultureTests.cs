using System.Globalization;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests;

[TestFixture]
class TypedBindCultureTests
{
	// File and member names that casing and sorting treat differently in Turkish
	static readonly string[] paths = ["/app/ıi.cs", "/app/İI.cs", "/app/TITLE.cs", "/app/title.cs"];

	[TestCase("en-US")]
	[TestCase("tr-TR")]
	[TestCase("az-Latn-AZ")]
	[TestCase("de-DE")]
	public void EmittedText_IsTheSameInEveryCulture(string cultureName)
	{
		// Arrange
		var expected = GenerateIn(CultureInfo.InvariantCulture);

		// Act
		var actual = GenerateIn(CultureInfo.GetCultureInfo(cultureName));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.EqualTo(expected));
			Assert.That(expected, Has.Length.EqualTo(paths.Length));
			Assert.That(string.Concat(expected), Does.Contain("bindingContext.İtem.Iı"));
		}
	}

	static string[] GenerateIn(CultureInfo culture)
	{
		var (originalCulture, originalUICulture) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
		try
		{
			CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = culture;

			var compilation = TypedBindHost.CreateCompilation(null, [.. paths.Select(static (path, index) => (path, CreateSource(index)))]);
			var (output, sources) = TypedBindHost.Run(compilation);
			Assert.That(TypedBindHost.GetProblems(output), Is.Empty);

			return [.. sources.Select(static source => source.HintName + "\n" + source.SourceText)];
		}
		finally
		{
			(CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = (originalCulture, originalUICulture);
		}
	}

	static string CreateSource(int index) => TypedBindHost.Usings +
		$$"""

		namespace Cases{{index}};

		public class Item { public string Iı { get; set; } = ""; }

		public class Model
		{
			public Item İtem { get; } = new();

			public string İD { get; private set; } = "";

			public Entry Make() => new Entry().Bind(Entry.PlaceholderProperty, static (Model m) => m.İtem.Iı).BindTwoWay(Entry.TextProperty, static (Model m) => m.İD, source: this);
		}
		""";
}