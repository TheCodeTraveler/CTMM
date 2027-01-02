using DeviceTests.Runners;

namespace CommunityToolkit.Maui.Markup.DeviceTests;

// The entry points that DeviceTests.Runners.SourceGen generates call CreateMauiApp.
public static class MauiProgram
{
#if MACCATALYST
	static Foundation.NSObject? timerPrecisionActivity;
#endif

	// Add what your library needs, for example builder.UseMyLibrary(). The test app and the tests both use it.
	public static MauiAppBuilder ConfigureApp(MauiAppBuilder builder) => builder;

	public static MauiApp CreateMauiApp()
	{
#if MACCATALYST
		// macOS slows down the timers of an app whose window is covered, and tests that wait then time out.
		timerPrecisionActivity ??= Foundation.NSProcessInfo.ProcessInfo.BeginActivity(
			Foundation.NSActivityOptions.UserInitiated | Foundation.NSActivityOptions.LatencyCritical,
			"Running device tests");
#endif

		return MauiProgramDefaults.CreateMauiApp(
			_ => new TestOptions
			{
				Assemblies = [typeof(MauiProgram).Assembly],
				SkipCategories = typeof(TestCategory).GetHeadlessSkipCategories(TestCategory.RequiresUserInteraction)
			},
			builder => ConfigureApp(builder));
	}
}