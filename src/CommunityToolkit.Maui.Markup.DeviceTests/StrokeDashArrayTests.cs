using Microsoft.Maui.Controls.Shapes;

namespace CommunityToolkit.Maui.Markup.DeviceTests;

[Category(TestCategory.StrokeDashArray)]
public class StrokeDashArrayTests : AppTestBase
{
	[Fact]
	public async Task StrokeDashArray_OneLengthOnALine_DrawsEqualDashesAndGaps()
	{
		// Arrange
		var line = new Line { X1 = 0, Y1 = 10, X2 = 200, Y2 = 10, WidthRequest = 200, HeightRequest = 20, Stroke = Colors.Red, StrokeThickness = 5 }
			.StrokeDashArray(4);

		// Act
		var row = await DrawMiddleRowAsync(line);

		// Assert
		Assert.Equal("dash gap dash gap dash gap dash gap dash gap", DescribeDashes(row));
	}

	// Skips the blended pixels at the ends of a dash, and what is left of the line
	static string DescribeDashes(IReadOnlyList<Color> row)
	{
		var parts = new List<string>();
		foreach (var pixel in row)
		{
			var part = NativeViews.IsRed(pixel) ? "dash" : pixel.Alpha < 0.05f ? "gap" : null;
			if (part is not null && (parts.Count is 0 ? part is "dash" : parts[^1] != part))
			{
				parts.Add(part);
			}
		}

		return string.Join(' ', parts);
	}
}
