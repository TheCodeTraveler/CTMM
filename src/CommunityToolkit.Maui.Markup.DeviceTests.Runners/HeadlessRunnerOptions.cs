// Vendored from dotnet/maui @ 2067dd42c6032fbc40d2e46245806679a85df5e6
// Original path: src/TestUtils/src/DeviceTests.Runners/HeadlessRunnerOptions.cs
// Copyright (c) .NET Foundation and Contributors. Licensed under the MIT License (see LICENSE-dotnet-maui.txt).
// Change from dotnet/maui: namespaces renamed from Microsoft.Maui.TestUtils.DeviceTests.Runners* to DeviceTests.Runners*.
#nullable enable
namespace DeviceTests.Runners
{
	public class HeadlessRunnerOptions
	{
		public string TestResultsFilename { get; set; } = "testResults.xml";

		public bool RequiresUIContext { get; set; } = true;
	}
}
