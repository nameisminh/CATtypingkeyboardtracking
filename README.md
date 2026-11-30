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

- **Characters:** cat, puppy, bunny, bear, panda, fox, or **your own PNG image** (for example an anime character). The image can have a second "typing" pose and two little tapping hands.
- **20 keyboard + mouse styles** inspired by popular 2026 looks: minimal white, office black, retro, gaming RGB, milk pink, matcha, navy & gold, lavender, walnut wood, silver aluminum, clear ice, cyberpunk, milk tea, pink & black, ocean, mint chocolate, sakura, low profile, sunset, samurai.
- **Custom colors:** type a hex code (e.g. `#F2A65A`) or pick from a color dialog for fur, eyes, paws, pattern, keyboard body, keycaps, accent keys, press light and mouse. Choose underglow (RGB / two-tone neon), material (wood / clear / aluminum) and mouse shape.
- **Animations:** the paw on the matching side presses the key you hit, the key lights up and its name floats up (display time adjustable, 0.3–10 s). Eyes follow the cursor, the pet blinks, wags its tail, falls asleep after 45 s, and shows hearts and its name when clicked.
- **Typing statistics:** keys typed per day, with a 7/30/90-day chart and a day-by-day table.
- **Settings window** with a dark UI; every change applies and saves instantly. Right-click menu and tray icon for quick changes.
- **English / Vietnamese** interface.
- **Games:** "Run as Admin" option so the pet can hear keys in games that run as administrator (Windows blocks this otherwise). Use Borderless/Windowed mode so the pet stays visible.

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
| `src/Looks.cs` | Character drawing, the 20 keyboard/mouse styles, PNG loading |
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

- **Nhân vật:** mèo, cún, thỏ, gấu, gấu trúc, cáo, hoặc **ảnh PNG của bạn** (ví dụ nhân vật anime). Ảnh có thể kèm một tư thế "đang gõ" và hai bàn tay nhỏ gõ phím.
- **20 mẫu bàn phím + chuột** theo các phong cách được ưa chuộng năm 2026: trắng tối giản, đen văn phòng, retro, gaming RGB, hồng sữa, matcha, navy & vàng, oải hương, gỗ óc chó, nhôm bạc, trong suốt, cyberpunk, trà sữa, hồng & đen, đại dương, bạc hà sô-cô-la, hoa anh đào, mỏng nhẹ, hoàng hôn, samurai.
- **Tự chọn màu:** gõ mã hex (ví dụ `#F2A65A`) hoặc chọn trong bảng màu cho lông, mắt, bàn chân, hoa văn, thân bàn phím, phím, phím điểm nhấn, đèn khi bấm và chuột. Chọn đèn nền (RGB / neon 2 màu), chất liệu (gỗ / trong suốt / nhôm) và kiểu chuột.
- **Hoạt ảnh:** tay bên tương ứng bấm đúng phím bạn gõ, phím sáng lên và tên phím bay lên (chỉnh thời gian hiện từ 0,3 đến 10 giây). Mắt nhìn theo con trỏ, chớp mắt, vẫy đuôi, ngủ sau 45 giây không gõ, thả tim và hiện tên khi được bấm vào.
- **Thống kê:** số phím gõ mỗi ngày, có biểu đồ 7/30/90 ngày và bảng chi tiết từng ngày.
- **Cửa sổ Cài đặt** giao diện tối; mọi thay đổi áp dụng và lưu ngay. Vẫn có menu chuột phải và biểu tượng dưới khay để chỉnh nhanh.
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
