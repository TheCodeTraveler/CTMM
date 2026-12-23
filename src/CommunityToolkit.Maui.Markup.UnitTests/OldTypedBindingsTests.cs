using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

// A getter without a parameter type only fits the signatures of earlier releases, so each call below runs one of the 28.
#pragma warning disable MCTM104
[TestFixture]
class OldTypedBindingsTests : BaseMarkupTestFixture
{
	[Test]
	public void Bind_UntypedGetterWithASource_ReadsIt()
	{
		// Arrange
		var viewModel = new ViewModel();
		var converter = new Suffix();

		// Act
		string?[] texts =
		[
			new Label().Bind(Label.TextProperty, static vm => vm.Name, source: viewModel).Text,
			new Label().Bind(Label.TextProperty, static vm => vm.Name, convert: static (string? name) => name + "!", source: viewModel).Text,
			new Label().Bind(Label.TextProperty, static vm => vm.Name, convert: static (string? name, int count) => name + count, converterParameter: 1, source: viewModel).Text,
			new Label().Bind(Label.TextProperty, static vm => vm.Name, converter: converter, targetNullValue: "", source: viewModel).Text,
			new Label().Bind(Label.TextProperty, static vm => vm.Name, converter: converter, converterParameter: 1, targetNullValue: "", source: viewModel).Text,
			new Label().Bind(Label.TextProperty, static vm => vm.Name, [(static vm => vm, nameof(ViewModel.Name))], source: viewModel).Text,
			new Label().Bind(Label.TextProperty, static vm => vm.Name, [(static vm => vm, nameof(ViewModel.Name))], convert: static (string? name) => name + "!", source: viewModel).Text,
			new Label().Bind(Label.TextProperty, static vm => vm.Name, [(static vm => vm, nameof(ViewModel.Name))], convert: static (string? name, int count) => name + count, converterParameter: 1, source: viewModel).Text,
			new Label().Bind(Label.TextProperty, static vm => vm.Name, [(static vm => vm, nameof(ViewModel.Name))], converter: converter, targetNullValue: "", source: viewModel).Text,
			new Label().Bind(Label.TextProperty, static vm => vm.Name, [(static vm => vm, nameof(ViewModel.Name))], converter: converter, converterParameter: 1, targetNullValue: "", source: viewModel).Text
		];

		// Assert
		Assert.That(texts, Is.EqualTo(new[] { "a", "a!", "a1", "a?", "a?1", "a", "a!", "a1", "a?", "a?1" }));
	}

	[Test]
	public void BindCommand_UntypedGetterWithASource_BindsIt()
	{
		// Arrange
		var viewModel = new ViewModel();
		var item = new Item();

		// Act
		Button[] buttons =
		[
			new Button().BindCommand(static vm => vm.Save, source: viewModel),
			new Button().BindCommand(static vm => vm.Save, [(static vm => vm, nameof(ViewModel.Save))], source: viewModel)
		];
		Button[] buttonsWithParameter =
		[
			new Button().BindCommand(static vm => vm.Save, source: viewModel, parameterGetter: static (Item x) => x.Id, parameterSource: item),
			new Button().BindCommand(static vm => vm.Save, [(static vm => vm, nameof(ViewModel.Save))], source: viewModel, parameterGetter: static (Item x) => x.Id, parameterHandlers: [(static x => x, nameof(Item.Id))], parameterSource: item)
		];

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(buttons.Select(static button => button.Command), Is.All.SameAs(viewModel.Save));
			Assert.That(buttonsWithParameter.Select(static button => button.Command), Is.All.SameAs(viewModel.Save));
			Assert.That(buttonsWithParameter.Select(static button => button.CommandParameter), Is.All.EqualTo(7));
		}
	}

	[Test]
	public void BindGesture_UntypedGetterWithASource_BindsIt()
	{
		// Arrange
		var viewModel = new ViewModel();
		var item = new Item();

		// Act
		Label[] labels =
		[
			new Label().BindTapGesture(static vm => vm.Save, source: viewModel),
			new Label().BindTapGesture(static vm => vm.Save, [(static vm => vm, nameof(ViewModel.Save))], source: viewModel),
			new Label().BindTapGesture(static vm => vm.Save, source: viewModel, parameterGetter: static (Item x) => x.Id, parameterSource: item),
			new Label().BindTapGesture(static vm => vm.Save, [(static vm => vm, nameof(ViewModel.Save))], source: viewModel, parameterGetter: static (Item x) => x.Id, parameterHandlers: [(static x => x, nameof(Item.Id))], parameterSource: item),
			new Label().BindSwipeGesture(static vm => vm.Save, source: viewModel),
			new Label().BindSwipeGesture(static vm => vm.Save, [(static vm => vm, nameof(ViewModel.Save))], source: viewModel),
			new Label().BindSwipeGesture(static vm => vm.Save, source: viewModel, parameterGetter: static (Item x) => x.Id, parameterSource: item),
			new Label().BindSwipeGesture(static vm => vm.Save, [(static vm => vm, nameof(ViewModel.Save))], source: viewModel, parameterGetter: static (Item x) => x.Id, parameterHandlers: [(static x => x, nameof(Item.Id))], parameterSource: item)
		];
		var commands = labels.Select(static label => label.GestureRecognizers[0] switch
		{
			TapGestureRecognizer tap => tap.Command,
			SwipeGestureRecognizer swipe => swipe.Command,
			_ => null
		});

		// Assert
		Assert.That(commands, Is.All.SameAs(viewModel.Save));
	}

	// Only the parameterSource can give an untyped parameterGetter its type, so these calls need the overloads that have no source parameter
	[Test]
	public void BindCommandAndGestures_UntypedParameterGetterWithoutASource_BindsBoth()
	{
		// Arrange
		var viewModel = new ViewModel();
		var item = new Item();

		// Act
		Button[] buttons =
		[
			new Button { BindingContext = viewModel }.BindCommand(static (ViewModel vm) => vm.Save, parameterGetter: static x => x.Id, parameterSource: item),
			new Button { BindingContext = viewModel }.BindCommand(static (ViewModel vm) => vm.Save, [(static vm => vm, nameof(ViewModel.Save))], parameterGetter: static x => x.Id, parameterHandlers: [(static x => x, nameof(Item.Id))], parameterSource: item)
		];
		Label[] labels =
		[
			new Label { BindingContext = viewModel }.BindTapGesture(static (ViewModel vm) => vm.Save, parameterGetter: static x => x.Id, parameterSource: item, numberOfTapsRequired: 2),
			new Label { BindingContext = viewModel }.BindTapGesture(static (ViewModel vm) => vm.Save, [(static vm => vm, nameof(ViewModel.Save))], parameterGetter: static x => x.Id, parameterHandlers: [(static x => x, nameof(Item.Id))], parameterSource: item, numberOfTapsRequired: 2),
			new Label { BindingContext = viewModel }.BindSwipeGesture(static (ViewModel vm) => vm.Save, parameterGetter: static x => x.Id, parameterSource: item, direction: SwipeDirection.Up),
			new Label { BindingContext = viewModel }.BindSwipeGesture(static (ViewModel vm) => vm.Save, [(static vm => vm, nameof(ViewModel.Save))], parameterGetter: static x => x.Id, parameterHandlers: [(static x => x, nameof(Item.Id))], parameterSource: item, direction: SwipeDirection.Up)
		];
		var recognizers = labels.Select(static label => label.GestureRecognizers[0]).ToList();
		var taps = recognizers.OfType<TapGestureRecognizer>().ToList();
		var swipes = recognizers.OfType<SwipeGestureRecognizer>().ToList();

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(buttons.Select(static button => (button.Command, button.CommandParameter)), Is.All.EqualTo((viewModel.Save, (object)7)));
			Assert.That(taps.Select(static tap => (tap.Command, tap.CommandParameter, tap.NumberOfTapsRequired)), Is.EqualTo(Enumerable.Repeat((viewModel.Save, (object)7, 2), 2)));
			Assert.That(swipes.Select(static swipe => (swipe.Command, swipe.CommandParameter, swipe.Direction)), Is.EqualTo(Enumerable.Repeat((viewModel.Save, (object)7, SwipeDirection.Up), 2)));
		}
	}

	[Test]
	public void Bind_UntypedGetterWithoutAConverterParameter_PassesTheConverterTheDefault()
	{
		// Arrange
		var viewModel = new ViewModel();

		// Act
		string?[] texts =
		[
			new Label().Bind(Label.TextProperty, static vm => vm.Name, convert: static (string? name, object? parameter) => parameter is null ? "null" : parameter.GetType().Name, source: viewModel).Text,
			new Label().Bind(Label.TextProperty, static vm => vm.Name, convert: static (string? name, string? parameter) => parameter ?? "null", source: viewModel).Text,
			new Label().Bind(Label.TextProperty, static vm => vm.Name, convert: static (string? name, Item? parameter) => parameter is null ? "null" : "an item", source: viewModel).Text,
			new Label().Bind(Label.TextProperty, static vm => vm.Name, convert: static (string? name, int parameter) => $"{parameter}", source: viewModel).Text,
			new Label().Bind(Label.TextProperty, static vm => vm.Name, [(static vm => vm, nameof(ViewModel.Name))], convert: static (string? name, object? parameter) => parameter is null ? "null" : parameter.GetType().Name, source: viewModel).Text,
			new Label().Bind(Label.TextProperty, static vm => vm.Name, [(static vm => vm, nameof(ViewModel.Name))], convert: static (string? name, int parameter) => $"{parameter}", source: viewModel).Text
		];

		// Assert
		Assert.That(texts, Is.EqualTo(new[] { "null", "null", "null", "0", "null", "0" }));
	}

	[Test]
	public void Bind_UntypedGetterWithoutAConverterParameter_PassesConvertBackNull()
	{
		// Arrange
		var viewModel = new ViewModel();
		object? convertBackParameter = viewModel;
		var entry = new Entry().Bind(Entry.TextProperty,
			static vm => vm.Name,
			setter: static (vm, name) => vm.Name = name ?? "",
			convert: static (string? name, object? parameter) => name ?? "",
			convertBack: (string? text, object? parameter) =>
			{
				convertBackParameter = parameter;
				return text ?? "";
			},
			source: viewModel);

		// Act
		entry.Text = "b";

		// Assert
		Assert.That(convertBackParameter, Is.Null);
	}

	[Test]
	public void OldSignatures_AreObsoleteHiddenAndLastInLine()
	{
		// Arrange
		Type[] extensionTypes = [typeof(TypedBindingExtensions), typeof(TypedGesturesExtensions)];

		// Act
		var oldMethods = extensionTypes
			.SelectMany(static type => type.GetMethods(BindingFlags.Public | BindingFlags.Static))
			.Where(static method => method.GetCustomAttribute<ObsoleteAttribute>()?.DiagnosticId is "MCTM104")
			.ToList();

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(oldMethods, Has.Count.EqualTo(28));
			Assert.That(oldMethods.Select(static method => method.GetCustomAttribute<EditorBrowsableAttribute>()?.State), Is.All.EqualTo(EditorBrowsableState.Never));
			Assert.That(oldMethods.Select(static method => method.GetCustomAttribute<OverloadResolutionPriorityAttribute>()?.Priority), Is.All.EqualTo(-1));
		}
	}

	sealed class ViewModel : INotifyPropertyChanged
	{
		public event PropertyChangedEventHandler? PropertyChanged
		{
			add { }
			remove { }
		}

		public string Name { get; set; } = "a";
		public ICommand Save { get; } = new Command(static () => { });
	}

	sealed class Item
	{
		public int Id { get; set; } = 7;
	}

	sealed class Suffix : IValueConverter
	{
		public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => FormattableString.Invariant($"{value}?{parameter}");

		public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => value;
	}
}