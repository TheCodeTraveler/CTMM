#pragma warning disable MCTM010 // These tests run the bindings that the analyzer reports, to prove what they do at run time
using System.Linq.Expressions;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

// Wraps the getters by hand, as the code from Markup's source generator does
class GeneratedGetterTests : BaseMarkupTestFixture
{
	[Test]
	public void GeneratedReaderIsUsedInsteadOfTheGettersBody()
	{
		// Arrange
		var viewModel = new ViewModel();
		var generatedGetter = new GeneratedGetter<ViewModel, string>(isSetterAccessible: false, static _ => "from the generated reader");
		Expression<Func<ViewModel, string>> getter = static (ViewModel vm) => vm.Public;

		// Act
		var label = new Label { BindingContext = viewModel }.Bind(Label.TextProperty, generatedGetter.WrapGetter(getter));

		// Assert
		Assert.That(label.Text, Is.EqualTo("from the generated reader"));
	}

	[Test]
	public void GettersOwnBodyIsReadWithoutAGeneratedReader()
	{
		// Arrange
		var viewModel = new ViewModel();
		var generatedGetter = new GeneratedGetter<ViewModel, string>(isSetterAccessible: true);
		Expression<Func<ViewModel, string>> getter = static (ViewModel vm) => vm.Middle.Name;
		viewModel.Middle.Name = "nested value";

		// Act
		var label = new Label { BindingContext = viewModel }.Bind(Label.TextProperty, generatedGetter.WrapGetter(getter));

		// Assert
		Assert.That(label.Text, Is.EqualTo("nested value"));
	}

	[Test]
	public void GeneratedNestedOwnersAreTheOnesWatchedAndWritten()
	{
		// Arrange
		var viewModel = new ViewModel();
		var otherOwner = new Details { Name = "other" };
		var generatedGetter = new GeneratedGetter<ViewModel, string>(isSetterAccessible: false, static vm => vm.Middle.Name, _ => otherOwner);
		Expression<Func<ViewModel, string>> getter = static (ViewModel vm) => vm.Middle.Name;
		var entry = new Entry { BindingContext = viewModel }.Bind(Entry.TextProperty, generatedGetter.WrapGetter(getter));

		// Act
		entry.Text = "edited";

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(otherOwner.Name, Is.EqualTo("edited"));
			Assert.That(viewModel.Middle.Name, Is.EqualTo("initial"));
		}
	}

	[TestCase(true, "edited")]
	[TestCase(false, "initial")]
	public void PrivateSetterIsWrittenOnlyWhenTheCallerCanUseIt(bool isSetterAccessible, string expectedValue)
	{
		// Arrange
		var viewModel = new ViewModel();
		var generatedGetter = new GeneratedGetter<ViewModel, string>(isSetterAccessible);
		Expression<Func<ViewModel, string>> getter = static (ViewModel vm) => vm.PrivateSet;
		var entry = new Entry { BindingContext = viewModel }.Bind(Entry.TextProperty, generatedGetter.WrapGetter(getter));

		// Act
		entry.Text = "edited";

		// Assert
		Assert.That(viewModel.PrivateSet, Is.EqualTo(expectedValue));
	}

	[Test]
	public void PrivateSetterOfAStructOwnerIsWrittenWhenTheCallerCanUseIt()
	{
		// Arrange
		var viewModel = new ViewModel();
		var generatedGetter = new GeneratedGetter<ViewModel, string>(isSetterAccessible: true, static vm => vm.Location.Name, static vm => vm.Location);
		Expression<Func<ViewModel, string>> getter = static (ViewModel vm) => vm.Location.Name;
		var entry = new Entry { BindingContext = viewModel }.Bind(Entry.TextProperty, generatedGetter.WrapGetter(getter));

		// Act
		entry.Text = "edited";

		// Assert
		Assert.That(viewModel.Location.Name, Is.EqualTo("edited"));
	}

	[Test]
	public void InitOnlySetterAndReadOnlyFieldAreNeverWritten()
	{
		// Arrange
		var viewModel = new ViewModel();
		var generatedGetter = new GeneratedGetter<ViewModel, string>(isSetterAccessible: true);
		Expression<Func<ViewModel, string>> initOnlyGetter = static (ViewModel vm) => vm.InitOnly;
		Expression<Func<ViewModel, string>> readOnlyFieldGetter = static (ViewModel vm) => vm.ReadOnlyField;
		var initOnlyEntry = new Entry { BindingContext = viewModel }.Bind(Entry.TextProperty, generatedGetter.WrapGetter(initOnlyGetter));
		var readOnlyFieldEntry = new Entry { BindingContext = viewModel }.Bind(Entry.TextProperty, generatedGetter.WrapGetter(readOnlyFieldGetter));

		// Act
		initOnlyEntry.Text = "edited";
		readOnlyFieldEntry.Text = "edited";

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(viewModel.InitOnly, Is.EqualTo("initial"));
			Assert.That(viewModel.ReadOnlyField, Is.EqualTo("initial"));
		}
	}

	[Test]
	public void WrappedParameterGetterOfACommandIsReadAndWritten()
	{
		// Arrange
		var viewModel = new ViewModel();
		var generatedGetter = new GeneratedGetter<ViewModel, string>(isSetterAccessible: true);
		Expression<Func<ViewModel, string>> parameterGetter = static (ViewModel vm) => vm.PrivateSet;
		var button = new Button { BindingContext = viewModel }.BindCommand(
			static (ViewModel vm) => vm.Command,
			parameterGetter: generatedGetter.WrapGetter(parameterGetter),
			parameterBindingMode: BindingMode.TwoWay);

		// Act
		button.CommandParameter = "edited";

		// Assert
		Assert.That(viewModel.PrivateSet, Is.EqualTo("edited"));
	}

	[Test]
	public void TupleWithMoreMembersInTheExpressionThanInTheSourceTextIsReadAndWritten()
	{
		// Arrange
		var viewModel = new ViewModel();
		// The source text reads two members, Big and Item8, so the generator adds one nested owner
		var generatedGetter = new GeneratedGetter<ViewModel, string>(isSetterAccessible: true, static vm => vm.Big.Item8, static vm => vm.Big);
		Expression<Func<ViewModel, string>> getter = static (ViewModel vm) => vm.Big.Item8;
		var entry = new Entry { BindingContext = viewModel }.Bind(Entry.TextProperty, generatedGetter.WrapGetter(getter));
		var textBeforeEdit = entry.Text;

		// Act
		entry.Text = "edited";

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(textBeforeEdit, Is.EqualTo("eighth"));
			Assert.That(viewModel.Big.Item8, Is.EqualTo("edited"));
		}
	}

	[Test]
	public void WrapGetterWithoutAGetterThrows()
	{
		// Arrange
		var generatedGetter = new GeneratedGetter<ViewModel, string>(isSetterAccessible: true);

		// Act & Assert
		Assert.Throws<ArgumentNullException>(() => generatedGetter.WrapGetter<Func<ViewModel, string>>(null!));
	}

	sealed class ViewModel
	{
		public readonly string ReadOnlyField = "initial";

		public string Public { get; set; } = "initial";

		public string PrivateSet { get; private set; } = "initial";

		public string InitOnly { get; init; } = "initial";

		public Details Middle { get; } = new();

		public Point Location { get; private set; } = new() { Name = "initial" };

		public Command Command { get; } = new(static () => { });

		public (int, int, int, int, int, int, int, string) Big { get; set; } = (1, 2, 3, 4, 5, 6, 7, "eighth");
	}

	sealed class Details
	{
		public string Name { get; set; } = "initial";
	}

	struct Point
	{
		public string Name { get; set; }
	}
}