# Mèo Gõ Phím · Typing Cat

A tiny desktop pet for Windows that sits on your screen with its own keyboard and mouse, and types along with you.
Một chú thú cưng nhỏ trên desktop Windows, có bàn phím và chuột riêng, gõ phím theo bạn.

[English](#english) · [Tiếng Việt](#tiếng-việt)

![Characters](docs/images/characters.png)

---

## English

### Download

1. Open **[Releases](../../releases/latest)** and download `MeoGoPhim-v…-windows.zip`.
2. Unzip it anywhere and run `MeoGoPhim.exe`. Nothing to install.

Requires Windows 10 or 11 (.NET Framework 4.x, already built into Windows).

> The exe is not code-signed, so Windows SmartScreen may show "Windows protected your PC". Click **More info → Run anyway**.
> Because the app listens to global keyboard and mouse events to animate the pet, some antivirus tools may flag it. The full source is in this repo, so you can read it and build it yourself.

### Features

- **The cat:** a small kawaii cat lying on the keyboard. It **runs to every key you press** and taps it, and when you use the mouse it turns around and **stretches its tail to the mouse**. 16 breeds: white, grey, orange, cream, black with gold eyes, pink, tabby, ginger tabby, calico, tuxedo, Siamese, cow cat, Russian Blue, Scottish Fold, Persian and Maine Coon, each with its own pattern, ears and eye color. Or pick your own fur and stripe colors. Effects: dust when it runs and sparkles on each key (each can be turned off). Or use **your own PNG image** instead (for example an anime character), with an optional "typing" pose and two little tapping hands.
- **Keyboards:** 6 layouts (60%, 65%, 98, 108, 108 with a clock screen and knob, Mac) and 22 styles, or mix your own body, keycap, accent, press-light and mouse colors with underglow, material and mouse shape.
- **Typing:** the paw presses the key you hit, the key lights up and its name pops up in a little keycap (0.3–10 s). Vietnamese input methods (Unikey, EVKey) show the real accented letter.
- **Mouse:** the left paw grabs the mouse while you move it and lets go when you stop; left / middle / right clicks light up in their own colors.
- **16 expressions:** eyes follow the cursor; happy when petted (with a purr), angry when clicked too much, star eyes and a little ♪ when you type fast, sweating when you keep deleting or press Ctrl+Z, proud on Ctrl+S, a wink on Ctrl+C / Ctrl+V, startled when woken up or on Esc, dizzy when you shake the mouse, curious and then heart eyes when the cursor rests on its head, sad when it can't hear keys, and sleepy / asleep when idle (sooner late at night).
- **Privacy:** when you type in a password field the cat covers its eyes and no key names are shown.
- **Window:** size 30–300% (Ctrl + scroll over the cat), opacity, click-through lock, pin to a display, always on top, start with Windows.
- **Settings window** with a live preview of the cat, **dark / light / follow Windows** theme, sliders with number boxes, and a quick right-click menu with sliders for size and volume.
- **Typing statistics:** keys typed per day, with a 7/30/90-day chart and a day-by-day table.
- **English / Vietnamese** interface.
- **Games:** "Run as Admin" option so the pet can hear keys in games that run as administrator (Windows blocks this otherwise). Use Borderless/Windowed mode so the pet stays visible.

![Expressions](docs/images/faces.png)

![Settings](docs/images/settings.png)

![Keyboard styles](docs/images/keyboards.png)

### Privacy

The app **never records, stores or sends the keys you type**. Key events are only used to animate the pet and to count how many keys you press per day. Everything stays on your PC in `%APPDATA%\MeoGoPhim\`:

| File | Content |
|---|---|
| `settings.txt` | Your settings |
| `history.txt` | One line per day: `2026-11-30=2468` (just the count) |
| `characters\` | Copies of the images you chose for a PNG character |

Delete that folder to reset everything.

### Build from source

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1     # -> build\MeoGoPhim.exe
powershell -ExecutionPolicy Bypass -File .\package.ps1   # -> dist\MeoGoPhim-v<version>-windows.zip
```

Uses the `csc.exe` that ships with Windows; no Visual Studio or SDK needed.

| File | Purpose |
|---|---|
| `src/MeoGoPhim.cs` | Main window, animation, hooks, menu, settings and history |
| `src/SettingsForm.cs` | Settings window and statistics page |
| `src/Looks.cs` | Cat drawing and colors, keyboard layouts, the 22 keyboard/mouse styles, PNG loading |
| `docs/TONG-QUAN.md` | Development notes (Vietnamese) |

### License and content

- Code: [MIT License](LICENSE).
- All artwork (pets, keyboards, mice) is drawn in code by this project. Keyboard and mouse styles are described by look and color only; they use no brand names or logos.
- If you load your own image (for example an anime character), you are responsible for having the right to use it. Images you load are only used on your PC and are not part of this project.

---

## Tiếng Việt

### Tải về

1. Vào **[Releases](../../releases/latest)**, tải file `MeoGoPhim-v…-windows.zip`.
2. Giải nén ở đâu cũng được rồi chạy `MeoGoPhim.exe`. Không cần cài đặt.

Cần Windows 10 hoặc 11 (.NET Framework 4.x, có sẵn trong Windows).

> File exe chưa được ký số nên Windows SmartScreen có thể báo "Windows protected your PC". Bấm **More info → Run anyway**.
> Vì app nghe phím và chuột toàn hệ thống để tạo hoạt ảnh, một số phần mềm diệt virus có thể cảnh báo nhầm. Toàn bộ mã nguồn có trong repo này, bạn có thể tự đọc và tự build.

### Tính năng

- **Mèo:** chú mèo nhỏ dễ thương nằm trên bàn phím, **chạy tới đúng phím bạn bấm** để gõ, còn khi bạn dùng chuột thì quay lưng lại và **vươn đuôi dài ra cầm chuột**. 16 loại mèo: trắng, xám, cam, kem, mun mắt vàng, hồng, mướp, cam mướp, tam thể, tuxedo, Xiêm, bò sữa, xanh Nga, tai cụp, Ba Tư lông dài, lông xù nâu; mỗi loại có hoạ tiết, dáng tai, màu mắt riêng. Hoặc tự chọn màu lông và màu sọc. Hiệu ứng: bụi khi mèo chạy, lấp lánh khi gõ phím (tắt được). Hoặc dùng **ảnh PNG của bạn** thay cho mèo (ví dụ nhân vật anime), có thể kèm tư thế "đang gõ" và hai bàn tay nhỏ.
- **Bàn phím:** 6 bố cục (60%, 65%, 98, 108, 108 có màn hình đồng hồ và núm xoay, Mac) và 22 mẫu, hoặc tự phối màu thân, phím, phím điểm nhấn, đèn khi bấm, chuột cùng đèn nền, chất liệu, kiểu chuột.
- **Gõ phím:** tay bấm đúng phím bạn gõ, phím sáng lên, tên phím hiện trong một ô keycap nhỏ (0,3–10 giây). Gõ tiếng Việt bằng Unikey, EVKey hiện đúng chữ có dấu.
- **Chuột:** tay trái cầm chuột khi bạn di chuột và buông ra khi ngừng; nút trái / giữa / phải sáng mỗi nút một màu.
- **16 biểu cảm:** mắt nhìn theo con trỏ; vuốt thì vui và kêu rừ rừ, bấm dồn dập thì giận, gõ nhanh thì mắt sao và hát ♪, xoá liên tục hay Ctrl+Z thì toát mồ hôi, Ctrl+S thì tự hào, Ctrl+C / Ctrl+V thì nháy mắt, bị đánh thức hay bấm Esc thì giật mình, lắc chuột mạnh thì chóng mặt, để chuột trên đầu thì tò mò rồi mắt trái tim, không nghe được phím thì buồn, để lâu thì lim dim rồi ngủ (khuya thì buồn ngủ sớm hơn).
- **Riêng tư:** gõ vào ô mật khẩu thì mèo che mắt, không hiện tên phím.
- **Cửa sổ:** kích thước 30–300% (giữ Ctrl + lăn chuột trên mèo), độ đậm, khoá click xuyên qua, ghim theo màn hình, luôn trên cùng, khởi động cùng Windows.
- **Cửa sổ Cài đặt** có khung xem trước mèo trực tiếp, giao diện **tối / sáng / theo Windows**, thanh trượt kèm ô nhập số; menu chuột phải có sẵn thanh trượt kích thước và âm lượng.
- **Thống kê:** số phím gõ mỗi ngày, có biểu đồ 7/30/90 ngày và bảng chi tiết từng ngày.
- **Giao diện tiếng Việt / tiếng Anh.**
- **Chơi game:** tuỳ chọn "Chạy với quyền Admin" để nhân vật nghe được phím trong game chạy quyền Admin (nếu không Windows sẽ chặn). Để game ở chế độ Borderless/Windowed thì nhân vật mới hiện trên game.

### Quyền riêng tư

App **không ghi lại, không lưu và không gửi đi phím nào bạn gõ**. Phím bấm chỉ dùng để tạo hoạt ảnh và đếm số lần bấm mỗi ngày. Mọi dữ liệu nằm trên máy bạn, trong `%APPDATA%\MeoGoPhim\`:

| File | Nội dung |
|---|---|
| `settings.txt` | Thiết lập của bạn |
| `history.txt` | Mỗi ngày một dòng: `2026-11-30=2468` (chỉ có con số) |
| `characters\` | Bản sao các ảnh bạn chọn cho nhân vật PNG |

Xoá thư mục này để đặt lại toàn bộ.

### Tự build

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1     # -> build\MeoGoPhim.exe
powershell -ExecutionPolicy Bypass -File .\package.ps1   # -> dist\MeoGoPhim-v<phiên bản>-windows.zip
```

Dùng `csc.exe` có sẵn trong Windows, không cần Visual Studio hay SDK.

### Giấy phép và nội dung

- Mã nguồn: [Giấy phép MIT](LICENSE).
- Toàn bộ hình ảnh (thú cưng, bàn phím, chuột) do dự án tự vẽ bằng code. Các mẫu bàn phím và chuột chỉ mô tả theo phong cách và màu sắc, không dùng tên hay logo thương hiệu nào.
- Nếu bạn dùng ảnh của riêng mình (ví dụ nhân vật anime), bạn tự chịu trách nhiệm về quyền sử dụng ảnh đó. Ảnh chỉ được dùng trên máy bạn và không thuộc dự án này.
