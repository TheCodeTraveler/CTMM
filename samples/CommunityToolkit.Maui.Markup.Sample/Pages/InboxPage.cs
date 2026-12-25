using static CommunityToolkit.Maui.Markup.GridRowsColumns;

namespace CommunityToolkit.Maui.Markup.Sample.Pages;

sealed partial class InboxPage : PagesSampleContentPage
{
	enum Row { Messages, MarkAllAsRead, Search }

	public InboxPage(InboxViewModel inboxViewModel, Action showSearch) : base("Inbox")
	{
		this.BindingContext(inboxViewModel)
			.Content(new Grid()
				.RowDefinitions(
					(Row.Messages, Star),
					(Row.MarkAllAsRead, Auto),
					(Row.Search, Auto))
				.RowSpacing(12)
				.Padding(16)
				.Children(
					new CollectionView()
						.Row(Row.Messages).Column(0)
						.ItemTemplate(new DataTemplate(static () => new Label()
							.Padding(0, 8)
							.Bind(Label.TextProperty, static (string message) => message)))
						.ItemsSource(inboxViewModel.Messages),

					new Button()
						.Row(Row.MarkAllAsRead).Column(0)
						.Text("Mark all as read")
						.Style(AppStyles.ButtonStyle)
						.BindCommand(static (InboxViewModel vm) => vm.MarkAllAsReadCommand, mode: BindingMode.OneTime),

					new Button()
						.Row(Row.Search).Column(0)
						.Text("Search messages")
						.Style(AppStyles.ButtonStyle)
						.OnClicked(showSearch)));
	}
}