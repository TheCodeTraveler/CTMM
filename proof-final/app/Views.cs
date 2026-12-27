using CommunityToolkit.Maui.Markup;

namespace HotReloadProof;

[RebuildOnHotReload]
public partial class CardView : ContentView
{
	public CardView() => Build();

	public string Text => ((Label)Content).Text;

	void Build() => Content = new Label().Text("card version 1");
}

[RebuildOnHotReload]
public partial class CellView : ContentView
{
	readonly Label label;

	public CellView()
	{
		CreatedCount++;
		Content = new Label().Text("cell version 1").Assign(out label).Invoke(static label => LastText = label.Text);
	}

	public static int CreatedCount { get; private set; }

	public string Text => label.Text;

	public static string LastText { get; private set; } = "";
}
