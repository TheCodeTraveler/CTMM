// Vendored from dotnet/maui @ 2067dd42c6032fbc40d2e46245806679a85df5e6
// Original path: src/TestUtils/src/DeviceTests.Runners/HeadlessRunner/Windows/HeadlessTestRunner.cs
// Copyright (c) .NET Foundation and Contributors. Licensed under the MIT License (see LICENSE-dotnet-maui.txt).
// Change from dotnet/maui: namespaces renamed from Microsoft.Maui.TestUtils.DeviceTests.Runners* to DeviceTests.Runners*.
// Change from dotnet/maui: moved from HeadlessRunner/Windows to HeadlessRunner, with the platform as a suffix of the file name.
// Change from dotnet/maui: UI.Xaml.Application is fully qualified (the enclosing Microsoft namespace no longer resolves it).
// Change from dotnet/maui: the run's log goes to TestRunLog (<results>.log next to the results file) as well, with the test that starts and every unhandled exception.
// Change from dotnet/maui: OnTestsCompleted writes the coverage of the instrumented library (CoverageRecorder), in coverage runs only.
// Change from dotnet/maui: the assembly path falls back to the base directory when Assembly.Location is empty (NativeAOT).
#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.DotNet.XHarness.TestRunners.Common;
using Microsoft.DotNet.XHarness.TestRunners.Xunit;

namespace DeviceTests.Runners.HeadlessRunner
{
	public class HeadlessTestRunner : AndroidApplicationEntryPoint
	{
		public static string? TestResultsFile;

		readonly HeadlessRunnerOptions _runnerOptions;
		readonly TestOptions _options;
		readonly string? _resultsPath;
		TestLogger _logger;

		public HeadlessTestRunner(HeadlessRunnerOptions runnerOptions, TestOptions options)
		{
			_runnerOptions = runnerOptions;
			_options = options;
			_resultsPath = TestResultsFile;
			_logger = new();
		}

		protected override bool LogExcludedTests => true;

		public override TextWriter? Logger => _logger;

		public override string TestsResultsFinalPath => _resultsPath!;

		protected override int? MaxParallelThreads => Environment.ProcessorCount;

		protected override IDevice Device { get; } = new TestDevice();

		protected override IEnumerable<TestAssemblyInfo> GetTestAssemblies() =>
			_options.Assemblies
				.Distinct()
				.Select(assembly => new TestAssemblyInfo(assembly, GetAssemblyPath(assembly)));

		// NativeAOT has no assembly files, so Assembly.Location is empty; xunit only needs a non-empty path whose file name is the assembly name.
		static string GetAssemblyPath(System.Reflection.Assembly assembly) =>
			string.IsNullOrEmpty(assembly.Location)
				? Path.Combine(AppContext.BaseDirectory, assembly.GetName().Name + ".dll")
				: assembly.Location;

		protected override void TerminateWithSuccess()
		{
			Microsoft.UI.Xaml.Application.Current.Exit();
		}

		protected override TestRunner GetTestRunner(LogWriter logWriter)
		{
			var testRunner = base.GetTestRunner(logWriter);

			if (_options.SkipCategories?.Count > 0)
				testRunner.SkipCategories(_options.SkipCategories);

			return testRunner;
		}

		public async Task<string?> RunTestsAsync()
		{
			TestRunLog.Start(TestsResultsFinalPath);
			TestsCompleted += OnTestsCompleted;

			try
			{
				await RunAsync();
			}
			catch (Exception ex)
			{
				_logger.WriteLine(ex.ToString());
			}
			TestsCompleted -= OnTestsCompleted;

			if (File.Exists(TestsResultsFinalPath))
				return TestsResultsFinalPath;

			return null;

			void OnTestsCompleted(object? sender, TestRunResult results)
			{
				var message =
					$"Tests run: {results.ExecutedTests} " +
					$"Passed: {results.PassedTests} " +
					$"Inconclusive: {results.InconclusiveTests} " +
					$"Failed: {results.FailedTests} " +
					$"Ignored: {results.SkippedTests}";

				_logger.WriteLine("test-execution-summary" + message);
				_logger.WriteLine("return-code " + (results.FailedTests == 0 ? 0 : 1));

				var coverage = CoverageRecorder.Flush(CoverageRecorder.ReadDirectoryFile(TestsResultsFinalPath));
				if (coverage is not null)
					_logger.WriteLine(coverage);
			}
		}
	}
}