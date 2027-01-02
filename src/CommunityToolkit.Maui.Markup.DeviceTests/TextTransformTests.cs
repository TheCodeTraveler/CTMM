using System.Globalization;

namespace CommunityToolkit.Maui.Markup.DeviceTests;

[Category(TestCategory.TextTransform)]
[Collection(TestCollections.DisableParallelization)]
public class TextTransformTests : AppTestBase
{
	[Fact]
	public async Task MauiBehavior_UppercaseOnATwoWayBoundEntry_StillChangesTheViewModelWithoutTyping()
	{
		// Arrange
		var viewModel = new AddressViewModel();
		var entry = CreateUppercaseEntry(viewModel);

		await ShowAsync(entry, async () =>
		{
			// Act
			viewModel.City = "istanbul";

			// Assert
			await WaitUntilAsync(() => NativeViews.GetText(entry) is "ISTANBUL", () => $"The native text should be ISTANBUL, but it is '{NativeViews.GetText(entry)}'.");
			await WaitUntilAsync(() => viewModel.City is "ISTANBUL", () => PinnedMauiBehavior.DescribeChange(
				$"an Entry with TextTransform.Uppercase no longer changes the view model's text (it is still '{viewModel.City}')",
				"Markup's warning about it is no longer true.",
				"the first <para> in the remarks of Uppercase and Lowercase (InputViewExtensions.cs), and the sentence that starts with 'In .NET MAUI 11' in the Description of InputView.TextTransform (MarkupSetters.cs)"),
				seconds: 10);
		});
	}

	// Windows raises no TextChanged for a text that the native control already has when it is shown
	[Fact]
	public async Task MauiBehavior_UppercaseOnAnEntryShownWithAValue_StillChangesTheViewModelExceptOnWindows()
	{
		// Arrange
		var viewModel = new AddressViewModel { City = "istanbul" };
		var cities = new List<string>();
		viewModel.PropertyChanged += (_, _) => cities.Add(viewModel.City);
		var entry = CreateUppercaseEntry(viewModel);

		await ShowAsync(entry, async () =>
		{
			await WaitUntilAsync(() => NativeViews.GetText(entry) is "ISTANBUL", () => $"The native text should be ISTANBUL, but it is '{NativeViews.GetText(entry)}'.");

			// Act
			// Once the second value is back, a change of the first one can't just be late
			viewModel.City = "ankara";
			await WaitUntilAsync(() => viewModel.City is "ANKARA", () => $"The view model never got ANKARA. It got: {string.Join(", ", cities)}.", seconds: 10);

			// Assert
			var didTheFirstValueChange = cities.Contains("ISTANBUL", StringComparer.Ordinal);
			if (OperatingSystem.IsWindows())
			{
				Assert.False(didTheFirstValueChange, PinnedMauiBehavior.DescribeChange(
					"Windows now changes the view model's text like the other platforms, also when the Entry is shown with a value",
					"The exception for Windows is no longer needed.",
					"it from this test, from the test's name and from its row in PinnedMauiBehavior.md",
					lastStep: "Keep the test for all platforms."));
			}
			else
			{
				Assert.True(didTheFirstValueChange, PinnedMauiBehavior.DescribeChange(
					$"an Entry that is shown with a value no longer changes the view model's text (it got: {string.Join(", ", cities)})",
					"Every platform now does what Windows does.",
					"this difference from Markup's docs pages, if they name it"));
			}
		});
	}

	[Fact]
	public async Task MauiBehavior_UppercaseOnAnEntryInTurkish_StillWritesIWithoutADot()
	{
		// Arrange
		var turkish = CultureInfo.GetCultureInfo("tr-TR");
		var viewModel = new AddressViewModel();
		var entry = CreateUppercaseEntry(viewModel);

		await ShowAsync(entry, async () =>
		{
			// Act
			var culture = CultureInfo.CurrentCulture;
			string dotNetCasing;
			try
			{
				CultureInfo.CurrentCulture = turkish;
				dotNetCasing = "i".ToUpper(CultureInfo.CurrentCulture);
				viewModel.City = "izmir";
			}
			finally
			{
				CultureInfo.CurrentCulture = culture;
			}

			// Assert
			// Without Turkish casing in .NET itself, the next check can't fail. Android has none yet: https://github.com/dotnet/runtime/issues/106560
			Assert.True(OperatingSystem.IsAndroid() || dotNetCasing is "İ", $"The test needs Turkish casing, but .NET turned 'i' into '{dotNetCasing}'.");

			Assert.True(NativeViews.GetText(entry) is "IZMIR", PinnedMauiBehavior.DescribeChange(
				$"the casing of TextTransform now follows the app's language (the native text is '{NativeViews.GetText(entry)}')",
				"Markup's remark about a Turkish i is no longer true.",
				"every 'casing ignores the app's language' sentence (six *Extensions.cs files and the Description of InputView.TextTransform in MarkupSetters.cs)"));
		});
	}

	static Entry CreateUppercaseEntry(AddressViewModel viewModel) =>
		new Entry { BindingContext = viewModel, WidthRequest = 200 }
			.Uppercase()
			.BindTwoWay(Entry.TextProperty, static (AddressViewModel vm) => vm.City);
}
