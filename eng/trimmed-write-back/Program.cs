using CommunityToolkit.Maui.Markup;

// The trimmer gives no warning for a setter that it removes: the edits of a Release app would just be lost.
// So nothing in this app calls a setter of the view model; only the getters of the bindings name its members.
var viewModel = new ProfileViewModel();
var failures = 0;

new Entry { BindingContext = viewModel }.Bind(Entry.TextProperty, static (ProfileViewModel vm) => vm.Name).Text = "Ada";
Check("property", viewModel.Name, "Ada");

new Switch { BindingContext = viewModel }.Bind(static (ProfileViewModel vm) => vm.IsActive).IsToggled = true;
Check("default property", viewModel.IsActive, true);

new Entry { BindingContext = viewModel }.Bind(Entry.TextProperty, static (ProfileViewModel vm) => vm.Address.Street).Text = "Main St";
Check("nested property", viewModel.Address.Street, "Main St");

new Slider { BindingContext = viewModel }.Bind(Slider.ValueProperty, static (ProfileViewModel vm) => vm.Location.Latitude).Value = 0.75;
Check("property of a struct", viewModel.Location.Latitude, 0.75);

new Entry { BindingContext = viewModel }.Bind(Entry.TextProperty, static (ProfileViewModel vm) => vm.Age).Text = "42";
Check("number", viewModel.Age, 42);

new Switch { BindingContext = viewModel }.Bind(Switch.IsToggledProperty, static (ProfileViewModel vm) => vm.Choice.Value).IsToggled = true;
Check("property of a generic type", viewModel.Choice.Value, true);

var nickname = new Entry().Bind(Entry.TextProperty, static (ProfileViewModel vm) => vm.Nickname, source: Relative.AncestorBindingContext<ProfileViewModel>());
_ = new ContentPage { BindingContext = viewModel, Content = new VerticalStackLayout { nickname } };
nickname.Text = "Countess";
Check("relative source", viewModel.Nickname, "Countess");

new Entry { BindingContext = viewModel }.Bind(Entry.TextProperty, static (ProfileViewModel vm) => vm.Id).Text = "edited";
Check("init-only property", viewModel.Id, "id");

// Only the code that Markup's source generator writes for the calls in these two methods lets these private setters be used.
var searchPage = new SearchViewModel();
searchPage.CreateEntry().Text = "coffee";
Check("private setter in its own class", searchPage.Search, "coffee");

searchPage.CreateNestedEntry().Text = "tea";
Check("private setter through another object", searchPage.Filter.Text, "tea");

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
	public string Id { get; init; } = "id";
	// No binding names it: the CI step looks for its setter, which only an app that wasn't trimmed still has.
	public string? Unbound { get; set; }
	public AddressViewModel Address { get; } = new();
	public ChoiceViewModel<bool> Choice { get; } = new();
	public Coordinate Location { get; set; }
}

class SearchViewModel
{
	public string? Search { get; private set; }
	public FilterViewModel Filter { get; } = new();

	public Entry CreateEntry() => new Entry { BindingContext = this }.Bind(Entry.TextProperty, static (SearchViewModel vm) => vm.Search);

	public Entry CreateNestedEntry() => FilterViewModel.CreateEntry(this);
}

class FilterViewModel
{
	public string? Text { get; private set; }

	public static Entry CreateEntry(SearchViewModel owner) => new Entry { BindingContext = owner }.Bind(Entry.TextProperty, static (SearchViewModel vm) => vm.Filter.Text);
}

class AddressViewModel
{
	public string? Street { get; set; }
}

class ChoiceViewModel<T>
{
	public T? Value { get; set; }
}

struct Coordinate
{
	public double Latitude { get; set; }
}