# Build MeoGoPhim.exe with the C# compiler that ships with Windows (.NET Framework 4.x).
# Nothing to install. Output: build\MeoGoPhim.exe
$ErrorActionPreference = "Stop"
$csc = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) { $csc = Join-Path $env:WINDIR "Microsoft.NET\Framework\v4.0.30319\csc.exe" }
if (-not (Test-Path $csc)) { throw "csc.exe not found. .NET Framework 4.x is required (built into Windows 10/11)." }

Set-Location $PSScriptRoot
New-Item -ItemType Directory -Force build | Out-Null
& $csc /nologo /target:winexe /codepage:65001 /optimize+ /out:build\MeoGoPhim.exe `
    /r:System.Windows.Forms.dll /r:System.Drawing.dll src\MeoGoPhim.cs src\SettingsForm.cs src\Looks.cs
if ($LASTEXITCODE -ne 0) { throw "Build failed." }
Write-Host "OK -> build\MeoGoPhim.exe"
