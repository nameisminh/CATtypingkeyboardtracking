# Mèo Gõ Phím · Typing Cat

A tiny desktop pet for Windows that sits on your screen with its own keyboard and mouse, and types along with you.
Một chú thú cưng nhỏ trên desktop Windows, có bàn phím và chuột riêng, gõ phím theo bạn.

Made by **[nameisminh](https://github.com/nameisminh)** · Làm bởi **nameisminh**. If you reuse the code or artwork, please credit the author and link back to this repo.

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
- **Pick up the cat:** press on the cat and drag to lift it by the scruff; it dangles and swings as you move, then drops onto the keyboard wherever you let go. It naps there for a moment, but your work comes first: as soon as you type or keep using the mouse, it runs back. Sweep the cursor back and forth over the cat a few times and it gets comfy: sleepy eyes, purring, little hearts.
- **23 expressions:** eyes follow the cursor; happy when petted, shy when petted for a long time, angry when clicked too much, star eyes and a little ♪ when you type fast, sweating when you keep deleting or press Ctrl+Z, proud on Ctrl+S, a wink on Ctrl+C / Ctrl+V, startled when woken up or on Esc, dizzy when you shake the mouse, curious and then heart eyes when the cursor rests on its head, sad when it can't hear keys, and sleepy / asleep when idle (sooner late at night), yawning when drowsy. Laughs when you type "haha", "hihi", "lol"…, cries on "huhu" or a long run of deletes, looks cool and then focused during long combos.
- **Privacy:** when you type in a password field the cat **covers its eyes with its tail** and no key names are shown.
- **Key sounds:** 7 built-in sound packs recorded from real keyboards (AULA F65, Attack Shark X68 HE, Knob Keyboard, Velvet Moss, Custom Creamy, YUNZII C75, Womier SK75 TMR), or load your own a **Mechvibes sound pack** (old and new `config.json` formats; `.ogg`, `.wav`, `.mp3`; the Ogg Vorbis decoder is built in).
- **Combo:** counts keys typed in a row; at 10, 25, 50, 100… the keyboard flashes, a "ding" plays and the cat cheers. Pick where the counter shows, or turn it off from the right-click menu.
- **Effects:** typing effects (stars, hearts, bubbles, confetti, snow, notes) with color, amount and size; keyboard light effects (afterglow, ripple, bounce, wave, breathing, rain) with their own color or rainbow; accessories (hats, scarves, glasses…) with colors and effects; keyboard tilt; mouse shape, color, light and cable; "Random outfit".
- **Welcome screen:** on first launch, a 5-step setup to pick the cat, keyboard, sounds and effects before you start.
- **Window:** size 30–300% (Ctrl + scroll over the cat), opacity, click-through lock, pin to a display, always on top, start with Windows.
- **Settings window** in a Windows 11 style, with **search (Ctrl+F)**, a live preview you can zoom, pan and rotate, **dark / light / follow Windows** theme, sliders with number boxes, and a quick right-click menu with sliders for size and volume.
- **Typing statistics:** keys typed per day, with a 7/30/90-day chart and a day-by-day table.
- **English / Vietnamese** interface.
- **Games:** "Run as Admin" option so the pet can hear keys in games that run as administrator (Windows blocks this otherwise). Use Borderless/Windowed mode so the pet stays visible.

![Expressions](docs/images/faces.png)

![Settings](docs/images/settings.png)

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
| `src/SettingsForm.cs` | Settings window, welcome screen, search and statistics page |
| `src/Audio.cs` | Key sounds (built-in + your own Mechvibes packs) |
| `sounds/` | Built-in sound packs (embedded into the exe at build time). Pack authors: c☆rti (F65, X68, Knob, Creamy, C75), Morg (Velvet Moss), Laika/Raika (SK75 TMR) |
| `src/Vorbis.cs` | Built-in Ogg Vorbis decoder for `.ogg` sound packs |
| `src/Looks.cs` | Cat drawing and colors, keyboard layouts, the 22 keyboard/mouse styles, PNG loading |
| `docs/TONG-QUAN.md` | Development notes (Vietnamese) |

### License and content

- Code: [MIT License](LICENSE), © 2026 nameisminh. Keep the copyright notice and credit the author when you reuse it.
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
- **23 biểu cảm:** mắt nhìn theo con trỏ; vuốt thì vui, vuốt lâu thì ngại, bấm dồn dập thì giận, gõ nhanh thì mắt sao và hát ♪, xoá liên tục hay Ctrl+Z thì toát mồ hôi, Ctrl+S thì tự hào, Ctrl+C / Ctrl+V thì nháy mắt, bị đánh thức hay bấm Esc thì giật mình, lắc chuột mạnh thì chóng mặt, để chuột trên đầu thì tò mò rồi mắt trái tim, không nghe được phím thì buồn, để lâu thì lim dim, ngáp rồi ngủ (khuya thì buồn ngủ sớm hơn). Gõ "haha", "hihi", "lol"… thì cười lớn, gõ "huhu" hay xoá liên tục thì khóc, combo dài thì ngầu rồi tập trung.
- **Riêng tư:** gõ vào ô mật khẩu thì mèo **lấy đuôi che mắt**, không hiện tên phím.
- **Tiếng gõ phím:** 7 gói tiếng có sẵn thu từ bàn phím thật (AULA F65, Attack Shark X68 HE, Knob Keyboard, Velvet Moss, Custom Creamy, YUNZII C75, Womier SK75 TMR), hoặc nạp **gói âm thanh Mechvibes** (config cũ lẫn mới; `.ogg`, `.wav`, `.mp3`; bộ giải mã Ogg Vorbis viết sẵn trong app).
- **Combo:** đếm số phím gõ liên tục; mốc 10, 25, 50, 100… thì bàn phím loé sáng, kêu "ting" và mèo phấn khích. Chọn được vị trí hiện combo, bật tắt nhanh trong menu chuột phải.
- **Hiệu ứng:** hiệu ứng khi gõ (sao, tim, bong bóng, pháo giấy, tuyết, nốt nhạc) chỉnh màu, số lượng, cỡ; đèn bàn phím (đèn lưu, gợn sóng, phím nảy, sóng màu, nhịp thở, mưa đèn) theo màu riêng hoặc cầu vồng; phụ kiện (mũ, khăn, kính…) đổi màu và có hiệu ứng; nghiêng bàn phím; tuỳ chỉnh chuột; "Random phối đồ".
- **Màn hình chào mừng:** lần đầu mở app có 5 bước chỉnh trước mèo, bàn phím, âm thanh và hiệu ứng.
- **Nhấc mèo:** bấm giữ lên mèo rồi kéo để xách gáy mèo lên; mèo buông thõng bốn chân, đung đưa qua lại theo tay, thả ra là rơi xuống đúng chỗ đó trên bàn phím. Mèo nằm đó một lúc, nhưng thao tác của bạn luôn được ưu tiên: hễ gõ phím hay tiếp tục dùng chuột là mèo chạy lại ngay. Lướt chuột qua lại trên mèo vài lần thì mèo thoải mái, lim dim, rừ rừ, thả tim.
- **Cửa sổ:** kích thước 30–300% (giữ Ctrl + lăn chuột trên mèo), độ đậm, khoá click xuyên qua, ghim theo màn hình, luôn trên cùng, khởi động cùng Windows.
- **Cửa sổ Cài đặt** kiểu Windows 11, có **ô tìm kiếm (Ctrl+F)**, khung xem trước mèo trực tiếp (phóng to, kéo, xoay được), giao diện **tối / sáng / theo Windows**, thanh trượt kèm ô nhập số; menu chuột phải có sẵn thanh trượt kích thước và âm lượng.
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

- Mã nguồn: [Giấy phép MIT](LICENSE), © 2026 nameisminh. Dùng lại thì giữ nguyên dòng bản quyền và ghi nguồn tác giả.
- Toàn bộ hình ảnh (thú cưng, bàn phím, chuột) do dự án tự vẽ bằng code. Các mẫu bàn phím và chuột chỉ mô tả theo phong cách và màu sắc, không dùng tên hay logo thương hiệu nào.
- Nếu bạn dùng ảnh của riêng mình (ví dụ nhân vật anime), bạn tự chịu trách nhiệm về quyền sử dụng ảnh đó. Ảnh chỉ được dùng trên máy bạn và không thuộc dự án này.
