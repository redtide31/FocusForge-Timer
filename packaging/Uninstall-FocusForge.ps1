[CmdletBinding()]
param(
    [switch]$Quiet
)

$ErrorActionPreference = "Stop"

$AppName = "FocusForge Timer"
$AppId = "FocusForgeTimer"
$InstallRoot = Split-Path -Parent $MyInvocation.MyCommand.Path

$UserStartShortcut = Join-Path $env:APPDATA "Microsoft\Windows\Start Menu\Programs\$AppName.lnk"
$AllStartShortcut = Join-Path $env:ProgramData "Microsoft\Windows\Start Menu\Programs\$AppName.lnk"
$UserDesktopShortcut = Join-Path ([Environment]::GetFolderPath("DesktopDirectory")) "$AppName.lnk"
$AllDesktopShortcut = Join-Path ([Environment]::GetFolderPath("CommonDesktopDirectory")) "$AppName.lnk"

Get-Process FocusForge.App -ErrorAction SilentlyContinue | Stop-Process -Force

foreach ($shortcut in @($UserStartShortcut, $AllStartShortcut, $UserDesktopShortcut, $AllDesktopShortcut)) {
    if (Test-Path $shortcut) {
        Remove-Item -LiteralPath $shortcut -Force
    }
}

foreach ($regPath in @(
    "HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\$AppId",
    "HKLM:\Software\Microsoft\Windows\CurrentVersion\Uninstall\$AppId"
)) {
    if (Test-Path $regPath) {
        try { Remove-Item -Path $regPath -Recurse -Force } catch { }
    }
}

$cleanup = Join-Path $env:TEMP "FocusForgeTimerCleanup.cmd"
@"
@echo off
timeout /t 2 /nobreak >nul
rmdir /s /q "$InstallRoot"
del "%~f0"
"@ | Set-Content -Path $cleanup -Encoding ASCII

Start-Process -FilePath "cmd.exe" -ArgumentList "/c `"$cleanup`"" -WindowStyle Hidden

if (-not $Quiet) {
    Write-Host "$AppName has been uninstalled."
}
