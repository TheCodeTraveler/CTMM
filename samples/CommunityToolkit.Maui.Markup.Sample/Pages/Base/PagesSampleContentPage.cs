namespace CommunityToolkit.Maui.Markup.Sample.Pages.Base;

abstract class PagesSampleContentPage : ContentPage
{
	protected PagesSampleContentPage(string pageTitle)
	{
		// The default icon color is hard to read on the orange navigation bar
		this.Title(pageTitle)
			.AppThemeColorBinding(NavigationPage.IconColorProperty, Colors.Black, Colors.White);
	}
}