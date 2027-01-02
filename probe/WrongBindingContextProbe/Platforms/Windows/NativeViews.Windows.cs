using CellControl = Microsoft.Maui.Controls.Platform.Compatibility.CellControl;
using DependencyObject = Microsoft.UI.Xaml.DependencyObject;
using FrameworkElement = Microsoft.UI.Xaml.FrameworkElement;
using ListViewBase = Microsoft.UI.Xaml.Controls.ListViewBase;
using TextBlock = Microsoft.UI.Xaml.Controls.TextBlock;
using VisualTreeHelper = Microsoft.UI.Xaml.Media.VisualTreeHelper;

namespace WrongBindingContextProbe;

#pragma warning disable CS0618 // ListView and its cells are obsolete, and they are what the probe tests
static partial class NativeViews
{
	public static partial bool IsShown(VisualElement view) => view.Handler?.PlatformView is FrameworkElement { IsLoaded: true };

	public static partial IReadOnlyList<string> GetTexts(VisualElement view) =>
		view.Handler?.PlatformView is DependencyObject platformView ? GetTexts(platformView) : [];

	public static partial IReadOnlyList<NativeRow> GetRows(ListView listView, IReadOnlyList<Cell> createdCells)
	{
		if (listView.Handler?.PlatformView is not DependencyObject platformView
			|| GetSelfAndDescendants(platformView).OfType<ListViewBase>().FirstOrDefault() is not ListViewBase list)
		{
			return [];
		}

		var rows = new List<NativeRow>();
		for (var index = 0; index < list.Items.Count; index++)
		{
			if (list.ContainerFromIndex(index) is not DependencyObject container)
			{
				continue;
			}

			var cell = GetSelfAndDescendants(container).OfType<CellControl>().FirstOrDefault()?.Cell;
			rows.Add(new NativeRow(index, cell, GetTexts(container)));
		}

		return rows;
	}

	static List<string> GetTexts(DependencyObject root) =>
		[.. GetSelfAndDescendants(root).OfType<TextBlock>().Select(static textBlock => textBlock.Text).Where(static text => text.Length > 0)];

	static IEnumerable<DependencyObject> GetSelfAndDescendants(DependencyObject root)
	{
		yield return root;

		for (var index = 0; index < VisualTreeHelper.GetChildrenCount(root); index++)
		{
			foreach (var descendant in GetSelfAndDescendants(VisualTreeHelper.GetChild(root, index)))
			{
				yield return descendant;
			}
		}
	}
}
#pragma warning restore CS0618
