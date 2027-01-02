namespace CommunityToolkit.Maui.Markup.DeviceTests;

static partial class NativeViews
{
	public static partial string? GetText(Label label);

	public static partial string? GetText(Entry entry);

	// On the UI thread. Android and Apple draw outside the window: an exception in the window's own drawing pass would end the app and the run
	public static partial Task<IReadOnlyList<Color>> DrawMiddleRowAsync(IPlatformViewHandler handler);

	// Apple's platforms convert a gradient's colors to the screen's color space: on a wide-color screen, red comes back as #FF2600
	public static bool IsRed(Color pixel) => pixel is { Alpha: > 0.95f, Red: > 0.8f, Green: < 0.35f, Blue: < 0.35f };
}
