using CommunityToolkit.Maui.Markup;

namespace HotReloadProof;

// Builds its UI like many real pages: locals, statements before and after Content, a method, a parameter
[RebuildOnHotReload]
public partial class RootPage : ContentPage
{
	readonly string topic;
	readonly Label rootLabel;
	readonly Label helperLabel;
	readonly Label filledLabel;
	readonly CardView card;

	int appeared;
	int disappeared;
	bool started;

	public RootPage(string topic)
	{
		this.topic = topic;

		var grid = new Grid { RowDefinitions = [new(60), new(60), new(60), new(60), new(GridLength.Star)] };
		rootLabel = new Label().Text($"root version 1 {topic}").Row(0);
		grid.Children.Add(rootLabel);

		Content = grid;

		grid.Children.Add(new Label().Text(Texts.GetHelperText()).Row(1).Assign(out helperLabel));
		grid.Children.Add(new CardView().Row(2).Assign(out card));
		grid.Children.Add(new Label().Row(3).Assign(out filledLabel));
		grid.Children.Add(CreateList().Row(4));
	}

	static CollectionView CreateList() => new() { ItemsSource = Enumerable.Range(1, 200).ToList(), ItemTemplate = new DataTemplate(static () => new CellView()) };

	protected override async void OnAppearing()
	{
		base.OnAppearing();
		appeared++;
		filledLabel.Text = $"filled for {rootLabel.Text}";
		if (!started)
		{
			started = true;
			await Driver.Start(this);
		}
	}

	protected override void OnDisappearing()
	{
		disappeared++;
		base.OnDisappearing();
	}

	public string Describe()
	{
		var children = ((Grid)Content).Children;
		var areFieldsOnScreen = children.Count is 5 && ReferenceEquals(children[0], rootLabel) && ReferenceEquals(children[1], helperLabel) && ReferenceEquals(children[2], card) && ReferenceEquals(children[3], filledLabel) && rootLabel.Handler is not null;
		return $"appeared={appeared} disappeared={disappeared} readonlyFieldsOnScreen={areFieldsOnScreen} [{rootLabel.Text}] [{helperLabel.Text}] [{card.Text}] [{CellView.LastText}] [{filledLabel.Text ?? "empty"}]";
	}
}
