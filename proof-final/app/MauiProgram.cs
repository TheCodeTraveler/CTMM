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

// Doesn't have [RebuildOnHotReload], so its list and cells stay and only the cells themselves can be rebuilt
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
	static readonly FilledPage cover = new("cover");
	static readonly SelectedTab selectedTab = new();
	static readonly OtherTab otherTab = new();
	static readonly OnlyAppearingPage onlyAppearing = new();
	static readonly OnlyDisappearingPage onlyDisappearing = new();
	static readonly OrderPage orderPage = new(new());
	static readonly HandlerPage handlerPage = new();
	static readonly SplashPage splashPage = new();
	static readonly TablePage tablePage = new();
	static Page root = new();
	static Window window = new();
	static ContentPage newPage = new();
	static int updates;

	public static async Task Start(Page rootPage)
	{
		root = rootPage;
		window = rootPage.Window;
		Log.Write($"RUNTIME {(Type.GetType("Mono.RuntimeStructs") is null ? "CoreCLR" : "Mono")} {Environment.Version} {DeviceInfo.Platform} {DeviceInfo.VersionString} IsSupported={MetadataUpdater.IsSupported} Debugger={System.Diagnostics.Debugger.IsAttached}");
		// Closed before the first edit
		await root.Navigation.PushAsync(EarlyPage, false);
		await Task.Delay(300);
		await root.Navigation.PopAsync(false);
		if (int.TryParse(Environment.GetEnvironmentVariable("PROOF_CYCLES"), System.Globalization.CultureInfo.InvariantCulture, out var cycles))
		{
			await OpenAndCloseList(cycles, Environment.GetEnvironmentVariable("PROOF_REBUILD") is "1");
			return;
		}

		Log.Write("START");
	}

	// WinUI crashed twice in Visual Studio while the list closed after edit 7
	static async Task OpenAndCloseList(int cycles, bool shouldRebuild)
	{
		var rebuild = typeof(RebuildOnHotReloadAttribute).Assembly.GetTypes().Select(static type => type.GetMethod("UpdateApplication", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)).OfType<System.Reflection.MethodInfo>().Single();
		for (var cycle = 1; cycle <= cycles; cycle++)
		{
			await root.Navigation.PushAsync(listPage, false);
			await Task.Delay(500);
			await listPage.ScrollAwayAndBack();
			if (shouldRebuild)
			{
				rebuild.Invoke(null, [new[] { typeof(CellView) }]);
				await Task.Delay(300);
				await listPage.ScrollAwayAndBack();
			}

			await root.Navigation.PopAsync(false);
			await root.Navigation.PushAsync(cover, false);
			await Task.Delay(300);
			await root.Navigation.PopAsync(false);
			Log.Write($"CYCLE {cycle} rebuild={shouldRebuild} cells created={CellView.CreatedCount}");
		}

		Log.Write("CYCLES DONE");
	}

	public async void OnHotReload(IReadOnlyList<Type> types)
	{
		// The loop opens and closes pages itself
		if (Environment.GetEnvironmentVariable("PROOF_CYCLES") is not null)
		{
			return;
		}

		updates++;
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

			await root.Navigation.PopAsync(false);
			await root.Navigation.PushAsync(cover, false);
			await Task.Delay(500);
			Log.Write($"PAGES BEFORE EDIT 8 {cover.Describe()} below: {((RootPage)root).Describe()}");
		}

		if (updates is 8)
		{
			Log.Write($"PAGES AFTER EDIT 8 {cover.Describe()} below: {((RootPage)root).Describe()}");
			window.Page = new TabbedPage { Children = { selectedTab, otherTab } };
			await Task.Delay(700);
			Log.Write($"PAGES BEFORE EDIT 9 {selectedTab.Describe()} {otherTab.Describe()}");
		}

		if (updates is 9)
		{
			Log.Write($"PAGES AFTER EDIT 9 {selectedTab.Describe()} {otherTab.Describe()}");
			window.Page = new FlyoutPage { Flyout = onlyAppearing, Detail = onlyDisappearing, IsPresented = false, FlyoutLayoutBehavior = FlyoutLayoutBehavior.Popover };
			await Task.Delay(700);
			Log.Write($"PAGES BEFORE EDIT 10 {onlyAppearing.Describe()} {onlyDisappearing.Describe()}");
		}

		if (updates is 10)
		{
			Log.Write($"PAGES AFTER EDIT 10 {onlyAppearing.Describe()} {onlyDisappearing.Describe()}");
		}

		if (updates is 11)
		{
			newPage = Texts.CreatePage();
			window.Page = newPage;
			await Task.Delay(500);
		}

		if (updates is > 10 and < 16)
		{
			Log.Write($"NEW PAGE AFTER EDIT {updates} {newPage.GetType().Name} [{(newPage.Content as Label)?.Text}] [{Texts.GetHelperText()}] loads={Loader.Loads}");
		}

		if (updates is 15)
		{
			window.Page = orderPage;
			await Task.Delay(700);
			orderPage.Fill();
			Log.Write($"PAGE BEFORE EDIT 16 {orderPage.Describe()}");
		}

		if (updates is 16)
		{
			Log.Write($"PAGE AFTER EDIT 16 {orderPage.Describe()}");
			window.Page = handlerPage;
			await Task.Delay(700);
			Log.Write($"PAGE BEFORE EDIT 17 {handlerPage.Describe()}");
		}

		if (updates is 17)
		{
			Log.Write($"PAGE AFTER EDIT 17 {handlerPage.Describe()}");
			window.Page = splashPage;
			await Task.Delay(700);
			Log.Write($"PAGE BEFORE EDIT 18 {splashPage.Describe()}");
		}

		if (updates is 18)
		{
			SplashPage.FinishLoading();
			Log.Write($"PAGE AFTER EDIT 18 {splashPage.Describe()}");
			window.Page = orderPage;
			await Task.Delay(700);
			Log.Write($"PAGE BEFORE EDIT 19 {orderPage.Describe()}");
		}

		if (updates is 19)
		{
			Log.Write($"PAGE AFTER EDIT 19 {orderPage.Describe()}");
			window.Page = tablePage;
			await Task.Delay(700);
			tablePage.AddRow("first");
			tablePage.AddRow("second");
			await Task.Delay(300);
			Log.Write($"PAGE BEFORE EDIT 20 {tablePage.Describe()}");
		}

		if (updates > 19)
		{
			Log.Write($"PAGE AFTER EDIT {updates} {tablePage.Describe()}");
		}

		Log.Write($"DONE {updates}");
	}
}
