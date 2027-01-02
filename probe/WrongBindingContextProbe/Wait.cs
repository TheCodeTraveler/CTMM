using System.Diagnostics;

namespace WrongBindingContextProbe;

static class Wait
{
	static readonly TimeSpan pollInterval = TimeSpan.FromMilliseconds(100);

	public static async Task<bool> TryUntil(Func<bool> isMet, TimeSpan timeout)
	{
		var stopwatch = Stopwatch.StartNew();
		while (!isMet())
		{
			if (stopwatch.Elapsed > timeout)
			{
				return false;
			}

			await Task.Delay(pollInterval);
		}

		return true;
	}

	// .NET MAUI and the platform list can still change a view's BindingContext after it appears
	public static async Task UntilUnchanged(Func<string> takeSnapshot)
	{
		var previous = takeSnapshot();
		var unchangedPolls = 0;

		var isSettled = await TryUntil(() =>
		{
			var current = takeSnapshot();
			unchangedPolls = string.Equals(previous, current, StringComparison.Ordinal) ? unchangedPolls + 1 : 0;
			previous = current;
			return unchangedPolls >= 10;
		}, TimeSpan.FromSeconds(20));

		if (!isSettled)
		{
			ExceptionRecorder.CurrentScenario?.Note("The views kept changing for 20 seconds");
		}
	}
}
