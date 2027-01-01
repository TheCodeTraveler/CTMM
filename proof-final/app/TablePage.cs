using CommunityToolkit.Maui.Markup;

namespace HotReloadProof;

// Other code adds rows to one grid, and columns and a position to another one
[RebuildOnHotReload]
public sealed partial class TablePage : ContentPage
{
	readonly Grid table;
	readonly Grid body;
	readonly Label details;

	public TablePage()
	{
		Content = new VerticalStackLayout
		{
			new Grid { RowDefinitions = [new RowDefinition(40)] }.Assign(out table),
			new Grid
			{
				new Label().Text("list"),
				new Label().Text("details").Column(0).Assign(out details),
			}.Assign(out body),
			new Label().Text("table version 1"),
		};
		SizeChanged += OnPageSizeChanged;
	}

	public void AddRow(string name)
	{
		table.RowDefinitions.Add(new RowDefinition(20));
		table.Add(new Label().Text(name), 0, table.RowDefinitions.Count - 1);
	}

	// From the screen, because the fields hold the views of the last edit, also when it threw
	public string Describe()
	{
		var content = (VerticalStackLayout)Content;
		var (shownTable, shownBody) = ((Grid)content.Children[0], (Grid)content.Children[1]);
		return $"<{((Label)content.Children[2]).Text} rows={shownTable.RowDefinitions.Count} names={string.Join(",", shownTable.Children.OfType<Label>().Select(static label => $"{label.Text}@{Grid.GetRow(label)}"))} columns={shownBody.ColumnDefinitions.Count} details@{Grid.GetColumn((Label)shownBody.Children[1])} height={shownTable.Height}>";
	}

	void OnPageSizeChanged(object? sender, EventArgs e)
	{
		if (body.ColumnDefinitions.Count is 0)
		{
			body.ColumnDefinitions = [new ColumnDefinition(200), new ColumnDefinition()];
			Grid.SetColumn(details, 1);
		}
	}
}
