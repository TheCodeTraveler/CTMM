namespace CommunityToolkit.Maui.Markup.Sample.Pages;

sealed partial class NavigationSamplePage : PagesSampleContentPage
{
	public NavigationSamplePage() : base("Navigation")
	{
		// iOS and Mac Catalyst show this on the back button of the page that is pushed on top of this one
		this.NavigationPageBackButtonTitle("Overview")
			.NavigationPageBackButtonAccessibilityLabel("Label of the page below")
			.Content(new VerticalStackLayout()
				.Spacing(12)
				.Padding(16)
				.Children(
					new Button()
						.Text("Open a page")
						.Style(AppStyles.ButtonStyle)
						.OnClicked(() => Navigation.PushAsync(new PushedPage())),

					new Button()
						.Text("Open without a navigation bar")
						.Style(AppStyles.ButtonStyle)
						.OnClicked(() => Navigation.PushAsync(new FullScreenPage()))));
	}
}