#!/usr/bin/env pwsh
<#
.SYNOPSIS
Moves the device tests between this repo's layout (src/) and the layout of the best practices layer (tests/DeviceTests).

.DESCRIPTION
The device tests come from the device-tests layer of https://github.com/TheCodeTraveler/dotnet-best-practices. This repo keeps them
where CommunityToolkit.Maui keeps its own, and the layer's apply.ps1 updates only files at the layer's paths. To take an update:

    pwsh eng/move-device-tests.ps1 -To layer       then commit, because apply.ps1 needs a clean working tree
    pwsh ../dotnet-best-practices/apply.ps1        then resolve what it lists and stage it
    pwsh eng/move-device-tests.ps1 -To src         then commit

The script moves files and replaces the texts in the tables below. It never creates, deletes or merges a file, and it stages what it
changes. Nothing is written unless moving back would restore every file byte for byte. It stops with exit code 2 and names every
problem when a text is missing, a file has no place in the tables or a file names the layer's layout. The fix is a row in a table.
Each text must be within one line, so that Windows line endings don't matter.

.EXAMPLE
pwsh eng/move-device-tests.ps1 -To src
Does nothing when the files are already there, except check them.
#>
#Requires -Version 7.4
[CmdletBinding(PositionalBinding = $false)]
param(
    [Parameter(Mandatory)] [ValidateSet('src', 'layer')] [string] $To
)

$ErrorActionPreference = 'Stop'
$isWriting = $false
trap {
    $state = $isWriting ? "Some files may be moved already: check 'git status'. 'git reset --hard' undoes them, and every other uncommitted change with them." : 'Nothing was changed.'
    [Console]::Error.WriteLine("move-device-tests.ps1 failed: $_`n$state")
    exit 2
}
$PSNativeCommandUseErrorActionPreference = $false

$app = 'CommunityToolkit.Maui.Markup.DeviceTests'

# Layer path, path here. A path that ends in / is a folder. The longest match counts, in both directions.
$moves = @(
    , @('tests/DeviceTests/MyApp.DeviceTests/', "src/$app/")
    , @('tests/DeviceTests/MyApp.DeviceTests/MyApp.DeviceTests.csproj', "src/$app/$app.csproj")
    , @('tests/DeviceTests/DeviceTests.Runners/', "src/$app.Runners/")
    , @('tests/DeviceTests/DeviceTests.Runners/DeviceTests.Runners.csproj', "src/$app.Runners/$app.Runners.csproj")
    , @('tests/DeviceTests/DeviceTests.Runners.SourceGen/', "src/$app.Runners.SourceGen/")
    , @('tests/DeviceTests/DeviceTests.Runners.SourceGen/DeviceTests.Runners.SourceGen.csproj', "src/$app.Runners.SourceGen/$app.Runners.SourceGen.csproj")
    , @('tests/DeviceTests/DeviceTests.Shared/', "src/$app.Shared/")
    , @('tests/DeviceTests/DeviceTests.Shared/DeviceTests.Shared.csproj', "src/$app.Shared/$app.Shared.csproj")
    , @('tests/DeviceTests/README.md', "src/$app/README.md")
    , @('tests/DeviceTests/NuGet.config', "src/$app/NuGet.config")
    , @('tests/DeviceTests/.config/dotnet-tools.json', "src/$app/.config/dotnet-tools.json")
    , @('tests/DeviceTests/Directory.Build.props', "src/$app.Runners/$app.Runners.props")
    , @('tests/DeviceTests/Directory.Build.targets', "src/$app.Runners/$app.Runners.targets")
    , @('tests/DeviceTests/Directory.Packages.props', "src/$app.Runners/Directory.Packages.props")
    , @('tests/DeviceTests/.editorconfig', "src/$app.Runners/.editorconfig")
    , @('tests/DeviceTests/LICENSE-CommunityToolkit-Maui.txt', "src/$app.Runners/LICENSE-CommunityToolkit-Maui.txt")
)

# Layer path of the file (a wildcard is allowed), the layer's text, the text here. Each text is part of one line.
# A file's texts are replaced in one pass, the longest match first, so the order of the rows doesn't matter.
$texts = @(
    # The scripts, the workflow and the rules file
    , @('eng/devices/devices-shared.ps1', "(Join-Path 'tests' 'DeviceTests')", "(Join-Path 'src' '$app')")
    , @('eng/devices/devices-shared.ps1', '# The app and the runner. The xharness', '# The app. The xharness')
    , @('eng/devices/android.ps1', 'below tests/DeviceTests', "below src/$app")
    , @('eng/devices/catalyst.ps1', 'below tests/DeviceTests', "below src/$app")
    , @('eng/devices/ios.ps1', 'below tests/DeviceTests', "below src/$app")
    , @('eng/devices/windows.ps1', 'below tests/DeviceTests', "below src/$app")
    , @('eng/devices/windows.ps1', 'tests/DeviceTests/Directory.Build.props', "src/$app.Runners/$app.Runners.props")
    , @('eng/devices/run.ps1', 'below tests/DeviceTests', "below src/$app")
    , @('eng/devices/run.ps1', 'tests/DeviceTests/Directory.Build.targets', "src/$app.Runners/$app.Runners.targets")
    , @('eng/devices/README.md', 'tests/DeviceTests', "src/$app")
    , @('.github/workflows/device-tests.yml', 'find tests/DeviceTests -name', "find src/$app -name")
    , @('.github/instructions/device-tests.instructions.md', "'tests/DeviceTests/**'", "'src/$app*/**'")
    , @('.github/instructions/device-tests.instructions.md', 'tests/DeviceTests/README.md', "src/$app/README.md")
    , @('.github/instructions/device-tests.instructions.md', '`DeviceTests.Runners`', "``$app.Runners``")
    , @('.github/instructions/device-tests.instructions.md', '`DeviceTests.Runners.SourceGen`', "``$app.Runners.SourceGen``")
    , @('.github/instructions/device-tests.instructions.md', '`DeviceTests.Shared`', "``$app.Shared``")

    # The app. Its own files too: every one of them names the app in its namespace.
    , @('tests/DeviceTests/MyApp.DeviceTests/*', 'MyApp.DeviceTests', $app)
    , @('tests/DeviceTests/MyApp.DeviceTests/MyApp.DeviceTests.csproj', '..\DeviceTests.Runners\DeviceTests.Runners.csproj', "..\$app.Runners\$app.Runners.csproj")
    , @('tests/DeviceTests/MyApp.DeviceTests/MyApp.DeviceTests.csproj', '..\DeviceTests.Runners.SourceGen\DeviceTests.Runners.SourceGen.csproj', "..\$app.Runners.SourceGen\$app.Runners.SourceGen.csproj")
    , @('tests/DeviceTests/MyApp.DeviceTests/MyApp.DeviceTests.csproj', '..\DeviceTests.Shared\DeviceTests.Shared.csproj', "..\$app.Shared\$app.Shared.csproj")

    # The README next to the app
    , @('tests/DeviceTests/README.md', 'MyApp.DeviceTests', $app)
    , @('tests/DeviceTests/README.md', 'tests/DeviceTests/MyApp.DeviceTests', "src/$app")
    , @('tests/DeviceTests/README.md', 'tests/DeviceTests/DeviceTests.Shared', "src/$app.Shared")
    , @('tests/DeviceTests/README.md', 'tests/DeviceTests/DeviceTests.Runners', "src/$app.Runners")
    , @('tests/DeviceTests/README.md', '`DeviceTests.Shared/`', "``$app.Shared/``")
    , @('tests/DeviceTests/README.md', '`DeviceTests.Runners/`', "``$app.Runners/``")
    , @('tests/DeviceTests/README.md', '`DeviceTests.Runners.SourceGen/`', "``$app.Runners.SourceGen/``")
    , @('tests/DeviceTests/README.md', '(DeviceTests.Runners/README.md)', "(../$app.Runners/README.md)")

    # The helper projects
    , @('tests/DeviceTests/.editorconfig', '[{DeviceTests.Runners,DeviceTests.Runners.SourceGen,DeviceTests.Shared}/**.cs]', '[*.cs]')
    , @('tests/DeviceTests/DeviceTests.Shared/DeviceTests.Shared.csproj', '..\DeviceTests.Runners\DeviceTests.Runners.csproj', "..\$app.Runners\$app.Runners.csproj")
    , @('tests/DeviceTests/DeviceTests.Runners.SourceGen/DeviceTests.Runners.SourceGen.csproj', '../DeviceTests.Runners/README.md', "../$app.Runners/README.md")
    , @('tests/DeviceTests/DeviceTests.Runners/DeviceTests.Runners.csproj', '../Directory.Build.props', "$app.Runners.props")
    , @('tests/DeviceTests/DeviceTests.Runners/DeviceTests.Runners.csproj', '../.config/dotnet-tools.json', "../$app/.config/dotnet-tools.json")
    , @('tests/DeviceTests/DeviceTests.Runners/DeviceTests.Runners.csproj', '../NuGet.config', "../$app/NuGet.config")
    , @('tests/DeviceTests/DeviceTests.Runners/README.md', '[`../LICENSE-CommunityToolkit-Maui.txt`](../LICENSE-CommunityToolkit-Maui.txt)', '[`LICENSE-CommunityToolkit-Maui.txt`](LICENSE-CommunityToolkit-Maui.txt)')
    , @('tests/DeviceTests/DeviceTests.Runners/README.md', '`DeviceTests.Runners`', "``$app.Runners``")
    , @('tests/DeviceTests/DeviceTests.Runners/README.md', '`DeviceTests.Runners.SourceGen`', "``$app.Runners.SourceGen``")
    , @('tests/DeviceTests/DeviceTests.Runners/README.md', '`DeviceTests.Shared`', "``$app.Shared``")
    , @('tests/DeviceTests/DeviceTests.Runners/README.md', '| `DeviceTests.Runners/`', "| ``$app.Runners/``")
    , @('tests/DeviceTests/DeviceTests.Runners/README.md', '| `DeviceTests.Runners.SourceGen/`', "| ``$app.Runners.SourceGen/``")
    , @('tests/DeviceTests/DeviceTests.Runners/README.md', '`../Directory.Build.props` and `.targets`', "``$app.Runners.props`` and ``.targets``")
    , @('tests/DeviceTests/DeviceTests.Runners/README.md', '../DeviceTests.Shared/', "../$app.Shared/")
    , @('tests/DeviceTests/DeviceTests.Runners/README.md', '`DeviceTests.Runners.csproj`', "``$app.Runners.csproj``")
    , @('tests/DeviceTests/DeviceTests.Runners/README.md', '../.config/dotnet-tools.json', "../$app/.config/dotnet-tools.json")
)

# What only the layer's layout has. 'src/Core/tests/DeviceTests...' is a path of dotnet/maui.
$layerPathPattern = '(?<!src/\w+/)tests[\\/]DeviceTests(?![.\w])|MyApp\.DeviceTests'
# Relative paths between the device test folders. Files elsewhere in the repo use such paths for the repo's own files.
$layerRelativePathPattern = '\.\.[\\/](DeviceTests\.|Directory\.Build|Directory\.Packages|NuGet\.config|\.config[\\/]|LICENSE-CommunityToolkit)'

function Stop-WithMessage([string] $message) {
    [Console]::Error.WriteLine($message)
    exit 2
}

# One character per byte, so that byte order marks, line endings and other encodings come back as they were.
function Read-Bytes([string] $path) { [Text.Encoding]::Latin1.GetString([IO.File]::ReadAllBytes("$repoRoot/$path")) }
function Write-Bytes([string] $path, [string] $content) { [IO.File]::WriteAllBytes("$repoRoot/$path", [Text.Encoding]::Latin1.GetBytes($content)) }

function Get-MovedPath([string] $path, [int] $from, [int] $to) {
    $best = $null
    foreach ($move in $moves) {
        $isMatch = $move[$from].EndsWith('/') ? $path.StartsWith($move[$from], [StringComparison]::Ordinal) : $path -ceq $move[$from]
        if ($isMatch -and ($null -eq $best -or $move[$from].Length -gt $best[$from].Length)) { $best = $move }
    }
    if ($null -eq $best) { return $null }
    $best[$to] + $path.Substring($best[$from].Length)
}

function Convert-Text([string] $layerPath, [string] $content, [int] $from, [int] $to) {
    $rows = @($texts | Where-Object { $layerPath -clike $_[0] } | Sort-Object { $_[$from].Length } -Descending)
    if ($rows.Count -eq 0) { return $content }
    $replacements = [Collections.Generic.Dictionary[string, string]]::new([StringComparer]::Ordinal)
    foreach ($row in $rows) { $replacements.Add($row[$from], $row[$to]) }
    $pattern = @($rows | ForEach-Object { [regex]::Escape($_[$from]) }) -join '|'
    [regex]::Replace($content, $pattern, { param($match) $replacements[$match.Value] })
}

$repoRoot = git -C $PSScriptRoot rev-parse --show-toplevel
if ($LASTEXITCODE) { Stop-WithMessage 'This folder is not in a git repo.' }

$tracked = @(git -C $repoRoot -c core.quotePath=false ls-files | Select-Object -Unique)
$layerFiles = @($tracked | Where-Object { $_ -clike 'tests/DeviceTests/*' })
$ourFiles = @($tracked | Where-Object { $_ -clike "src/$app/*" -or $_ -clike "src/$app.*" })
if ($layerFiles -and $ourFiles) {
    Stop-WithMessage "The device tests are in tests/DeviceTests and in src. If apply.ps1 just added the files in tests/DeviceTests, undo that with 'git reset --hard', run this script with '-To layer' and then apply.ps1 again.`n$(($layerFiles | Select-Object -First 10) -join "`n")"
}
if (!$layerFiles -and !$ourFiles) { Stop-WithMessage 'This repo has no device tests.' }

$isThere = $To -eq 'src' ? [bool]$ourFiles : [bool]$layerFiles
# The columns of both tables: 0 is the layer, 1 is this repo. In $texts they come after the path of the file.
$here = $To -eq 'src' ? 0 : 1
$there = 1 - $here
$current = $isThere ? $there : $here

$textPaths = @($texts | ForEach-Object { $_[0] } | Where-Object { $_ -notlike 'tests/DeviceTests/*' } | Select-Object -Unique)
$deviceTestPaths = @($layerFiles) + @($ourFiles) + $textPaths + @($tracked | Where-Object { $_ -clike 'eng/devices/*' }) | Select-Object -Unique
# A layer update can add a workflow or a rules file that names its own layout.
$scope = @($deviceTestPaths) + @($tracked | Where-Object { $_ -clike '.github/*' }) | Select-Object -Unique
$problems = [Collections.Generic.List[string]]::new()

$plan = foreach ($path in $scope) {
    if ($path -cnotin $tracked) { $problems.Add("$path  is missing. The layer removed or renamed it, or this repo did: change the tables in this script."); continue }
    $isMoved = $path -cin $layerFiles -or $path -cin $ourFiles
    $otherPath = $isMoved ? (Get-MovedPath $path $current (1 - $current)) : $path
    if (!$otherPath) { $problems.Add("$path  has no place in `$moves. Add a row for it."); continue }
    $layerPath = $current -eq 0 ? $path : $otherPath
    $content = Read-Bytes $path
    $otherContent = Convert-Text $layerPath $content ($current + 1) (2 - $current)
    if ((Convert-Text $layerPath $otherContent (2 - $current) ($current + 1)) -cne $content) { $problems.Add("$path  would not come back as it is. It already has a text of the other layout: change that text or the rows in `$texts.") }
    if ((Get-MovedPath $otherPath (1 - $current) $current) -cne $path -and $isMoved) { $problems.Add("$path  would not come back from $otherPath. Change `$moves.") }
    $ourContent = $current -eq 0 ? $otherContent : $content
    $ourPath = $current -eq 0 ? $otherPath : $path
    $layerOnlyPattern = $path -cin $deviceTestPaths ? "$layerPathPattern|$layerRelativePathPattern" : $layerPathPattern
    foreach ($match in [regex]::Matches($ourContent, $layerOnlyPattern)) {
        $line = $ourContent.Substring(0, $match.Index).Split("`n").Count
        $problems.Add("$($ourPath):$line  still has '$($match.Value)' of the layer's layout. Add a row to `$texts.")
    }
    [pscustomobject]@{ Path = $path; LayerPath = $layerPath; OtherPath = $otherPath; Content = $content; OtherContent = $otherContent }
}

foreach ($row in $texts) {
    # A test app's file may go: the app belongs to this repo.
    $files = @($plan | Where-Object { $_.LayerPath -clike $row[0] })
    if (!@($files | Where-Object { $_.Content.Contains($row[$current + 1], [StringComparison]::Ordinal) })) {
        $problems.Add("$($row[0])  has no '$($row[$current + 1])'. The layer or this repo changed that line: change the row in `$texts.")
    }
}
foreach ($group in @($plan | Group-Object OtherPath -CaseSensitive:$false | Where-Object Count -gt 1)) {
    $problems.Add("$($group.Name)  would get $($group.Count) files: $($group.Group.Path -join ', ')")
}
if (!$isThere) {
    foreach ($file in @($plan | Where-Object { $_.Path -cne $_.OtherPath })) {
        # Such a file is ignored by git, or the status check below would name it. The move would stop halfway at it.
        if (Test-Path -LiteralPath "$repoRoot/$($file.OtherPath)") { $problems.Add("$($file.OtherPath)  exists already, and $($file.Path) would move there. Delete or rename it.") }
    }
}
if ($problems.Count) { Stop-WithMessage "Nothing was changed.`n$($problems -join "`n")" }

if ($isThere) { "Nothing to do: the device tests are already in $($To -eq 'src' ? 'src' : 'tests/DeviceTests'), and every text matches."; exit 0 }

# 'git add' below would stage an edit that somebody hasn't staged, and a new file would stay behind.
$unstaged = @(git -C $repoRoot -c core.quotePath=false status --porcelain -- 'tests/DeviceTests' "src/$app*" 'eng/devices' $textPaths | Where-Object { $_[1] -ne ' ' })
if ($unstaged) { Stop-WithMessage "Stage or undo these first. Nothing was changed.`n$($unstaged -join "`n")" }

$changed = @($plan | Where-Object { $_.Path -cne $_.OtherPath -or $_.Content -cne $_.OtherContent })
$isWriting = $true
foreach ($file in $changed) {
    if ($file.Path -cne $file.OtherPath) {
        New-Item -ItemType Directory -Force (Split-Path "$repoRoot/$($file.OtherPath)") | Out-Null
        # A move keeps the file's permissions.
        Move-Item -LiteralPath "$repoRoot/$($file.Path)" -Destination "$repoRoot/$($file.OtherPath)"
    }
    if ($file.Content -cne $file.OtherContent) { Write-Bytes $file.OtherPath $file.OtherContent }
}

# -f: .gitignore matches Properties/launchSettings.json, which is tracked.
(@($changed.Path) + @($changed.OtherPath) | Select-Object -Unique) -join "`n" | git -C $repoRoot -c core.safecrlf=false add -A -f --pathspec-from-file=-
if ($LASTEXITCODE) { Stop-WithMessage "The files were moved but git didn't stage them. Check 'git status'." }

# git doesn't see empty folders, but they would stay and look like a second set of projects. Folders with build output stay.
$emptiedFolders = @($changed | Where-Object { $_.Path -cne $_.OtherPath } | ForEach-Object {
        for ($folder = Split-Path $_.Path; $folder; $folder = Split-Path $folder) { $folder }
    } | Sort-Object -Unique | Sort-Object Length -Descending)
foreach ($folder in $emptiedFolders) {
    $fullPath = "$repoRoot/$folder"
    if ((Test-Path -LiteralPath $fullPath) -and !(Get-ChildItem -LiteralPath $fullPath -Force | Select-Object -First 1)) { Remove-Item -LiteralPath $fullPath -Force }
}

"Moved $(@($changed | Where-Object { $_.Path -cne $_.OtherPath }).Count) files to $($To -eq 'src' ? 'src' : 'tests/DeviceTests') and changed the text of $(@($changed | Where-Object { $_.Content -cne $_.OtherContent }).Count). The changes are staged."
exit 0
