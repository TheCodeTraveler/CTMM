using System.Collections.Immutable;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>
/// What .NET MAUI only knows at run time: which of its properties are two-way or one-way-to-source by default, and which types have a two-way property as Markup's default.
/// MauiDefaultBindingModesTests compares both with the real values.
/// </summary>
static class MauiDefaultBindingModes
{
	/// <summary>Keyed by the type that has the field, such as <c>Microsoft.Maui.Controls.InputView.TextProperty</c>. Read-only properties are left out: they can only be bound OneWayToSource.</summary>
	public static ImmutableHashSet<string> TwoWayFields { get; } = ImmutableHashSet.Create(
		StringComparer.Ordinal,
		"Microsoft.Maui.Controls.CarouselView.CurrentItemProperty",
		"Microsoft.Maui.Controls.CarouselView.PositionProperty",
		"Microsoft.Maui.Controls.CheckBox.IsCheckedProperty",
		"Microsoft.Maui.Controls.DatePicker.DateProperty",
		"Microsoft.Maui.Controls.DatePicker.IsOpenProperty",
		"Microsoft.Maui.Controls.Editor.TextProperty",
		"Microsoft.Maui.Controls.Entry.TextProperty",
		"Microsoft.Maui.Controls.EntryCell.TextProperty",
		"Microsoft.Maui.Controls.IndicatorView.PositionProperty",
		"Microsoft.Maui.Controls.InputView.TextProperty",
		"Microsoft.Maui.Controls.ListView.IsRefreshingProperty",
		"Microsoft.Maui.Controls.Picker.IsOpenProperty",
		"Microsoft.Maui.Controls.Picker.SelectedIndexProperty",
		"Microsoft.Maui.Controls.Picker.SelectedItemProperty",
		"Microsoft.Maui.Controls.RadioButton.IsCheckedProperty",
		"Microsoft.Maui.Controls.RadioButtonGroup.SelectedValueProperty",
		"Microsoft.Maui.Controls.RefreshView.IsRefreshingProperty",
		"Microsoft.Maui.Controls.SearchBar.TextProperty",
		"Microsoft.Maui.Controls.SearchHandler.QueryProperty",
		"Microsoft.Maui.Controls.SelectableItemsView.SelectedItemProperty",
		"Microsoft.Maui.Controls.Shell.CurrentItemProperty",
		"Microsoft.Maui.Controls.Shell.FlyoutIsPresentedProperty",
		"Microsoft.Maui.Controls.ShellItem.CurrentItemProperty",
		"Microsoft.Maui.Controls.ShellSection.CurrentItemProperty",
		"Microsoft.Maui.Controls.Slider.ValueProperty",
		"Microsoft.Maui.Controls.Stepper.ValueProperty",
		"Microsoft.Maui.Controls.Switch.IsToggledProperty",
		"Microsoft.Maui.Controls.SwitchCell.OnProperty",
		"Microsoft.Maui.Controls.TimePicker.IsOpenProperty",
		"Microsoft.Maui.Controls.TimePicker.TimeProperty");

	public static ImmutableHashSet<string> OneWayToSourceFields { get; } = ImmutableHashSet.Create(
		StringComparer.Ordinal,
		"Microsoft.Maui.Controls.ListView.SelectedItemProperty",
		"Microsoft.Maui.Controls.LongPressGestureRecognizer.StateProperty");

	/// <summary>The types in Markup's built-in default table whose default property is two-way, and that property's name.</summary>
	public static ImmutableDictionary<string, string> TwoWayDefaultProperties { get; } = new Dictionary<string, string>
	{
		{ "Microsoft.Maui.Controls.CheckBox", "IsChecked" },
		{ "Microsoft.Maui.Controls.DatePicker", "Date" },
		{ "Microsoft.Maui.Controls.Editor", "Text" },
		{ "Microsoft.Maui.Controls.Entry", "Text" },
		{ "Microsoft.Maui.Controls.EntryCell", "Text" },
		{ "Microsoft.Maui.Controls.Picker", "SelectedIndex" },
		{ "Microsoft.Maui.Controls.RadioButton", "IsChecked" },
		{ "Microsoft.Maui.Controls.Slider", "Value" },
		{ "Microsoft.Maui.Controls.Stepper", "Value" },
		{ "Microsoft.Maui.Controls.Switch", "IsToggled" },
		{ "Microsoft.Maui.Controls.SwitchCell", "On" },
		{ "Microsoft.Maui.Controls.TimePicker", "Time" },
	}.ToImmutableDictionary(StringComparer.Ordinal);
}