namespace CommunityToolkit.Maui.Markup.DeviceTests;

// Examples to copy. Delete them when you have your own tests.
[Category(TestCategory.Example)]
[Collection(TestCollections.DisableParallelization)]
public partial class ExampleTests : AppTestBase
{
	[Fact]
	public async Task LabelInTheWindow_ShowsItsText()
	{
		// Arrange
		var label = new Label { Text = "Hello" };
		string? platformText = null;

		// Act
		await AttachAndRun(label, async _ =>
		{
			await label.OnLoadedAsync();
			platformText = GetPlatformText(label);
		});

		// Assert
		Assert.Equal("Hello", platformText);
	}

	[Theory]
	[InlineData("")]
	[InlineData("One")]
	public async Task ChangedText_ReachesThePlatformView(string text)
	{
		// Arrange
		var label = new Label { Text = "Before" };
		await CreateHandlerAsync(label);

		// Act
		var platformText = await InvokeOnMainThreadAsync(() =>
		{
			label.Text = text;
			return GetPlatformText(label);
		});

		// Assert
		Assert.Equal(text, platformText ?? string.Empty);
	}
}