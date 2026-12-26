using System.Diagnostics;
using System.Reflection;
using System.Reflection.Metadata;
using CommunityToolkit.Maui.Markup;
using VsProof;

[assembly: MetadataUpdateHandler(typeof(Handler))]

var log = Environment.GetEnvironmentVariable("VS_PROOF_LOG") ?? Path.Combine(Path.GetTempPath(), "vs-proof.log");
Write($"START {Environment.Version} IsSupported={MetadataUpdater.IsSupported} Debugger={Debugger.IsAttached}");
var last = "";
for (var i = 0; i < 2400; i++)
{
	var now = $"updates={Handler.Updates} {Handler.Page.Describe()} {Handler.BuildPage.Describe()} [{Plain.GetText()}]";
	if (now != last)
	{
		Write(last = now);
	}

	await Task.Delay(250);
}

void Write(string text) => File.AppendAllText(log, $"@@ {text}\n");

static class Handler
{
	public static readonly SearchPage Page = new("news");
	public static readonly BuildPage BuildPage = new();

	public static int Updates { get; private set; }

	// Markup's own handler needs a running Application, so this one calls the same method
	public static void UpdateApplication(Type[]? types)
	{
		var rebuild = typeof(IRebuildOnHotReload).GetMethod("__RebuildContent", BindingFlags.Instance | BindingFlags.NonPublic) ?? throw new MissingMethodException();
		rebuild.Invoke(Page, null);
		rebuild.Invoke(BuildPage, null);
		Updates++;
	}
}
