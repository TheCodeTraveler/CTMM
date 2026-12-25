namespace CommunityToolkit.Maui.Markup.Sample.Pages.Base;

static class TabbedPageColorExtensions
{
	public static TTabbedPage ThemedTabColors<TTabbedPage>(this TTabbedPage tabbedPage) where TTabbedPage : TabbedPage => tabbedPage
		.AppThemeColorBinding(TabbedPage.BarBackgroundColorProperty, Color.FromArgb("FFE6D5"), Color.FromArgb("2B2B2B"))
		.AppThemeColorBinding(TabbedPage.SelectedTabColorProperty, Color.FromArgb("A8470A"), Color.FromArgb("FF9D57"))
		.AppThemeColorBinding(TabbedPage.UnselectedTabColorProperty, Color.FromArgb("5F5F5F"), Color.FromArgb("BBBBBB"));
}