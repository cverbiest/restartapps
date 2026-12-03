<#
.SYNOPSIS
    Runs once inside the screenshot VM, at the first logon after the unattended install: makes the
    desktop quiet and steady for screenshots, then writes C:\setup-done.txt for New-CaptureVM.ps1.

.DESCRIPTION
    Windows PowerShell 5.1. Each setting is tried on its own: one that fails is logged and skipped.
#>
$log = 'C:\setup-log.txt'

function Set-Value([string]$Key, [string]$Name, $Value, [string]$Type = 'DWord') {
    try {
        if (-not (Test-Path $Key)) { New-Item -Path $Key -Force | Out-Null }
        New-ItemProperty -Path $Key -Name $Name -Value $Value -PropertyType $Type -Force | Out-Null
    }
    catch { Add-Content $log "Failed: $Key\$Name - $_" }
}

# Never sleep, lock or blank the screen: screenshots need a live desktop.
powercfg /change monitor-timeout-ac 0
powercfg /change standby-timeout-ac 0
powercfg /hibernate off
Set-Value 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\Personalization' NoLockScreen 1
Set-Value 'HKCU:\Control Panel\Desktop' ScreenSaveActive '0' String
net accounts /maxpwage:unlimited | Out-Null

# No updates, tips or notifications appearing in the middle of a shot.
Set-Value 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU' NoAutoUpdate 1
try { Stop-Service wuauserv -Force; Set-Service wuauserv -StartupType Disabled } catch { Add-Content $log "wuauserv: $_" }
Set-Value 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\CloudContent' DisableWindowsConsumerFeatures 1
Set-Value 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\CloudContent' DisableSoftLanding 1
Set-Value 'HKCU:\Software\Microsoft\Windows\CurrentVersion\PushNotifications' ToastEnabled 0
Set-Value 'HKCU:\Software\Microsoft\Windows\CurrentVersion\UserProfileEngagement' ScoobeSystemSettingEnabled 0
$cdm = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager'
foreach ($name in 'SoftLandingEnabled', 'SystemPaneSuggestionsEnabled', 'SubscribedContent-338389Enabled',
    'SubscribedContent-310093Enabled', 'SubscribedContent-338388Enabled') {
    Set-Value $cdm $name 0
}

# A network the launcher can show as private, not "unidentified".
try { Get-NetConnectionProfile | Set-NetConnectionProfile -NetworkCategory Private } catch { Add-Content $log "Network profile: $_" }

Set-Content 'C:\setup-done.txt' (Get-Date -Format s)
