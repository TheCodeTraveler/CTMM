namespace CommunityToolkit.Maui.Markup.Sample;

partial class App : Application
{
	readonly AppShell appShell;

	public App(AppShell shell)
	{
		Resources = new AppStyles();
		appShell = shell;
	}

	// FORK ONLY: the Windows picture run starts the probes of ShellProbe.cs
	protected override Window CreateWindow(IActivationState? activationState) =>
		new(Environment.GetEnvironmentVariable("SHELL_PROBE") is string group ? ShellProbe.Create(group) : appShell);
}