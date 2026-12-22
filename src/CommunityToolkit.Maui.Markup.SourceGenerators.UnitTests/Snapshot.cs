using System.Runtime.CompilerServices;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests;

static class Snapshot
{
	public static string Read(string fileName) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Snapshots", fileName)).Replace("\r\n", "\n");

	// UPDATE_MARKUP_SNAPSHOTS=1 rewrites the checked-in files instead of comparing with them
	public static void AssertMatches(string fileName, string actual)
	{
		if (Environment.GetEnvironmentVariable("UPDATE_MARKUP_SNAPSHOTS") is "1")
		{
			File.WriteAllText(Path.Combine(GetSourceDirectory(), "Snapshots", fileName), actual);
			return;
		}

		Assert.That(actual, Is.EqualTo(Read(fileName)), $"{fileName} doesn't match. Run the tests with UPDATE_MARKUP_SNAPSHOTS=1 and review the diff.");
	}

	static string GetSourceDirectory([CallerFilePath] string sourceFilePath = "") => Path.GetDirectoryName(sourceFilePath) ?? throw new InvalidOperationException("No source directory");
}
