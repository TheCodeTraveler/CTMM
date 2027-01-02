namespace WrongBindingContextProbe;

enum HeaderFlow
{
	NotSet,
	SetLater,
	BoundSetLater
}

static class CollectionViewScenarios
{
	const string headerText = "Header text";
	const string footerText = "Footer text";

	public static async Task Run(Window window, ScenarioResult result, HeaderFlow flow)
	{
		var headers = new List<Label>();
		var footers = new List<Label>();
		var items = new List<Label>();
		var viewModel = new PageViewModel(20);

		var list = new CollectionView
		{
			HeaderTemplate = CreateHeaderTemplate(result, "header", headers),
			FooterTemplate = CreateHeaderTemplate(result, "footer", footers),
			ItemTemplate = new DataTemplate(() =>
			{
				var label = result.Track(new Label(), "item").Bind(Label.TextProperty, static (Item item) => item.Name);
				items.Add(label);
				return label;
			})
		}.Bind(ItemsView.ItemsSourceProperty, static (PageViewModel vm) => vm.Items);

		if (flow is HeaderFlow.BoundSetLater)
		{
			list.Bind(StructuredItemsView.HeaderProperty, static (PageViewModel vm) => vm.Header);
		}

		window.Page = new ContentPage { BindingContext = viewModel, Content = list };

		if (!await Wait.TryUntil(() => items.Any(NativeViews.IsShown), TimeSpan.FromSeconds(30)))
		{
			result.Fail("The list never showed its items");
		}

		result.CollectionViewHandler = list.Handler?.GetType().FullName ?? "no handler";

		// A switch that didn't take effect would test the default handler twice and still pass.
		var expectedHandlerName = MauiProgram.CollectionViewHandlerName is "default" ? "CollectionViewHandler2" : "CollectionViewHandler";
		if (OperatingSystem.IsWindows() && !result.CollectionViewHandler.EndsWith($".{expectedHandlerName}", StringComparison.Ordinal))
		{
			result.Fail($"Expected the {expectedHandlerName} handler, but the list has {result.CollectionViewHandler}");
		}
		await Wait.UntilUnchanged(TakeSnapshot);
		LogViews("after the list is shown");

		var expectedHeader = string.Empty;
		var expectedFooter = string.Empty;

		if (flow is HeaderFlow.SetLater)
		{
			list.Header = new HeaderInfo(headerText);
			list.Footer = new HeaderInfo(footerText);
			(expectedHeader, expectedFooter) = (headerText, footerText);
		}
		else if (flow is HeaderFlow.BoundSetLater)
		{
			viewModel.Header = new HeaderInfo(headerText);
			expectedHeader = headerText;
		}

		await Wait.TryUntil(() => IsShowing(headers, expectedHeader) && IsShowing(footers, expectedFooter), TimeSpan.FromSeconds(30));
		await Wait.UntilUnchanged(TakeSnapshot);
		LogViews("at the end");

		AddTexts(result, "header", headers, expectedHeader);
		AddTexts(result, "footer", footers, expectedFooter);

		// A list may keep a recycled view without a BindingContext in its tree
		var boundItems = items.Where(static label => NativeViews.IsShown(label) && label.BindingContext is not null).ToList();
		if (boundItems.Count is 0)
		{
			result.Fail("No item view with a BindingContext is shown at the end");
		}

		foreach (var (label, index) in boundItems.Select(static (label, index) => (label, index)))
		{
			var expected = label.BindingContext is Item item ? item.Name : "the name of an Item";
			result.AddTexts(FormattableString.Invariant($"item view {index}"), expected, label.Text ?? string.Empty, GetNativeText(label));
		}

		string TakeSnapshot() => string.Join('\n',
			headers.Concat(footers).Concat(items).Where(NativeViews.IsShown).Select(static label => $"{label.Text}={GetNativeText(label)}")
				.Append(FormattableString.Invariant($"{result.BindingContextSequences.Values.Sum(static sequence => sequence.Count)}")));

		void LogViews(string when)
		{
			ProbeLog.Write($"{result.Name} {when}: {headers.Count} header view(s) created, {headers.Count(NativeViews.IsShown)} shown; {footers.Count} footer view(s) created, {footers.Count(NativeViews.IsShown)} shown");
			ProbeLog.Write($"{result.Name} {when}: all native texts in the list: {string.Join(" | ", NativeViews.GetTexts(list))}");
		}
	}

	static DataTemplate CreateHeaderTemplate(ScenarioResult result, string role, List<Label> views) => new(() =>
	{
		var label = result.Track(new Label(), role).Bind(Label.TextProperty, static (HeaderInfo header) => header.Title);
		views.Add(label);
		return label;
	});

	static string GetNativeText(Label label) => string.Join(" | ", NativeViews.GetTexts(label));

	// An empty text is also right when .NET MAUI shows no view at all
	static bool IsShowing(List<Label> views, string expected)
	{
		var shown = views.Where(NativeViews.IsShown).ToList();

		return (expected.Length is 0 || shown.Count > 0)
			&& shown.All(label => string.Equals(label.Text ?? string.Empty, expected, StringComparison.Ordinal)
				&& string.Equals(GetNativeText(label), expected, StringComparison.Ordinal));
	}

	static void AddTexts(ScenarioResult result, string role, List<Label> views, string expected)
	{
		var shown = views.Where(NativeViews.IsShown).ToList();

		if (shown.Count is 0)
		{
			if (expected.Length > 0)
			{
				result.Fail($"No {role} view is shown");
			}
			else
			{
				result.Note($"No {role} view is shown, so this scenario says nothing about the {role}");
			}
		}

		for (var index = 0; index < shown.Count; index++)
		{
			result.AddTexts(FormattableString.Invariant($"{role} view {index}"), expected, shown[index].Text ?? string.Empty, GetNativeText(shown[index]));
		}
	}
}
