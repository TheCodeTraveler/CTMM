using CommunityToolkit.Maui.Markup;

namespace HotReloadProof;

public partial class CardView : ContentView, IRebuildOnHotReload
{
	public CardView() => Build();

	public string Text => ((Label)Content).Text;
}
