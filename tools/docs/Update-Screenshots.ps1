<#
.SYNOPSIS
    Takes every screenshot and screen recording of the user guide again, in a clean Windows (the
    screenshot VM or Windows Sandbox), with the fictional demo data. Nothing from this PC
    (workspaces, SSH hosts, networks) ends up in the images.

.DESCRIPTION
    1. Publishes the WinUI app self-contained (a clean Windows has no .NET) into a staging folder.
    2. Runs sandbox\Invoke-Capture.ps1 in a clean Windows. It loads the data in docs\user\demo,
       starts the launcher and takes the shots listed in screenshots.psd1.
       - The screenshot VM (made once by vm\New-CaptureVM.ps1, named in vm\capture-vm.psd1): reset to
         its clean checkpoint, the app and kit copied in, the script run in its desktop session, the
         results copied out, and the VM reset again.
       - Or Windows Sandbox, with the staging folder mapped.
    3. Copies the results to docs\user\images. Recordings are turned into GIFs with ffmpeg.

    Needs the screenshot VM (Hyper-V) or Windows Sandbox and, for recordings only, ffmpeg on the PATH
    (winget install Gyan.FFmpeg). Takes a few minutes. Don't use the mouse or keyboard in the VM or
    sandbox window while it runs.

.PARAMETER Only
    Take only these shots, by name (see screenshots.psd1).

.PARAMETER Target
    Where to take them: VM, Sandbox, or Auto (the VM when it exists, else Windows Sandbox).

.PARAMETER SkipPublish
    Reuse the app published by the previous run.

.PARAMETER KeepOpen
    Leave the VM or sandbox running afterwards, to look around or debug a step.

.PARAMETER Dark
    Take the shots in dark mode.

.EXAMPLE
    ./tools/docs/Update-Screenshots.ps1
    ./tools/docs/Update-Screenshots.ps1 -Only rdp-sessions,rdp-session-editor -SkipPublish
#>
[CmdletBinding()]
param(
    [string[]]$Only,
    [ValidateSet('Auto', 'VM', 'Sandbox')][string]$Target = 'Auto',
    [switch]$SkipPublish,
    [switch]$KeepOpen,
    [switch]$Dark
)

$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$stage = Join-Path $env:LOCALAPPDATA 'DevWorkspaceLauncher-docs'
$images = Join-Path $repo 'docs\user\images'
$vmSettings = Import-PowerShellDataFile (Join-Path $PSScriptRoot 'vm\capture-vm.psd1')

if ($Target -eq 'Auto') {
    $hasVm = (Get-Module -ListAvailable Hyper-V) -and (Get-VM -Name $vmSettings.VmName -ErrorAction SilentlyContinue)
    $Target = if ($hasVm) { 'VM' } else { 'Sandbox' }
}
if ($Target -eq 'VM') {
    if (-not (Get-VMSnapshot -VMName $vmSettings.VmName -Name $vmSettings.Checkpoint -ErrorAction SilentlyContinue)) {
        throw "The VM '$($vmSettings.VmName)' or its checkpoint '$($vmSettings.Checkpoint)' is missing: run tools\docs\vm\New-CaptureVM.ps1."
    }
}
else {
    if (-not (Test-Path "$env:windir\System32\WindowsSandbox.exe")) {
        throw 'Windows Sandbox is not installed: turn on the "Windows Sandbox" optional feature, or make the screenshot VM with tools\docs\vm\New-CaptureVM.ps1.'
    }
    if (Get-Process -Name 'WindowsSandbox*' -ErrorAction SilentlyContinue) {
        throw 'Windows Sandbox is already running; only one can run at a time. Close it first.'
    }
}

$manifest = Import-PowerShellDataFile (Join-Path $PSScriptRoot 'screenshots.psd1')
$wanted = $manifest.Shots | Where-Object { -not $Only -or $Only -contains $_.Name }
if ($Only) {
    $unknown = $Only | Where-Object { $_ -notin $manifest.Shots.Name }
    if ($unknown) { throw "Not in screenshots.psd1: $($unknown -join ', ')" }
}
if (($wanted | Where-Object Record) -and -not (Get-Command ffmpeg -ErrorAction SilentlyContinue)) {
    throw 'Screen recordings need ffmpeg on the PATH (winget install Gyan.FFmpeg), or leave them out with -Only.'
}

# --- Stage -------------------------------------------------------------------------------------

New-Item -ItemType Directory -Force $stage | Out-Null
foreach ($folder in 'kit', 'out') {
    Remove-Item (Join-Path $stage $folder) -Recurse -Force -ErrorAction SilentlyContinue
}

if (-not $SkipPublish -or -not (Test-Path (Join-Path $stage 'app\DevWorkspaceLauncher.WinUI.exe'))) {
    Write-Host 'Publishing the app (self-contained, for the sandbox)...'
    Remove-Item (Join-Path $stage 'app') -Recurse -Force -ErrorAction SilentlyContinue
    # Its own artifacts path, so this build never touches the bin and obj folders of a normal build.
    dotnet publish (Join-Path $repo 'src\DevWorkspaceLauncher.WinUI') -c Release -p:SelfContained=true `
        --artifacts-path (Join-Path $stage 'build') -o (Join-Path $stage 'app') --nologo -v quiet
    if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed.' }
}

$kit = Join-Path $stage 'kit'
New-Item -ItemType Directory -Force $kit | Out-Null
Copy-Item (Join-Path $PSScriptRoot 'sandbox\Invoke-Capture.ps1') $kit
Copy-Item (Join-Path $PSScriptRoot 'screenshots.psd1') $kit
Copy-Item (Join-Path $repo 'docs\user\demo') (Join-Path $kit 'demo') -Recurse
@{
    Only     = @($Only | Where-Object { $_ })
    Dark     = [bool]$Dark
    Shutdown = ($Target -eq 'Sandbox') -and -not $KeepOpen   # closes the sandbox; the VM is turned off from here
    # The VM's logon tasks broadcast environment changes for up to about 45 seconds after logon.
    SettleSeconds = if ($Target -eq 'VM') { 60 } else { 0 }
} | ConvertTo-Json | Set-Content (Join-Path $kit 'options.json') -Encoding utf8

# --- Run in the VM -----------------------------------------------------------------------------

function Invoke-InVm {
    $name = $vmSettings.VmName
    $credential = [pscredential]::new($vmSettings.User, (ConvertTo-SecureString $vmSettings.Password -AsPlainText -Force))

    Write-Host "Resetting the VM '$name' to its clean checkpoint..."
    Stop-VM -Name $name -TurnOff -Force -ErrorAction SilentlyContinue
    Restore-VMSnapshot -VMName $name -Name $vmSettings.Checkpoint -Confirm:$false
    Start-VM -Name $name

    # Ready once PowerShell Direct works and the user's desktop (auto-logon) is up.
    $deadline = (Get-Date).AddMinutes(5)
    $session = $null
    while (-not $session) {
        if ((Get-Date) -gt $deadline) { throw "The VM did not log on within 5 minutes; look in it: vmconnect localhost $name" }
        Start-Sleep -Seconds 5
        try {
            $candidate = New-PSSession -VMName $name -Credential $credential -ErrorAction Stop
            $desktop = Invoke-Command -Session $candidate -ScriptBlock { [bool](Get-Process explorer -ErrorAction SilentlyContinue | Where-Object SessionId -gt 0) }
            if ($desktop) { $session = $candidate } else { Remove-PSSession $candidate }
        }
        catch { }
    }

    try {
        Write-Host 'Copying the app and the demo kit into the VM...'
        Invoke-Command -Session $session -ScriptBlock { New-Item -ItemType Directory -Force C:\docs | Out-Null }
        Copy-Item (Join-Path $stage 'app') -Destination C:\docs -ToSession $session -Recurse
        Copy-Item (Join-Path $stage 'kit') -Destination C:\docs -ToSession $session -Recurse

        Write-Host 'Taking the shots in the VM; leave its window alone.'
        # A scheduled task is the way to run in the logged-on user's desktop; PowerShell Direct has none.
        Invoke-Command -Session $session -ArgumentList $vmSettings.User -ScriptBlock {
            param($user)
            $action = New-ScheduledTaskAction -Execute 'powershell.exe' `
                -Argument '-NoProfile -ExecutionPolicy Bypass -WindowStyle Minimized -File C:\docs\kit\Invoke-Capture.ps1'
            $principal = New-ScheduledTaskPrincipal -UserId $user -LogonType Interactive -RunLevel Limited
            Register-ScheduledTask -TaskName 'DocsCapture' -Action $action -Principal $principal -Force | Out-Null
            Start-ScheduledTask -TaskName 'DocsCapture'
        }

        $deadline = (Get-Date).AddMinutes(15)
        while (-not (Invoke-Command -Session $session -ScriptBlock { Test-Path C:\docs\out\done.txt })) {
            if ((Get-Date) -gt $deadline) {
                Copy-Item C:\docs\out -Destination $stage -FromSession $session -Recurse -ErrorAction SilentlyContinue
                throw "No result after 15 minutes; see $stage\out\capture.log."
            }
            Start-Sleep -Seconds 3
        }
        Start-Sleep -Seconds 1
        Copy-Item C:\docs\out -Destination $stage -FromSession $session -Recurse
    }
    finally {
        Remove-PSSession $session
        if ($KeepOpen) {
            Write-Host "The VM is still running: vmconnect localhost $name. The next run resets it."
        }
        else {
            Stop-VM -Name $name -TurnOff -Force
            Restore-VMSnapshot -VMName $name -Name $vmSettings.Checkpoint -Confirm:$false
        }
    }
}

# --- Run in Windows Sandbox --------------------------------------------------------------------

function Invoke-InSandbox {
    $wsb = Join-Path $stage 'capture.wsb'
    @"
<Configuration>
  <MemoryInMB>4096</MemoryInMB>
  <MappedFolders>
    <MappedFolder>
      <HostFolder>$stage</HostFolder>
      <SandboxFolder>C:\docs</SandboxFolder>
      <ReadOnly>false</ReadOnly>
    </MappedFolder>
  </MappedFolders>
  <LogonCommand>
    <Command>powershell.exe -NoProfile -ExecutionPolicy Bypass -WindowStyle Minimized -File C:\docs\kit\Invoke-Capture.ps1</Command>
  </LogonCommand>
</Configuration>
"@ | Set-Content $wsb -Encoding utf8

    Write-Host 'Starting Windows Sandbox; the shots are taken inside it. Leave it alone until it closes.'
    if (Get-Command wsb -ErrorAction SilentlyContinue) {
        # The wsb command line reports a sandbox that cannot start, where the .wsb file only shows a dialog.
        $started = wsb start --raw --config (Get-Content $wsb -Raw) 2>&1
        if ($LASTEXITCODE -ne 0) { throw "Windows Sandbox did not start: $started" }
        $id = ($started | Out-String | ConvertFrom-Json).Id
        wsb connect --id $id | Out-Null
    }
    else {
        Start-Process $wsb
    }

    # A maximized sandbox window gives the sandbox a large enough screen for the launcher's window.
    Add-Type -Namespace DocsTools -Name User32 -MemberDefinition '[DllImport("user32.dll")] public static extern bool ShowWindow(System.IntPtr hwnd, int cmd);'
    $done = Join-Path $stage 'out\done.txt'
    $deadline = (Get-Date).AddMinutes(15)
    $maximized = $false
    while (-not (Test-Path $done)) {
        if ((Get-Date) -gt $deadline) { throw "No result after 15 minutes; see $stage\out\capture.log." }
        if (-not $maximized) {
            $window = Get-Process -Name 'WindowsSandboxRemoteSession', 'WindowsSandboxClient' -ErrorAction SilentlyContinue |
                Where-Object MainWindowHandle -ne 0 | Select-Object -First 1
            if ($window) { $maximized = [DocsTools.User32]::ShowWindow($window.MainWindowHandle, 3) }
        }
        Start-Sleep -Seconds 2
    }
    Start-Sleep -Seconds 1
}

if ($Target -eq 'VM') { Invoke-InVm } else { Invoke-InSandbox }
$result = Get-Content (Join-Path $stage 'out\done.txt') -Raw | ConvertFrom-Json

# --- Collect -----------------------------------------------------------------------------------

New-Item -ItemType Directory -Force $images | Out-Null
$out = Join-Path $stage 'out'
$copied = @()
foreach ($shot in $wanted) {
    $png = Join-Path $out "$($shot.Name).png"
    $frames = Join-Path $out "frames\$($shot.Name)"
    if ($shot.Record -and (Test-Path $frames)) {
        # Two passes: a palette made from the frames, then the GIF with it; 10 frames per second.
        $gif = Join-Path $images "$($shot.Name).gif"
        ffmpeg -loglevel error -y -framerate 10 -i (Join-Path $frames '%05d.png') `
            -vf 'split[a][b];[a]palettegen=stats_mode=diff[p];[b][p]paletteuse=dither=none' -loop 0 $gif
        if ($LASTEXITCODE -ne 0) { Write-Warning "ffmpeg failed for $($shot.Name)" } else { $copied += $gif }
    }
    elseif (Test-Path $png) {
        Copy-Item $png $images -Force
        $copied += Join-Path $images "$($shot.Name).png"
    }
}

Write-Host "Updated $($copied.Count) file(s) in docs\user\images (display scale in the $($Target.ToLower()): $($result.Scale))."
if ($result.Failures) {
    Write-Warning "Failed: $($result.Failures -join ', '). See $out\capture.log."
    exit 1
}
