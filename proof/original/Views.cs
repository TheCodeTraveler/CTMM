using CommunityToolkit.Maui.Markup;

namespace HotReloadProof;

public class CardView : ContentView, IRebuildOnHotReload
{
	public CardView() => Build();

	public string Text => ((Label)Content).Text;

	public void Build() => Content = new Label().Text("card version 1");
}

public class CellView : ContentView, IRebuildOnHotReload
{
	public CellView()
	{
		CreatedCount++;
		Build();
	}

	public static int CreatedCount { get; private set; }

	public string Text => ((Label)Content).Text;

	public static string LastText { get; private set; } = "";

	public void Build()
	{
		LastText = "cell version 1";
		Content = new Label().Text(LastText);
	}
}
