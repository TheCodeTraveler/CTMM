namespace WrongBindingContextProbe;

sealed record Scenario(string Name, Func<Window, ScenarioResult, Task> Run, bool ExpectsMarkupException = false);

static class Scenarios
{
	public static Scenario[] All { get; } =
	[
		new("A1-header-footer-not-set", static (window, result) => CollectionViewScenarios.Run(window, result, HeaderFlow.NotSet)),
		new("A2-header-footer-set-later", static (window, result) => CollectionViewScenarios.Run(window, result, HeaderFlow.SetLater)),
		new("A3-header-bound-set-later", static (window, result) => CollectionViewScenarios.Run(window, result, HeaderFlow.BoundSetLater)),
		new("B1-viewcell-viewmodel-first", static (window, result) => ListViewScenarios.RunViewCells(window, result, isViewModelSetFirst: true)),
		new("B2-viewcell-viewmodel-later", static (window, result) => ListViewScenarios.RunViewCells(window, result, isViewModelSetFirst: false)),
		new("B3-textcell", ListViewScenarios.RunTextCells),
		new("C-control", ControlScenario.Run, ExpectsMarkupException: true)
	];
}
