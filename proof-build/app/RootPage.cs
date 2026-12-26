using CommunityToolkit.Maui.Markup;

namespace HotReloadProof;

public partial class RootPage : ContentPage, IRebuildOnHotReload
{
	readonly string topic;
	readonly Label rootLabel;
	readonly Label helperLabel;
	readonly CardView card;

	int builds;
	bool started;

	public RootPage(string topic)
	{
		this.topic = topic;

		Content = new Grid
		{
			RowDefinitions = [new(60), new(60), new(60), new(GridLength.Star)],
			Children =
			{
				new Label().Text($"root version 1 {this.topic}").Row(0).Assign(out rootLabel),
				new Label().Text(Texts.GetHelperText()).Row(1).Assign(out helperLabel),
				new CardView().Row(2).Assign(out card),
				new CollectionView { ItemsSource = Enumerable.Range(1, 200).ToList(), ItemTemplate = new DataTemplate(static () => new CellView()) }.Row(3),
			}
		}.Invoke(_ => builds++);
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
		var children = ((Grid)Content).Children;
		var areFieldsOnScreen = ReferenceEquals(children[0], rootLabel) && ReferenceEquals(children[1], helperLabel) && ReferenceEquals(children[2], card) && rootLabel.Handler is not null;
		return $"builds={builds} readonlyFieldsOnScreen={areFieldsOnScreen} [{rootLabel.Text}] [{helperLabel.Text}] [{card.Text}] [{CellView.LastText}]";
	}
}
