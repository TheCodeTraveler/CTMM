#nullable enable
namespace DeviceTests.Shared;

public static class TestCollections
{
	/// <summary>
	/// Use for classes that host views in the window, change app-wide state (the options of a library, the status bar, Application.Current,
	/// Preferences, permissions, files at fixed paths) or depend on focus. The XHarness headless runner already runs every test
	/// sequentially; this protects the visual runner, which runs collections in parallel.
	/// </summary>
	/// <remarks>
	/// xUnit v2 discovers collection definitions only in the test assembly, so the device-test app declares
	/// <c>[CollectionDefinition(TestCollections.DisableParallelization, DisableParallelization = true)]</c>.
	/// </remarks>
	public const string DisableParallelization = nameof(DisableParallelization);
}