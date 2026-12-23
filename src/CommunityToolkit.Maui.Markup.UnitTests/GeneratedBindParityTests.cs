#pragma warning disable MCTM010 // These tests run the bindings that the analyzer reports, to prove what they do at run time
using System.ComponentModel;
using System.Globalization;
using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

// Each bind is made with a lambda in the call, which Markup's source generator intercepts, with the same getter in a variable,
// which keeps the run-time path, and where .NET MAUI has an equivalent with SetBinding. All have to behave the same.
class GeneratedBindParityTests : BaseMarkupTestFixture
{
	const string wrongBindingContextStep = "wrong BindingContext";

	// MAUI holds a parent weakly, so the tests keep the views around a bound control alive
	readonly List<View> parents = [];
	readonly List<Page> pages = [];

	static readonly Expression<Func<Screen, string>> nameGetter = static screen => screen.Person.Name;
	static readonly Expression<Func<Screen, int>> ageGetter = static screen => screen.Person.Age;
	static readonly Expression<Func<Screen, double>> latitudeGetter = static screen => screen.Person.Place.Latitude;
	static readonly Expression<Func<Screen, double>> optionalLatitudeGetter = static screen => screen.Person.Optional!.Value.Latitude;
	static readonly Expression<Func<Screen, string>> tupleGetter = static screen => screen.Person.Pair.Item1;
	static readonly Expression<Func<Screen, string>> fieldGetter = static screen => screen.Person.Note;
	static readonly Expression<Func<Screen, string>> internalSetterGetter = static screen => screen.Person.Code;
	static readonly Expression<Func<Screen, string>> initOnlyGetter = static screen => screen.Person.Fixed;
	static readonly Expression<Func<Screen, string>> lockedGetter = static screen => screen.Person.Locked;
	static readonly Expression<Func<Screen, string>> noSetterGetter = static screen => screen.Person.Computed;
	static readonly Expression<Func<Screen, string>> castGetter = static screen => (string)screen.Person.Anything;
	static readonly Expression<Func<Screen, string>> suppressedGetter = static screen => screen.Person.Nickname!;
	static readonly Expression<Func<Screen, string?>> nicknameGetter = static screen => screen.Person.Nickname;
	static readonly Expression<Func<Screen, ICommand>> commandGetter = static screen => screen.Person.Save;

	[Test]
	public void TheLambdasInThisFixtureAreIntercepted()
	{
		// Act
		var interceptors = typeof(GeneratedBindParityTests).Assembly.GetTypes()
			.Single(static type => type.Name.EndsWith("__TypedBinds", StringComparison.Ordinal) && type.Name.Contains(nameof(GeneratedBindParityTests), StringComparison.Ordinal))
			.GetMethods().Where(static method => method.IsStatic);

		// Assert
		Assert.That(interceptors.Count(), Is.EqualTo(23));
	}

	[Test]
	public void ReadThroughAnotherObject()
	{
		// Act & Assert
		AssertParity(
			static () => new Entry(), ReadText, TypeText,
			static (entry, _) => entry.Bind(Entry.TextProperty, static (Screen screen) => screen.Person.Name),
			static (entry, _) => entry.Bind(Entry.TextProperty, nameGetter),
			static (entry, _) => entry.SetBinding(Entry.TextProperty, static (Screen screen) => screen.Person.Name));
	}

	[Test]
	public void ExplicitSetter()
	{
		// Act & Assert
		AssertParity(
			static () => new Entry(), ReadText, TypeText,
			static (entry, _) => entry.Bind(Entry.TextProperty, static (Screen screen) => screen.Person.Name, static (screen, name) => screen.Person?.Name = $"set {name}"),
			static (entry, _) => entry.Bind(Entry.TextProperty, nameGetter, static (screen, name) => screen.Person?.Name = $"set {name}"));
	}

	[Test]
	public void NamedAndReorderedArguments()
	{
		// Act & Assert
		AssertParity(
			static () => new Entry(), ReadText, TypeText,
			static (entry, screen) => entry.Bind(source: screen, getter: static (Screen screen) => screen.Person.Name, targetProperty: Entry.TextProperty),
			static (entry, screen) => entry.Bind(source: screen, getter: nameGetter, targetProperty: Entry.TextProperty));
	}

	[Test]
	public void ExplicitTypeArguments()
	{
		// Act & Assert
		AssertParity(
			static () => new Entry(), ReadText, TypeText,
			static (entry, _) => entry.Bind<Entry, Screen, string>(Entry.TextProperty, static screen => screen.Person.Name),
			static (entry, _) => entry.Bind<Entry, Screen, string>(Entry.TextProperty, nameGetter));
	}

	[Test]
	public void SourceObject()
	{
		// Act & Assert
		AssertParity(
			static () => new Entry(), ReadText, TypeText,
			static (entry, screen) => entry.Bind(Entry.TextProperty, static (Screen screen) => screen.Person.Name, source: screen),
			static (entry, screen) => entry.Bind(Entry.TextProperty, nameGetter, source: screen),
			static (entry, screen) => entry.SetBinding(Entry.TextProperty, static (Screen screen) => screen.Person.Name, source: screen));
	}

	[Test]
	public void DefaultProperty()
	{
		// Act & Assert
		AssertParity(
			static () => new Entry(), ReadText, TypeText,
			static (entry, _) => entry.Bind(static (Screen screen) => screen.Person.Name),
			static (entry, _) => entry.Bind(nameGetter));
	}

	[Test]
	public void StructOwner()
	{
		// Act & Assert
		AssertParity(
			static () => new Slider { Maximum = 100 }, ReadValue, MoveSlider,
			static (slider, _) => slider.Bind(Slider.ValueProperty, static (Screen screen) => screen.Person.Place.Latitude),
			static (slider, _) => slider.Bind(Slider.ValueProperty, latitudeGetter),
			static (slider, _) => slider.SetBinding(Slider.ValueProperty, static (Screen screen) => screen.Person.Place.Latitude));
	}

	[Test]
	public void NullableStructValue()
	{
		// Act & Assert
		AssertParity(
			static () => new Slider { Maximum = 100 }, ReadValue, MoveSlider,
			static (slider, _) => slider.Bind(Slider.ValueProperty, static (Screen screen) => screen.Person.Optional!.Value.Latitude),
			static (slider, _) => slider.Bind(Slider.ValueProperty, optionalLatitudeGetter));
	}

	[Test]
	public void TupleElement()
	{
		// Act & Assert
		AssertParity(
			static () => new Entry(), ReadText, TypeText,
			static (entry, _) => entry.Bind(Entry.TextProperty, static (Screen screen) => screen.Person.Pair.Item1),
			static (entry, _) => entry.Bind(Entry.TextProperty, tupleGetter));
	}

	[Test]
	public void Field()
	{
		// Act & Assert
		AssertParity(
			static () => new Entry(), ReadText, TypeText,
			static (entry, _) => entry.Bind(Entry.TextProperty, static (Screen screen) => screen.Person.Note),
			static (entry, _) => entry.Bind(Entry.TextProperty, fieldGetter));
	}

	[Test]
	public void InternalSetter()
	{
		// Act & Assert
		AssertParity(
			static () => new Entry(), ReadText, TypeText,
			static (entry, _) => entry.Bind(Entry.TextProperty, static (Screen screen) => screen.Person.Code),
			static (entry, _) => entry.Bind(Entry.TextProperty, internalSetterGetter),
			static (entry, _) => entry.SetBinding(Entry.TextProperty, static (Screen screen) => screen.Person.Code));
	}

	[Test]
	public void InitOnlySetter()
	{
		// Act & Assert
		AssertParity(
			static () => new Entry(), ReadText, TypeText,
			static (entry, _) => entry.Bind(Entry.TextProperty, static (Screen screen) => screen.Person.Fixed),
			static (entry, _) => entry.Bind(Entry.TextProperty, initOnlyGetter));
	}

	[Test]
	public void PrivateSetterOfAnotherClass()
	{
		// Act & Assert
		AssertParity(
			static () => new Entry(), ReadText, TypeText,
			static (entry, _) => entry.Bind(Entry.TextProperty, static (Screen screen) => screen.Person.Locked),
			static (entry, _) => entry.Bind(Entry.TextProperty, lockedGetter));
	}

	[TestCase(BindingMode.TwoWay)]
	[TestCase(BindingMode.OneWayToSource)]
	public void NoSetter(BindingMode mode)
	{
		// Act & Assert
		AssertParity(
			static () => new Entry(), ReadText, TypeText,
			(entry, _) => entry.Bind(Entry.TextProperty, static (Screen screen) => screen.Person.Computed, mode: mode),
			(entry, _) => entry.Bind(Entry.TextProperty, noSetterGetter, mode: mode));
	}

	[Test]
	public void Cast()
	{
		// Act & Assert
		AssertParity(
			static () => new Entry(), ReadText, TypeText,
			static (entry, _) => entry.Bind(Entry.TextProperty, static (Screen screen) => (string)screen.Person.Anything),
			static (entry, _) => entry.Bind(Entry.TextProperty, castGetter));
	}

	[Test]
	public void NullForgivingOperator()
	{
		// Act & Assert
		AssertParity(
			static () => new Entry(), ReadText, TypeText,
			static (entry, _) => entry.Bind(Entry.TextProperty, static (Screen screen) => screen.Person.Nickname!),
			static (entry, _) => entry.Bind(Entry.TextProperty, suppressedGetter));
	}

	[Test]
	public void ConverterWithoutConvertBack()
	{
		// Act & Assert
		AssertParity(
			static () => new Entry(), ReadText, TypeText,
			static (entry, _) => entry.Bind(Entry.TextProperty, static (Screen screen) => screen.Person.Age, convert: static (int age) => $"{age} years", mode: BindingMode.TwoWay),
			static (entry, _) => entry.Bind(Entry.TextProperty, ageGetter, convert: static (int age) => $"{age} years", mode: BindingMode.TwoWay));
	}

	[Test]
	public void ConverterWithConvertBack()
	{
		// Act & Assert
		AssertParity(
			static () => new Entry(), ReadText, TypeNumber,
			static (entry, _) => entry.Bind(Entry.TextProperty, static (Screen screen) => screen.Person.Age, convert: static (int age) => age.ToString(CultureInfo.InvariantCulture), convertBack: ParseNumber),
			static (entry, _) => entry.Bind(Entry.TextProperty, ageGetter, convert: static (int age) => age.ToString(CultureInfo.InvariantCulture), convertBack: ParseNumber));
	}

	[Test]
	public void ValueConverter()
	{
		// Act & Assert
		AssertParity(
			static () => new Entry(), ReadText, TypeText,
			static (entry, _) => entry.Bind<Entry, Screen, int, string>(Entry.TextProperty, static (Screen screen) => screen.Person.Age, converter: new ToStringConverter()),
			static (entry, _) => entry.Bind<Entry, Screen, int, string>(Entry.TextProperty, ageGetter, converter: new ToStringConverter()));
	}

	[Test]
	public void ConverterParameter()
	{
		// Act & Assert
		AssertParity(
			static () => new Entry(), ReadText, TypeText,
			static (entry, _) => entry.Bind(Entry.TextProperty, static (Screen screen) => screen.Person.Age, convert: static (int age, string? unit) => $"{age} {unit}", converterParameter: "years"),
			static (entry, _) => entry.Bind(Entry.TextProperty, ageGetter, convert: static (int age, string? unit) => $"{age} {unit}", converterParameter: "years"));
	}

	[Test]
	public void FallbackAndTargetNullValues()
	{
		// Act & Assert
		AssertParity(
			static () => new Label(), static label => label.Text, static _ => { },
			static (label, _) => label.Bind(Label.TextProperty, static (Screen screen) => screen.Person.Nickname, convert: static (string? name) => name, targetNullValue: "no nickname", fallbackValue: "nobody"),
			static (label, _) => label.Bind(Label.TextProperty, nicknameGetter, convert: static (string? name) => name, targetNullValue: "no nickname", fallbackValue: "nobody"));
	}

	[TestCase("tr-TR")]
	[TestCase("az-Latn-AZ")]
	[TestCase("de-DE")]
	public void CultureSpecificTextAndNumbers(string cultureName)
	{
		// Arrange
		var (culture, uiCulture) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
		CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = new CultureInfo(cultureName);

		try
		{
			// Act & Assert
			AssertParity(
				static () => new Entry(), ReadText, TypeText,
				static (entry, _) => entry.Bind(Entry.TextProperty, static (Screen screen) => screen.Person.Place.Latitude, stringFormat: "İ ı i I {0:N2}"),
				static (entry, _) => entry.Bind(Entry.TextProperty, latitudeGetter, stringFormat: "İ ı i I {0:N2}"));
		}
		finally
		{
			(CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = (culture, uiCulture);
		}
	}

	[Test]
	public void CommandAndParameter()
	{
		// Act & Assert
		AssertParity(
			static () => new Button(), ReadCommand, static _ => { },
			static (button, _) => button.BindCommand(static (Screen screen) => screen.Person.Save, parameterGetter: static (Screen screen) => screen.Person.Name),
			static (button, _) => button.BindCommand(commandGetter, parameterGetter: nameGetter));
	}

	[Test]
	public void TapGesture()
	{
		// Act & Assert
		AssertParity(
			static () => new Label(), ReadGesture<TapGestureRecognizer>(static tap => (tap.Command, tap.CommandParameter)), static _ => { },
			static (label, _) => label.BindTapGesture(static (Screen screen) => screen.Person.Save, parameterGetter: static (Screen screen) => screen.Person.Name),
			static (label, _) => label.BindTapGesture(commandGetter, parameterGetter: nameGetter));
	}

	[Test]
	public void SwipeGesture()
	{
		// Act & Assert
		AssertParity(
			static () => new Label(), ReadGesture<SwipeGestureRecognizer>(static swipe => (swipe.Command, swipe.CommandParameter)), static _ => { },
			static (label, _) => label.BindSwipeGesture(static (Screen screen) => screen.Person.Save, parameterGetter: static (Screen screen) => screen.Person.Name),
			static (label, _) => label.BindSwipeGesture(commandGetter, parameterGetter: nameGetter));
	}

	[Test]
	public void SelfSource()
	{
		// Act & Assert
		AssertParity(
			static () => new Entry { AutomationId = "id" }, ReadText, TypeText,
			static (entry, _) => entry.Bind(Entry.TextProperty, static (Entry entry) => entry.AutomationId.Length, source: Relative.Self),
			static (entry, _) =>
			{
				Expression<Func<Entry, int>> getter = static entry => entry.AutomationId.Length;
				entry.Bind(Entry.TextProperty, getter, source: Relative.Self);
			});
	}

	[Test]
	public void AncestorBindingContextSource()
	{
		// Act & Assert
		AssertParity(
			static () => new Entry(), ReadText, TypeText,
			(entry, screen) => InAPage(entry, screen).Bind(Entry.TextProperty, static (Screen screen) => screen.Person.Name, source: Relative.AncestorBindingContext<Screen>()),
			(entry, screen) => InAPage(entry, screen).Bind(Entry.TextProperty, nameGetter, source: Relative.AncestorBindingContext<Screen>()));
	}

	[Test]
	public void AncestorSource()
	{
		// Act & Assert
		AssertParity(
			static () => new Entry(), ReadText, TypeText,
			(entry, screen) => InAPage(entry, screen).Bind(Entry.TextProperty, static (ScreenPage page) => page.Screen.Person.Name, source: Relative.Ancestor<ScreenPage>()),
			(entry, screen) =>
			{
				Expression<Func<ScreenPage, string>> getter = static page => page.Screen.Person.Name;
				InAPage(entry, screen).Bind(Entry.TextProperty, getter, source: Relative.Ancestor<ScreenPage>());
			});
	}

	[Test]
	public void TemplatedParentSource()
	{
		// Act & Assert
		AssertParity(
			static () => new Entry(), ReadText, TypeText,
			(entry, screen) => InATemplate(entry, screen).Bind(Entry.TextProperty, static (ScreenView view) => view.Screen.Person.Name, source: Relative.TemplatedParent),
			(entry, screen) =>
			{
				Expression<Func<ScreenView, string>> getter = static view => view.Screen.Person.Name;
				InATemplate(entry, screen).Bind(Entry.TextProperty, getter, source: Relative.TemplatedParent);
			});
	}

	[Test]
	public void ProtectedMemberOfAGenericBaseClass()
	{
		// Arrange
		var generatedPage = new DerivedPage();
		var runTimePage = new DerivedPage();
		var generated = generatedPage.BindWithALambda();
		var runTime = runTimePage.BindWithAVariable();

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(generated.Text, Is.EqualTo("first"));
			Assert.That(runTime.Text, Is.EqualTo("first"));
		}

		// Act
		generatedPage.Name = "renamed";
		runTimePage.Name = "renamed";

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(generated.Text, Is.EqualTo("renamed"));
			Assert.That(runTime.Text, Is.EqualTo("renamed"));
		}

		// Act
		generated.Text = "typed";
		runTime.Text = "typed";

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(generatedPage.Name, Is.EqualTo("typed"));
			Assert.That(runTimePage.Name, Is.EqualTo("typed"));
		}
	}

	delegate void BindAction<in TControl>(TControl control, Screen screen);

	static void AssertParity<TControl>(
		Func<TControl> createControl,
		Func<TControl, object?> read,
		Action<TControl> edit,
		BindAction<TControl> bindWithALambda,
		BindAction<TControl> bindWithAVariable,
		BindAction<TControl>? setBinding = null) where TControl : View
	{
		var generated = Record(createControl, read, edit, bindWithALambda);
		var runTime = Record(createControl, read, edit, bindWithAVariable);

		using (Assert.EnterMultipleScope())
		{
			Assert.That(generated, Is.EqualTo(runTime));

			if (setBinding is not null)
			{
				// From a BindingContext of the wrong type on, they differ by design: a typed bind throws where SetBinding shows nothing
				Assert.That(generated.TakeWhile(IsBeforeTheWrongBindingContext), Is.EqualTo(Record(createControl, read, edit, setBinding).TakeWhile(IsBeforeTheWrongBindingContext)), "Differs from SetBinding");
			}
		}
	}

	static bool IsBeforeTheWrongBindingContext(string step) => !step.StartsWith(wrongBindingContextStep, StringComparison.Ordinal);

	// Every change that a binding can see, with what the control shows and what the view model holds after it
	static List<string> Record<TControl>(Func<TControl> createControl, Func<TControl, object?> read, Action<TControl> edit, BindAction<TControl> bind) where TControl : View
	{
		var screen = new Screen();
		var control = createControl();
		var log = new List<string>();

		Run("bind", () =>
		{
			bind(control, screen);
			control.BindingContext ??= screen;
		});
		Run("model changes", () => screen.Person!.Change("changed", 2));
		Run("edit", () => edit(control));
		Run("new owner", () => screen.Person = new Person("other", 3));
		Run("edit", () => edit(control));
		Run("no owner", () => screen.Person = null!);
		Run("edit", () => edit(control));
		Run("owner again", () => screen.Person = new Person("back", 4));
		Run(wrongBindingContextStep, () => control.BindingContext = new object());
		Run("edit", () => edit(control));
		Run("BindingContext again", () => control.BindingContext = screen);

		return log;

		void Run(string step, Action action)
		{
			try
			{
				action();
				log.Add(FormattableString.Invariant($"{step}: {read(control)} / {screen.Person}"));
			}
			catch (Exception exception)
			{
				log.Add($"{step}: {exception.GetType().Name}");
			}
		}
	}

	static object? ReadText(Entry entry) => entry.Text;

	static object? ReadValue(Slider slider) => slider.Value;

	static object? ReadCommand(Button button) => (button.Command is not null, button.CommandParameter);

	static Func<Label, object?> ReadGesture<TRecognizer>(Func<TRecognizer, (ICommand?, object?)> read) where TRecognizer : GestureRecognizer => label =>
	{
		var (command, parameter) = read(label.GestureRecognizers.OfType<TRecognizer>().Single());

		return (command is not null, parameter);
	};

	static void TypeText(Entry entry) => entry.Text = "typed";

	static void TypeNumber(Entry entry) => entry.Text = "42";

	static void MoveSlider(Slider slider) => slider.Value = 42;

	static int ParseNumber(string? text) => int.TryParse(text, CultureInfo.InvariantCulture, out var number) ? number : 0;

	Entry InAPage(Entry entry, Screen screen)
	{
		pages.Add(new ScreenPage(screen) { Content = entry, BindingContext = screen });

		return entry;
	}

	Entry InATemplate(Entry entry, Screen screen)
	{
		var view = new ScreenView(screen) { ControlTemplate = new ControlTemplate(() => new Grid { entry }) };
		parents.Add(view);
		pages.Add(new ContentPage { Content = view });

		return entry;
	}

	sealed class ToStringConverter : IValueConverter
	{
		public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => System.Convert.ToString(value, CultureInfo.InvariantCulture);

		public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => ParseNumber((string?)value);
	}

	// Not private, so that the generated code can name them
	internal sealed class ScreenPage(Screen screen) : ContentPage
	{
		public Screen Screen { get; } = screen;
	}

	internal sealed class ScreenView(Screen screen) : ContentView
	{
		public Screen Screen { get; } = screen;
	}

	internal abstract class BasePage<TViewModel> : ContentPage where TViewModel : class, new()
	{
		protected TViewModel ViewModel { get; } = new();
	}

	internal sealed class DerivedPage : BasePage<Screen>
	{
		public string Name
		{
			get => ViewModel.Person.Name;
			set => ViewModel.Person.Name = value;
		}

		public Entry BindWithALambda() => new Entry().Bind(Entry.TextProperty, static (DerivedPage page) => page.ViewModel.Person.Name, source: this);

		public Entry BindWithAVariable()
		{
			Expression<Func<DerivedPage, string>> getter = static page => page.ViewModel.Person.Name;

			return new Entry().Bind(Entry.TextProperty, getter, source: this);
		}
	}

	internal abstract class Notifier : INotifyPropertyChanged
	{
		public event PropertyChangedEventHandler? PropertyChanged;

		protected void Set<T>(ref T field, T value, [CallerMemberName] string name = "")
		{
			field = value;
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
		}
	}

	internal sealed class Screen : Notifier
	{
		Person person = new("first", 1);

		public Person Person
		{
			get => person;
			set => Set(ref person, value);
		}
	}

	internal sealed class Person : Notifier
	{
		string name, code, nickname;
		int age;
		Place place;
		Place? optional;
		(string, int) pair;

		public Person(string name, int age)
		{
			this.name = code = nickname = Note = Fixed = name;
			this.age = age;
			place = new Place { Latitude = age };
			optional = place;
			pair = (name, age);
			Anything = name;
		}

		public string Note;

		public string Name
		{
			get => name;
			set => Set(ref name, value);
		}

		public string Code
		{
			get => code;
			internal set => Set(ref code, value);
		}

		public string? Nickname
		{
			get => nickname;
			set => Set(ref nickname!, value);
		}

		public int Age
		{
			get => age;
			set => Set(ref age, value);
		}

		public Place Place
		{
			get => place;
			set => Set(ref place, value);
		}

		public Place? Optional
		{
			get => optional;
			set => Set(ref optional, value);
		}

		public (string, int) Pair
		{
			get => pair;
			set => Set(ref pair, value);
		}

		public object Anything { get; set; }

		public string Fixed { get; init; }

		public string Locked { get; private set; } = "locked";

		public string Computed => $"computed {Name}";

		public ICommand Save { get; } = new Command(static () => { });

		public void Change(string newName, int newAge)
		{
			Name = Code = Nickname = newName;
			Age = newAge;
			Place = new Place { Latitude = newAge };
			Optional = Place;
			Pair = (newName, newAge);
		}

		public override string ToString() => FormattableString.Invariant($"{Name},{Code},{Nickname},{Note},{Age},{Place.Latitude},{Optional?.Latitude},{Pair.Item1},{Anything},{Fixed},{Locked}");
	}

	internal struct Place
	{
		public double Latitude { get; set; }
	}
}