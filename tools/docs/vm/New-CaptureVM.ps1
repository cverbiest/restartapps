<#
.SYNOPSIS
    Builds the Hyper-V VM that Update-Screenshots.ps1 uses when Windows Sandbox is not available:
    Windows 11 installed unattended, a local user that logs on by itself, and a clean checkpoint that
    every screenshot run starts from.

.DESCRIPTION
    Run once; takes 20 to 40 minutes, mostly the Windows install. Needs:
    - Hyper-V, and membership of "Hyper-V Administrators" (or an elevated prompt).
    - A Windows 11 ISO. The Windows 11 Enterprise evaluation from the Microsoft Evaluation Center
      (https://www.microsoft.com/evalcenter/download-windows-11-enterprise) needs no product key and
      runs 90 days; the checkpoint keeps the start of that period, so it lasts as long as the
      checkpoint does.
    - About 35 GB on the drive of -Folder: the VM's disk grows to about 25 GB (64 GB at most).

    The VM is named, sized and given its account by capture-vm.psd1. It uses the "Default Switch", so
    it has a network (the launcher shows it) but no shares with this PC.

.PARAMETER IsoPath
    The Windows 11 ISO to install from.

.PARAMETER Force
    Delete an existing VM of the same name, with its disks, and build it again.

.EXAMPLE
    ./tools/docs/vm/New-CaptureVM.ps1 -IsoPath C:\Hyper-V\DocsCaptureVM\Win11_Enterprise_Eval_x64_en-us.iso
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$IsoPath,
    [switch]$Force
)

$ErrorActionPreference = 'Stop'
$settings = Import-PowerShellDataFile (Join-Path $PSScriptRoot 'capture-vm.psd1')
$name = $settings.VmName
$folder = $settings.Folder
$IsoPath = (Resolve-Path $IsoPath).Path

# --- Checks ------------------------------------------------------------------------------------

if (Get-VM -Name $name -ErrorAction SilentlyContinue) {
    if (-not $Force) { throw "The VM '$name' already exists. Use -Force to build it again." }
    Write-Host "Deleting the existing VM '$name'..."
    Stop-VM -Name $name -TurnOff -Force -ErrorAction SilentlyContinue
    $disks = (Get-VMHardDiskDrive -VMName $name).Path
    Remove-VM -Name $name -Force
    $disks | Where-Object { $_ } | ForEach-Object { Remove-Item $_ -Force -ErrorAction SilentlyContinue }
    Remove-Item (Join-Path $folder $name) -Recurse -Force -ErrorAction SilentlyContinue
}

New-Item -ItemType Directory -Force $folder | Out-Null
$drive = Get-PSDrive -Name (Split-Path $folder -Qualifier).TrimEnd(':')
$freeGB = [math]::Round($drive.Free / 1GB)
if ($freeGB -lt 40) { throw "Only $freeGB GB free on $($drive.Name):; the VM needs about 35 GB." }
Write-Host "$freeGB GB free on $($drive.Name):."

# --- Unattend ISO --------------------------------------------------------------------------------

# Windows Setup looks for autounattend.xml in the root of every drive, CD drives too, so the answer
# file goes on a small second ISO; Generation 2 VMs have no floppy.
$answers = Join-Path $folder 'unattend'
Remove-Item $answers -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force $answers | Out-Null
$xml = (Get-Content (Join-Path $PSScriptRoot 'autounattend.xml') -Raw).
    Replace('{{USER}}', $settings.User).
    Replace('{{PASSWORD}}', [Security.SecurityElement]::Escape($settings.Password)).
    Replace('{{COMPUTER}}', 'DEMO01')
[IO.File]::WriteAllText((Join-Path $answers 'autounattend.xml'), $xml)
Copy-Item (Join-Path $PSScriptRoot 'Initialize-Guest.ps1') $answers

if (-not ('DocsTools.IsoWriter' -as [type])) {
    Add-Type -TypeDefinition @'
namespace DocsTools {
    using System;
    using System.IO;
    using System.Runtime.InteropServices;
    using System.Runtime.InteropServices.ComTypes;

    /// <summary>Saves the image IMAPI2 builds (a COM stream) to a file.</summary>
    public static class IsoWriter {
        public static void Write(object image, string path) {
            var stream = (IStream)image;
            STATSTG stat;
            stream.Stat(out stat, 1);
            var buffer = new byte[64 * 1024];
            var read = Marshal.AllocHGlobal(sizeof(int));
            try {
                using (var file = File.Create(path)) {
                    long left = stat.cbSize;
                    while (left > 0) {
                        stream.Read(buffer, buffer.Length, read);
                        var n = Marshal.ReadInt32(read);
                        if (n <= 0) break;
                        file.Write(buffer, 0, n);
                        left -= n;
                    }
                }
            }
            finally { Marshal.FreeHGlobal(read); }
        }
    }
}
'@
}
$fs = New-Object -ComObject IMAPI2FS.MsftFileSystemImage
$fs.FileSystemsToCreate = 3   # ISO 9660 + Joliet, for the long file names
$fs.VolumeName = 'UNATTEND'
$fs.Root.AddTree($answers, $false)
$unattendIso = Join-Path $folder 'unattend.iso'
[DocsTools.IsoWriter]::Write($fs.CreateResultImage().ImageStream, $unattendIso)
Write-Host "Answer file ISO: $unattendIso"

# --- VM ------------------------------------------------------------------------------------------

Write-Host "Creating the VM '$name'..."
$vhd = Join-Path $folder "$name.vhdx"
Remove-Item $vhd -Force -ErrorAction SilentlyContinue
New-VM -Name $name -Generation 2 -Path $folder -MemoryStartupBytes 4GB -NewVHDPath $vhd -NewVHDSizeBytes 64GB `
    -SwitchName 'Default Switch' | Out-Null
Set-VM -Name $name -ProcessorCount 4 -StaticMemory -AutomaticCheckpointsEnabled $false -CheckpointType Standard `
    -AutomaticStartAction Nothing -AutomaticStopAction TurnOff
Set-VMVideo -VMName $name -ResolutionType Single -HorizontalResolution $settings.Width -VerticalResolution $settings.Height
Enable-VMIntegrationService -VMName $name -Name 'Guest Service Interface'
Set-VMFirmware -VMName $name -EnableSecureBoot On -SecureBootTemplate MicrosoftWindows
try {
    Set-VMKeyProtector -VMName $name -NewLocalKeyProtector
    Enable-VMTPM -VMName $name
}
catch {
    Write-Warning "No virtual TPM ($($_.Exception.Message)); the answer file tells Setup to skip that check."
}

$installDvd = Add-VMDvdDrive -VMName $name -Path $IsoPath -Passthru
Add-VMDvdDrive -VMName $name -Path $unattendIso
Set-VMFirmware -VMName $name -FirstBootDevice $installDvd

# --- Install -------------------------------------------------------------------------------------

Write-Host "Starting the install (watch it with: vmconnect localhost $name)..."
Start-VM -Name $name

# "Press any key to boot from CD or DVD": press a key for the first 20 seconds. Tab, not Enter:
# Setup's first screen comes up within those seconds and Enter would press its Cancel button
# (tried: Setup then waits on "Are you sure you want to quit?"). Tab only moves the focus.
$vm = Get-CimInstance -Namespace root\virtualization\v2 -ClassName Msvm_ComputerSystem -Filter "ElementName='$name'"
$keyboard = Get-CimAssociatedInstance -InputObject $vm -ResultClassName Msvm_Keyboard
$until = (Get-Date).AddSeconds(20)
while ((Get-Date) -lt $until) {
    Invoke-CimMethod -InputObject $keyboard -MethodName TypeKey -Arguments @{ keyCode = 9 } | Out-Null
    Start-Sleep -Milliseconds 700
}

$credential = [pscredential]::new($settings.User, (ConvertTo-SecureString $settings.Password -AsPlainText -Force))
$deadline = (Get-Date).AddMinutes(75)
$ready = $false
while (-not $ready) {
    if ((Get-Date) -gt $deadline) { throw "Windows did not finish installing in 75 minutes. Look in the VM: vmconnect localhost $name" }
    Start-Sleep -Seconds 30
    try {
        # PowerShell Direct: works once the account exists and Windows is up.
        $ready = Invoke-Command -VMName $name -Credential $credential -ErrorAction Stop -ScriptBlock { Test-Path 'C:\setup-done.txt' }
    }
    catch { }
    Write-Host ("  {0:HH:mm}  {1}" -f (Get-Date), $(if ($ready) { 'set up' } else { 'installing...' }))
}

$info = Invoke-Command -VMName $name -Credential $credential -ScriptBlock {
    $os = Get-CimInstance Win32_OperatingSystem
    [pscustomobject]@{ Caption = $os.Caption; Build = $os.BuildNumber; Log = (Get-Content 'C:\setup-log.txt' -ErrorAction SilentlyContinue) -join "`n" }
}
Write-Host "Installed: $($info.Caption), build $($info.Build)."
if ($info.Log) { Write-Warning "Guest set-up notes:`n$($info.Log)" }

# --- Clean checkpoint ----------------------------------------------------------------------------

Write-Host 'Shutting down and saving the clean checkpoint...'
Stop-VM -Name $name
Get-VMDvdDrive -VMName $name | Remove-VMDvdDrive
Set-VMFirmware -VMName $name -FirstBootDevice (Get-VMHardDiskDrive -VMName $name)
Checkpoint-VM -Name $name -SnapshotName $settings.Checkpoint
Remove-Item $answers -Recurse -Force

$used = [math]::Round(((Get-ChildItem $folder -Recurse -File -Include *.vhdx, *.avhdx | Measure-Object Length -Sum).Sum) / 1GB, 1)
Write-Host "Done. The VM's disk uses $used GB. The ISO can now be deleted: $IsoPath"
