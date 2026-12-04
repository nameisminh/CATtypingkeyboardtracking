# Build MeoGoPhim.exe with the C# compiler that ships with Windows (.NET Framework 4.x).
# Nothing to install. Output: build\MeoGoPhim.exe
$ErrorActionPreference = "Stop"
$csc = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) { $csc = Join-Path $env:WINDIR "Microsoft.NET\Framework\v4.0.30319\csc.exe" }
if (-not (Test-Path $csc)) { throw "csc.exe not found. .NET Framework 4.x is required (built into Windows 10/11)." }

Set-Location $PSScriptRoot
New-Item -ItemType Directory -Force build | Out-Null
# Windows khoá exe đang chạy nhưng vẫn cho đổi tên: dời nó sang .old để build được ngay,
# rồi bấm "Tải lại" trong menu của mèo để nạp bản mới.
$exe = "build\MeoGoPhim.exe"; $old = "build\MeoGoPhim.old.exe"
if (Test-Path $old) { try { Remove-Item $old -Force } catch { } }
if (Test-Path $exe) {
    try { [IO.File]::OpenWrite((Resolve-Path $exe)).Close() }
    catch { if (-not (Test-Path $old)) { Rename-Item $exe "MeoGoPhim.old.exe" } }
}
# UI Automation (phát hiện ô mật khẩu) nằm trong thư mục WPF của .NET Framework
$wpf = Join-Path (Split-Path $csc) "WPF"
# Sound packs in sounds\<id>\ are embedded as resources named snd/<id>/<file>
$res = @(Get-ChildItem sounds -Recurse -File | ForEach-Object { "/resource:$($_.FullName),snd/$($_.Directory.Name)/$($_.Name)" })
# Ghi chú cập nhật hiện trong app (cửa sổ "Có gì mới")
$res += "/resource:$((Resolve-Path CHANGELOG.md).Path),CHANGELOG.md"
# Phông có sẵn (giống trang web): assets\fonts\*.ttf nhúng dạng font/<file>
$res += @(Get-ChildItem assets\fonts -Filter *.ttf | ForEach-Object { "/resource:$($_.FullName),font/$($_.Name)" })
# Phần Rust (core\, đọc file âm thanh): build ra meogo_core.dll rồi nhúng vào exe. App tự giải nén ra khi chạy.
# Máy không có Rust thì bỏ qua: app vẫn chạy, đọc âm thanh bằng cách cũ.
if (Get-Command cargo -ErrorAction SilentlyContinue) {
    Push-Location core
    & cargo build --release --quiet
    $cargoOk = $LASTEXITCODE -eq 0
    Pop-Location
    if (-not $cargoOk) { throw "Rust build failed (core\)." }
    $res += "/resource:$((Resolve-Path core\target\release\meogo_core.dll).Path),meogo_core.dll"
} else { Write-Host "cargo not found: building without meogo_core.dll" }
# Biên dịch mọi file .cs trong src\ (mã chia theo phần, xem bảng file trong README)
& $csc /nologo /target:winexe /codepage:65001 /optimize+ /out:build\MeoGoPhim.exe /lib:"$wpf" @res /win32icon:assets\app.ico `
    /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:UIAutomationClient.dll /r:UIAutomationTypes.dll /r:WindowsBase.dll /r:System.Web.Extensions.dll `
    /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll `
    src\*.cs
if ($LASTEXITCODE -ne 0) { throw "Build failed." }
Write-Host "OK -> build\MeoGoPhim.exe"

# ---- Trình cài: build\MeoGoPhim-Setup.exe (chứa sẵn MeoGoPhim.exe bên trong) ----
# Số phiên bản của trình cài lấy theo app
$ver = (Get-Item build\MeoGoPhim.exe).VersionInfo.FileVersion
$verCs = "build\SetupVersion.cs"
[IO.File]::WriteAllText((Join-Path $PSScriptRoot $verCs), "[assembly: System.Reflection.AssemblyVersion(`"$ver`")]`r`n[assembly: System.Reflection.AssemblyFileVersion(`"$ver`")]`r`n", (New-Object Text.UTF8Encoding $false))
& $csc /nologo /target:winexe /codepage:65001 /optimize+ /out:build\MeoGoPhim-Setup.exe /win32icon:assets\app.ico `
    /resource:build\MeoGoPhim.exe,app.exe /resource:assets\app.ico,app.ico `
    /r:System.Windows.Forms.dll /r:System.Drawing.dll `
    setup\Setup.cs $verCs
if ($LASTEXITCODE -ne 0) { throw "Setup build failed." }
Write-Host "OK -> build\MeoGoPhim-Setup.exe"
