using CommunityToolkit.Maui.Markup;

namespace HotReloadProof;

public class RootPage : ContentPage, IRebuildOnHotReload
{
	int builds;
	bool started;

	public RootPage() => Build();

	public void Build()
	{
		builds++;
		Content = new Grid
		{
			RowDefinitions = [new(60), new(60), new(60), new(GridLength.Star)],
			Children =
			{
				new Label().Text("root version 1").Row(0),
				new Label().Text(Texts.GetHelperText()).Row(1),
				new CardView().Row(2),
				new CollectionView { ItemsSource = Enumerable.Range(1, 200).ToList(), ItemTemplate = new DataTemplate(static () => new CellView()) }.Row(3),
			}
		};
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();
		if (!started)
		{
			started = true;
			await Driver.Start(this);
		}
	}

	public string Describe()
	{
		var grid = (Grid)Content;
		return $"builds={builds} [{((Label)grid.Children[0]).Text}] [{((Label)grid.Children[1]).Text}] [{((CardView)grid.Children[2]).Text}] [{CellView.LastText}]";
	}
}
