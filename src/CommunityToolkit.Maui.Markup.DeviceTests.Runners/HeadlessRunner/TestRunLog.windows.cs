// Not from dotnet/maui: dotnet/maui's Windows runner has no such log.
#nullable enable
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.ExceptionServices;
using System.Text;
using System.Threading;
using Microsoft.UI.Dispatching;

namespace DeviceTests.Runners.HeadlessRunner;

// The runner's console output is copied to a file next to the results file and written through at once, so that a crash of the app keeps
// what was logged, and packaged runs get a log at all: package activation starts the app, so nothing reads its standard output. The log
// also records each test as it starts (XHarness writes [STRT] lines when XHARNESS_LOG_TEST_START is true) and every unhandled or thrown
// exception, so that eng/devices/windows.ps1 can report the test that was running when the app died and what was thrown last.
// An exception that nothing handled also ends the app here, so that it fails the run.
static class TestRunLog
{
	static readonly object gate = new();
	static StreamWriter? writer;
	static int isInstalled;

	[ThreadStatic]
	static bool isLoggingAThrow;

	public static void Start(string resultsPath)
	{
		var logPath = Path.ChangeExtension(resultsPath, ".log");

		lock (gate)
		{
			writer?.Dispose();
			writer = new StreamWriter(new FileStream(logPath, FileMode.Create, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete), new UTF8Encoding(false))
			{
				AutoFlush = true
			};
		}

		Environment.SetEnvironmentVariable("XHARNESS_LOG_TEST_START", "true");

		if (Interlocked.Exchange(ref isInstalled, 1) == 0)
		{
			// XHarness writes its log to Console.Out: it does not use the runner's Logger when it writes XML results (EnableXml).
			Console.SetOut(new ConsoleCopy(Console.Out));

			// Neither handler marks the exception handled, and nothing may escape from them.
			AppDomain.CurrentDomain.UnhandledException += (sender, e) => Log("AppDomain.UnhandledException", () => $"{e.ExceptionObject}");
			Microsoft.UI.Xaml.Application.Current.UnhandledException += OnApplicationUnhandledException;

			// A WinRT callback that fails, such as a DispatcherQueue handler, ends the app with a stowed exception (0xC000027B) that neither
			// event above reports, so the exceptions thrown just before the end of the log are what points to the cause.
			AppDomain.CurrentDomain.FirstChanceException += OnFirstChanceException;
		}
	}

	// For an exception in an async void method on the UI thread, WinUI raises this event and then runs on, and the run would pass. Android
	// and iOS end the app.
	static void OnApplicationUnhandledException(object sender, Microsoft.UI.Xaml.UnhandledExceptionEventArgs e)
	{
		// Logged at once, because WinUI itself ends the app right after this event for many other exceptions.
		var description = Log("Application.UnhandledException", () => $"{e.Message} {e.Exception}");

		// A test can handle an exception on purpose, and its handler runs after this one.
		if (DispatcherQueue.GetForCurrentThread()?.TryEnqueue(DispatcherQueuePriority.High, EndAppUnlessHandled) is not true)
		{
			EndAppUnlessHandled();
		}

		void EndAppUnlessHandled()
		{
			if (e.Handled)
			{
				Write($"[HANDLED] Application.UnhandledException{Environment.NewLine}");
				return;
			}

			Environment.FailFast($"Nothing handled an exception: {description}");
		}
	}

	static void OnFirstChanceException(object? sender, FirstChanceExceptionEventArgs e)
	{
		if (isLoggingAThrow)
		{
			return;
		}

		isLoggingAThrow = true;

		try
		{
			var exception = e.Exception;
			// The frames of the exception dispatch itself (CsWinRT's ExceptionHelpers among them) come first.
			var callers = new StackTrace(1, false).GetFrames()
				.Select(static frame => frame.GetMethod())
				.Where(static method => method?.DeclaringType is Type type && type != typeof(TestRunLog) && !IsExceptionDispatch(type))
				.Take(6)
				.Select(static method => $"{method!.DeclaringType!.Name}.{method.Name}");
			var message = exception.Message.Split('\n')[0].Trim();
			Write($"[THROWN] {exception.GetType().FullName} (0x{exception.HResult:X8}): {message} at {string.Join(" < ", callers)}{Environment.NewLine}");
		}
		catch (Exception)
		{
			// Nothing may escape from a first-chance handler.
		}
		finally
		{
			isLoggingAThrow = false;
		}
	}

	static bool IsExceptionDispatch(Type type) =>
		type.Name is "EH" or "InternalCalls" or "ExceptionDispatchInfo" or "ExceptionHelpers" || type.FullName?.StartsWith("System.Runtime.ExceptionServices", StringComparison.Ordinal) is true;

	static string Log(string source, Func<string> describe)
	{
		Write($"[UNHANDLED] {source}{Environment.NewLine}");

		string description;
		try
		{
			description = describe();
		}
		catch (Exception exception)
		{
			description = $"(describing it threw {exception.GetType().Name}: {exception.Message})";
		}

		Write($"[UNHANDLED] {description}{Environment.NewLine}");
		return description;
	}

	// The log is a best effort: a write that fails (a full disk, for example) must fail neither the test run, whose console output goes
	// through here, nor an exception handler.
	static void Write(string? text)
	{
		lock (gate)
		{
			try
			{
				writer?.Write(text);
			}
			catch (Exception exception) when (exception is IOException or ObjectDisposedException)
			{
			}
		}
	}

	sealed class ConsoleCopy : TextWriter
	{
		readonly TextWriter console;

		public ConsoleCopy(TextWriter console) => this.console = console;

		public override Encoding Encoding => console.Encoding;

		public override void Write(char value)
		{
			console.Write(value);
			TestRunLog.Write(value.ToString());
		}

		public override void Write(string? value)
		{
			console.Write(value);
			TestRunLog.Write(value);
		}

		public override void WriteLine(string? value)
		{
			console.WriteLine(value);
			TestRunLog.Write(value + Environment.NewLine);
		}

		public override void Flush() => console.Flush();
	}
}