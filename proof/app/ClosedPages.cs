using CommunityToolkit.Maui.Markup;

namespace HotReloadProof;

public class EarlyPage : ContentPage, IRebuildOnHotReload
{
	int builds;

	public EarlyPage() => Build();

	public void Build()
	{
		builds++;
		Content = new Label().Text("early version 1");
	}

	protected override void OnAppearing()
	{
		base.OnAppearing();
		Log.Write($"EARLY PAGE APPEARS builds={builds} [{((Label)Content).Text}]");
	}
}

public class LaterPage : ContentPage, IRebuildOnHotReload
{
	int builds;

	public LaterPage() => Build();

	public void Build()
	{
		builds++;
		Content = new Label().Text("later version 1");
	}

	protected override void OnAppearing()
	{
		base.OnAppearing();
		Log.Write($"LATER PAGE APPEARS builds={builds} [{((Label)Content).Text}]");
	}
}
