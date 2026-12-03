# Mèo Gõ Phím — Tổng quan dự án

> Ghi chép tổng hợp quá trình làm ứng dụng (30/11/2026).

## 1. Ý tưởng ban đầu

Lấy cảm hứng từ một video TikTok: một "thú cưng trên desktop" ngồi trên màn hình, có bàn phím và chuột nhỏ, và gõ phím theo mỗi khi người dùng gõ.

Ứng dụng này được làm lại từ đầu cho PC Windows. Hình mèo, bàn phím và chuột đều vẽ mới bằng code, không dùng hình của video gốc.

## 2. Công nghệ

| Hạng mục | Lựa chọn | Lý do |
|---|---|---|
| Ngôn ngữ | C# (WinForms, .NET Framework 4.x) | Máy không có Python/Node; trình biên dịch `csc.exe` có sẵn trong Windows nên không phải cài thêm gì |
| Cửa sổ | Layered window (`UpdateLayeredWindow`), nền trong suốt từng điểm ảnh | Viền mượt, vùng trong suốt cho click xuyên qua |
| Nhận phím/chuột | Low-level hook (`WH_KEYBOARD_LL`, `WH_MOUSE_LL`) | Nhận phím toàn hệ thống |
| Vẽ | GDI+ vẽ vector, có tỉ lệ DPI | Phóng to/thu nhỏ không bị vỡ hình |
| Kết quả | Một file `MeoGoPhim.exe` (~50 KB) | Chạy ngay trên Windows 10/11 |

**Quyền riêng tư:** ứng dụng không ghi lại, không lưu và không gửi đi phím nào. Nó chỉ dùng phím để tạo hoạt ảnh và đếm tổng số lần bấm trong ngày.

## 3. Các phiên bản đã làm

### v1.0: Bản cơ bản
- Mèo đen ngồi sau bàn phím 5 hàng phím.
  - Bấm phím nửa trái thì mèo dùng tay trái, nửa phải thì tay phải.
  - Phím được bấm sáng lên và tên phím bay lên phía trên.
- Click chuột thì con chuột nhỏ sáng lên và mèo đưa tay sang bấm.
- Mắt nhìn theo con trỏ chuột, thỉnh thoảng chớp mắt, đuôi ve vẩy.
- Không gõ khoảng 45 giây thì mèo ngủ và hiện "z z z".
- Click vào mèo thì mèo híp mắt và thả tim. Cứ đủ 100 phím cũng có tim.
- Kéo chuột trái để di chuyển mèo; menu chuột phải và biểu tượng dưới khay hệ thống.
- Tùy chọn: kích thước (Nhỏ/Vừa/Lớn), luôn nằm trên cùng, khởi động cùng Windows.
- Thiết lập được lưu tại `%APPDATA%\MeoGoPhim\settings.txt`.

### v1.1: Giao diện đẹp hơn, nhiều chủ đề
- **7 chủ đề:**
  - Mèo Mun · Bàn phím kem
  - Mèo Mướp Cam · Bạc hà
  - Mèo Trắng · Hồng pastel
  - Mèo Xám · Gaming RGB (đèn nền cầu vồng đổi màu)
  - Mèo Tam Thể · Oải hương
  - Mèo Tuxedo · Gỗ ấm
  - Đêm Neon · Cyberpunk
- **4 phụ kiện:** nơ hồng, tai nghe, mũ len, khăn quàng.
- **Nét vẽ nâng cấp:**
  - Lông đổ bóng chuyển màu, lông má xù hai bên.
  - Mắt chuyển màu, có đốm sáng; mèo giật tai, hé miệng khi gõ nhanh.
  - Phím vừa bấm có quầng sáng; bóng đổ dưới mèo mềm hơn.
  - Mèo nảy nhẹ khi đổi chủ đề hoặc khi được click.
- **Menu nền tối,** mỗi chủ đề có icon đầu mèo nhỏ để xem trước.
- Ảnh xem trước tất cả chủ đề: `xem-truoc-chu-de.png`.

### v1.2: Sửa lỗi "trong game không nhận phím"
- **Nguyên nhân:** game *Where Winds Meet* (`wwm.exe`) chạy với quyền Admin. Windows (cơ chế UIPI) chặn ứng dụng quyền thường nhận phím khi cửa sổ đang dùng là ứng dụng quyền Admin.
- **Cách sửa:**
  - Thêm mục **"Chạy với quyền Admin (nhận phím trong game)"**. Bấm vào thì mèo tự mở lại với quyền Admin qua hộp UAC và giữ nguyên thiết lập.
  - Tự phát hiện khi cửa sổ đang dùng chạy quyền Admin. Khi đó hiện bong bóng "Cần quyền Admin để nghe phím" trên đầu mèo, kèm thông báo Windows.
  - Khởi động cùng Windows ở chế độ Admin dùng Task Scheduler, nên lúc đăng nhập không phải bấm xác nhận UAC.
  - Đã kiểm tra: bản cũ đóng thì bản mới tiếp quản được, và luôn chỉ có một chú mèo chạy.
- **Lưu ý khi chơi:**
  - Game để chế độ Fullscreen (toàn màn hình độc quyền) sẽ che mất mèo. Hãy dùng Borderless/Windowed.
  - Anti-cheat của mỗi game có quy định riêng về phần mềm chạy nền.

### v1.3: Ngôn ngữ giao diện EN/VI
- Thêm menu **"Ngôn ngữ · Language"**, chọn *Tiếng Việt* hoặc *English*. Đổi xong có hiệu lực ngay, không cần mở lại app.
- Tên hai ngôn ngữ luôn viết bằng chính ngôn ngữ đó, để ai cũng tìm được menu này.
- Được dịch: toàn bộ menu, tên 7 chủ đề, tên 4 phụ kiện, dòng đếm phím, các thông báo Windows và bong bóng "Cần quyền Admin".
- Lần đầu chạy (chưa chọn), app theo ngôn ngữ của Windows: Windows tiếng Việt thì dùng tiếng Việt, còn lại dùng tiếng Anh.
- Lựa chọn được lưu thành dòng `lang=vi` / `lang=en` trong `settings.txt`.
- Trong code, mỗi chuỗi viết thành cặp `L.T("tiếng Việt", "English")`.
- Xuất ảnh xem trước theo ngôn ngữ: `.\MeoGoPhim.exe --preview anh.png en`.

### v1.4: Cửa sổ Cài đặt và thống kê số phím từng ngày
- **Cách mở cửa sổ Cài đặt:**
  - Chuột phải vào mèo → **Cài đặt…** (hoặc **Thống kê số phím…**).
  - Hoặc nháy đúp biểu tượng mèo dưới khay hệ thống.
- **Giao diện tối, 4 trang.** Mọi thay đổi áp dụng và lưu ngay, không cần bấm Lưu.
  - **Giao diện:** chọn chủ đề bằng ô có hình đầu mèo xem trước; chọn phụ kiện, kích thước.
  - **Gõ phím:**
    - Bật/tắt hiện tên phím.
    - **Thời gian hiện tên phím** chỉnh được từ 0,3 đến 10 giây: nhập số, hoặc chọn nhanh 0,5 / 0,8 / 1 / 1,5 / 2 / 3 / 5 giây.
    - Chọn ngôn ngữ.
  - **Hệ thống:** hiện/ẩn mèo, luôn nằm trên cùng, khởi động cùng Windows, chạy quyền Admin; ghi chú quyền riêng tư và nút mở thư mục dữ liệu.
  - **Thống kê:**
    - 4 thẻ số liệu: hôm nay, tổng cộng, trung bình mỗi ngày, kỷ lục (kèm ngày).
    - Biểu đồ cột 7 / 30 / 90 ngày; rê chuột lên cột để xem ngày và số phím.
    - Bảng chi tiết **từng ngày**, mới nhất ở trên. Số của hôm nay tự cập nhật mỗi giây khi đang gõ.
- **Lưu lịch sử:**
  - Số phím mỗi ngày lưu trong `%APPDATA%\MeoGoPhim\history.txt`, mỗi dòng có dạng `2026-11-30=2468`.
  - Chỉ lưu con số, không lưu phím nào.
  - App lưu mỗi phút, mỗi 100 phím và khi thoát. Qua nửa đêm, số của ngày cũ được cất vào lịch sử rồi đếm lại từ 0.
- Menu chuột phải vẫn giữ để chỉnh nhanh, và luôn khớp với cửa sổ Cài đặt.
- Mã nguồn cửa sổ nằm ở file mới `SettingsForm.cs`; `build.ps1` biên dịch cả hai file.
- Chụp thử cửa sổ với dữ liệu mẫu (không đụng dữ liệu thật): `.\MeoGoPhim.exe --settings-shot anh.png vi 5`. Từ v1.5, số trang là: 0 Nhân vật, 1 Màu sắc, 2 Bàn phím & chuột, 3 Gõ phím, 4 Hệ thống, 5 Thống kê.

### v1.5: Nhân vật, 20 mẫu bàn phím + chuột, tùy chỉnh màu
- **Nhân vật** (trang *Nhân vật* trong Cài đặt, hoặc menu chuột phải → *Nhân vật*):
  - 6 con vật vẽ bằng code: **Mèo, Cún** (tai cụp, vẫy đuôi khi gõ), **Thỏ** (tai dài, răng thỏ, đuôi bông), **Gấu, Gấu trúc** (quầng mắt đen), **Cáo** (tai to, má trắng, đuôi xù).
  - **Ảnh của bạn:** chọn một ảnh PNG (nên có nền trong suốt), ví dụ nhân vật anime; người dùng tự chịu trách nhiệm về bản quyền ảnh.
    - Ảnh được chép vào `%APPDATA%\MeoGoPhim\characters\`, nên xoá ảnh gốc cũng không sao.
    - Có thể chọn thêm **ảnh khi đang gõ** (đổi ảnh khi bạn gõ phím).
    - Chỉnh được cỡ ảnh (Nhỏ/Vừa/Lớn), bật/tắt **hai bàn tay gõ phím** và chọn màu tay.
    - Ảnh nhún nhẹ, chúi xuống khi gõ, tối đi một chút khi ngủ.
  - **Tên nhân vật:** tự đặt (tối đa 24 ký tự). Bấm vào nhân vật thì tên hiện trên đầu; tên cũng hiện ở biểu tượng dưới khay.
- **Chủ đề màu** (trang *Màu sắc*): 7 chủ đề cũ đổi tên theo màu để dùng được cho mọi con vật (Đen mun, Cam mướp, Trắng tuyết, Xám khói, Tam thể, Tuxedo, Đêm Neon). Có thêm ô **Tùy chỉnh**.
  - **Nhập màu tùy chỉnh:** gõ mã hex (ví dụ `#F2A65A`) hoặc bấm ô màu để mở bảng chọn màu. Tùy chỉnh được lông, mắt, tai trong & mũi, bàn chân, hoa văn (trơn / sọc mướp / tam thể / tuxedo) và màu hoa văn.
- **Bàn phím & chuột** (trang riêng): tách khỏi chủ đề màu, gồm *Theo chủ đề* + **20 mẫu** + *Tùy chỉnh*.
  - 20 mẫu: Trắng tối giản, Đen văn phòng (phím mỏng), Retro cổ điển, Gaming RGB, Hồng sữa, Matcha, Navy & vàng, Oải hương, Gỗ óc chó, Nhôm bạc, Trong suốt RGB, Cyberpunk, Trà sữa, Hồng & đen, Đại dương, Bạc hà sô-cô-la, Hoa anh đào, Mỏng nhẹ xám than, Hoàng hôn, Samurai đỏ đen. Chỉ mô tả phong cách và màu sắc, không dùng tên hay logo thương hiệu.
  - Ngoài màu, mỗi mẫu khác nhau ở: đèn nền (không / RGB cầu vồng / neon 2 màu), chất liệu (trơn / vân gỗ / trong suốt / nhôm xước), phím mỏng, và 3 kiểu chuột (cổ điển / công thái học / esports có dải đèn).
  - **Tự phối:** nhập màu thân bàn phím, phím, phím điểm nhấn, đèn khi bấm, chuột; chọn đèn nền, chất liệu, kiểu chuột.
- Mã nguồn phần vẽ nhân vật và bàn phím nằm ở file mới `Looks.cs`.
- Ảnh xem trước: `xem-truoc-nhan-vat.png` (6 con vật) và `xem-truoc-ban-phim.png` (20 mẫu bàn phím).
- Xuất ảnh xem trước: `.\MeoGoPhim.exe --preview anh.png vi chars` (nhân vật), `... vi kb` (bàn phím), `... vi png:C:\duong\dan\anh.png` (thử một ảnh PNG). Chỉ đổi trong bộ nhớ, không ghi đè thiết lập.

### v2.0 – v3.1.1

Chi tiết từng bản xem `CHANGELOG.md` và đầu file `TONG-QUAT.md`.

### Sau v3.1.1 (12/2026, chưa phát hành): gõ nhanh không đơ, Cài đặt gọn

- **Gõ nhanh bị đơ:** nguyên nhân là hook phím chạy chung luồng với phần vẽ mèo. Windows phải đợi app nhận phím xong mới chuyển phím đi, nên khi một khung hình vẽ lâu thì cả máy khựng theo. Hook giờ chạy trên luồng riêng, chỉ phát tiếng và xếp phím vào hàng đợi; phần vẽ lấy ra sau. Gửi 8 phím lúc app bận: 580–600 ms → 160–200 ms. Mỗi khung lúc gõ nhanh nhẹ hơn (4,6 → khoảng 3,6–4 ms) nhờ giới hạn số tên phím, số hạt lấp lánh và lưu sẵn chữ combo.
- **Mật khẩu:** gõ vào ô mật khẩu ở bất kỳ app nào (kể cả trình duyệt, nhờ UI Automation) thì đuôi mèo vòng lên che mắt; không hiện tên phím, không sáng phím, chỉ đếm số phím.
- **Tên phím chạy ngang** thành một hàng keycap phía trên bàn phím (giống video gốc), hoặc giữ kiểu bay lên.
- **Mắt sáng to ra** khi rê chuột.
- **Chia tay như gõ 10 ngón:** phím bên trái (QWERT, ASDFG…) do chân trái bấm, bên phải (YUIOP, HJKL;' …) do chân phải.
- **Nhật ký lỗi** trên máy, có nút sao chép để dán lên GitHub khi báo lỗi.
- **Bớt tốn CPU** khi mèo ngủ, bị che kín hoặc khoá máy.
- **Cài đặt gọn lại:** mỗi nhóm chỉ hiện công tắc chính; màu, kiểu, số lượng… gập sau "Tuỳ chỉnh ▾", bấm để mở, app nhớ nhóm đang mở. Tìm kiếm tự mở nhóm chứa mục cần tìm. Bỏ thanh "Trên trang này". Mục ít dùng gộp vào nhóm "Nâng cao". Hàng nút tự xuống dòng (trước đây bố cục "108 + núm" và "Mac" bị cắt mất).
- **Gõ thử:** bấm lựa chọn về bàn phím thì mèo tự gõ vài phím để thấy hiệu ứng ngay, cả trong khung xem trước; lượt gõ thử không tính vào số phím.
- **Mã nguồn chia nhỏ** từ vài file lớn thành nhiều file theo phần.

## 4. Lỗi đã biết (chưa sửa)

| Lỗi | Nguyên nhân | Hướng sửa |
|---|---|---|
| Gõ tiếng Việt (Unikey/EVKey) thì nhãn hiện chữ **"Packet"** | Bộ gõ gửi ký tự có dấu dưới dạng phím ảo `VK_PACKET` (0xE7). Code đang hiện tên enum của phím này | Đọc ký tự Unicode thật (nằm trong trường `scanCode`) để hiện đúng chữ như "ấ", "ư"; bỏ qua các lần xoá/gõ lại mà bộ gõ tự sinh ra |
| Nhãn Backspace hiện "Back" | Đặt tên quá ngắn | Đổi thành "⌫ Xoá" / "Backspace" theo ngôn ngữ |

## 5. Yêu cầu tiếp theo (việc cần làm)

1. **Chế độ gõ:** tách rõ *Gõ tiếng Việt* và *Gõ tiếng Anh*.
   - Gõ tiếng Việt: hiện chữ có dấu thật, không hiện "Packet".
   - Gõ tiếng Anh: hiện phím thô.
2. ~~**Thời gian hiện tên phím** chỉnh được, tính bằng giây.~~ Đã xong ở v1.4.
3. ~~**Cửa sổ Cài đặt riêng**~~ Đã có ở v1.4.
4. ~~**Ô tùy chỉnh (custom)**~~ Đã xong ở v1.5: nhập màu, tên nhân vật, ảnh.
5. ~~**20 mẫu bàn phím và chuột**~~ Đã xong ở v1.5.
6. ~~**Đổi nhân vật**~~ Đã xong ở v1.5: 6 con vật + nhân vật từ ảnh PNG.
7. ~~**Ngôn ngữ giao diện EN/VI.**~~ Đã xong ở v1.3. Cửa sổ Cài đặt (mục 3) làm sau thì cũng viết chuỗi bằng `L.T(...)`.
8. **Rà soát lỗi** toàn bộ code.
9. ~~**Đóng gói lên GitHub**~~ Đã làm ở v1.5 (README, LICENSE, .gitignore, build.ps1, package.ps1, file zip trong Releases):
   - File `.zip` chứa exe.
   - `README.md` (EN/VI), `LICENSE`, `.gitignore`.
   - Script build.

## 6. Cấu trúc repo (GitHub)

```
src/*.cs                Mã nguồn, chia theo phần (CatForm.*.cs: cửa sổ mèo; SettingsForm.*.cs: Cài đặt;
                        Looks.cs: vẽ mèo; Keyboard.cs: bàn phím + chuột…). Bảng đầy đủ trong TONG-QUAT.md mục 3
build.ps1               Build mọi src\*.cs ra build\MeoGoPhim.exe (dùng csc.exe có sẵn của Windows)
package.ps1             Build + đóng gói dist\MeoGoPhim-v<phiên bản>-windows.zip (exe + README + LICENSE)
README.md               Hướng dẫn EN/VI
LICENSE                 Giấy phép MIT
docs/images/            Ảnh xem trước: chủ đề, nhân vật, bàn phím
docs/TONG-QUAN.md       File này
```

File exe và zip không commit vào repo (đã có trong `.gitignore`); chúng được đăng ở mục **Releases** trên GitHub.

**Build và đóng gói:**

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
powershell -ExecutionPolicy Bypass -File .\package.ps1
```

**Xuất ảnh xem trước:**

```powershell
.\build\MeoGoPhim.exe --preview chu-de.png vi
.\build\MeoGoPhim.exe --preview nhan-vat.png vi chars
.\build\MeoGoPhim.exe --preview ban-phim.png vi kb
```
