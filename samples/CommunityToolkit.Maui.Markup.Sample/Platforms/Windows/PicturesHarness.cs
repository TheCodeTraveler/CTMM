// Fork only, for pictures: lets the capture script drive the Swipe and Refresh page from code
using Microsoft.UI.Dispatching;

namespace CommunityToolkit.Maui.Markup.Sample.Windows;

static class PicturesHarness
{
	static readonly HashSet<object> observedObjects = [];

	static DispatcherQueueTimer? commandTimer;

	public static void Note(string line)
	{
		if (Environment.GetEnvironmentVariable("PICTURES_FOLDER") is string folder)
		{
			Append(folder, "events.txt", line);
		}
	}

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
		Observe(folder, viewModel, refreshView, swipeViews);

		SwipeView GetRow(int index) => swipeViews.First(swipeView => ReferenceEquals(swipeView.BindingContext, viewModel.Messages[index]) && swipeView.IsLoaded);

		switch (words[0])
		{
			case "open-left":
				GetRow(int.Parse(words[1], CultureInfo.InvariantCulture)).Open(OpenSwipeItem.LeftItems, false);
				return "called SwipeView.Open(OpenSwipeItem.LeftItems)";

			case "close":
				foreach (var swipeView in swipeViews)
				{
					swipeView.Close(false);
				}

				return "called SwipeView.Close on every row";

			case "messages":
				return $"count={viewModel.Messages.Count};{string.Join('|', viewModel.Messages.Select(message => message.Sender))}";

			case "delete-all":
				foreach (var message in viewModel.Messages.ToList())
				{
					viewModel.DeleteCommand.Execute(message);
				}

				return "executed DeleteCommand for every remaining message";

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

	static void Observe(string folder, SwipeAndRefreshViewModel viewModel, RefreshView refreshView, List<SwipeView> swipeViews)
	{
		if (observedObjects.Add(viewModel.Messages))
		{
			viewModel.Messages.CollectionChanged += (_, e) => Append(folder, "events.txt", $"Messages {e.Action}: {string.Join(", ", e.OldItems?.OfType<MailMessage>().Select(message => message.Sender) ?? [])} -> {viewModel.Messages.Count} messages");
		}

		if (observedObjects.Add(refreshView))
		{
			refreshView.PropertyChanged += (_, e) =>
			{
				if (e.PropertyName == RefreshView.IsRefreshingProperty.PropertyName)
				{
					Append(folder, "events.txt", $"IsRefreshing: {refreshView.IsRefreshing}");
				}
			};
		}

		foreach (var swipeItem in swipeViews.SelectMany(swipeView => swipeView.LeftItems.Concat(swipeView.RightItems)).OfType<Microsoft.Maui.Controls.SwipeItem>())
		{
			if (observedObjects.Add(swipeItem))
			{
				swipeItem.Invoked += (_, _) => Append(folder, "events.txt", $"SwipeItem invoked: {swipeItem.Text} ({(swipeItem.BindingContext as MailMessage)?.Sender}), command: {GetCommandName(viewModel, swipeItem)}");
			}
		}
	}

	static string GetCommandName(SwipeAndRefreshViewModel viewModel, Microsoft.Maui.Controls.SwipeItem swipeItem) => swipeItem.Command switch
	{
		null => "none",
		var command when ReferenceEquals(command, viewModel.ArchiveCommand) => "ArchiveCommand",
		var command when ReferenceEquals(command, viewModel.DeleteCommand) => "DeleteCommand",
		var command when ReferenceEquals(command, viewModel.ToggleStarCommand) => "ToggleStarCommand",
		_ => "another command"
	};

	// WinUI's SwipeItems throws NotImplementedException when enumerated, so only .NET MAUI's side is described
	static string DescribeState(SwipeAndRefreshViewModel viewModel, RefreshView refreshView, List<SwipeView> swipeViews)
	{
		var lines = new List<string>
		{
			$"IsRefreshing: {refreshView.IsRefreshing}",
			$"Messages ({viewModel.Messages.Count}): {string.Join(", ", viewModel.Messages.Select(message => message.IsStarred ? $"{message.Sender} (starred)" : message.Sender))}",
			$"Refresh platform view: {refreshView.Handler?.PlatformView?.GetType().FullName}"
		};

		foreach (var swipeView in swipeViews)
		{
			try
			{
				var sender = (swipeView.BindingContext as MailMessage)?.Sender;
				lines.Add($"Row {sender}: left items [{DescribeItems(swipeView.LeftItems)}], right items [{DescribeItems(swipeView.RightItems)}], native buttons [{DescribeNativeButtons(swipeView)}]");
			}
			catch (Exception e)
			{
				lines.Add($"Row not described: {e.GetType().Name}: {e.Message}");
			}
		}

		return string.Join(Environment.NewLine, lines);
	}

	// WinUI builds these only while a row is open, and copies each title when it builds them
	static string DescribeNativeButtons(SwipeView swipeView)
	{
		if (swipeView.Handler?.PlatformView is not Microsoft.UI.Xaml.DependencyObject platformView)
		{
			return "no platform view";
		}

		return string.Join(", ", GetDescendants(platformView)
			.OfType<Microsoft.UI.Xaml.Controls.AppBarButton>()
			.Select(button => string.Create(CultureInfo.InvariantCulture, $"{button.Label} {button.ActualWidth:0}x{button.ActualHeight:0}")));
	}

	static IEnumerable<Microsoft.UI.Xaml.DependencyObject> GetDescendants(Microsoft.UI.Xaml.DependencyObject parent)
	{
		for (var index = 0; index < Microsoft.UI.Xaml.Media.VisualTreeHelper.GetChildrenCount(parent); index++)
		{
			var child = Microsoft.UI.Xaml.Media.VisualTreeHelper.GetChild(parent, index);
			yield return child;

			foreach (var descendant in GetDescendants(child))
			{
				yield return descendant;
			}
		}
	}

	static string DescribeItems(Microsoft.Maui.Controls.SwipeItems swipeItems) => string.Join(", ", swipeItems.Select(item => item switch
	{
		Microsoft.Maui.Controls.SwipeItem swipeItem => $"SwipeItem {swipeItem.Text}{(swipeItem.IsVisible ? "" : " (hidden)")}",
		_ => item.GetType().Name
	}));

	static void Append(string folder, string file, string line) =>
		File.AppendAllText(Path.Combine(folder, file), $"{DateTime.UtcNow.ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture)} {line}{Environment.NewLine}");
}
