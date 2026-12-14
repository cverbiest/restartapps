<#
.SYNOPSIS
    Publishes the WinUI app (folder build, and optionally the single-file exe), stopping running copies
    that would lock the output first and starting them again afterwards.

.DESCRIPTION
    1. Stops every running DevWorkspaceLauncher.WinUI whose exe is in the project's bin folder or in one
       of the copy targets, since those lock the files being replaced.
    2. dotnet publish -c Release (folder build, in bin\Release\<tfm>\publish).
    3. With -SingleFile or copy targets: dotnet publish -c Release -p:SingleFile=true (publish-single).
    4. Copies the single-file exe to each copy target.
    5. Starts again the copies it stopped (unless -NoRestart).

    Copy targets come from -CopyTo or, without it, from publish.local.json in the repository root, a
    per-machine file that git ignores (*.local.json):

        { "copyTo": [ "D:\\Tools" ] }

    Without that file and without -CopyTo there is no copy step, so the script works unchanged in any
    workspace.

.EXAMPLE
    tools\Publish-App.ps1
.EXAMPLE
    tools\Publish-App.ps1 -SingleFile -NoRestart
.EXAMPLE
    tools\Publish-App.ps1 -CopyTo D:\Tools
#>
[CmdletBinding()]
param(
    # Also build the single-file exe (implied when there are copy targets).
    [switch]$SingleFile,
    # Folders to copy the single-file exe to; overrides publish.local.json.
    [string[]]$CopyTo,
    # Do not start the stopped copies again.
    [switch]$NoRestart
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$repo = Split-Path $PSScriptRoot -Parent
$project = Join-Path $repo 'src\DevWorkspaceLauncher.WinUI'
$exeName = 'DevWorkspaceLauncher.WinUI.exe'
$binDir = Join-Path $project 'bin'
$tfm = 'net10.0-windows10.0.26100.0'
$singleExe = Join-Path $project "bin\Release\$tfm\publish-single\$exeName"

if (-not $PSBoundParameters.ContainsKey('CopyTo')) {
    $CopyTo = @()
    $localConfig = Join-Path $repo 'publish.local.json'
    if (Test-Path $localConfig) {
        $config = Get-Content $localConfig -Raw | ConvertFrom-Json
        if ($config.PSObject.Properties['copyTo']) { $CopyTo = @($config.copyTo) }
        Write-Host "Copy targets from publish.local.json: $($CopyTo -join ', ')"
    }
}
$buildSingle = $SingleFile -or $CopyTo.Count -gt 0

function Test-UnderFolder([string]$path, [string]$folder) {
    $full = [IO.Path]::GetFullPath($folder).TrimEnd('\') + '\'
    return $path.StartsWith($full, [StringComparison]::OrdinalIgnoreCase)
}

# 1. Stop the copies that lock the output.
$stopped = @()
foreach ($process in Get-Process -Name ([IO.Path]::GetFileNameWithoutExtension($exeName)) -ErrorAction SilentlyContinue) {
    $path = $process.Path
    if (-not $path) { continue }
    $locks = (Test-UnderFolder $path $binDir) -or @($CopyTo | Where-Object { Test-UnderFolder $path $_ }).Count -gt 0
    if (-not $locks) { continue }
    Write-Host "Stopping $path (pid $($process.Id))"
    Stop-Process -Id $process.Id -Force
    $process.WaitForExit(10000) | Out-Null
    $stopped += $path
}

function Invoke-Publish([string[]]$extra) {
    Write-Host "dotnet publish -c Release $extra" -ForegroundColor Cyan
    & dotnet publish $project -c Release @extra
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish $extra failed (exit code $LASTEXITCODE)." }
}

# 2-3. Publish.
Invoke-Publish @()
if ($buildSingle) { Invoke-Publish @('-p:SingleFile=true') }

# 4. Copy the single-file exe. A missing target is reported, not skipped silently.
$copyFailed = $false
foreach ($target in $CopyTo) {
    if (-not (Test-Path $target -PathType Container)) {
        Write-Warning "Copy target $target is not available; the single-file exe was not copied there."
        $copyFailed = $true
        continue
    }
    Copy-Item $singleExe $target -Force
    Write-Host "Copied $exeName to $target"
}

# 5. Start the stopped copies again.
if (-not $NoRestart) {
    foreach ($path in $stopped | Select-Object -Unique) {
        if (Test-Path $path) {
            Write-Host "Starting $path"
            Start-Process $path
        }
    }
}

if ($copyFailed) { exit 2 }
