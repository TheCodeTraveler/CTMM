using System.Runtime.ExceptionServices;

namespace WrongBindingContextProbe;

static class ExceptionRecorder
{
	const string markupMessage = "has a typed binding for a BindingContext of type";

	static readonly HashSet<Exception> recorded = new(ReferenceEqualityComparer.Instance);

	public static ScenarioResult? CurrentScenario { get; set; }

	public static List<MarkupException> OutsideAnyScenario { get; } = [];

	public static bool IsMarkupException(Exception exception) =>
		exception is InvalidOperationException && exception.Message.Contains(markupMessage, StringComparison.Ordinal);

	public static void Start()
	{
		// First chance, because .NET MAUI or WinUI may swallow the exception
		AppDomain.CurrentDomain.FirstChanceException += OnFirstChanceException;
		AppDomain.CurrentDomain.UnhandledException += static (_, e) => ProbeLog.Write($"UNHANDLED AppDomain during {CurrentScenario?.Name}: {e.ExceptionObject}");
		TaskScheduler.UnobservedTaskException += static (_, e) => ProbeLog.Write($"UNHANDLED TaskScheduler during {CurrentScenario?.Name}: {e.Exception}");
	}

	static void OnFirstChanceException(object? sender, FirstChanceExceptionEventArgs e)
	{
		if (!IsMarkupException(e.Exception))
		{
			return;
		}

		lock (recorded)
		{
			if (!recorded.Add(e.Exception))
			{
				return;
			}

			// At first chance the exception's own stack trace only reaches the throwing method
			var exception = new MarkupException(e.Exception.Message, Environment.StackTrace);
			(CurrentScenario?.MarkupExceptions ?? OutsideAnyScenario).Add(exception);
			ProbeLog.Write($"MARKUP EXCEPTION during {CurrentScenario?.Name ?? "no scenario"}: {exception.Message}{Environment.NewLine}{exception.StackTrace}");
		}
	}
}
