namespace CommunityToolkit.Maui.Markup.Sample.Pages;

sealed partial class PushedPage : PagesSampleContentPage
{
	public PushedPage() : base("Pushed")
	{
		this.Content(new Label()
			.Text("The back button leads to the Navigation page")
			.Padding(16));
	}
}