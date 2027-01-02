namespace WrongBindingContextProbe;

static class ProbeLog
{
	static readonly Lock fileLock = new();

	public static string OutputFolder { get; } = Environment.GetEnvironmentVariable("PROBE_OUTPUT") ?? Path.Combine(AppContext.BaseDirectory, "results");

	public static void Write(string message)
	{
		var line = FormattableString.Invariant($"{DateTime.UtcNow:HH:mm:ss.fff} {message}");
		Console.WriteLine(line);

		// An unpackaged Windows app has no console, so the file is what the run script prints
		lock (fileLock)
		{
			Directory.CreateDirectory(OutputFolder);
			File.AppendAllText(Path.Combine(OutputFolder, "log.txt"), line + Environment.NewLine);
		}
	}
}
