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
			await WaitUntilAsync(() => entry.Text is "ISTANBUL", () => PinnedMauiBehavior.DescribeChange(
				"TextTransform no longer changes Entry.Text",
				"the 'can change the text itself' remarks (InputViewExtensions.cs, MarkupSetters.cs)"),
				seconds: 10);
			Assert.Equal("ISTANBUL", viewModel.City);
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
			var (culture, uiCulture) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
			string dotNetCasing;
			try
			{
				(CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = (turkish, turkish);
				dotNetCasing = "i".ToUpper(CultureInfo.CurrentCulture);
				viewModel.City = "izmir";
			}
			finally
			{
				(CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = (culture, uiCulture);
			}

			// Assert
			// Without Turkish casing in .NET itself, the last check can't fail. Android has none yet: https://github.com/dotnet/runtime/issues/106560
			Assert.True(OperatingSystem.IsAndroid() || dotNetCasing is "İ", $"The test needs Turkish casing, but .NET turned 'i' into '{dotNetCasing}'.");

			await WaitUntilAsync(() => NativeViews.GetText(entry) is "IZMIR" or "İZMİR", () => $"The native text should be IZMIR, but it is '{NativeViews.GetText(entry)}'.");
			Assert.True(NativeViews.GetText(entry) is "IZMIR", PinnedMauiBehavior.DescribeChange(
				"TextTransform follows the app's language",
				"the 'casing ignores the app's language' remarks (six *Extensions.cs files and MarkupSetters.cs)"));
		});
	}

	static Entry CreateUppercaseEntry(AddressViewModel viewModel) =>
		new Entry { BindingContext = viewModel, WidthRequest = 200 }
			.Uppercase()
			.BindTwoWay(Entry.TextProperty, static (AddressViewModel vm) => vm.City);
}