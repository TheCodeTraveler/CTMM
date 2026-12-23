using System.ComponentModel;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

// MCTM010's OneWay fix says what differs after an edit, which these tests pin
class TypedBindingOneWayEditTests : BaseMarkupTestFixture
{
	[TestCase(BindingMode.OneWay, 5)]
	[TestCase(BindingMode.TwoWay, 8)]
	public void SliderShowsTheNextSourceValueAfterAnEditOnlyWhenTheBindingIsTwoWay(BindingMode mode, double expectedValue)
	{
		// Arrange
		var viewModel = new SliderViewModel { Level = 2 };
		var slider = new Slider { Maximum = 10, BindingContext = viewModel }
			.Bind(Slider.ValueProperty, static (SliderViewModel vm) => vm.Level, setter: static (vm, level) => { }, mode: mode);

		// Act
		slider.Value = 5;
		viewModel.Level = 8;

		// Assert
		Assert.That(slider.Value, Is.EqualTo(expectedValue));
	}

	[Test]
	public void OneWaySliderShowsTheSourceValueUntilItIsEdited()
	{
		// Arrange
		var viewModel = new SliderViewModel { Level = 2 };
		var slider = new Slider { Maximum = 10, BindingContext = viewModel }
			.Bind(Slider.ValueProperty, static (SliderViewModel vm) => vm.Level, mode: BindingMode.OneWay);

		// Act
		viewModel.Level = 8;

		// Assert
		Assert.That(slider.Value, Is.EqualTo(8));
	}

	[TestCase(BindingMode.OneWay)]
	[TestCase(BindingMode.TwoWay)]
	public void EntryShowsTheNextSourceValueAfterTheUserTypes(BindingMode mode)
	{
		// Arrange
		var viewModel = new EditViewModel { Text = "first" };
		var entry = new Entry { BindingContext = viewModel }
			.Bind(Entry.TextProperty, static (EditViewModel vm) => vm.Text, setter: static (vm, text) => { }, mode: mode);

		// Act
		((ITextInput)entry).Text = "typed";
		viewModel.Text = "next";

		// Assert
		Assert.That(entry.Text, Is.EqualTo("next"));
	}

	[TestCase(BindingMode.OneWay, true)]
	[TestCase(BindingMode.TwoWay, false)]
	public void RefreshViewKeepsAValueSetByCodeOnlyWhenTheBindingIsOneWay(BindingMode mode, bool expectedIsRefreshing)
	{
		// Arrange
		var viewModel = new EditViewModel();
		var refreshView = new RefreshView { BindingContext = viewModel }
			.Bind(RefreshView.IsRefreshingProperty, static (EditViewModel vm) => vm.IsBusy, setter: static (vm, isBusy) => { }, mode: mode);

		// Act
		refreshView.IsRefreshing = true;
		viewModel.IsBusy = false;

		// Assert
		Assert.That(refreshView.IsRefreshing, Is.EqualTo(expectedIsRefreshing));
	}

	// Only Windows reports a swipe with a plain SetValue, which would replace a one-way binding
	[TestCase(BindingMode.OneWay)]
	[TestCase(BindingMode.TwoWay)]
	public void CarouselViewShowsTheNextSourcePositionAfterASwipe(BindingMode mode)
	{
		// Arrange
		var viewModel = new EditViewModel();
		var carouselView = new CarouselView { ItemsSource = new[] { "a", "b", "c" }, BindingContext = viewModel }
			.Bind(CarouselView.PositionProperty, static (EditViewModel vm) => vm.Position, setter: static (vm, position) => { }, mode: mode);

		// Act
		((IElementController)carouselView).SetValueFromRenderer(CarouselView.PositionProperty, 1);
		viewModel.Position = 2;

		// Assert
		Assert.That(carouselView.Position, Is.EqualTo(2));
	}

	[TestCase(BindingMode.OneWay, "b")]
	[TestCase(BindingMode.TwoWay, "c")]
	public void RadioButtonGroupShowsTheNextSourceSelectionAfterAnEditOnlyWhenTheBindingIsTwoWay(BindingMode mode, string expectedSelection)
	{
		// Arrange
		var viewModel = new EditViewModel { Text = "a" };
		var secondButton = new RadioButton { Value = "b" };
		var layout = new VerticalStackLayout
		{
			Children = { new RadioButton { Value = "a" }, secondButton, new RadioButton { Value = "c" } }
		};
		RadioButtonGroup.SetGroupName(layout, "letters");
		layout.BindingContext = viewModel;
		layout.Bind(RadioButtonGroup.SelectedValueProperty, static (EditViewModel vm) => vm.Text, setter: static (vm, text) => { }, mode: mode);

		// Act
		((IRadioButton)secondButton).IsChecked = true;
		viewModel.Text = "c";

		// Assert
		Assert.That(RadioButtonGroup.GetSelectedValue(layout), Is.EqualTo(expectedSelection));
	}

	[TestCase(BindingMode.OneWay, "b")]
	[TestCase(BindingMode.TwoWay, "c")]
	public void CollectionViewShowsTheNextSourceSelectionAfterAnEditOnlyWhenTheBindingIsTwoWay(BindingMode mode, string expectedSelection)
	{
		// Arrange
		var viewModel = new EditViewModel { Text = "a" };
		var collectionView = new CollectionView { SelectionMode = SelectionMode.Single, BindingContext = viewModel }
			.Bind(SelectableItemsView.SelectedItemProperty, static (EditViewModel vm) => vm.Text, setter: static (vm, text) => { }, mode: mode);

		// Act
		collectionView.SelectedItem = "b";
		viewModel.Text = "c";

		// Assert
		Assert.That(collectionView.SelectedItem, Is.EqualTo(expectedSelection));
	}

	internal sealed class EditViewModel : INotifyPropertyChanged
	{
		public event PropertyChangedEventHandler? PropertyChanged;

		public string? Text
		{
			get;
			set
			{
				field = value;
				PropertyChanged?.Invoke(this, new(nameof(Text)));
			}
		}

		public bool IsBusy
		{
			get;
			set
			{
				field = value;
				PropertyChanged?.Invoke(this, new(nameof(IsBusy)));
			}
		}

		public int Position
		{
			get;
			set
			{
				field = value;
				PropertyChanged?.Invoke(this, new(nameof(Position)));
			}
		}
	}

	internal sealed class SliderViewModel : INotifyPropertyChanged
	{
		public event PropertyChangedEventHandler? PropertyChanged;

		public double Level
		{
			get;
			set
			{
				field = value;
				PropertyChanged?.Invoke(this, new(nameof(Level)));
			}
		}
	}
}