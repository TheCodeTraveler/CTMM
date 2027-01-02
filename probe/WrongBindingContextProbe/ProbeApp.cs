namespace WrongBindingContextProbe;

// partial, because CsWinRT1028 is an error for a class that implements an interface WinRT knows
sealed partial class ProbeApp : Application
{
	protected override Window CreateWindow(IActivationState? activationState)
	{
		var page = new ContentPage();
		var window = new Window(page) { Width = 900, Height = 700 };
		var hasStarted = false;

		page.Loaded += async (_, _) =>
		{
			if (!hasStarted)
			{
				hasStarted = true;
				await ProbeRunner.Run(window);
			}
		};

		return window;
	}
}
