using static CommunityToolkit.Maui.Markup.GridRowsColumns;
using static CommunityToolkit.Maui.Markup.MarkupValues;

namespace CommunityToolkit.Maui.Markup.Sample.Pages;

sealed partial class SwipeAndRefreshPage : BaseContentPage<SwipeAndRefreshViewModel>
{
	// Opaque, so the swipe items behind a row don't show through it
	static readonly Color rowBackgroundColorLight = Colors.White,
							rowBackgroundColorDark = Color.FromArgb("#2B2B2B");

	static readonly Color archiveBackgroundColorLight = Color.FromArgb("#1E6B47"),
							archiveBackgroundColorDark = Color.FromArgb("#17533A");

	public SwipeAndRefreshPage(SwipeAndRefreshViewModel swipeAndRefreshViewModel) : base(swipeAndRefreshViewModel, "Swipe and Refresh")
	{
		// A mouse can't pull a list down.
		// Android's reused toolbar button keeps the last page's description, so this one needs its own
		this.ToolbarItems(new ToolbarItem().Text("Refresh").SemanticDescription("Refresh").Command(new RelayCommand(() => swipeAndRefreshViewModel.IsRefreshing = true)));

		Content = new Grid()
			.RowDefinitions(
				(Row.Header, Auto),
				(Row.Messages, Star))
			.RowSpacing(8)
			.Children(
				new Label()
					.Row(Row.Header).Column(0)
					.Margin(16, 12)
					.Text(OnPlatform(
						"A list of messages. Pull down or choose Refresh to load them again. Swipe a row to the left to delete it, or to the right for more actions.",
						macCatalyst: "A list of messages. Pull down with two fingers or choose Refresh to load them again. Click and drag a row to the left to delete it, or to the right for more actions.",
						windows: "A list of messages. Pull down or choose Refresh to load them again. On a touch screen, swipe a row to the left to delete it, or to the right for more actions.")),

				new RefreshView()
					.Row(Row.Messages).Column(0)
					// Android draws the indicator on a white circle in the dark theme too, so its dark color can't be pale.
					// iOS and Mac Catalyst draw a saturated color much darker, so theirs has to be pale
					.RefreshColor(
						light: Color.FromArgb("#C3560E"),
						dark: OnPlatform(Color.FromArgb("#E06A14"), iOS: Color.FromArgb("#FFC940"), macCatalyst: Color.FromArgb("#FFC940")))
					.Content(new CollectionView()
						.VerticalList(itemSpacing: 4)
						// A text EmptyView is cut off on iOS instead of wrapping
						.EmptyView(new Label().Text("No messages. Pull down or choose Refresh to load them again.").TextCenter().Padding(16))
						.ItemTemplate(() => CreateMessageRow(swipeAndRefreshViewModel))
						.Bind(ItemsView.ItemsSourceProperty, static (SwipeAndRefreshViewModel vm) => vm.Messages))
					.Command(swipeAndRefreshViewModel.RefreshCommand)
					.BindTwoWay(RefreshView.IsRefreshingProperty, static (SwipeAndRefreshViewModel vm) => vm.IsRefreshing));
	}

	enum Row { Header, Messages }

	enum MessageRow { Sender, Subject, Preview }

	enum MessageColumn { Text, Star }

	static SwipeView CreateMessageRow(SwipeAndRefreshViewModel viewModel)
	{
		var deleteItem = new SwipeItem()
			.Text("Delete", Colors.White)
			.IconImageSource(CreateIcon(IconConstants.Trash))
			.IconColor(Colors.White)
			.BackgroundColor(light: Color.FromArgb("#C62828"), dark: Color.FromArgb("#9B1C1C"));

		var starItem = new SwipeItem()
			// Windows ignores IconColor for a font icon, so the icon has its own color
			.IconImageSource(CreateIcon(IconConstants.Star).Color(light: Color.FromArgb("#3A2A00"), dark: Color.FromArgb("#FFD866")))
			.TextColor(light: Color.FromArgb("#3A2A00"), dark: Colors.White)
			.BackgroundColor(light: Color.FromArgb("#FFC940"), dark: Color.FromArgb("#6B5000"))
			.Bind(MenuItem.TextProperty,
				static (MailMessage message) => message.IsStarred,
				convert: static (bool isStarred) => isStarred ? "Unstar" : "Star");

#if IOS || MACCATALYST
		// .NET MAUI centers the icon over the title only when it lays the items out.
		// Changing IsVisible makes it do that for the new title
		starItem.OnInvoked(() => starItem.IsVisible(false).IsVisible(true));
#elif WINDOWS
		// Fork only, for pictures: the capture script tries the same relayout on Windows
		if (Environment.GetEnvironmentVariable("PICTURES_STAR_RELAYOUT") is "visibility")
		{
			starItem.OnInvoked(() =>
			{
				CommunityToolkit.Maui.Markup.Sample.Windows.PicturesHarness.Note("relayout: IsVisible off and on");
				starItem.IsVisible(false).IsVisible(true);
			});
		}
#endif

		var archiveItemView = new SwipeItemView()
			.Width(100)
			.BackgroundColor(light: archiveBackgroundColorLight, dark: archiveBackgroundColorDark)
			.Content(new Label()
				.TextColor(Colors.White)
				.TextCenter()
				// Without it, a screen reader also reads the icon's character
				.SemanticDescription("Archive")
				.FormattedText(
					new Span().Text(IconConstants.Archive).Font(family: "FontAwesome", size: 20),
					// The native swipe items beside it use a bigger title on iOS and Mac Catalyst
					new Span().Text("\nArchive").FontSize(OnPlatform(14.0, iOS: 18, macCatalyst: 18))));

		// Windows doesn't show a SwipeItemView, so there Archive is a SwipeItem
		var archiveItemForWindows = new SwipeItem()
			.Text("Archive", Colors.White)
			.IconImageSource(CreateIcon(IconConstants.Archive).Color(Colors.White))
			.BackgroundColor(light: archiveBackgroundColorLight, dark: archiveBackgroundColorDark);

		// Hidden until the app has a spam folder
		var spamItem = new SwipeItem()
			.Text("Spam", Colors.White)
			.BackgroundColor(Colors.DimGray)
			.IsVisible(false);

		var swipeView = new SwipeView()
			.Threshold(60)
			.RightItems(SwipeMode.Execute, deleteItem)
			.LeftItems(SwipeMode.Reveal, SwipeBehaviorOnInvoked.RemainOpen,
				OperatingSystem.IsWindows() ? [starItem, archiveItemForWindows, spamItem] : [starItem, archiveItemView, spamItem])
			.Content(CreateMessageContent())
			// A template builds the row before it has a message, so the commands get the message here
			.OnBindingContextChanged((SwipeView swipeView, MailMessage message) =>
			{
				// Android reuses an open row for another message; .NET MAUI closes it only on iOS and Mac Catalyst
				swipeView.Close(animated: false);
				deleteItem.Command(viewModel.DeleteCommand, message);
				starItem.Command(viewModel.ToggleStarCommand, message);
				archiveItemView.Command(viewModel.ArchiveCommand, message);
				archiveItemForWindows.Command(viewModel.ArchiveCommand, message);
			});

#if WINDOWS
		// Fork only, for pictures: builds the native items again without hiding one
		if (Environment.GetEnvironmentVariable("PICTURES_STAR_RELAYOUT") is "rebuild")
		{
			starItem.OnInvoked(() =>
			{
				CommunityToolkit.Maui.Markup.Sample.Windows.PicturesHarness.Note("relayout: LeftItems built again");
				swipeView.Handler?.UpdateValue(nameof(SwipeView.LeftItems));
			});
		}
#endif

		return swipeView;
	}

	static Grid CreateMessageContent() => new Grid()
		.RowDefinitions(
			(MessageRow.Sender, Auto),
			(MessageRow.Subject, Auto),
			(MessageRow.Preview, Auto))
		.ColumnDefinitions(
			(MessageColumn.Text, Star),
			// A fixed width, so the text doesn't move when the star appears
			(MessageColumn.Star, 24))
		.RowSpacing(2)
		.ColumnSpacing(12)
		.Padding(16, 12)
		.BackgroundColor(light: rowBackgroundColorLight, dark: rowBackgroundColorDark)
		.Children(
			new Label()
				.Row(MessageRow.Sender).Column(MessageColumn.Text)
				.Bold()
				.Bind(Label.TextProperty, static (MailMessage message) => message.Sender, mode: BindingMode.OneTime),

			new Label()
				.Row(MessageRow.Subject).Column(MessageColumn.Text)
				.MaxLines(1)
				.LineBreakMode(LineBreakMode.TailTruncation)
				.Bind(Label.TextProperty, static (MailMessage message) => message.Subject, mode: BindingMode.OneTime),

			new Label()
				.Row(MessageRow.Preview).Column(MessageColumn.Text)
				.FontSize(13)
				.TextColor(light: Color.FromArgb("#666666"), dark: Color.FromArgb("#C8C0BA"))
				.MaxLines(1)
				.LineBreakMode(LineBreakMode.TailTruncation)
				.Bind(Label.TextProperty, static (MailMessage message) => message.Preview, mode: BindingMode.OneTime),

			new Label()
				.Row(MessageRow.Sender).RowSpan(3).Column(MessageColumn.Star)
				.Center()
				.Text(IconConstants.Star)
				.Font(family: "FontAwesome", size: 18)
				.TextColor(light: Color.FromArgb("#B26B00"), dark: Color.FromArgb("#FFC940"))
				.SemanticDescription("Starred")
				.Bind(VisualElement.IsVisibleProperty, static (MailMessage message) => message.IsStarred));

	static FontImageSource CreateIcon(string glyph) => new FontImageSource().FontFamily("FontAwesome").Glyph(glyph).Size(20);
}