#pragma warning disable MCTM010 // These tests run the bindings that the analyzer reports, to prove what they do at run time
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

// The warning is written once per process for a property and a getter member, so every test binds members that no other test binds
class TypedBindingUnwritableGetterWarningTests : BaseMarkupTestFixture
{
	[Test]
	public void GetterThatCannotBeWrittenWarnsOnceForAPropertyThatIsNotMauis()
	{
		// Arrange
		using var warnings = new TraceWarningRecorder();
		var viewModel = new WarningViewModel();

		// Act
		foreach (var control in new[] { new AppControl(), new AppControl(), new AppControl() })
		{
			control.BindingContext = viewModel;
			control.Bind(AppControl.TextProperty, static (WarningViewModel vm) => vm.ReadOnly);
		}

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(warnings.Messages, Has.Count.EqualTo(1));
			Assert.That(warnings.Messages[0], Does.Contain("AppControl.Text")
				.And.Contain("`WarningViewModel.ReadOnly`")
				.And.Contain("pass a setter")
				.And.Contain("`mode: BindingMode.OneWay`")
				.And.Not.Contain("convertBack"));
			Assert.That(warnings.Messages[0].IndexOf("pass a setter", StringComparison.Ordinal),
				Is.LessThan(warnings.Messages[0].IndexOf("BindingMode.OneWay", StringComparison.Ordinal)));
		});
	}

	[Test]
	public void EveryPropertyAndGetterMemberWarnsForItself()
	{
		// Arrange
		using var warnings = new TraceWarningRecorder();
		var control = new AppControl();

		// Act
		control.Bind(AppControl.TextProperty, static (WarningViewModel vm) => vm.First);
		control.Bind(AppControl.OtherTextProperty, static (WarningViewModel vm) => vm.First);
		control.Bind(AppControl.TextProperty, static (WarningViewModel vm) => vm.Second);

		// Assert
		Assert.That(warnings.Messages, Has.Count.EqualTo(3));
	}

	[Test]
	public void ConvertWithoutConvertBackWarnsToPassAConvertBack()
	{
		// Arrange
		using var warnings = new TraceWarningRecorder();

		// Act
		new AppControl().Bind(AppControl.TextProperty, static (WarningViewModel vm) => vm.Number, convert: static (int number) => $"{number}");

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(warnings.Messages, Has.Count.EqualTo(1));
			Assert.That(warnings.Messages[0], Does.Contain("`WarningViewModel.Number`")
				.And.Contain("pass a `convertBack`")
				.And.Not.Contain("pass a setter"));
		});
	}

	[Test]
	public void ReadOnlyMemberWithConvertWarnsToPassASetterAndAConvertBack()
	{
		// Arrange
		using var warnings = new TraceWarningRecorder();

		// Act
		new AppControl().Bind(AppControl.TextProperty, static (WarningViewModel vm) => vm.ReadOnlyNumber, convert: static (int number) => $"{number}");

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(warnings.Messages, Has.Count.EqualTo(1));
			Assert.That(warnings.Messages[0], Does.Contain("pass a setter and a `convertBack`"));
		});
	}

	[Test]
	public void CapturedVariableWarningDoesNotOfferASetter()
	{
		// Arrange
		using var warnings = new TraceWarningRecorder();
		var captured = new WarningViewModel();

		// Act
		new AppControl().Bind(AppControl.TextProperty, (WarningViewModel _) => captured.Captured);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(warnings.Messages, Has.Count.EqualTo(1));
			Assert.That(warnings.Messages[0], Does.Contain("`WarningViewModel.Captured`").And.Not.Contain("pass a setter"));
		});
	}

	[Test]
	public void OneWayToSourceByDefaultWarns()
	{
		// Arrange
		using var warnings = new TraceWarningRecorder();

		// Act
		new AppControl().Bind(AppControl.SourceOnlyProperty, static (WarningViewModel vm) => vm.ReadOnly);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(warnings.Messages, Has.Count.EqualTo(1));
			Assert.That(warnings.Messages[0], Does.Contain("so the binding does nothing. To write back, pass a setter.")
				.And.Not.Contain("BindingMode.OneWay`"));
		});
	}

	[TestCase("ViewModel.When.Value")]
	[TestCase("GenericViewModel.ReadOnly")]
	public void WarningNamesTheMemberAsItIsWrittenInCode(string expectedName)
	{
		// Arrange
		using var warnings = new TraceWarningRecorder();

		// Act
		if (expectedName.StartsWith("Generic", StringComparison.Ordinal))
		{
			new AppControl().Bind(AppControl.TextProperty, static (GenericViewModel<string> vm) => vm.ReadOnly);
		}
		else
		{
			new AppControl().Bind(AppControl.DateProperty, static (ViewModel vm) => vm.When!.Value);
		}

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(warnings.Messages, Has.Count.EqualTo(1));
			Assert.That(warnings.Messages[0], Does.Contain($"`{expectedName}`"));
		});
	}

	[Test]
	public void MauiPropertyDeclaredByAnInterfaceOfTheMauiAssemblyDoesNotWarn()
	{
		// Arrange
		using var warnings = new TraceWarningRecorder();

		// Act
		new VerticalStackLayout().Bind(RadioButtonGroup.SelectedValueProperty, static (WarningViewModel vm) => vm.Selection);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(RadioButtonGroup.SelectedValueProperty.DeclaringType.Assembly.GetName().Name, Is.EqualTo("Microsoft.Maui"));
			Assert.That(warnings.Messages, Is.Empty);
		});
	}

	[TestCase(BindingMode.OneWay)]
	[TestCase(BindingMode.OneTime)]
	[TestCase(BindingMode.TwoWay)]
	[TestCase(BindingMode.OneWayToSource)]
	public void ExplicitModeDoesNotWarn(BindingMode mode)
	{
		// Arrange
		using var warnings = new TraceWarningRecorder();

		// Act
		new AppControl().Bind(AppControl.TextProperty, static (WarningViewModel vm) => vm.Explicit, mode: mode);

		// Assert
		Assert.That(warnings.Messages, Is.Empty);
	}

	[Test]
	public void BindingThatNeedsNoWarningDoesNotWarn()
	{
		// Arrange
		using var warnings = new TraceWarningRecorder();
		var control = new AppControl();

		// Act
		control.Bind(AppControl.OneWayTextProperty, static (WarningViewModel vm) => vm.Quiet);
		control.Bind(AppControl.TextProperty, static (WarningViewModel vm) => vm.Writable);
		control.Bind(AppControl.OtherTextProperty, static (WarningViewModel vm) => vm.Quiet, static (vm, text) => vm.Writable = text ?? string.Empty);
		control.Bind(AppControl.TextProperty, static (string text) => text);
		new Entry().Bind(Entry.TextProperty, static (WarningViewModel vm) => vm.Quiet);
		new AppEntry().Bind(Entry.TextProperty, static (WarningViewModel vm) => vm.Quiet);
		new Slider().Bind(Slider.ValueProperty, static (WarningViewModel vm) => vm.ReadOnlyNumber);

		// Assert
		Assert.That(warnings.Messages, Is.Empty);
	}

	internal sealed class AppEntry : Entry;

	internal sealed class AppControl : View
	{
		public static readonly BindableProperty TextProperty = BindableProperty.Create("Text", typeof(string), typeof(AppControl), null, BindingMode.TwoWay);
		public static readonly BindableProperty OtherTextProperty = BindableProperty.Create("OtherText", typeof(string), typeof(AppControl), null, BindingMode.TwoWay);
		public static readonly BindableProperty OneWayTextProperty = BindableProperty.Create("OneWayText", typeof(string), typeof(AppControl), null);
		public static readonly BindableProperty SourceOnlyProperty = BindableProperty.Create("SourceOnly", typeof(string), typeof(AppControl), null, BindingMode.OneWayToSource);
		public static readonly BindableProperty DateProperty = BindableProperty.Create("Date", typeof(DateTime), typeof(AppControl), default(DateTime), BindingMode.TwoWay);
	}

	internal sealed class GenericViewModel<T>
	{
		public string ReadOnly { get; } = $"{default(T)}";
	}

	internal sealed class ViewModel
	{
		public DateTime? When { get; set; }
	}

	internal sealed class WarningViewModel
	{
		public string ReadOnly { get; } = "read-only";

		public string First { get; } = "first";

		public string Second { get; } = "second";

		public string Captured { get; set; } = "captured";

		public string Explicit { get; } = "explicit";

		public string Quiet { get; } = "quiet";

		public object Selection { get; } = "selection";

		public string Writable { get; set; } = "writable";

		public int Number { get; set; }

		public int ReadOnlyNumber { get; }
	}
}