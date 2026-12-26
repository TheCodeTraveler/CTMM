var log = Environment.GetEnvironmentVariable("VS_PROOF_LOG") ?? Path.Combine(Path.GetTempPath(), "vs-proof.log");
var last = "";
for (var i = 0; i < 1200; i++)
{
	if (Bare.GetText() is var now && now != last)
	{
		File.AppendAllText(log, $"@@ CONTROL {last = now}\n");
	}

	await Task.Delay(250);
}
