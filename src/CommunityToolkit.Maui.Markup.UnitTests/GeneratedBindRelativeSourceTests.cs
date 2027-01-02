using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

// Markup's source generator writes the code of every bind whose lambda is in the call. A lambda in a variable keeps the run-time path, and both have to give the same result.
// RelativeSourceTests and RelativeSourceItemRowTests have all the rules, for the run-time path
class GeneratedBindRelativeSourceTests : BaseMarkupTestFixture
{
	static readonly Expression<Func<Survey, IList<string>>> choicesGetter = static survey => survey.Options.Choices;
	static readonly Expression<Func<Answer, string?>> choiceGetter = static answer => answer.Details.Choice;
	static readonly Expression<Func<Answer, int>> indexGetter = static answer => answer.Details.Index;
	static readonly Expression<Func<SearchPage, string?>> filterGetter = static page => page.Filter.Text;
	static readonly Expression<Func<Radio, double>> volumeGetter = static radio => radio.Settings.Volume;
	static readonly Expression<Func<Quiz, double>> capGetter = static quiz => quiz.Rules.Cap!.Value;
	static readonly Expression<Func<Quiz, double>> highestScoreGetter = static quiz => quiz.Rules.HighestScore;
	static readonly Expression<Func<Quiz, string>> capTextGetter = static quiz => quiz.Rules.CapText;
	static readonly Expression<Func<Player, double>> scoreGetter = static player => player.Result.Score;

	// MAUI holds a parent weakly, so the tests keep the page around a row alive
	Page? page;

	internal enum Overload
	{
		TargetProperty,
		Converters,
		DefaultProperty
	}

	internal enum LambdaKind
	{
		ThroughAnotherObject,
		OwnPrivateSetter,
		InAVariable
	}

	internal enum UnreadableMaximum
	{
		OwnerIsNull,
		PropertyThrows,
		ConverterThrows
	}

	[Test]
#if DEBUG
	[Ignore("A Debug build gets no generated getters, so that .NET Hot Reload works")]
#endif
	public void TheLambdasInThisFixtureAreIntercepted()
	{
		// Act
		var interceptors = typeof(GeneratedBindRelativeSourceTests).Assembly.GetTypes()
			.Single(static type => type.Name.EndsWith("__TypedBinds", StringComparison.Ordinal) && type.Name.Contains(nameof(GeneratedBindRelativeSourceTests), StringComparison.Ordinal))
			.GetMethods().Where(static method => method.IsStatic);

		// Assert
		// The 28 calls need fewer methods, because calls with the same signature and the same generated getter share one
		Assert.That(interceptors.Count(), Is.EqualTo(21));
	}

	[Test]
	public void PageListLoadsLater_KeepsTheItemsChoiceAndShowsIt([Values] Overload overload, [Values] LambdaKind lambdaKind)
	{
		// Arrange
		var survey = new Survey { Options = new() { Choices = null! } };
		var answer = new Answer("b");
		var picker = CreateChoicePicker(overload, lambdaKind);
		picker.BindingContext = answer;
		ShowOnAPage(new VerticalStackLayout { picker }, survey);
		var choiceBeforeLoading = answer.GetChoice(overload, lambdaKind);

		// Act
		survey.Options = new();

		// Assert
		Assert.That((choiceBeforeLoading, answer.GetChoice(overload, lambdaKind), picker.SelectedItem, picker.SelectedIndex), Is.EqualTo(("b", "b", "b", 1)));
	}

	[Test]
	public void ItemMovedAndRemoved_KeepsEveryItemsChoice([Values] Overload overload, [Values] LambdaKind lambdaKind)
	{
		// Arrange
		var answers = new ObservableCollection<Answer> { new("a"), new("b"), new("c") };
		var allAnswers = answers.ToList();
		var list = new VerticalStackLayout()
			.ItemsSource(answers)
			.ItemTemplate(new DataTemplate(() => CreateChoicePicker(overload, lambdaKind)));
		ShowOnAPage(list, new Survey());

		// Act
		answers.Move(0, 2);
		answers.RemoveAt(0);

		// Assert
		Assert.That(allAnswers.Select(answer => answer.GetChoice(overload, lambdaKind)), Is.EqualTo(new[] { "a", "b", "c" }));
	}

	[Test]
	public void RowRecycledForAnotherItem_KeepsBothItemsAndShowsTheNewOne([Values] Overload overload, [Values] LambdaKind lambdaKind)
	{
		// Arrange
		var (first, second) = (new Answer("c"), new Answer("b"));
		var picker = CreateChoicePicker(overload, lambdaKind);
		picker.BindingContext = first;
		var list = new VerticalStackLayout { picker };
		ShowOnAPage(list, new Survey());

		// Act
		list.Remove(picker);
		picker.BindingContext = second;
		list.Add(picker);

		// Assert
		Assert.That((first.GetChoice(overload, lambdaKind), second.GetChoice(overload, lambdaKind), picker.SelectedItem), Is.EqualTo(("c", "b", "b")));
	}

	[Test]
	public void RowRemovedAndAddedWithTheSameItem_ShowsTheItemsChoiceAgainAndWritesTheNextEdit([Values] Overload overload, [Values] LambdaKind lambdaKind)
	{
		// Arrange
		var answer = new Answer("b");
		var picker = CreateChoicePicker(overload, lambdaKind);
		picker.BindingContext = answer;
		var list = new VerticalStackLayout { picker };
		ShowOnAPage(list, new Survey());

		// Act
		list.Remove(picker);
		var choiceWhileRemoved = answer.GetChoice(overload, lambdaKind);
		list.Add(picker);
		var shownAgain = picker.SelectedItem;
		picker.SelectedItem = "a";

		// Assert
		Assert.That((choiceWhileRemoved, shownAgain, answer.GetChoice(overload, lambdaKind)), Is.EqualTo(("b", "b", "a")));
	}

	[Test]
	public void PageListReplacedWhileTheRowIsOffThePage_ShowsTheItemsChoiceAgain([Values] Overload overload, [Values] LambdaKind lambdaKind)
	{
		// Arrange
		var survey = new Survey();
		var answer = new Answer("b");
		var picker = CreateChoicePicker(overload, lambdaKind);
		picker.BindingContext = answer;
		var list = new VerticalStackLayout { picker };
		ShowOnAPage(list, survey);

		// Act
		list.Remove(picker);
		survey.Options = new() { Choices = ["a", "b", "c", "d"] };
		list.Add(picker);

		// Assert
		Assert.That((answer.GetChoice(overload, lambdaKind), picker.SelectedItem, picker.SelectedIndex), Is.EqualTo(("b", "b", 1)));
	}

	[Test]
	public void ViewModelOfThePageReplaced_LeavesTheOldOneAlone([Values] Overload overload, [Values] LambdaKind lambdaKind, [Values] bool isRelative)
	{
		// Arrange
		var first = new Radio(maximum: 100, volume: 80);
		var second = new Radio(maximum: 10, volume: 5);
		var slider = Radio.CreateVolumeSlider(overload, lambdaKind, isRelative);
		page = new ContentPage { BindingContext = first, Content = new VerticalStackLayout { slider } };

		// Act
		page.BindingContext = second;

		// Assert
		Assert.That((first.GetVolume(lambdaKind), second.GetVolume(lambdaKind)), Is.EqualTo((80d, 5d)));
	}

	[Test]
	public void PropertyOfThePageAroundARow_IsWrittenOnlyWhileTheRowIsOnThePage([Values] Overload overload, [Values] LambdaKind lambdaKind)
	{
		// Arrange
		var searchPage = new SearchPage();
		var entry = SearchPage.CreateSearchEntry(overload, lambdaKind);
		var list = new VerticalStackLayout { entry };
		searchPage.Content = list;

		// Act
		entry.Text = "typed on the page";
		list.Remove(entry);
		entry.Text = "typed off the page";
		var searchWhileRemoved = searchPage.GetSearch(lambdaKind);
		list.Add(entry);

		// Assert
		Assert.That((searchWhileRemoved, entry.Text), Is.EqualTo(("typed on the page", "typed on the page")));
	}

	[Test]
	public void MaximumOfThePageCannotBeReadYet_RowGetsAnotherItem_KeepsTheItemsValueAndShowsIt([Values] UnreadableMaximum unreadableMaximum, [Values] LambdaKind lambdaKind, [Values] bool isBoundWithASetter)
	{
		// Arrange
		using var warnings = new TraceWarningRecorder();
		var quiz = new Quiz();
		var player = new Player(180);
		var stepper = CreateScoreStepper(unreadableMaximum, lambdaKind, isBoundWithASetter);
		stepper.BindingContext = new Player(40);
		ShowInAWindow(stepper, quiz);

		// Act
		stepper.BindingContext = player;
		var scoreBeforeTheMaximum = player.GetScore(lambdaKind);
		quiz.Rules = new() { Cap = 200, CapText = "200", Scores = [200] };

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That((scoreBeforeTheMaximum, player.GetScore(lambdaKind), stepper.Value), Is.EqualTo((180d, 180d, 180d)));
			Assert.That(warnings.Messages, Is.Empty);
		}
	}

	[Test]
	public void MaximumOfThePageCanNeverBeRead_UserEdits_WritesEveryEditAndWarnsOnce([Values] UnreadableMaximum unreadableMaximum, [Values] LambdaKind lambdaKind, [Values] bool isBoundWithASetter)
	{
		// Arrange
		using var warnings = new TraceWarningRecorder();
		var player = new Player(180);
		var stepper = CreateScoreStepper(unreadableMaximum, lambdaKind, isBoundWithASetter);
		stepper.BindingContext = player;
		ShowInAWindow(stepper, new Quiz());

		// Act
		var (shownScore, keptScore) = (stepper.Value, player.GetScore(lambdaKind));
		stepper.Value = 90;
		var scoreAfterTheFirstEdit = player.GetScore(lambdaKind);
		stepper.Value = 100;

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That((shownScore, keptScore), Is.EqualTo((100d, 180d)));
			Assert.That((scoreAfterTheFirstEdit, player.GetScore(lambdaKind), stepper.Value), Is.EqualTo((90d, 100d, 100d)));
			Assert.That(warnings.Messages, Has.Exactly(1).Contains("outside the control's minimum and maximum"));
		}
	}

	// .NET MAUI shows only the fallback value for a maximum that it can't read, so only that one is the limit
	[Test]
	public void MaximumOfThePageCannotBeRead_FallbackOrTargetNullValueEqualsTheDefault_OnlyTheFallbackValueIsTheLimit([Values] UnreadableMaximum unreadableMaximum, [Values] LambdaKind lambdaKind, [Values] bool isFallbackValue)
	{
		// Arrange
		const double defaultMaximum = 100;
		var player = new Player(180);
		var stepper = CreateScoreStepper(unreadableMaximum, lambdaKind, isBoundWithASetter: false, isFallbackValue ? defaultMaximum : null, isFallbackValue ? null : defaultMaximum);
		stepper.BindingContext = new Player(40);
		ShowInAWindow(stepper, new Quiz());

		// Act
		stepper.BindingContext = player;

		// Assert
		Assert.That((player.GetScore(lambdaKind), stepper.Value), Is.EqualTo((isFallbackValue ? defaultMaximum : 180d, defaultMaximum)));
	}

	[Test]
	public void RelativeSource_TargetThatIsNotAnElement_ThrowsBeforeTheCommandIsBound()
	{
		// Arrange
		var behavior = new BackButtonBehavior();

		// Act
		var exception = Assert.Throws<ArgumentException>(() => behavior.BindCommand(static (Survey survey) => survey.Options.OpenCommand, source: Relative.AncestorBindingContext<Survey>()));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That((exception?.ParamName, behavior.Command), Is.EqualTo(("source", (ICommand?)null)));
			Assert.That(exception?.Message, Does.Contain($"a {typeof(BackButtonBehavior)} is not an Element"));
		}
	}

	[Test]
	public void RelativeParameterSource_TargetThatIsNotAnElement_ThrowsBeforeTheCommandIsBound()
	{
		// Arrange
		var behavior = new BackButtonBehavior();

		// Act
		var exception = Assert.Throws<ArgumentException>(() => behavior.BindCommand(static (Survey survey) => survey.Options.OpenCommand, source: new Survey(), parameterGetter: static (Answer answer) => answer.Details.Choice, parameterSource: Relative.AncestorBindingContext<Answer>()));

		// Assert
		Assert.That((exception?.ParamName, behavior.Command, behavior.CommandParameter), Is.EqualTo(("parameterSource", (ICommand?)null, (object?)null)));
	}

	void ShowOnAPage(View list, Survey survey) => page = new ContentPage { BindingContext = survey, Content = list };

	void ShowInAWindow(View control, Quiz quiz)
	{
		page = new ContentPage { BindingContext = quiz, Content = new VerticalStackLayout { control } };
		_ = new Window(page);
	}

	static Stepper CreateScoreStepper(UnreadableMaximum unreadableMaximum, LambdaKind lambdaKind, bool isBoundWithASetter, double? fallbackValue = null, double? targetNullValue = null)
	{
		var source = Relative.AncestorBindingContext<Quiz>();
		var stepper = new Stepper();
		_ = (unreadableMaximum, lambdaKind) switch
		{
			(UnreadableMaximum.OwnerIsNull, LambdaKind.InAVariable) => stepper.Bind(Stepper.MaximumProperty, capGetter, convert: ToMaximum, source: source, targetNullValue: targetNullValue, fallbackValue: fallbackValue),
			(UnreadableMaximum.OwnerIsNull, _) => stepper.Bind(Stepper.MaximumProperty, static (Quiz quiz) => quiz.Rules.Cap!.Value, convert: ToMaximum, source: source, targetNullValue: targetNullValue, fallbackValue: fallbackValue),
			(UnreadableMaximum.PropertyThrows, LambdaKind.InAVariable) => stepper.Bind(Stepper.MaximumProperty, highestScoreGetter, convert: ToMaximum, source: source, targetNullValue: targetNullValue, fallbackValue: fallbackValue),
			(UnreadableMaximum.PropertyThrows, _) => stepper.Bind(Stepper.MaximumProperty, static (Quiz quiz) => quiz.Rules.HighestScore, convert: ToMaximum, source: source, targetNullValue: targetNullValue, fallbackValue: fallbackValue),
			(_, LambdaKind.InAVariable) => stepper.Bind(Stepper.MaximumProperty, capTextGetter, convert: ParseMaximum, source: source, targetNullValue: targetNullValue, fallbackValue: fallbackValue),
			_ => stepper.Bind(Stepper.MaximumProperty, static (Quiz quiz) => quiz.Rules.CapText, convert: ParseMaximum, source: source, targetNullValue: targetNullValue, fallbackValue: fallbackValue)
		};

		return (lambdaKind, isBoundWithASetter) switch
		{
			(LambdaKind.OwnPrivateSetter, _) => Player.BindOwnScore(stepper, isBoundWithASetter),
			(LambdaKind.InAVariable, true) => stepper.Bind(Stepper.ValueProperty, scoreGetter, static (player, score) => player.Result.Score = score),
			(LambdaKind.InAVariable, false) => stepper.BindTwoWay(Stepper.ValueProperty, scoreGetter),
			(_, true) => stepper.Bind(Stepper.ValueProperty, static (Player player) => player.Result.Score, static (player, score) => player.Result.Score = score),
			_ => stepper.BindTwoWay(Stepper.ValueProperty, static (Player player) => player.Result.Score)
		};
	}

	static double? ToMaximum(double maximum) => maximum;

	static double? ParseMaximum(string? text) => double.Parse(text ?? string.Empty, CultureInfo.InvariantCulture);

	static Picker CreateChoicePicker(Overload overload, LambdaKind lambdaKind)
	{
		var source = Relative.AncestorBindingContext<Survey>();
		var picker = lambdaKind is LambdaKind.InAVariable
			? new Picker().Bind(Picker.ItemsSourceProperty, choicesGetter, source: source)
			: new Picker().Bind(Picker.ItemsSourceProperty, static (Survey survey) => survey.Options.Choices, source: source);

		return (lambdaKind, overload) switch
		{
			(LambdaKind.OwnPrivateSetter, _) => Answer.BindOwnChoice(picker, overload),
			(LambdaKind.InAVariable, Overload.TargetProperty) => picker.BindTwoWay(Picker.SelectedItemProperty, choiceGetter),
			(LambdaKind.InAVariable, Overload.Converters) => picker.BindTwoWay(Picker.SelectedItemProperty, indexGetter, ToChoice, ToIndex),
			(LambdaKind.InAVariable, _) => picker.BindTwoWay(indexGetter),
			(_, Overload.TargetProperty) => picker.BindTwoWay(Picker.SelectedItemProperty, static (Answer answer) => answer.Details.Choice),
			(_, Overload.Converters) => picker.BindTwoWay(Picker.SelectedItemProperty, static (Answer answer) => answer.Details.Index, ToChoice, ToIndex),
			_ => picker.BindTwoWay(static (Answer answer) => answer.Details.Index)
		};
	}

	static string? ToChoice(int index) => index < 0 ? null : "abc"[index].ToString();

	static int ToIndex(string? choice) => choice is null ? -1 : "abc".IndexOf(choice, StringComparison.Ordinal);

	// Not private, so that the generated code can name them
	internal sealed class Survey : INotifyPropertyChanged
	{
		public event PropertyChangedEventHandler? PropertyChanged;

		public Options Options { get; set { field = value; PropertyChanged?.Invoke(this, new(nameof(Options))); } } = new();
	}

	internal sealed class Options
	{
		public IList<string> Choices { get; init; } = ["a", "b", "c"];

		public ICommand OpenCommand { get; } = new Command(static () => { });
	}

	internal sealed class Answer(string choice) : INotifyPropertyChanged
	{
		public event PropertyChangedEventHandler? PropertyChanged;

		public Details Details { get; } = new(choice);

		public string? OwnChoice { get; private set { field = value; OnPropertyChanged(); } } = choice;

		public int OwnIndex { get; private set { field = value; OnPropertyChanged(); } } = ToIndex(choice);

		public static Picker BindOwnChoice(Picker picker, Overload overload) => overload switch
		{
			Overload.TargetProperty => picker.BindTwoWay(Picker.SelectedItemProperty, static (Answer answer) => answer.OwnChoice),
			Overload.Converters => picker.BindTwoWay(Picker.SelectedItemProperty, static (Answer answer) => answer.OwnIndex, ToChoice, ToIndex),
			_ => picker.BindTwoWay(static (Answer answer) => answer.OwnIndex)
		};

		public string? GetChoice(Overload overload, LambdaKind lambdaKind) => (lambdaKind, overload) switch
		{
			(LambdaKind.OwnPrivateSetter, Overload.TargetProperty) => OwnChoice,
			(LambdaKind.OwnPrivateSetter, _) => ToChoice(OwnIndex),
			(_, Overload.TargetProperty) => Details.Choice,
			_ => ToChoice(Details.Index)
		};

		void OnPropertyChanged([CallerMemberName] string? propertyName = null) => PropertyChanged?.Invoke(this, new(propertyName));
	}

	internal sealed class Details(string choice) : INotifyPropertyChanged
	{
		public event PropertyChangedEventHandler? PropertyChanged;

		public string? Choice { get; set { field = value; PropertyChanged?.Invoke(this, new(nameof(Choice))); } } = choice;

		public int Index { get; set { field = value; PropertyChanged?.Invoke(this, new(nameof(Index))); } } = ToIndex(choice);
	}

	internal sealed class Settings(double maximum, double volume)
	{
		public double Maximum { get; } = maximum;

		public double Volume { get; set; } = volume;
	}

	internal sealed class Radio(double maximum, double volume)
	{
		public Settings Settings { get; } = new(maximum, volume);

		public double OwnVolume { get; private set; } = volume;

		public static Slider CreateVolumeSlider(Overload overload, LambdaKind lambdaKind, bool isRelative)
		{
			BindingSource<Radio>? source = null;
			if (isRelative)
			{
				source = Relative.AncestorBindingContext<Radio>();
			}

			var slider = new Slider().Bind(Slider.MaximumProperty, static (Radio radio) => radio.Settings.Maximum, source: source);
			return (lambdaKind, overload) switch
			{
				(LambdaKind.ThroughAnotherObject, Overload.TargetProperty) => slider.BindTwoWay(Slider.ValueProperty, static (Radio radio) => radio.Settings.Volume, source),
				(LambdaKind.ThroughAnotherObject, Overload.Converters) => slider.BindTwoWay(Slider.ValueProperty, static (Radio radio) => radio.Settings.Volume, KeepNumber, KeepNumber, source),
				(LambdaKind.ThroughAnotherObject, _) => slider.BindTwoWay(static (Radio radio) => radio.Settings.Volume, source),
				(LambdaKind.OwnPrivateSetter, Overload.TargetProperty) => slider.BindTwoWay(Slider.ValueProperty, static (Radio radio) => radio.OwnVolume, source),
				(LambdaKind.OwnPrivateSetter, Overload.Converters) => slider.BindTwoWay(Slider.ValueProperty, static (Radio radio) => radio.OwnVolume, KeepNumber, KeepNumber, source),
				(LambdaKind.OwnPrivateSetter, _) => slider.BindTwoWay(static (Radio radio) => radio.OwnVolume, source),
				(_, Overload.TargetProperty) => slider.BindTwoWay(Slider.ValueProperty, volumeGetter, source),
				(_, Overload.Converters) => slider.BindTwoWay(Slider.ValueProperty, volumeGetter, KeepNumber, KeepNumber, source),
				_ => slider.BindTwoWay(volumeGetter, source)
			};
		}

		public double GetVolume(LambdaKind lambdaKind) => lambdaKind is LambdaKind.OwnPrivateSetter ? OwnVolume : Settings.Volume;

		static double KeepNumber(double number) => number;
	}

	internal sealed class Quiz : INotifyPropertyChanged
	{
		public event PropertyChangedEventHandler? PropertyChanged;

		public Rules Rules { get; set { field = value; PropertyChanged?.Invoke(this, new(nameof(Rules))); } } = new();
	}

	internal sealed class Rules
	{
		public double? Cap { get; init; }

		public string CapText { get; init; } = "";

		public IReadOnlyList<double> Scores { get; init; } = [];

		public double HighestScore => Scores.Max();
	}

	internal sealed class Player(double score)
	{
		public Result Result { get; } = new() { Score = score };

		public double OwnScore { get; private set; } = score;

		public static Stepper BindOwnScore(Stepper stepper, bool isBoundWithASetter) => isBoundWithASetter
			? stepper.Bind(Stepper.ValueProperty, static (Player player) => player.OwnScore, static (player, score) => player.OwnScore = score)
			: stepper.BindTwoWay(Stepper.ValueProperty, static (Player player) => player.OwnScore);

		public double GetScore(LambdaKind lambdaKind) => lambdaKind is LambdaKind.OwnPrivateSetter ? OwnScore : Result.Score;
	}

	internal sealed class Result
	{
		public double Score { get; set; }
	}

	internal sealed class Filter
	{
		public string? Text { get; set; }
	}

	internal sealed class SearchPage : ContentPage
	{
		public string? Search { get; private set; }

		public Filter Filter { get; } = new();

		public static Entry CreateSearchEntry(Overload overload, LambdaKind lambdaKind)
		{
			var source = Relative.Ancestor<SearchPage>();
			return (lambdaKind, overload) switch
			{
				(LambdaKind.ThroughAnotherObject, Overload.TargetProperty) => new Entry().BindTwoWay(Entry.TextProperty, static (SearchPage page) => page.Filter.Text, source),
				(LambdaKind.ThroughAnotherObject, Overload.Converters) => new Entry().BindTwoWay(Entry.TextProperty, static (SearchPage page) => page.Filter.Text, KeepText, KeepText, source),
				(LambdaKind.ThroughAnotherObject, _) => new Entry().BindTwoWay(static (SearchPage page) => page.Filter.Text, source),
				(LambdaKind.OwnPrivateSetter, Overload.TargetProperty) => new Entry().BindTwoWay(Entry.TextProperty, static (SearchPage page) => page.Search, source),
				(LambdaKind.OwnPrivateSetter, Overload.Converters) => new Entry().BindTwoWay(Entry.TextProperty, static (SearchPage page) => page.Search, KeepText, KeepText, source),
				(LambdaKind.OwnPrivateSetter, _) => new Entry().BindTwoWay(static (SearchPage page) => page.Search, source),
				(_, Overload.TargetProperty) => new Entry().BindTwoWay(Entry.TextProperty, filterGetter, source),
				(_, Overload.Converters) => new Entry().BindTwoWay(Entry.TextProperty, filterGetter, KeepText, KeepText, source),
				_ => new Entry().BindTwoWay(filterGetter, source)
			};
		}

		public string? GetSearch(LambdaKind lambdaKind) => lambdaKind is LambdaKind.OwnPrivateSetter ? Search : Filter.Text;

		static string? KeepText(string? text) => text;
	}
}