namespace CommunityToolkit.Maui.Markup.DeviceTests;

public partial class ExampleTests
{
	static string? GetPlatformText(Label label) => ((UIKit.UILabel)label.Handler!.PlatformView!).Text;
}