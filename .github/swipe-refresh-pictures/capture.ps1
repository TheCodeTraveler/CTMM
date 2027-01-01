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

function Save-State($name) { Send-Command 'state' | Set-Content "$Output/$name-$theme.state.txt" }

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

function Invoke-Click($element) {
    $bounds = $element.Current.BoundingRectangle
    [Native]::SetCursorPos([int]($bounds.X + $bounds.Width / 2), [int]($bounds.Y + $bounds.Height / 2)) | Out-Null
    Start-Sleep -Milliseconds 300
    [Native]::mouse_event(0x0002, 0, 0, 0, [IntPtr]::Zero)
    Start-Sleep -Milliseconds 80
    [Native]::mouse_event(0x0004, 0, 0, 0, [IntPtr]::Zero)
    Start-Sleep 1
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

# One failed scene must not lose the pictures of the others
function Invoke-Scene($name, [scriptblock]$takePictures) {
    if ($app.HasExited) {
        Write-Info "$theme $name SKIPPED: the app exited with code $($app.ExitCode)"
        $script:failedScenes++
        return
    }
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
}

$failedScenes = 0
$isTouchReady = [Touch]::Initialize()
Write-Info "touch injection ready: $isTouchReady $([Touch]::LastError)"

try {
    foreach ($theme in 'light', 'dark') {
        Set-ItemProperty -Path HKCU:\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize -Name AppsUseLightTheme -Value ([int]($theme -eq 'light')) -Type DWord
        $app = Start-Process $exe.FullName -PassThru -RedirectStandardOutput "$Output/app-$theme.out.txt" -RedirectStandardError "$Output/app-$theme.err.txt"
        $null = $app.Handle
        $deadline = (Get-Date).AddSeconds(120)
        while ($app.MainWindowHandle -eq 0) {
            if ($app.HasExited) { throw "no window: the app exited with code $($app.ExitCode)" }
            if ((Get-Date) -gt $deadline) { throw 'no window after 120 seconds' }
            Start-Sleep 1
            $app.Refresh()
        }
        $window = $app.MainWindowHandle
        [Native]::ShowWindow($window, 9) | Out-Null
        [Native]::SetWindowPos($window, [IntPtr](-1), 0, 0, 900, 1040, 0x0040) | Out-Null
        [Native]::SetForegroundWindow($window) | Out-Null
        Start-Sleep 14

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
            Save-Window 'page'
            Save-State 'page'
            Save-Elements 'page'
        }

        Invoke-Scene 'open-from-code' {
            Write-Info "$theme $(Send-Command 'open-left 0')"
            Start-Sleep 2
            Save-Window 'left-open-from-code'
            Save-State 'left-open-from-code'
            Write-Info "$theme $(Send-Command 'open-right 1')"
            Start-Sleep 2
            Save-Window 'right-open-from-code'
            Save-State 'right-open-from-code'
            Send-Command 'close' | Out-Null
            Start-Sleep 1
        }

        Invoke-Scene 'mouse-drag' {
            $point = Get-RowPoint 'Ana Ruiz'
            Send-MouseMove ($point.x - 100) $point.y
            Start-Sleep -Milliseconds 300
            [Native]::mouse_event(0x0002, 0, 0, 0, [IntPtr]::Zero)
            for ($i = 1; $i -le 20; $i++) { Send-MouseMove ($point.x - 100 + 12 * $i) $point.y; Start-Sleep -Milliseconds 30 }
            Start-Sleep -Milliseconds 500
            Save-Window 'mouse-drag-held'
            [Native]::mouse_event(0x0004, 0, 0, 0, [IntPtr]::Zero)
            Move-CursorAway
            Start-Sleep 1
        }

        Invoke-Scene 'touch-swipe-right-shows-left-items' {
            $point = Get-RowPoint 'Ana Ruiz'
            [Touch]::Press($point.x - 150, $point.y)
            [Touch]::Move($point.x + 100, $point.y, 25)
            Start-Sleep -Milliseconds 600
            Save-Window 'left-swipe-held'
            [Touch]::Release()
            Start-Sleep 2
            Save-Window 'left-open-touch'
            Save-State 'left-open-touch'
            Save-Elements 'left-open-touch'
        }

        Invoke-Scene 'tap-star-item' {
            $star = Wait-Element { $_.Current.Name -eq 'Star' } 'the Star item' 10
            $bounds = $star.Current.BoundingRectangle
            [Touch]::Press([int]($bounds.X + $bounds.Width / 2), [int]($bounds.Y + $bounds.Height / 2))
            Start-Sleep -Milliseconds 80
            [Touch]::Release()
            Start-Sleep 2
            Save-Window 'star-tapped'
            Save-State 'star-tapped'
        }

        Invoke-Scene 'close-from-code' {
            Send-Command 'close' | Out-Null
            Start-Sleep 2
            Save-Window 'closed-from-code'
        }

        Invoke-Scene 'touch-swipe-left-shows-right-items' {
            $point = Get-RowPoint 'Build Server'
            [Touch]::Press($point.x + 150, $point.y)
            [Touch]::Move($point.x - 30, $point.y, 25)
            Start-Sleep -Milliseconds 600
            Save-Window 'right-swipe-held'
            Save-State 'right-swipe-held'
            [Touch]::Move($point.x + 150, $point.y, 25)
            [Touch]::Release()
            Start-Sleep 2
            Save-Window 'right-swipe-returned'
        }

        Invoke-Scene 'touch-full-swipe-left-deletes' {
            $point = Get-RowPoint 'Marcus Lee'
            [Touch]::Press($point.x + 300, $point.y)
            [Touch]::Move($point.x - 300, $point.y, 40)
            Start-Sleep -Milliseconds 600
            Save-Window 'right-full-swipe-held'
            [Touch]::Release()
            Start-Sleep 3
            Save-Window 'after-full-swipe'
            Save-State 'after-full-swipe'
        }

        Invoke-Scene 'refresh-from-code' {
            Send-Command 'close' | Out-Null
            Move-CursorAway
            Write-Info "$theme $(Send-Command 'refresh')"
            Start-Sleep -Milliseconds 300
            Save-Window 'refreshing'
            Start-Sleep -Milliseconds 400
            Save-Window 'refreshing-later'
            Start-Sleep 4
            Save-Window 'after-refresh'
            Save-State 'after-refresh'
        }

        Invoke-Scene 'touch-pull-down' {
            $point = Get-RowPoint 'Ana Ruiz'
            [Touch]::Press($point.x, $point.y)
            [Touch]::Move($point.x, $point.y + 450, 45)
            Start-Sleep -Milliseconds 500
            Save-Window 'pull-held'
            [Touch]::Release()
            Start-Sleep -Milliseconds 500
            Save-Window 'pull-released'
            Save-State 'pull-released'
            Start-Sleep 4
            Save-Window 'after-pull'
        }

        Write-Info "$theme last touch error: $([Touch]::LastError)"
        if (-not $app.HasExited) { Stop-Process -Id $app.Id -Force }
        Start-Sleep 3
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
