using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using EnvDTE;
using EnvDTE80;

static class Program
{
	static readonly string root = Environment.CurrentDirectory;
	static readonly string encLogs = Path.Combine(root, "enc-logs");
	static string app = "";
	static readonly string proofLog = Path.Combine(Path.GetTempPath(), "hot-reload-proof.log");
	static readonly string consoleLog = Path.Combine(root, "vs-proof.log");
	static readonly string[] appNames = ["VsProof", "Template", "HotReloadProof"];
	static readonly List<string> results = [];
	static string log = consoleLog;
	static readonly string output = Path.Combine(root, "vs-output.txt");
	static readonly Dictionary<string, int> printedLengths = [];
	static DTE2 dte = null!;
	static int missing;

	[STAThread]
	static int Main(string[] args)
	{
		File.Delete(consoleLog);
		Environment.SetEnvironmentVariable("VS_PROOF_LOG", consoleLog);
		Environment.SetEnvironmentVariable("Microsoft_CodeAnalysis_EditAndContinue_LogDir", encLogs);
		MessageFilter.Register();

		if (Environment.GetEnvironmentVariable("VS_PROOF_ONLY") is not "dlls")
		{
			RunIn(args[0], "1. template app", consoleLog, () => EditTemplate("Template.slnx", "template"));
			RunIn(args[0], "2. proof app, Markup and its generator as projects", proofLog, () => EditProofApp("Projects.slnx", "app"));
		}

		RunIn(args[0], "3. proof app, Markup and its generator as DLLs", proofLog, () => EditProofApp("Dlls.slnx", "app-dll"));

		Print("=== RESULTS");
		foreach (var result in results)
		{
			Print(result);
		}

		return missing;
	}

	// A new Visual Studio for each app, so that one that hangs doesn't stop the others
	static void RunIn(string version, string name, string appLog, Action edit)
	{
		Print($"=== {name}");
		log = appLog;
		File.Delete(log);
		printedLengths.Clear();
		var missingBefore = missing;
		var known = System.Diagnostics.Process.GetProcessesByName("devenv").Select(static process => process.Id).ToHashSet();
		try
		{
			dte = (DTE2)Activator.CreateInstance(Type.GetTypeFromProgID($"VisualStudio.DTE.{version}.0", throwOnError: true)!)!;
			Retry("show", () => { dte.MainWindow.Visible = true; dte.UserControl = true; dte.MainWindow.WindowState = vsWindowState.vsWindowStateMaximize; });
			edit();
		}
		catch (Exception e)
		{
			missing++;
			Print($"DRIVER FAILED: {e}");
			Shot($"driver-failed-{missing}");
		}

		Try("diagnostics", () => PrintDiagnostics(onlyNew: false));
		Print(File.Exists(log) ? ReadShared(log) : "no log from the app");
		results.Add($"{(missing == missingBefore ? "PASS" : $"FAIL ({missing - missingBefore})")} {name}");
		foreach (var process in System.Diagnostics.Process.GetProcesses().Where(process => (process.ProcessName is "devenv" && !known.Contains(process.Id)) || appNames.Contains(process.ProcessName)))
		{
			Try("end process", () => process.Kill(entireProcessTree: true));
		}

		Pause(5);
	}

	static void EditTemplate(string solution, string folder)
	{
		Start(solution, folder, $@"{folder}\Template.csproj", "[template version 1]");
		Edit("Bare.cs", "template version 1", "template version 2", save: false);
		Expect("[template version 2]", 30);
		Edit("Bare.cs", "template version 2", "template version 3", save: true);
		Expect("[template version 3]", 30);
	}

	static void EditProofApp(string solution, string folder)
	{
		Start(solution, folder, $@"{folder}\HotReloadProof.csproj", "@@ START");
		Shot($"{folder}-started");
		Edit("Texts.cs", "helper version 1", "helper version 2", save: false);
		Expect("[helper version 2]", 30);

		Edit("RootPage.cs", "root version 1", "root version 2", save: false);
		Expect("readonlyFieldsOnScreen=True [root version 2 news]", 30);
		Shot($"{folder}-after-edit-2");

		Edit("Views.cs", "card version 1", "card version 2", save: true);
		Expect("[card version 2]", 30);

		Edit("Views.cs", "cell version 1", "cell version 2", save: true);
		Expect("[cell version 2]", 30);

		Edit("RootPage.cs", "root version 2", "root version 3", save: true);
		Expect("readonlyFieldsOnScreen=True [root version 3 news]", 30);
		Shot($"{folder}-after-edit-5");

		Edit("ClosedPages.cs", "early version 1", "early version 2", save: false);
		Expect("EARLY PAGE APPEARS readonlyFieldOnScreen=True [early version 2]", 30);
		Expect("DONE 6", 30);

		Edit("Views.cs", "cell version 2", "cell version 3", save: false);
		Expect("x cell version 3]", 30);
		Expect("DONE 7", 30);

		Edit("FilledPages.cs", "name} version 1", "name} version 2", save: false);
		Expect("PAGES AFTER EDIT 8 <cover version 2 appeared=2 disappeared=1 filled>", 30);
		Expect("DONE 8", 30);

		Edit("FilledPages.cs", "name} version 2", "name} version 3", save: false);
		Expect("PAGES AFTER EDIT 9 <selected tab version 3 appeared=2 disappeared=1 filled> <other tab version 3 appeared=0 disappeared=0 empty>", 30);
		Expect("DONE 9", 30);

		Edit("FilledPages.cs", "name} version 3", "name} version 4", save: false);
		Expect("PAGES AFTER EDIT 10 <only appearing version 4 appeared=2 disappeared=0 filled> <only disappearing version 4 appeared=1 disappeared=1 filled>", 30);
		Expect("DONE 10", 30);

		Edit("Texts.cs", [("CreatePage() => new()", "CreatePage() => new NewPage()"), ("static class Loader", newPage + "static class Loader")], save: false);
		Expect("NEW PAGE AFTER EDIT 11 NewPage [new version 1]", 30);

		Edit("Texts.cs", "new version 1", "new version 2", save: true);
		Expect("NEW PAGE AFTER EDIT 12 NewPage [new version 2]", 30);

		Edit("Texts.cs", "return new Label", "Loader.Load(); return new Label", save: false);
		Expect("NEW PAGE AFTER EDIT 13 NewPage [new version 2] [helper version 2] loads=0", 30);

		Edit("Texts.cs", "helper version 2", "helper version 3", save: false);
		Expect("NEW PAGE AFTER EDIT 14 NewPage [new version 2] [helper version 3] loads=0", 30);

		Edit("Texts.cs", [("Loader.Load(); return", "return"), ("new version 2", "new version 3")], save: true);
		Expect("NEW PAGE AFTER EDIT 15 NewPage [new version 3] [helper version 3] loads=0", 30);
		Shot($"{folder}-after-edit-15");
		Expect("PAGE BEFORE EDIT 16", 30);

		Edit("OtherCode.cs", "order version 1", "order version 2", save: false);
		Expect("PAGE AFTER EDIT 16 <order version 2 M 40 True note [sent] details=1 ", 30);
		Expect("PAGE BEFORE EDIT 17", 30);

		Edit("OtherCode.cs", "handler version 1", "handler version 2", save: true);
		Expect("PAGE AFTER EDIT 17 <handler version 2 [changed] handlers=1>", 30);
		Expect("PAGE BEFORE EDIT 18", 30);

		Edit("OtherCode.cs", "splash version 1", "splash version 2", save: false);
		Expect("PAGE AFTER EDIT 18 <splash version 2 logo=1 filled=True opened=1>", 30);
		Expect("PAGE BEFORE EDIT 19", 30);

		Edit("OtherCode.cs", [("order version 2", "order version 3"), ("status version 1", "status version 2")], save: true);
		Expect("PAGE AFTER EDIT 19 <order version 3 M 40 True note [status version 2] details=1 ", 30);
		Shot($"{folder}-after-edit-19");
	}

	const string newPage = "[RebuildOnHotReload]\r\npublic sealed partial class NewPage : ContentPage\r\n{\r\n\tpublic NewPage() => Content = CreateLabel();\r\n\r\n\tstatic Label CreateLabel()\r\n\t{\r\n\t\treturn new Label().Text(\"new version 1\");\r\n\t}\r\n}\r\n\r\n";

	static void Start(string solution, string folder, string project, string firstText)
	{
		app = Path.Combine(root, "vs-run", folder);
		Retry("open", () => dte.Solution.Open(Path.Combine(root, "vs-run", solution)));
		Pause(20);
		Retry("startup", () => dte.Solution.SolutionBuild.StartupProjects = project);
		Retry("build", () => dte.Solution.SolutionBuild.Build(true));
		Print($"build failures: {dte.Solution.SolutionBuild.LastBuildInfo}, configuration {dte.Solution.SolutionBuild.ActiveConfiguration.Name}");
		Retry("f5", () => dte.Debugger.Go(false));
		Expect(firstText, 120);
		Pause(15);
		Print($"debugger mode {dte.Debugger.CurrentMode}, apply command available: {dte.Commands.Item("Debug.ApplyCodeChanges").IsAvailable}");
	}

	static void Edit(string file, string oldText, string newText, bool save) => Edit(file, [(oldText, newText)], save);

	static void Edit(string file, (string OldText, string NewText)[] changes, bool save)
	{
		var path = Path.Combine(app, file);
		Document? document = null;
		Retry($"open {file}", () =>
		{
			dte.ItemOperations.OpenFile(path);
			document = dte.Documents.Cast<Document>().First(d => string.Equals(d.FullName, path, StringComparison.OrdinalIgnoreCase));
			document.Activate();
		});

		var text = (TextDocument)document!.Object("TextDocument");
		var before = GetText(text);
		if (changes.FirstOrDefault(change => !before.Contains(change.OldText, StringComparison.Ordinal)).OldText is string absent)
		{
			throw new InvalidOperationException($"'{absent}' is not in the editor's {file}");
		}

		Retry($"edit {file}", () =>
		{
			foreach (var (oldText, newText) in changes)
			{
				var start = text.StartPoint.CreateEditPoint();
				EditPoint? end = null;
				TextRanges? tags = null;
				if (start.FindPattern(oldText, 0, ref end, ref tags))
				{
					start.ReplaceText(end, newText, 0);
				}
			}
		});

		if (save)
		{
			Retry($"save {file}", () => document.Save());
		}

		Print($"edited {file}: in the editor {GetText(text) != before}");
		Pause(3);
		Try("apply", () => dte.ExecuteCommand("Debug.ApplyCodeChanges"));
	}

	static string GetText(TextDocument text) => text.StartPoint.CreateEditPoint().GetText(text.EndPoint);

	static void Expect(string text, int seconds)
	{
		var watch = Stopwatch.StartNew();
		while (watch.Elapsed.TotalSeconds < seconds)
		{
			if (File.Exists(log) && ReadShared(log).Contains(text, StringComparison.Ordinal))
			{
				Print($"OK after {watch.Elapsed.TotalSeconds:0.0} s: {text}");
				Try("diagnostics", () => PrintDiagnostics(onlyNew: true));
				return;
			}

			Pause(0.5);
		}

		missing++;
		Print($"NOT SEEN within {seconds} s: {text}");
		MinimizeApps();
		Shot($"missing-{missing}");

		// A Hot Reload dialog blocks every call; Enter presses its first button, Edit
		Try("close dialog", () => SendKeys.SendWait("{ENTER}"));
		Pause(3);
		Shot($"missing-{missing}-after-enter");
		Try("diagnostics", () => PrintDiagnostics(onlyNew: true));
	}

	static string ReadShared(string path)
	{
		using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
		return new StreamReader(stream).ReadToEnd();
	}

	static void PrintDiagnostics(bool onlyNew)
	{
		foreach (OutputWindowPane pane in dte.ToolWindows.OutputWindow.OutputWindowPanes)
		{
			var text = "";
			try
			{
				text = GetText(pane.TextDocument);
			}
			catch (COMException)
			{
				// Panes that were never opened have no text
				continue;
			}

			if (!onlyNew)
			{
				File.AppendAllText(output, $"--- {pane.Name}\n{text}\n");
				continue;
			}

			var printed = printedLengths.GetValueOrDefault(pane.Name);
			if (pane.Name.Contains("Hot Reload", StringComparison.Ordinal) && text.Length > printed)
			{
				Print($"--- {pane.Name}\n{text[printed..]}");
			}

			printedLengths[pane.Name] = text.Length;
		}

		var errors = dte.ToolWindows.ErrorList.ErrorItems;
		for (var i = 1; i <= Math.Min(errors.Count, 200); i++)
		{
			var error = errors.Item(i);
			if (error.ErrorLevel is vsBuildErrorLevel.vsBuildErrorLevelHigh || error.Description.Contains("ENC", StringComparison.Ordinal))
			{
				Print($"ERROR LIST: {Path.GetFileName(error.FileName)}({error.Line}): {error.Description}");
			}
		}
	}

	// The window of the app would hide a dialog of Visual Studio
	static void MinimizeApps()
	{
		foreach (var process in appNames.SelectMany(System.Diagnostics.Process.GetProcessesByName))
		{
			Try("minimize", () => ShowWindow(process.MainWindowHandle, 6));
		}

		Pause(1);
	}

	[DllImport("user32.dll")]
	static extern bool ShowWindow(IntPtr window, int command);

	static void Shot(string name) => Try("picture", () =>
	{
		var bounds = Screen.PrimaryScreen!.Bounds;
		using var bitmap = new Bitmap(bounds.Width, bounds.Height);
		using var graphics = Graphics.FromImage(bitmap);
		graphics.CopyFromScreen(bounds.Location, Point.Empty, bounds.Size);
		bitmap.Save(Path.Combine(root, $"{name}.png"), ImageFormat.Png);
	});

	static void Retry(string what, Action action)
	{
		for (var attempt = 1; ; attempt++)
		{
			try
			{
				action();
				return;
			}
			catch (Exception e) when (attempt < 15)
			{
				if (attempt is 1 or 14)
				{
					Print($"{what}, attempt {attempt}: {e.GetType().Name} {e.Message}");
				}

				Pause(1);
			}
		}
	}

	static void Try(string what, Action action)
	{
		try
		{
			action();
		}
		catch (Exception e)
		{
			Print($"{what} failed: {e.GetType().Name} {e.Message}");
		}
	}

	static void Pause(double seconds) => System.Threading.Thread.Sleep(TimeSpan.FromSeconds(seconds));

	static void Print(string text) => Console.WriteLine($"{DateTime.UtcNow:HH:mm:ss} {text}");
}

// Visual Studio rejects calls from another process while it is busy; this makes COM repeat them
sealed class MessageFilter : MessageFilter.IOleMessageFilter
{
	public static void Register() => _ = CoRegisterMessageFilter(new MessageFilter(), out _);

	int IOleMessageFilter.HandleInComingCall(int callType, IntPtr caller, int tickCount, IntPtr interfaceInfo) => 0;

	int IOleMessageFilter.RetryRejectedCall(IntPtr callee, int tickCount, int rejectType) => tickCount < 8_000 ? 250 : -1;

	int IOleMessageFilter.MessagePending(IntPtr callee, int tickCount, int pendingType) => 2;

	[DllImport("ole32.dll")]
	static extern int CoRegisterMessageFilter(IOleMessageFilter newFilter, out IOleMessageFilter? oldFilter);

	[ComImport, Guid("00000016-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	internal interface IOleMessageFilter
	{
		[PreserveSig] int HandleInComingCall(int callType, IntPtr caller, int tickCount, IntPtr interfaceInfo);
		[PreserveSig] int RetryRejectedCall(IntPtr callee, int tickCount, int rejectType);
		[PreserveSig] int MessagePending(IntPtr callee, int tickCount, int pendingType);
	}
}
