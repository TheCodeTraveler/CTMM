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
	static string log = Path.Combine(root, "vs-proof.log");
	static readonly string output = Path.Combine(root, "vs-output.txt");
	static readonly Dictionary<string, int> printedLengths = [];
	static DTE2 dte = null!;
	static int missing;

	[STAThread]
	static int Main(string[] args)
	{
		File.Delete(log);
		Environment.SetEnvironmentVariable("VS_PROOF_LOG", log);
		Environment.SetEnvironmentVariable("Microsoft_CodeAnalysis_EditAndContinue_LogDir", encLogs);
		MessageFilter.Register();

		var type = Type.GetTypeFromProgID($"VisualStudio.DTE.{args[0]}.0", throwOnError: true)!;
		dte = (DTE2)Activator.CreateInstance(type)!;

		try
		{
			Retry("show", () => { dte.MainWindow.Visible = true; dte.UserControl = true; dte.MainWindow.WindowState = vsWindowState.vsWindowStateMaximize; });
			Print("=== 1. new app from the .NET MAUI template, no Markup");
			Start("Template.slnx", "template", @"template\Template.csproj", "[template version 1]");
			Shot("template-started");
			Edit("Bare.cs", "template version 1", "template version 2", save: false);
			Expect("[template version 2]", 30);
			CloseSolution();

			log = proofLog;
			Print("=== 2. proof app, Markup and its generator as projects");
			EditProofApp("Projects.slnx", "app");
			if (missing > 0)
			{
				CloseSolution();
				Print("=== 3. proof app, Markup and its generator as finished DLLs");
				EditProofApp("Dlls.slnx", "app-dll");
			}
		}
		catch (Exception e)
		{
			missing++;
			Print($"DRIVER FAILED: {e}");
			Shot("driver-failed");
		}
		finally
		{
			Try("diagnostics", () => PrintDiagnostics(onlyNew: false));
			Shot("end");
			Print(File.Exists(log) ? File.ReadAllText(log) : "no log from the app");
			Try("stop", () => dte.Debugger.Stop(false));
			Try("quit", () => dte.Quit());
		}

		Print(missing is 0 ? "ALL SEEN" : $"MISSING: {missing}");
		return missing;
	}

	static void EditProofApp(string solution, string folder)
	{
		File.Delete(log);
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
	}

	static void CloseSolution()
	{
		Try("diagnostics", () => PrintDiagnostics(onlyNew: false));
		Print(File.Exists(log) ? ReadShared(log) : "no log from the app");
		Retry("stop", () => dte.Debugger.Stop(true));
		Retry("close", () => dte.Solution.Close(false));
		Pause(5);

		// The next app starts with an empty log
		File.Delete(log);
	}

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

	static void Edit(string file, string oldText, string newText, bool save)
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
		if (!before.Contains(oldText, StringComparison.Ordinal))
		{
			throw new InvalidOperationException($"'{oldText}' is not in the editor's {file}");
		}

		Retry($"edit {file}", () =>
		{
			var start = text.StartPoint.CreateEditPoint();
			EditPoint? end = null;
			TextRanges? tags = null;
			if (start.FindPattern(oldText, 0, ref end, ref tags))
			{
				start.ReplaceText(end, newText, 0);
			}
		});

		if (save)
		{
			Retry($"save {file}", () => document.Save());
		}

		Print($"edited {file}: in the editor {GetText(text).Contains(newText, StringComparison.Ordinal)}, saved on disk {File.ReadAllText(path).Contains(newText, StringComparison.Ordinal)}");
		Pause(3);
		Retry("apply", () => dte.ExecuteCommand("Debug.ApplyCodeChanges"));
		Print($"after apply: saved on disk {File.ReadAllText(path).Contains(newText, StringComparison.Ordinal)}");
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
