using CommunityToolkit.Maui.Markup;

namespace HotReloadProof;

public abstract class BasePage<TViewModel> : ContentPage, IRebuildOnHotReload where TViewModel : class
{
	protected BasePage(TViewModel viewModel) => BindingContext = viewModel;
}

public sealed partial class EarlyPage : BasePage<string>
{
	int builds;

	public EarlyPage(string viewModel) : base(viewModel)
	{
		Content = Build();
	}

	protected override void OnAppearing()
	{
		base.OnAppearing();
		Log.Write($"EARLY PAGE APPEARS builds={builds} [{((Label)Content).Text}]");
	}
}

public sealed partial class LaterPage : BasePage<string>
{
	int builds;

	public LaterPage(string viewModel) : base(viewModel) => CreateUI();

	protected override void OnAppearing()
	{
		base.OnAppearing();
		Log.Write($"LATER PAGE APPEARS builds={builds} [{((Label)Content).Text}]");
	}
}
