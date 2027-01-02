// Vendored from dotnet/maui @ 2067dd42c6032fbc40d2e46245806679a85df5e6
// Original path: src/TestUtils/src/DeviceTests.Runners/VisualRunner/Pages/CreditsPage.xaml.cs
// Copyright (c) .NET Foundation and Contributors. Licensed under the MIT License (see LICENSE-dotnet-maui.txt).
// Change from dotnet/maui: namespaces renamed from Microsoft.Maui.TestUtils.DeviceTests.Runners* to DeviceTests.Runners*.
#nullable enable
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;

namespace DeviceTests.Runners.VisualRunner.Pages
{
	partial class CreditsPage : ContentPage
	{
		public CreditsPage()
		{
			InitializeComponent();
		}

		void OnNavigating(object? sender, WebNavigatingEventArgs e)
		{
			Browser.OpenAsync(e.Url);

			e.Cancel = true;
		}
	}
}