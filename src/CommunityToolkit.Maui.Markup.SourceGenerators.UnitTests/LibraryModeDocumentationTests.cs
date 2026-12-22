using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests;

[TestFixture]
class LibraryModeDocumentationTests
{
	const string target = "<see cref=\"global::Demo.Gauge.Level\"/>";

	[Test]
	public void GetsOrSets_BecomesSets()
	{
		// Act
		var summary = GetSummary("Gets or sets the level.");

		// Assert
		Assert.That(summary, Is.EqualTo($"Sets {target}: the level."));
	}

	[Test]
	public void GetOrSet_BecomesSets()
	{
		// Act
		var summary = GetSummary("Gets or set the level.");

		// Assert
		Assert.That(summary, Is.EqualTo($"Sets {target}: the level."));
	}

	[Test]
	public void OtherSummary_FollowsAsItsOwnSentence()
	{
		// Act
		var summary = GetSummary("\n    Specifies the level,\n    in <see cref=\"T:System.Int32\" /> steps.\n  ");

		// Assert
		Assert.That(summary, Is.EqualTo($"Sets {target}. Specifies the level, in <see cref=\"T:System.Int32\" /> steps."));
	}

	[Test]
	public void NoSummary_UsesTheTemplate()
	{
		// Act
		var summary = GetSummary(null);

		// Assert
		Assert.That(summary, Is.EqualTo($"Sets {target}."));
	}

	[Test]
	public void BindablePropertySentence_IsRemoved()
	{
		// Act
		var summary = GetSummary("Gets or sets the level. This is a bindable property.");

		// Assert
		Assert.That(summary, Is.EqualTo($"Sets {target}: the level."));
	}

	// The summary of the method that is generated for a property with this summary
	static string GetSummary(string? propertySummary)
	{
		var source = LibraryModeHost.Source(
			"""
			public class Gauge : View
			{
				public int Level { get; set; }
			}
			""",
			"[assembly: MarkupSetter(typeof(Gauge), nameof(Gauge.Level))]");
		var documentation = propertySummary is null ? LibraryModeHost.EmptyDocumentation : LibraryModeHost.Documentation(("P:Demo.Gauge.Level", propertySummary));

		var line = LibraryModeHost.Generate(source, documentation).Split('\n').Single(static line => line.StartsWith("\t/// <summary>", StringComparison.Ordinal));

		return line["\t/// <summary>".Length..^"</summary>".Length];
	}
}
