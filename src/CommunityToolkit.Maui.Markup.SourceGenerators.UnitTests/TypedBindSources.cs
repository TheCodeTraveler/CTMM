namespace CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests;

static class TypedBindSources
{
	// The six representative calls of the design, and a one-property Bind that keeps the run-time path
	public static string SixCalls { get; } = TypedBindHost.Usings +
		"""

		namespace Cases;

		public class Address { public string Street { get; set; } = "x"; }

		public class Person
		{
			public Address? Address { get; set; } = new();

			public string Email { get; set; } = "a";

			public string? Log { get; set; }

			public ICommand Save => new Command<object>(o => Log = $"saved {o}");
		}

		public class BasePage<TViewModel> : ContentPage where TViewModel : class, new()
		{
			protected TViewModel ViewModel { get; } = new();
		}

		public class ProfilePage : BasePage<Person>
		{
			public string Search { get; private set; } = "s";

			public string OwnSetter()
			{
				var entry = new Entry().BindTwoWay(Entry.TextProperty, static (ProfilePage page) => page.Search, source: this);
				entry.Text = "z";
				return Search;
			}

			public string ProtectedViewModel()
			{
				var entry = new Entry().BindTwoWay(Entry.TextProperty, static (ProfilePage page) => page.ViewModel.Email, source: this);
				entry.Text = "z";
				return ViewModel.Email;
			}
		}

		public static class All
		{
			public static string Nested()
			{
				var person = new Person();
				var entry = new Entry { BindingContext = person }.Bind(Entry.TextProperty, static (Person p) => p.Address!.Street);
				var shown = entry.Text;
				entry.Text = "z";
				return $"{shown}>{person.Address!.Street}";
			}

			public static string OwnSetter() => new ProfilePage().OwnSetter();

			public static string ProtectedViewModel() => new ProfilePage().ProtectedViewModel();

			public static string DefaultPropertyConvert() =>
				new Label { BindingContext = new Person() }.Bind(static (Person p) => p.Address!.Street, convert: static (string? street) => $"{street}!").Text;

			public static string Command()
			{
				var person = new Person();
				var button = new Button { BindingContext = person }.BindCommand(static (Person p) => p.Save, parameterGetter: static (Person p) => p.Address!.Street);
				button.Command.Execute(button.CommandParameter);
				return person.Log!;
			}

			public static string Tap()
			{
				var person = new Person();
				var label = new Label { BindingContext = person }.BindTapGesture(static (Person p) => p.Save, parameterGetter: static (Person p) => p.Address!.Street, numberOfTapsRequired: 2);
				var gesture = (TapGestureRecognizer)label.GestureRecognizers[0];
				gesture.Command!.Execute(gesture.CommandParameter);
				return person.Log!;
			}

			public static string OneProperty() => new Label { BindingContext = new Person() }.Bind(Label.TextProperty, static (Person p) => p.Email).Text;
		}
		""";

	// Members and view models that the generated code has to read in other ways
	public static string Statements { get; } = TypedBindHost.Usings +
		"""

		namespace Cases;

		public class Address { public string Street { get; set; } = "x"; }

		public class ProfilePage : ContentPage
		{
			readonly Entry search = new();

			public ProfilePage()
			{
				var street = new Label();
				var title = new Entry();
				var save = new Button();

				street.Bind(Label.TextProperty, static (ProfilePage page) => page.Address.Street, source: this);
				title.Bind(Entry.TextProperty, static (ProfilePage page) => page.Address.Street, static (ProfilePage page, string? text) => page.Address.Street = text ?? "", source: this);
				save.BindCommand(static (ProfilePage page) => page.Save, source: this, parameterGetter: static (ProfilePage page) => page.Address.Street, parameterSource: this);
				search.BindTwoWay(Entry.TextProperty, static (ProfilePage page) => page.Search, source: this);
				Content = new VerticalStackLayout { street, title, save, search };

				var shown = street.Text;
				title.Text = "y";
				save.Command.Execute(save.CommandParameter);
				search.Text = "z";
				Result = $"{shown}>{Address.Street}, {Saved}";
			}

			public Address Address { get; } = new();

			public ICommand Save => new Command<object>(street => Saved = $"saved {street}");

			public string? Saved { get; private set; }

			public string Search { get; private set; } = "s";

			public string Result { get; }
		}

		public static class All
		{
			public static string Others() => new ProfilePage().Result;

			public static string OwnSetter() => new ProfilePage().Search;
		}
		""";

	public static string Shapes { get; } = TypedBindHost.Usings +
		"""

		namespace Cases;

		public struct Point
		{
			public string Name { get; set; }
		}

		public class Details
		{
			public string Name { get; set; } = "name";

			public double Level;

			public string @event { get; set; } = "keyword";

			public string Initial { get; init; } = "initial";

			[Obsolete("Old", DiagnosticId = "APP001")]
			public string Old { get; set; } = "old";
		}

		public class Keeper<TValue> where TValue : class, new()
		{
			private TValue kept = new();

			protected TValue Value => kept;
		}

		public class Holder : Keeper<Details>
		{
			protected string Secret { get; private set; } = "secret";

			private Details Hidden { get; } = new();

			public Details Shown { get; } = new();

			internal Details Internal { get; } = new();

			public object Boxed { get; } = new Details();

			public Point Location { get; private set; } = new() { Name = "point" };

			public Point? Maybe { get; set; } = new Point { Name = "maybe" };

			public (int Count, string Title) Pair { get; set; } = (1, "title");

			public string Run()
			{
				var secret = new Entry().BindTwoWay(Entry.TextProperty, static (Holder h) => h.Secret, source: this);
				var secretShown = secret.Text;
				secret.Text = "2";

				var hidden = new Entry().BindTwoWay(Entry.TextProperty, static (Holder h) => h.Hidden.Name, source: this);
				var hiddenShown = hidden.Text;
				hidden.Text = "2";

				var protectedInGenericBase = new Entry().BindTwoWay(Entry.TextProperty, static (Holder h) => h.Value.Name, source: this);
				var protectedInGenericBaseShown = protectedInGenericBase.Text;
				protectedInGenericBase.Text = "2";

				var keyword = new Entry().BindTwoWay(Entry.TextProperty, static (Holder h) => h.Hidden.@event, source: this);
				var keywordShown = keyword.Text;
				keyword.Text = "2";

				var field = new Entry().BindTwoWay(Entry.TextProperty, static (Holder h) => h.Hidden.Level, source: this);
				var fieldShown = field.Text;
				field.Text = "2";

				var shown = new Entry().BindTwoWay(Entry.TextProperty, static (Holder h) => h.Shown.Name, source: this);
				var shownShown = shown.Text;
				shown.Text = "2";

				var internalOwner = new Entry().BindTwoWay(Entry.TextProperty, static (Holder h) => h.Internal.Name, source: this);
				var internalOwnerShown = internalOwner.Text;
				internalOwner.Text = "2";

				var cast = new Entry().BindTwoWay(Entry.TextProperty, static (Holder h) => ((Details)h.Boxed).Name, source: this);
				var castShown = cast.Text;
				cast.Text = "2";

				var structOwner = new Entry().BindTwoWay(Entry.TextProperty, static (Holder h) => h.Location.Name, source: this);
				var structOwnerShown = structOwner.Text;
				structOwner.Text = "2";

				var nullableValue = new Entry().BindTwoWay(Entry.TextProperty, static (Holder h) => h.Maybe!.Value.Name, source: this);
				var nullableValueShown = nullableValue.Text;
				nullableValue.Text = "2";

				var hasValue = new Entry().BindTwoWay(Entry.TextProperty, static (Holder h) => h.Maybe.HasValue, source: this);
				var hasValueShown = hasValue.Text;
				hasValue.Text = "2";

				var tuple = new Entry().BindTwoWay(Entry.TextProperty, static (Holder h) => h.Pair.Title, source: this);
				var tupleShown = tuple.Text;
				tuple.Text = "2";

				var initOnly = new Entry().BindTwoWay(Entry.TextProperty, static (Holder h) => h.Shown.Initial, source: this);
				var initOnlyShown = initOnly.Text;
				initOnly.Text = "2";

		#pragma warning disable APP001
				var old = new Entry().BindTwoWay(Entry.TextProperty, static (Holder h) => h.Shown.Old, source: this);
				var oldShown = old.Text;
				old.Text = "2";
				var oldValue = Shown.Old;
		#pragma warning restore APP001

				return string.Join(
					"|",
					$"{secretShown}>{Secret}",
					$"{hiddenShown}>{Hidden.Name}",
					$"{protectedInGenericBaseShown}>{Value.Name}",
					$"{keywordShown}>{Hidden.@event}",
					$"{fieldShown}>{Hidden.Level}",
					$"{shownShown}>{Shown.Name}",
					$"{internalOwnerShown}>{Internal.Name}",
					$"{castShown}>{((Details)Boxed).Name}",
					$"{structOwnerShown}>{Location.Name}",
					$"{nullableValueShown}>{Maybe!.Value.Name}",
					$"{hasValueShown}>{Maybe.HasValue}",
					$"{tupleShown}>{Pair.Title}",
					$"{initOnlyShown}>{Shown.Initial}",
					$"{oldShown}>{oldValue}");
			}
		}

		public static class All
		{
			public static string Holder() => new Holder().Run();
		}
		""";
}