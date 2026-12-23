using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

// A widened getter must write what the binding to the member's own type writes, so most tests compare the two.
class TypedBindingWideningWriteBackTests : BaseMarkupTestFixture
{
	static readonly double[] doubleInputs = [2.5, 3.5, 3.6, -0.5, 300, 1e10, 1e39, -1e39, double.NaN, double.PositiveInfinity];

	static readonly string[] cultureNames = ["en-US", "tr-TR", "de-DE"];

	[Test]
	public void DoubleControlWritesAWidenedNumberAsTheBindingToTheMemberDoes(
		[ValueSource(nameof(doubleInputs))] double input,
		[ValueSource(nameof(cultureNames))] string cultureName)
	{
		// Arrange
		Thread.CurrentThread.CurrentCulture = Thread.CurrentThread.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);
		var longViewModel = new NumberViewModel();
		var widenedViewModel = new NumberViewModel();
		var longControls = new[]
		{
			CreateControl(longViewModel).Bind(ValueControl.NumberProperty, static (NumberViewModel vm) => vm.Int),
			CreateControl(longViewModel).Bind(ValueControl.NumberProperty, static (NumberViewModel vm) => vm.Long),
			CreateControl(longViewModel).Bind(ValueControl.NumberProperty, static (NumberViewModel vm) => vm.Byte),
			CreateControl(longViewModel).Bind(ValueControl.NumberProperty, static (NumberViewModel vm) => vm.Decimal),
			CreateControl(longViewModel).Bind(ValueControl.NumberProperty, static (NumberViewModel vm) => vm.Float),
		};
		var widenedControls = new[]
		{
			CreateControl(widenedViewModel).Bind(ValueControl.NumberProperty, static (NumberViewModel vm) => (double)vm.Int),
			CreateControl(widenedViewModel).Bind(ValueControl.NumberProperty, static (NumberViewModel vm) => (double)vm.Long),
			CreateControl(widenedViewModel).Bind(ValueControl.NumberProperty, static (NumberViewModel vm) => (double)vm.Byte),
			CreateControl(widenedViewModel).Bind(ValueControl.NumberProperty, static (NumberViewModel vm) => (double)vm.Decimal),
			CreateControl(widenedViewModel).Bind(ValueControl.NumberProperty, static (NumberViewModel vm) => (double)vm.Float),
		};

		// Act
		foreach (var control in longControls.Concat(widenedControls))
		{
			control.Number = input;
		}

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(widenedViewModel.Int, Is.EqualTo(longViewModel.Int), nameof(NumberViewModel.Int));
			Assert.That(widenedViewModel.Long, Is.EqualTo(longViewModel.Long), nameof(NumberViewModel.Long));
			Assert.That(widenedViewModel.Byte, Is.EqualTo(longViewModel.Byte), nameof(NumberViewModel.Byte));
			Assert.That(widenedViewModel.Decimal, Is.EqualTo(longViewModel.Decimal), nameof(NumberViewModel.Decimal));
			Assert.That(widenedViewModel.Float, Is.EqualTo(longViewModel.Float), nameof(NumberViewModel.Float));
		});
	}

	[TestCase(2.5, 2)]
	[TestCase(3.5, 4)]
	[TestCase(-0.5, 0)]
	[TestCase(1e10, 1)]
	[TestCase(double.NaN, 1)]
	public void DoubleControlRoundsIntoAnIntAndSkipsWhatItCannotHold(double input, int expected)
	{
		// Arrange
		var viewModel = new NumberViewModel { Int = 1 };
		var control = CreateControl(viewModel).Bind(ValueControl.NumberProperty, static (NumberViewModel vm) => (double)vm.Int);

		// Act
		control.Number = input;

		// Assert
		Assert.That(viewModel.Int, Is.EqualTo(expected));
	}

	[Test]
	public void ValueThatRoundsToTheMemberValueDoesNotCallTheSetterAgain()
	{
		// Arrange
		var longViewModel = new NumberViewModel();
		var widenedViewModel = new NumberViewModel();
		var longSlider = new Slider(0, 10, 2) { BindingContext = longViewModel }.Bind(Slider.ValueProperty, static (NumberViewModel vm) => vm.Counted);
		var widenedSlider = new Slider(0, 10, 2) { BindingContext = widenedViewModel }.Bind(Slider.ValueProperty, static (NumberViewModel vm) => (double)vm.Counted);
		var longSets = longViewModel.CountedSets;
		var widenedSets = widenedViewModel.CountedSets;

		// Act
		longSlider.Value = 2.2;
		widenedSlider.Value = 2.2;
		longSlider.Value = 2.4;
		widenedSlider.Value = 2.4;

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(widenedViewModel.CountedSets - widenedSets, Is.EqualTo(longViewModel.CountedSets - longSets));
			Assert.That(widenedSlider.Value, Is.EqualTo(longSlider.Value));
		});
	}

	[Test]
	public void NullableNumbersAreWrittenAndNullIsSkippedOnlyWhereTheMemberCannotHoldIt()
	{
		// Arrange
		var viewModel = new NumberViewModel { Int = 1, OptionalInt = 1 };
		var intAsOptional = CreateControl(viewModel).Bind(ValueControl.OptionalNumberProperty, static (NumberViewModel vm) => (double?)vm.Int);
		var optionalAsOptional = CreateControl(viewModel).Bind(ValueControl.OptionalNumberProperty, static (NumberViewModel vm) => (double?)vm.OptionalInt);

		// Act
		intAsOptional.OptionalNumber = 3.5;
		optionalAsOptional.OptionalNumber = 3.5;

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(viewModel.Int, Is.EqualTo(4));
			Assert.That(viewModel.OptionalInt, Is.EqualTo(4));
		});

		// Act
		intAsOptional.OptionalNumber = null;
		optionalAsOptional.OptionalNumber = null;

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(viewModel.Int, Is.EqualTo(4));
			Assert.That(viewModel.OptionalInt, Is.Null);
		});

		// Act
		optionalAsOptional.OptionalNumber = 7;

		// Assert
		Assert.That(viewModel.OptionalInt, Is.EqualTo(7));
	}

	[Test]
	public void NullMemberReadAsAWiderNullableShowsNull()
	{
		// Arrange
		var viewModel = new NumberViewModel();

		// Act
		var control = CreateControl(viewModel).Bind(ValueControl.OptionalNumberProperty, static (NumberViewModel vm) => (double?)vm.OptionalInt);

		// Assert
		Assert.That(control.OptionalNumber, Is.Null);
	}

	[Test]
	public void ObjectPropertyWritesAClassAStringAnEnumAndAStruct()
	{
		// Arrange
		var ada = new Person("Ada");
		var bob = new Person("Bob");
		var viewModel = new SelectionViewModel { Person = ada, Name = "Ada", Day = DayOfWeek.Monday, Due = new DateTime(2026, 12, 24) };
		var person = CreateControl(viewModel).Bind(ValueControl.ItemProperty, static (SelectionViewModel vm) => (object?)vm.Person);
		var name = CreateControl(viewModel).Bind(ValueControl.ItemProperty, static (SelectionViewModel vm) => (object?)vm.Name);
		var day = CreateControl(viewModel).Bind(ValueControl.ItemProperty, static (SelectionViewModel vm) => (object)vm.Day);
		var datePicker = new DatePicker { BindingContext = viewModel }.Bind(DatePicker.DateProperty, static (SelectionViewModel vm) => (DateTime?)vm.Due);

		// Act
		person.Item = bob;
		name.Item = "Bob";
		day.Item = DayOfWeek.Friday;
		datePicker.Date = new DateTime(2027, 1, 2);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(viewModel.Person, Is.SameAs(bob));
			Assert.That(viewModel.Name, Is.EqualTo("Bob"));
			Assert.That(viewModel.Day, Is.EqualTo(DayOfWeek.Friday));
			Assert.That(viewModel.Due, Is.EqualTo(new DateTime(2027, 1, 2)));
		});
	}

	[Test]
	public void ValueOfAnotherTypeAndNullForAStructAreSkipped()
	{
		// Arrange
		var ada = new Person("Ada");
		var viewModel = new SelectionViewModel { Person = ada, Day = DayOfWeek.Monday, Due = new DateTime(2026, 12, 24) };
		var person = CreateControl(viewModel).Bind(ValueControl.ItemProperty, static (SelectionViewModel vm) => (object?)vm.Person);
		var day = CreateControl(viewModel).Bind(ValueControl.ItemProperty, static (SelectionViewModel vm) => (object)vm.Day);
		var datePicker = new DatePicker { BindingContext = viewModel }.Bind(DatePicker.DateProperty, static (SelectionViewModel vm) => (DateTime?)vm.Due);

		// Act
		person.Item = "not a person";
		day.Item = 5;
		day.Item = null;
		datePicker.Date = null;

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(viewModel.Person, Is.SameAs(ada));
			Assert.That(viewModel.Day, Is.EqualTo(DayOfWeek.Monday));
			Assert.That(viewModel.Due, Is.EqualTo(new DateTime(2026, 12, 24)));
		});
	}

	[Test]
	public void NullClearsAReferenceMemberReadAsObject()
	{
		// Arrange
		var viewModel = new SelectionViewModel { Person = new Person("Ada") };
		var control = CreateControl(viewModel).Bind(ValueControl.ItemProperty, static (SelectionViewModel vm) => (object?)vm.Person);

		// Act
		control.Item = null;

		// Assert
		Assert.That(viewModel.Person, Is.Null);
	}

	[Test]
	public void NarrowingCastOfAReferenceStillWritesBack()
	{
		// Arrange
		var bob = new Person("Bob");
		var viewModel = new SelectionViewModel { Item = new Person("Ada") };
		var control = CreateControl(viewModel).Bind(ValueControl.ItemProperty, static (SelectionViewModel vm) => (Person?)vm.Item);

		// Act
		control.Item = bob;

		// Assert
		Assert.That(viewModel.Item, Is.SameAs(bob));
	}

	[Test]
	public void WidenedGetterWithConvertAndConvertBackSkipsAResultTheMemberCannotHold()
	{
		// Arrange
		var ada = new Person("Ada");
		var viewModel = new SelectionViewModel { Person = ada };
		var entry = new Entry { BindingContext = viewModel }.Bind(
			Entry.TextProperty,
			static (SelectionViewModel vm) => (object?)vm.Person,
			convert: static (object? person) => ((Person?)person)?.Name ?? string.Empty,
			convertBack: static (string? text) => text is "number" ? (object)5 : new Person(text ?? string.Empty));

		// Act
		entry.Text = "Bob";
		var written = viewModel.Person;
		entry.Text = "number";

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(written, Is.EqualTo(new Person("Bob")));
			Assert.That(viewModel.Person, Is.SameAs(written));
		});
	}

	[TestCaseSource(nameof(cultureNames))]
	public void WidenedGetterWithStringFormatWritesOnlyWhatTheUserTypes(string cultureName)
	{
		// Arrange
		Thread.CurrentThread.CurrentCulture = Thread.CurrentThread.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);
		var viewModel = new NumberViewModel { Int = 2 };
		var entry = new Entry { BindingContext = viewModel }.Bind(Entry.TextProperty, static (NumberViewModel vm) => (double)vm.Int, stringFormat: "{0:F1} items");
		var shownValue = viewModel.Int;

		// Act
		entry.Text = "5";

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(shownValue, Is.EqualTo(2));
			Assert.That(viewModel.Int, Is.EqualTo(5));
		});
	}

	[Test]
	public void WidenedGetterOnAStructPathWritesTheStructBack()
	{
		// Arrange
		var viewModel = new NumberViewModel();
		var control = CreateControl(viewModel).Bind(ValueControl.NumberProperty, static (NumberViewModel vm) => (double)vm.Point.X);

		// Act
		control.Number = 3.6;

		// Assert
		Assert.That(viewModel.Point.X, Is.EqualTo(4));
	}

	[Test]
	public void WidenedGetterOnANestedPathWithANullOwnerSkipsTheWrite()
	{
		// Arrange
		var viewModel = new NumberViewModel();
		var control = CreateControl(viewModel).Bind(ValueControl.NumberProperty, static (NumberViewModel vm) => (double)vm.Child!.Int);

		// Act & Assert
		Assert.DoesNotThrow(() => control.Number = 3);

		// Arrange
		viewModel.Child = new NumberViewModel();

		// Act
		control.Number = 5;

		// Assert
		Assert.That(viewModel.Child.Int, Is.EqualTo(5));
	}

	[TestCase(BindingMode.TwoWay)]
	[TestCase(BindingMode.OneWayToSource)]
	public void WidenedGetterWritesBackWithAnExplicitMode(BindingMode mode)
	{
		// Arrange
		var viewModel = new SelectionViewModel { Name = "Ada" };
		var label = new Label { BindingContext = viewModel }.Bind(Label.TextProperty, static (SelectionViewModel vm) => (object?)vm.Name, mode: mode);

		// Act
		label.Text = "Bob";

		// Assert
		Assert.That(viewModel.Name, Is.EqualTo("Bob"));
	}

	[Test]
	public void ExceptionFromTheSetterOfAWidenedMemberDoesNotReachTheControl()
	{
		// Arrange
		var viewModel = new NumberViewModel();
		var control = CreateControl(viewModel).Bind(ValueControl.NumberProperty, static (NumberViewModel vm) => (double)vm.Rejecting);

		// Act & Assert
		Assert.DoesNotThrow(() => control.Number = 3);
	}

	static ValueControl CreateControl(object bindingContext) => new() { BindingContext = bindingContext };

	internal sealed class ValueControl : View
	{
		public static readonly BindableProperty NumberProperty = BindableProperty.Create(nameof(Number), typeof(double), typeof(ValueControl), 0d, BindingMode.TwoWay);
		public static readonly BindableProperty OptionalNumberProperty = BindableProperty.Create(nameof(OptionalNumber), typeof(double?), typeof(ValueControl), null, BindingMode.TwoWay);
		public static readonly BindableProperty ItemProperty = BindableProperty.Create(nameof(Item), typeof(object), typeof(ValueControl), null, BindingMode.TwoWay);

		public double Number
		{
			get => (double)GetValue(NumberProperty);
			set => SetValue(NumberProperty, value);
		}

		public double? OptionalNumber
		{
			get => (double?)GetValue(OptionalNumberProperty);
			set => SetValue(OptionalNumberProperty, value);
		}

		public object? Item
		{
			get => GetValue(ItemProperty);
			set => SetValue(ItemProperty, value);
		}
	}

	internal sealed record Person(string Name);

	internal struct Point
	{
		public int X { get; set; }
	}

	internal sealed class SelectionViewModel
	{
		public Person? Person { get; set; }

		public object? Item { get; set; }

		public string? Name { get; set; }

		public DayOfWeek Day { get; set; }

		public DateTime Due { get; set; }
	}

	internal sealed class NumberViewModel : INotifyPropertyChanged
	{
		int counted;

		public event PropertyChangedEventHandler? PropertyChanged;

		public int Int { get; set; }

		public long Long { get; set; }

		public byte Byte { get; set; }

		public decimal Decimal { get; set; }

		public float Float { get; set; }

		public int? OptionalInt { get; set; }

		public Point Point { get; set; }

		public NumberViewModel? Child { get; set; }

		public int Counted
		{
			get => counted;
			set
			{
				counted = value;
				CountedSets++;
				PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Counted)));
			}
		}

		public int CountedSets { get; private set; }

		public int Rejecting
		{
			get => counted;
			set => throw new ArgumentOutOfRangeException(nameof(value), value, "Rejected");
		}
	}
}