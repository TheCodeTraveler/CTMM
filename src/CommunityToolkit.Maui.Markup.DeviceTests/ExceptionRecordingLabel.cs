namespace CommunityToolkit.Maui.Markup.DeviceTests;

// Markup throws from BindingContextChanged. A native list raises that event while it creates its views, where nothing catches the exception,
// so it would end the app and the whole run
sealed partial class ExceptionRecordingLabel(List<Exception> exceptions, List<string> bindingContexts) : Label
{
	protected override void OnBindingContextChanged()
	{
		bindingContexts.Add(BindingContext is string text ? $"\"{text}\"" : BindingContext?.GetType().Name ?? "null");

		try
		{
			base.OnBindingContextChanged();
		}
		catch (Exception exception)
		{
			exceptions.Add(exception);
		}
	}
}