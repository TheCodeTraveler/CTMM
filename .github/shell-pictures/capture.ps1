param([string]$Output)

$ErrorActionPreference = 'Stop'
New-Item -ItemType Directory -Force $Output | Out-Null
$Output = (Resolve-Path $Output).Path

Add-Type -AssemblyName System.Drawing, System.Windows.Forms, UIAutomationClient, UIAutomationTypes, WindowsBase
Add-Type @'
using System;
using System.Runtime.InteropServices;
public static class Native {
    [StructLayout(LayoutKind.Sequential)] public struct Rect { public int Left, Top, Right, Bottom; }
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr window, int command);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr window);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);
    [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] public static extern void mouse_event(uint flags, int x, int y, int data, IntPtr extra);
    [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr window, int attribute, out Rect rect, int size);
}
'@
[Native]::SetProcessDPIAware() | Out-Null

try { Set-DisplayResolution -Width 1920 -Height 1080 -Force } catch { Write-Host "Set-DisplayResolution failed: $_" }
Start-Sleep 3
"screen: $([System.Windows.Forms.Screen]::PrimaryScreen.Bounds)" | Tee-Object "$Output/info.txt"

$exe = Get-ChildItem samples/CommunityToolkit.Maui.Markup.Sample/bin/Release -Recurse -Filter CommunityToolkit.Maui.Markup.Sample.exe | Select-Object -First 1
if (-not $exe) { throw 'no exe' }

function Save-Picture($path, $x, $y, $width, $height) {
    $bitmap = [System.Drawing.Bitmap]::new($width, $height)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.CopyFromScreen($x, $y, 0, 0, $bitmap.Size)
    $bitmap.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $graphics.Dispose()
    $bitmap.Dispose()
}

function Get-WindowBounds($window) {
    $rect = New-Object Native+Rect
    [Native]::DwmGetWindowAttribute($window, 9, [ref]$rect, 16) | Out-Null
    $rect
}

function Get-Texts($window) {
    $root = [System.Windows.Automation.AutomationElement]::FromHandle($window)
    $condition = [System.Windows.Automation.PropertyCondition]::new(
        [System.Windows.Automation.AutomationElement]::ControlTypeProperty, [System.Windows.Automation.ControlType]::Text)
    foreach ($element in $root.FindAll([System.Windows.Automation.TreeScope]::Descendants, $condition)) {
        $bounds = $element.Current.BoundingRectangle
        if (-not $element.Current.IsOffscreen -and -not $bounds.IsEmpty) {
            [pscustomobject]@{ name = $element.Current.Name; x = $bounds.X; y = $bounds.Y; width = $bounds.Width; height = $bounds.Height }
        }
    }
}

function Save-Window($window, $name) {
    $rect = Get-WindowBounds $window
    Save-Picture "$Output/$name.png" $rect.Left $rect.Top ($rect.Right - $rect.Left) ($rect.Bottom - $rect.Top)
    $texts = @(Get-Texts $window)
    @{ window = @{ x = $rect.Left; y = $rect.Top }; texts = $texts } | ConvertTo-Json -Depth 4 | Set-Content "$Output/$name.json"
}

function Set-WindowSize($window, $width, $height) {
    [Native]::ShowWindow($window, 9) | Out-Null
    [Native]::SetWindowPos($window, [IntPtr](-1), 0, 0, $width, $height, 0x0040) | Out-Null
    [Native]::SetForegroundWindow($window) | Out-Null
    Start-Sleep 4
}

function Move-CursorAway { [Native]::SetCursorPos(1900, 500) | Out-Null }

function Get-Elements($app) {
    $condition = [System.Windows.Automation.PropertyCondition]::new([System.Windows.Automation.AutomationElement]::ProcessIdProperty, $app.Id)
    foreach ($top in [System.Windows.Automation.AutomationElement]::RootElement.FindAll([System.Windows.Automation.TreeScope]::Children, $condition)) {
        $top
        $top.FindAll([System.Windows.Automation.TreeScope]::Descendants, [System.Windows.Automation.Condition]::TrueCondition)
    }
}

function Save-Elements($app, $name) {
    Get-Elements $app | ForEach-Object {
        $current = $_.Current
        "$($current.ControlType.ProgrammaticName)`t$($current.AutomationId)`t$($current.Name)`t$($current.IsEnabled)`t$($current.IsOffscreen)`t$($current.BoundingRectangle)"
    } | Set-Content "$Output/$name.elements.txt"
}

function Invoke-Click($element) {
    $bounds = $element.Current.BoundingRectangle
    [Native]::SetCursorPos([int]($bounds.X + $bounds.Width / 2), [int]($bounds.Y + $bounds.Height / 2)) | Out-Null
    Start-Sleep -Milliseconds 300
    [Native]::mouse_event(0x0002, 0, 0, 0, [IntPtr]::Zero)
    Start-Sleep -Milliseconds 80
    [Native]::mouse_event(0x0004, 0, 0, 0, [IntPtr]::Zero)
    Start-Sleep 1
}

$script:failures = @()
$script:number = 0

# Out-Host, because text left in the pipeline becomes part of the calling function's return value
function Write-Info($text) { "$theme $text" | Tee-Object -Append "$Output/info.txt" | Out-Host }

function Save-State($name) {
    Move-CursorAway
    Start-Sleep 1
    try { Save-Window $window "$theme-$name" } catch { Write-Info "no picture for ${name}: $_" }
    try { Save-Elements $app "$theme-$name" } catch { Write-Info "no elements for ${name}: $_" }
}

function Invoke-Step($name, [scriptblock]$action) {
    try {
        if ($app.HasExited) { throw "the app has exited with code $($app.ExitCode)" }
        & $action
        Start-Sleep 2
        if ($app.HasExited) { throw "the app has exited with code $($app.ExitCode)" }
        Write-Info "OK: $name"
    }
    catch {
        $script:failures += "$theme ${name}: $_"
        Write-Info "FAILED: ${name}: $_"
    }
    if (-not $app.HasExited) { Save-State $name }
}

function Find-Elements([scriptblock]$isMatch) {
    Get-Elements $app |
        Where-Object { -not $_.Current.IsOffscreen -and -not $_.Current.BoundingRectangle.IsEmpty } |
        Where-Object $isMatch |
        Sort-Object { $_.Current.BoundingRectangle.Y }, { $_.Current.BoundingRectangle.X }
}

function Wait-Element([scriptblock]$isMatch, $description, $seconds = 20) {
    $deadline = (Get-Date).AddSeconds($seconds)
    while ((Get-Date) -lt $deadline) {
        # UI Automation throws for an element that goes away while the page changes
        try { $found = Find-Elements $isMatch | Select-Object -First 1 } catch { $found = $null }
        if ($found) { return $found }
        Start-Sleep 1
    }
    throw "not found: $description"
}

function Invoke-ClickOn([scriptblock]$isMatch, $description) {
    $element = Wait-Element $isMatch $description
    $script:number++
    try { Save-Elements $app ("{0}-before-click-{1:d2}" -f $theme, $script:number) } catch { Write-Info "no elements before the click: $_" }
    Write-Info "click $($script:number): $description ($($element.Current.ControlType.ProgrammaticName), $($element.Current.AutomationId), $($element.Current.BoundingRectangle))"
    Invoke-Click $element
}

function Invoke-Button($name) {
    # The window's own close button has the same name as the button on the page
    Invoke-ClickOn { $_.Current.Name -eq $name -and $_.Current.AutomationId -ne "Close" -and $_.Current.ControlType -eq [System.Windows.Automation.ControlType]::Button } "the button $name"
}

# A tab has the same name as the title above its page, so the text elements come last
function Invoke-Tab($name) {
    $isItem = { $_.Current.Name -eq $name -and $_.Current.ControlType -in [System.Windows.Automation.ControlType]::ListItem, [System.Windows.Automation.ControlType]::TabItem }
    if (-not (Find-Elements $isItem | Select-Object -First 1)) { $isItem = { $_.Current.Name -eq $name } }
    Invoke-ClickOn $isItem "the tab $name"
}

function Find-SearchBox { Wait-Element { $_.Current.ControlType -eq [System.Windows.Automation.ControlType]::Edit } "the search box" }

function Invoke-SearchBox {
    Find-SearchBox | Out-Null
    Invoke-ClickOn { $_.Current.ControlType -eq [System.Windows.Automation.ControlType]::Edit } "the search box"
}

# The results are a popup under the search box, and a story's title is also in the list behind it
function Invoke-FirstResult {
    $bounds = (Find-SearchBox).Current.BoundingRectangle
    [Native]::SetCursorPos([int]($bounds.X + 100), [int]($bounds.Bottom + 28)) | Out-Null
    Start-Sleep -Milliseconds 500
    [Native]::mouse_event(0x0002, 0, 0, 0, [IntPtr]::Zero)
    Start-Sleep -Milliseconds 80
    [Native]::mouse_event(0x0004, 0, 0, 0, [IntPtr]::Zero)
    Start-Sleep 6
}

# A word of the first story that has a link, so that picking the result opens the article
function Get-StoryWord {
    $title = Find-Elements { $_.Current.ControlType -eq [System.Windows.Automation.ControlType]::Text -and $_.Current.Name.Length -gt 25 -and $_.Current.Name -notmatch "HN:| Points by " } | Select-Object -First 1
    if (-not $title) { throw "no story title on screen" }
    $word = $title.Current.Name -split '[^A-Za-z]+' | Where-Object { $_.Length -gt 4 } | Select-Object -First 1
    if (-not $word) { throw "no word in '$($title.Current.Name)'" }
    Write-Info "searching for '$word' from '$($title.Current.Name)'"
    $word
}

function Wait-News {
    Wait-Element { $_.Current.ControlType -eq [System.Windows.Automation.ControlType]::Text -and $_.Current.Name -match " Points by " } "a story" 60 | Out-Null
}

function Start-Sample {
    $script:app = Start-Process $exe.FullName -PassThru
    $deadline = (Get-Date).AddSeconds(120)
    while ($script:app.MainWindowHandle -eq 0) {
        if ($script:app.HasExited -or (Get-Date) -gt $deadline) { throw "no window (exited: $($script:app.HasExited))" }
        Start-Sleep 1
        $script:app.Refresh()
    }
    $script:window = $script:app.MainWindowHandle
    Set-WindowSize $script:window 900 1040
    Start-Sleep 8
}

function Stop-Sample {
    if ($script:app -and -not $script:app.HasExited) { Stop-Process -Id $script:app.Id -Force }
    $script:app = $null
    Start-Sleep 3
}

function Set-Theme($name) {
    Set-ItemProperty -Path HKCU:\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize -Name AppsUseLightTheme -Value ([int]($name -eq "light")) -Type DWord
}

function Invoke-Flow {
    Invoke-Step "01-news" { Wait-News }
    Invoke-Step "02-search-box" { Invoke-SearchBox }
    Invoke-Step "03-results" { $script:word = Get-StoryWord; [System.Windows.Forms.SendKeys]::SendWait($script:word) }
    Invoke-Step "04-article" {
        Invoke-FirstResult
        $back = Wait-Element { $_.Current.AutomationId -eq "NavigationViewBackButton" } "the back button"
        Write-Info "back button name on the article page: '$($back.Current.Name)' help text: '$($back.Current.HelpText)' enabled: $($back.Current.IsEnabled)"
    }
    Invoke-Step "05-back" { Invoke-ClickOn { $_.Current.AutomationId -eq "NavigationViewBackButton" } "the back button"; Start-Sleep 2; Wait-News }
    Invoke-Step "06-second-search" {
        Invoke-SearchBox
        [System.Windows.Forms.SendKeys]::SendWait("^a{DEL}")
        Start-Sleep 1
        [System.Windows.Forms.SendKeys]::SendWait($script:word)
    }
    Invoke-Step "07-second-article" {
        Invoke-FirstResult
        Wait-Element { $_.Current.AutomationId -eq "NavigationViewBackButton" } "the back button" | Out-Null
    }
    Invoke-Step "08-back-again" { Invoke-ClickOn { $_.Current.AutomationId -eq "NavigationViewBackButton" } "the back button"; Start-Sleep 2; Wait-News }
    Invoke-Step "09-settings" { Invoke-Tab "Settings"; Wait-Element { $_.Current.Name -eq "Top Stories To Fetch" } "the settings page" | Out-Null }
}

function Invoke-Probe($group) {
    $env:SHELL_PROBE = $group
    try {
        Start-Sample
        Invoke-Step $group {
            if ($group -like "back-*") {
                $back = Wait-Element { $_.Current.AutomationId -eq "NavigationViewBackButton" } "the back button"
                Write-Info "${group}: back button name '$($back.Current.Name)' help text '$($back.Current.HelpText)'"
            }
        }
        if ($group -like "search-clear-*") {
            Invoke-Step "$group-typed" { Invoke-SearchBox; [System.Windows.Forms.SendKeys]::SendWait("typed") }
        }
        if ($group -in "search-collapsible", "search-expanded") {
            Invoke-Step "$group-scrolled" {
                $rect = Get-WindowBounds $window
                [Native]::SetCursorPos([int](($rect.Left + $rect.Right) / 2), [int](($rect.Top + $rect.Bottom) / 2)) | Out-Null
                foreach ($turn in 1..8) { [Native]::mouse_event(0x0800, 0, 0, -120, [IntPtr]::Zero); Start-Sleep -Milliseconds 150 }
                Start-Sleep 2
            }
        }
    }
    catch { $script:failures += "$theme ${group}: $_"; Write-Info "FAILED: ${group}: $_" }
    Stop-Sample
    $env:SHELL_PROBE = $null
}

try {
    foreach ($theme in "light", "dark") {
        Set-Theme $theme
        try { Start-Sample; Invoke-Flow }
        catch { $script:failures += "$theme run: $_"; Write-Info "FAILED: run: $_" }
        Stop-Sample
    }

    $theme = "probe"
    Set-Theme "light"
    $groups = "badges",
        "flyout-control", "flyout-item-width-backdrop", "flyout-item-height", "flyout-shell-width-backdrop",
        "back-control", "back-override",
        "search-clear-control", "search-clear-icons", "search-keyboard-control", "search-keyboard",
        "search-query-icon-control", "search-query-icon-file", "search-query-icon-font",
        "search-expanded", "search-collapsible"
    foreach ($group in $groups) { Invoke-Probe $group }
}
finally {
    if ($script:failures) {
        Get-WinEvent -FilterHashtable @{ LogName = "Application"; Level = 1, 2; StartTime = (Get-Date).AddMinutes(-30) } -ErrorAction SilentlyContinue |
            Format-List TimeCreated, ProviderName, Id, Message | Out-String -Width 300 | Set-Content "$Output/eventlog.txt"
        Save-Picture "$Output/desktop.png" 0 0 ([System.Windows.Forms.Screen]::PrimaryScreen.Bounds.Width) ([System.Windows.Forms.Screen]::PrimaryScreen.Bounds.Height)
    }
}

if ($script:failures) { throw "$($script:failures.Count) steps failed:`n$($script:failures -join [Environment]::NewLine)" }
