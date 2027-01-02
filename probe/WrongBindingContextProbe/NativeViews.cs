namespace WrongBindingContextProbe;

#pragma warning disable CS0618 // ListView and its cells are obsolete, and they are what the probe tests
sealed record NativeRow(int Index, Cell? Cell, IReadOnlyList<string> Texts);

static partial class NativeViews
{
	public static partial bool IsShown(VisualElement view);

	public static partial IReadOnlyList<string> GetTexts(VisualElement view);

	public static partial IReadOnlyList<NativeRow> GetRows(ListView listView, IReadOnlyList<Cell> createdCells);
}
#pragma warning restore CS0618
