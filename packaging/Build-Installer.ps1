[CmdletBinding()]
param(
    [switch]$SkipTests
)

$ErrorActionPreference = "Stop"

$RepoRoot = Split-Path -Parent $PSScriptRoot
$Project = Join-Path $RepoRoot "src\FocusForge.App\FocusForge.App.csproj"
$PublishDir = Join-Path $RepoRoot "dist\publish\FocusForgeTimer"
$InstallerDir = Join-Path $RepoRoot "dist\FocusForgeTimer-Installer"
$ZipPath = Join-Path $RepoRoot "FocusForgeTimer-Installer.zip"
$IconPath = Join-Path $RepoRoot "src\FocusForge.App\Assets\FocusForge.ico"

if (-not $SkipTests) {
    dotnet test (Join-Path $RepoRoot "FocusForge.sln")
}

dotnet publish $Project -c Release -r win-x64 --self-contained true -p:PublishReadyToRun=true -p:PublishSingleFile=false -o $PublishDir

Get-ChildItem -Path $PublishDir -Recurse -Filter "*.pdb" | Remove-Item -Force

if (Test-Path $InstallerDir) {
    Remove-Item -LiteralPath $InstallerDir -Recurse -Force
}

New-Item -ItemType Directory -Force -Path (Join-Path $InstallerDir "app") | Out-Null
Copy-Item -Path (Join-Path $PublishDir "*") -Destination (Join-Path $InstallerDir "app") -Recurse -Force
Copy-Item -Path (Join-Path $PSScriptRoot "Install-FocusForge.ps1") -Destination $InstallerDir -Force
Copy-Item -Path (Join-Path $PSScriptRoot "Install-FocusForge.cmd") -Destination $InstallerDir -Force
Copy-Item -Path (Join-Path $PSScriptRoot "Uninstall-FocusForge.ps1") -Destination $InstallerDir -Force
Copy-Item -Path $IconPath -Destination (Join-Path $InstallerDir "FocusForge.ico") -Force

$shell = New-Object -ComObject WScript.Shell
$installerShortcut = $shell.CreateShortcut((Join-Path $InstallerDir "Install FocusForge Timer.lnk"))
$installerShortcut.TargetPath = "powershell.exe"
$installerShortcut.Arguments = "-ExecutionPolicy Bypass -NoProfile -File `".\Install-FocusForge.ps1`" -Launch"
$installerShortcut.WorkingDirectory = $InstallerDir
$installerShortcut.Description = "Install FocusForge Timer"
$installerShortcut.IconLocation = (Join-Path $InstallerDir "FocusForge.ico")
$installerShortcut.Save()

@"
FocusForge Timer Installer

Install per-user:
  Double-click "Install FocusForge Timer"
  or double-click Install-FocusForge.cmd

Installer icon:
  FocusForge.ico is included in this folder and applied to the installer shortcut.

Install per-user from PowerShell:
  Right-click Install-FocusForge.ps1 and choose "Run with PowerShell"

Install all users, requires admin PowerShell:
  .\Install-FocusForge.ps1 -AllUsers

Install and launch:
  .\Install-FocusForge.ps1 -Launch

Default install location:
  %LOCALAPPDATA%\Programs\FocusForge Timer

Uninstall:
  Windows Settings > Apps > Installed apps > FocusForge Timer > Uninstall
  or run Uninstall-FocusForge.ps1 from the install folder.
"@ | Set-Content -Path (Join-Path $InstallerDir "README-INSTALL.txt") -Encoding UTF8

if (Test-Path $ZipPath) {
    Remove-Item -LiteralPath $ZipPath -Force
}

Compress-Archive -Path (Join-Path $InstallerDir "*") -DestinationPath $ZipPath -Force

Remove-Item -LiteralPath $PublishDir -Recurse -Force
Remove-Item -LiteralPath $InstallerDir -Recurse -Force
if (Test-Path (Join-Path $RepoRoot "dist\publish")) {
    Remove-Item -LiteralPath (Join-Path $RepoRoot "dist\publish") -Recurse -Force
}

Write-Host "Installer zip: $ZipPath"
