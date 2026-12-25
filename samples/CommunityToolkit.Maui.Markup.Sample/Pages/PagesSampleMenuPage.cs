namespace CommunityToolkit.Maui.Markup.Sample.Pages;

sealed partial class PagesSampleMenuPage : ContentPage
{
	public PagesSampleMenuPage(Action showTabs, Action showTopicTabs, Action showSamples)
	{
		// .NET MAUI throws when a flyout page has no title. iOS and Mac Catalyst show its icon on the button that opens it
		this.Title("Menu")
			.IconImageSource(new FontImageSource { FontFamily = "FontAwesome", Glyph = "\uf0c9", Size = 20 }
				.AppThemeColorBinding(FontImageSource.ColorProperty, Colors.Black, Colors.White))
			.Content(new VerticalStackLayout()
				.Spacing(12)
				.Padding(16)
				.Children(
					CreateMenuButton("Tabs", showTabs),
					CreateMenuButton("Tabs from a list", showTopicTabs),
					CreateMenuButton("Back to samples", showSamples)));
	}

	static Button CreateMenuButton(string text, Action show) => new Button()
		.Text(text)
		.Style(AppStyles.ButtonStyle)
		.OnClicked(show);
}