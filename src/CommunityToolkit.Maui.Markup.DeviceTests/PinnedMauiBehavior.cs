namespace CommunityToolkit.Maui.Markup.DeviceTests;

// For tests that pass only as long as .NET MAUI has a bug or a behavior that Markup works around or documents.
// PinnedMauiBehavior.md lists them all
static class PinnedMauiBehavior
{
	// The summary of a run cuts a message after 300 characters
	public static string DescribeChange(string change, string whatToRemove) =>
		$"Good news: on {DeviceInfo.Platform}, {change}. Markup no longer needs {whatToRemove}. Remove it, this test and its row in PinnedMauiBehavior.md, unless the test still passes on another platform.";
}