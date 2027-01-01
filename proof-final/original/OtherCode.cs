using System.ComponentModel;
using CommunityToolkit.Maui.Markup;

namespace HotReloadProof;

// Bound inputs, and views that the code that opens the page fills
[RebuildOnHotReload]
public sealed partial class OrderPage : ContentPage
{
	readonly Picker size;
	readonly Slider amount;
	readonly Switch isGift;
	readonly Entry note;
	readonly Label status;
	readonly VerticalStackLayout details;

	public OrderPage(OrderViewModel viewModel)
	{
		BindingContext = viewModel;
		Content = new VerticalStackLayout
		{
			Children =
			{
				new Label().Text("order version 1"),
				new Picker().BindTo(Picker.ItemsSourceProperty, "Sizes").BindTo(Picker.SelectedItemProperty, "Size").Assign(out size),
				new Slider().BindTo(Slider.MaximumProperty, "MaximumAmount").BindTo(Slider.ValueProperty, "Amount").Assign(out amount),
				new Switch().BindTo(Switch.IsToggledProperty, "IsGift").Assign(out isGift),
				new Entry().BindTo(Entry.TextProperty, "Note").Assign(out note),
				new CollectionView { SelectionMode = SelectionMode.Single, HeightRequest = 120 }.BindTo(CollectionView.ItemsSourceProperty, "Sizes").BindTo(CollectionView.SelectedItemProperty, "Size"),
				new Label().Text("status version 1").Assign(out status),
				new VerticalStackLayout().Assign(out details),
			}
		};
	}

	public void Fill()
	{
		status.Text = "sent";
		details.Children.Add(new Label().Text("detail"));
	}

	public string Describe() => $"<{((Label)((VerticalStackLayout)Content).Children[0]).Text} {size.SelectedItem} {amount.Value} {isGift.IsToggled} {note.Text} [{status.Text}] details={details.Count} writes=[{((OrderViewModel)BindingContext).TakeWrites()}]>";
}

// Builds its UI and subscribes in OnHandlerChanging, as RxMAUI does
[RebuildOnHotReload]
public sealed partial class HandlerPage : ContentPage
{
	Label value = new();

	public static event Action<string>? ValueChanged;

	protected override void OnHandlerChanging(HandlerChangingEventArgs args)
	{
		base.OnHandlerChanging(args);

		if (args.OldHandler is not null)
		{
			ValueChanged -= ShowValue;
		}

		if (args.NewHandler is not null)
		{
			Build();
			ValueChanged += ShowValue;
		}
	}

	void Build() => Content = new VerticalStackLayout
	{
		Children =
		{
			new Label().Text("handler version 1"),
			new Label().Assign(out value),
		}
	};

	void ShowValue(string text) => value.Text = text;

	public string Describe()
	{
		ValueChanged?.Invoke("changed");
		return $"<{((Label)((VerticalStackLayout)Content).Children[0]).Text} [{value.Text}] handlers={ValueChanged?.GetInvocationList().Length ?? 0}>";
	}
}

// Adds a handler that nothing removes, as the splash screen of GitTrends does, and fills its layout in OnSizeAllocated
[RebuildOnHotReload]
public sealed partial class SplashPage : ContentPage
{
	readonly Label logo;
	readonly Grid table;
	Size lastSize;

	public static int OpenedPages { get; private set; }

	public static event Action? LoadingFinished;

	public SplashPage()
	{
		Content = new VerticalStackLayout
		{
			Children =
			{
				new Label().Text("splash version 1"),
				new Label { Opacity = 0 }.Assign(out logo),
				new Grid().Assign(out table),
			}
		};
	}

	public static void FinishLoading() => LoadingFinished?.Invoke();

	protected override void OnAppearing()
	{
		base.OnAppearing();
		LoadingFinished += static () => OpenedPages++;
		logo.Opacity = 1;
	}

	protected override void OnSizeAllocated(double width, double height)
	{
		base.OnSizeAllocated(width, height);

		var size = new Size(width, height);
		if (size != lastSize && width > 0)
		{
			lastSize = size;
			table.Children.Add(new Label().Text("cell"));
		}
	}

	public string Describe() => $"<{((Label)((VerticalStackLayout)Content).Children[0]).Text} logo={logo.Opacity} filled={table.Count > 0} opened={OpenedPages}>";
}

static class BindingExtensions
{
	// With SetBinding, a Picker without its list writes null. Markup's Bind never does that
	public static TView BindTo<TView>(this TView view, BindableProperty property, string path) where TView : BindableObject
	{
		view.SetBinding(property, path);
		return view;
	}
}

public sealed class OrderViewModel : INotifyPropertyChanged
{
	readonly List<string> writes = [];
	string? size = "M";
	double amount = 40;
	bool isGift = true;
	string? note = "note";

	public event PropertyChangedEventHandler? PropertyChanged;

	public IReadOnlyList<string> Sizes { get; } = new[] { "S", "M", "L" };

	public double MaximumAmount { get; } = 100;

	public string? Size
	{
		get => size;
		set => Write(nameof(Size), size = value);
	}

	public double Amount
	{
		get => amount;
		set => Write(nameof(Amount), amount = value);
	}

	public bool IsGift
	{
		get => isGift;
		set => Write(nameof(IsGift), isGift = value);
	}

	public string? Note
	{
		get => note;
		set => Write(nameof(Note), note = value);
	}

	public string TakeWrites()
	{
		var text = string.Join(",", writes);
		writes.Clear();
		return text;
	}

	void Write(string name, object? value)
	{
		writes.Add(FormattableString.Invariant($"{name}={value ?? "null"}"));
		PropertyChanged?.Invoke(this, new(name));
	}
}
