# Runs the probe once under each CollectionView handler. Usage: run-windows.ps1 -Output <folder>
# Exits non-zero when a scenario failed (the control fails when Markup doesn't throw) or the app died.
param(
    [string]$Output = 'results',
    [string]$Exe,
    # .NET MAUI's default Windows CollectionView handler (CollectionViewHandler2) and the older one
    [string[]]$Handlers = @('default', 'CollectionViewHandler'),
    [int]$TimeoutMinutes = 10)

$ErrorActionPreference = 'Stop'
New-Item -ItemType Directory -Force $Output | Out-Null
$Output = (Resolve-Path $Output).Path

if (-not $Exe) {
    $Exe = (Get-ChildItem "$PSScriptRoot/bin/Release" -Recurse -Filter WrongBindingContextProbe.exe | Select-Object -First 1).FullName
}
if (-not $Exe) { throw 'WrongBindingContextProbe.exe was not built' }

function Invoke-Launch($handler, $folder, $scenarios) {
    New-Item -ItemType Directory -Force $folder | Out-Null
    Remove-Item "$folder/done", "$folder/log.txt", "$folder/attempted.txt", "$folder/verdict.json" -ErrorAction SilentlyContinue

    $env:PROBE_HANDLER = $handler
    $env:PROBE_OUTPUT = $folder
    $env:PROBE_SCENARIOS = $scenarios -join ','

    $started = Get-Date
    $app = Start-Process $Exe -PassThru -RedirectStandardOutput "$folder/stdout.txt" -RedirectStandardError "$folder/stderr.txt"
    $null = $app.Handle

    while (-not (Test-Path "$folder/done") -and -not $app.HasExited -and ((Get-Date) - $started).TotalMinutes -lt $TimeoutMinutes) {
        Start-Sleep -Milliseconds 500
    }

    $isHung = -not $app.WaitForExit(30000)
    if ($isHung) {
        Stop-Process -Id $app.Id -Force
        $app.WaitForExit()
    }

    Get-Content "$folder/log.txt" -ErrorAction SilentlyContinue | Out-Host

    $verdict = (Test-Path "$folder/done") ? (Get-Content "$folder/done" -Raw).Trim() : 'no done file'
    Write-Host ("{0}: {1}, exit code 0x{2:X8}{3}" -f $folder, $verdict, $app.ExitCode, ($isHung ? ', killed' : ''))

    if ($verdict -eq 'no done file') {
        Get-Content "$folder/stderr.txt" -ErrorAction SilentlyContinue | Out-Host
        if ($IsWindows) {
            Get-WinEvent -FilterHashtable @{ LogName = 'Application'; Level = 1, 2; StartTime = $started } -ErrorAction SilentlyContinue |
                Format-List TimeCreated, ProviderName, Id, Message | Out-String -Width 300 | Tee-Object "$folder/eventlog.txt" | Out-Host
        }
    }

    return $verdict -eq 'passed' -and $app.ExitCode -eq 0
}

# After the app dies in a scenario, the ones it never started run in a new process, so one crash doesn't hide the others
function Invoke-Handler($handler) {
    $folder = "$Output/$handler"
    $scenarios = @()
    $isPassed = $true
    while ($true) {
        if (-not (Invoke-Launch $handler $folder $scenarios)) { $isPassed = $false }
        if (Test-Path "$folder/done") { break }
        if (-not (Test-Path "$folder/verdict.json") -or -not (Test-Path "$folder/attempted.txt")) { break }

        $attempted = @(Get-Content "$folder/attempted.txt")
        $scenarios = @((Get-Content "$folder/verdict.json" -Raw | ConvertFrom-Json).scenarios.name | Where-Object { $_ -notin $attempted })
        if (-not $scenarios) { break }
        $folder = "$folder/after-crash"
    }

    return $isPassed
}

$failed = @($Handlers | Where-Object { -not (Invoke-Handler $_) })
if ($failed) {
    Write-Host "FAILED under: $($failed -join ', ')"
    exit 1
}

Write-Host 'PASSED'
