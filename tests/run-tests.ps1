# Chạy mọi bài thử tự động với build\MeoGoPhim.exe. Dùng trước mỗi lần ra bản:
#   powershell -ExecutionPolicy Bypass -File .\tests\run-tests.ps1            (build rồi chạy hết)
#   powershell -ExecutionPolicy Bypass -File .\tests\run-tests.ps1 -NoBuild   (dùng build\ sẵn có)
#   powershell -ExecutionPolicy Bypass -File .\tests\run-tests.ps1 Picker     (chỉ các bài có tên chứa "Picker")
# Mỗi bài thử là một file tests\<Tên>.cs (biên dịch kèm TestKit.cs). Bài thử in "PASS"/"FAIL" từng mục.
# Một số bài bấm chuột thật vào cửa sổ Cài đặt: đừng dùng chuột trong lúc chạy (khoảng 1–2 phút).
# Dữ liệu thử nằm trong thư mục tạm, không đụng tới thiết lập thật; mèo thật đang chạy (nếu có) không bị tắt.
param([string]$Filter = "", [switch]$NoBuild)
$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot
Set-Location $root
$csc = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) { $csc = Join-Path $env:WINDIR "Microsoft.NET\Framework\v4.0.30319\csc.exe" }

if (-not $NoBuild) { & "$root\build.ps1" | Out-Null }
$exe = Join-Path $root "build\MeoGoPhim.exe"
if (-not (Test-Path $exe)) { throw "Chưa có build\MeoGoPhim.exe: chạy build.ps1 trước." }

$bin = Join-Path $PSScriptRoot "bin"
New-Item -ItemType Directory -Force $bin | Out-Null
$tests = Get-ChildItem $PSScriptRoot -Filter *.cs | Where-Object { $_.Name -ne "TestKit.cs" -and $_.BaseName -like "*$Filter*" } | Sort-Object Name
$failed = @()
$sw = [Diagnostics.Stopwatch]::StartNew()
foreach ($t in $tests) {
    Write-Host ""
    Write-Host "== $($t.BaseName)" -ForegroundColor Cyan
    $out = Join-Path $bin "$($t.BaseName).exe"
    & $csc /nologo /target:exe /codepage:65001 /out:$out /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll "$PSScriptRoot\TestKit.cs" $t.FullName
    if ($LASTEXITCODE -ne 0) { Write-Host "  FAIL  không biên dịch được" -ForegroundColor Red; $failed += $t.BaseName; continue }
    $data = Join-Path ([IO.Path]::GetTempPath()) ("MeoGoPhim-test-" + [Guid]::NewGuid().ToString("N"))
    $p = Start-Process $out -ArgumentList "`"$exe`"", "`"$data`"" -NoNewWindow -Wait -PassThru
    if ($p.ExitCode -ne 0) { $failed += $t.BaseName }
}
Write-Host ""
$secs = [int]$sw.Elapsed.TotalSeconds
if ($failed.Count -eq 0) { Write-Host "Tất cả $($tests.Count) bài thử đạt ($secs giây)." -ForegroundColor Green; exit 0 }
Write-Host "$($failed.Count) / $($tests.Count) bài thử có lỗi: $($failed -join ', ') ($secs giây)" -ForegroundColor Red
exit 1
