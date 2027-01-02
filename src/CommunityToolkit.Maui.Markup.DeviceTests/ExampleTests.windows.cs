namespace CommunityToolkit.Maui.Markup.DeviceTests;

public partial class ExampleTests
{
	static string? GetPlatformText(Label label) => ((Microsoft.UI.Xaml.Controls.TextBlock)label.Handler!.PlatformView!).Text;
}