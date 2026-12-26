using CommunityToolkit.Maui.Markup;

namespace HotReloadProof;

// The Build() style
public class CardView : ContentView, IRebuildOnHotReload
{
	public CardView() => Build();

	public string Text => ((Label)Content).Text;

	public void Build() => Content = new Label().Text("card version 1");
}

public partial class CellView : ContentView, IRebuildOnHotReload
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
