using CommunityToolkit.Maui.Markup;

namespace HotReloadProof;

public sealed partial class EarlyPage
{
	Label Build() => new Label().Text("early version 1").Invoke(_ => builds++);
}

public sealed partial class LaterPage
{
	void CreateUI()
	{
		Content = new Label().Text("later version 1").Invoke(_ => builds++);
	}
}
