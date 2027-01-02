namespace CommunityToolkit.Maui.Markup.DeviceTests;

[Category(TestCategory.Gradients)]
[Collection(TestCollections.DisableParallelization)]
public class GradientsTests : AppTestBase
{
	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public async Task Gradients_OneColorAsALabelBackground_FillsTheLabelWithTheColor(bool isRadial)
	{
		// Arrange
		var label = new Label
		{
			WidthRequest = 100,
			HeightRequest = 40,
			Background = isRadial ? Gradients.Radial(Colors.Red) : Gradients.Horizontal(Colors.Red)
		};

		// Act
		var row = await DrawMiddleRowAsync(label);

		// Assert
		var otherColors = row.Skip(row.Count / 10).Take(row.Count * 8 / 10).Where(static pixel => !NativeViews.IsRed(pixel)).Select(static pixel => pixel.ToArgbHex(true)).Distinct().ToList();
		Assert.True(row.Count >= 100 && otherColors.Count is 0, $"Expected a red row of 100 pixels or more, but it has {row.Count} pixels and these other colors: {string.Join(", ", otherColors)}.");
	}
}
