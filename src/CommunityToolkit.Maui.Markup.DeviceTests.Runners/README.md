# DeviceTests.Runners

The device test runner of [dotnet/maui](https://github.com/dotnet/maui), which dotnet/maui doesn't publish as a package. It comes from commit `2067dd42c6032fbc40d2e46245806679a85df5e6` (2026-10-02) by way of [CommunityToolkit/Maui](https://github.com/CommunityToolkit/Maui) at commit `fa711e0f5162c040c44876d020ffb23a457508cc`. Both are under the MIT License: `LICENSE-dotnet-maui.txt` and [`LICENSE-CommunityToolkit-Maui.txt`](LICENSE-CommunityToolkit-Maui.txt).

**Don't edit `CommunityToolkit.Maui.Markup.DeviceTests.Runners`, `CommunityToolkit.Maui.Markup.DeviceTests.Runners.SourceGen` or `CommunityToolkit.Maui.Markup.DeviceTests.Shared` in your repo.** An update of the layer would then conflict. Put your changes in your app project.

| Here | dotnet/maui |
|---|---|
| `CommunityToolkit.Maui.Markup.DeviceTests.Runners/` | `src/TestUtils/src/DeviceTests.Runners/` |
| `CommunityToolkit.Maui.Markup.DeviceTests.Runners.SourceGen/` | `src/TestUtils/src/DeviceTests.Runners.SourceGen/` |
| `CommunityToolkit.Maui.Markup.DeviceTests.Runners.props` and `.targets` (the runner's settings) | `src/Microsoft.Maui.TestUtils.DeviceTests.Runners.props` and `.targets` |
| `../CommunityToolkit.Maui.Markup.DeviceTests.Shared/dotnet-maui/` | `src/TestUtils/src/DeviceTests/`, `src/TestUtils/src/TestShared/`, `src/Core/tests/DeviceTests.Shared/` (a part that uses public API, some files ported) |

Each copied file starts with a header that names its original path and lists the changes, as `Change from dotnet/maui:`.

## What it does

* **Headless runner**, used by scripts and CI. The app runs its tests with the XHarness xUnit runner and writes the results as xUnit v2 XML.
  * Android: the instrumentation `<ApplicationId>.TestInstrumentation` writes `testResults.xml`.
  * iOS and Mac Catalyst: `xharness apple test` starts the app and collects `xunit-test-*.xml`.
  * Windows: `<App>.exe "<results.xml>"` writes the results there and exits. `<App>.exe "<results.xml>" -1` writes the test categories to `devicetestcategories.txt` next to that path, and `<App>.exe "<results.xml>" <index>` runs the category on that line (from 0) and writes `<results>_<Category>.xml`.
* **Visual runner**: the app started without arguments lists the tests and runs them by hand.
* **Source generator**: makes the app's entry points from `ApplicationId`, `ApplicationTitle` and `RootNamespace`. They call `MauiProgram.CreateMauiApp`.

## Main changes

* **Names.** `DeviceTests.*`. `Microsoft.Maui.dll` opens its internal members to dotnet/maui's assembly names, so keeping those names would compile against internal API without a warning. Everything here uses public .NET MAUI API.
* **Dispatcher.** `TestDispatcher.Current` uses `TestApplicationDispatcher` instead of MAUI's internal dispatcher.
* **File names.** The platform folders of the runner became file suffixes, such as `.android.cs`.
* **iOS 27 SDK.** An app built with it needs the `UIScene` life cycle, so iOS uses the scene delegate that upstream uses only on Mac Catalyst. Tests start once the scene is active, after 120 seconds at the latest. Without this, a slow start fails the tests that need a window.
* **`IPlatformApplication`.** On iOS and Mac Catalyst the app delegate sets `IPlatformApplication.Current`, as in a real app.
* **Windows.** One headless runner registration serves every app. Listing the categories skips a test without one instead of stopping there. The run writes a log next to the results, with each test that starts and each exception (`HeadlessRunner/TestRunLog.windows.cs`), because a packaged app has no other log. An exception that nothing handles ends the app: WinUI would run on after one in an `async void` method, and the run would pass. A test that expects one sets `Handled` in its own `Application.UnhandledException` handler.
* **Android.** If the UI thread doesn't answer for 90 seconds, a watchdog logs the Java stacks (tag `DeviceTestsWatchdog`) and ends the app. It's off while a debugger is attached. The stacks don't show .NET frames.
* **Code coverage.** `CoverageRecorder.cs` comes from CommunityToolkit/Maui, not dotnet/maui. In a coverage run (`../../eng/devices/README.md`), the headless runners call it after the tests, so that the instrumented library's coverage is written.
* **Skip at run time.** A test that calls `Skip.If` is reported as skipped (`../CommunityToolkit.Maui.Markup.DeviceTests.Shared/SkipException.cs`).

## Move to a newer dotnet/maui

Do this in the repository that the layer comes from.

1. Compare the folders above between the commit named here and the newer one.
2. Bring the changes over, and keep the `Change from dotnet/maui:` lines true.
3. Keep `Microsoft.DotNet.XHarness.TestRunners.Xunit` in `CommunityToolkit.Maui.Markup.DeviceTests.Runners.csproj` on the same version as `xharness` in `../CommunityToolkit.Maui.Markup.DeviceTests/.config/dotnet-tools.json`.
4. Change the commit here. Build for every platform and run the tests on each.
