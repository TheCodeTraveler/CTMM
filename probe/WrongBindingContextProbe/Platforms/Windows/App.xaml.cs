namespace WrongBindingContextProbe.WinUI;

public partial class App : MauiWinUIApplication
{
	public App()
	{
		InitializeComponent();
		UnhandledException += static (_, e) => ProbeLog.Write($"UNHANDLED WinUI during {ExceptionRecorder.CurrentScenario?.Name}: {e.Message}{Environment.NewLine}{e.Exception}");
	}

	protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
}
