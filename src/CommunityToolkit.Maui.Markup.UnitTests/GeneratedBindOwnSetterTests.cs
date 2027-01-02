#pragma warning disable MCTM010, MCTM012 // These tests run the bindings that the analyzer reports, to prove what they do at run time
using System.Globalization;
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
	public void PrivateSetterIsWrittenWithAConvertedValue()
	{
		// Arrange
		var viewModel = new ViewModel();
		var entry = viewModel.BindCount();

		// Act
		entry.Text = "4";

		// Assert
		Assert.That(viewModel.Count, Is.EqualTo(4));
	}

	[Test]
	public void PrivateSetterIsWrittenFromTheControlsDefaultProperty()
	{
		// Arrange
		var viewModel = new ViewModel();
		var entry = viewModel.BindNameToTheDefaultProperty();

		// Act
		entry.Text = "edited";

		// Assert
		Assert.That(viewModel.Name, Is.EqualTo("edited"));
	}

	[Test]
	public void PrivateSetterIsWrittenByACallWithNamedArguments()
	{
		// Arrange
		var viewModel = new ViewModel();
		var entry = viewModel.BindNameWithNamedArguments();

		// Act
		entry.Text = "edited";

		// Assert
		Assert.That(viewModel.Name, Is.EqualTo("edited"));
	}

	[Test]
	public void PrivateSetterIsWrittenByANullConditionalCall()
	{
		// Arrange
		var viewModel = new ViewModel();
		var entry = new Entry();

		// Act
		viewModel.BindNameIfAny(entry);
		entry.Text = "edited";

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(viewModel.Name, Is.EqualTo("edited"));
			Assert.That(viewModel.BindNameIfAny(null), Is.Null);
		}
	}

	[Test]
	public void PrivateSetterOfAPageIsWrittenFromItsItemTemplate()
	{
		// Arrange
		var page = new TemplatePage();
		var entry = (Entry)page.ItemTemplate.CreateContent();

		// Act
		entry.Text = "edited";

		// Assert
		Assert.That(page.Search, Is.EqualTo("edited"));
	}

	[Test]
	public void PrivateSetterOfAControlThatBindsItselfIsWritten()
	{
		// Arrange
		var control = new SearchEntry();

		// Act
		control.Text = "edited";

		// Assert
		Assert.That(control.Query, Is.EqualTo("edited"));
	}

	[Test]
	public void PrivateSetterIsOnlyReadByABindInItsOwnClass()
	{
		// Arrange
		var viewModel = new ViewModel();
		var entry = viewModel.BindNameToRead();
		var shownText = entry.Text;

		// Act
		entry.Text = "edited";

		// Assert
		Assert.That((shownText, viewModel.Name), Is.EqualTo(("initial", "initial")));
	}

	[Test]
	public void PrivateSetterIsOnlyReadFromAnotherClass()
	{
		// Arrange
		var viewModel = new ViewModel();
		var entry = new Entry { BindingContext = viewModel }.BindTwoWay(Entry.TextProperty, static (ViewModel vm) => vm.Name);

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

		public Entry BindName() => new Entry().BindTwoWay(Entry.TextProperty, static (ViewModel vm) => vm.Name, source: this);

		public Entry? BindNameIfAny(Entry? entry) => entry?.BindTwoWay(Entry.TextProperty, static (ViewModel vm) => vm.Name, source: this);

		public Entry BindNameThroughAVariable()
		{
			Expression<Func<ViewModel, string>> getter = static vm => vm.Name;

			return new Entry().BindTwoWay(Entry.TextProperty, getter, source: this);
		}

		public Entry BindLocationName() => new Entry().BindTwoWay(Entry.TextProperty, static (ViewModel vm) => vm.Location.Name, source: this);

		public Entry BindNameToRead() => new Entry().Bind(Entry.TextProperty, static (ViewModel vm) => vm.Name, source: this);

		public Entry BindNameToTheDefaultProperty() => new Entry().BindTwoWay(static (ViewModel vm) => vm.Name, source: this);

		public Entry BindNameWithNamedArguments() => new Entry().BindTwoWay(source: this, sourceProperty: static (ViewModel vm) => vm.Name, targetProperty: Entry.TextProperty);

		public Entry BindCount() => new Entry().BindTwoWay(
			Entry.TextProperty,
			static (ViewModel vm) => vm.Count,
			convert: static count => count.ToString(CultureInfo.InvariantCulture),
			convertBack: static text => int.Parse(text ?? "0", CultureInfo.InvariantCulture),
			source: this);

		public static class Nested
		{
			public static Entry BindName(ViewModel viewModel) => new Entry().BindTwoWay(Entry.TextProperty, static (ViewModel vm) => vm.Name, source: viewModel);
		}
	}

	sealed class SearchEntry : Entry
	{
		public SearchEntry() => this.BindTwoWay(TextProperty, static (SearchEntry entry) => entry.Query, source: Relative.Self);

		public string Query { get; private set; } = "initial";
	}

	sealed class TemplatePage : ContentPage
	{
		public TemplatePage() => ItemTemplate = new DataTemplate(() => new Entry().BindTwoWay(Entry.TextProperty, static (TemplatePage page) => page.Search, source: this));

		public DataTemplate ItemTemplate { get; }

		public string Search { get; private set; } = "initial";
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

			public Entry Bind() => new Entry().BindTwoWay(Entry.TextProperty, static (Hidden hidden) => hidden.Name, source: this);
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
		new Entry().BindTwoWay(Entry.TextProperty, static (FileLocalViewModel vm) => vm.Name, source: this).Text = text;

		return Name;
	}
}