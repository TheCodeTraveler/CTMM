namespace CommunityToolkit.Maui.Markup.DeviceTests;

// Each test class has one of these: [Category(TestCategory.Gradients)]. Name them after features, so that a run can test one feature.
public static class TestCategory
{
	public const string BindingContextTypeCheck = nameof(BindingContextTypeCheck);

	public const string Gradients = nameof(Gradients);

	public const string StrokeDashArray = nameof(StrokeDashArray);

	public const string TextTransform = nameof(TextTransform);

	// TestCategoryTests, which checks the categories of all tests.
	public const string Categories = nameof(Categories);

	// Only for tests that need a person. The scripts and CI never run them.
	public const string RequiresUserInteraction = nameof(RequiresUserInteraction);
}