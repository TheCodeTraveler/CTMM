using CommunityToolkit.Maui.Markup;

namespace HotReloadProof;

public abstract class BasePage<TViewModel> : ContentPage where TViewModel : class
{
	protected BasePage(TViewModel viewModel) => BindingContext = viewModel;
}

[RebuildOnHotReload]
public sealed partial class EarlyPage : BasePage<string>
{
	readonly Label label;

	public EarlyPage(string viewModel) : base(viewModel) => Content = new Label().Text("early version 1").Assign(out label);

	protected override void OnAppearing()
	{
		base.OnAppearing();
		Log.Write($"EARLY PAGE APPEARS readonlyFieldOnScreen={ReferenceEquals(Content, label)} [{label.Text}]");
	}
}

[RebuildOnHotReload]
public sealed partial class LaterPage : BasePage<string>
{
	readonly Label label;

	public LaterPage(string viewModel) : base(viewModel)
	{
		this.Content = new Label().Text("later version 1").Assign(out label);
	}

	protected override void OnAppearing()
	{
		base.OnAppearing();
		Log.Write($"LATER PAGE APPEARS readonlyFieldOnScreen={ReferenceEquals(Content, label)} [{label.Text}]");
	}
}
