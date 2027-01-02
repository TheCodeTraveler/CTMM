using System.Diagnostics;

namespace CommunityToolkit.Maui.Markup.DeviceTests;

public abstract class AppTestBase : HandlerTestBase
{
	protected override MauiAppBuilder ConfigureBuilder(MauiAppBuilder mauiAppBuilder) =>
		MauiProgram.ConfigureApp(base.ConfigureBuilder(mauiAppBuilder));

	protected Task ShowAsync(View view, Func<Task> checkView) =>
		LimitAsync(
			AttachAndRun(view, _ => checkView()),
			$"{view.GetType().Name} wasn't shown, checked and removed from the window");

	protected async Task<IReadOnlyList<Color>> DrawMiddleRowAsync(View view)
	{
		var handler = (IPlatformViewHandler)await CreateHandlerAsync(view);

		return await LimitAsync(
			InvokeOnMainThreadAsync(() => NativeViews.DrawMiddleRowAsync(handler)),
			$"{view.GetType().Name} wasn't drawn");
	}

	protected static async Task WaitUntilAsync(Func<bool> isMet, Func<string> describeFailure, int seconds = 30)
	{
		if (!await AssertHelpers.Wait(isMet, timeout: seconds * 1000))
		{
			Assert.Fail($"{describeFailure()} Waited {seconds} seconds.");
		}
	}

	static Task LimitAsync(Task task, string failure) => LimitAsync(ReturnTrueAsync(task), failure);

	// AttachAndRun waits without a limit for the native view, and a test that hangs takes the whole run down
	static async Task<T> LimitAsync<T>(Task<T> task, string failure)
	{
		var limit = TimeSpan.FromSeconds(90);

		try
		{
			return await task.WaitAsync(Debugger.IsAttached ? Timeout.InfiniteTimeSpan : limit);
		}
		catch (TimeoutException) when (!task.IsCompleted)
		{
			throw new TimeoutException($"{failure} within {limit.TotalSeconds} seconds.");
		}
	}

	static async Task<bool> ReturnTrueAsync(Task task)
	{
		await task;
		return true;
	}
}