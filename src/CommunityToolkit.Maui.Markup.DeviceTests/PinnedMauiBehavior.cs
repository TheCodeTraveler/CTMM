namespace CommunityToolkit.Maui.Markup.DeviceTests;

// For tests that pass only as long as .NET MAUI has a bug or a behavior that Markup works around or documents.
// PinnedMauiBehavior.md lists them all
static class PinnedMauiBehavior
{
	public static string DescribeChange(string change, string meaning, string whatToRemove, string lastStep = "Then delete this test and its row in PinnedMauiBehavior.md.") =>
		$"Good news: {change}. {meaning} Remove {whatToRemove}. {lastStep}";
}
