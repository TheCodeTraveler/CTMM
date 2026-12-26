using CommunityToolkit.Maui.Markup;

namespace VsProof;

public sealed partial class BuildPage : ContentPage, IRebuildOnHotReload
{
	public BuildPage() => Content = Build();

	static Label Build() => new Label().Text("build version 1");

	public string Describe() => $"[{((Label)Content).Text}]";
}
