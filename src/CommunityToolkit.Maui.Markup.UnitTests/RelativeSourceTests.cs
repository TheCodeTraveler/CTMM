using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture]
class RelativeSourceTests : BaseMarkupTestFixture
{
	[Test]
	public void Self_ReadsAndTracksTheElement()
	{
		// Arrange
		var label = new Label { FontSize = 10 }
			.Bind(Label.TextProperty, static (Label label) => label.FontSize, convert: static (double size) => $"{size} points", source: Relative.Self);
		var firstText = label.Text;

		// Act
		label.FontSize = 20;

		// Assert
		Assert.That((firstText, label.Text), Is.EqualTo(("10 points", "20 points")));
	}

	[Test]
	public void Self_TwoWay_WritesToTheElement()
	{
		// Arrange
		var entry = new Entry { Placeholder = "first" }
			.Bind(Entry.TextProperty, static (Entry entry) => entry.Placeholder, static (entry, text) => entry.Placeholder = text ?? string.Empty, source: Relative.Self);
		var firstText = entry.Text;

		// Act
		entry.Text = "typed";

		// Assert
		Assert.That((firstText, entry.Placeholder), Is.EqualTo(("first", "typed")));
	}

	[Test]
	public void TemplatedParent_InControlTemplate_ReadsAndWritesTheControl()
	{
		// Arrange
		var card = new CardView { Title = "first", BindingContext = new Story("unrelated") };
		card.ControlTemplate = new ControlTemplate(static () => new VerticalStackLayout
		{
			new Label().Bind(Label.TextProperty, static (CardView card) => card.Title, source: Relative.TemplatedParent),
			new Entry().Bind(Entry.TextProperty, static (CardView card) => card.Title, static (card, text) => card.Title = text ?? string.Empty, source: Relative.TemplatedParent)
		});
		var page = new ContentPage { Content = card };
		var (label, entry) = GetTemplateChildren(card);
		var firstText = (label.Text, entry.Text);

		// Act
		entry.Text = "typed";

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(firstText, Is.EqualTo(("first", "first")));
			Assert.That((page.Content, card.Title, label.Text), Is.EqualTo((card, "typed", "typed")));
		}
	}

	[Test]
	public void Ancestor_AddedToThePageLater_ReadsAndWritesThePage()
	{
		// Arrange
		var source = Relative.Ancestor<NewsPage>();
		var entry = new Entry()
			.Bind(Entry.TextProperty, static (NewsPage page) => page.Title, static (page, title) => page.Title = title ?? string.Empty, source: source);
		var textBeforeThePage = entry.Text;

		// Act
		var page = new NewsPage { Title = "News", Content = new VerticalStackLayout { new Border { Content = entry } } };
		var textOnThePage = entry.Text;
		page.Title = "Sport";
		var textAfterTheTitleChange = entry.Text;
		entry.Text = "typed";

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(textBeforeThePage, Is.Null.Or.Empty);
			Assert.That((textOnThePage, textAfterTheTitleChange, page.Title), Is.EqualTo(("News", "Sport", "typed")));
		}
	}

	[Test]
	public void Ancestor_LevelTwo_FindsTheSecondParent()
	{
		// Arrange
		var typed = new Label().Bind(Label.TextProperty, static (Layout layout) => layout.AutomationId, source: Relative.Ancestor<Layout>(2));

		// Act
		_ = new Grid { AutomationId = "outer", Children = { new ContentView { Content = new VerticalStackLayout { AutomationId = "inner", Children = { typed } } } } };

		// Assert
		Assert.That(typed.Text, Is.EqualTo("outer"));
	}

	[Test]
	public void AncestorBindingContext_InDataTemplate_BindsThePagesCommandAndTheItem()
	{
		// Arrange
		var source = Relative.AncestorBindingContext<NewsViewModel>();
		var viewModel = new NewsViewModel { Stories = [new("one"), new("two")] };
		var list = new VerticalStackLayout()
			.ItemsSource(viewModel.Stories)
			.ItemTemplate(new DataTemplate(() => new HorizontalStackLayout
			{
				new Label().Bind(Label.TextProperty, static (Story story) => story.Title),
				new Button().BindCommand(static (NewsViewModel vm) => vm.OpenCommand, source: source, parameterGetter: static (Story story) => story)
			}));
		var page = new NewsPage { Content = new ScrollView { Content = list } };

		// Act
		page.BindingContext = viewModel;
		var secondRow = (HorizontalStackLayout)list.Children[1];
		var button = (Button)secondRow.Children[1];
		button.Command?.Execute(button.CommandParameter);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(((Label)secondRow.Children[0]).Text, Is.EqualTo("two"));
			Assert.That(button.Command, Is.SameAs(viewModel.OpenCommand));
			Assert.That(viewModel.Opened, Is.SameAs(viewModel.Stories[1]));
		}
	}

	[Test]
	public void AncestorBindingContext_NewViewModel_ReadsAndWritesTheNewOne()
	{
		// Arrange
		var source = Relative.AncestorBindingContext<NewsViewModel>();
		var first = new NewsViewModel { Filter = "first" };
		var second = new NewsViewModel { Filter = "second" };
		var entry = new Entry { BindingContext = new Story("own context") }
			.Bind(Entry.TextProperty, static (NewsViewModel vm) => vm.Filter, static (vm, text) => vm.Filter = text ?? string.Empty, source: source);
		var page = new NewsPage { BindingContext = first, Content = new VerticalStackLayout { entry } };
		var firstText = entry.Text;

		// Act
		page.BindingContext = second;
		var secondText = entry.Text;
		((ITextInput)entry).Text = "typed";
		second.Filter = "changed";

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That((firstText, secondText, entry.Text), Is.EqualTo(("first", "second", "changed")));
			Assert.That(first.Filter, Is.EqualTo("first"));
			Assert.That(second.Writes, Is.EqualTo(new[] { "second", "typed", "changed" }));
		}
	}

	[Test]
	public void AncestorBindingContext_NearerViewModelArrivesLater_DoesNotWriteIntoTheFirstOne()
	{
		// Arrange
		var pageViewModel = new NewsViewModel { Maximum = 100, Volume = 80 };
		var cardViewModel = new NewsViewModel { Maximum = 10, Volume = 5 };
		var source = Relative.AncestorBindingContext<NewsViewModel>();
		var slider = new Slider()
			.Bind(Slider.MaximumProperty, static (NewsViewModel vm) => vm.Maximum, source: source)
			.Bind(Slider.ValueProperty, static (NewsViewModel vm) => vm.Volume, static (vm, volume) => vm.Volume = volume, source: source);
		var card = new ContentView { Content = new VerticalStackLayout { slider } };
		_ = new NewsPage { BindingContext = pageViewModel, Content = card };

		// Act
		card.BindingContext = cardViewModel;

		// Assert
		Assert.That((pageViewModel.Volume, cardViewModel.Volume), Is.EqualTo((80d, 5d)));
	}

	[Test]
	public void AncestorBindingContext_LevelTwo_SkipsTheNearerViewModel()
	{
		// Arrange
		var source = Relative.AncestorBindingContext<NewsViewModel>(2);
		var label = new Label().Bind(Label.TextProperty, static (NewsViewModel vm) => vm.Filter, source: source);

		// Act
		_ = new NewsPage
		{
			BindingContext = new NewsViewModel { Filter = "outer" },
			Content = new VerticalStackLayout { new ContentView { BindingContext = new NewsViewModel { Filter = "inner" }, Content = new ContentView { Content = label } } }
		};

		// Assert
		Assert.That(label.Text, Is.EqualTo("outer"));
	}

	[Test]
	public void AncestorBindingContext_LevelTwo_TwoWay_CountsAnInheritedViewModelOnce()
	{
		// Arrange
		var outerViewModel = new NewsViewModel { Filter = "outer" };
		var innerViewModel = new NewsViewModel { Filter = "inner" };
		var entry = new Entry()
			.Bind(Entry.TextProperty, static (NewsViewModel vm) => vm.Filter, static (vm, text) => vm.Filter = text ?? string.Empty, source: Relative.AncestorBindingContext<NewsViewModel>(2));
		_ = new NewsPage
		{
			BindingContext = outerViewModel,
			Content = new VerticalStackLayout { new ContentView { BindingContext = innerViewModel, Content = new ContentView { Content = entry } } }
		};

		// Act
		((ITextInput)entry).Text = "typed";

		// Assert
		Assert.That((outerViewModel.Filter, innerViewModel.Filter), Is.EqualTo(("typed", "inner")));
	}

	// MAUI sets the Parent of a ContentPresenter's content to the templated control, and searches the RealParent chain
	[TestCase(true)]
	[TestCase(false)]
	public void Ancestor_InAContentPresenter_TwoWay_WritesToWhatItReads(bool isBindingContext)
	{
		// Arrange
		var templateViewModel = new NewsViewModel { Filter = "template" };
		var card = new ContentView
		{
			ControlTemplate = new ControlTemplate(() => new Border { AutomationId = "border", BindingContext = templateViewModel, Content = new ContentPresenter() })
		};
		var border = (Border)((IVisualTreeElement)card).GetVisualChildren()[0];
		var entry = new Entry();
		card.Content = entry;
		_ = new NewsPage { BindingContext = new NewsViewModel { Filter = "page" }, Content = card };

		if (isBindingContext)
		{
			entry.Bind(Entry.TextProperty, static (NewsViewModel vm) => vm.Filter, static (vm, text) => vm.Filter = text ?? string.Empty, source: Relative.AncestorBindingContext<NewsViewModel>());
		}
		else
		{
			entry.Bind(Entry.TextProperty, static (Border view) => view.AutomationId, static (view, text) => view.StyleId = text, source: Relative.Ancestor<Border>());
		}

		var firstText = entry.Text;

		// Act
		((ITextInput)entry).Text = "typed";

		// Assert
		Assert.That((firstText, isBindingContext ? templateViewModel.Filter : border.StyleId), Is.EqualTo((isBindingContext ? "template" : "border", "typed")));
	}

	[Test]
	[SetCulture("tr-TR")]
	[SetUICulture("tr-TR")]
	public void AncestorBindingContext_TurkishDecimal_WritesTheTypedNumber()
	{
		// Arrange
		var viewModel = new NewsViewModel { Price = 3.5m };
		var entry = new Entry { BindingContext = new Story("own context") }
			.Bind(Entry.TextProperty, static (NewsViewModel vm) => vm.Price, static (vm, price) => vm.Price = price, source: Relative.AncestorBindingContext<NewsViewModel>());
		_ = new NewsPage { BindingContext = viewModel, Content = entry };
		var firstText = entry.Text;

		// Act
		entry.Text = "4,25";

		// Assert
		Assert.That((firstText, viewModel.Price, entry.Text), Is.EqualTo(("3,5", 4.25m, "4,25")));
	}

	[Test]
	public void AncestorBindingContext_ConvertBack_WritesTheConvertedValue()
	{
		// Arrange
		var viewModel = new NewsViewModel { Filter = "a" };
		var entry = new Entry()
			.Bind(Entry.TextProperty, static (NewsViewModel vm) => vm.Filter, static (vm, filter) => vm.Filter = filter ?? string.Empty,
				convert: static (string? filter) => $"[{filter}]", convertBack: static (string? text) => text?.Trim('[', ']') ?? string.Empty,
				source: Relative.AncestorBindingContext<NewsViewModel>());
		_ = new NewsPage { BindingContext = viewModel, Content = entry };
		var firstText = entry.Text;

		// Act
		entry.Text = "[b]";

		// Assert
		Assert.That((firstText, viewModel.Filter), Is.EqualTo(("[a]", "b")));
	}

	[Test]
	public void AncestorBindingContext_OneWayToSource_WritesOnceTheViewModelIsFound()
	{
		// Arrange
		var viewModel = new NewsViewModel { Filter = "old" };
		var entry = new Entry { Text = "typed" }
			.Bind(Entry.TextProperty, static (NewsViewModel vm) => vm.Filter, static (vm, filter) => vm.Filter = filter ?? string.Empty, BindingMode.OneWayToSource, source: Relative.AncestorBindingContext<NewsViewModel>());

		// Act
		_ = new NewsPage { BindingContext = viewModel, Content = entry };

		// Assert
		Assert.That(viewModel.Filter, Is.EqualTo("typed"));
	}

	[TestCase(true)]
	[TestCase(false)]
	public void AncestorBindingContext_PickerItemsChangeWithTheViewModel_LeavesTheOldViewModelAlone(bool isRelative)
	{
		// Arrange
		var first = new NewsViewModel { Choices = ["a", "b", "c"], SelectedIndex = 2 };
		var second = new NewsViewModel { Choices = ["x"], SelectedIndex = 0 };
		BindingSource<NewsViewModel>? source = null;
		if (isRelative)
		{
			source = Relative.AncestorBindingContext<NewsViewModel>();
		}
		var picker = new Picker()
			.Bind(Picker.ItemsSourceProperty, static (NewsViewModel vm) => vm.Choices, source: source)
			.Bind(Picker.SelectedIndexProperty, static (NewsViewModel vm) => vm.SelectedIndex, static (vm, index) => vm.SelectedIndex = index, source: source);
		var page = new NewsPage { BindingContext = first, Content = new VerticalStackLayout { picker } };

		// Act
		page.BindingContext = second;

		// Assert
		Assert.That((first.SelectedIndex, second.SelectedIndex, picker.SelectedIndex), Is.EqualTo((2, 0, 0)));
	}

	[TestCase(true)]
	[TestCase(false)]
	public void AncestorBindingContext_SliderMaximumShrinksWithTheViewModel_LeavesTheOldViewModelAlone(bool isRelative)
	{
		// Arrange
		var first = new NewsViewModel { Maximum = 100, Volume = 80 };
		var second = new NewsViewModel { Maximum = 10, Volume = 5 };
		BindingSource<NewsViewModel>? source = null;
		if (isRelative)
		{
			source = Relative.AncestorBindingContext<NewsViewModel>();
		}
		var slider = new Slider()
			.Bind(Slider.MaximumProperty, static (NewsViewModel vm) => vm.Maximum, source: source)
			.Bind(Slider.ValueProperty, static (NewsViewModel vm) => vm.Volume, static (vm, volume) => vm.Volume = volume, source: source);
		var page = new NewsPage { BindingContext = first, Content = new VerticalStackLayout { slider } };

		// Act
		page.BindingContext = second;

		// Assert
		Assert.That((first.Volume, second.Volume), Is.EqualTo((80d, 5d)));
	}

	[Test]
	public void AncestorBindingContext_OnTapGesture_FindsThePagesViewModel()
	{
		// Arrange
		var viewModel = new NewsViewModel();
		var story = new Story("one");
		var label = new Label { BindingContext = story }
			.BindTapGesture(static (NewsViewModel vm) => vm.OpenCommand, source: Relative.AncestorBindingContext<NewsViewModel>(), parameterGetter: static (Story story) => story);

		// Act
		_ = new NewsPage { BindingContext = viewModel, Content = new VerticalStackLayout { label } };
		var tapGesture = (TapGestureRecognizer)label.GestureRecognizers[0];

		// Assert
		Assert.That((tapGesture.Command, tapGesture.CommandParameter), Is.EqualTo((viewModel.OpenCommand, story)));
	}

	[Test]
	public void Self_OnTapGesture_IsTheRecognizer()
	{
		// Arrange
		var command = new Command(static () => { });

		// Act
		var exception = Assert.Throws<ArgumentException>(() => new Button { Command = command }.BindTapGesture(static (Button button) => button.Command, source: Relative.Self));

		// Assert
		Assert.That(exception?.Message, Does.Contain(nameof(TapGestureRecognizer)));
	}

	[Test]
	public void RelativeSourceThatCannotSupplyTheGetter_ThrowsAndNamesTheParameter()
	{
		// Arrange
		var button = new Button();

		// Act
		var wrongParameterSource = Assert.Throws<ArgumentException>(() => button.BindCommand(static (NewsViewModel vm) => vm.OpenCommand, parameterGetter: static (Story story) => story, parameterSource: Relative.Self));
		var wrongHandlersParameterSource = Assert.Throws<ArgumentException>(() => button.BindCommand(static (NewsViewModel vm) => vm.OpenCommand, [(static vm => vm, nameof(NewsViewModel.OpenCommand))], parameterGetter: static (Story story) => story, parameterHandlers: [(static story => story, nameof(Story.Title))], parameterSource: Relative.Self));
		var wrongSelf = Assert.Throws<ArgumentException>(() => button.BindCommand(static (NewsViewModel vm) => vm.OpenCommand, source: Relative.Self));
		var ancestorElement = Assert.Throws<ArgumentException>(() => button.BindCommand(static (NewsViewModel vm) => vm.OpenCommand, source: Relative.Ancestor<Grid>()));
		var otherAncestorType = Assert.Throws<ArgumentException>(() => button.BindCommand(static (NewsViewModel vm) => vm.OpenCommand, source: Relative.AncestorBindingContext<Story>()));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(wrongParameterSource?.ParamName, Is.EqualTo("parameterSource"));
			Assert.That(wrongHandlersParameterSource?.ParamName, Is.EqualTo("parameterSource"));
			Assert.That(wrongSelf?.ParamName, Is.EqualTo("source"));
			Assert.That(ancestorElement?.ParamName, Is.EqualTo("source"));
			Assert.That(otherAncestorType?.ParamName, Is.EqualTo("source"));
			Assert.That(button.IsSet(Button.CommandProperty), Is.False);
		}
	}

	[TestCase(0)]
	[TestCase(-1)]
	public void Level_BelowOne_Throws(int level)
	{
		// Act & Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.Throws<ArgumentOutOfRangeException>(() => Relative.Ancestor<Grid>(level));
			Assert.Throws<ArgumentOutOfRangeException>(() => Relative.AncestorBindingContext<NewsViewModel>(level));
		}
	}

	[Test]
	public void NoAncestorFound_ShowsTheDefaultValueWithoutAnError()
	{
		// Arrange
		var label = new Label { BindingContext = new Story("own context") }
			.Bind(Label.TextProperty, static (NewsViewModel vm) => vm.Filter, source: Relative.AncestorBindingContext<NewsViewModel>());

		// Act
		_ = new NewsPage { BindingContext = new Story("wrong"), Content = label };

		// Assert
		Assert.That(label.Text, Is.Null.Or.Empty);
	}

	[Test]
	public void RelativeSource_WithBindingContextOfAnotherType_IsNotChecked()
	{
		// Arrange
		var label = new Label { BindingContext = new Story("own context") };

		// Act & Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.DoesNotThrow(() => label.Bind(Label.TextProperty, static (NewsViewModel vm) => vm.Filter, source: Relative.AncestorBindingContext<NewsViewModel>()));
			Assert.DoesNotThrow(() => label.BindingContext = new Story("another"));
			Assert.Throws<InvalidOperationException>(() => label.Bind(Label.TextProperty, static (NewsViewModel vm) => vm.Filter, source: null));
		}
	}

	[Test]
	public void RelativeSource_AfterBindingContextBinding_RemovesTheCheck()
	{
		// Arrange
		var label = new Label().Bind(Label.TextProperty, static (NewsViewModel vm) => vm.Filter);

		// Act
		label.Bind(Label.TextProperty, static (NewsViewModel vm) => vm.Filter, source: Relative.AncestorBindingContext<NewsViewModel>());

		// Assert
		Assert.DoesNotThrow(() => label.BindingContext = new Story("one"));
	}

	[Test]
	public void AncestorBindingContext_TargetThatIsNotAnElement_Throws()
	{
		// Arrange
		var behavior = new BackButtonBehavior();

		// Act
		var exception = Assert.Throws<InvalidOperationException>(() => behavior.Bind(BackButtonBehavior.CommandProperty, static (NewsViewModel vm) => vm.OpenCommand, source: Relative.AncestorBindingContext<NewsViewModel>()));

		// Assert
		Assert.That(exception?.Message, Does.Contain(nameof(BackButtonBehavior)));
	}

	[Test]
	public void Ancestor_ViewRemovedFromThePage_LeavesThePageAlone()
	{
		// Arrange
		var entry = new Entry()
			.Bind(Entry.TextProperty, static (NewsPage page) => page.Title, static (page, title) => page.Title = title ?? string.Empty, source: Relative.Ancestor<NewsPage>());
		var row = new HorizontalStackLayout { entry };
		var list = new VerticalStackLayout { row };
		var page = new NewsPage { Title = "News", Content = list };

		// Act
		list.Remove(row);

		// Assert
		Assert.That(page.Title, Is.EqualTo("News"));
	}

	[TestCase(true)]
	[TestCase(false)]
	public void TemplatedParent_ViewLeavesTheTemplate_LeavesTheControlAlone(bool isTemplateReplaced)
	{
		// Arrange
		var card = new CardView { Title = "first" };
		card.ControlTemplate = new ControlTemplate(static () => new VerticalStackLayout
		{
			new Entry().Bind(Entry.TextProperty, static (CardView card) => card.Title, static (card, text) => card.Title = text ?? string.Empty, source: Relative.TemplatedParent)
		});
		_ = new ContentPage { Content = card };
		var layout = (VerticalStackLayout)((IVisualTreeElement)card).GetVisualChildren()[0];

		// Act
		if (isTemplateReplaced)
		{
			card.ControlTemplate = new ControlTemplate(static () => new Label());
		}
		else
		{
			layout.RemoveAt(0);
		}

		// Assert
		Assert.That(card.Title, Is.EqualTo("first"));
	}

	[Test]
	public void Instance_DerivedInterfaceAndNullSources_AreRead()
	{
		// Arrange
		var viewModel = new DerivedViewModel { Filter = "derived" };
		NewsViewModel? noViewModel = null;

		// Act
		var fromDerived = new Label().Bind(Label.TextProperty, static (NewsViewModel vm) => vm.Filter, source: viewModel);
		var fromInterface = new Label().Bind(Label.TextProperty, static (INamed named) => named.Name, source: viewModel);
		var fromNullVariable = new Label { BindingContext = viewModel }.Bind(Label.TextProperty, static (NewsViewModel vm) => vm.Filter, source: noViewModel);

		// Assert
		Assert.That((fromDerived.Text, fromInterface.Text, fromNullVariable.Text), Is.EqualTo(("derived", "name", "derived")));
	}

	[Test]
	public void RelativeSources_WorkInMauiAndStringPathBindings()
	{
		// Arrange
		var mauiBinding = new Label();
		var stringPath = new Label().Bind(Label.TextProperty, nameof(NewsViewModel.Filter), source: Relative.AncestorBindingContext<NewsViewModel>());
		mauiBinding.SetBinding(Label.TextProperty, BindingBase.Create(static (NewsViewModel vm) => vm.Filter, source: Relative.AncestorBindingContext<NewsViewModel>()));

		// Act
		_ = new NewsPage { BindingContext = new NewsViewModel { Filter = "news" }, Content = new VerticalStackLayout { mauiBinding, stringPath } };

		// Assert
		Assert.That((mauiBinding.Text, stringPath.Text), Is.EqualTo(("news", "news")));
	}

	static (Label Label, Entry Entry) GetTemplateChildren(ContentView control)
	{
		var layout = (VerticalStackLayout)((IVisualTreeElement)control).GetVisualChildren()[0];
		return ((Label)layout.Children[0], (Entry)layout.Children[1]);
	}

	interface INamed
	{
		string Name { get; }
	}

	sealed class DerivedViewModel : NewsViewModel;

	sealed class NewsPage : ContentPage;

	sealed class CardView : ContentView
	{
		public static readonly BindableProperty TitleProperty = BindableProperty.Create(nameof(Title), typeof(string), typeof(CardView), string.Empty);

		public string Title
		{
			get => (string)GetValue(TitleProperty);
			set => SetValue(TitleProperty, value);
		}
	}

	internal sealed record Story(string Title);

	internal class NewsViewModel : INotifyPropertyChanged, INamed
	{
		public NewsViewModel() => OpenCommand = new Command<Story>(story => Opened = story);

		public event PropertyChangedEventHandler? PropertyChanged;

		public IReadOnlyList<Story> Stories { get; init; } = [];
		public ICommand OpenCommand { get; }
		public string Name { get; } = "name";
		public Story? Opened { get; private set; }
		public List<string> Writes { get; } = [];
		public List<string> Choices { get; init; } = [];
		public double Maximum { get; init; } = 1;

		public string Filter { get; set { field = value; Writes.Add(value); OnPropertyChanged(); } } = string.Empty;
		public decimal Price { get; set { field = value; OnPropertyChanged(); } }
		public int SelectedIndex { get; set { field = value; OnPropertyChanged(); } }
		public double Volume { get; set { field = value; OnPropertyChanged(); } }

		void OnPropertyChanged([CallerMemberName] string? propertyName = null) => PropertyChanged?.Invoke(this, new(propertyName));
	}
}