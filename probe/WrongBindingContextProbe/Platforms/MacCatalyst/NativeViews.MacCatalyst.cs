using Microsoft.Maui.Controls.Handlers.Compatibility;
using UIKit;

namespace WrongBindingContextProbe;

#pragma warning disable CS0618 // ListView and its cells are obsolete, and they are what the probe tests
static partial class NativeViews
{
	public static partial bool IsShown(VisualElement view) => view.Handler?.PlatformView is UIView { Window: not null };

	public static partial IReadOnlyList<string> GetTexts(VisualElement view) =>
		view.Handler?.PlatformView is UIView platformView ? GetTexts(platformView) : [];

	public static partial IReadOnlyList<NativeRow> GetRows(ListView listView, IReadOnlyList<Cell> createdCells)
	{
		if (listView.Handler?.PlatformView is not UIView platformView
			|| GetSelfAndDescendants(platformView).OfType<UITableView>().FirstOrDefault() is not UITableView table)
		{
			return [];
		}

		var rows = new List<NativeRow>();
		foreach (var tableCell in table.VisibleCells)
		{
			if (table.IndexPathForCell(tableCell) is not Foundation.NSIndexPath indexPath)
			{
				continue;
			}

			var cell = createdCells.FirstOrDefault(cell => cell is ViewCell { View.Handler.PlatformView: UIView native } && native.IsDescendantOfView(tableCell))
				?? (tableCell as CellTableViewCell)?.Cell;

			rows.Add(new NativeRow((int)indexPath.Row, cell, GetTexts(tableCell)));
		}

		return [.. rows.OrderBy(static row => row.Index)];
	}

	static List<string> GetTexts(UIView root) =>
		[.. GetSelfAndDescendants(root).OfType<UILabel>().Select(static label => label.Text ?? string.Empty).Where(static text => text.Length > 0)];

	static IEnumerable<UIView> GetSelfAndDescendants(UIView root) =>
		[root, .. root.Subviews.SelectMany(GetSelfAndDescendants)];
}
#pragma warning restore CS0618
