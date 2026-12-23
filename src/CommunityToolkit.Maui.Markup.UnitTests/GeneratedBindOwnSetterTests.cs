#pragma warning disable MCTM010 // These tests run the bindings that the analyzer reports, to prove what they do at run time
using System.Linq.Expressions;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

// Only the compiler knows where a binding is written, so these writes need the code from Markup's source generator
class GeneratedBindOwnSetterTests : BaseMarkupTestFixture
{
	[Test]
	public void PrivateSetterIsWrittenInsideItsOwnClass()
	{
		// Arrange
		var viewModel = new ViewModel();
		var entry = viewModel.BindName();

		// Act
		entry.Text = "edited";

		// Assert
		Assert.That(viewModel.Name, Is.EqualTo("edited"));
	}

	[Test]
	public void PrivateSetterIsWrittenFromANestedClass()
	{
		// Arrange
		var viewModel = new ViewModel();
		var entry = ViewModel.Nested.BindName(viewModel);

		// Act
		entry.Text = "edited";

		// Assert
		Assert.That(viewModel.Name, Is.EqualTo("edited"));
	}

	[Test]
	public void PrivateSetterOfAPrivateNestedClassIsWritten()
	{
		// Act
		var written = Holder.EditHidden("edited");

		// Assert
		Assert.That(written, Is.EqualTo("edited"));
	}

	[Test]
	public void PrivateSetterOfAFileLocalClassIsWritten()
	{
		// Arrange
		var viewModel = new FileLocalViewModel();

		// Act
		var written = viewModel.Edit("edited");

		// Assert
		Assert.That(written, Is.EqualTo("edited"));
	}

	[Test]
	public void PrivateSetterOfAStructOwnerIsWrittenBack()
	{
		// Arrange
		var viewModel = new ViewModel();
		var entry = viewModel.BindLocationName();

		// Act
		entry.Text = "edited";

		// Assert
		Assert.That(viewModel.Location.Name, Is.EqualTo("edited"));
	}

	[Test]
	public void PrivateSetterIsWrittenWithAWidenedValue()
	{
		// Arrange
		var viewModel = new ViewModel();
		var stepper = viewModel.BindCount();

		// Act
		stepper.Value = 4;

		// Assert
		Assert.That(viewModel.Count, Is.EqualTo(4));
	}

	[Test]
	public void PrivateSetterIsOnlyReadFromAnotherClass()
	{
		// Arrange
		var viewModel = new ViewModel();
		var entry = new Entry { BindingContext = viewModel }.Bind(Entry.TextProperty, static (ViewModel vm) => vm.Name);

		// Act
		entry.Text = "edited";

		// Assert
		Assert.That(viewModel.Name, Is.EqualTo("initial"));
	}

	[Test]
	public void PrivateSetterIsOnlyReadThroughAGetterInAVariable()
	{
		// Arrange
		var viewModel = new ViewModel();
		var entry = viewModel.BindNameThroughAVariable();

		// Act
		entry.Text = "edited";

		// Assert
		Assert.That(viewModel.Name, Is.EqualTo("initial"));
	}

	sealed class ViewModel
	{
		public string Name { get; private set; } = "initial";

		public int Count { get; private set; }

		public Point Location { get; private set; }

		public Entry BindName() => new Entry().Bind(Entry.TextProperty, static (ViewModel vm) => vm.Name, source: this);

		public Entry BindNameThroughAVariable()
		{
			Expression<Func<ViewModel, string>> getter = static vm => vm.Name;

			return new Entry().Bind(Entry.TextProperty, getter, source: this);
		}

		public Entry BindLocationName() => new Entry().Bind(Entry.TextProperty, static (ViewModel vm) => vm.Location.Name, source: this);

		public Stepper BindCount() => new Stepper().Bind(Stepper.ValueProperty, static double (ViewModel vm) => vm.Count, source: this);

		public static class Nested
		{
			public static Entry BindName(ViewModel viewModel) => new Entry().Bind(Entry.TextProperty, static (ViewModel vm) => vm.Name, source: viewModel);
		}
	}

	sealed class Holder
	{
		public static string EditHidden(string text)
		{
			var hidden = new Hidden();
			hidden.Bind().Text = text;

			return hidden.Name;
		}

		sealed class Hidden
		{
			public string Name { get; private set; } = "initial";

			public Entry Bind() => new Entry().Bind(Entry.TextProperty, static (Hidden hidden) => hidden.Name, source: this);
		}
	}

	struct Point
	{
		public string Name { get; set; }
	}
}

sealed file class FileLocalViewModel
{
	public string Name { get; private set; } = "initial";

	public string Edit(string text)
	{
		new Entry().Bind(Entry.TextProperty, static (FileLocalViewModel vm) => vm.Name, source: this).Text = text;

		return Name;
	}
}