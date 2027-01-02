---
description: 'Device tests: what belongs in one, file layout, base class, categories, hosting a view, skips and what fails a run'
applyTo: 'src/CommunityToolkit.Maui.Markup.DeviceTests*/**'
---

# Device tests

Tests that run inside a .NET MAUI app on a device, a simulator or this computer. [src/CommunityToolkit.Maui.Markup.DeviceTests/README.md](../../src/CommunityToolkit.Maui.Markup.DeviceTests/README.md) shows how to write one, and [eng/devices/README.md](../../eng/devices/README.md) how to run them. The test rules in `tests.instructions.md` apply here too, except what they say about NUnit and about where tests live.

In this repo, platform files end in `.android.cs`, `.ios.cs`, `.macos.cs` (Mac Catalyst), `.macios.cs` or `.windows.cs`, and the test rules are in `AGENTS.md` and `CONTRIBUTING.md`.

## The rule that is broken most often

### A change that depends on a platform comes with a device test
<!-- since 2027-01-01 -->

A change comes with a device test that proves it when it depends on what a platform does: a handler, a platform view, a platform service, a window, the app's lifecycle, a claim about how a platform behaves, or a workaround for a bug in the framework. What a unit test can check stays a unit test. If you leave a device test out, the pull request says why.

When you review, flag a change of this kind that has no device test.

Why: a unit test runs none of the platform's code, so it passes while the feature is broken on a device.

## What runs them

### xUnit v2 here, NUnit for unit tests
<!-- since 2026-12-27 -->

Write device tests with xUnit v2. Don't add NUnit or xUnit v3 to these projects.
An [experimental option](../../src/CommunityToolkit.Maui.Markup.DeviceTests/README.md#option-device-tests-with-dotnet-test) uses MSTest in a project of its own.

Why: the runner comes from dotnet/maui, and it and [XHarness's xUnit runner](https://github.com/dotnet/xharness/tree/4c635529dddcdbf58d09f7b87dc3591f917b57d1/src/Microsoft.DotNet.XHarness.TestRunners.Xunit) are built on xUnit v2.

### Run them with the scripts
<!-- since 2026-12-27 -->

Run device tests with `eng/devices/run.ps1`, never with `dotnet test`.

Why: the tests run inside an app on a platform, and only the scripts check what the run left behind.

### What fails a run
<!-- since 2026-12-27 -->

A run fails when a test fails, the app crashes, hangs or never starts, no results file is written, the results have no test, or every test was skipped. An exception that nothing handles is a crash, also one in an `async void` method. Never make one of these pass.

Why: a run that tested nothing must not look like a pass.

Checked by: the scripts (`eng/devices`).

### Edit only the app project
<!-- since 2026-12-27 -->

Put your tests and changes in the test app (the `.DeviceTests` project). Leave `CommunityToolkit.Maui.Markup.DeviceTests.Runners`, `CommunityToolkit.Maui.Markup.DeviceTests.Runners.SourceGen` and `CommunityToolkit.Maui.Markup.DeviceTests.Shared` as they are.

Why: an update of the best practices replaces them, and your changes would conflict.

## Writing a device test

### Test only what needs a device
<!-- since 2026-12-27 -->

A device test touches a handler, a platform view, a platform service, a window or the app's lifecycle. What a unit test can check belongs in the unit tests.

Why: a device test takes minutes to run on each platform.

### One file per platform
<!-- since 2026-12-27 -->

The shared file holds the class's attributes and the tests. The files named for a platform read the native state, with the suffixes of `maui.instructions.md`. Every platform that the app builds for has each method that the shared file calls.

Why: a platform without the method doesn't build.

### Derive from AppTestBase
<!-- since 2026-12-27 -->

A test that needs handlers or services derives from `AppTestBase`. Add what your library needs in `MauiProgram.ConfigureApp`.

Why: each test gets its own `MauiApp`, set up like the app.

### One category per class
<!-- since 2026-12-27 -->

Give every test class one `[Category(TestCategory.X)]`, with a constant in `TestCategory.cs` named after the feature. Never write the name as a string. Only `RequiresUserInteraction` may be added, on a method.

Why: `-TestFilter 'Category=X'` runs a feature alone. A test without a category runs with every such filter, and one with two features runs with neither.

Checked by: `TestCategoryTests` in the test app.

### Don't run tests that share the window side by side
<!-- since 2026-12-27 -->

Add `[Collection(TestCollections.DisableParallelization)]` to a class that shows views in the window or changes app-wide state, such as focus, the status bar or preferences.

Why: the visual runner runs classes in parallel, and they would see each other's views and state. The scripts run one test at a time.

### Use the lightest host
<!-- since 2026-12-27 -->

For a property's mapping, create the handler with `CreateHandlerAsync` and read the native view on the main thread. Show the view in a window with `AttachAndRun` only for loading, focus, behaviors and pixels. Wait for an event or with `AssertEventually`, never with `Task.Delay`.

Why: a window makes tests slow and dependent on the screen, and a fixed delay is too short on a busy machine.

### Read the native view
<!-- since 2026-12-27 -->

Assert what the platform view shows, not a value that your code keeps.

Why: your code can keep the right value and still not show it.

### No silent passes
<!-- since 2026-12-27 -->

Never end a test with a bare `return` for a platform or device that can't run it. Assert what happens there, or skip it with `Skip.If` or `Skip.IfNot` and the reason.

Why: a test that returns early passes without testing anything.

### Tests that need a person
<!-- since 2026-12-27 -->

Give a test that needs a person, such as a picker or a permission prompt, `[Category(TestCategory.RequiresUserInteraction)]` too. Test its other paths without a person.

Why: nobody answers a prompt in a script or in CI.

### No network
<!-- since 2026-12-27 -->

Don't use the network or large media. Put small files in the app project.

Why: a test that depends on a server or a connection fails when they are slow.

### Only public API
<!-- since 2026-12-27 -->

Use .NET MAUI's public API.

Why: .NET MAUI shows its internal members only to its own test projects.
