<#
.SYNOPSIS
    Runs inside Windows Sandbox or the screenshot VM: sets up the fictional demo data, starts the
    launcher and takes the screenshots listed in screenshots.psd1.

.DESCRIPTION
    Started by tools/docs/Update-Screenshots.ps1: by the sandbox's LogonCommand, or in the VM by a
    scheduled task in the logged-on user's desktop session. Do not run it on your own PC: it
    overwrites the launcher's configuration, ~/.ssh/config and VS Code's workspace history with the
    demo data.

    Windows PowerShell 5.1 (what a clean Windows has), so no PowerShell 7 syntax here.

    Layout of C:\docs (mapped from the host in the sandbox, copied into the VM):
      app\      the published launcher
      kit\      this script, screenshots.psd1, options.json, demo\ (the fictional data)
      out\      written here: <name>.png, frames\<name>\*.png for recordings, capture.log, done.txt
#>
$ErrorActionPreference = 'Stop'
$kit = $PSScriptRoot
$root = Split-Path $kit
$out = Join-Path $root 'out'
New-Item -ItemType Directory -Force $out | Out-Null
Start-Transcript -Path (Join-Path $out 'capture.log') | Out-Null

$options = Get-Content (Join-Path $kit 'options.json') -Raw | ConvertFrom-Json
$manifest = Import-PowerShellDataFile (Join-Path $kit 'screenshots.psd1')

Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Drawing, System.Windows.Forms
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

public static class Win
{
    [StructLayout(LayoutKind.Sequential)]
    public struct RECT { public int Left, Top, Right, Bottom; }

    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hwnd);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr hwnd, int cmd);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] public static extern void mouse_event(uint flags, uint dx, uint dy, uint data, UIntPtr extra);
    [DllImport("user32.dll")] public static extern int GetDpiForWindow(IntPtr hwnd);
    [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr hwnd, int attribute, out RECT rect, int size);

    /// <summary>The window's visible bounds, without the invisible resize border and shadow.</summary>
    public static Rectangle Bounds(IntPtr hwnd)
    {
        RECT r;
        DwmGetWindowAttribute(hwnd, 9 /* DWMWA_EXTENDED_FRAME_BOUNDS */, out r, Marshal.SizeOf(typeof(RECT)));
        return Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom);
    }

    public static Bitmap Grab(Rectangle area)
    {
        var bitmap = new Bitmap(area.Width, area.Height, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bitmap))
        {
            g.CopyFromScreen(area.Location, Point.Empty, area.Size);
        }
        return bitmap;
    }

    /// <summary>Scales to 100% (96 DPI), so the images do not depend on the display they were taken on.</summary>
    public static void Save(Bitmap bitmap, double scale, string path)
    {
        if (Math.Abs(scale - 1.0) < 0.01)
        {
            bitmap.Save(path, ImageFormat.Png);
            return;
        }

        var width = (int)Math.Round(bitmap.Width / scale);
        var height = (int)Math.Round(bitmap.Height / scale);
        using (var scaled = new Bitmap(width, height, PixelFormat.Format32bppArgb))
        {
            using (var g = Graphics.FromImage(scaled))
            {
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
                g.DrawImage(bitmap, 0, 0, width, height);
            }
            scaled.Save(path, ImageFormat.Png);
        }
    }

    public static void Click(int x, int y, bool right, bool twice)
    {
        SetCursorPos(x, y);
        Thread.Sleep(80);
        uint down = right ? 0x0008u : 0x0002u, up = right ? 0x0010u : 0x0004u;
        for (var i = 0; i < (twice ? 2 : 1); i++)
        {
            mouse_event(down, 0, 0, 0, UIntPtr.Zero);
            mouse_event(up, 0, 0, 0, UIntPtr.Zero);
            Thread.Sleep(60);
        }
    }
}

/// <summary>Saves frames of one screen area on a background thread, for a screen recording.</summary>
public sealed class Recorder
{
    private readonly Rectangle _area;
    private readonly string _folder;
    private readonly double _scale;
    private readonly int _interval;
    private volatile bool _stop;
    private Thread _thread;

    public Recorder(Rectangle area, string folder, double scale, int framesPerSecond)
    {
        _area = area; _folder = folder; _scale = scale; _interval = 1000 / framesPerSecond;
        Directory.CreateDirectory(folder);
    }

    public void Start()
    {
        _thread = new Thread(() =>
        {
            var n = 0;
            var next = Environment.TickCount;
            while (!_stop)
            {
                using (var frame = Win.Grab(_area))
                {
                    Win.Save(frame, _scale, Path.Combine(_folder, string.Format("{0:D5}.png", n++)));
                }
                next += _interval;
                var wait = next - Environment.TickCount;
                if (wait > 0) Thread.Sleep(wait);
            }
        });
        _thread.IsBackground = true;
        _thread.Start();
    }

    public void Stop() { _stop = true; _thread.Join(); }
}
'@

[Win]::SetProcessDPIAware() | Out-Null
$AE = [System.Windows.Automation.AutomationElement]
$Scope = [System.Windows.Automation.TreeScope]

# --- Demo data ---------------------------------------------------------------------------------

function Install-DemoData {
    $demo = Join-Path $kit 'demo'

    $configDir = Join-Path $env:APPDATA 'DevWorkspaceLauncher'
    New-Item -ItemType Directory -Force $configDir | Out-Null
    Copy-Item (Join-Path $demo 'devworkspacelauncher.json') $configDir

    $ssh = Join-Path $env:USERPROFILE '.ssh'
    New-Item -ItemType Directory -Force $ssh | Out-Null
    Copy-Item (Join-Path $demo 'ssh_config') (Join-Path $ssh 'config')

    # VS Code's workspace history: one folder per workspace with a workspace.json; the folder's time is
    # "last used". A workspace counts as open while its state.vscdb is locked and a Code process runs.
    $storage = Join-Path $env:APPDATA 'Code\User\workspaceStorage'
    $script:locks = @()
    $workspaces = Get-Content (Join-Path $demo 'vscode-workspaces.json') -Raw | ConvertFrom-Json
    foreach ($workspace in $workspaces) {
        $dir = Join-Path $storage ([guid]::NewGuid().ToString('N'))
        New-Item -ItemType Directory -Force $dir | Out-Null
        if ($workspace.folder) { $json = '{ "folder": "' + $workspace.folder + '" }' }
        else { $json = '{ "workspace": "' + $workspace.workspace + '" }' }
        [IO.File]::WriteAllText((Join-Path $dir 'workspace.json'), $json)
        if ($workspace.open) {
            $db = Join-Path $dir 'state.vscdb'
            [IO.File]::WriteAllText($db, '')
            $script:locks += [IO.File]::Open($db, 'Open', 'ReadWrite', 'None')
        }
        (Get-Item $dir).LastWriteTime = (Get-Date).AddHours(-[double]$workspace.hoursAgo)
    }
    $fake = 'C:\demo-tools'
    New-Item -ItemType Directory -Force $fake | Out-Null
    Copy-Item "$env:windir\System32\PING.EXE" (Join-Path $fake 'Code.exe')
    Start-Process (Join-Path $fake 'Code.exe') -ArgumentList '-n', '100000', '127.0.0.1' -WindowStyle Hidden

    # The credentials the demo RDP sessions name; the passwords are placeholders.
    foreach ($credential in @(
            @{ Name = 'DevLauncher_contoso-admin'; User = 'CONTOSO\alex-admin' },
            @{ Name = 'DevLauncher_contoso-alex'; User = 'CONTOSO\alex' },
            @{ Name = 'DevLauncher_demo'; User = 'demo' })) {
        cmdkey "/generic:$($credential.Name)" "/user:$($credential.User)" '/pass:not-a-real-password' | Out-Null
    }

    # Light theme, as the guide is written for it.
    $personalize = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize'
    New-Item -Force $personalize | Out-Null
    Set-ItemProperty $personalize AppsUseLightTheme ([int](-not $options.Dark))
    Set-ItemProperty $personalize SystemUsesLightTheme ([int](-not $options.Dark))
}

# --- UI Automation helpers ---------------------------------------------------------------------

function Wait-Until([scriptblock]$Condition, [string]$What, [int]$Seconds = 15) {
    $deadline = (Get-Date).AddSeconds($Seconds)
    do {
        $result = & $Condition
        if ($result) { return $result }
        Start-Sleep -Milliseconds 250
    } while ((Get-Date) -lt $deadline)
    throw "Timed out waiting for $What"
}

function Get-TopWindow([string]$NamePattern) {
    $condition = New-Object System.Windows.Automation.PropertyCondition($AE::ProcessIdProperty, $script:appProcess.Id)
    $windows = $AE::RootElement.FindAll($Scope::Children, $condition)
    foreach ($window in $windows) {
        if ($window.Current.Name -like $NamePattern) { return $window }
    }
    return $null
}

function Find-Element($Parent, [string]$Name, [string]$Type) {
    # Case-insensitive: the shot list need not follow the app's capitalization ("Filter on status.").
    $byName = New-Object System.Windows.Automation.PropertyCondition($AE::NameProperty, $Name,
        [System.Windows.Automation.PropertyConditionFlags]::IgnoreCase)
    $all = $Parent.FindAll($Scope::Descendants, $byName)
    $best = $null
    foreach ($element in $all) {
        if ($element.Current.IsOffscreen) { continue }
        $type = $element.Current.ControlType.ProgrammaticName -replace '^ControlType\.', ''
        if ($Type -and $type -eq $Type) { return $element }
        if (-not $best) { $best = $element }
    }
    return $best
}

function Wait-Element($Parent, [string]$Name, [string]$Type) {
    Wait-Until { Find-Element $Parent $Name $Type } "'$Name'"
}

function Get-Pattern($Element, $Pattern) {
    $result = $null
    if ($Element.TryGetCurrentPattern($Pattern, [ref]$result)) { return $result }
    return $null
}

function Get-Center($Element) {
    $r = $Element.Current.BoundingRectangle
    return @([int]($r.X + $r.Width / 2), [int]($r.Y + $r.Height / 2))
}

function Invoke-Element($Element) {
    $invoke = Get-Pattern $Element ([System.Windows.Automation.InvokePattern]::Pattern)
    if ($invoke) { $invoke.Invoke(); return }
    $toggle = Get-Pattern $Element ([System.Windows.Automation.TogglePattern]::Pattern)
    if ($toggle) { $toggle.Toggle(); return }
    $select = Get-Pattern $Element ([System.Windows.Automation.SelectionItemPattern]::Pattern)
    if ($select) { $select.Select(); return }
    $c = Get-Center $Element
    [Win]::Click($c[0], $c[1], $false, $false)
}

# The list row (or other selectable item) that contains the element with this name.
function Get-SelectableAncestor($Element) {
    $walker = [System.Windows.Automation.TreeWalker]::ControlViewWalker
    $current = $Element
    while ($current) {
        if (Get-Pattern $current ([System.Windows.Automation.SelectionItemPattern]::Pattern)) { return $current }
        $current = $walker.GetParent($current)
    }
    throw "'$($Element.Current.Name)' is not in a selectable row"
}

function Show-Page([string]$Name) {
    $item = Wait-Element $script:main $Name 'ListItem'
    $select = Get-Pattern $item ([System.Windows.Automation.SelectionItemPattern]::Pattern)
    if ($select) { $select.Select() } else { Invoke-Element $item }
    Start-Sleep -Milliseconds 700
}

function Invoke-Step($Step) {
    # Not "$scope": variable names ignore case, so that would hide the script's $Scope (the
    # TreeScope type) from every function called from here.
    $within = $script:main
    if ($Step.In) { $within = Wait-Until { Get-TopWindow $Step.In } "window '$($Step.In)'" }
    [Win]::SetForegroundWindow([IntPtr]$within.Current.NativeWindowHandle) | Out-Null

    if ($Step.Page) { Show-Page $Step.Page }
    elseif ($Step.Click) { Invoke-Element (Wait-Element $within $Step.Click 'Button') }
    elseif ($Step.MouseClick) {
        $c = Get-Center (Wait-Element $within $Step.MouseClick)
        [Win]::Click($c[0], $c[1], $false, $false)
    }
    elseif ($Step.RightClick) {
        $c = Get-Center (Wait-Element $within $Step.RightClick)
        [Win]::Click($c[0], $c[1], $true, $false)
    }
    elseif ($Step.DoubleClick) {
        $c = Get-Center (Wait-Element $within $Step.DoubleClick)
        [Win]::Click($c[0], $c[1], $false, $true)
    }
    elseif ($Step.Select) {
        $row = Get-SelectableAncestor (Wait-Element $within $Step.Select)
        (Get-Pattern $row ([System.Windows.Automation.SelectionItemPattern]::Pattern)).Select()
    }
    elseif ($Step.ContainsKey('Type')) {
        $into = 'Search'
        if ($Step.Into) { $into = $Step.Into }
        $box = Wait-Element $within $into 'Edit'
        if ($Step.Slowly) {
            (Get-Pattern $box ([System.Windows.Automation.ValuePattern]::Pattern)).SetValue('')
            $text = ''
            foreach ($char in $Step.Type.ToCharArray()) {
                $text += $char
                (Get-Pattern $box ([System.Windows.Automation.ValuePattern]::Pattern)).SetValue($text)
                Start-Sleep -Milliseconds 180
            }
        }
        else {
            (Get-Pattern $box ([System.Windows.Automation.ValuePattern]::Pattern)).SetValue($Step.Type)
        }
    }
    elseif ($Step.Key) { [System.Windows.Forms.SendKeys]::SendWait($Step.Key) }
    elseif ($Step.Wait) { }
    else { throw "Unknown step: $($Step.Keys -join ', ')" }

    $wait = 400
    if ($Step.Wait) { $wait = $Step.Wait }
    Start-Sleep -Milliseconds $wait
}

# Closes the message banners at the top of the main window ("Environment variables changed", which
# Windows' own logon tasks set off in a fresh VM or sandbox). Their Close buttons are the ones below
# the title bar; the window's own Close button is in it.
function Close-Banners([switch]$MouseMode) {
    $window = $script:main.Current.BoundingRectangle
    $titleBottom = $window.Top + 48 * $script:scale
    $byName = New-Object System.Windows.Automation.PropertyCondition($AE::NameProperty, 'Close')
    $closed = $false
    foreach ($button in $script:main.FindAll($Scope::Descendants, $byName)) {
        if ($button.Current.IsOffscreen -or $button.Current.BoundingRectangle.Top -lt $titleBottom) { continue }
        $invoke = Get-Pattern $button ([System.Windows.Automation.InvokePattern]::Pattern)
        if ($invoke) { $invoke.Invoke(); $closed = $true; Start-Sleep -Milliseconds 400 }
    }
    if ($closed -or $MouseMode) {
        # Closing a banner, or opening a tab through UI Automation, moves the keyboard focus, which
        # shows a focus ring and the tooltip of the button it lands on. A click on the title bar puts
        # WinUI back in mouse mode: no focus visuals. (Not just before a picture: it closes menus.)
        [Win]::Click([int]($window.Left + $window.Width / 2), [int]($window.Top + 16 * $script:scale), $false, $false)
        Start-Sleep -Milliseconds 1000   # the page moves up into the banner's place
    }
}

# Moves the mouse pointer off the launcher, so no tooltip or hover highlight shows in a picture.
function Hide-Pointer {
    $screen = [System.Windows.Forms.Screen]::PrimaryScreen.WorkingArea
    [Win]::SetCursorPos($screen.Right - 5, $screen.Top + [int]($screen.Height / 2)) | Out-Null
    Start-Sleep -Milliseconds 300
}

# The area a shot captures: the main window, another window of the app, or one element in it.
function Get-CaptureArea($Shot) {
    $hwnd = $script:hwnd
    $window = $script:main
    if ($Shot.Window) {
        $window = Wait-Until { Get-TopWindow $Shot.Window } "window '$($Shot.Window)'"
        $hwnd = [IntPtr]$window.Current.NativeWindowHandle
    }
    $area = [Win]::Bounds($hwnd)
    if ($Shot.Element) {
        $r = (Wait-Element $window $Shot.Element).Current.BoundingRectangle
        $margin = 12 * $script:scale
        $area = [System.Drawing.Rectangle]::FromLTRB(
            [int]($r.Left - $margin), [int]($r.Top - $margin), [int]($r.Right + $margin), [int]($r.Bottom + $margin))
    }
    return $area
}

# --- Run ---------------------------------------------------------------------------------------

$failures = @()
try {
    Install-DemoData

    # Windows' own logon tasks in a fresh VM change environment variables for a while; the
    # launcher would show a banner for each. Let them finish first.
    if ($options.SettleSeconds) { Start-Sleep -Seconds $options.SettleSeconds }

    Copy-Item (Join-Path $root 'app') 'C:\app' -Recurse
    $script:appProcess = Start-Process 'C:\app\DevWorkspaceLauncher.WinUI.exe' -PassThru
    $script:main = Wait-Until { Get-TopWindow 'Developer Workspace Launcher*' } 'the launcher window' 90
    $script:hwnd = [IntPtr]$script:main.Current.NativeWindowHandle
    $script:scale = [Win]::GetDpiForWindow($script:hwnd) / 96.0
    Write-Host "Display scale: $($script:scale)"

    # A fixed window size, so the screenshots look alike from one run to the next.
    $size = $manifest.WindowSize
    $screen = [System.Windows.Forms.Screen]::PrimaryScreen.WorkingArea
    $width = [Math]::Min([int]($size.Width * $script:scale), $screen.Width - 20)
    $height = [Math]::Min([int]($size.Height * $script:scale), $screen.Height - 20)
    [Win]::ShowWindow($script:hwnd, 1) | Out-Null
    [Win]::SetWindowPos($script:hwnd, [IntPtr]::Zero, $screen.X + 10, $screen.Y + 10, $width, $height, 0x0040) | Out-Null
    Start-Sleep -Seconds 3   # first network and host-check readings

    foreach ($shot in $manifest.Shots) {
        if ($options.Only -and ($options.Only -notcontains $shot.Name)) { continue }
        Write-Host "--- $($shot.Name)"
        try {
            Hide-Pointer
            [Win]::SetForegroundWindow($script:hwnd) | Out-Null
            if ($shot.Page) { Show-Page $shot.Page }
            Close-Banners -MouseMode
            $recorder = $null
            if ($shot.Record) {
                $recorder = New-Object Recorder((Get-CaptureArea $shot), (Join-Path $out "frames\$($shot.Name)"), $script:scale, 10)
                $recorder.Start()
                Start-Sleep -Milliseconds 800
            }
            foreach ($step in $shot.Steps) { Invoke-Step $step }
            if ($recorder) {
                Start-Sleep -Milliseconds 1200
                $recorder.Stop()
            }
            else {
                # Again: a banner can arrive while the steps run.
                if (-not $shot.Window) { Close-Banners }
                Hide-Pointer
                if ($shot.Window) {
                    # A new window can show its frame before its content: bring it up and let it draw.
                    $window = Wait-Until { Get-TopWindow $shot.Window } "window '$($shot.Window)'"
                    [Win]::SetForegroundWindow([IntPtr]$window.Current.NativeWindowHandle) | Out-Null
                    Start-Sleep -Milliseconds 1500
                }
                Start-Sleep -Milliseconds 300
                $bitmap = [Win]::Grab((Get-CaptureArea $shot))
                [Win]::Save($bitmap, $script:scale, (Join-Path $out "$($shot.Name).png"))
                $bitmap.Dispose()
            }
        }
        catch {
            Write-Host "FAILED $($shot.Name): $_"
            $failures += $shot.Name
        }
        finally {
            foreach ($step in $shot.After) {
                try { Invoke-Step $step } catch { Write-Host "After-step failed: $_" }
            }
        }
    }
}
catch {
    Write-Host "FAILED: $_"
    $failures += '(setup)'
}
finally {
    $result = @{ Failures = $failures; Scale = $script:scale } | ConvertTo-Json
    Stop-Transcript | Out-Null
    [IO.File]::WriteAllText((Join-Path $out 'done.txt'), $result)
    # The sandbox closes when Windows shuts down; the VM is turned off by the host after it has
    # copied the results.
    if ($options.Shutdown) { shutdown.exe /s /t 2 }
}
