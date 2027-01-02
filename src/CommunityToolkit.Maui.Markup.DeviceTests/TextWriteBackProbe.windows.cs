using System.Diagnostics;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace CommunityToolkit.Maui.Markup.DeviceTests;

[Category(TestCategory.TextTransform)]
[Collection(TestCollections.DisableParallelization)]
public class TextWriteBackProbe : AppTestBase
{
	[Theory]
	[InlineData("Entry", true)]
	[InlineData("Entry", false)]
	[InlineData("Editor", true)]
	[InlineData("Editor", false)]
	[InlineData("SearchBar", true)]
	[InlineData("SearchBar", false)]
	public async Task Measure(string control, bool isSetBeforeShown)
	{
		var clock = Stopwatch.StartNew();
		var log = new List<string>();
		void Log(string text) => log.Add(FormattableString.Invariant($"{clock.ElapsedMilliseconds}ms {text}"));

		var viewModel = new AddressViewModel { City = isSetBeforeShown ? "istanbul" : string.Empty };
		viewModel.PropertyChanged += (_, _) => Log($"ViewModel={viewModel.City}");
		InputView view = control switch { "Entry" => new Entry(), "Editor" => new Editor(), _ => new SearchBar() };
		view.BindingContext = viewModel;
		view.WidthRequest = 200;
		view.HeightRequest = 60;
		view.Uppercase().BindTwoWay(InputView.TextProperty, static (AddressViewModel vm) => vm.City);
		view.HandlerChanged += (_, _) =>
		{
			switch (view.Handler?.PlatformView)
			{
				case TextBox textBox:
					textBox.TextChanged += (_, _) => Log($"native TextChanged text={textBox.Text}");
					textBox.Loaded += (_, _) => Log($"native Loaded text={textBox.Text}");
					break;
				case AutoSuggestBox suggestBox:
					suggestBox.TextChanged += (_, e) => Log($"native TextChanged text={suggestBox.Text} reason={e.Reason}");
					suggestBox.Loaded += (_, _) => Log($"native Loaded text={suggestBox.Text}");
					break;
			}
		};

		await ShowAsync(view, async () =>
		{
			Log("shown");
			await Task.Delay(3000);
			Log($"after 3 s: ViewModel={viewModel.City} Text={view.Text} native={GetNativeText(view)}");
			viewModel.City = isSetBeforeShown ? "ankara" : "istanbul";
			await Task.Delay(3000);
			Log($"after a new value and 3 s: ViewModel={viewModel.City} Text={view.Text} native={GetNativeText(view)}");
		});

		Assert.Fail($"PROBE {control} setBeforeShown={isSetBeforeShown}: {string.Join(" | ", log)}");
	}

	static string? GetNativeText(InputView view) => view.Handler?.PlatformView switch
	{
		TextBox textBox => textBox.Text,
		AutoSuggestBox suggestBox => suggestBox.Text,
		_ => null
	};
}
