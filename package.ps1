# Build and pack a release zip: dist\MeoGoPhim-v<version>-windows.zip
# The zip holds MeoGoPhim.exe, README.md and LICENSE.
$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot
& "$PSScriptRoot\build.ps1"

$version = (Get-Item build\MeoGoPhim.exe).VersionInfo.FileVersion -replace '\.0$', ''
$name = "MeoGoPhim-v$version-windows"
$stage = Join-Path "dist" $name
if (Test-Path $stage) { Remove-Item -Recurse -Force $stage }
New-Item -ItemType Directory -Force $stage | Out-Null
Copy-Item build\MeoGoPhim.exe, README.md, LICENSE $stage

$zip = Join-Path "dist" "$name.zip"
if (Test-Path $zip) { Remove-Item -Force $zip }
Compress-Archive -Path "$stage\*" -DestinationPath $zip
Remove-Item -Recurse -Force $stage
Write-Host "OK -> $zip"
