using CommunityToolkit.Maui.Markup;

namespace HotReloadProof;

static class Texts
{
	public static string GetHelperText() => "helper version 1";

	public static ContentPage CreatePage() => new();
}

static class Loader
{
	public static int Loads { get; private set; }

	public static void Load() => Loads++;
}
