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
	protected override Window CreateWindow(IActivationState? activationState) => new(new NavigationPage(new RootPage("news")));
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

// Doesn't implement IRebuildOnHotReload, so its list and cells stay and only the cells themselves can be rebuilt
sealed class ListPage : ContentPage
{
	readonly CollectionView list = new() { ItemsSource = Enumerable.Range(1, 200).ToList(), ItemTemplate = new DataTemplate(static () => new CellView()) };

	public ListPage() => Content = list;

	public async Task ScrollAwayAndBack()
	{
		foreach (var index in new[] { 60, 120, 0 })
		{
			list.ScrollTo(index, position: ScrollToPosition.Start, animate: false);
			await Task.Delay(400);
		}
	}

	public string Describe() => $"cells created={CellView.CreatedCount} " + string.Join(" ", ((IVisualTreeElement)list).GetVisualTreeDescendants().OfType<CellView>()
		.GroupBy(static cell => cell.Text).Select(static group => $"[{group.Count()} x {group.Key}]"));
}

// Not edited by the script, so it can navigate and report
sealed class Driver : ICommunityToolkitHotReloadHandler
{
	public static readonly EarlyPage EarlyPage = new("a");
	public static readonly LaterPage LaterPage = new("b");
	static readonly ListPage listPage = new();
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
			foreach (var page in new Page[] { LaterPage, EarlyPage, new LaterPage("c") })
			{
				await root.Navigation.PushAsync(page, false);
				await Task.Delay(300);
				await root.Navigation.PopAsync(false);
			}
		}

		if (updates is 6)
		{
			// Scrolling away and back leaves cells that the list keeps for later, outside the visual tree on Android and Windows
			await root.Navigation.PushAsync(listPage, false);
			await Task.Delay(500);
			await listPage.ScrollAwayAndBack();
			Log.Write($"LIST BEFORE EDIT 7 {listPage.Describe()}");
		}

		if (updates is 7)
		{
			Log.Write($"LIST AFTER EDIT 7 {listPage.Describe()}");
			await listPage.ScrollAwayAndBack();
			Log.Write($"LIST SCROLLED AFTER EDIT 7 {listPage.Describe()}");
		}

		Log.Write($"DONE {updates}");
	}
}
