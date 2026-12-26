using System.Reflection.Metadata;
using CommunityToolkit.Maui.Markup;

namespace HotReloadProof;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder().UseMauiApp<App>().UseMauiCommunityToolkitMarkup();
		System.Diagnostics.Trace.Listeners.Add(new TraceToLog());
		builder.Services.AddSingleton<ICommunityToolkitHotReloadHandler, Driver>();
		return builder.Build();
	}
}

public class App : Application
{
	protected override Window CreateWindow(IActivationState? activationState) => new(new NavigationPage(new RootPage()));
}

static class Log
{
	// A Windows app has no console, so run.sh reads this file there
	static readonly string? windowsFile = OperatingSystem.IsWindows() ? Path.Combine(Path.GetTempPath(), "hot-reload-proof.log") : null;

	public static void Write(string text)
	{
		Console.WriteLine($"@@ {text}");
		if (windowsFile is not null)
		{
			File.AppendAllText(windowsFile, $"@@ {text}\n");
		}
	}
}

sealed class TraceToLog : System.Diagnostics.TraceListener
{
	public override void Write(string? message) { }

	public override void WriteLine(string? message) => Log.Write($"TRACE {message?.ReplaceLineEndings(" | ")}");
}

// Not edited by the script, so it can navigate and report
sealed class Driver : ICommunityToolkitHotReloadHandler
{
	public static readonly EarlyPage EarlyPage = new();
	public static readonly LaterPage LaterPage = new();
	static int updates;

	public static async Task Start(Page root)
	{
		Log.Write($"RUNTIME {(Type.GetType("Mono.RuntimeStructs") is null ? "CoreCLR" : "Mono")} {Environment.Version} {DeviceInfo.Platform} {DeviceInfo.VersionString} IsSupported={MetadataUpdater.IsSupported} Debugger={System.Diagnostics.Debugger.IsAttached}");
		// Closed before the first edit
		await root.Navigation.PushAsync(EarlyPage, false);
		await Task.Delay(300);
		await root.Navigation.PopAsync(false);
		Log.Write("START");
	}

	public async void OnHotReload(IReadOnlyList<Type> types)
	{
		updates++;
		var root = ((NavigationPage)Application.Current!.Windows[0].Page!).RootPage;
		Log.Write($"UPDATE {updates} main={MainThread.IsMainThread} types={types.Count} [{string.Join(",", types.Select(static type => type.Name))}]");
		await Task.Delay(300);
		Log.Write($"UPDATE {updates} SHOWS {((RootPage)root).Describe()}");

		if (updates is 1)
		{
			// Shown after an edit and closed before the next one
			await root.Navigation.PushAsync(LaterPage, false);
			await Task.Delay(300);
			await root.Navigation.PopAsync(false);
		}

		if (updates is 6)
		{
			foreach (var page in new Page[] { LaterPage, EarlyPage, new LaterPage() })
			{
				await root.Navigation.PushAsync(page, false);
				await Task.Delay(300);
				await root.Navigation.PopAsync(false);
			}
		}

		Log.Write($"DONE {updates}");
	}
}
