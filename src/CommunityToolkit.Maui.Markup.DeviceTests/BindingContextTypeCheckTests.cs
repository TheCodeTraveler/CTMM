namespace CommunityToolkit.Maui.Markup.DeviceTests;

[Category(TestCategory.BindingContextTypeCheck)]
[Collection(TestCollections.DisableParallelization)]
public class BindingContextTypeCheckTests : AppTestBase
{
	readonly List<Exception> exceptions = [];
	readonly List<string> bindingContexts = [];
	readonly List<ExceptionRecordingLabel> labels = [];

	[Fact]
	public async Task CollectionViewHeaderTemplate_HeaderSetAfterTheListIsShown_ShowsTheHeaderWithoutAnException()
	{
		// Arrange
		var page = new PageViewModel();
		var list = new CollectionView
		{
			BindingContext = page,
			WidthRequest = 300,
			HeightRequest = 300,
			HeaderTemplate = new DataTemplate(() => CreateLabel().Bind(Label.TextProperty, static (HeaderInfo header) => header.Title)),
			ItemTemplate = new DataTemplate(() => CreateLabel().Bind(Label.TextProperty, static (Item item) => item.Name)),
			ItemsSource = page.Items
		};

		await ShowAsync(list, async () =>
		{
			await WaitUntilAsync(() => page.Items.All(item => IsShown(item, item.Name)), () => $"The list never showed its items. {DescribeLabels()}");

			// Act
			var header = new HeaderInfo("Header text");
			list.Header = header;

			// Assert
			await WaitUntilAsync(() => IsShown(header, header.Title), () => $"The header never showed its text. {DescribeLabels()}");
		});

		Assert.True(exceptions.Count is 0, $"Markup threw for a header template without a mistake. {DescribeLabels()}");
	}

	[Fact]
	public async Task ListViewCells_ListOnAPageWithAnotherViewModel_ShowTheirItemsWithoutAnException()
	{
		// Arrange
		var page = new PageViewModel();
#pragma warning disable CS0618 // ListView and ViewCell are obsolete, but apps still use them, and Markup's check has a rule for them
		var list = new ListView
		{
			ItemTemplate = new DataTemplate(() => new ViewCell { View = CreateLabel().Bind(Label.TextProperty, static (Item item) => item.Name) }),
			ItemsSource = page.Items
		};
#pragma warning restore CS0618
		var content = new Grid { BindingContext = page, WidthRequest = 300, HeightRequest = 300, Children = { list } };

		// Act
		await ShowAsync(content, () =>
			WaitUntilAsync(() => page.Items.All(item => IsShown(item, item.Name)), () => $"The rows never showed their items. {DescribeLabels()}"));

		// Assert
		Assert.True(exceptions.Count is 0, $"Markup threw for cells without a mistake. {DescribeLabels()}");
	}

	// Without it, the two tests above would also pass if the label missed Markup's exception
	[Fact]
	public async Task ExceptionRecordingLabel_BindingContextOfTheWrongType_RecordsMarkupsException()
	{
		// Arrange
		var label = CreateLabel().Bind(Label.TextProperty, static (Item item) => item.Name);
		await CreateHandlerAsync(label);

		// Act
		await InvokeOnMainThreadAsync(() => label.BindingContext = new PageViewModel());

		// Assert
		Assert.IsType<InvalidOperationException>(Assert.Single(exceptions));
	}

	ExceptionRecordingLabel CreateLabel()
	{
		var label = new ExceptionRecordingLabel(exceptions, bindingContexts);
		labels.Add(label);

		return label;
	}

	bool IsShown(object bindingContext, string text) =>
		labels.Any(label => ReferenceEquals(label.BindingContext, bindingContext)
			&& label.IsLoadedOnPlatform()
			&& string.Equals(NativeViews.GetText(label), text, StringComparison.Ordinal));

	string DescribeLabels() =>
		$"The labels got these BindingContexts: {string.Join(", ", bindingContexts)}. Exceptions: {exceptions.Count}. {string.Join(Environment.NewLine, exceptions)}";

	sealed record Item(string Name);

	sealed record HeaderInfo(string Title);

	sealed class PageViewModel
	{
		public IReadOnlyList<Item> Items { get; } = [new("Item 1"), new("Item 2"), new("Item 3")];
	}
}