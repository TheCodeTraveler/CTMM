# Running the device tests

These scripts build the test app in [src/CommunityToolkit.Maui.Markup.DeviceTests](../../src/CommunityToolkit.Maui.Markup.DeviceTests/README.md) and run its tests on Android, the iOS simulator, Mac Catalyst and Windows. CI runs the same command. `dotnet test` doesn't run device tests.

## Prerequisites

* The .NET SDK of `global.json` with the .NET MAUI workload: `dotnet workload install maui`, or `maui-android` on Linux.
* PowerShell 7. On Windows, Windows PowerShell works too.
* iOS and Mac Catalyst: a Mac, the Xcode version that the workload needs, and for iOS a simulator runtime (Xcode > Settings > Components).
* Android: the Android SDK (`ANDROID_HOME`), JDK 21, and an emulator or a device.
* Windows, packaged: run it once from an elevated shell, which trusts the signing certificate. If Windows refuses to install the app, turn on Developer Mode.

## Quick start

From the root of the repository:

```shell
pwsh eng/devices/run.ps1                                   # every platform this computer can run
pwsh eng/devices/run.ps1 -DryRun                           # show the plan and run nothing
pwsh eng/devices/run.ps1 -Platform ios,maccatalyst         # also android, windows, windows-packaged, windows-unpackaged
pwsh eng/devices/run.ps1 -TestFilter 'Category=Example'    # one category
pwsh eng/devices/run.ps1 -Configuration Release            # what CI builds; the default is Debug
pwsh eng/devices/run.ps1 -Target buildOnly                 # build now, then run with -Target testOnly as often as you like
```

In Windows PowerShell: `powershell -ExecutionPolicy Bypass -File eng\devices\run.ps1`.

`run.ps1` runs the platforms one after the other and ends with one summary. It says why it skips a platform. A platform that you name and that can't run is an error.

* **iOS:** it creates a simulator and deletes it afterwards. It changes a simulator of yours only when you name it with `-Udid`.
* **Mac Catalyst:** the app opens a window. Stay logged in, leave it alone, and run one test app at a time.
* **Android:** it uses the emulator that is running, if there is exactly one, or else boots an AVD and stops it again. It uses a device only when you name it with `-DeviceId`.

### Create an Android emulator

Use `arm64-v8a` on an Arm computer and `x86_64` on any other:

```shell
sdkmanager "system-images;android-36;google_apis;arm64-v8a"
avdmanager create avd -n DeviceTests_API36 -k "system-images;android-36;google_apis;arm64-v8a" -d pixel_7
```

## Scripts

| Script | What it does |
|---|---|
| `run.ps1` | runs the scripts below for each platform |
| `android.ps1`, `ios.ps1`, `catalyst.ps1` | build, then run with [XHarness](https://github.com/dotnet/xharness) |
| `windows.ps1` | builds, then starts the app itself, packaged (MSIX) or unpackaged |
| `devices-shared.ps1` | shared functions |
| `Run-PackagedAppAndWait.ps1` | starts a packaged Windows app and waits for it |

On iOS and Mac Catalyst, `-Timeout` is for the whole XHarness run: finding the device, installing and starting the app, and the tests. On Android and Windows it is for the tests. With an iOS simulator on a GitHub runner, up to 8 minutes passed before the first test. Set at least 15 minutes there, and more if your tests take long.

Each script lists its parameters: `Get-Help ./eng/devices/run.ps1 -Detailed`. The scripts run the only `*.DeviceTests.csproj` below `src/CommunityToolkit.Maui.Markup.DeviceTests`, or the one that `-Project` names.

## Choosing tests

`-TestFilter`, or the variable `TEST_FILTER`, takes `Category=<name>` or `SkipCategories=<name>,<name>`. Names are case-sensitive. Tests in the category `RequiresUserInteraction` never run here.

## Results and exit codes

Each platform writes to `artifacts/device-tests/<platform>/<project>/`: the results as xUnit XML, the logs and the verdict in `gate.json`. The summary is `summary.md` one folder up. Build logs are in `artifacts/logs`.

The exit code comes from what the run left on disk, because a tool can report success for a run that tested nothing.

| Code | Meaning |
|---|---|
| 0 | every test passed or was skipped, and at least one passed |
| 1 | a test failed |
| 3 | wrong arguments |
| 4 | the app wasn't built |
| 70 | the run didn't finish within `-Timeout` |
| 71 | the build or a script failed |
| 80 | the app crashed |
| 81 | no device |
| 88 | the iOS simulator couldn't be prepared |
| 94 | no results, no tests, or only skipped tests |

Other codes from 78 to 92 are failures of the device or the tools. Windows, Android and a Mac don't all report the same problem with the same code, so read the reasons under the verdict.

On CI, a failure of the device or the tools (78, 81, 83, 84, 86 and 88 to 92) is retried once. A failed test, a crash of your app, a hang and missing results are never retried. Every retry shows in the summary, and the first attempt's files stay in `attempt-1`.

## Code coverage

`-Coverage` measures which lines of `CommunityToolkit.Maui.Markup` the device tests run, with [coverlet](https://github.com/coverlet-coverage/coverlet):

```shell
pwsh eng/devices/catalyst.ps1 -Configuration Release -Coverage    # also ios.ps1, android.ps1 and windows.ps1
```

`run.ps1` has no `-Coverage`: set the variable `DEVICE_TEST_COVERAGE` to `true` instead.

The script builds the library, instruments a copy of it, puts that copy in place of the library's build output and builds the app with it. After the tests it writes `<Results>/coverage/<name of the Results folder>.cobertura.xml`, such as `maccatalyst.cobertura.xml`, and puts the original assembly back. coverlet's log is `coverlet.log` in the same folder.

* A `-Coverage` run builds the app itself, also with `-Target testOnly`: the coverlet process that instrumented the library writes the report, so it must still run when the tests have run.
* The app keeps the instrumented assembly until it's built again.
* The headless runner writes what ran (`CoverageRecorder` in `CommunityToolkit.Maui.Markup.DeviceTests.Runners`), because the apps end without the process exit at which coverlet would write it.

In CI, a job without its coverage report fails, also when every test passed: rerun the job. On your computer, such a run only shows a warning. Three things fail it there too:

* A failed build of the instrumented app, as any failed build does.
* On Android, iOS and Mac Catalyst, a `dotnet tool restore` that can't restore coverlet, because XHarness is in the same tool manifest.
* On Android, a failed copy of the coverage files from the device (84). On Android 11 (API 30) the copy never works, so don't collect coverage there.

To merge a device report with the unit tests' report, pass both folders to `eng/coverage-report.ps1`:

```shell
pwsh eng/coverage-report.ps1 -Report artifacts/coverage,artifacts/device-tests/maccatalyst/coverage
```

## CI

The `Build` workflow (`dotnet-build.yml`) runs `.github/workflows/device-tests.yml` as its `Device Tests` job, on pushes and pull requests to `main`: Android, the iOS simulator, Mac Catalyst and Windows, packaged and unpackaged. Require the check `Device Tests / Device Tests` in your ruleset. It fails when any platform's tests fail.

Each platform collects coverage, and the `Code Coverage` job merges it with the unit tests' coverage into one report: its job summary and the `code-coverage-report` artifact.

You can also start the `Device Tests` workflow by hand with a filter. A run by hand collects no coverage.

`.github/workflows/shared.env` names the .NET workload set and its Xcode. Change the two together. If `global.json` names a workload set too, keep them the same: this workflow uses the one in `shared.env`.

## Where this comes from

The scripts are those of the [.NET MAUI Community Toolkit](https://github.com/CommunityToolkit/Maui), which follow [dotnet/maui's](https://github.com/dotnet/maui/tree/main/eng/devices). Both are MIT licensed: see [LICENSE-CommunityToolkit-Maui.txt](LICENSE-CommunityToolkit-Maui.txt) and [LICENSE-dotnet-maui.txt](LICENSE-dotnet-maui.txt).
