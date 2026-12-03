# Build and pack a release:
#   dist\MeoGoPhim-v<version>-windows.zip          (MeoGoPhim.exe, Cai-dat.cmd, README.md, LICENSE)
#   dist\MeoGoPhim-v<version>-windows.zip.sha256   (checksum the in-app updater requires)
#   dist\MeoGoPhim-Setup-v<version>.exe             (one-file installer for new users)
#   dist\winget\...                                 (winget manifests for this version)
# Optional code signing: set $env:MEO_SIGN_PFX (path to .pfx) and $env:MEO_SIGN_PASS before running.
$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot
& "$PSScriptRoot\build.ps1"

# ---- Ký số (tuỳ chọn) ----
if ($env:MEO_SIGN_PFX) {
    $signtool = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin\*\x64\signtool.exe" -ErrorAction SilentlyContinue | Sort-Object FullName | Select-Object -Last 1
    if (-not $signtool) { throw "MEO_SIGN_PFX is set but signtool.exe was not found (install the Windows SDK)." }
    & $signtool.FullName sign /f $env:MEO_SIGN_PFX /p $env:MEO_SIGN_PASS /fd SHA256 /tr http://timestamp.digicert.com /td SHA256 build\MeoGoPhim.exe
    if ($LASTEXITCODE -ne 0) { throw "Signing failed." }
    Write-Host "Signed build\MeoGoPhim.exe"
} else {
    Write-Host "(not signed: set MEO_SIGN_PFX / MEO_SIGN_PASS to sign)"
}

$version = (Get-Item build\MeoGoPhim.exe).VersionInfo.FileVersion -replace '\.0$', ''
$name = "MeoGoPhim-v$version-windows"
$stage = Join-Path "dist" $name
if (Test-Path $stage) { Remove-Item -Recurse -Force $stage }
New-Item -ItemType Directory -Force $stage | Out-Null
Copy-Item build\MeoGoPhim.exe, README.md, LICENSE $stage
# Bấm đúp để cài vào máy (Start Menu, gỡ cài đặt trong Settings › Apps)
[IO.File]::WriteAllText((Join-Path $stage "Cai-dat.cmd"), "@echo off`r`nstart `"`" `"%~dp0MeoGoPhim.exe`" --install`r`n", [Text.Encoding]::ASCII)

$zip = Join-Path "dist" "$name.zip"
if (Test-Path $zip) { Remove-Item -Force $zip }
Compress-Archive -Path "$stage\*" -DestinationPath $zip
Remove-Item -Recurse -Force $stage

# ---- Mã kiểm tra cho phần tự cập nhật ----
$hash = (Get-FileHash $zip -Algorithm SHA256).Hash.ToLowerInvariant()
[IO.File]::WriteAllText("$zip.sha256", "$hash  $name.zip`n", [Text.Encoding]::ASCII)

# ---- Trình cài một file (tải về, bấm đúp là cài) ----
$setup = Join-Path "dist" "MeoGoPhim-Setup-v$version.exe"
Copy-Item build\MeoGoPhim-Setup.exe $setup -Force
Write-Host "OK -> $setup"

# ---- winget manifests ----
$id = "nameisminh.MeoGoPhim"
$wg = Join-Path "dist\winget\manifests\n\nameisminh\MeoGoPhim" $version
if (Test-Path $wg) { Remove-Item -Recurse -Force $wg }
New-Item -ItemType Directory -Force $wg | Out-Null
$url = "https://github.com/nameisminh/CATtypingkeyboardtracking/releases/download/v$version/$name.zip"
$utf8 = New-Object Text.UTF8Encoding($false)
[IO.File]::WriteAllText((Join-Path $wg "$id.yaml"), @"
# yaml-language-server: `$schema=https://aka.ms/winget-manifest.version.1.28.0.schema.json

PackageIdentifier: $id
PackageVersion: $version
DefaultLocale: en-US
ManifestType: version
ManifestVersion: 1.28.0
"@, $utf8)
[IO.File]::WriteAllText((Join-Path $wg "$id.installer.yaml"), @"
# yaml-language-server: `$schema=https://aka.ms/winget-manifest.installer.1.28.0.schema.json

PackageIdentifier: $id
PackageVersion: $version
InstallerType: zip
NestedInstallerType: portable
NestedInstallerFiles:
- RelativeFilePath: MeoGoPhim.exe
  PortableCommandAlias: meogophim
Installers:
- Architecture: x64
  InstallerUrl: $url
  InstallerSha256: $($hash.ToUpperInvariant())
- Architecture: x86
  InstallerUrl: $url
  InstallerSha256: $($hash.ToUpperInvariant())
ManifestType: installer
ManifestVersion: 1.28.0
"@, $utf8)
[IO.File]::WriteAllText((Join-Path $wg "$id.locale.en-US.yaml"), @"
# yaml-language-server: `$schema=https://aka.ms/winget-manifest.defaultLocale.1.28.0.schema.json

PackageIdentifier: $id
PackageVersion: $version
PackageLocale: en-US
Publisher: nameisminh
PublisherUrl: https://github.com/nameisminh
PackageName: Meo Go Phim (Typing Cat)
PackageUrl: https://github.com/nameisminh/CATtypingkeyboardtracking
License: MIT
LicenseUrl: https://github.com/nameisminh/CATtypingkeyboardtracking/blob/main/LICENSE
ShortDescription: A little desktop cat that types along with you, with key sounds, combos and daily typing stats.
Tags:
- desktop-pet
- typing
- keyboard
- cat
ReleaseNotesUrl: https://github.com/nameisminh/CATtypingkeyboardtracking/releases/tag/v$version
ManifestType: defaultLocale
ManifestVersion: 1.28.0
"@, $utf8)

Write-Host "OK -> $zip"
Write-Host "OK -> $zip.sha256"
Write-Host "OK -> $wg"
