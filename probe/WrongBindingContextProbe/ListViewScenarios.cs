namespace WrongBindingContextProbe;

#pragma warning disable CS0618 // ListView and its cells are obsolete, and they are what the probe tests
static class ListViewScenarios
{
	const int itemCount = 50;

	public static Task RunViewCells(Window window, ScenarioResult result, bool isViewModelSetFirst)
	{
		var cells = new List<Cell>();
		var template = new DataTemplate(() =>
		{
			var label = result.Track(new Label(), "label").Bind(Label.TextProperty, static (Item item) => item.Name);
			var cell = result.Track(new ViewCell(), "cell");
			cell.View = label;
			cells.Add(cell);
			return cell;
		});

		return Run(window, result, template, cells, isViewModelSetFirst);
	}

	public static Task RunTextCells(Window window, ScenarioResult result)
	{
		var cells = new List<Cell>();
		var template = new DataTemplate(() =>
		{
			var cell = result.Track(new TextCell(), "cell").Bind(TextCell.TextProperty, static (Item item) => item.Name);
			cells.Add(cell);
			return cell;
		});

		return Run(window, result, template, cells, isViewModelSetFirst: true);
	}

	static async Task Run(Window window, ScenarioResult result, DataTemplate template, List<Cell> cells, bool isViewModelSetFirst)
	{
		var viewModel = new PageViewModel(itemCount);
		var list = new ListView { ItemTemplate = template }.Bind(ListView.ItemsSourceProperty, static (PageViewModel vm) => vm.Items);
		var page = new ContentPage();

		if (isViewModelSetFirst)
		{
			page.BindingContext = viewModel;
			page.Content = list;
			window.Page = page;
		}
		else
		{
			page.Content = list;
			window.Page = page;

			if (!await Wait.TryUntil(() => NativeViews.IsShown(list), TimeSpan.FromSeconds(30)))
			{
				result.Fail("The page never showed the list");
			}

			page.BindingContext = viewModel;
		}

		await CheckRows(result, "before scrolling", list, viewModel, cells, requiredIndex: 0);

		list.ScrollTo(viewModel.Items[^1], ScrollToPosition.End, animated: false);
		await CheckRows(result, "after scrolling", list, viewModel, cells, requiredIndex: itemCount - 1);
	}

	static async Task CheckRows(ScenarioResult result, string phase, ListView list, PageViewModel viewModel, List<Cell> cells, int requiredIndex)
	{
		await Wait.TryUntil(() =>
		{
			var rows = NativeViews.GetRows(list, cells);

			return rows.Any(row => row.Index == requiredIndex)
				&& rows.All(row => string.Equals(GetCellText(row.Cell), viewModel.Items[row.Index].Name, StringComparison.Ordinal)
					&& string.Equals(string.Join(" | ", row.Texts), viewModel.Items[row.Index].Name, StringComparison.Ordinal));
		}, TimeSpan.FromSeconds(30));

		await Wait.UntilUnchanged(() => string.Join('\n',
			NativeViews.GetRows(list, cells).Select(static row => FormattableString.Invariant($"{row.Index} {GetCellText(row.Cell)} {string.Join(" | ", row.Texts)}"))
				.Append(FormattableString.Invariant($"{result.BindingContextSequences.Values.Sum(static sequence => sequence.Count)}"))));

		var finalRows = NativeViews.GetRows(list, cells);
		ProbeLog.Write($"{result.Name} {phase}: {cells.Count} cell(s) created, rows {string.Join(',', finalRows.Select(static row => row.Index))}");

		if (finalRows.All(row => row.Index != requiredIndex))
		{
			result.Fail(FormattableString.Invariant($"{phase}: row {requiredIndex} never appeared"));
		}

		foreach (var row in finalRows)
		{
			result.AddTexts(FormattableString.Invariant($"{phase} row {row.Index}"), viewModel.Items[row.Index].Name, GetCellText(row.Cell), string.Join(" | ", row.Texts));
		}
	}

	static string GetCellText(Cell? cell) => cell switch
	{
		ViewCell { View: Label label } => label.Text ?? string.Empty,
		TextCell textCell => textCell.Text ?? string.Empty,
		_ => "no .NET MAUI cell found"
	};
}
#pragma warning restore CS0618
