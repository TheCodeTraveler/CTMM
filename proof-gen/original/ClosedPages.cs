using CommunityToolkit.Maui.Markup;

namespace HotReloadProof;

public abstract class BasePage<TViewModel> : ContentPage, IRebuildOnHotReload where TViewModel : class
{
	protected BasePage(TViewModel viewModel) => BindingContext = viewModel;
}

public sealed partial class EarlyPage : BasePage<string>
{
	readonly Label label;
	int builds;

	public EarlyPage(string viewModel) : base(viewModel) => Content = new Label().Text("early version 1").Assign(out label).Invoke(_ => builds++);

	protected override void OnAppearing()
	{
		base.OnAppearing();
		Log.Write($"EARLY PAGE APPEARS builds={builds} readonlyFieldOnScreen={ReferenceEquals(Content, label)} [{label.Text}]");
	}
}

public sealed partial class LaterPage : BasePage<string>
{
	readonly Label label;
	int builds;

	public LaterPage(string viewModel) : base(viewModel)
	{
		this.Content = new Label().Text("later version 1").Assign(out label).Invoke(_ => builds++);
	}

	protected override void OnAppearing()
	{
		base.OnAppearing();
		Log.Write($"LATER PAGE APPEARS builds={builds} readonlyFieldOnScreen={ReferenceEquals(Content, label)} [{label.Text}]");
	}
}
