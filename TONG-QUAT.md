# Mèo Gõ Phím (Typing Cat): Tổng quát dự án

> Bản tóm tắt để chuyển dự án sang phiên làm việc, máy hoặc công cụ khác. Đọc file này trước.
>
> - **Cập nhật:** 08/12/2026
> - **Bản đã phát hành mới nhất:** v3.8.7
> - **Trên máy:** không có thay đổi chưa commit (08/12). Xem `git status`.
> - **Chi tiết từng bản:** `CHANGELOG.md` · Nhật ký làm app cho người không lập trình: `docs/TONG-QUAN.md`

---

## 1. Dự án là gì

Ứng dụng "thú cưng trên desktop" cho Windows: một chú mèo nhỏ nằm trên bàn phím và chuột tí hon ở góc màn hình, chạy tới gõ đúng phím bạn gõ.

- Ý tưởng lấy từ một video TikTok. Mọi hình ảnh đều vẽ lại bằng code, không dùng hình của video gốc.
- **Công nghệ:** C# WinForms, .NET Framework 4.x. Build bằng `csc.exe` có sẵn trong Windows, không cần Visual Studio hay SDK. Thêm một phần nhỏ viết bằng Rust (`core/`, đọc file âm thanh), build bằng `cargo` nếu máy có Rust.
- **Kết quả:** một file `MeoGoPhim.exe` (~3 MB, đã nhúng sẵn gói tiếng gõ phím, tiếng meo và phần Rust `meogo_core.dll`), chạy ngay trên Windows 10/11. Người mới tải trình cài một file `MeoGoPhim-Setup-vX.Y.Z.exe`.
- **Quyền riêng tư:** app không ghi lại, không lưu, không gửi đi phím nào. Phím bấm chỉ dùng để tạo hoạt ảnh và đếm tổng số phím mỗi ngày.

---

## 2. Nơi lưu trữ và trạng thái

| Thứ | Vị trí / trạng thái |
|---|---|
| Repo trên máy | `C:\Users\ming\Documents\GitHub\typingkeyboardtracking` |
| Repo GitHub | `https://github.com/nameisminh/CATtypingkeyboardtracking` (**Public**, nhánh `main`) |
| Bản mới nhất | Release **v3.8.7** (Latest) |
| Các tag đã có | v1.5.0, v2.1.0, v2.2.0, v2.3.0, v2.4.0, v3.1.0, v3.1.1, v3.2.0, v3.2.1, v3.2.2, v3.3.0, v3.4.0, v3.5.0, v3.6.0, v3.7.0, v3.8.0, v3.8.1, v3.8.2, v3.8.3, v3.8.4, v3.8.5, v3.8.6, v3.8.7 |
| Dữ liệu người dùng | Thư mục `MeoGoPhim-data` cạnh file exe (xem mục 7) |

---

## 3. Tính năng hiện có

**Mèo**
- 29 loại mèo, mỗi loại có hoạ tiết, dáng tai, màu mắt riêng; hoặc tự chọn màu lông, màu sọc.
- Phụ kiện (đầu, cổ, kính, trang phục) có màu và hiệu ứng riêng; 41 bộ trang phục (từ v3.8.0, 6 bộ mở theo mốc ngày dùng; áo bóng đá có số áo tuỳ chỉnh và logo riêng từ ảnh người dùng chọn, thư mục `logos`); đồ theo dịp lễ; "Random phối đồ".
- Thay mèo bằng ảnh PNG của bạn, kèm ảnh "đang gõ" và hai bàn tay nhỏ.
- 23 biểu cảm. Có thể đổi nét mặt cho 29 sự kiện, hoặc tắt hẳn biểu cảm.

**Gõ phím và chuột**
- Mèo chạy tới đúng phím và bấm. Phím bên trái (QWERT, ASDFG…) do chân trái bấm, bên phải (YUIOP, HJKL;'…) do chân phải.
- Phím sáng lên, tên phím hiện trong ô keycap: xếp hàng chạy ngang phía trên bàn phím, hoặc bay lên. Gõ tiếng Việt (Unikey, EVKey) hiện đúng chữ có dấu.
- Gõ vào ô mật khẩu ở bất kỳ app nào: mèo vòng đuôi che mắt, không hiện tên phím.
- Rê chuột: mắt mèo sáng to ra, chân thò lên chuột. Bấm trái / giữa / phải sáng mỗi nút một màu.
- Combo đếm phím liên tục, có lời khen ở các mốc. Chữ, màu, cỡ và vị trí đều tuỳ chỉnh được.

**Bàn phím, hiệu ứng, âm thanh**
- 9 bố cục (40%, 60%, 65%, 75%, 89/TKL, 98, 108, 108 + núm, Mac), 38 mẫu, 8 kiểu chuột, hoặc tự phối màu và chất liệu.
- Hạt khi gõ (sao, tim, bong bóng…), đèn bàn phím (đèn lưu, gợn sóng, phím nảy…).
- 7 gói tiếng gõ phím thu từ bàn phím thật (cài mới mặc định AULA F65), hoặc nạp gói Mechvibes. File âm thanh (MP3, OGG, WAV, FLAC, M4A) đọc bằng phần Rust; không nạp được thì dùng bộ giải mã Ogg Vorbis viết sẵn + Media Foundation.
- Tiếng mèo chọn được trong Cài đặt › Âm thanh: Meo 1–3 (Pixabay, mặc định Meo 1), Meo cũ, hoặc file của bạn. Phát nguyên bản, chỉ theo thanh âm lượng.

**Chơi với mèo**
- Cuộn len, cho mèo ăn (500 phím được một con cá), nhấc và đung đưa mèo, vuốt cho mèo thư giãn.
- Nhắc nghỉ mắt, WPM trực tiếp, chế độ họp: app họp / gọi (Zoom, Teams, Meet, Zalo, Discord…) đang dùng micro thì mèo đeo tai nghe, tắt tiếng, ghi tên app.
- 20 thành tựu, chuỗi ngày dùng app (tổng ngày, chuỗi, chuỗi cao nhất, 5 lần bảo vệ chuỗi), mục tiêu số phím mỗi ngày, thẻ tổng kết tuần.

**Cài đặt và hệ thống**
- Cửa sổ Cài đặt có 9 trang: Tổng quan, Mèo, Hiển thị, Bàn phím & chuột, Âm thanh, Hiệu ứng, Chơi với mèo, Thống kê & thành tựu, Chung. Trang **Hiển thị** (thay "Cửa sổ mèo" cũ) gộp mọi thứ về cách mèo hiện: kích thước, độ đậm, hiện mèo, trên cùng, màn hình, tên phím, combo, WPM, nét mặt, khoá chuột, pin.
- Mọi nhóm luôn hiện đủ (không còn gập sau "Tuỳ chỉnh ▾"); giải thích ẩn vào ⓘ cho gọn. Bật / tắt 3D ở khung xem trước được lưu (`preview3d`, `previewspin`).
- Tên phím hiện theo **Từng chữ / Cả từ / Cả câu**; nhãn từ chỉnh được chữ (HOA / thường / như khi gõ), vị trí (trên phím vừa gõ / giữa bàn phím / trên đầu mèo), cỡ chữ và màu; hiểu cả dấu tiếng Việt của Unikey/EVKey.
- Từ v3.5.0: WPM tuỳ chỉnh (luôn hiện, vị trí, kiểu chữ, cỡ, màu; nút WPM trong menu chuột phải). Âm lượng tiếng mèo riêng (`meowvol`). 53 giống mèo (thêm 24 giống thế giới), 52 mẫu bàn phím (thêm 14), 11 kiểu chuột (thêm chân mèo, góc cạnh, hạt đậu) chọn bằng ô có hình. Rê chuột lên ô (giống mèo, phụ kiện, bàn phím, chuột) là xem thử: mèo đổi tạm + ảnh to nổi cạnh ô (CatForm.Peek, PeekPopup), không lưu.
- Từ v3.5.0: mọi thanh lựa chọn mở **bảng chọn** (`DropPopup`, cửa sổ riêng giữa Cài đặt, khoá Cài đặt tới khi đóng): ô tìm, lựa chọn **chia trang** (ô ảnh 3 hàng / trang, danh sách chữ 10 dòng / trang; nút ‹ 1 2 3 ›, lăn chuột, PageUp/PageDown), nút Xong. Bấm mục là áp dụng, bảng vẫn mở. **Yêu thích:** ☆ ở góc mục (hoặc chuột phải), mục yêu thích xếp đầu, nút "★ Yêu thích" lọc; lưu ở `favs=` (`bảng/mục|…`).
- Từ v3.5.0: chi tiết mèo (màu tai, màu mắt, kiểu mắt, dáng, kiểu tai), phụ kiện mới + kính mới, vòng nguyệt quế vẽ lại, tô màu từng chỗ (`SkinPaint`, `PaintForm`), ảnh trên bàn phím (`KbArtForm`, thư mục `kbart`), phông chữ cả app / từng chỗ (`AppFonts`, thư mục `fonts`), mục tiêu gõ tuỳ chỉnh.
- Tìm kiếm Ctrl+F. Xem trước 3D. Giao diện tối / sáng / theo Windows. Tiếng Việt / English.
- Menu chuột phải tự chọn và xếp thứ tự nút (kéo thả hoặc ↑ ↓): chuột phải › "Tuỳ chỉnh menu này…" hoặc Cài đặt › Chung › Menu chuột phải. Mặc định: Kích thước, Âm lượng, Tải lại. Kích thước / âm lượng bấm vào mới hiện thanh kéo.
- Bấm một lựa chọn về bàn phím thì mèo gõ thử để thấy hiệu ứng ngay.
- Màn hình chào mừng 5 bước khi mở lần đầu.
- Khởi động cùng Windows (có thể chạy với quyền Admin qua Task Scheduler).
- Tự cập nhật, cài / gỡ cài đặt ngay trong exe, sao lưu / nhập cài đặt.
- Tuỳ chỉnh thông báo, nhật ký lỗi trên máy.
- Tiết kiệm pin và CPU: mèo ngủ, bị cửa sổ khác che kín hoặc màn hình khoá thì vẽ ít đi hoặc không vẽ.

---

## 4. Lịch sử phiên bản

| Bản | Nội dung chính |
|---|---|
| v1.0 | Mèo gõ bàn phím, phím sáng, tên phím bay lên, mắt nhìn theo con trỏ, ngủ, menu và biểu tượng khay. |
| v1.1 | 7 chủ đề màu, 4 phụ kiện, menu nền tối. |
| v1.2 | Nhận phím trong game chạy quyền Admin (tuỳ chọn "Chạy với quyền Admin"). |
| v1.3 | Giao diện EN/VI (`L.T("vi", "en")`). |
| v1.4 | Cửa sổ Cài đặt, thời gian hiện tên phím, thống kê số phím từng ngày. |
| v1.5 | 6 con vật + nhân vật từ ảnh PNG, 20 mẫu bàn phím, màu tuỳ chỉnh, đóng gói lên GitHub. |
| v2.0–v2.1 | Mèo kawaii vẽ lại, 16 biểu cảm (chỉ còn mèo, thay cho 6 con vật). |
| v2.2–v2.3 | Tiếng gõ phím thật: 7 gói Mechvibes nhúng trong exe, bộ giải mã Ogg Vorbis. |
| v2.4.0 | Tự cập nhật (SHA-256), cài đặt trong exe, mục tiêu mỗi ngày, xuất CSV, tiết kiệm pin, đồ dịp lễ. |
| v2.4.1 | Thò chân lên chuột, nhấc / đung đưa mèo, vuốt cho mèo thư giãn. |
| v2.5.0 | Cuộn len, cho ăn, nhắc nghỉ, WPM, chế độ họp, thành tựu. |
| v3.0.0 | Trang Tổng quan, xem trước 3D, chế độ gọn, tuỳ chỉnh chữ combo, menu gọn. |
| v3.1.0 | 29 loại mèo, 38 mẫu bàn phím, 8 kiểu chuột, pha màu, biểu cảm tuỳ chỉnh, dữ liệu cạnh exe, xuất / nhập cài đặt. |
| v3.1.1 | Nhẹ CPU / RAM, bố cục 40 / 75 / 89, tiếng meo thật, tuỳ chỉnh thông báo, ghi chú cập nhật. |
| v3.2.0 | Gõ nhanh không đơ (hook + âm thanh luồng riêng), không giành bàn phím, hết kẹt Ctrl, che mắt ô mật khẩu, hoạt ảnh mới, Cài đặt gập gọn, nhật ký lỗi, chia nhỏ mã nguồn. |
| v3.2.1 | Trình cài một file `MeoGoPhim-Setup-vX.Y.Z.exe` (setup/Setup.cs), icon mèo cho exe, gỡ app xoá cả lối tắt Desktop. |
| v3.2.2 | Sửa "không bật được tiếng gõ": cài mới có sẵn F65, bật âm thanh tự chọn gói, "Kiểu tiếng" luôn hiện; chế độ họp chỉ tính app họp/gọi đang chạy, ghi tên app. Đổi link repo sang CATtypingkeyboardtracking. |
| v3.3.0 | Chọn tiếng mèo (3 tiếng Pixabay mới, tiếng cũ, file của bạn; phát nguyên bản, bỏ tiếng tổng hợp). Menu chuột phải tự chọn và xếp thứ tự nút, kích thước / âm lượng gọn thành nút bấm. Phần Rust đầu tiên (`core/`): đọc file âm thanh. |
| v3.4.0 | Trang Hiển thị gộp mọi thứ về cách mèo hiện. Tên phím theo từng chữ / cả từ / cả câu, nhãn từ chỉnh chữ hoa-thường, vị trí, cỡ, màu (hiểu dấu Unikey/EVKey). Bỏ gập "Tuỳ chỉnh ▾". Nhớ nút 3D. Dòng phiên bản trong Cài đặt mở GitHub. |
| v3.5.0 | Bảng chọn chia trang + yêu thích, xem thử khi rê chuột. 53 giống mèo, 52 bàn phím, 11 chuột. Chi tiết mèo (tai, mắt, dáng), phụ kiện + kính mới, tô màu từng chỗ, ảnh trên bàn phím, phông chữ, mục tiêu gõ tuỳ chỉnh, WPM tuỳ chỉnh, âm lượng tiếng mèo riêng. |
| v3.6.0 | Chọn fps (FrameTimer, nhịp rảnh 15), đồng hồ fps/CPU, giao diện "Trang web", phông có sẵn, tô màu từng phím (kéo, cả hàng, theo nhóm, chuyển màu), tìm kiếm không khựng, mở exe lần hai hiện mèo + Cài đặt, sửa rò bộ nhớ Cài đặt (tooltip), chế độ họp so đường dẫn exe, gỡ cài đặt thoát ngay. |
| v3.7.0 | Xuất cài đặt thành gói `.zip` kèm ảnh trên bàn phím, phông nạp thêm, ảnh nhân vật, tiếng mèo riêng, gói tiếng gõ (`SettingsPack`); nhập nhận cả `.zip` lẫn `.txt` cũ, đường dẫn đổi sang thư mục dữ liệu máy mới. |
| v3.8.0 | Trang phục (ô phụ kiện thứ tư, 39 bộ, `Outfits.cs`/`Outfits2.cs`/`Outfits3.cs`), chuỗi ngày dùng app + 5 lần bảo vệ (`Streak.cs`), 8 thành tựu theo ngày mở khoá 6 bộ đồ quà. |
| v3.8.1 | Áo Juventus, MU; số áo tuỳ chỉnh; logo trên áo từ ảnh người dùng (`logos/<id>.png`, đi kèm gói xuất); chỗ đặt fps & CPU (góc / trên bàn phím / kéo thả); sửa trang Tổng quan tự giật khi cuộn qua khung 3D (`LivePreview` giành focus). |
| v3.8.2 | Sửa máy khác không có tiếng (`Mixer` mở lại loa khi lỗi / sau 30 giây im, mèo báo lỗi loa; `core/.cargo/config.toml` gắn CRT tĩnh nên `meogo_core.dll` không cần vcruntime140); cài / cập nhật tráo exe an toàn (`Installer.SwapIn`); phím tắt ẩn/hiện mèo; vẽ lại chuột Tròn, Tối giản, Gaming cánh rộng; xem trước tắt khi thả chuột. |
| v3.8.3 | Tiếng mèo có sẵn thành WAV nhúng (`sounds/cat/*.wav`, `KeySound.EmbeddedWav`), lỗi tiếng mèo kêu tạm "Meo cũ" + ghi log + thử lại, đệm 0,35 s lặng khi loa vừa im (`Mixer.WakePad`); gói tiếng gõ giải nén dự phòng ra Temp, lỗi âm thanh ghi log; nút Kiểm tra âm thanh (`KeySound.Check`, `CatForm.SoundReport`). Tự kéo cửa sổ (`WinDragTo`/`ClampWin`) cho mèo lên sát mép trên, lưu `upfrac`. Chuột trái/phải (`Desk.MouseRight`, `mouseright`), bật/tắt chuột (`Desk.MouseHidden`, `mouseon`). LED: doimau, quet, chuthap, lua. Ảnh thử: `--preview <png> vi led`. |
| v3.8.4 | Sửa hàng nút phím tắt (Cài đặt › Chung) đè lên tiêu đề: xếp xuống dưới như hàng chọn kiểu chuột. |
| v3.8.5 | Dòng phiên bản ở thanh bên Cài đặt ghi đủ 3 số (`Updater.Current`), giống tag GitHub. |
| v3.8.6 | Tay mèo cầm chuột ngắn: chân úp lên đầu chuột (`Desk.MousePawY`), chuột phải đối xứng chuột trái (`PawSeatX` sát mép `KX + KW - 2`, `MDX` kéo chuột về phía bàn phím theo bên). Dây chuột đi lên từ đầu chuột. Chuột mặc định bên phải (`MouseRight = true`). Chọn app được tính là đang họp (`meetskip`, `CatForm.SetMeetApp`), app Store đã tắt không làm im nhầm (`AnyProcessLike`). |
| v3.8.7 | Bút vẽ chân thò lên chuột và đuôi vươn tới chuột dùng `LineJoin.Round` (chân ngắn có chỗ gập, nối nhọn mặc định của GDI+ kéo thành gai tới ~50 px). Có app toàn màn hình phía trước (`fsApp`, kiểm tra 0,4 s/lần dù không bật tự khoá): chuột trên bàn thôi chạy theo con trỏ, tránh xé hình khi game tắt vsync. |
| v3.8.8 | Trang Cài đặt là `PagePanel` (`UiControls.cs`): cuộn bằng lăn chuột / thanh cuộn / focus xong thì `RedrawWindow` cả trang + con (Panel thường chỉ vẽ dải mới lộ ra, có máy bị sót nên để vệt cũ), và tắt tooltip đang hiện. Chưa tạo release. |

**Chi tiết v3.2.0:**
- **Gõ nhanh không còn đơ.** Hook phím / chuột chuyển sang luồng riêng.
  - Thời gian gửi 8 phím lúc app bận: 580–600 ms → 160–200 ms.
  - Một khung hình lúc gõ 20 phím/giây: 4,6 → khoảng 3,6–4 ms.
- **Ô mật khẩu:** dò bằng `ES_PASSWORD` và UI Automation; đuôi vòng lên che mắt.
- **Hoạt ảnh mới:**
  - Tên phím chạy ngang thành một hàng.
  - Mắt sáng to ra khi rê chuột.
  - Chia phím theo tay trái / phải.
- **Nhật ký lỗi:** ghi vào `log.txt`.
- **Bớt tốn CPU** khi mèo ngủ, bị che kín hoặc khoá máy.
- **Cài đặt gọn lại:**
  - Mọi nhóm luôn mở hết; tìm kiếm cuộn tới đúng mục.
  - Bỏ thanh "Trên trang này".
  - Mục ít dùng gộp vào nhóm "Nâng cao".
  - Hàng nút tự xuống dòng khi thiếu chỗ.
- **Gõ thử:** bấm lựa chọn về bàn phím thì mèo gõ thử.
- **Mã nguồn chia nhỏ** thành nhiều file (mục 5).
- **Sửa sau đợt test 03/12/2026:**
  - Mèo mở lên không còn giành bàn phím của ô đang gõ ("Luôn nằm trên cùng" đặt qua `WS_EX_TOPMOST` thay cho thuộc tính `TopMost`).
  - Tiếng gõ phát ở luồng âm thanh riêng, không còn làm hook chậm ~10 ms mỗi phím khi gõ dồn. Thoát app thì đóng luồng và thiết bị âm thanh.
  - Ctrl (và phím khác) không còn bị "kẹt" sau Ctrl+Alt+Del / khoá máy / UAC: hook hỏi `GetAsyncKeyState` thay vì tin `held`.

---

## 5. Cấu trúc repo

```
src/MeoGoPhim.cs         Điểm vào (Main), số phiên bản, chỉ cho chạy một bản, quyền Admin, hàm Windows (Native)
src/CatForm.cs           Cửa sổ mèo: trường dữ liệu, khởi tạo, cảm xúc, đếm phím, ngoại hình
src/CatForm.Options.cs   …các hàm Set… mà Cài đặt gọi, thông báo, ghi chú cập nhật
src/CatForm.Menu.cs      …menu chuột phải, khay hệ thống, cập nhật
src/CatForm.Input.cs     …hook phím/chuột (luồng riêng + hàng đợi), dò ô mật khẩu, tay trái/phải,
                         gõ thử, combo, mục tiêu mỗi ngày
src/CatForm.Render.cs    …vòng khung hình (OnTick → Step → Render), tiết kiệm CPU, vẽ cảnh
src/CatForm.Preview.cs   …ảnh chụp để kiểm tra (--preview, --settings-shot, --menu-shot)
src/Settings.cs          Thiết lập (settings.txt), lịch sử theo ngày (history.txt), sao lưu, xuất / nhập
src/SettingsPack.cs      Gói cài đặt .zip: settings.txt + file đi kèm (kbart, fonts, characters, sounds, packs)
src/Gfx.cs               Tiện ích vẽ, màu menu, trạng thái hoạt ảnh nhỏ
src/SettingsForm.cs      Cửa sổ Cài đặt: khung, thanh bên, màn hình chào mừng
src/SettingsForm.Helpers.cs  …tìm kiếm, dòng / thẻ / hàng nút, nhóm (FoldBegin/FoldEnd, nay luôn mở)
src/SettingsForm.Pages.cs    …trang Tổng quan, Mèo, Bàn phím, Âm thanh
src/SettingsForm.Pages2.cs   …trang Hiệu ứng, Chơi với mèo, Thống kê, Cửa sổ, Chung
src/UiControls.cs        Control tự vẽ: Toggle, Slider, Chip, PickTile, Swatch, ExprCard…
src/UiWidgets.cs         Xem trước 3D (LivePreview), CardPanel, NavList, DayChart
src/Popups.cs            Bảng chọn nét mặt, bảng chọn & pha màu, ColorField
src/Looks.cs             Vẽ mèo (CharArt, MiniCat), màu lông, phụ kiện, đồ dịp lễ, ảnh PNG
src/Keyboard.cs          Mẫu bàn phím (KbStyle), bố cục (KeyLayout), vẽ bàn phím + chuột (Desk)
src/Audio.cs             Tiếng gõ phím (KeySound): gói có sẵn, gói Mechvibes, tiếng meo, ting combo
src/Vorbis.cs            Bộ giải mã Ogg Vorbis (dự phòng khi không nạp được phần Rust)
src/RustCore.cs          Giải nén + nạp meogo_core.dll (nhúng trong exe), gọi vào phần Rust
src/UiMenuOrder.cs       Danh sách kéo thả xếp thứ tự nút menu chuột phải
src/DropPicker.cs        Thanh chọn (DropBar), dòng chữ (DropRow), bảng chọn chia trang + yêu thích (DropPopup)
src/Fonts.cs             Phông chữ (AppFonts): phông hệ thống + file .ttf/.otf nạp thêm
src/SkinPaint.cs         Tô màu từng chỗ: dữ liệu + áp lên mèo / bàn phím
src/CatForm.Paint.cs     …cửa sổ mèo: áp phần tô màu
src/PaintForm.cs         Cửa sổ tô màu (xem trước, hoàn tác, xuất / nhập)
src/CatForm.KbArt.cs     …cửa sổ mèo: ảnh phủ bàn phím (thư mục kbart)
src/KbArtForm.cs         Cửa sổ chỉnh ảnh trên bàn phím
core/                    Phần Rust (meogo_core.dll): đọc MP3/OGG/WAV/FLAC/M4A bằng symphonia
src/Play.cs              Cuộn len, cho ăn, nhắc nghỉ, WPM, chế độ họp, thành tựu, thẻ tổng kết tuần
src/Outfits*.cs          Trang phục (MiniCat.DrawOutfit): thân áo, hoạ tiết, đồ trên lưng
src/Streak.cs            Chuỗi ngày dùng app (DayStreak: Mark, Backfill, Refill)
src/Notes.cs             Ghi chú cập nhật (CHANGELOG.md nhúng trong exe)
src/Update.cs            Tự cập nhật
src/Install.cs           Cài / gỡ cài đặt
src/ErrorLog.cs          Nhật ký lỗi trên máy (log.txt)
setup/Setup.cs           Trình cài MeoGoPhim-Setup.exe (chứa sẵn MeoGoPhim.exe; gọi "--install --silent [--desktop]")
assets/app.ico           Icon của app và trình cài (vẽ từ hình mèo, nhiều cỡ)
sounds/                  7 gói tiếng gõ phím + cat/ (meow.wav, meow2–4.mp3) (nhúng vào exe khi build)
build.ps1                Biên dịch src\*.cs → build\MeoGoPhim.exe
package.ps1              Build + đóng gói → dist\ (zip, .sha256, manifest winget)
CHANGELOG.md             Ghi chú từng bản (song ngữ), nhúng trong exe
README.md                Giới thiệu song ngữ EN/VI
docs/TONG-QUAN.md        Nhật ký làm app (tiếng Việt, cho người không lập trình)
docs/images/             Ảnh minh hoạ cho README
tests/                   Bài thử tự động (TestKit.cs + mỗi bài một file .cs) và run-tests.ps1 chạy hết
LICENSE                  MIT
```

`build/` và `dist/` không commit (có trong `.gitignore`); exe và zip được đăng ở mục Releases.

---

## 6. Kiến trúc chính

1. **Đường đi của một phím:**
   - Hook phím (luồng riêng) phát tiếng, rồi đẩy sự kiện vào hàng đợi `inputQ`.
   - Mỗi khung hình, luồng giao diện gọi `DrainInput()` để lấy sự kiện ra, rồi tới `OnKey` / `PressKey`.
   - `PressKey` làm sáng phím, cho mèo chạy tới, sinh hiệu ứng, hiện tên phím, đếm phím.
2. **Vòng khung hình (`OnTick`):** `DrainInput` → `Step(dt)` (hoạt ảnh) → `Render()`. Tốc độ vẽ:
   - có chuyển động thì vẽ ngay;
   - rảnh thì 15 khung/giây;
   - mèo ngủ thì 6 khung/giây;
   - bị che kín hoặc khoá máy thì không vẽ.
3. **Cài đặt ↔ mèo:**
   - Mỗi lựa chọn gọi một hàm `cat.Set…()` (trong `CatForm.Options.cs`). Hàm này lưu `cfg`, rồi gọi `NotifySettings()` → `SettingsForm.Sync()`, và `Sync()` cập nhật mọi control qua danh sách `syncers`.
   - Đổi ngôn ngữ hoặc giao diện thì dựng lại cả cửa sổ.
4. **Trang Cài đặt:**
   - Control đặt tuyệt đối theo toạ độ `y`. Trong `SettingsForm.Helpers.cs`:
     - `Section` vẽ tiêu đề nhóm.
     - `Row` / `FieldCard` vẽ thẻ.
     - `ChipHolder` vẽ hàng nút.
     - `FoldBegin` / `FoldEnd` tạo nhóm gập.
   - Tìm kiếm lập chỉ mục mọi thẻ và tiêu đề nhóm.
5. **Toạ độ vẽ** dùng khung logic 300×320. Bàn phím đặt ở `KX=60, KY=228, KW=180, KH=58`.
6. **Ngoại hình:** `CatForm.ResolveLook()` tính mẫu bàn phím đang dùng (`kb`, kể cả chuột riêng đè lên mẫu). Trong Cài đặt, ảnh nhỏ của các ô chọn chỉ vẽ lại khi `SettingsForm.LookKey()` đổi.

---

## 7. Dữ liệu người dùng

**Vị trí:**
- Mặc định: thư mục `MeoGoPhim-data` cạnh file exe.
- Nếu thư mục exe không ghi được (ví dụ Program Files): dùng `%APPDATA%\MeoGoPhim\`.
- Lần đầu chạy bản v3.1 trở lên, dữ liệu cũ trong `%APPDATA%` được chép sang. Bản sao dự phòng của `settings.txt` và `history.txt` vẫn được giữ trong `%APPDATA%`.

| File | Nội dung |
|---|---|
| `settings.txt` | Dạng `khoá=giá trị`, khoảng 100 khoá (có `menuitems=` cho menu chuột phải). Danh sách đầy đủ ở `Settings.Load` / `Settings.Save`. Màu lưu dạng hex `RRGGBB`; giá trị sai thì tự quay về mặc định. |
| `history.txt` | Mỗi dòng `yyyy-MM-dd=số phím`. Lưu mỗi phút, mỗi 100 phím và khi thoát. |
| `characters\` | Bản sao ảnh PNG người dùng chọn. |
| `log.txt` | Nhật ký lỗi (chỉ có khi đã gặp lỗi). |

Xuất cài đặt bỏ qua các khoá cá nhân (`PersonalKeys`: vị trí cửa sổ, số phím, thành tựu…). Từ v3.7.0 mặc định xuất gói `.zip`: `settings.txt` + `files\kbart|fonts|characters|sounds|packs\…`; đường dẫn tuyệt đối (`png1`, `png2`, `meowfile`, `keypack`) được ghi thành `@data/…` và đổi lại thành thư mục dữ liệu của máy nhập. Khi nhập, chỉ bung vào 5 thư mục đó (chặn tên `..\`). Bài thử: `tests\SettingsBundle.cs` (không mở cửa sổ).

---

## 8. Build, kiểm tra, ra bản

**Build:**

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1     # → build\MeoGoPhim.exe
powershell -ExecutionPolicy Bypass -File .\package.ps1   # → dist\: MeoGoPhim-Setup-vX.Y.Z.exe, MeoGoPhim-vX.Y.Z-windows.zip + .sha256, winget
```

Nếu app đang chạy thì build không ghi đè được exe; thoát app trước. Máy có Rust (`cargo`) thì `build.ps1` build luôn `core\` ra `meogo_core.dll` và nhúng vào exe; không có thì bỏ qua, app vẫn chạy bằng cách cũ.

**Cài thử lên máy chủ dự án:** chỉ cài **một lần** khi chủ dự án bảo, không cài đi cài lại sau mỗi lần sửa. Dùng `build\MeoGoPhim.exe --install --silent`: trình cài chờ mèo cũ thoát rồi tự mở bản mới (nếu lúc đó mèo đang chạy; không thì tự mở `%LOCALAPPDATA%\Programs\MeoGoPhim\MeoGoPhim.exe`). Không có `--silent` thì hiện hộp thoại chờ bấm OK. Trong PowerShell đừng dùng `Start-Process -Wait` (nó chờ cả mèo vừa mở lại nên treo mãi); dùng `-PassThru` rồi `WaitForExit(60000)`, xong so mã băm file đã cài với `build\MeoGoPhim.exe`.

**Chụp ảnh để kiểm tra** (chỉ đổi trong bộ nhớ, không ghi đè thiết lập):

```powershell
.\build\MeoGoPhim.exe --preview nhan-vat.png vi chars          # các loại mèo
.\build\MeoGoPhim.exe --preview ban-phim.png vi kb             # các mẫu bàn phím
.\build\MeoGoPhim.exe --settings-shot caidat.png vi 4 600      # Cài đặt: trang 0–8, cuộn xuống 600 px
.\build\MeoGoPhim.exe --menu-shot menu.png vi                  # menu chuột phải
```

Nếu đặt biến môi trường `MEO_SHOT_SEARCH=">từ khoá"`, lệnh `--settings-shot` sẽ tìm kiếm rồi nhảy tới kết quả đầu tiên.

**Bài thử tự động** (chạy trước mỗi lần ra bản):

```powershell
powershell -ExecutionPolicy Bypass -File .\tests\run-tests.ps1            # build rồi chạy hết, khoảng 1–2 phút
powershell -ExecutionPolicy Bypass -File .\tests\run-tests.ps1 Picker     # chỉ các bài có tên chứa "Picker"
```

- Mỗi bài là một file `tests\<Tên>.cs`, biên dịch kèm `TestKit.cs`, nạp `build\MeoGoPhim.exe` bằng reflection và in `PASS` / `FAIL` từng mục.
- Dữ liệu thử nằm trong thư mục tạm (không đụng thiết lập thật). Mèo thật đang chạy không bị tắt.
- Các bài `Picker*` và `FavLanguage` **bấm chuột thật** và mở cửa sổ Cài đặt; `TypingJank` mở cửa sổ mèo. Đừng dùng máy (hay chơi game) trong lúc chạy.
- Bài hiện có: `PickerSpeed` (thời gian mở bảng, chỉ vẽ trang đang xem), `PickerPaging` (chia trang, lăn chuột, tìm, Xong), `PickerStaysOpen` (bảng không tự đóng khi rê / lăn / kéo), `PickerFavorites` (☆, lọc yêu thích, chuột phải), `FavLanguage` (yêu thích còn sau khi đổi ngôn ngữ, chuyển yêu thích kiểu cũ), `TypingJank` (thời gian khung khi gõ 20 phím/giây, có ảnh phủ bàn phím, tô màu, phông riêng).

**Ra bản mới:**
1. Chạy `tests\run-tests.ps1`. Có `FAIL` thì sửa trước.
2. Tăng `AssemblyVersion` ở đầu `src/MeoGoPhim.cs`, và thêm mục cho bản đó vào `CHANGELOG.md`.
3. Chạy `package.ps1`. Muốn ký số thì đặt trước `$env:MEO_SIGN_PFX` và `$env:MEO_SIGN_PASS` (cần Windows SDK).
4. Commit, push, rồi tạo Release `vX.Y.Z`.

**Để các bản cũ (từ v2.4.0) tự thấy bản mới:**
- Release phải ở chế độ **Latest** (không Draft, không Pre-release).
- Tag lớn hơn bản trước.
- Đính kèm **3 file**: `MeoGoPhim-Setup-vX.Y.Z.exe` (cho người mới tải) cùng `MeoGoPhim-vX.Y.Z-windows.zip` và `…zip.sha256` (bắt buộc cho tự cập nhật). Thiếu file `.sha256`, hoặc mã không khớp, thì app không cài.

Bản v2.3.0 trở về trước không tự cập nhật được.

**Cài đặt:**
- `MeoGoPhim.exe --install` chép exe vào `%LOCALAPPDATA%\Programs\MeoGoPhim`, tạo lối tắt Start Menu và đăng ký trong Settings › Apps. Không cần quyền Admin.
- `--uninstall` để gỡ.
- Cài khi mèo đang chạy: báo mèo thoát, **giữ** khoá "một bản" và chờ tiến trình cũ thoát hẳn (tối đa 20 giây) rồi mới chép file; xong thì tự mở lại bản mới (`--relaunch`). Mèo cũ không chịu thoát thì báo lỗi, không lặng lẽ đổi tên file rồi báo xong. Mèo mở lên mà thấy exe trên đĩa đã bị thay (so dấu thời gian build) thì tự mở lại từ file mới.
- Chạy thẳng exe vẫn được, như bản portable.

**Winget (tuỳ chọn):** chép `dist\winget\manifests\…` vào một fork của `microsoft/winget-pkgs`, rồi mở pull request.

---

## 9. Quy tắc khi sửa code

1. **Chỉ dùng cú pháp C# 5.** Không dùng `=>` cho thân hàm / thuộc tính, `$"..."`, `?.`, `nameof`, `out var`. Lambda viết kiểu `delegate { ... }` hoặc `() => ...`.
2. **Mọi file là UTF-8** (build với `/codepage:65001`). Không dùng `Get-Content` / `Set-Content` của PowerShell 5.1 khi chưa có `-Encoding UTF8`, vì sẽ hỏng chữ tiếng Việt. Script PowerShell có chữ tiếng Việt phải lưu UTF-8 **có BOM**.
3. **Chuỗi giao diện** viết bằng `L.T("tiếng Việt", "English")`; số định dạng bằng `L.N(...)`.
4. **Trong hook phím / chuột** chỉ được phát tiếng và đẩy vào `inputQ`. Mọi thứ đụng tới giao diện, mèo hay `cfg` phải làm trong `DrainInput`. Hook chậm thì cả máy khựng khi gõ.
5. **Không lưu hay gửi nội dung phím người dùng gõ.** Chỉ được đếm.
6. **Thêm nhóm gập trong Cài đặt:**
   - Ngay sau `Section(...)` và công tắc chính, gọi `var f = FoldBegin(p, ref y, "mã-nhóm");`.
   - Thêm các thẻ chi tiết.
   - Kết thúc bằng `FoldEnd(p, ref y, f);`.
   - Mã nhóm phải khác nhau, vì được lưu trong `opengroups`.
7. **Thêm lựa chọn mới về bàn phím:** gọi `Demo()` trong hàm `Set…` tương ứng. Gõ thử đi qua `PressKey(vk, true)`: không đếm phím, không combo, không phát tiếng.
8. **Git:** `git` có trong PATH (`C:\Program Files\Git\cmd\git.exe`); `gh` ở `C:\Program Files\GitHub CLI\gh.exe`. Tên git: `nameisminh`. Remote `origin` trỏ tới tên repo mới `CATtypingkeyboardtracking`.
9. **Bản quyền:**
   - Mã nguồn theo giấy phép MIT.
   - Mọi hình ảnh tự vẽ bằng code.
   - Mẫu bàn phím không dùng tên hay logo thương hiệu.
   - Ảnh PNG do người dùng tự cung cấp và tự chịu trách nhiệm.

---

## 10. Lỗi đã biết và việc tiếp theo

**Đã sửa** (không cần làm lại):
- Chữ "Packet" khi gõ tiếng Việt.
- Nhãn Backspace.
- Rò icon khay.
- Gõ nhanh bị đơ.
- Hàng nút bố cục bàn phím bị cắt.
- **Người thử báo "không bật được tiếng gõ phím"** (sửa trong v3.2.2). Hai nguyên nhân:
  - Cài mới thì tiếng gõ mặc định là "Tắt", và công tắc "Bật âm thanh" không chọn gói. Chỗ chọn "Kiểu tiếng" lại nằm trong phần gập. Đã sửa: cài mới có sẵn F65; bật âm thanh mà chưa có kiểu tiếng thì tự chọn F65; "Kiểu tiếng" luôn hiện.
  - Chế độ họp coi **mọi** app giữ micro là đang họp. Phần mềm tai nghe, NVIDIA Broadcast, Voicemeeter, hoặc app bị tắt ngang để lại dấu "đang dùng", làm mèo im mãi. Đã sửa: chỉ tính app họp/gọi (Zoom, Teams, Skype, Zalo, Discord, trình duyệt…), app đó phải còn chạy, và dấu "đang dùng" không quá 12 giờ. Bóng chữ ghi tên app ("Đang họp (Zoom)"). Bật âm thanh lúc đang họp thì mèo nói vì sao vẫn im.

**Đã thử và bỏ (03/12/2026):** viết phần phát tiếng gõ bằng Rust (WASAPI qua cpal). Đo bằng đồng hồ âm lượng của Windows: Rust trễ ~25 ms, waveOut cũ ~5 ms, nên giữ waveOut. Hook bàn phím đã nhẹ (luồng riêng, gần như không tạo đối tượng mỗi phím), không đáng chuyển sang Rust. Chỉ chuyển sang Rust phần nào đo được là tốt hơn.

**Đã làm 04/12/2026 (đã phát hành trong v3.6.0).** Đã chạy 04/12 chiều: cả 8 bài trong `tests\` đạt trừ `FrameRate` (xem dưới); đã cài thử một lần, trình cài chờ mèo cũ thoát rồi tự mở bản mới, đúng file.
- Đo `TypingJank` (gõ 20 phím/giây): p95 một khung 5–6 ms, chậm nhất 8–13 ms ở cả 4 cách bày (mặc định / ảnh phủ / + tô màu / + phông), không khung nào quá 16,7 ms. Không cần sửa.
- `FrameRate` (màn 180 Hz) tìm ra hai lỗi, **đã sửa**: (1) chọn 60 thật ra chỉ được ~38 nhịp/giây (đồng hồ WinForms 16 ms bị Windows làm tròn lên ~31 ms; có từ trước): mèo giờ luôn chạy bằng `FrameTimer`, đo được đúng 30 / 60 / 144 / 180. (2) chọn 144 / 180 thì lúc rảnh vẫn chạy đủ nhịp (CPU ~9% / ~17%): giờ rảnh quá 0,2 giây thì hạ còn 15 nhịp/giây (`PaceIdle`), có phím / chuột thì đánh thức ngay (đo 3–5 ms). Sau khi sửa, rảnh: 144 → 15 nhịp/giây, 180 → ~29 (lúc mèo giật tai thì chạy đủ nhịp), CPU ~2%. Lúc gõ: 60 ~13–18%, 144 ~33–47%, 180 ~48–53% một nhân (gồm cả vòng của bài đo).
- Trình cài chờ mèo cũ thoát hẳn rồi mới chép, sau đó tự mở lại đúng bản mới (`src/Install.cs`); tự cập nhật chờ mèo cũ tối đa 30 giây (trước 10). Lỗi "bảng chọn tự đóng" hôm 04/12 thật ra là do máy chạy nhầm bản cũ vì lỗ hổng này. **Chưa cài thử** (phải cài đè mèo đang chạy).
- Bảng chọn có ảnh chỉ vẽ ảnh ô của trang đang xem (12 ô thay vì 54), sang trang thì vẽ tiếp (`DropPopup.PageShown`). Đo với thiết lập mặc định: mở bảng mèo ~150 ms, bàn phím ~105 ms (trước ~150 / ~118 ms); phần lớn thời gian là dựng 54 ô, không phải vẽ ảnh.
- Yêu thích của danh sách chữ lưu theo mã cố định (`k:<danh sách>/<mã>`, ví dụ `k:font/<spec>`, `k:keysnd/x68`), không theo tên hiển thị; yêu thích kiểu cũ (`l:…`) tự chuyển khi mở danh sách.
- Thư mục `tests\` (mục 8). Các bài đã chạy đạt (04/12).
- Tuỳ chọn khung hình/giây (Cài đặt › Chung › "Độ mượt", ngay dưới Ngôn ngữ & giao diện): 30, 60 (mặc định), 90, 120, 144, 165, 240, theo màn hình (`cfg.Fps`, khoá `fps`, 0 = theo màn hình). Mọi mức đều chạy bằng `src/FrameTimer.cs` (luồng riêng, đồng hồ chờ độ phân giải cao, gộp nhịp) vì đồng hồ WinForms bị làm tròn (16 ms thành ~31 ms). Cùng số khung áp cho khung xem trước trong Cài đặt và ảnh xem thử nổi (trước 25 khung/giây), cửa sổ Tô màu (trước 20). Lúc rảnh hạ còn 15 nhịp/giây, vẽ 15 / 6 khung/giây (ngủ) tính theo thời gian. Chạy pin + tiết kiệm pin vẫn 30. Đã chạy thử bằng `tests\FrameRate.cs`, đạt.
- Ô tìm cài đặt và ô tìm trong bảng chọn không còn khựng khi gõ nhanh: đợi ngừng gõ 150 / 120 ms mới tìm (Enter tìm ngay), chữ bỏ dấu của mỗi mục tính một lần rồi dùng lại, thẻ kết quả dựng một lần rồi chỉ đổi chữ (trước đây mỗi phím huỷ và tạo lại tới 60 thẻ). Bài thử `tests\SearchTyping.cs` đạt (mỗi phím ≤ 12 ms).
- Tô màu từng phím: trong cửa sổ Tô màu, bấm một phím chỉ tô phím đó (lưu `kb.k.<mã phím>=RRGGBB` trong `cfg.Paint`, `KbStyle.KeyCols`, `KeyCap.Vk`); giữ Shift khi bấm để tô cả nhóm như trước (mặt phím / phím điểm nhấn). Nút "Bỏ màu từng phím" dưới nhóm Bàn phím. Nút "Hiện mèo" ở góc hình: tắt thì mèo biến mất khỏi hình để tô các phím mèo đang nằm lên. Bài thử `tests\PaintKeys.cs` đạt (tô A, vẽ ra đúng A đỏ, S không đổi, bấm chuột thật vào F, bỏ màu, hoàn tác). Giữ Shift khi bấm: bài thử bấm với Shift thật, đạt. Từ v3.6.0 còn có: bấm rồi kéo để tô liền nhiều phím (một lần Hoàn tác), Ctrl + bấm tô cả hàng, nút tô theo nhóm (chữ cái / số / phím F / phím khác), chuyển màu ngang bàn phím (`tests\PaintMany.cs`).
- Phông giống trang web (steamapikey): Be Vietnam Pro (chữ), Bricolage Grotesque (tiêu đề, combo / WPM), JetBrains Mono (tên phím, đồng hồ bàn phím). File `assets\fonts\*.ttf` (Google Fonts, SIL OFL 1.1) nhúng vào exe dạng `font/<file>` (exe +~675 KB), lúc chạy chép ra `<dữ liệu>\fonts-builtin` rồi nạp như phông người dùng (nạp thẳng từ bộ nhớ có lúc mất một họ phông). Là phông mặc định; chọn phông khác trong Cài đặt thì phông đó thắng. Mọi chỗ viết cứng "Segoe UI" đổi sang `AppFonts.Std` / `MonoFont`. Bài thử `tests\BuiltinFonts.cs` đạt 10/10 lần. **Còn thiếu:** file giấy phép OFL đi kèm phông (giấy phép yêu cầu).

**Đã sửa ở v3.6.0** (tìm được khi test 03/12/2026):
- Rò bộ nhớ khi mở / đóng Cài đặt: `helpTip` (ToolTip) không được Dispose, cửa sổ ToolTip giữ cả cửa sổ Cài đặt. Đã Dispose, và khi đóng Cài đặt buông hết trang / danh sách. Còn lại: chương trình trợ năng / bộ gõ (UI Automation) đôi khi giữ cửa sổ đã đóng qua đối tượng trợ năng, app không chặn được; cửa sổ bị giữ chỉ còn ~15 KB. Bài thử `tests\SettingsMemory.cs` (30 lần mở / đóng, đừng chạy khi người dùng đang dùng máy).
- Đèn bàn phím: hàng Hiệu ứng trước hàng Màu, ô màu riêng chỉ hiện khi chọn "Màu riêng" (`WithOwnColor`).
- Mở exe lần hai: bản mới bật sự kiện `MeoGoPhim_Show_7f3a`, mèo đang chạy gọi `Summon` (hiện mèo, mở / đưa Cài đặt lên trước).
- Gỡ cài đặt: `Environment.Exit(0)` ngay sau OK cuối; cmd xoá thư mục thử lại mỗi giây tới 30 lần. Chưa đo lại trên máy thật (gỡ thật sẽ gỡ bản đang cài).
- Chế độ họp: dấu micro của app không đóng gói chỉ tính khi đúng file exe đó (so đường dẫn đầy đủ) đang chạy (`RunningAt`).
- Chưa test: ô mật khẩu trong trình duyệt, Ctrl+Alt+Del / khoá máy thật, game quyền Admin, đổi màn hình / DPI, ngủ máy, tự cập nhật, chế độ họp với cuộc gọi Zoom / Teams thật, phần Rust trên máy khác (Windows 10, máy không có Media Foundation).

**Cảnh báo virus (04/12/2026, chưa xử lý xong):** VirusTotal quét `MeoGoPhim.exe` v3.6.0 (SHA-256 `276bf9ee…7847677`): 2/68 báo, Kaspersky `HEUR:Trojan.Win32.Generic` và Trapmine `Malicious.moderate.ml.score` (cả hai đoán theo hành vi / máy học, 66 trình còn lại sạch). Gần như chắc là báo nhầm: app bắt phím toàn hệ thống (giống keylogger), chưa ký số, giải nén DLL / phông ra đĩa, tự chạy cùng Windows, gỡ cài đặt bằng cmd xoá thư mục. Để dò nguyên nhân đã build 6 bản thử trong `dist\vt` (không commit): `MeoGoPhim-3.5.0.exe`, `v360-rebuild` (build lại không đổi), `v360-no-procpath` (bỏ `RunningAt` đọc đường dẫn tiến trình), `v360-old-uninstall` (lệnh xoá thư mục kiểu cũ), `v360-no-foreground` (bỏ `AllowSetForegroundWindow`), `v360-none-of-3`. **Chưa tải lên VirusTotal** (cần chủ dự án tự tải hoặc kết nối Claude in Chrome). Cách đọc: 3.5.0 cũng bị → do thứ có từ trước, báo nhầm cho Kaspersky; chỉ bản 3.6.0 bị → bản thử nào sạch thì phần bị bỏ ở bản đó là thủ phạm. Báo nhầm: https://opentip.kaspersky.com/ (chủ dự án tự gửi).

**Việc tiếp theo:**
1. Dò cảnh báo virus ở trên (tải 6 bản thử lên VirusTotal), rồi đổi phần gây cảnh báo hoặc báo nhầm cho Kaspersky.
2. Ý tưởng: nút "Gõ thử" cạnh khung xem trước; chọn gõ tiếng Việt / tiếng Anh cho tên phím.

**Đã quyết định:**
- **Không ký số exe** (chủ dự án chọn, 03/12/2026). Chấp nhận cảnh báo SmartScreen; đừng đề xuất lại việc mua chứng chỉ ký số. Phần ký số tuỳ chọn trong `package.ps1` cứ để nguyên, không cần dùng.
- **Test kỹ trước, sửa sau:** trước khi sửa app hay ra bản, phải test thật nhiều (chạy app thật, gõ thật, xem `log.txt`), báo lỗi tìm được cho chủ dự án, rồi chủ dự án mới quyết định sửa gì.

---

## 11. Câu dặn khi chuyển sang công cụ khác

> Đây là dự án C# WinForms (.NET Framework 4.x, chỉ cú pháp C# 5), build bằng `build.ps1` dùng `csc.exe` của Windows. Mã nguồn nằm trong `src/`, chia nhiều file (bảng ở mục 5, kiến trúc ở mục 6). Đọc `TONG-QUAT.md` trước. Giữ mọi chuỗi giao diện dạng `L.T("vi", "en")`, giữ file UTF-8, không làm việc nặng trong hook phím, và không lưu hay gửi nội dung phím người dùng gõ.
