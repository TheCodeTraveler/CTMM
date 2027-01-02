namespace WrongBindingContextProbe;

static class ControlScenario
{
	// Without an exception here, "no exception" in the other scenarios would prove nothing
	public static async Task Run(Window window, ScenarioResult result)
	{
		var label = result.Track(new Label(), "label").Bind(Label.TextProperty, static (HeaderInfo header) => header.Title);
		window.Page = new ContentPage { Content = label };

		if (!await Wait.TryUntil(() => NativeViews.IsShown(label), TimeSpan.FromSeconds(30)))
		{
			result.Fail("The page never showed the label");
		}

		try
		{
			label.BindingContext = new PageViewModel();
			result.Fail("Markup did not throw");
		}
		catch (InvalidOperationException e) when (ExceptionRecorder.IsMarkupException(e))
		{
			result.Note($"Markup threw, as expected: {e.Message}");
		}

		if (result.MarkupExceptions.Count is 0)
		{
			result.Fail("The recorder did not see Markup's exception");
		}
	}
}
