# Mèo Gõ Phím (Typing Cat): Tổng quát dự án

> Bản tóm tắt toàn bộ dự án để chuyển sang phiên làm việc, máy hoặc công cụ khác.
> Cập nhật: 03/12/2026 · Phiên bản hiện tại: **v3.1.1**
>
> Các mục 4, 5 (lịch sử và tính năng) mới ghi tới v1.5. Từ v2.0 xem thêm `docs/TONG-QUAN.md`, commit và các ghi chú Release trên GitHub.
>
> **v3.1.1:** bàn phím lưu sẵn thành ảnh (`Desk.PaintKeyboardCached`, chỉ vẽ lại phím đang sáng), khung hình vẽ thẳng vào DIB giữ suốt đời cửa sổ, rảnh 15 khung/giây, dọn RAM sau khi đóng Cài đặt (`TrimMemory`); bố cục 40 / 75 / 89 (TKL); tiếng mèo thu thật (`sounds/cat/meow.wav` nhúng thành `snd/cat/meow.wav`, `KeySound.MeowSample` + `Repitch` đổi cao độ mỗi lần; `SynthMeow` chỉ dùng khi thiếu file); tuỳ chỉnh thông báo (`CatForm.NotifyIds`, `Balloon(id, …)`, `notify`/`notifyoff`); ghi chú cập nhật (`CHANGELOG.md` nhúng trong exe, `Notes.cs`: cửa sổ `NotesForm` trước khi cập nhật, sau khi cập nhật theo `seenver`, và trong Cài đặt › Chung).
>
> **v3.1.0:** 29 loại mèo (hoạ tiết mới `PatSpots`, `PatTortie`; cờ `BigEars`, `Wrinkles`), 38 mẫu bàn phím (`CapFade` phím chuyển màu, chất liệu 4 carbon / 5 cẩm thạch, `k_fade`), 8 kiểu chuột vẽ lại (`Desk.MouseShapeCount`, `MousePreview`), bảng chọn màu `ColorPopup` (pha màu theo giọt, hoàn tác, màu vừa dùng), biểu cảm tuỳ chỉnh (`CatForm.ExprIds`, `Ex(id, mặc định)`, `cfg.Faces` dạng `save:12;copy:-1`, `ExprOn`), khởi động với quyền Admin trên trang Tổng quan (`SetAdminStartup`, exe tự chạy `--task-on/--task-off` qua UAC), dữ liệu nằm cạnh exe trong `MeoGoPhim-data` (chép từ `%APPDATA%` lần đầu, `Settings.Backup` giữ bản dự phòng), xuất/nhập cài đặt (`Settings.Export/Import`, bỏ qua `PersonalKeys`), thẻ bật/tắt 2 cột từ trang Bàn phím trở xuống (`GridToggleRow`), bỏ tiếng rừ rừ.
>
> **v3.0.0:** trang Tổng quan + xem trước 3D (LivePreview chiếu phối cảnh theo lưới ô), chế độ gọn (`ShowHelp`), tuỳ chỉnh chữ combo/lời khen/màu/cỡ, câu nhắc nghỉ, hành động chuột trái (`LeftClick`), menu chuột phải chỉ còn Cài đặt/kích thước/âm lượng/tải lại; menu khay riêng (Cài đặt, hiện/ẩn, khoá, thoát). Cài đặt có 9 trang, `PageOverview = 0`.
>
> **v2.5.0** (code mới ở `src/Play.cs`):
> - Cuộn len, cho mèo ăn (500 phím = 1 cá), tiếng meo, nhắc nghỉ mắt, WPM + kỷ lục mỗi ngày.
> - Chế độ họp: đọc registry `CapabilityAccessManager\ConsentStore\microphone` (chỉ đọc) để biết micro đang dùng.
> - 12 thành tựu cộng dồn (không điểm danh), 4 phụ kiện thưởng bị khoá tới khi đạt; thẻ tổng kết tuần PNG.
> - Cài đặt chia lại 8 trang + thanh "trên trang này"; màn hình chào mừng làm lại (cột trái 300px, kiểu có sẵn).
>
> **v2.4.1:** thò chân lên chuột, nhấc/đung đưa/thả mèo, vuốt cho mèo thư giãn, sửa lỗi hình khi đổi kiểu chuột.
>
> **v2.4.0:**
> - Tự cập nhật (kiểm tra SHA-256, hiện ghi chú thay đổi).
> - Cài/gỡ cài đặt ngay trong exe, kèm manifest winget và kịch bản ký số.
> - Sửa rò icon khay.
> - Mục tiêu số phím mỗi ngày, xuất thống kê ra CSV.
> - Tiết kiệm pin, đồ theo dịp lễ.

---

## 1. Dự án là gì

Ứng dụng "thú cưng trên desktop" cho Windows. Một nhân vật nhỏ ngồi trên màn hình, có bàn phím và chuột riêng, và gõ phím theo người dùng.

- Ý tưởng lấy từ một video TikTok. Toàn bộ hình ảnh được vẽ lại từ đầu bằng code, không dùng hình của video gốc.
- Ngôn ngữ: **C# WinForms, .NET Framework 4.x**. Build bằng `csc.exe` có sẵn trong Windows, không cần cài Visual Studio hay SDK.
- Kết quả: một file `MeoGoPhim.exe` (~150 KB), chạy ngay trên Windows 10/11.
- **Quyền riêng tư:** app không ghi lại, không lưu và không gửi đi phím nào. Phím bấm chỉ dùng để tạo hoạt ảnh và đếm tổng số lần bấm mỗi ngày.

---

## 2. Nơi lưu trữ

| Thứ | Vị trí |
|---|---|
| Repo trên máy | `C:\Users\ming\Documents\GitHub\typingkeyboardtracking` |
| Repo GitHub | `https://github.com/nameisminh/typingkeyboardtracking` |
| Release | `https://github.com/nameisminh/typingkeyboardtracking/releases/tag/v1.5.0` |
| Dữ liệu của app trên máy người dùng | `%APPDATA%\MeoGoPhim\` |

**Trạng thái GitHub:**
- Nhánh `main` đã đẩy lên, commit `bb006f2` ("Meo Go Phim v1.5.0…").
- Release **v1.5.0** (Latest) đã đăng, có 3 file: `MeoGoPhim-v1.5.0-windows.zip` và 2 gói mã nguồn GitHub tự tạo.
- Bản nháp release thừa đã xoá.
- **Repo đang ở chế độ Private.** Lần đổi sang Public gần nhất đã dừng giữa chừng, ở bước xác nhận cuối. Cần kiểm tra lại trong Settings → Danger Zone → Change visibility.

---

## 3. Cấu trúc repo

```
src/MeoGoPhim.cs        Cửa sổ nhân vật, hoạt ảnh, hook phím/chuột, menu, khay hệ thống,
                        thiết lập (Settings), lịch sử theo ngày (History), quyền Admin
src/SettingsForm.cs     Cửa sổ Cài đặt (6 trang) + các control tự vẽ (Toggle, Chip,
                        PickTile, ColorField, NavList, DayChart, CardPanel)
src/Looks.cs            Vẽ nhân vật (CharArt, Species), 20 mẫu bàn phím (KbStyle),
                        bố cục phím (KeyLayout), vẽ bàn phím + chuột (Desk), đọc ảnh PNG
build.ps1               Build → build\MeoGoPhim.exe
package.ps1             Build + đóng gói → dist\MeoGoPhim-v<phiên bản>-windows.zip
README.md               Hướng dẫn song ngữ EN/VI
LICENSE                 MIT, Copyright (c) 2026 nameisminh
.gitignore              Bỏ qua build/, dist/, *.exe, *.zip
docs/images/            themes.png, characters.png, faces.png, settings.png (ảnh xem trước)
docs/TONG-QUAN.md       Nhật ký phát triển chi tiết (tiếng Việt)
TONG-QUAT.md            File này (chưa commit)
```

---

## 4. Lịch sử phiên bản

| Bản | Nội dung chính |
|---|---|
| **v1.0** | Mèo đen gõ bàn phím 5 hàng (tay trái/phải theo vị trí phím), phím sáng lên, tên phím bay lên, click chuột thì mèo bấm chuột. Mắt nhìn theo con trỏ, chớp mắt, vẫy đuôi, ngủ sau 45 giây, thả tim. Kéo để di chuyển. Menu chuột phải và biểu tượng khay. Tuỳ chọn kích thước, luôn trên cùng, khởi động cùng Windows. |
| **v1.1** | 7 chủ đề màu, 4 phụ kiện (nơ, tai nghe, mũ len, khăn), nét vẽ đẹp hơn, menu nền tối. |
| **v1.2** | Sửa lỗi không nhận phím trong game chạy quyền Admin (do Windows UIPI). Thêm "Chạy với quyền Admin", tự phát hiện cửa sổ quyền Admin, khởi động quyền Admin qua Task Scheduler. |
| **v1.3** | Giao diện **EN/VI**. Lớp `L` với `L.T("tiếng Việt", "English")`. Lần chạy đầu tự theo ngôn ngữ của Windows. |
| **v1.4** | **Cửa sổ Cài đặt** giao diện tối. **Thời gian hiện tên phím** chỉnh được (0,3–10 giây). **Thống kê số phím từng ngày**: thẻ số liệu, biểu đồ 7/30/90 ngày, bảng chi tiết. |
| **v1.5** | **6 nhân vật** (mèo, cún, thỏ, gấu, gấu trúc, cáo) + **nhân vật từ ảnh PNG** (ảnh khi đang gõ, cỡ ảnh, tay gõ phím, màu tay). **Tên nhân vật**. **20 mẫu bàn phím + chuột** (không dùng thương hiệu). **Ô nhập màu tùy chỉnh** (mã hex hoặc bảng chọn màu) cho nhân vật và bàn phím. Đóng gói lên GitHub. |

---

## 5. Tính năng hiện có (v1.5.0)

### Nhân vật
- Mèo, Cún (tai cụp, vẫy đuôi nhanh khi gõ, thè lưỡi), Thỏ (tai dài, răng thỏ, đuôi bông), Gấu, Gấu trúc (luôn trắng đen, quầng mắt), Cáo (tai to, má trắng, đuôi xù).
- **Ảnh của bạn:** chọn PNG, nên có nền trong suốt.
  - Ảnh được chép vào `%APPDATA%\MeoGoPhim\characters\`.
  - Tuỳ chọn ảnh thứ hai hiện khi đang gõ.
  - Cỡ ảnh Nhỏ/Vừa/Lớn; bật/tắt 2 bàn tay và chọn màu tay.
  - Ảnh nhún khi thở, chúi xuống khi gõ, tối đi khi ngủ.
- **Tên nhân vật** (tối đa 24 ký tự): hiện trên đầu khi được bấm vào, và ở tooltip của biểu tượng khay.

### Màu sắc
- 7 chủ đề màu: Đen mun, Cam mướp, Trắng tuyết, Xám khói, Tam thể, Tuxedo, Đêm Neon. Thêm ô **Tùy chỉnh**.
- Màu tùy chỉnh gồm: lông, mắt, tai trong & mũi, bàn chân, màu hoa văn, kiểu hoa văn (trơn / sọc mướp / tam thể / tuxedo). Đổi màu là tự chuyển sang chủ đề Tùy chỉnh.
- 4 phụ kiện (không áp dụng cho nhân vật ảnh). Kích thước Nhỏ/Vừa/Lớn.

### Bàn phím & chuột
- *Theo chủ đề* + **20 mẫu**:
  - Trắng tối giản, Đen văn phòng, Retro cổ điển, Gaming RGB, Hồng sữa, Matcha, Navy & vàng, Oải hương, Gỗ óc chó, Nhôm bạc
  - Trong suốt RGB, Cyberpunk, Trà sữa, Hồng & đen, Đại dương, Bạc hà sô-cô-la, Hoa anh đào, Mỏng nhẹ, Hoàng hôn, Samurai
- Các mẫu khác nhau ở: màu, đèn nền (không / RGB / neon 2 màu), chất liệu (trơn / gỗ / trong suốt / nhôm), phím mỏng, kiểu chuột (cổ điển / công thái học / esports).
- **Tự phối:** màu thân, phím, phím điểm nhấn, đèn khi bấm, chuột; chọn đèn nền, chất liệu, kiểu chuột.

### Gõ phím
- Bật/tắt hiện tên phím; thời gian hiện từ 0,3 đến 10 giây.
- Ngôn ngữ Tiếng Việt / English.

### Hệ thống
- Hiện/ẩn nhân vật, luôn nằm trên cùng, khởi động cùng Windows, chạy quyền Admin.
- Nút mở thư mục dữ liệu.
- Chỉ cho chạy một bản (mutex `MeoGoPhim_SingleInstance_7f3a`).

### Thống kê
- Thẻ số liệu: hôm nay, tổng cộng, trung bình/ngày, kỷ lục.
- Biểu đồ 7/30/90 ngày (rê chuột để xem từng ngày), bảng chi tiết từng ngày.
- Số của hôm nay tự cập nhật mỗi giây.

### Cách mở Cài đặt
- Chuột phải vào nhân vật → **Cài đặt…** hoặc **Thống kê số phím…**
- Hoặc nháy đúp biểu tượng dưới khay.
- Các trang: 0 Nhân vật · 1 Màu sắc · 2 Bàn phím & chuột · 3 Gõ phím · 4 Hệ thống · 5 Thống kê

---

## 6. Dữ liệu người dùng (`%APPDATA%\MeoGoPhim\`)

| File | Nội dung |
|---|---|
| `settings.txt` | Dạng `khoá=giá trị`. Gồm: `x, y, scale, labels, topmost, today, date, theme, accessory, admin, lang, labelsec, species, petname, png1, png2, pnghands, pngscale, handcol, kbstyle, c_fur, c_eye, c_pink, c_paw, c_patcol, c_pattern, k_body, k_cap, k_accent, k_press, k_mouse, k_glow, k_texture, k_mouseshape` |
| `history.txt` | Mỗi dòng `yyyy-MM-dd=số phím`. Lưu mỗi phút, mỗi 100 phím và khi thoát. Qua nửa đêm, số của ngày cũ được cất vào lịch sử. |
| `characters\` | Bản sao ảnh PNG người dùng chọn (`main-<thời gian>.png`, `typing-<thời gian>.png`) |

Màu được lưu dạng hex `RRGGBB`. Giá trị sai sẽ tự quay về mặc định khi đọc.

---

## 7. Build, đóng gói, kiểm tra

```powershell
cd C:\Users\ming\Documents\GitHub\typingkeyboardtracking
powershell -ExecutionPolicy Bypass -File .\build.ps1     # → build\MeoGoPhim.exe
powershell -ExecutionPolicy Bypass -File .\package.ps1   # → dist\MeoGoPhim-v1.5.0-windows.zip
```

Lấy ảnh để kiểm tra mà không cần mở app thật. Các lệnh này chỉ đổi trong bộ nhớ, không ghi đè thiết lập:

```powershell
.\build\MeoGoPhim.exe --preview chu-de.png vi                 # 7 chủ đề
.\build\MeoGoPhim.exe --preview nhan-vat.png vi chars         # 6 con vật
.\build\MeoGoPhim.exe --preview ban-phim.png vi kb            # 20 mẫu bàn phím
.\build\MeoGoPhim.exe --preview anh.png vi png:C:\duong\dan\nhanvat.png
.\build\MeoGoPhim.exe --settings-shot caidat.png en 5         # chụp cửa sổ Cài đặt, trang 0–5, dữ liệu mẫu
```

Số phiên bản nằm ở `[assembly: AssemblyVersion("…")]` đầu file `src/MeoGoPhim.cs`. `package.ps1` tự đọc số này để đặt tên file zip.

### Tự cập nhật (từ v2.4.0, `src/Update.cs`)

Các bản đã cài hỏi `api.github.com/repos/nameisminh/typingkeyboardtracking/releases/latest` 20 giây sau khi mở và mỗi 6 tiếng. Để **mọi bản cũ (từ v2.4.0 trở lên) đều thấy bản mới**, mỗi lần ra bản phải giữ đúng:

1. Release đăng ở chế độ **Latest** (không Draft, không Pre-release), trên đúng repo này.
2. Tag dạng `vX.Y.Z`, lớn hơn bản trước.
3. Đính kèm file zip do `package.ps1` tạo (`MeoGoPhim-vX.Y.Z-windows.zip`, có `MeoGoPhim.exe` bên trong).
4. Đính kèm **cả** file `MeoGoPhim-vX.Y.Z-windows.zip.sha256`. Thiếu file này, hoặc mã không khớp, thì app không cài.
5. Phần mô tả Release: viết vài dòng đầu thật gọn (gạch đầu dòng). Chúng hiện trong hộp hỏi cập nhật.

### Ra bản mới (tóm tắt)

1. Tăng `AssemblyVersion` trong `src/MeoGoPhim.cs`.
2. Chạy `package.ps1`. Kết quả nằm trong `dist\`: file zip, file `.sha256` và các file manifest winget (`dist\winget\…`).
   - Muốn ký số: đặt `$env:MEO_SIGN_PFX` (đường dẫn file .pfx) và `$env:MEO_SIGN_PASS` trước khi chạy. Cần cài Windows SDK để có `signtool`.
3. Commit, Push, tạo Release `vX.Y.Z` kèm **2 file** (zip + sha256).
4. (Tuỳ chọn) Gửi manifest winget: fork `microsoft/winget-pkgs`, chép thư mục `dist\winget\manifests\…` vào, mở pull request. Lần đầu Microsoft duyệt mất vài ngày.

### Cài vào máy (từ v2.4.0, `src/Install.cs`)

- Trong zip có `Cai-dat.cmd`, chạy `MeoGoPhim.exe --install`: chép exe vào `%LOCALAPPDATA%\Programs\MeoGoPhim`, tạo lối tắt Start Menu, đăng ký trong Settings › Apps. Không cần quyền Admin.
- `MeoGoPhim.exe --uninstall` (hoặc gỡ trong Settings › Apps): gỡ lối tắt, khởi động cùng Windows, tác vụ Admin; hỏi có xoá dữ liệu không.
- Chạy thẳng exe vẫn được, như bản portable.

Bản v2.3.0 trở về trước **không có** phần kiểm tra này, nên người dùng các bản đó phải tải v2.4.0 bằng tay một lần.

---

## 8. Lưu ý kỹ thuật quan trọng

1. **Chỉ dùng cú pháp C# 5.** `csc.exe` của .NET Framework không hỗ trợ `=>` cho thân hàm/thuộc tính, chuỗi `$"..."`, `?.`, `nameof`, `out var`. Viết lambda kiểu `delegate { ... }` hoặc `() => ...`.
2. **Bảng mã:** mọi file `.cs` là UTF-8 (build với `/codepage:65001`).
   - **Không** dùng `Get-Content`/`Set-Content` của PowerShell 5.1 khi chưa có `-Encoding UTF8`: lệnh này sẽ làm hỏng chữ tiếng Việt (đã từng xảy ra một lần).
   - Nên dùng `[IO.File]::ReadAllText(path, [Text.Encoding]::UTF8)` và ghi bằng `UTF8Encoding($false)`.
3. **Git:** máy không có `git` trong PATH. Dùng git đi kèm GitHub Desktop:
   `$env:LOCALAPPDATA\GitHubDesktop\app-3.7.1\resources\app\git\cmd\git.exe`.
   Đẩy code lên GitHub thì dùng nút **Push** trong GitHub Desktop, vì git dòng lệnh không có quyền đăng nhập.
   - Tên git: `nameisminh`.
   - Tag `v1.5.0` đã có trên GitHub.
4. **File exe bị khoá:** nếu app đang chạy, `build.ps1` không ghi đè được exe. Thoát app trước (chuột phải → Thoát).
5. **Ngôn ngữ giao diện:** mọi chuỗi hiển thị viết bằng `L.T("tiếng Việt", "English")`; số định dạng bằng `L.N(...)`.
6. **Cửa sổ Cài đặt đồng bộ qua `syncers`:**
   - Mỗi thay đổi gọi `CatForm.NotifySettings()` → `SettingsForm.Sync()`.
   - Ảnh xem trước chỉ vẽ lại khi `LookKey()` đổi.
   - Đổi ngôn ngữ thì dựng lại cả cửa sổ.
7. **Ngoại hình:** `CatForm.ResolveLook()` tính `baseTheme` (chủ đề, có thể là "custom"), `th` (đã chỉnh theo nhân vật, ví dụ gấu trúc) và `kb` (mẫu bàn phím).
8. **Toạ độ vẽ** dùng khung logic 300×320. Bàn phím ở `KX=60, KY=228, KW=180, KH=58` (hằng số trong `Desk`).
9. **Bản quyền:**
   - Mã nguồn theo giấy phép MIT.
   - Mọi hình ảnh do dự án tự vẽ bằng code.
   - Mẫu bàn phím chỉ mô tả phong cách và màu, không dùng tên hay logo thương hiệu.
   - Ảnh nhân vật PNG do người dùng tự cung cấp và tự chịu trách nhiệm.

---

## 9. Lỗi đã biết

Đã sửa:
- **"Packet" khi gõ tiếng Việt:** `KeyboardHook` đọc chữ thật khi gặp `VK_PACKET`.
- **Backspace:** nhãn đã hiện "⌫".
- **Rò icon khay:** sửa ở v2.4.0.

Hiện chưa ghi nhận lỗi mới.

---

## 10. Việc cần làm tiếp

1. **Sửa lỗi "Packet"** như mục 9, và thêm tuỳ chọn **Gõ tiếng Việt / Gõ tiếng Anh**:
   - Gõ tiếng Việt: hiện chữ có dấu.
   - Gõ tiếng Anh: hiện phím thô.
   - Sau đó ra bản **v1.5.1**: tăng `AssemblyVersion`, chạy `package.ps1`, commit, push, tạo Release mới kèm file zip.
2. **Đổi repo sang Public**, nếu muốn người khác tải được bản Release.
3. **Rà soát lỗi toàn bộ code**: chưa làm. Một số điểm nên xem:
   - Icon khay tạo bằng `GetHicon` nhưng chưa `DestroyIcon`, nên rò rỉ một chút mỗi lần đổi giao diện.
   - Hiệu năng khi dùng ảnh PNG lớn.
   - Hiển thị ở các mức DPI khác nhau.
4. Ý tưởng thêm: nhiều phụ kiện hơn; phụ kiện cho từng con vật; đặt kích thước riêng cho nhân vật ảnh; xuất thống kê ra CSV; ký số cho exe để tránh cảnh báo SmartScreen.

---

## 11. Câu dặn khi chuyển sang công cụ khác

> Đây là dự án C# WinForms (.NET Framework 4.x, chỉ cú pháp C# 5), build bằng `build.ps1` dùng `csc.exe` của Windows. Mã nguồn nằm trong `src/` (3 file). Đọc `TONG-QUAT.md` trước, rồi tới `docs/TONG-QUAN.md` để xem chi tiết. Giữ mọi chuỗi giao diện dạng `L.T("vi", "en")`, giữ file UTF-8, và không lưu hay gửi nội dung phím người dùng gõ.
