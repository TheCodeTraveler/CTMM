using CommunityToolkit.Maui.Markup;

// The trimmer gives no warning for a setter that it removes: the edits of a Release app would just be lost.
// So nothing in this app calls a setter of a view model; only the lambdas of the bindings name its members.
var viewModel = new ProfileViewModel();
var failures = 0;

new Entry { BindingContext = viewModel }.BindTwoWay(Entry.TextProperty, static (ProfileViewModel vm) => vm.Name).Text = "Ada";
Check("property", viewModel.Name, "Ada");

new Switch { BindingContext = viewModel }.BindTwoWay(static (ProfileViewModel vm) => vm.IsActive).IsToggled = true;
Check("default property", viewModel.IsActive, true);

new Entry { BindingContext = viewModel }.BindTwoWay(Entry.TextProperty, static (ProfileViewModel vm) => vm.Address.Street).Text = "Main St";
Check("nested property", viewModel.Address.Street, "Main St");

new Slider { BindingContext = viewModel }.BindTwoWay(Slider.ValueProperty, static (ProfileViewModel vm) => vm.Location.Latitude).Value = 0.75;
Check("property of a struct", viewModel.Location.Latitude, 0.75);

new Entry { BindingContext = viewModel }.BindTwoWay(Entry.TextProperty, static (ProfileViewModel vm) => vm.Age).Text = "42";
Check("number", viewModel.Age, 42);

new Switch { BindingContext = viewModel }.BindTwoWay(Switch.IsToggledProperty, static (ProfileViewModel vm) => vm.Choice.Value).IsToggled = true;
Check("property of a generic type", viewModel.Choice.Value, true);

var nickname = new Entry().BindTwoWay(Entry.TextProperty, static (ProfileViewModel vm) => vm.Nickname, source: Relative.AncestorBindingContext<ProfileViewModel>());
_ = new ContentPage { BindingContext = viewModel, Content = new VerticalStackLayout { nickname } };
nickname.Text = "Countess";
Check("relative source", viewModel.Nickname, "Countess");

var onlyRead = new Entry().Bind(Entry.TextProperty, static (ProfileViewModel vm) => vm.OnlyRead, source: Relative.AncestorBindingContext<ProfileViewModel>());
_ = new ContentPage { BindingContext = viewModel, Content = new VerticalStackLayout { onlyRead } };
onlyRead.Text = "edited";
Check("Bind without a setter only reads through a relative source", viewModel.OnlyRead, "unchanged");

new Entry { BindingContext = viewModel }.BindTwoWay(Entry.TextProperty, static (ProfileViewModel vm) => vm.Id).Text = "edited";
Check("init-only property", viewModel.Id, "id");

new Picker { ItemsSource = new[] { "Single", "Gram" }, BindingContext = viewModel }.BindTwoWay(
	Picker.SelectedIndexProperty,
	static (ProfileViewModel vm) => vm.Unit,
	convert: static unit => (int)unit,
	convertBack: static index => (Unit)index).SelectedIndex = 1;
Check("convert and convertBack", viewModel.Unit, Unit.Gram);

new Entry { BindingContext = viewModel }.BindTwoWay<Entry, ProfileViewModel, string?>(Entry.TextProperty, static vm => vm.Nickname).Text = "nick";
Check("type arguments instead of a typed lambda", viewModel.Nickname, "nick");

System.Linq.Expressions.Expression<Func<ProfileViewModel, string?>> getFromVariable = static vm => vm.FromVariable;
new Entry { BindingContext = viewModel }.BindTwoWay(Entry.TextProperty, getFromVariable).Text = "variable";
Check("lambda in a variable", viewModel.FromVariable, "variable");

new Entry { BindingContext = viewModel }.Bind(Entry.TextProperty, static (ProfileViewModel vm) => vm.OnlyRead).Text = "edited";
Check("Bind without a setter only reads", viewModel.OnlyRead, "unchanged");

System.Linq.Expressions.Expression<Func<ProfileViewModel, string?>> getNestedFromVariable = static vm => vm.Address.City;
new Entry { BindingContext = viewModel }.BindTwoWay(Entry.TextProperty, getNestedFromVariable).Text = "London";
Check("nested property of a lambda in a variable", viewModel.Address.City, "London");

// Only the code that Markup's source generator writes for the calls in the two classes lets these private setters be used.
var search = new SearchViewModel();
search.CreateTextEntry().Text = "coffee";
Check("private setter in its own class", search.Text, "coffee");

search.CreateFilterEntry().Text = "tea";
Check("private setter through another object", search.Filter.Text, "tea");

search.CreatePageEntry().Text = "Drinks";
Check("protected property of a generic base class", search.PageTitle, "Drinks");

return failures;

void Check(string name, object? actual, object? expected)
{
	var hasPassed = Equals(actual, expected);
	failures += hasPassed ? 0 : 1;
	Console.WriteLine($"{(hasPassed ? "PASS" : "FAIL")} {name}: {actual ?? "null"}, expected {expected}");
}

class ProfileViewModel
{
	public string? Name { get; set; }
	public bool IsActive { get; set; }
	public int Age { get; set; }
	public string? Nickname { get; set; }
	public string? FromVariable { get; set; }
	public string OnlyRead { get; set; } = "unchanged";
	public Unit Unit { get; set; }
	public string Id { get; init; } = "id";
	// No binding names it: the CI step looks for its setter, which only an app that wasn't trimmed still has.
	public string? Unbound { get; set; }
	public AddressViewModel Address { get; } = new();
	public ChoiceViewModel<bool> Choice { get; } = new();
	public Coordinate Location { get; set; }
}

enum Unit
{
	Single,
	Gram
}

class SearchViewModel : PagedViewModel<PageViewModel>
{
	public string? Text { get; private set; }
	public FilterViewModel Filter { get; } = new();
	public string? PageTitle => Page.Title;

	public Entry CreateTextEntry() => new Entry { BindingContext = this }.BindTwoWay(Entry.TextProperty, static (SearchViewModel vm) => vm.Text);

	public Entry CreateFilterEntry() => FilterViewModel.CreateEntry(this);

	public Entry CreatePageEntry() => new Entry { BindingContext = this }.BindTwoWay(Entry.TextProperty, static (SearchViewModel vm) => vm.Page.Title);
}

class PagedViewModel<TPage> where TPage : class, new()
{
	protected TPage Page { get; } = new();
}

class PageViewModel
{
	public string? Title { get; set; }
}

class FilterViewModel
{
	public string? Text { get; private set; }

	public static Entry CreateEntry(SearchViewModel search) => new Entry { BindingContext = search }.BindTwoWay(Entry.TextProperty, static (SearchViewModel vm) => vm.Filter.Text);
}

class AddressViewModel
{
	public string? Street { get; set; }
	public string? City { get; set; }
}

class ChoiceViewModel<T>
{
	public T? Value { get; set; }
}

struct Coordinate
{
	public double Latitude { get; set; }
}