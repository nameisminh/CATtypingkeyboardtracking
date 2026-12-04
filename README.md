# Mèo Gõ Phím · Typing Cat

A tiny desktop pet for Windows that sits on your screen with its own keyboard and mouse, and types along with you.
Một chú thú cưng nhỏ trên desktop Windows, có bàn phím và chuột riêng, gõ phím theo bạn.

Made by **[nameisminh](https://github.com/nameisminh)** · Làm bởi **nameisminh**. If you reuse the code or artwork, please credit the author and link back to this repo.

[English](#english) · [Tiếng Việt](#tiếng-việt)

![Characters](docs/images/characters.png)

---

## English

### Download

1. Open **[Releases](../../releases/latest)** and download `MeoGoPhim-Setup-v….exe`.
2. Double-click it and press **Install**. It installs for your user only (no Admin needed), adds Start Menu and desktop shortcuts, and opens the cat. Remove it any time in Settings › Apps.

Prefer a portable copy? Download `MeoGoPhim-v…-windows.zip` instead, unzip it anywhere and run `MeoGoPhim.exe`.

Requires Windows 10 or 11 (.NET Framework 4.x, already built into Windows).

> The exe is not code-signed, so Windows SmartScreen may show "Windows protected your PC". Click **More info → Run anyway**.
> Because the app listens to global keyboard and mouse events to animate the pet, some antivirus tools may flag it. The full source is in this repo, so you can read it and build it yourself.

### Features

- **The cat:** a small kawaii cat lying on the keyboard. It **runs to every key you press** and taps it, and when you use the mouse it turns around and **stretches its tail to the mouse**. 29 breeds: white, grey, orange, cream, black with gold eyes, pink, tabby, ginger tabby, calico, tuxedo, Siamese, cow cat, Russian Blue, Scottish Fold, Persian, Maine Coon, Bengal, silver tabby, tortoiseshell, orange & white, grey & white, British Shorthair, Ragdoll, Havana brown, Abyssinian, Sphynx, white with blue eyes, mint and lavender, each with its own pattern, ears and eye color. Or pick your own fur and stripe colors. Effects: dust when it runs and sparkles on each key (each can be turned off). Or use **your own PNG image** instead (for example an anime character), with an optional "typing" pose and two little tapping hands.
- **Keyboards:** 9 layouts (40%, 60%, 65%, 75%, 89 / TKL, 98, 108, 108 with a clock screen and knob, Mac) and 38 styles (including gradient keycaps, carbon fiber and marble), or mix your own body, keycap, accent, press-light and mouse colors with underglow, material (plain, wood, clear, aluminum, carbon, marble), gradient keycaps and 8 redrawn mouse shapes (classic, ergonomic, esports, cat ears, round, trackball, slim travel, honeycomb).
- **Typing:** the paw presses the key you hit (left-hand keys like ASDFG with the left paw, right-hand keys like HJKL; with the right, as in touch typing), the key lights up and its name shows in a little keycap (0.3–10 s), either in a row that slides along above the keyboard or floating up. Vietnamese input methods (Unikey, EVKey) show the real accented letter.
- **Smooth when you type fast:** key capture runs on its own thread, so a busy frame never holds up your keys, and effects thin out automatically during fast bursts.
- **Mouse:** the left paw grabs the mouse while you move it and lets go when you stop, and its eyes grow big and sparkly while the cursor moves; left / middle / right clicks light up in their own colors.
- **Pick up the cat:** press on the cat and drag to lift it by the scruff; it dangles and swings as you move, then drops onto the keyboard wherever you let go. It naps there for a moment, but your work comes first: as soon as you type or keep using the mouse, it runs back. Sweep the cursor back and forth over the cat a few times and it gets comfy: sleepy eyes and little hearts.
- **23 expressions:** eyes follow the cursor; happy when petted, shy when petted for a long time, angry when clicked too much, star eyes and a little ♪ when you type fast, sweating when you keep deleting or press Ctrl+Z, proud on Ctrl+S, a wink on Ctrl+C / Ctrl+V, startled when woken up or on Esc, dizzy when you shake the mouse, curious and then heart eyes when the cursor rests on its head, sad when it can't hear keys, and sleepy / asleep when idle (sooner late at night), yawning when drowsy. Laughs when you type "haha", "hihi", "lol"…, cries on "huhu" or a long run of deletes, looks cool and then focused during long combos. **Every reaction is customizable:** pick another face, Random, or No change for 29 events (clicks, scrolling, shortcuts, typing "haha", combos, being lifted, fed…), or turn expressions off.
- **Privacy:** when you type in a password field (in any app, browsers included) the cat **curls its tail over its eyes** and no key names are shown.
- **Key sounds:** 7 built-in sound packs recorded from real keyboards (AULA F65, Attack Shark X68 HE, Knob Keyboard, Velvet Moss, Custom Creamy, YUNZII C75, Womier SK75 TMR), or load your own a **Mechvibes sound pack** (old and new `config.json` formats; `.ogg`, `.wav`, `.mp3`; the Ogg Vorbis decoder is built in).
- **Combo:** counts keys typed in a row; at 10, 25, 50, 100… the keyboard flashes, a "ding" plays and the cat cheers. Pick where the counter shows, or turn it off from the right-click menu.
- **Effects:** typing effects (stars, hearts, bubbles, confetti, snow, notes) with color, amount and size; keyboard light effects (afterglow, ripple, bounce, wave, breathing, rain) with their own color or rainbow; accessories (hats, scarves, glasses…) with colors and effects; keyboard tilt; mouse shape, color, light and cable; "Random outfit".
- **Play with the cat:** a ball of yarn to flick around (the cat chases it while you are not typing), a fish treat for every 500 keys you type (the cat eats, then naps), meows, an eye-break reminder after long stretches of work, and a live **WPM** counter with your best speed per day.
- **Meeting mode:** while your microphone is in use (Zoom, Meet, Teams…) the cat mutes key sounds, puts on headphones and keeps still. It only checks whether Windows reports the mic as in use; it never listens.
- **Gentle achievements:** 12 achievements that unlock as you type and play, no daily check-ins or streaks. Some unlock new accessories (conical hat, laurel wreath, fish charm, hero mask). Save a **weekly summary card** as a PNG.
- **Welcome screen:** on first launch, a 5-step setup with a large live preview: language, cat, keyboard, a Calm / Balanced / Lively style preset, then window options.
- **Window:** size 30–300% (Ctrl + scroll over the cat), opacity, click-through lock, pin to a display, always on top, start with Windows.
- **Customize everything:** your own combo counter text (e.g. "🔥 {n} in a row!"), each milestone praise ("Great!", "Awesome!"…), combo color and size, the eye-break reminder text, and what a **left-click on the cat** does (pet, feed, yarn, mute, open Settings or stats, nothing).
- **Your own right-click menu:** pick which buttons show and drag them into any order (right-click › "Customize this menu…"). By default: size, volume and reload; size and volume open their slider when clicked. The tray icon keeps show/hide, unlock and exit.
- **Pick the cat's voice:** three real meows, the old meow, or your own sound file (Settings › Sound). Meows play exactly as recorded.
- **3D preview:** drag the live preview to turn the keyboard and cat in 3D, with a gentle auto-turn.
- **Easy color picker:** a color square and hue bar, suggested colors, recent colors, and paint mixing: click white, black, red, yellow… to add a drop to the current color, with undo.
- **Start with Windows as Admin:** two switches on the Overview page: start with Windows, and start as Admin (a Task Scheduler task, so there is no prompt at every boot).
- **Back up settings:** export your setup to a file and import it on another PC (key counts and achievements stay out).
- **Error log:** unexpected errors are saved to `log.txt` on your PC (never sent anywhere), with a Copy button in Settings › General › Advanced for bug reports.
- **Release notes:** see what a new version brings before updating, and the whole history in Settings › General (also in [CHANGELOG.md](CHANGELOG.md)).
- **Notifications your way:** one switch for all of them, or turn off each kind (new version, daily goal, eye break, unlocks, holiday greetings, Admin-app warning, tips).
- **Settings window** in a Windows 11 style with an **Overview** page (big 3D preview, today's numbers, presets, 8 quick switches and startup switches), simple on/off cards on every page, a tidy mode where explanations hide behind ⓘ, and 8 more pages (Cat, Display, Keyboard & mouse, Sound, Effects, Play, Stats & achievements, General; **Display** gathers everything about how the cat shows: size, opacity, key names, combo, WPM, faces, click-through), each group shows just its main switch with the details folded under **"Customize ▾"** (search opens the right group for you), picking a keyboard option makes the cat type a short demo so you see the effect right away, **search (Ctrl+F)**, a live preview you can zoom, pan and rotate, **dark / light / follow Windows** theme, sliders with number boxes, and a right-click menu you arrange yourself.
- **Typing statistics:** keys typed per day, with a 7/30/90-day chart and a day-by-day table.
- **English / Vietnamese** interface.
- **Games:** "Run as Admin" option so the pet can hear keys in games that run as administrator (Windows blocks this otherwise). Use Borderless/Windowed mode so the pet stays visible.

![Expressions](docs/images/faces.png)

![Settings](docs/images/settings.png)

### Privacy

The app **never records, stores or sends the keys you type**. Key events are only used to animate the pet and to count how many keys you press per day. Everything stays on your PC, in a `MeoGoPhim-data` folder **next to `MeoGoPhim.exe`** (if that folder can't be written, `%APPDATA%\MeoGoPhim\` is used; a backup copy of the two text files is also kept there):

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
| `src/MeoGoPhim.cs` | Entry point, version number, Admin startup, Windows API calls |
| `src/CatForm*.cs` | The cat window, split by part: `CatForm.cs` (state, mood, key counting), `.Options` (settings it applies), `.Menu` (menu, tray, updates), `.Input` (keyboard/mouse hooks, daily goal), `.Render` (animation and drawing, CPU saving), `.Preview` (screenshots for testing) |
| `src/Settings.cs` | `settings.txt` and per-day history (`history.txt`) |
| `src/Gfx.cs` | Drawing helpers, menu colors, small animation states |
| `src/SettingsForm*.cs` | Settings window: `SettingsForm.cs` (layout, welcome screen), `.Helpers` (search, shared rows and cards), `.Pages` / `.Pages2` (each page) |
| `src/UiControls.cs`, `src/UiWidgets.cs`, `src/Popups.cs` | Hand-drawn controls (toggle, slider, chip…), 3D preview, side bar, chart, face and color pickers |
| `src/ErrorLog.cs` | Local error log (`log.txt`), never sent anywhere |
| `src/Notes.cs` | Release notes window (reads the embedded `CHANGELOG.md`) |
| `src/Play.cs` | Yarn, feeding, meows, eye breaks, WPM, meeting mode, achievements, weekly card |
| `src/Audio.cs` | Key sounds (built-in + your own Mechvibes packs) and cat sounds |
| `sounds/` | Built-in sound packs (embedded into the exe at build time). Pack authors: c☆rti (F65, X68, Knob, Creamy, C75), Morg (Velvet Moss), Laika/Raika (SK75 TMR). Cat meow (`sounds/cat/meow.wav`): "Cute Cat Meow" by Dragon Studio. `sounds/cat/meow2–4.mp3`: free meows from Pixabay |
| `src/UiMenuOrder.cs` | Drag-to-reorder list for the right-click menu buttons |
| `src/Vorbis.cs` | Built-in Ogg Vorbis decoder for `.ogg` sound packs (fallback when the Rust part can't load) |
| `src/RustCore.cs` | Loads `meogo_core.dll` (embedded in the exe) and calls into it |
| `core/` | Rust part (`meogo_core.dll`): decodes MP3, OGG, WAV, FLAC and M4A with `symphonia`. `build.ps1` builds it with `cargo` when Rust is installed |
| `src/Looks.cs` | Cat drawing, fur colors, accessories, holiday outfits, PNG characters |
| `src/Keyboard.cs` | Keyboard layouts, the 38 keyboard styles and 8 mouse shapes, keyboard/mouse drawing |
| `src/Update.cs`, `src/Install.cs` | Auto-update and installer |
| `setup/Setup.cs` | `MeoGoPhim-Setup.exe`: one-file installer window (the app exe is embedded inside) |
| `assets/app.ico` | App and installer icon (generated from the cat drawing) |
| `docs/TONG-QUAN.md` | Development notes (Vietnamese) |

### License and content

- Code: [MIT License](LICENSE), © 2026 nameisminh. Keep the copyright notice and credit the author when you reuse it.
- All artwork (pets, keyboards, mice) is drawn in code by this project. Keyboard and mouse styles are described by look and color only; they use no brand names or logos.
- If you load your own image (for example an anime character), you are responsible for having the right to use it. Images you load are only used on your PC and are not part of this project.

---

## Tiếng Việt

### Tải về

1. Vào **[Releases](../../releases/latest)**, tải file `MeoGoPhim-Setup-v….exe`.
2. Bấm đúp vào file rồi bấm **Cài đặt**. App cài cho riêng tài khoản của bạn (không cần quyền Admin), tạo lối tắt ở Start Menu và Desktop rồi mở mèo. Muốn gỡ thì vào Settings › Apps.

Muốn bản không cần cài (portable)? Tải `MeoGoPhim-v…-windows.zip`, giải nén ở đâu cũng được rồi chạy `MeoGoPhim.exe`.

Cần Windows 10 hoặc 11 (.NET Framework 4.x, có sẵn trong Windows).

> File exe chưa được ký số nên Windows SmartScreen có thể báo "Windows protected your PC". Bấm **More info → Run anyway**.
> Vì app nghe phím và chuột toàn hệ thống để tạo hoạt ảnh, một số phần mềm diệt virus có thể cảnh báo nhầm. Toàn bộ mã nguồn có trong repo này, bạn có thể tự đọc và tự build.

### Tính năng

- **Mèo:** chú mèo nhỏ dễ thương nằm trên bàn phím, **chạy tới đúng phím bạn bấm** để gõ, còn khi bạn dùng chuột thì quay lưng lại và **vươn đuôi dài ra cầm chuột**. 29 loại mèo: trắng, xám, cam, kem, mun mắt vàng, hồng, mướp, cam mướp, tam thể, tuxedo, Xiêm, bò sữa, xanh Nga, tai cụp, Ba Tư lông dài, lông xù nâu, báo Bengal, mướp bạc, đồi mồi, cam trắng, xám trắng, Anh lông ngắn, Ragdoll, sô-cô-la, Abyssinian, không lông (Sphynx), trắng mắt xanh, bạc hà, oải hương; mỗi loại có hoạ tiết, dáng tai, màu mắt riêng. Hoặc tự chọn màu lông và màu sọc. Hiệu ứng: bụi khi mèo chạy, lấp lánh khi gõ phím (tắt được). Hoặc dùng **ảnh PNG của bạn** thay cho mèo (ví dụ nhân vật anime), có thể kèm tư thế "đang gõ" và hai bàn tay nhỏ.
- **Bàn phím:** 9 bố cục (40%, 60%, 65%, 75%, 89 / TKL, 98, 108, 108 có màn hình đồng hồ và núm xoay, Mac) và 38 mẫu (có phím chuyển màu, sợi carbon, cẩm thạch), hoặc tự phối màu thân, phím, phím điểm nhấn, đèn khi bấm, chuột cùng đèn nền, chất liệu (trơn, gỗ, trong suốt, nhôm, carbon, cẩm thạch), phím chuyển màu và 8 kiểu chuột vẽ lại (cổ điển, công thái học, esports, tai mèo, tròn, bi xoay, mỏng du lịch, tổ ong).
- **Gõ phím:** tay bấm đúng phím bạn gõ (phím bên trái như ASDFG thì chân trái, bên phải như HJKL; thì chân phải, giống gõ 10 ngón), phím sáng lên, tên phím hiện trong một ô keycap nhỏ (0,3–10 giây), xếp hàng chạy ngang phía trên bàn phím hoặc bay lên. Hiện theo **từng chữ, cả từ** (gõ liền thì gộp thành `MEOW`) **hoặc cả câu**; nhãn từ chọn được chữ HOA / thường / như khi gõ, vị trí (trên phím vừa gõ, giữa bàn phím, trên đầu mèo), cỡ chữ và màu. Gõ tiếng Việt bằng Unikey, EVKey hiện đúng chữ có dấu.
- **Gõ nhanh vẫn mượt:** phần bắt phím chạy luồng riêng nên khung hình vẽ lâu không làm chậm phím của bạn; gõ dồn dập thì hiệu ứng tự bớt lại.
- **Chuột:** tay trái cầm chuột khi bạn di chuột và buông ra khi ngừng, mắt mèo sáng to ra khi con trỏ đang chạy; nút trái / giữa / phải sáng mỗi nút một màu.
- **23 biểu cảm:** mắt nhìn theo con trỏ; vuốt thì vui, vuốt lâu thì ngại, bấm dồn dập thì giận, gõ nhanh thì mắt sao và hát ♪, xoá liên tục hay Ctrl+Z thì toát mồ hôi, Ctrl+S thì tự hào, Ctrl+C / Ctrl+V thì nháy mắt, bị đánh thức hay bấm Esc thì giật mình, lắc chuột mạnh thì chóng mặt, để chuột trên đầu thì tò mò rồi mắt trái tim, không nghe được phím thì buồn, để lâu thì lim dim, ngáp rồi ngủ (khuya thì buồn ngủ sớm hơn). Gõ "haha", "hihi", "lol"… thì cười lớn, gõ "huhu" hay xoá liên tục thì khóc, combo dài thì ngầu rồi tập trung. **Tuỳ chỉnh được hết:** 29 sự kiện (bấm chuột, cuộn, phím tắt, gõ "haha", combo, bị nhấc, được cho ăn…) đều chọn được nét mặt khác, Ngẫu nhiên hoặc Không đổi mặt; hoặc tắt biểu cảm.
- **Riêng tư:** gõ vào ô mật khẩu (ở bất kỳ app nào, kể cả trình duyệt) thì mèo **vòng đuôi lên che mắt**, không hiện tên phím.
- **Tiếng gõ phím:** 7 gói tiếng có sẵn thu từ bàn phím thật (AULA F65, Attack Shark X68 HE, Knob Keyboard, Velvet Moss, Custom Creamy, YUNZII C75, Womier SK75 TMR), hoặc nạp **gói âm thanh Mechvibes** (config cũ lẫn mới; `.ogg`, `.wav`, `.mp3`; bộ giải mã Ogg Vorbis viết sẵn trong app).
- **Combo:** đếm số phím gõ liên tục; mốc 10, 25, 50, 100… thì bàn phím loé sáng, kêu "ting" và mèo phấn khích. Chọn được vị trí hiện combo, bật tắt nhanh trong menu chuột phải.
- **Hiệu ứng:** hiệu ứng khi gõ (sao, tim, bong bóng, pháo giấy, tuyết, nốt nhạc) chỉnh màu, số lượng, cỡ; đèn bàn phím (đèn lưu, gợn sóng, phím nảy, sóng màu, nhịp thở, mưa đèn) theo màu riêng hoặc cầu vồng; phụ kiện (mũ, khăn, kính…) đổi màu và có hiệu ứng; nghiêng bàn phím; tuỳ chỉnh chuột; "Random phối đồ".
- **Chơi với mèo:** cuộn len để hất qua hất lại (lúc bạn không gõ thì mèo chạy theo vờn), cứ 500 phím được một con cá để cho mèo ăn (ăn xong mèo ngủ một giấc), tiếng meo, nhắc nghỉ mắt khi làm liền lâu, và **WPM** (từ/phút) hiện trực tiếp kèm kỷ lục mỗi ngày.
- **Chế độ họp:** khi micro đang được dùng (Zoom, Meet, Teams…), mèo tắt tiếng gõ phím, đeo tai nghe và nằm yên. App chỉ xem Windows báo micro có đang bật không, không nghe micro.
- **Thành tựu nhẹ nhàng:** 12 thành tựu mở dần khi bạn gõ và chơi với mèo, không điểm danh, không chuỗi ngày. Vài thành tựu tặng phụ kiện mới (nón lá, vòng nguyệt quế, bùa cá, mặt nạ siêu mèo). Lưu **thẻ tổng kết tuần** thành ảnh PNG.
- **Màn hình chào mừng:** lần đầu mở app có 5 bước với khung xem mèo thật to: ngôn ngữ, chọn mèo, bàn phím, kiểu có sẵn Yên tĩnh / Vừa phải / Sôi động, rồi tuỳ chọn cửa sổ.
- **Nhấc mèo:** bấm giữ lên mèo rồi kéo để xách gáy mèo lên; mèo buông thõng bốn chân, đung đưa qua lại theo tay, thả ra là rơi xuống đúng chỗ đó trên bàn phím. Mèo nằm đó một lúc, nhưng thao tác của bạn luôn được ưu tiên: hễ gõ phím hay tiếp tục dùng chuột là mèo chạy lại ngay. Lướt chuột qua lại trên mèo vài lần thì mèo thoải mái, lim dim, thả tim.
- **Cửa sổ:** kích thước 30–300% (giữ Ctrl + lăn chuột trên mèo), độ đậm, khoá click xuyên qua, ghim theo màn hình, luôn trên cùng, khởi động cùng Windows.
- **Tuỳ chỉnh mọi thứ:** tự đặt chữ hiện combo (vd "🔥 {n} phím liền!"), từng câu khen ở mỗi mốc ("Tuyệt vời!", "Siêu đỉnh!"…), màu và cỡ chữ combo, câu nhắc nghỉ mắt, và việc mèo làm khi **bấm chuột trái** vào mèo (vuốt, cho ăn, cuộn len, tắt tiếng, mở Cài đặt hay thống kê, không làm gì).
- **Menu chuột phải theo ý bạn:** chọn nút nào hiện và kéo thả để xếp thứ tự (chuột phải › "Tuỳ chỉnh menu này…"). Mặc định: kích thước, âm lượng, tải lại; kích thước và âm lượng bấm vào mới hiện thanh kéo. Biểu tượng khay vẫn có hiện/ẩn, mở khoá và thoát.
- **Chọn tiếng mèo:** ba tiếng mèo thật, tiếng meo cũ, hoặc file âm thanh của bạn (Cài đặt › Âm thanh). Tiếng mèo phát đúng như file gốc.
- **Xem trước 3D:** kéo khung xem trước để xoay bàn phím và mèo theo góc nhìn 3D, có tự xoay nhẹ.
- **Chọn màu dễ:** ô sáng/đậm + dải sắc màu, màu gợi ý, màu vừa dùng, và **pha màu**: bấm trắng, đen, đỏ, vàng… để nhỏ thêm một giọt vào màu đang có, có hoàn tác.
- **Khởi động cùng Windows, có quyền Admin:** hai công tắc ngay trang Tổng quan: khởi động cùng Windows, và khởi động với quyền Admin (qua Task Scheduler, không hỏi lại mỗi lần mở máy).
- **Sao lưu cài đặt:** xuất cài đặt ra file và nhập lại trên máy khác (không kèm số phím, thành tựu).
- **Nhật ký lỗi:** lỗi bất ngờ được ghi vào `log.txt` trên máy (không gửi đi đâu), có nút Sao chép ở Cài đặt › Chung › Nâng cao để báo lỗi.
- **Ghi chú cập nhật:** xem bản mới có gì trước khi cập nhật, và toàn bộ lịch sử trong Cài đặt › Chung (xem thêm [CHANGELOG.md](CHANGELOG.md)).
- **Tuỳ chỉnh thông báo:** tắt hết bằng một công tắc, hoặc tắt từng loại (bản mới, đạt mục tiêu, nghỉ mắt, mở khoá phụ kiện, chúc dịp lễ, cảnh báo app Admin, mẹo).
- **Cửa sổ Cài đặt** kiểu Windows 11, có trang **Tổng quan** (mèo 3D to, số liệu hôm nay, kiểu có sẵn, 8 công tắc hay dùng và công tắc khởi động), các trang đều dùng thẻ bật/tắt đơn giản, chế độ gọn (giải thích ẩn trong ⓘ), cùng 8 trang (Mèo, Hiển thị, Bàn phím & chuột, Âm thanh, Hiệu ứng, Chơi với mèo, Thống kê & thành tựu, Chung; trang **Hiển thị** gộp mọi thứ về cách mèo hiện: kích thước, độ đậm, tên phím, combo, WPM, nét mặt, khoá chuột), mọi nhóm hiện đủ ngay, không phải mở thêm, bấm lựa chọn về bàn phím là mèo gõ thử cho thấy hiệu ứng ngay, **ô tìm kiếm (Ctrl+F)**, khung xem trước mèo trực tiếp (phóng to, kéo, xoay được; bật / tắt 3D được nhớ), giao diện **tối / sáng / theo Windows**, thanh trượt kèm ô nhập số; menu chuột phải tự sắp xếp.
- **Thống kê:** số phím gõ mỗi ngày, có biểu đồ 7/30/90 ngày và bảng chi tiết từng ngày.
- **Giao diện tiếng Việt / tiếng Anh.**
- **Chơi game:** tuỳ chọn "Chạy với quyền Admin" để nhân vật nghe được phím trong game chạy quyền Admin (nếu không Windows sẽ chặn). Để game ở chế độ Borderless/Windowed thì nhân vật mới hiện trên game.

### Quyền riêng tư

App **không ghi lại, không lưu và không gửi đi phím nào bạn gõ**. Phím bấm chỉ dùng để tạo hoạt ảnh và đếm số lần bấm mỗi ngày. Mọi dữ liệu nằm trên máy bạn, trong thư mục `MeoGoPhim-data` **ngay cạnh file `MeoGoPhim.exe`** (nếu thư mục đó không ghi được thì dùng `%APPDATA%\MeoGoPhim\`; ở đó cũng giữ một bản dự phòng của hai file chữ):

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
