using CommunityToolkit.Maui.Markup;

namespace HotReloadProof;

// Fills a view in OnAppearing, so an edit that doesn't run OnAppearing again leaves the view empty
[RebuildOnHotReload]
public partial class FilledPage : ContentPage
{
	readonly string name;
	readonly Label filled;
	int appeared;
	int disappeared;

	public FilledPage(string name)
	{
		this.name = name;
		Title = name;
		Content = new VerticalStackLayout
		{
			Children =
			{
				new Label().Text($"{name} version 1"),
				new Label().Assign(out filled),
			}
		};
	}

	protected override void OnAppearing()
	{
		base.OnAppearing();
		appeared++;
		filled.Text = "filled";
	}

	protected override void OnDisappearing()
	{
		disappeared++;
		base.OnDisappearing();
	}

	public string Describe() => $"<{((Label)((VerticalStackLayout)Content).Children[0]).Text} appeared={appeared} disappeared={disappeared} {filled.Text ?? "empty"}>";
}

[RebuildOnHotReload]
public sealed partial class SelectedTab() : FilledPage("selected tab");

[RebuildOnHotReload]
public sealed partial class OtherTab() : FilledPage("other tab");

[RebuildOnHotReload(shouldRunOnDisappearing: false)]
public sealed partial class OnlyAppearingPage() : FilledPage("only appearing");

[RebuildOnHotReload(shouldRunOnAppearing: false)]
public sealed partial class OnlyDisappearingPage() : FilledPage("only disappearing");
