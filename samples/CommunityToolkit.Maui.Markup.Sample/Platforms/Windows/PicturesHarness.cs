// Fork only, for pictures: lets the capture script drive the Swipe and Refresh page from code
using Microsoft.UI.Dispatching;
using WSwipeControl = Microsoft.UI.Xaml.Controls.SwipeControl;
using WSwipeItems = Microsoft.UI.Xaml.Controls.SwipeItems;

namespace CommunityToolkit.Maui.Markup.Sample.Windows;

static class PicturesHarness
{
	static readonly HashSet<object> observedObjects = [];

	static DispatcherQueueTimer? commandTimer;

	public static void Start(Microsoft.UI.Xaml.Application application)
	{
		if (Environment.GetEnvironmentVariable("PICTURES_FOLDER") is not string folder)
		{
			return;
		}

		var control = Directory.CreateDirectory(Path.Combine(folder, "control")).FullName;

		AppDomain.CurrentDomain.UnhandledException += (_, e) => Append(folder, "crash.txt", $"AppDomain: {e.ExceptionObject}");
		TaskScheduler.UnobservedTaskException += (_, e) => Append(folder, "crash.txt", $"Unobserved task: {e.Exception}");
		application.UnhandledException += (_, e) => Append(folder, "crash.txt", $"WinUI: {e.Message}{Environment.NewLine}{e.Exception}");

		commandTimer = DispatcherQueue.GetForCurrentThread().CreateTimer();
		commandTimer.Interval = TimeSpan.FromMilliseconds(100);
		commandTimer.Tick += (_, _) => RunNextCommand(folder, control);
		commandTimer.Start();
	}

	static void RunNextCommand(string folder, string control)
	{
		var commandFile = Path.Combine(control, "command.txt");
		if (!File.Exists(commandFile))
		{
			return;
		}

		var words = File.ReadAllText(commandFile).Trim().Split(' ');
		File.Delete(commandFile);

		string reply;
		try
		{
			reply = Run(folder, words);
		}
		catch (Exception e)
		{
			reply = $"FAILED: {e}";
		}

		var temporaryFile = Path.Combine(control, "reply.tmp");
		File.WriteAllText(temporaryFile, reply);
		File.Move(temporaryFile, Path.Combine(control, "reply.txt"), true);
	}

	static string Run(string folder, string[] words)
	{
		var page = Shell.Current.CurrentPage;

		if (words[0] is "open-page")
		{
			Open(folder);
			return "navigating";
		}

		if (page is not SwipeAndRefreshPage swipeAndRefreshPage || page.BindingContext is not SwipeAndRefreshViewModel viewModel)
		{
			return $"not on the Swipe and Refresh page: {page?.GetType().Name}";
		}

		var elements = ((IVisualTreeElement)swipeAndRefreshPage).GetVisualTreeDescendants();
		var swipeViews = elements.OfType<SwipeView>().ToList();
		var refreshView = elements.OfType<RefreshView>().Single();
		Observe(folder, viewModel, swipeViews);

		SwipeView GetRow(int index) => swipeViews.First(swipeView => ReferenceEquals(swipeView.BindingContext, viewModel.Messages[index]) && swipeView.IsLoaded);

		switch (words[0])
		{
			case "open-left":
				GetRow(int.Parse(words[1], CultureInfo.InvariantCulture)).Open(OpenSwipeItem.LeftItems, false);
				return "called SwipeView.Open(OpenSwipeItem.LeftItems)";

			case "open-right":
				GetRow(int.Parse(words[1], CultureInfo.InvariantCulture)).Open(OpenSwipeItem.RightItems, false);
				return "called SwipeView.Open(OpenSwipeItem.RightItems)";

			case "close":
				foreach (var swipeView in swipeViews)
				{
					swipeView.Close(false);
				}

				return "called SwipeView.Close on every row";

			case "refresh":
				refreshView.IsRefreshing = true;
				return $"set IsRefreshing = true; it is now {refreshView.IsRefreshing}";

			case "state":
				return DescribeState(viewModel, refreshView, swipeViews);

			default:
				return $"unknown command {words[0]}";
		}
	}

	static async void Open(string folder)
	{
		try
		{
			await Shell.Current.GoToAsync(AppShell.GetRoute<SwipeAndRefreshPage, SwipeAndRefreshViewModel>());
		}
		catch (Exception e)
		{
			Append(folder, "crash.txt", $"Navigation: {e}");
		}
	}

	static void Observe(string folder, SwipeAndRefreshViewModel viewModel, List<SwipeView> swipeViews)
	{
		if (observedObjects.Add(viewModel.Messages))
		{
			viewModel.Messages.CollectionChanged += (_, e) => Append(folder, "events.txt", $"Messages {e.Action}: {string.Join(", ", e.OldItems?.OfType<MailMessage>().Select(message => message.Sender) ?? [])} -> {viewModel.Messages.Count} messages");
		}

		foreach (var swipeItem in swipeViews.SelectMany(swipeView => swipeView.LeftItems.Concat(swipeView.RightItems)).OfType<Microsoft.Maui.Controls.SwipeItem>())
		{
			if (observedObjects.Add(swipeItem))
			{
				swipeItem.Invoked += (_, _) => Append(folder, "events.txt", $"SwipeItem invoked: {swipeItem.Text} ({(swipeItem.BindingContext as MailMessage)?.Sender})");
			}
		}
	}

	static string DescribeState(SwipeAndRefreshViewModel viewModel, RefreshView refreshView, List<SwipeView> swipeViews)
	{
		var lines = new List<string>
		{
			$"IsRefreshing: {refreshView.IsRefreshing}",
			$"Messages: {string.Join(", ", viewModel.Messages.Select(message => message.IsStarred ? $"{message.Sender} (starred)" : message.Sender))}",
			$"Refresh platform view: {refreshView.Handler?.PlatformView?.GetType().FullName}"
		};

		foreach (var swipeView in swipeViews)
		{
			if (swipeView.Handler?.PlatformView is not WSwipeControl swipeControl)
			{
				continue;
			}

			var sender = (swipeView.BindingContext as MailMessage)?.Sender;
			lines.Add($"Row {sender}: MAUI left items [{DescribeItems(swipeView.LeftItems)}], right items [{DescribeItems(swipeView.RightItems)}]");
			lines.Add($"Row {sender}: WinUI left items [{DescribeItems(swipeControl.LeftItems)}], right items [{DescribeItems(swipeControl.RightItems)}]");
		}

		return string.Join(Environment.NewLine, lines);
	}

	static string DescribeItems(Microsoft.Maui.Controls.SwipeItems swipeItems) => string.Join(", ", swipeItems.Select(item => item.GetType().Name));

	static string DescribeItems(WSwipeItems? swipeItems) => swipeItems is null
		? "none"
		: $"{swipeItems.Mode}: {string.Join(", ", swipeItems.Select(item => $"{item.Text} (icon {item.IconSource?.GetType().Name ?? "none"})"))}";

	static void Append(string folder, string file, string line) =>
		File.AppendAllText(Path.Combine(folder, file), $"{DateTime.UtcNow.ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture)} {line}{Environment.NewLine}");
}
