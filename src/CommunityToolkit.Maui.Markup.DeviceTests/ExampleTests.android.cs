namespace CommunityToolkit.Maui.Markup.DeviceTests;

public partial class ExampleTests
{
	static string? GetPlatformText(Label label) => ((Android.Widget.TextView)label.Handler!.PlatformView!).Text;
}