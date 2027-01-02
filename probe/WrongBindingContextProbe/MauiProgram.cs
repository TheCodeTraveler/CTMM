namespace WrongBindingContextProbe;

static class MauiProgram
{
	public static string CollectionViewHandlerName { get; } = Environment.GetEnvironmentVariable("PROBE_HANDLER") ?? "default";

	public static MauiApp CreateMauiApp()
	{
		ExceptionRecorder.Start();

		// What <UseWindowsCollectionView2Handler>false</UseWindowsCollectionView2Handler> sets in an app: the older Windows handler
		if (CollectionViewHandlerName is "CollectionViewHandler")
		{
			AppContext.SetSwitch("Microsoft.Maui.RuntimeFeature.IsWindowsCollectionView2HandlerEnabled", false);
		}

		var builder = MauiApp.CreateBuilder();
		builder.UseMauiApp<ProbeApp>()
			.UseMauiCommunityToolkitMarkup();

		return builder.Build();
	}
}
