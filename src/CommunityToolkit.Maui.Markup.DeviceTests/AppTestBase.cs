namespace MyApp.DeviceTests;

public abstract class AppTestBase : HandlerTestBase
{
	protected override MauiAppBuilder ConfigureBuilder(MauiAppBuilder mauiAppBuilder) =>
		MauiProgram.ConfigureApp(base.ConfigureBuilder(mauiAppBuilder));
}