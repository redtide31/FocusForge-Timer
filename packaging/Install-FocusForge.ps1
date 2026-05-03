# FocusForge Timer per-user/all-users installer.
# Run from the generated installer folder that contains an "app" subfolder.

[CmdletBinding()]
param(
    [switch]$AllUsers,
    [switch]$NoDesktopShortcut,
    [switch]$Launch
)

$ErrorActionPreference = "Stop"

$AppName = "FocusForge Timer"
$AppId = "FocusForgeTimer"
$Publisher = "FocusForge"
$Version = "1.0.0"
$ExeName = "FocusForge.App.exe"
$ScriptRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$SourceApp = Join-Path $ScriptRoot "app"

function Test-IsAdministrator {
    $identity = [Security.Principal.WindowsIdentity]::GetCurrent()
    $principal = [Security.Principal.WindowsPrincipal]::new($identity)
    return $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
}

if (-not (Test-Path $SourceApp)) {
    throw "Installer is missing the app folder: $SourceApp"
}

if ($AllUsers -and -not (Test-IsAdministrator)) {
    throw "All-users install requires an elevated PowerShell session. Run without -AllUsers for a per-user install."
}

$InstallRoot = if ($AllUsers) {
    Join-Path $env:ProgramFiles $AppName
} else {
    Join-Path $env:LOCALAPPDATA "Programs\$AppName"
}

$StartMenuDir = if ($AllUsers) {
    Join-Path $env:ProgramData "Microsoft\Windows\Start Menu\Programs"
} else {
    Join-Path $env:APPDATA "Microsoft\Windows\Start Menu\Programs"
}

$DesktopDir = if ($AllUsers) {
    [Environment]::GetFolderPath("CommonDesktopDirectory")
} else {
    [Environment]::GetFolderPath("DesktopDirectory")
}

$ExePath = Join-Path $InstallRoot $ExeName
$UninstallScript = Join-Path $InstallRoot "Uninstall-FocusForge.ps1"
$StartShortcut = Join-Path $StartMenuDir "$AppName.lnk"
$DesktopShortcut = Join-Path $DesktopDir "$AppName.lnk"

Write-Host "Installing $AppName to $InstallRoot"

New-Item -ItemType Directory -Force -Path $InstallRoot | Out-Null
Copy-Item -Path (Join-Path $SourceApp "*") -Destination $InstallRoot -Recurse -Force

Copy-Item -Path (Join-Path $ScriptRoot "Uninstall-FocusForge.ps1") -Destination $UninstallScript -Force

$shell = New-Object -ComObject WScript.Shell
$shortcut = $shell.CreateShortcut($StartShortcut)
$shortcut.TargetPath = $ExePath
$shortcut.WorkingDirectory = $InstallRoot
$shortcut.Description = "Launch FocusForge Timer"
$shortcut.IconLocation = "$ExePath,0"
$shortcut.Save()

if (-not $NoDesktopShortcut) {
    $shortcut = $shell.CreateShortcut($DesktopShortcut)
    $shortcut.TargetPath = $ExePath
    $shortcut.WorkingDirectory = $InstallRoot
    $shortcut.Description = "Launch FocusForge Timer"
    $shortcut.IconLocation = "$ExePath,0"
    $shortcut.Save()
}

$UninstallCommand = "powershell.exe -ExecutionPolicy Bypass -NoProfile -File `"$UninstallScript`""
$RegRoot = if ($AllUsers) {
    "HKLM:\Software\Microsoft\Windows\CurrentVersion\Uninstall\$AppId"
} else {
    "HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\$AppId"
}

New-Item -Path $RegRoot -Force | Out-Null
New-ItemProperty -Path $RegRoot -Name DisplayName -Value $AppName -PropertyType String -Force | Out-Null
New-ItemProperty -Path $RegRoot -Name DisplayVersion -Value $Version -PropertyType String -Force | Out-Null
New-ItemProperty -Path $RegRoot -Name Publisher -Value $Publisher -PropertyType String -Force | Out-Null
New-ItemProperty -Path $RegRoot -Name InstallLocation -Value $InstallRoot -PropertyType String -Force | Out-Null
New-ItemProperty -Path $RegRoot -Name DisplayIcon -Value $ExePath -PropertyType String -Force | Out-Null
New-ItemProperty -Path $RegRoot -Name UninstallString -Value $UninstallCommand -PropertyType String -Force | Out-Null
New-ItemProperty -Path $RegRoot -Name QuietUninstallString -Value "$UninstallCommand -Quiet" -PropertyType String -Force | Out-Null
New-ItemProperty -Path $RegRoot -Name NoModify -Value 1 -PropertyType DWord -Force | Out-Null
New-ItemProperty -Path $RegRoot -Name NoRepair -Value 1 -PropertyType DWord -Force | Out-Null

Write-Host "$AppName installed successfully."
Write-Host "Start Menu shortcut: $StartShortcut"
if (-not $NoDesktopShortcut) {
    Write-Host "Desktop shortcut: $DesktopShortcut"
}

if ($Launch) {
    Start-Process -FilePath $ExePath -WorkingDirectory $InstallRoot
}
