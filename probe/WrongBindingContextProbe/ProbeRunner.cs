using System.Reflection;
using System.Text.Json;

namespace WrongBindingContextProbe;

static class ProbeRunner
{
	const string notFinished = "The scenario did not finish";

	// Ends the process, and writes "done" first so that the run script can tell a finished run from a dead app
	public static async Task Run(Window window)
	{
		var isPassed = false;
		try
		{
			isPassed = await RunScenarios(window);
		}
		catch (Exception e)
		{
			ProbeLog.Write($"PROBE FAILED {e}");
		}

		File.WriteAllText(Path.Combine(ProbeLog.OutputFolder, "done"), isPassed ? "passed" : "failed");
		Environment.Exit(0);
	}

	static async Task<bool> RunScenarios(Window window)
	{
		// The run script names the scenarios that are left when the app died in one
		var selectedNames = (Environment.GetEnvironmentVariable("PROBE_SCENARIOS") ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries);
		var scenarios = Scenarios.All.Where(scenario => selectedNames.Length is 0 || selectedNames.Contains(scenario.Name, StringComparer.Ordinal)).ToList();
		var results = scenarios.Select(static scenario => new ScenarioResult(scenario.Name) { ExpectsMarkupException = scenario.ExpectsMarkupException }).ToList();
		results.ForEach(static result => result.Failures.Add(notFinished));

		ProbeLog.Write($"START handler={MauiProgram.CollectionViewHandlerName} maui={typeof(Label).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion} os={Environment.OSVersion}");
		WriteVerdict(results);

		foreach (var (scenario, result) in scenarios.Zip(results))
		{
			ProbeLog.Write($"{scenario.Name} START");
			File.AppendAllText(Path.Combine(ProbeLog.OutputFolder, "attempted.txt"), scenario.Name + Environment.NewLine);
			ExceptionRecorder.CurrentScenario = result;

			try
			{
				await scenario.Run(window, result);
				await TakePicture(scenario.Name);

				// Taking the page down is still part of the scenario, so an exception from it counts here
				window.Page = new ContentPage();
				await Wait.UntilUnchanged(() => FormattableString.Invariant($"{result.MarkupExceptions.Count} {result.BindingContextSequences.Values.Sum(static sequence => sequence.Count)}"));
			}
			catch (Exception e)
			{
				result.Fail($"The scenario threw: {e}");
			}

			result.Failures.Remove(notFinished);
			result.Evaluate();
			ProbeLog.Write($"{scenario.Name} {(result.Passed ? "PASSED" : "FAILED")}");
			WriteVerdict(results);
		}

		ExceptionRecorder.CurrentScenario = null;
		return results.Count > 0 && results.All(static result => result.Passed) && ExceptionRecorder.OutsideAnyScenario.Count is 0;
	}

	static async Task TakePicture(string name)
	{
		try
		{
			var screenshot = await Screenshot.Default.CaptureAsync().WaitAsync(TimeSpan.FromSeconds(15));
			await using var source = await screenshot.OpenReadAsync();
			await using var picture = File.Create(Path.Combine(ProbeLog.OutputFolder, $"{name}.png"));
			await source.CopyToAsync(picture);
		}
		catch (Exception e)
		{
			ProbeLog.Write($"{name} no picture: {e.Message}");
		}
	}

	// Written after every scenario, so that a dead app still leaves what it saw
	static void WriteVerdict(IReadOnlyList<ScenarioResult> results)
	{
		using var file = File.Create(Path.Combine(ProbeLog.OutputFolder, "verdict.json"));
		using var json = new Utf8JsonWriter(file, new JsonWriterOptions { Indented = true });

		json.WriteStartObject();
		json.WriteString("collectionViewHandlerRequested", MauiProgram.CollectionViewHandlerName);

		json.WriteStartArray("scenarios");
		foreach (var result in results)
		{
			json.WriteStartObject();
			json.WriteString("name", result.Name);
			json.WriteBoolean("passed", result.Passed);
			json.WriteString("collectionViewHandler", result.CollectionViewHandler);
			WriteExceptions(json, "markupExceptions", result.MarkupExceptions);

			json.WriteStartObject("bindingContextSequences");
			foreach (var (viewName, sequence) in result.BindingContextSequences)
			{
				WriteStrings(json, viewName, sequence);
			}

			json.WriteEndObject();

			WriteStrings(json, "expectedTexts", result.ExpectedTexts);
			WriteStrings(json, "actualTexts", result.ActualTexts);
			WriteStrings(json, "nativeTexts", result.NativeTexts);
			WriteStrings(json, "notes", result.Notes);
			WriteStrings(json, "failures", result.Failures);
			json.WriteEndObject();
		}

		json.WriteEndArray();
		WriteExceptions(json, "markupExceptionsOutsideAnyScenario", ExceptionRecorder.OutsideAnyScenario);
		json.WriteEndObject();
	}

	static void WriteExceptions(Utf8JsonWriter json, string name, IReadOnlyList<MarkupException> exceptions)
	{
		json.WriteStartArray(name);
		foreach (var exception in exceptions)
		{
			json.WriteStartObject();
			json.WriteString("message", exception.Message);
			json.WriteString("stackTrace", exception.StackTrace);
			json.WriteEndObject();
		}

		json.WriteEndArray();
	}

	static void WriteStrings(Utf8JsonWriter json, string name, IReadOnlyList<string> values)
	{
		json.WriteStartArray(name);
		foreach (var value in values)
		{
			json.WriteStringValue(value);
		}

		json.WriteEndArray();
	}
}
