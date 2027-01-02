namespace CommunityToolkit.Maui.Markup.DeviceTests;

// Keep this class: a test with two categories, or with none, runs in the wrong filtered runs and nothing else says so.
[Category(TestCategory.Categories)]
public class TestCategoryTests
{
	[Fact]
	public void EveryTest_HasOneFeatureCategory()
	{
		// Act
		var violations = typeof(TestCategory).GetCategoryRuleViolations(typeof(TestCategoryTests).Assembly, TestCategory.RequiresUserInteraction);

		// Assert
		Assert.True(violations.Count is 0, string.Join(Environment.NewLine, violations));
	}
}