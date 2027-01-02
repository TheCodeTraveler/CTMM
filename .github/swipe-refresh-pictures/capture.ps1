param([string]$Output)

$ErrorActionPreference = 'Stop'
New-Item -ItemType Directory -Force $Output | Out-Null
$Output = (Resolve-Path $Output).Path
$started = Get-Date

Add-Type -AssemblyName System.Drawing, System.Windows.Forms, UIAutomationClient, UIAutomationTypes, WindowsBase
Add-Type @'
using System;
using System.Runtime.InteropServices;
using System.Threading;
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

public static class Touch {
    [StructLayout(LayoutKind.Sequential)] struct Point { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] struct PointerInfo {
        public uint pointerType, pointerId, frameId, pointerFlags;
        public IntPtr sourceDevice, hwndTarget;
        public Point ptPixelLocation, ptHimetricLocation, ptPixelLocationRaw, ptHimetricLocationRaw;
        public uint dwTime, historyCount;
        public int inputData;
        public uint dwKeyStates;
        public ulong performanceCount;
        public int buttonChangeType;
    }
    [StructLayout(LayoutKind.Sequential)] struct PointerTouchInfo {
        public PointerInfo pointerInfo;
        public uint touchFlags, touchMask;
        public Native.Rect rcContact, rcContactRaw;
        public uint orientation, pressure;
    }

    [DllImport("user32.dll", SetLastError = true)] static extern bool InitializeTouchInjection(uint maxCount, uint mode);
    [DllImport("user32.dll", SetLastError = true)] static extern bool InjectTouchInput(uint count, [In] PointerTouchInfo[] contacts);

    const uint InRange = 0x2, InContact = 0x4, Down = 0x10000, Update = 0x20000, Released = 0x40000;

    static readonly object gate = new object();
    static int x, y, failures;
    static volatile bool isHeld;
    static Thread keepAlive;

    public static string LastError = "";
    public static bool IsHeld { get { return isHeld; } }
    public static int Failures { get { return failures; } }

    public static bool Initialize() {
        bool isInitialized = InitializeTouchInjection(1, 3);
        if (!isInitialized) LastError = "InitializeTouchInjection error " + Marshal.GetLastWin32Error();
        return isInitialized;
    }

    static void Inject(uint flags) {
        var contact = new PointerTouchInfo();
        contact.pointerInfo.pointerType = 2;
        contact.pointerInfo.pointerFlags = flags;
        contact.pointerInfo.ptPixelLocation.X = x;
        contact.pointerInfo.ptPixelLocation.Y = y;
        contact.touchMask = 7;
        contact.orientation = 90;
        contact.pressure = 512;
        contact.rcContact.Left = x - 2;
        contact.rcContact.Right = x + 2;
        contact.rcContact.Top = y - 2;
        contact.rcContact.Bottom = y + 2;
        if (!InjectTouchInput(1, new[] { contact })) {
            failures++;
            LastError = "InjectTouchInput error " + Marshal.GetLastWin32Error() + ", flags " + flags + ", failures " + failures;
        }
    }

    public static void Press(int atX, int atY) {
        lock (gate) {
            x = atX;
            y = atY;
            Inject(Down | InRange | InContact);
        }
        isHeld = true;
        // Windows cancels a contact that gets no frames, also while the script takes a picture
        keepAlive = new Thread(() => {
            while (isHeld) {
                Thread.Sleep(15);
                lock (gate) { if (isHeld) Inject(Update | InRange | InContact); }
            }
        });
        keepAlive.Start();
    }

    public static void Move(int toX, int toY, int steps) {
        int fromX = x, fromY = y;
        for (int i = 1; i <= steps; i++) {
            lock (gate) {
                x = fromX + (toX - fromX) * i / steps;
                y = fromY + (toY - fromY) * i / steps;
                Inject(Update | InRange | InContact);
            }
            Thread.Sleep(20);
        }
    }

    public static void Release() {
        lock (gate) { isHeld = false; }
        keepAlive.Join();
        lock (gate) { Inject(Released); }
    }
}
'@
[Native]::SetProcessDPIAware() | Out-Null

function Write-Info($line) { "$line" | Tee-Object -Append "$Output/info.txt" }

try { Set-DisplayResolution -Width 1920 -Height 1080 -Force } catch { Write-Host "Set-DisplayResolution failed: $_" }
Start-Sleep 3
Write-Info "screen: $([System.Windows.Forms.Screen]::PrimaryScreen.Bounds)"
Write-Info "Windows: $([Environment]::OSVersion.VersionString)"

$exe = Get-ChildItem samples/CommunityToolkit.Maui.Markup.Sample/bin/Release -Recurse -Filter CommunityToolkit.Maui.Markup.Sample.exe | Select-Object -First 1
if (-not $exe) { throw 'no exe' }

$env:PICTURES_FOLDER = $Output
$control = Join-Path $Output 'control'
New-Item -ItemType Directory -Force $control | Out-Null

function Save-Picture($path, $x, $y, $width, $height) {
    $bitmap = [System.Drawing.Bitmap]::new($width, $height)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.CopyFromScreen($x, $y, 0, 0, $bitmap.Size)
    $bitmap.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $graphics.Dispose()
    $bitmap.Dispose()
}

function Get-WindowBounds {
    $rect = New-Object Native+Rect
    [Native]::DwmGetWindowAttribute($window, 9, [ref]$rect, 16) | Out-Null
    $rect
}

function Save-Window($name) {
    $rect = Get-WindowBounds
    Save-Picture "$Output/$name-$theme.png" $rect.Left $rect.Top ($rect.Right - $rect.Left) ($rect.Bottom - $rect.Top)
}

function Send-Command($command) {
    $reply = Join-Path $control 'reply.txt'
    Remove-Item $reply -ErrorAction SilentlyContinue
    Set-Content (Join-Path $control 'command.tmp') $command
    Move-Item (Join-Path $control 'command.tmp') (Join-Path $control 'command.txt') -Force
    $deadline = (Get-Date).AddSeconds(30)
    while (-not (Test-Path $reply)) {
        if ($app.HasExited) { throw "the app exited with code $($app.ExitCode) during '$command'" }
        if ((Get-Date) -gt $deadline) { throw "no reply to '$command'" }
        Start-Sleep -Milliseconds 50
    }
    $text = Get-Content $reply -Raw
    if ($text -match '^(FAILED|not on|unknown command)') { throw "'$command': $text" }
    $text
}

# A state dump is only evidence: it never fails a scene
function Save-State($name) {
    try {
        $state = Send-Command 'state'
        $state | Set-Content "$Output/$name-$theme.state.txt"
        $state
    }
    catch {
        Write-Info "$theme no state for ${name}: $_" | Out-Null
        ''
    }
}

function Get-Elements {
    $condition = [System.Windows.Automation.PropertyCondition]::new([System.Windows.Automation.AutomationElement]::ProcessIdProperty, $app.Id)
    foreach ($top in [System.Windows.Automation.AutomationElement]::RootElement.FindAll([System.Windows.Automation.TreeScope]::Children, $condition)) {
        $top
        $top.FindAll([System.Windows.Automation.TreeScope]::Descendants, [System.Windows.Automation.Condition]::TrueCondition)
    }
}

function Save-Elements($name) {
    Get-Elements | ForEach-Object {
        $current = $_.Current
        "$($current.ControlType.ProgrammaticName)`t$($current.AutomationId)`t$($current.Name)`t$($current.IsEnabled)`t$($current.IsOffscreen)`t$($current.BoundingRectangle)"
    } | Set-Content "$Output/$name-$theme.elements.txt"
}

function Find-Element([scriptblock]$isMatch) {
    Get-Elements | Where-Object { -not $_.Current.IsOffscreen -and -not $_.Current.BoundingRectangle.IsEmpty } | Where-Object $isMatch | Select-Object -First 1
}

function Wait-Element([scriptblock]$isMatch, $description, $seconds = 45) {
    $deadline = (Get-Date).AddSeconds($seconds)
    while ((Get-Date) -lt $deadline) {
        $found = Find-Element $isMatch
        if ($found) { return $found }
        Start-Sleep 1
    }
    throw "not found: $description"
}

function Invoke-Click($element, $settleMilliseconds = 1000) {
    $bounds = $element.Current.BoundingRectangle
    [Native]::SetCursorPos([int]($bounds.X + $bounds.Width / 2), [int]($bounds.Y + $bounds.Height / 2)) | Out-Null
    Start-Sleep -Milliseconds 300
    [Native]::mouse_event(0x0002, 0, 0, 0, [IntPtr]::Zero)
    Start-Sleep -Milliseconds 80
    [Native]::mouse_event(0x0004, 0, 0, 0, [IntPtr]::Zero)
    Start-Sleep -Milliseconds $settleMilliseconds
}

function Send-MouseMove($x, $y) {
    $screen = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
    [Native]::mouse_event(0x8001, [int][Math]::Ceiling($x * 65536 / $screen.Width), [int][Math]::Ceiling($y * 65536 / $screen.Height), 0, [IntPtr]::Zero)
}

function Move-CursorAway { [Native]::SetCursorPos(1900, 500) | Out-Null }

function Get-RowPoint($from) {
    $text = Wait-Element { $_.Current.Name -eq $from } "the row of $from"
    $bounds = $text.Current.BoundingRectangle
    $rect = Get-WindowBounds
    @{ x = [int](($rect.Left + $rect.Right) / 2); y = [int]($bounds.Y + $bounds.Height + 8) }
}

function Get-Text($from) { Wait-Element { $_.Current.Name -eq $from } "the text $from" 10 }

function Get-TextLeft($from) { (Get-Text $from).Current.BoundingRectangle.X }

function Get-RowBounds($from) {
    $text = (Get-Text $from).Current.BoundingRectangle
    $y = $text.Y + $text.Height / 2
    $row = Wait-Element {
        $_.Current.ControlType -eq [System.Windows.Automation.ControlType]::ListItem -and
        $_.Current.BoundingRectangle.Top -le $y -and $_.Current.BoundingRectangle.Bottom -ge $y
    } "the list item of $from" 10
    $row.Current.BoundingRectangle
}

function Invoke-Tap($x, $y) {
    [Touch]::Press([int]$x, [int]$y)
    Start-Sleep -Milliseconds 80
    [Touch]::Release()
}

# The row's content moves by the width of the items it shows, which UI Automation can't list
function Open-LeftItems($from, $heldPicture) {
    $row = Get-RowBounds $from
    $closedLeft = Get-TextLeft $from
    $point = Get-RowPoint $from
    [Touch]::Press($point.x - 150, $point.y)
    [Touch]::Move($point.x + 100, $point.y, 25)
    Start-Sleep -Milliseconds 600
    if ($heldPicture) { Save-Window $heldPicture }
    [Touch]::Release()
    Start-Sleep 2
    $shift = (Get-TextLeft $from) - $closedLeft
    Write-Info "$theme swiped $from to the right: its content moved by $shift px" | Out-Null
    @{ row = $row; closedLeft = $closedLeft; shift = $shift }
}

function Write-Shift($from, $closedLeft, $when) {
    $shift = (Get-TextLeft $from) - $closedLeft
    Write-Info "$theme ${when}: the content of $from is $shift px right of its closed position" | Out-Null
}

# The picture shows the title on screen; the state dump adds what WinUI's buttons and .NET MAUI each say
function Save-StarStep($name, $closedLeft, $expectsStarred) {
    Start-Sleep 2
    Save-Window "$name$suffix"
    $state = Save-State "$name$suffix"
    Write-Shift 'Ana Ruiz' $closedLeft "$name$suffix"
    $row = [regex]::Match($state, '(?m)^Row Ana Ruiz: [^\r\n]*').Value
    Write-Info "$theme $name$suffix $row" | Out-Null
    if (($state -match 'Ana Ruiz \(starred\)') -ne $expectsStarred) { throw "${name}: Ana Ruiz starred is not $expectsStarred" }
}

function Test-StarTap {
    Close-Rows 'Ana Ruiz'
    $opened = Open-LeftItems 'Ana Ruiz'
    if ($opened.shift -le 0) { throw 'the row did not open' }
    Save-StarStep 'star-opened' $opened.closedLeft $false
    $row = $opened.row
    # Star is the first of the two items
    $tapX = $row.X + $opened.shift / 4
    $tapY = $row.Y + $row.Height / 2
    $expectsStarred = $false
    $relayoutsBefore = Get-EventCount 'relayout:'
    foreach ($step in 'star-tapped', 'star-tapped-again', 'star-tapped-third') {
        if ((Get-TextLeft 'Ana Ruiz') - $opened.closedLeft -le 40) {
            Write-Info "$theme $step$suffix the row had closed; opening it before the tap"
            Open-LeftItems 'Ana Ruiz' | Out-Null
        }
        $expectsStarred = -not $expectsStarred
        Invoke-Tap $tapX $tapY
        Save-StarStep $step $opened.closedLeft $expectsStarred
    }
    $relayouts = (Get-EventCount 'relayout:') - $relayoutsBefore
    Write-Info "$theme star-tapped$suffix the relayout line ran $relayouts times in 3 taps"
    if ($suffix -and $relayouts -ne 3) { throw "the relayout line ran $relayouts times, not 3" }
    if (-not $suffix -and $relayouts -ne 0) { throw "the relayout line ran on the unchanged page" }
    Close-Rows 'Ana Ruiz'
    Save-Window "star-closed$suffix"
    Open-LeftItems 'Ana Ruiz' | Out-Null
    Save-StarStep 'star-reopened' $opened.closedLeft $true
    Close-Rows 'Ana Ruiz'
}

# A closed row's text starts 16 px inside the row
function Close-Rows($from) {
    Send-Command 'close' | Out-Null
    Start-Sleep 1
    if (-not $from) { return }
    if ((Get-TextLeft $from) - (Get-RowBounds $from).X -le 40) { return }
    Write-Info "$theme Close() from code left $from open; tapping the row" | Out-Null
    $point = Get-RowPoint $from
    Invoke-Tap $point.x $point.y
    Start-Sleep 2
}

function Get-Messages {
    $reply = (Send-Command 'messages').Trim()
    if ($reply -notmatch '^count=(\d+);(.*)$') { throw "unexpected reply: $reply" }
    @($Matches[2] -split '\|' | Where-Object { $_ })
}

function Invoke-FullSwipeLeft($from, $heldPicture) {
    $point = Get-RowPoint $from
    [Touch]::Press($point.x + 300, $point.y)
    [Touch]::Move($point.x - 300, $point.y, 40)
    Start-Sleep -Milliseconds 600
    if ($heldPicture) { Save-Window $heldPicture }
    [Touch]::Release()
    Start-Sleep 3
}

function Get-EventCount($pattern) {
    if (-not (Test-Path "$Output/events.txt")) { return 0 }
    @(Select-String -Path "$Output/events.txt" -Pattern $pattern).Count
}

function Invoke-RefreshClick {
    $button = Wait-Element { $_.Current.Name -eq 'Refresh' -and $_.Current.ControlType -eq [System.Windows.Automation.ControlType]::Button } 'the Refresh toolbar item' 10
    Invoke-Click $button 0
    Move-CursorAway
}

# One failed scene must not lose the pictures of the others
function Invoke-Scene($name, [scriptblock]$takePictures) {
    if ($app.HasExited) {
        Write-Info "$theme $name SKIPPED: the app exited with code $($app.ExitCode)"
        $script:failedScenes++
        return
    }
    $failuresBefore = [Touch]::Failures
    try {
        & $takePictures
        if ($app.HasExited) { throw "the app exited with code $($app.ExitCode)" }
        Write-Info "$theme $name OK"
    }
    catch {
        $script:failedScenes++
        Write-Info "$theme $name FAILED: $_"
        try { Save-Picture "$Output/failed-$name-$theme-desktop.png" 0 0 1920 1080; if (-not $app.HasExited) { Save-Elements "failed-$name" } } catch { Write-Host "no evidence of the failure: $_" }
    }
    finally {
        # A finger left down would spoil every later touch gesture
        if ([Touch]::IsHeld) {
            Write-Info "$theme $name left the finger down; lifting it"
            [Touch]::Release()
            Start-Sleep 2
        }
        $failures = [Touch]::Failures - $failuresBefore
        if ($failures -gt 0) { Write-Info "$theme $name had $failures failed touch frames; last: $([Touch]::LastError)" }
    }
}

function Start-Sample {
    Add-Content "$Output/events.txt" "--- the app starts: $theme$suffix, relayout switch '$env:PICTURES_STAR_RELAYOUT'"
    $script:app = Start-Process $exe.FullName -PassThru -RedirectStandardOutput "$Output/app-$theme$suffix.out.txt" -RedirectStandardError "$Output/app-$theme$suffix.err.txt"
    $null = $app.Handle
    $deadline = (Get-Date).AddSeconds(120)
    while ($app.MainWindowHandle -eq 0) {
        if ($app.HasExited) { throw "no window: the app exited with code $($app.ExitCode)" }
        if ((Get-Date) -gt $deadline) { throw 'no window after 120 seconds' }
        Start-Sleep 1
        $app.Refresh()
    }
    $script:window = $app.MainWindowHandle
    [Native]::ShowWindow($window, 9) | Out-Null
    [Native]::SetWindowPos($window, [IntPtr](-1), 0, 0, 900, 1040, 0x0040) | Out-Null
    [Native]::SetForegroundWindow($window) | Out-Null
    Start-Sleep 14
}

function Stop-Sample {
    if (-not $app.HasExited) { Stop-Process -Id $app.Id -Force }
    Start-Sleep 3
}

$failedScenes = 0
$env:PICTURES_STAR_RELAYOUT = $null
$isTouchReady = [Touch]::Initialize()
Write-Info "touch injection ready: $isTouchReady $([Touch]::LastError)"

try {
    foreach ($theme in 'light', 'dark') {
        Set-ItemProperty -Path HKCU:\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize -Name AppsUseLightTheme -Value ([int]($theme -eq 'light')) -Type DWord
        $suffix = ''
        Start-Sample

        Invoke-Scene 'news-toolbar-item' {
            Save-Window 'news'
            Invoke-Click (Wait-Element { $_.Current.AutomationId -eq 'MoreButton' } 'the toolbar menu button')
            Save-Window 'news-menu'
            Save-Elements 'news-menu'
            Invoke-Click (Wait-Element { $_.Current.Name -eq 'Swipe and Refresh' -and $_.Current.ControlType -ne [System.Windows.Automation.ControlType]::Window } 'the menu item Swipe and Refresh')
            Write-Info "$theme opened the page with its toolbar item"
        }

        Invoke-Scene 'page' {
            if (-not (Find-Element { $_.Current.Name -eq 'Ana Ruiz' })) {
                Start-Sleep 3
                if (-not (Find-Element { $_.Current.Name -eq 'Ana Ruiz' })) {
                    Write-Info "$theme the toolbar item didn't open the page; the harness navigates instead: $(Send-Command 'open-page')"
                }
            }
            Wait-Element { $_.Current.Name -eq 'Ana Ruiz' } 'the first message' | Out-Null
            Move-CursorAway
            Start-Sleep 2
            Save-Window 'page-initial'
            Save-State 'page-initial' | Out-Null
            Save-Elements 'page-initial'
            $header = Wait-Element { $_.Current.Name -like 'A list of messages*' } 'the header text' 10
            Write-Info "$theme header text: $($header.Current.Name)"
            $refresh = Wait-Element { $_.Current.Name -eq 'Refresh' -and $_.Current.ControlType -eq [System.Windows.Automation.ControlType]::Button } 'the Refresh toolbar item' 10
            Write-Info "$theme Refresh toolbar item at $($refresh.Current.BoundingRectangle)"
        }

        Invoke-Scene 'refresh-button-name' {
            $top = (Get-WindowBounds).Top
            # Found by its place in the toolbar, so the name is read and not assumed
            $buttons = @(Get-Elements | Where-Object {
                    $_.Current.ControlType -eq [System.Windows.Automation.ControlType]::Button -and -not $_.Current.IsOffscreen -and
                    $_.Current.BoundingRectangle.Top -ge $top + 30 -and $_.Current.BoundingRectangle.Bottom -le $top + 82 -and
                    $_.Current.AutomationId -ne 'NavigationViewBackButton'
                })
            foreach ($button in $buttons) { Write-Info "$theme toolbar button: UI Automation name '$($button.Current.Name)', AutomationId '$($button.Current.AutomationId)'" }
            if ($buttons.Count -ne 1 -or $buttons[0].Current.Name -cne 'Refresh') { throw "the toolbar has $($buttons.Count) buttons and the first is named '$($buttons[0].Current.Name)', not one named 'Refresh'" }
        }

        Invoke-Scene 'open-from-code' {
            $closedLeft = Get-TextLeft 'Ana Ruiz'
            Write-Info "$theme $(Send-Command 'open-left 0')"
            Start-Sleep 2
            Save-Window 'open-from-code'
            Save-State 'open-from-code' | Out-Null
            Write-Shift 'Ana Ruiz' $closedLeft 'after Open() from code'
            Send-Command 'close' | Out-Null
            Start-Sleep 1
        }

        Invoke-Scene 'mouse-drag' {
            Send-Command 'close' | Out-Null
            $closedLeft = Get-TextLeft 'Ana Ruiz'
            $point = Get-RowPoint 'Ana Ruiz'
            Send-MouseMove ($point.x - 100) $point.y
            Start-Sleep -Milliseconds 300
            [Native]::mouse_event(0x0002, 0, 0, 0, [IntPtr]::Zero)
            for ($i = 1; $i -le 20; $i++) { Send-MouseMove ($point.x - 100 + 12 * $i) $point.y; Start-Sleep -Milliseconds 30 }
            Start-Sleep -Milliseconds 500
            Save-Window 'mouse-drag-held'
            Write-Shift 'Ana Ruiz' $closedLeft 'with the mouse held after a drag'
            [Native]::mouse_event(0x0004, 0, 0, 0, [IntPtr]::Zero)
            Move-CursorAway
            Start-Sleep 1
        }

        Invoke-Scene 'left-items-open' {
            Close-Rows 'Ana Ruiz'
            $opened = Open-LeftItems 'Ana Ruiz' 'left-swipe-held'
            Save-Window 'left-items-open'
            Save-State 'left-items-open' | Out-Null
            Save-Elements 'left-items-open'
            if ($opened.shift -lt 120) { throw "the content moved by $($opened.shift) px; Star and Archive together need about 136" }
        }

        Invoke-Scene 'star-tapped' { Test-StarTap }

        Invoke-Scene 'archive-tapped' {
            Send-Command 'close' | Out-Null
            Start-Sleep 1
            $opened = Open-LeftItems 'Build Server'
            if ($opened.shift -lt 120) { throw "the content moved by $($opened.shift) px, so Archive is not showing" }
            Save-Window 'archive-open'
            $row = $opened.row
            # Archive is the second of the two items
            Invoke-Tap ($row.X + $opened.shift * 3 / 4) ($row.Y + $row.Height / 2)
            Start-Sleep 3
            Save-Window 'archive-tapped'
            Save-State 'archive-tapped' | Out-Null
            if (@(Get-Messages) -contains 'Build Server') { throw 'Build Server is still in the list' }
        }

        Invoke-Scene 'delete-full-swipe' {
            Send-Command 'close' | Out-Null
            Start-Sleep 1
            Invoke-FullSwipeLeft 'Marcus Lee' 'delete-full-swipe-held'
            Save-Window 'delete-full-swipe-after'
            Save-State 'delete-full-swipe-after' | Out-Null
            if (@(Get-Messages) -contains 'Marcus Lee') { throw 'Marcus Lee is still in the list' }
        }

        Invoke-Scene 'refresh-from-toolbar' {
            Send-Command 'close' | Out-Null
            Start-Sleep 1
            Write-Info "$theme before the Refresh click: $(@(Get-Messages).Count) rows"
            Invoke-RefreshClick
            Start-Sleep -Milliseconds 200
            Save-Window 'refresh-from-toolbar-indicator'
            Start-Sleep -Milliseconds 400
            Save-Window 'refresh-from-toolbar-indicator-later'
            Start-Sleep 4
            Save-Window 'refresh-from-toolbar-after'
            Save-State 'refresh-from-toolbar-after' | Out-Null
            $count = @(Get-Messages).Count
            Write-Info "$theme after the Refresh click: $count rows"
            if ($count -ne 6) { throw "$count rows after Refresh, not 6" }
        }

        Invoke-Scene 'refresh-by-touch-pull' {
            Send-Command 'close' | Out-Null
            $resetsBefore = Get-EventCount 'Messages Reset'
            $point = Get-RowPoint @(Get-Messages)[0]
            [Touch]::Press($point.x, $point.y)
            [Touch]::Move($point.x, $point.y + 450, 45)
            Start-Sleep -Milliseconds 500
            Save-Window 'pull-held'
            [Touch]::Release()
            Start-Sleep -Milliseconds 500
            Save-Window 'pull-released'
            Save-State 'pull-released' | Out-Null
            Start-Sleep 4
            Save-Window 'after-pull'
            if ((Get-EventCount 'Messages Reset') -le $resetsBefore) { throw 'the pull did not reload the list' }
        }

        Invoke-Scene 'empty' {
            Send-Command 'close' | Out-Null
            Start-Sleep 1
            for ($attempt = 1; $attempt -le 9; $attempt++) {
                $messages = @(Get-Messages)
                if ($messages.Count -eq 0) { break }
                Invoke-FullSwipeLeft $messages[0]
            }
            $left = @(Get-Messages).Count
            Write-Info "$theme rows left after $($attempt - 1) full swipes: $left"
            if ($left -gt 0) {
                $script:failedScenes++
                Write-Info "$theme empty FAILED to delete every row by touch; by code instead: $(Send-Command 'delete-all')"
                Start-Sleep 2
            }
            Move-CursorAway
            Save-Window 'empty'
            Save-State 'empty' | Out-Null
            Save-Elements 'empty'
            $emptyText = Wait-Element { $_.Current.Name -like 'No messages*' } 'the EmptyView text' 10
            Write-Info "$theme EmptyView text: $($emptyText.Current.Name)"
            $bounds = $emptyText.Current.BoundingRectangle
            $frame = Get-WindowBounds
            $offCenter = ($bounds.X + $bounds.Width / 2) - ($frame.Left + $frame.Right) / 2
            Write-Info "$theme EmptyView text bounds $bounds in the window from $($frame.Left) to $($frame.Right): its center is $offCenter px right of the window's center"
            if ($emptyText.Current.Name -cne 'No messages. Pull down or choose Refresh to load them again.') { $script:failedScenes++; Write-Info "$theme empty FAILED: the text is not the whole sentence" }
            Invoke-RefreshClick
            Start-Sleep 5
            Save-Window 'empty-refreshed'
            Save-State 'empty-refreshed' | Out-Null
            $count = @(Get-Messages).Count
            Write-Info "$theme after Refresh on the empty list: $count rows"
            if ($count -ne 6) { throw "$count rows after Refresh, not 6" }
        }

        Write-Info "$theme last touch error: $([Touch]::LastError)"
        Stop-Sample

        foreach ($variant in @{ suffix = '-trial'; relayout = 'visibility' }, @{ suffix = '-trial2'; relayout = 'rebuild' }) {
            $suffix = $variant.suffix
            $env:PICTURES_STAR_RELAYOUT = $variant.relayout
            Start-Sample
            Invoke-Scene "star-tapped$suffix" {
                Write-Info "$theme $(Send-Command 'open-page')"
                Wait-Element { $_.Current.Name -eq 'Ana Ruiz' } 'the first message' | Out-Null
                Move-CursorAway
                Start-Sleep 3
                Test-StarTap
            }
            Stop-Sample
            $env:PICTURES_STAR_RELAYOUT = $null
        }
    }
}
catch {
    $failedScenes++
    Write-Info "FAILED: $_"
    Save-Picture "$Output/desktop.png" 0 0 1920 1080
    if ($app -and -not $app.HasExited) { Stop-Process -Id $app.Id -Force }
}
finally {
    Get-WinEvent -FilterHashtable @{ LogName = 'Application'; Level = 1, 2; StartTime = $started } -ErrorAction SilentlyContinue |
        Format-List TimeCreated, ProviderName, Id, Message | Out-String -Width 300 | Set-Content "$Output/eventlog.txt"
    foreach ($file in 'crash.txt', 'events.txt') {
        if (Test-Path "$Output/$file") { Write-Host "--- $file"; Get-Content "$Output/$file" }
    }
}

if ($failedScenes -gt 0) { throw "$failedScenes scene(s) failed; see info.txt" }
