using Microsoft.Maui.Controls.Shapes;

namespace CommunityToolkit.Maui.Markup.DeviceTests;

[Category(TestCategory.StrokeDashArray)]
public class StrokeDashArrayTests : AppTestBase
{
	// Android throws for one length, and skips the last of an odd number
	[Theory]
	[InlineData(new double[] { 4 }, 5, 5)]
	[InlineData(new double[] { 4, 2, 1 }, 9, 8)]
	public async Task StrokeDashArray_OddNumberOfLengthsOnALine_DrawsEveryDashAndGap(double[] lengths, int dashes, int gaps)
	{
		// Arrange
		var line = new Line { X1 = 0, Y1 = 10, X2 = 200, Y2 = 10, WidthRequest = 200, HeightRequest = 20, Stroke = Colors.Red, StrokeThickness = 5 }
			.StrokeDashArray(lengths);

		// Act
		var row = await DrawMiddleRowAsync(line);

		// Assert
		var parts = GetDashesAndGaps(row);
		Assert.True(parts.Count(static part => part is "dash") == dashes && parts.Count(static part => part is "gap") == gaps,
			$"Expected {dashes} dashes and {gaps} gaps, but the line has: {string.Join(' ', parts)}.");
	}

	// Skips the blended pixels at the ends of a dash, and what is left of the line
	static List<string> GetDashesAndGaps(IReadOnlyList<Color> row)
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

		return parts;
	}
}