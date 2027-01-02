# Device tests

Tests that run inside a real .NET MAUI app on Android, iOS, Mac Catalyst and Windows. Use them for code that needs a device: handlers, platform views and platform APIs. What a unit test can check belongs in a `.UnitTests` project.

They use xUnit v2, the runner of dotnet/maui and [XHarness](https://github.com/dotnet/xharness).

| Folder | What it is |
|---|---|
| `CommunityToolkit.Maui.Markup.DeviceTests/` | the test app and your tests. **The only project you edit.** |
| `CommunityToolkit.Maui.Markup.DeviceTests.Shared/` | base classes and helpers |
| `CommunityToolkit.Maui.Markup.DeviceTests.Runners/`, `CommunityToolkit.Maui.Markup.DeviceTests.Runners.SourceGen/` | [the runner](../CommunityToolkit.Maui.Markup.DeviceTests.Runners/README.md) |

## In this repo

The projects are in `src/`, where CommunityToolkit.Maui keeps its own, and in neither solution on purpose.

The app is set up: skip steps 1, 2, 4, 5 and 9 under "Set up", and expect 10 tests in step 3. Don't add a `NuGet.config` in the root, because it would change the restore of every project.

In CI the tests are the `Device Tests` job of the `Build` workflow, and the check to require is `Device Tests / Device Tests`. They collect [code coverage](../../eng/devices/README.md#code-coverage), for which this repo changes the runner, so a layer update can conflict there.

**To write a test**

* The layer's `ExampleTests` are gone. Copy `TextTransformTests.cs` for a test that shows a view, and `GradientsTests.cs` for one that reads what a view draws.
* Use the methods of `AppTestBase`: `ShowAsync` instead of `AttachAndRun`, `WaitUntilAsync` instead of `AssertEventually`, and `DrawMiddleRowAsync`. They have time limits, and their messages say what never happened.
* Mac Catalyst files end in `.macos.cs`, not `.maccatalyst.cs`.
* A test that passes only as long as .NET MAUI behaves in a certain way gets a row in [PinnedMauiBehavior.md](PinnedMauiBehavior.md).

**To update**

* The workload set and the Xcode version are in two files: `.github/workflows/shared.env` and `.github/workflows/dotnet-build.yml`. Change both.
* To take a layer update, run `pwsh ../dotnet-best-practices/apply.ps1` in the repo's root. `.github/best-practices.json` tells it where the files are.

## Set up

1. In a repo that has the `dotnet` and `maui` layers:

   ```shell
   pwsh ../dotnet-best-practices/apply.ps1 -Layers device-tests
   ```

   If the `NuGet.config` in the root of your repo is your own, [map its sources](https://learn.microsoft.com/nuget/consume-packages/package-source-mapping): give each one a `packageSourceMapping` pattern, such as `*` for nuget.org. [NuGet.config](NuGet.config) maps XHarness to its feed, which turns mapping on for these projects. Without your patterns, their restore fails with `NU1100`.

2. Add the four projects to your solution, so that your editor shows them and `build.yml` builds the Android app. Without `--include-references false`, the command fails and adds nothing:

   ```shell
   dotnet sln add --include-references false src/CommunityToolkit.Maui.Markup.DeviceTests src/CommunityToolkit.Maui.Markup.DeviceTests.Shared src/CommunityToolkit.Maui.Markup.DeviceTests.Runners src/CommunityToolkit.Maui.Markup.DeviceTests.Runners.SourceGen
   ```

3. Run the tests as they are: `pwsh eng/devices/run.ps1 -Platform maccatalyst` (or `ios`, `android`, `windows`). Four tests pass. [What each platform needs](../../eng/devices/README.md).
4. In `CommunityToolkit.Maui.Markup.DeviceTests.csproj`, replace the comment "Your library" with a reference to your library. Set your `ApplicationTitle` and `ApplicationId`.

   If your library doesn't support all four platforms, the app can't build for any (`NU1201`) until you give it your platforms. Replace its `TargetFrameworks` line, here for Android and iOS:

   ```xml
   <TargetFrameworks>$(NetVersion)-android</TargetFrameworks>
   <TargetFrameworks Condition="!$([MSBuild]::IsOSPlatform('linux'))">$(TargetFrameworks);$(NetVersion)-ios</TargetFrameworks>
   ```

   For Mac Catalyst, add `;$(NetVersion)-maccatalyst` to the second line. For Windows, add a third line like the second, with `$(NetVersion)-windows10.0.19041.0` and the condition `$([MSBuild]::IsOSPlatform('windows'))`. In `.github/workflows/device-tests.yml`, add the line `if: false` above `name` in the jobs of the other platforms. Don't delete them, or updates of the workflow will conflict. From here on, name your platforms with `-Platform`: without it, `run.ps1` tries the others too, and fails.
5. In `MauiProgram.ConfigureApp`, add what your library needs, for example `builder.UseMyLibrary()`.
6. Add a constant for your feature to `TestCategory.cs`.
7. Copy `ExampleTests*.cs` and change them to your control. Delete the examples once you have your own tests, but keep `TestCategoryTests.cs`.
8. Run one feature: `pwsh eng/devices/run.ps1 -Platform ios -TestFilter 'Category=Badge'`.
9. Push. In your ruleset, require the check `Device Tests / Device Tests`.
10. If your library needs a newer OS version, set `SupportedOSPlatformVersion` for that platform in the app project.

You can rename the `CommunityToolkit.Maui.Markup.DeviceTests` folder and project, best before step 2. Keep the `.DeviceTests` ending, and replace `CommunityToolkit.Maui.Markup.DeviceTests` in every file of the folder, also in `Platforms/Windows/App.xaml`. Updates then leave the app's files alone, unless you rename them with [`-Move`](https://github.com/TheCodeTraveler/dotnet-best-practices#move-a-layers-files), which makes updates follow.

For Visual Studio, copy the two entries of [NuGet.config](NuGet.config) into the `NuGet.config` in the root of your repo. [It restores a solution without the files in project folders](https://learn.microsoft.com/nuget/consume-packages/configuring-nuget-behavior).

## Write a test

The [rules](../../.github/instructions/device-tests.instructions.md) say what to test and what fails a run. `ExampleTests` shows the shape:

* A class has one `[Category(TestCategory.X)]`, named after its feature. `-TestFilter` runs a feature by its category.
* Derive from `AppTestBase`. Each test then gets its own `MauiApp`, set up by `MauiProgram.ConfigureApp`.
* The shared file holds the tests. A file per platform (`.android.cs`, `.ios.cs`, `.maccatalyst.cs`, `.macios.cs`, `.windows.cs`; a repo that names its Mac Catalyst files `.macos.cs` can keep that) reads the native view. Every platform needs that method.
* Use `[Collection(TestCollections.DisableParallelization)]` for tests that use the window or change app-wide state.
* A test that needs a person also gets `[Category(TestCategory.RequiresUserInteraction)]`. Scripts and CI skip it.

### Two apps

* **The test's app** (`MauiContext`, `ApplicationServices`). The handlers that a test creates come from it.
* **The runner's app**, built by `MauiProgram.CreateMauiApp`. It provides `IPlatformApplication.Current.Services` and `Application.Current`.

Library code may ask the runner's app for a service. Register in `ConfigureApp`, and both apps have it.

### Show a view

| You need | Use | In a window? |
|---|---|---|
| a handler and its native view | `await CreateHandlerAsync(view)`, then `InvokeOnMainThreadAsync` | no |
| loaded and unloaded events, behaviors, focus, pixels | `await AttachAndRun(view, async handler => ...)` | yes |

On Android, iOS and Mac Catalyst the test window isn't a .NET MAUI `Window`: `Application.Current.Windows` is empty, so modal pages and popups can't run there. On Windows the tests run inside the visual runner's app.

### Helpers

In the namespace `DeviceTests.Shared`:

* Waiting: `OnLoadedAsync`, `OnUnloadedAsync`, `AssertEventually`, `WaitForGC` (memory leaks).
* Skipping at run time: `Skip.If`, `Skip.IfNot`, `[SkipOnIOSVersion]`. Never just `return`: that test passes.
* Native views: `ToBitmap`, `AssertContainsColor`, `FocusView`, `IsLoadedOnPlatform`.
* `[Repeat(100)]` on a `[Theory]` runs a test many times while you look for a flaky one. Don't commit it.

## Run from an IDE

Set `CommunityToolkit.Maui.Markup.DeviceTests` as the startup project, pick a device and run. Without the scripts, the app shows a visual runner: pick tests and run them, also those that need a person.

## Option: device tests with `dotnet test`

**Experimental.** [Microsoft.Maui.Testing](https://github.com/dotnet/maui-labs/tree/main/src/Testing) is a preview without support. The recommended way stays the runner above.

**Works** (preview.19, .NET 11.0.101, 2027-01-01):
- MSTest on an Android emulator, iOS simulator and Mac Catalyst: async, parameterized and UI thread tests, and controls in a real window
- `--device`, `--timeout`, Release builds
- Android: every crash we tried fails the run.

**Doesn't work:**
- iOS: a crash ends in "Passed", exit code 0. Later tests are lost.
- iOS and Android: `dotnet run` returns 0 even when tests fail.
- Mac Catalyst: an unhandled exception on the UI thread passes.
- iOS and Android: `--filter` and `--coverage` stop the run, on iOS also `--report-trx`.
- Windows isn't supported.
- NUnit (adapter 5.2.0) and xUnit (with a workaround) run on iOS and Mac Catalyst, not on Android.

**Try it** in an empty folder outside your repo. With the `dotnet` layer the restore fails (`NU1008`), and the template changes your `global.json`:

```console
dotnet new install Microsoft.Maui.Testing.Templates --prerelease
dotnet new mauitest -n CommunityToolkit.Maui.Markup.DeviceTests
cd CommunityToolkit.Maui.Markup.DeviceTests
dotnet test -f net11.0-ios -p:MauiVersion=11.0.20 --device <id> --timeout 10m --minimum-expected-tests <n>
```

- `MauiVersion`: without it, restore fails with NU1605.
- `--minimum-expected-tests`: your number of tests. It catches the iOS crash.

**Look again** when the package is stable and a crash on iOS fails the run.
