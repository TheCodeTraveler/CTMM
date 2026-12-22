using CommunityToolkit.Maui.Markup;

// Each row is one MAUI property that the build turns into a public Markup method. The names are the released ones.

[assembly: MarkupSetter(typeof(View), nameof(View.Margin))]
