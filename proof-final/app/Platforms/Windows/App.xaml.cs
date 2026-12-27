using Microsoft.UI.Xaml;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace HotReloadProof.WinUI;

/// <summary>
/// Provides application-specific behavior to supplement the default Application class.
/// </summary>
public partial class App : MauiWinUIApplication
{
	/// <summary>
	/// Initializes the singleton application object.  This is the first line of authored code
	/// executed, and as such is the logical equivalent of main() or WinMain().
	/// </summary>
	public App()
	{
		this.InitializeComponent();
		// A crash of WinUI ends the app without any other trace of the reason
		UnhandledException += static (_, args) => Log.Write($"CRASH {args.Message} {args.Exception?.ToString().ReplaceLineEndings(" | ")}");
	}

	protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
}

