# Ghi chú cập nhật · Changelog

Mèo Gõ Phím (Typing Cat). Mỗi phiên bản có phần tiếng Việt và tiếng Anh; app đọc file này để hiện mục "Có gì mới".
Each version has a Vietnamese and an English part; the app reads this file for its "What's new" window.

## v3.8.8 · 2026-12-11
### Tiếng Việt
- **Sửa vệt vẽ cũ khi cuộn Cài đặt:** trên một số máy (vd. Windows mới cài), cuộn trang Tổng quan để lại hình cũ: hàng "Kiểu có sẵn" in đè lên ô số liệu. Giờ cuộn xong trang được vẽ lại sạch, và chú thích (tooltip) đang hiện tự tắt thay vì treo lơ lửng chỗ cũ.
### English
- **Fixed stale drawing when scrolling Settings:** on some PCs (e.g. a fresh Windows install), scrolling the Overview page left old pixels behind: the "Presets" row drawn over the stat cards. The page is now fully redrawn after scrolling, and an open tooltip closes instead of hanging where it was.
## v3.8.7 · 2026-12-08
### Tiếng Việt
- **Sửa tay mèo cầm chuột bị gai:** từ bản v3.8.6, tay mèo trên chuột thỉnh thoảng bắn ra một cái gai dài chéo lên tai, lúc có lúc không. Giờ tay vẽ liền, gọn, không còn gai (đuôi vươn tới chuột cũng vậy).
- **Chơi game / xem phim toàn màn hình không còn xé hình ở chuột:** khi có app toàn màn hình phía trước, con chuột trên bàn và tay mèo đứng yên thay vì chạy theo con trỏ (game thường tắt đồng bộ màn hình nên vật nào nhúc nhích cũng bị xé ngang). Thoát ra là chạy theo con trỏ lại như thường.
### English
- **Fixed spikes on the paw holding the mouse:** since v3.8.6 the paw on the mouse sometimes shot a long spike up toward the ear. The paw is now drawn as one clean shape with no spikes (same for the tail reaching the mouse).
- **No more tearing at the mouse in fullscreen games / videos:** while a fullscreen app is in front, the desk mouse and the cat's paw stay still instead of following the pointer (games often turn off vsync, so anything that moves gets torn). Leave the fullscreen app and they follow the pointer again.
## v3.8.6 · 2026-12-08
### Tiếng Việt
- **Tay mèo cầm chuột ngắn gọn:** mèo úp chân lên đầu chuột (chỗ nút bấm) thay vì với xuống giữa thân chuột. Chuột bên phải giờ giống hệt bên trái: mèo nằm sát mép bàn phím, chuột được kéo về phía bàn phím (trước đây bị đẩy xa ra nên tay phải dài thượt).
- **Dây chuột đi lên trên:** dây ra từ đầu chuột như chuột thật cắm vào máy phía sau, ở mọi kiểu chuột.
- **Chuột mặc định nằm bên phải** khi cài mới. Máy đã chọn bên rồi thì giữ nguyên.
- **Chọn app nào được tính là đang họp:** Cài đặt › Âm thanh › "App được tính là đang họp". App cứ giữ micro suốt (trình duyệt có trang dùng micro, Discord treo kênh thoại…) làm mèo im mãi thì bỏ chọn app đó. Bên dưới ghi rõ app nào đang làm mèo im. App Store đã tắt mà còn dấu cũ không còn làm mèo im nhầm.
### English
- **Shorter paw on the mouse:** the cat rests its paw on the front of the mouse (the buttons) instead of reaching down to the middle. A mouse on the right now looks exactly like one on the left: the cat lies at the keyboard edge and the mouse is pulled toward the keyboard (it used to be pushed away, so the right arm looked very long).
- **Mouse cable goes up:** the cable leaves from the front of the mouse, like a real mouse plugged in behind, for every mouse style.
- **The mouse sits on the right by default** on a fresh install. If you already chose a side, it stays.
- **Choose which apps count as a meeting:** Settings › Sound › "Apps that count as a meeting". If an app holds the mic all the time (a browser tab with mic access, Discord idling in a voice channel…) and keeps the cat quiet, untick it. The line below says which app is keeping the cat quiet. A closed Store app with a leftover mic record no longer mutes the cat by mistake.
## v3.8.5 · 2026-12-06
### Tiếng Việt
- **Phiên bản ghi đủ số:** dòng phiên bản ở thanh bên Cài đặt giờ ghi đủ (v3.8.5 thay vì v3.8), giống hệt bản trên GitHub.
### English
- **Full version number:** the version line in the Settings sidebar now shows all of it (v3.8.5 instead of v3.8), the same as on GitHub.
## v3.8.4 · 2026-12-06
### Tiếng Việt
- **Sửa lỗi hiển thị:** ở Cài đặt › Chung › Phím tắt, hàng nút chọn tổ hợp phím đè lên chữ "Ẩn / hiện mèo" và che mất nút "Tắt". Giờ các nút nằm gọn bên dưới tiêu đề.
### English
- **Display fix:** in Settings › General › Shortcut, the row of key combo buttons covered the "Hide / show cat" label and hid the "Off" button. The buttons now sit below the title.
## v3.8.3 · 2026-12-06
### Tiếng Việt
- **Sửa không có tiếng gõ / tiếng mèo trên một số máy:** tiếng mèo có sẵn giờ nằm sẵn trong app dạng WAV, không cần bộ giải mã nào; tiếng mèo đọc lỗi thì kêu tạm "Meo cũ" và tự thử lại. Tiếng mèo sau lúc loa im lâu được đệm một chút lặng ở đầu để loa Bluetooth / HDMI vừa thức dậy không nuốt mất. Gói tiếng gõ không ghi ra được thư mục app thì dùng thư mục Temp. Mọi lỗi âm thanh được ghi vào log.txt.
- **Kiểm tra âm thanh:** Cài đặt › Âm thanh › "Không nghe thấy tiếng?" › Kiểm tra ngay: xem từng khâu (loa, gói tiếng gõ, tiếng mèo, chế độ họp, âm lượng), chỉ rõ chỗ làm mất tiếng, rồi gõ thử và kêu thử. Kết quả được chép sẵn để gửi cho tác giả.
- **Kéo mèo lên sát mép trên màn hình:** khoảng trống phía trên đầu mèo được ra ngoài màn hình, mèo nằm sát mép trên được; vị trí được nhớ.
- **Chuột bên trái hoặc bên phải:** Cài đặt › Chơi với mèo › "Con chuột nằm bên nào". Chọn bên phải thì mèo thò chân / vươn đuôi sang phải, bàn phím rộng tự lùi sang trái.
- **Bật / tắt con chuột:** Cài đặt › Chơi với mèo › "Hiện con chuột". Tắt thì bàn phím nằm giữa, mèo chỉ đưa mắt nhìn theo con trỏ.
- **4 hiệu ứng đèn LED mới:** Đổi màu, Đèn quét, Chữ thập (bấm phím sáng cả hàng và cột), Lửa.
### English
- **Fix for no key or cat sounds on some PCs:** the built-in cat sounds now ship inside the app as WAV, so no decoder is needed; if a cat sound can't be read, the old meow plays instead and it's retried later. A cat sound after a long silence starts with a short pause so Bluetooth / HDMI speakers that just woke up don't swallow it. If the key sound pack can't be written to the app folder, the Temp folder is used. Every sound error is written to log.txt.
- **Sound check:** Settings › Sound › "Can't hear anything?" › Check now: checks each step (speakers, key sound pack, cat sound, meeting mode, volume), points out what's making it silent, then plays a test. The result is copied so you can send it to the author.
- **Drag the cat up to the top edge of the screen:** the empty space above the cat's head may go off screen, so the cat can sit right at the top; the position is remembered.
- **Mouse on the left or right:** Settings › Play with the cat › "Mouse side". On the right, the cat reaches its paw or tail to the right and wide keyboards move left to make room.
- **Show / hide the mouse:** Settings › Play with the cat › "Show the mouse". Off: the keyboard is centered and the cat just follows the pointer with its eyes.
- **4 new LED effects:** Spectrum, Scanner, Cross (a key press lights its whole row and column), Fire.
## v3.8.2 · 2026-12-05
### Tiếng Việt
- **Sửa máy khác không có tiếng:** lúc mèo bật lên mà loa chưa sẵn sàng (tai nghe Bluetooth chưa kết nối…) hay loa bị rút giữa chừng, mèo không còn câm luôn: tự mở lại loa sau 2 giây, im quá 30 giây thì nhả loa để lần kêu sau ra đúng loa / tai nghe đang chọn. Vẫn không mở được loa thì mèo nói rõ lý do kèm mã lỗi.
- Bộ đọc âm thanh không còn cần máy cài sẵn "Visual C++ Redistributable".
- **Cài / cập nhật an toàn hơn:** bản mới được chép sẵn bên cạnh rồi mới tráo vào, nên tắt máy giữa chừng không còn làm mất file mèo (trước đây có lúc mở máy lên mèo không khởi động vì vậy).
- **Phím tắt ẩn/hiện mèo:** Ctrl+Alt+M (mặc định) ở bất kỳ đâu; đổi hoặc tắt ở Cài đặt › Chung › Phím tắt. Tác vụ khởi động cùng Windows trỏ nhầm chỗ thì mèo tự sửa lại.
- **Vẽ lại chuột:** kiểu Tròn (hai màu, miếng ốp nút hình viên thuốc), Tối giản (thay Bi xoay: liền khối, không khe, không con lăn) và Gaming cánh rộng (thay Chân mèo: mép nút chữ V, dải đèn, ốp ngón cái nhám, nút DPI).
- **Xem trước trong Cài đặt:** ảnh to hiện khi rê chuột vào hoặc ấn giữ một ô, thả chuột ra là tắt ngay.
### English
- **Fix for no sound on some PCs:** if the speakers weren't ready when the cat started (a Bluetooth headset not connected yet…) or were unplugged, the cat no longer stays silent: it reopens the speakers after 2 seconds, and after 30 quiet seconds it lets go so the next sound plays on the speaker or headset chosen now. If the speakers still can't be opened, the cat says why, with the error code.
- The audio decoder no longer needs the "Visual C++ Redistributable" installed.
- **Safer install and update:** the new version is copied next to the old one first and then swapped in, so shutting down midway no longer loses the cat's file (which sometimes kept the cat from starting with Windows).
- **Hide/show hotkey:** Ctrl+Alt+M (default) from anywhere; change or turn it off in Settings › General › Hotkey. A Start-with-Windows task pointing to the wrong place is fixed by the cat itself.
- **Redrawn mice:** Round (two-tone, pill-shaped button cap), Minimal (replaces Trackball: one seamless piece, no wheel) and Winged gaming (replaces Cat paw: V-shaped button edge, light strip, textured thumb rest, DPI buttons).
- **Previews in Settings:** the big preview shows while you hover or hold a tile, and closes as soon as you release the mouse.
## v3.8.1 · 2026-12-05
### Tiếng Việt
- **Áo Juventus và áo MU:** thêm hai áo bóng đá (tổng 41 bộ trang phục), có huy hiệu ở ngực và số áo.
- **Số áo tuỳ chỉnh:** Cài đặt › Mèo › "Số áo bóng đá" (0–99), dùng cho áo bóng đá, Juventus và MU. Số tự vừa chỗ trên áo và không bị lật ngược khi mèo quay.
- **Logo trên áo:** Cài đặt › Mèo › "Logo trên áo" › "Chọn ảnh logo…" để in ảnh logo bạn chọn (nên là PNG nền trong suốt) lên ngực áo đang mặc; mỗi áo nhớ logo riêng. Ảnh chỉ nằm trên máy bạn và đi theo khi xuất cài đặt `.zip`.
- **Chỗ đặt fps & CPU:** Cài đặt › Chung › "Chỗ đặt fps & CPU": góc mèo, trên bàn phím, hoặc tự kéo. Bấm giữ đồng hồ trên cửa sổ mèo rồi kéo để dời đi đâu cũng được.
- **Sửa lỗi:** cuộn trang Tổng quan trong Cài đặt mà con trỏ lướt qua khung mèo 3D thì trang tự giật ngược và để lại vệt vẽ cũ (hàng "Kiểu có sẵn" đè lên ô số liệu).
### English
- **Juventus and Man United shirts:** two new football kits (41 outfits in all), with a chest badge and a shirt number.
- **Custom shirt number:** Settings › Cat › "Football shirt number" (0–99), used by the football, Juventus and Man United shirts. The number fits the space on the shirt and is never mirrored when the cat turns.
- **Logo on the shirt:** Settings › Cat › "Logo on the shirt" › "Choose logo image…" prints the image you pick (a transparent PNG works best) on the chest of the shirt being worn; each shirt keeps its own logo. The image stays on your PC and travels with a `.zip` settings export.
- **fps & CPU position:** Settings › General › "fps & CPU position": the cat's corner, above the keyboard, or custom. Press and drag the meter on the cat window to put it anywhere.
- **Fix:** scrolling the Overview page in Settings while the cursor passed over the 3D cat made the page jump back and left stale drawing behind (the "Presets" row over the stat cards).
## v3.8.0 · 2026-12-05
### Tiếng Việt
- **Trang phục cho mèo:** phụ kiện có thêm ô thứ tư "Trang phục" với **39 bộ đồ**: áo thun, hoodie, áo len, váy chấm bi, quần yếm, siêu mèo có áo choàng, áo gấm Tết, váy công chúa, áo len Giáng sinh, đồ thuỷ thủ, đồ chú ong có cánh, thiên thần có cánh lông vũ, giáp hiệp sĩ, đồ bí ngô, đồ kỳ lân bờm cầu vồng, váy dâu tây, áo bóng đá, áo hoàng tử, đồ ninja, cướp biển, đầu bếp, bác sĩ, gấu trúc, tiên cá, vest, váy hoa anh đào… Áo vẽ trên thân, hợp mọi dáng mèo và mọi tư thế, không che mặt.
- Đổi được màu áo (Cài đặt › Mèo › Phụ kiện, hoặc bấm vào áo trong chế độ tô màu). Có xem thử khi rê chuột, yêu thích, nằm trong "Random phối đồ", lưu và xuất / nhập cùng cài đặt.
- **Chuỗi ngày dùng app:** đếm tổng số ngày bạn dùng app (cộng dồn, không bao giờ mất) và chuỗi ngày liên tục, xem ở Thống kê › Thành tựu. Có sẵn **5 lần bảo vệ chuỗi**: lỡ vài ngày thì tự dùng để giữ chuỗi; mỗi thành tựu mới hồi lại 1 lần. Hết lượt mà vẫn lỡ thì chuỗi đếm lại, chuỗi cao nhất vẫn giữ. Người đã cài từ trước được tính lại số ngày từ lịch sử gõ phím.
- **8 thành tựu mới** theo số ngày dùng (2, 3, 5, 7, 8, 10 ngày) và chuỗi (3, 7 ngày). Mốc ngày mở khoá 6 bộ đồ quà: áo bomber, yukata, đồ khủng long, áo choàng pháp sư, đồ phi hành gia, áo dài.
### English
- **Outfits for the cat:** accessories get a fourth slot, "Outfit", with **39 outfits**: T-shirt, hoodie, sweater, polka-dot dress, overalls, super cat with cape, Lunar New Year brocade, princess gown, Christmas sweater, sailor suit, bee costume with wings, angel with feathered wings, knight armor, pumpkin costume, unicorn onesie with rainbow mane, strawberry dress, football jersey, prince jacket, ninja, pirate, chef, doctor, panda, mermaid, tuxedo, cherry blossom dress and more. Outfits sit on the body, fit every cat shape and pose, and never cover the face.
- Outfit color can be changed (Settings › Cat › Accessories, or click the outfit in paint mode). Hover preview, favorites, included in "Random outfit", saved and exported / imported with your settings.
- **Days-used streak:** counts the total days you used the app (adds up, never lost) and your current streak, shown in Stats › Achievements. You start with **5 streak protections**: miss a few days and they are used automatically; each new achievement restores one. Run out and the streak restarts, but your best streak is kept. Existing users get their past days counted from their typing history.
- **8 new achievements** for days used (2, 3, 5, 7, 8, 10) and streaks (3, 7). Day milestones unlock 6 gift outfits: bomber jacket, yukata, dino suit, wizard robe, astronaut suit and áo dài.
## v3.7.0 · 2026-12-04
### Tiếng Việt
- **Xuất cài đặt mang theo cả file:** Cài đặt › Chung › "Xuất cài đặt" giờ lưu thành một gói `.zip` gồm thiết lập cùng ảnh trên bàn phím, phông bạn nạp thêm, ảnh nhân vật, tiếng mèo riêng và gói tiếng gõ đang dùng. Sang máy khác bấm "Nhập từ file…" là có đủ, không còn mất ảnh hay phông.
- Vẫn xuất được kiểu cũ (chỉ file chữ `.txt`), và file `.txt` xuất từ bản trước vẫn nhập được như thường.
### English
- **Settings export carries your files:** Settings › General › "Export settings" now saves one `.zip` with your settings plus the keyboard picture, fonts you loaded, character images, your own meow sound and the key sound pack in use. On another PC, "Import from file…" brings everything back, with no missing pictures or fonts.
- The old text-only export (`.txt`) is still available, and `.txt` files from earlier versions still import as before.
## v3.6.0 · 2026-12-04
### Tiếng Việt
- **Mượt hơn, chọn được fps:** Cài đặt › Chung › Độ mượt có 30 / 60 / 90 / 120 / 144 / 165 / 240 hoặc theo màn hình. Mèo, bàn phím và các khung xem trước chạy đúng số khung đã chọn (trước đây "60" thật ra chỉ ~38). Lúc rảnh tự hạ còn 15 khung/giây cho nhẹ máy.
- **Đồng hồ fps & CPU:** bật ở Cài đặt › Chung để xem số khung, nhịp và CPU ở góc mèo.
- **Giao diện "Trang web":** nền đen, viền mảnh, nhấn xanh lá như trang web của tác giả (Cài đặt › Chung › Giao diện, hoặc menu chuột phải).
- **Phông có sẵn:** Be Vietnam Pro cho chữ, Bricolage Grotesque cho tiêu đề / combo, JetBrains Mono cho tên phím. Vẫn chọn được phông khác như trước.
- **Tô màu từng phím:** bấm một phím để tô riêng phím đó, bấm rồi kéo để tô liền nhiều phím, Ctrl + bấm tô cả hàng, Shift + bấm tô cả nhóm. Có nút tô theo nhóm (chữ cái, số, phím F, phím khác), chuyển màu ngang bàn phím, "Bỏ màu từng phím", và nút "Hiện mèo" để tắt mèo đang nằm đè lên phím.
- **Ô tìm kiếm không còn khựng** khi gõ nhanh, bảng chọn mở nhanh hơn.
- **Mở exe lần nữa** khi mèo đang chạy: mèo hiện ra và Cài đặt bật lên, thay vì không có gì xảy ra.
- **Đèn bàn phím:** hàng Hiệu ứng đứng trước hàng Màu; ô chọn màu riêng chỉ hiện khi chọn "Màu riêng".
- **Sửa lỗi:** mở / đóng Cài đặt nhiều lần không còn làm tăng bộ nhớ; chế độ họp không nhầm app khác trùng tên; gỡ cài đặt thoát ngay sau khi bấm OK.
### English
- **Smoother, pick your fps:** Settings › General › Smoothness offers 30 / 60 / 90 / 120 / 144 / 165 / 240 or match display. The cat, keyboard and previews now really run at that rate (the old "60" was about 38). When idle it drops to 15 frames per second to save power.
- **fps & CPU meter:** turn it on in Settings › General to see frames, clock rate and CPU in the cat's corner.
- **"Website" theme:** black background, thin borders and a green accent, like the author's website (Settings › General › Theme, or the right-click menu).
- **Built-in fonts:** Be Vietnam Pro for text, Bricolage Grotesque for titles / combo, JetBrains Mono for key names. You can still pick any other font.
- **Paint single keys:** click a key to paint just that key, click and drag to paint several, Ctrl + click for a whole row, Shift + click for the whole group. Buttons paint a set of keys (letters, numbers, F keys, others) or a gradient across the keyboard; "Clear single-key colors"; and a "Show cat" button hides the cat when it lies on top of keys.
- **Search no longer stutters** when typing fast; pickers open faster.
- **Opening the exe again** while the cat runs now shows the cat and brings up Settings instead of doing nothing.
- **Keyboard lights:** the Effect row comes before Color; the own-color box only shows when "Own color" is picked.
- **Fixes:** opening and closing Settings many times no longer grows memory; meeting mode no longer mistakes another app with the same name; uninstall exits right after the final OK.
## v3.5.0 · 2026-12-04
### Tiếng Việt
- **Bảng chọn mới, chia trang:** bấm vào thanh lựa chọn (loại mèo, phụ kiện, bàn phím, phông chữ…) là hiện một cửa sổ "Chọn" giữa Cài đặt. Lựa chọn chia thành **trang 1, 2, 3…**, bấm số trang (hoặc ‹ ›, lăn chuột) để sang trang, không phải cuộn hay kéo. Bấm một mục là áp dụng ngay, bảng vẫn mở; bấm **Xong**, × hoặc Esc mới quay về Cài đặt.
- **Yêu thích:** rê chuột lên một mục rồi bấm ☆ ở góc (hoặc chuột phải) để đánh dấu ★. Mục yêu thích luôn đứng đầu trang 1; nút **★ Yêu thích** cạnh ô Tìm chỉ hiện mục yêu thích. Danh sách lưu trong thiết lập, đi theo khi xuất / nhập cài đặt.
- **Xem thử khi rê chuột:** rê lên một ô (giống mèo, phụ kiện, bàn phím, chuột) là mèo đổi tạm để xem, kèm ảnh to cạnh ô; không lưu nếu không bấm.
- **Nhiều lựa chọn hơn:** 53 giống mèo (thêm 24 giống trên thế giới), 52 mẫu bàn phím (thêm 14), 11 kiểu chuột (thêm chân mèo, góc cạnh, hạt đậu).
- **Chi tiết mèo:** màu tai, màu mắt, kiểu mắt (hạt nút, to long lanh, hạnh nhân, tròn có tròng), dáng mèo (mũm mĩm, thon gọn, chibi đầu to, mèo con), kiểu tai (nhọn, cụp, nhỏ tròn, to, chóp lông).
- **Phụ kiện mới:** tai thỏ, mũ cao bồi, mũ chong chóng, mũ dâu tây, dây chuyền tim, vòng kẹo, và kính mới: mắt mèo, phi công, gọng vuông, ngôi sao, pixel. Vòng nguyệt quế được vẽ lại.
- **Tô màu từng chỗ:** "Mở bảng tô màu…" bắt đầu từ skin đang dùng, tô từng phần của mèo và bàn phím, có xem trước, hoàn tác, xuất / nhập.
- **Ảnh trên bàn phím:** phủ ảnh của bạn lên mặt phím (hoặc cả thân bàn phím), chỉnh phóng to, vị trí và độ đậm.
- **Phông chữ:** đổi phông cho cả app, hoặc riêng tên phím, chữ combo và bong bóng chữ; nạp được file phông .ttf / .otf của bạn.
- **Mục tiêu gõ tuỳ chỉnh:** tự đặt số phím mỗi ngày.
- **WPM tuỳ chỉnh:** luôn hiện, vị trí, kiểu chữ, cỡ, màu; thêm nút WPM trong menu chuột phải. Tiếng mèo có thanh âm lượng riêng.
### English
- **New paged picker:** clicking a choice bar (cat breed, accessories, keyboard, font…) opens a "Choose" window over Settings. Options are split into **pages 1, 2, 3…**: click a page number (or ‹ ›, or the mouse wheel) to switch, no scrolling or dragging. Clicking an item applies it right away and the window stays open; **Done**, × or Esc goes back to Settings.
- **Favorites:** hover an item and click the ☆ in its corner (or right-click) to mark it ★. Favorites always come first on page 1; the **★ Favorites** button next to Search shows only favorites. They are saved in your settings and travel with settings export / import.
- **Hover preview:** hovering a tile (breed, accessory, keyboard, mouse) shows it on the cat for a moment, with a big preview next to the tile; nothing is saved unless you click.
- **More choices:** 53 cat breeds (24 new from around the world), 52 keyboard styles (14 new), 11 mouse styles (new: cat paw, angular, bean).
- **Cat details:** ear color, eye color, eye style (button, big & sparkly, almond, round iris), body shape (chubby, slim, chibi, kitten), ear style (pointy, folded, small round, big, tufted).
- **New accessories:** bunny ears, cowboy hat, propeller cap, strawberry hat, heart locket, candy necklace, and new glasses: cat-eye, aviators, square frames, star, pixel shades. The laurel wreath is redrawn.
- **Paint mode:** "Open paint…" starts from your current skin; paint each part of the cat and keyboard, with preview, undo, export / import.
- **Picture on the keyboard:** put your own image on the keycaps (or the whole keyboard), with zoom, position and opacity.
- **Fonts:** change the font for the whole app, or just key names, combo text and the speech bubble; load your own .ttf / .otf files.
- **Custom typing goal:** set your own number of keys per day.
- **Custom WPM:** always show, position, style, size, color; a WPM button in the right-click menu. The cat's meow has its own volume slider.
## v3.4.0 · 2026-12-04
### Tiếng Việt
- **Gộp chữ thành từ:** tên phím giờ hiện được theo **Từng chữ**, **Cả từ** (gõ liền các chữ thì gộp thành một nhãn, vd `MEOW`) hoặc **Cả câu** (giữ dấu cách và dấu câu, hiện vài từ gần nhất). Backspace xoá chữ cuối; gõ dấu tiếng Việt bằng Unikey / EVKey vẫn ra đúng chữ (`TÁ`, `TƯ`…). Ô mật khẩu vẫn không hiện gì.
- **Tuỳ chỉnh nhãn từ:** chữ HOA / thường / như khi gõ; vị trí trên phím vừa gõ, giữa bàn phím hoặc trên đầu mèo; cỡ chữ 80–150%; màu nhãn trắng như phím hoặc màu riêng. Ở Cài đặt › Hiển thị › Tên phím.
- **Trang "Hiển thị" mới:** gộp mọi thứ về cách mèo hiện (kích thước, độ đậm, mèo trên màn hình, tên phím, combo, tốc độ gõ, biểu cảm, khoá chuột, ghim) vào một trang.
- **Cài đặt hiện hết, không còn "Tuỳ chỉnh ▾":** mọi nhóm mở sẵn; giải thích dài nằm trong ⓘ cho gọn (bật "Hiện giải thích" để thấy đủ).
- **Nhớ nút 3D:** tắt góc nhìn 3D (hoặc tự xoay) ở khung xem trước trong Cài đặt thì lần sau mở vẫn tắt.
- Bấm dòng "v3.4 · bởi nameisminh" trong Cài đặt là mở mã nguồn trên GitHub.
### English
- **Letters merge into words:** key names can now show as **Letters**, **Word** (letters typed in a row merge into one label, e.g. `MEOW`) or **Sentence** (keeps spaces and punctuation, showing the last few words). Backspace removes the last letter; Vietnamese typed with Unikey / EVKey comes out right. Nothing is shown in password boxes.
- **Customize the word label:** UPPERCASE / lowercase / as typed; above the last key, keyboard center or above the cat; size 80–150%; white keycap or your own color. In Settings › Display › Key names.
- **New "Display" page:** everything about how the cat shows (size, opacity, on-screen cat, key names, combo, typing speed, expressions, click-through, pin) on one page.
- **Settings show everything, no more "Customize ▾":** every group is open; long explanations sit behind ⓘ (turn on "Show explanations" to see them all).
- **3D button is remembered:** turn off the 3D view (or auto-turn) in the Settings preview and it stays off next time.
- Clicking "v3.4 · by nameisminh" in Settings opens the source on GitHub.
## v3.3.0 · 2026-12-03
### Tiếng Việt
- **Tiếng mèo mới, chọn được:** Cài đặt › Âm thanh có 3 tiếng mèo thật mới ("Meo 1" đến "Meo 3", mặc định "Meo 1"), "Meo cũ" hoặc "File của bạn" (chọn file .wav, .mp3, .ogg, .m4a, .flac). Bấm chọn là mèo kêu thử một tiếng. Bỏ tiếng mèo tổng hợp.
- **Tiếng mèo phát nguyên bản:** không còn đổi cao độ hay tốc độ mỗi lần kêu. Chỉ theo thanh âm lượng: 100% là to đúng bằng file gốc.
- **Tự chọn và xếp thứ tự nút trong menu chuột phải:** chuột phải vào mèo › "Tuỳ chỉnh menu này…" (hoặc Cài đặt › Chung › Menu chuột phải). Thêm, bỏ và kéo thả (hoặc bấm ↑ ↓) để đổi thứ tự các nút: kích thước, âm lượng, tải lại, số phím hôm nay, âm thanh, mèo kêu meo, tên phím, combo, chơi với mèo, thống kê, ảnh nhân vật, luôn nằm trên cùng, khoá mèo, ẩn mèo, giao diện sáng / tối, ngôn ngữ, khởi động cùng Windows, thoát.
- **Menu gọn hơn:** kích thước và âm lượng giờ là một dòng "Kích thước: 100%" / "Âm lượng: 70%", bấm vào mới hiện thanh kéo.
- **Đọc file âm thanh bằng Rust:** gói tiếng gõ và tiếng mèo (MP3, OGG, WAV, FLAC, M4A) giờ được đọc bằng một phần viết bằng Rust, nhanh hơn và không còn cần Media Foundation của Windows. Máy nào phần này lỗi thì app tự dùng cách cũ.
- Các tiếng "Meo 1" đến "Meo 3" lấy từ Pixabay (miễn phí).
### English
- **New, selectable cat sounds:** Settings › Sound now has 3 new real meows ("Meow 1" to "Meow 3", "Meow 1" by default), "Old meow" or "Your file" (pick a .wav, .mp3, .ogg, .m4a or .flac). Picking one plays it once. The synthesized meow is gone.
- **Cat sounds play as recorded:** no more pitch or speed changes on each meow. Only the volume slider applies: 100% is exactly as loud as the file.
- **Pick and order the right-click menu:** right-click the cat › "Customize this menu…" (or Settings › General › Right-click menu). Add, remove and drag (or use ↑ ↓) to reorder: size, volume, reload, keys typed today, sound, cat meows, key names, combo, play with the cat, statistics, character image, always on top, lock cat, hide cat, light / dark theme, language, start with Windows, exit.
- **Tidier menu:** size and volume are now one line each ("Size: 100%" / "Volume: 70%") that opens its slider when clicked.
- **Audio files read by Rust:** key sound packs and cat sounds (MP3, OGG, WAV, FLAC, M4A) are now read by a part written in Rust: faster, and no longer needs Windows Media Foundation. If it fails on some PC, the app falls back to the old way.
- "Meow 1" to "Meow 3" are from Pixabay (free).
## v3.2.2 · 2026-12-03
### Tiếng Việt
- **Sửa lỗi bật mãi không có tiếng gõ phím:** cài mới là có sẵn tiếng gõ (AULA F65). Bật "Âm thanh" khi chưa chọn kiểu tiếng thì mèo tự chọn F65. Chỗ chọn "Kiểu tiếng" trong Cài đặt › Âm thanh luôn hiện, không còn bị gập.
- **Chế độ họp không còn làm mèo im mãi:** chỉ tính là đang họp khi một app họp hoặc gọi (Zoom, Teams, Meet trên trình duyệt, Zalo, Discord…) đang dùng micro. Phần mềm tai nghe, lọc tiếng hay app đã tắt không còn làm mèo im. Mèo ghi rõ app nào, ví dụ "Đang họp (Zoom)". Bật âm thanh lúc đang họp thì mèo nói vì sao vẫn im.
- Đường dẫn dự án đổi sang github.com/nameisminh/CATtypingkeyboardtracking (link cũ vẫn dùng được).
### English
- **Fixed key sounds that wouldn't turn on:** new installs now come with a key sound (AULA F65). Turning "Sound" on with no sound picked chooses F65 for you. The "Sound" picker in Settings › Sound is always shown, no longer folded away.
- **Meeting mode no longer silences the cat forever:** it only counts as a meeting when a meeting or call app (Zoom, Teams, Meet in a browser, Zalo, Discord…) is using the mic. Headset or noise-filter software and apps that have closed no longer mute the cat. The cat names the app, e.g. "In a meeting (Zoom)", and if you turn sound on during a meeting it says why it stays quiet.
- The project now lives at github.com/nameisminh/CATtypingkeyboardtracking (old links still work).
## v3.2.1 · 2026-12-03
### Tiếng Việt
- **Có trình cài đặt:** tải `MeoGoPhim-Setup-v3.2.1.exe`, bấm đúp rồi bấm "Cài đặt" là xong: không cần giải nén, không cần quyền Admin, có lối tắt ở Start Menu và Desktop, gỡ trong Settings › Apps như app bình thường. Máy đã có bản cũ thì trình cài cập nhật và giữ nguyên thiết lập, thống kê.
- **Icon mèo:** file app và trình cài có icon chú mèo thay cho icon mặc định của Windows.
- Gỡ app thì xoá luôn lối tắt ngoài Desktop.
### English
- **Installer:** download `MeoGoPhim-Setup-v3.2.1.exe`, double-click it and press "Install": no unzipping, no Admin rights, Start Menu and desktop shortcuts, and you remove it in Settings › Apps like any app. If an older version is installed it is updated and your settings and stats are kept.
- **Cat icon:** the app and the installer now have a cat icon instead of the default Windows one.
- Uninstalling also removes the desktop shortcut.
## v3.2.0 · 2026-12-03
### Tiếng Việt
- **Gõ nhanh không còn đơ máy:** mèo nhận phím và chuột ở một luồng riêng, tiếng gõ phát ở luồng âm thanh riêng. Gõ dồn hay bấm liên tục khi chơi game không còn làm cả máy khựng lại.
- **Không giành bàn phím nữa:** mèo mở lên (khởi động cùng Windows, tải lại, sau khi cập nhật) thì chữ bạn đang gõ vẫn vào đúng ô, không rơi vào cửa sổ mèo.
- **Hết lỗi Ctrl bị "kẹt":** sau Ctrl+Alt+Del, khoá máy hay hộp hỏi quyền Admin, lăn chuột qua mèo không còn tự phóng to, WPM vẫn đếm đúng.
- **Ô mật khẩu:** gõ vào ô mật khẩu ở app nào mèo cũng vòng đuôi che mắt, không hiện tên phím.
- **Hoạt ảnh mới:** tên phím xếp hàng chạy ngang phía trên bàn phím; mắt mèo sáng to ra khi bạn rê chuột; phím bên trái do chân trái bấm, bên phải do chân phải.
- **Cài đặt gọn hơn:** mỗi nhóm chỉ hiện công tắc chính, phần chi tiết gập sau "Tuỳ chỉnh ▾"; tìm kiếm tự mở đúng nhóm; mục ít dùng gộp vào "Nâng cao". Bấm một lựa chọn về bàn phím thì mèo gõ thử cho xem.
- **Nhẹ máy hơn** khi mèo ngủ, bị cửa sổ khác che kín hoặc khi khoá máy. Có nhật ký lỗi (log.txt) trong thư mục dữ liệu.
### English
- **Fast typing no longer stalls your PC:** the cat reads keys and mouse on its own thread and plays key sounds on an audio thread, so fast bursts and key mashing in games stay smooth.
- **No more stolen focus:** when the cat starts (with Windows, after a reload or an update) what you type still goes to the box you're typing in.
- **No more "stuck" Ctrl:** after Ctrl+Alt+Del, locking the PC or an Admin prompt, scrolling over the cat no longer zooms it and WPM keeps counting.
- **Password fields:** typing into a password box in any app makes the cat cover its eyes with its tail, with no key names shown.
- **New animations:** key names run in a row above the keyboard; the cat's eyes widen when you move the mouse; left-side keys are pressed by the left paw, right-side keys by the right.
- **Tidier Settings:** each group shows its main switch, details fold under "Customize ▾"; search opens the right group; rarely used items moved to "Advanced". Picking a keyboard option makes the cat type a few keys so you can see it.
- **Lighter** while the cat sleeps, is fully covered or the PC is locked. Errors are written to log.txt in the data folder.
## v3.1.1 · 2026-12-03
### Tiếng Việt
- **Nhẹ máy hơn nhiều:** bàn phím được vẽ sẵn một lần thay vì vẽ lại cả trăm phím mỗi khung hình, ảnh mèo đưa lên màn hình không còn tạo ảnh mới mỗi lần. CPU giảm khoảng 3 lần, RAM còn khoảng một nửa.
- **Dọn bộ nhớ:** đóng Cài đặt xong mèo trả lại RAM không dùng cho Windows; lúc rảnh chỉ vẽ 15 khung/giây.
- **3 bố cục bàn phím mới:** 40% (4 hàng, có 4 phím mũi tên), 75% (84 phím) và 89 / TKL (bỏ bàn số).
- **Tiếng mèo kêu thật:** mèo kêu bằng tiếng meo thu từ mèo thật thay cho tiếng tổng hợp, mỗi lần cao thấp hơi khác; tiếng kêu ngắn khi bị nhấc lên hay chọc thì cao và nhanh hơn như mèo con.
- **Tuỳ chỉnh thông báo:** tắt hết bằng một công tắc hoặc tắt từng loại (bản mới, đạt mục tiêu, nghỉ mắt, mở khoá phụ kiện, chúc dịp lễ, cảnh báo app Admin, mẹo), có nút xem thử.
- **Ghi chú cập nhật:** có bản mới thì xem được bản đó có gì trước khi cập nhật; cập nhật xong mèo cho xem có gì mới; xem lại toàn bộ lịch sử trong Cài đặt › Chung.
### English
- **Much lighter:** the keyboard is drawn once and reused instead of redrawing every key each frame, and frames go to the screen without making a new image each time. About 3× less CPU and roughly half the RAM.
- **Memory cleanup:** after you close Settings the cat gives unused RAM back to Windows; when idle it draws 15 frames per second.
- **3 new keyboard layouts:** 40% (4 rows with 4 arrow keys), 75% (84 keys) and 89 / TKL (no number pad).
- **Real cat meow:** the cat now meows with a recording of a real cat instead of a synthesized sound, with a slightly different pitch each time; the short call when you pick it up or poke it is higher and quicker, like a kitten.
- **Notification settings:** turn them all off with one switch or turn off each kind (new version, daily goal, eye break, accessory unlocked, holiday greetings, Admin-app warning, tips), with a test button.
- **Release notes:** see what a new version brings before updating, see what's new right after an update, and read the whole history in Settings › General.

## v3.1.0 · 2026-12-03
### Tiếng Việt
- **29 loại mèo:** thêm báo Bengal, mướp bạc, đồi mồi, cam trắng, xám trắng, Anh lông ngắn, Ragdoll, sô-cô-la, Abyssinian, không lông (Sphynx), trắng mắt xanh, bạc hà, oải hương.
- **38 mẫu bàn phím:** phím chuyển màu, chất liệu sợi carbon và cẩm thạch, nhiều phối màu mới.
- **8 kiểu chuột vẽ lại:** cổ điển, công thái học, esports, tai mèo, tròn, bi xoay, mỏng du lịch, tổ ong.
- **Biểu cảm tuỳ chỉnh:** 29 sự kiện đều chọn được nét mặt, Ngẫu nhiên hoặc Không đổi mặt; có công tắc tắt biểu cảm.
- **Bảng chọn màu mới:** ô màu + dải sắc màu, màu gợi ý, màu vừa dùng, pha màu theo giọt, hoàn tác.
- **Khởi động cùng Windows / với quyền Admin:** hai công tắc ngay trang Tổng quan.
- **Cài đặt dạng thẻ bật/tắt** đơn giản như trang Tổng quan.
- **Dữ liệu nằm cạnh app** trong thư mục MeoGoPhim-data (tự chép dữ liệu cũ, vẫn giữ bản dự phòng trong %APPDATA%).
- **Xuất / nhập cài đặt** ra file (không kèm số phím, thành tựu).
- Bỏ tiếng rừ rừ.
### English
- **29 cat breeds:** new Bengal, silver tabby, tortoiseshell, orange & white, grey & white, British Shorthair, Ragdoll, Havana brown, Abyssinian, Sphynx, white with blue eyes, mint and lavender.
- **38 keyboard styles:** gradient keycaps, carbon fiber and marble materials, lots of new color sets.
- **8 redrawn mouse shapes:** classic, ergonomic, esports, cat ears, round, trackball, slim travel, honeycomb.
- **Custom expressions:** pick the face for each of 29 events, or Random / No change; a switch turns expressions off.
- **New color picker:** color square and hue bar, suggested and recent colors, paint mixing by drops, undo.
- **Start with Windows / as Admin:** two switches right on the Overview page.
- **Simple on/off cards** on every settings page, like Overview.
- **Data next to the app** in a MeoGoPhim-data folder (old data copied over, with a backup kept in %APPDATA%).
- **Export / import settings** to a file (key counts and achievements stay out).
- The purr sound is gone.

## v3.0.0 · gộp trong v3.1.0 / included in v3.1.0
### Tiếng Việt
- **Trang Tổng quan mới:** mèo 3D to, số liệu hôm nay, kiểu có sẵn và 8 công tắc hay dùng.
- **Xem trước 3D:** kéo khung xem trước để xoay bàn phím và mèo, có tự xoay nhẹ.
- **Chế độ gọn:** lời giải thích ẩn sau dấu ⓘ, Cài đặt có 9 trang.
- **Tự viết chữ combo và lời khen**, chọn màu, cỡ chữ; tự viết câu nhắc nghỉ mắt.
- **Chọn việc khi bấm chuột trái** vào mèo.
- **Menu gọn hơn:** chuột phải vào mèo chỉ còn Cài đặt, kích thước, âm lượng, tải lại (thanh kéo ngắn lại); menu dưới khay riêng để hiện/ẩn, khoá, thoát.
### English
- **New Overview page:** a big 3D cat, today's numbers, presets and 8 quick switches.
- **3D preview:** drag the preview to turn the keyboard and cat, with a gentle auto-turn.
- **Tidy mode:** explanations hide behind ⓘ; Settings has 9 pages.
- **Write your own combo text and praise**, pick their color and size; write your own eye-break message.
- **Choose what a left click** on the cat does.
- **Simpler menus:** right-clicking the cat shows only Settings, size, volume and reload (with shorter sliders); the tray menu has show/hide, lock and quit.

## v2.5.0 · gộp trong v3.1.0 / included in v3.1.0
### Tiếng Việt
- **Chơi với mèo:** cuộn len để mèo vờn, cho mèo ăn (mỗi 500 phím được 1 con cá), mèo kêu meo.
- **Nhắc nghỉ mắt** sau một khoảng thời gian làm việc liền.
- **Tốc độ gõ (WPM)** và kỷ lục mỗi ngày.
- **Chế độ họp:** micro đang được dùng thì mèo im lặng.
- **12 thành tựu**, 4 phụ kiện thưởng mở khoá khi đạt; thẻ tổng kết tuần lưu ra ảnh PNG.
- **Cài đặt chia lại** thành 8 trang có thanh "trên trang này"; màn hình chào mừng làm lại.
### English
- **Play with the cat:** a yarn ball to chase, feeding (1 fish per 500 keys), and meows.
- **Eye-break reminder** after a stretch of work.
- **Typing speed (WPM)** with a daily best.
- **Meeting mode:** the cat stays quiet while your microphone is in use.
- **12 achievements**, 4 reward accessories that unlock when you earn them; a weekly summary card saved as PNG.
- **Settings reorganized** into 8 pages with an "on this page" bar; the welcome screen was redone.

## v2.4.1 · gộp trong v3.1.0 / included in v3.1.0
### Tiếng Việt
- **Mèo thò chân lên chuột** khi bạn dùng chuột.
- **Nhấc mèo lên:** kéo để xách gáy, đung đưa rồi thả xuống.
- **Vuốt ve:** rê chuột qua lại trên mèo để mèo thư giãn.
- Sửa lỗi hình khi đổi kiểu chuột.
### English
- **The cat puts its paw on the mouse** while you use it.
- **Pick the cat up:** drag it by the scruff, swing it, drop it.
- **Petting:** stroke the cat with the cursor to relax it.
- Fixed a drawing glitch when changing the mouse shape.

## v2.4.0 · 2026-12-02
### Tiếng Việt
- **Tự cập nhật:** app tự báo khi có bản mới, bấm một lần là cập nhật (có kiểm tra SHA-256).
- **Cài vào máy:** có lối tắt Start Menu, gỡ được trong Settings › Apps.
- **Mục tiêu số phím mỗi ngày**, mèo ăn mừng khi đạt.
- **Xuất thống kê ra CSV** (Excel / Google Sheets).
- **Tiết kiệm pin** khi laptop chạy pin.
- **Mèo diện đồ dịp lễ:** Tết, Giáng sinh, Năm mới, Valentine, Halloween.
- Sửa rò rỉ biểu tượng khay.
### English
- **Auto-update:** the app tells you when a new version is out and updates in one click (SHA-256 verified).
- **Install:** Start Menu shortcut, uninstall from Settings › Apps.
- **Daily key goal**, and the cat celebrates when you reach it.
- **Export stats to CSV** (Excel / Google Sheets).
- **Battery saver** when the laptop is on battery.
- **Holiday outfits:** Lunar New Year, Christmas, New Year, Valentine's, Halloween.
- Fixed a tray icon leak.

## v2.3.0 · 2026-12-02
### Tiếng Việt
- **Tiếng gõ phím thật:** thay toàn bộ bằng 7 gói thu từ bàn phím thật (AULA F65, Attack Shark X68 HE, Knob Keyboard, Velvet Moss, Custom Creamy, YUNZII C75, Womier SK75 TMR), có sẵn trong app.
- Vẫn nạp được gói Mechvibes của bạn.
### English
- **Real key sounds:** all sounds replaced by 7 packs recorded from real keyboards (AULA F65, Attack Shark X68 HE, Knob Keyboard, Velvet Moss, Custom Creamy, YUNZII C75, Womier SK75 TMR), built into the app.
- Your own Mechvibes packs still work.

## v2.2.0 · 2026-12-02
### Tiếng Việt
- **Tiếng gõ phím** có cả tiếng nhấn và nhả; nạp được gói âm thanh Mechvibes (.ogg, .wav, .mp3).
- **Combo:** đếm số phím gõ liên tục, tới mốc thì bàn phím loé sáng, kêu "ting" và mèo phấn khích.
- **22 biểu cảm:** thêm cười lớn, khóc, ngại, ngầu, ngáp, tập trung; nhập mật khẩu thì mèo lấy đuôi che mắt.
- **Trang Hiệu ứng:** hiệu ứng khi gõ (sao, tim, bong bóng, pháo giấy, tuyết, nốt nhạc), đèn bàn phím (gợn sóng, phím nảy, sóng màu, nhịp thở, mưa đèn).
- **Tuỳ chỉnh thêm:** nghiêng bàn phím, đổi kiểu / màu / đèn / dây chuột, nút Random phối đồ.
- **Màn hình chào mừng** 5 bước lúc mới mở app.
- **Cài đặt kiểu Windows 11:** ô tìm kiếm (Ctrl+F), khung xem trước phóng to / kéo / xoay được.
### English
- **Key sounds** with both press and release; load Mechvibes sound packs (.ogg, .wav, .mp3).
- **Combo:** counts keys typed in a row; at milestones the keyboard flashes, a "ding" plays and the cat cheers.
- **22 expressions:** new laugh, cry, shy, cool, yawn and focus faces; on password fields the cat covers its eyes with its tail.
- **Effects page:** typing effects (stars, hearts, bubbles, confetti, snow, notes) and keyboard lights (ripple, bounce, wave, breathing, rain).
- **More customization:** keyboard tilt, mouse shape / color / light / cable, a Random outfit button.
- **5-step welcome screen** on first launch.
- **Windows 11-style Settings:** search (Ctrl+F), a preview you can zoom, pan and rotate.

## v2.1.0 · 2026-12-02
### Tiếng Việt
- **Mèo mới:** chú mèo nhỏ nằm trên bàn phím, chạy tới đúng phím bạn bấm, dùng chuột thì vươn đuôi ra.
- **6 mẫu màu** (trắng, xám, cam, kem, đen, hồng) hoặc tự chọn màu lông, màu sọc.
- **Hiệu ứng:** bụi khi mèo chạy, lấp lánh khi gõ phím.
- **16 biểu cảm theo tình huống:** gõ nhanh thì mắt sao, Ctrl+Z thì toát mồ hôi, Ctrl+S thì tự hào, lắc chuột mạnh thì chóng mặt, để chuột trên đầu thì mắt trái tim…
- Hết khựng chuột và bàn phím khi tải lại hoặc thoát app.
### English
- **New cat:** a small cat lying on the keyboard that runs to each key you press and stretches its tail to the mouse.
- **6 color presets** (white, grey, orange, cream, black, pink) or your own fur and stripe colors.
- **Effects:** dust when the cat runs, sparkles on each key press.
- **16 expressions:** star eyes when typing fast, sweat on Ctrl+Z, proud on Ctrl+S, dizzy when you shake the mouse, heart eyes when the cursor rests on its head…
- No more mouse/keyboard stutter when reloading or closing the app.

## v2.0.0 · 2026-12-02
### Tiếng Việt
- **Mèo vẽ lại** với 7 mẫu màu hoặc tự chọn màu lông, yếm, mắt, tai, hoạ tiết; vẫn dùng được ảnh PNG của bạn.
- **6 bố cục bàn phím** (60%, 65%, 98, 108, 108 có màn hình và núm xoay, Mac) và 22 mẫu.
- **Tên phím hiện trong ô keycap nhỏ**; gõ tiếng Việt bằng Unikey, EVKey hiện đúng chữ có dấu.
- **Tay trái cầm chuột** khi bạn di chuột; nút trái / giữa / phải sáng mỗi nút một màu.
- **Mèo ngủ** khi bạn không dùng máy, khoá màn hình hay máy ngủ; nháy đúp để nằm / dậy.
- **Cửa sổ:** kích thước 30–300%, độ đậm, khoá click xuyên qua, ghim theo màn hình.
- **Cài đặt** có xem trước mèo trực tiếp, giao diện tối / sáng / theo Windows.
### English
- **Redrawn cat** with 7 color presets or your own fur, chest, eye, ear and pattern colors; your own PNG still works.
- **6 keyboard layouts** (60%, 65%, 98, 108, 108 with screen and knob, Mac) and 22 styles.
- **Key names pop up in a little keycap**; Vietnamese typing with Unikey / EVKey shows the real accented letter.
- **The left paw holds the mouse** while you move it; left / middle / right clicks light up in their own colors.
- **The cat sleeps** when you're away, lock the screen or the PC sleeps; double-click to lie down / get up.
- **Window:** size 30–300%, opacity, click-through lock, pin to a display.
- **Settings** with a live cat preview and a dark / light / follow-Windows theme.

## v1.5.0 · 2026-11-30
### Tiếng Việt
- **Bản đầu tiên phát hành:** thú cưng nhỏ trên desktop Windows gõ phím theo bạn.
- **6 nhân vật** (mèo, cún, thỏ, gấu, gấu trúc, cáo) hoặc nhân vật từ ảnh PNG của bạn.
- **20 mẫu bàn phím + chuột**, tự chọn màu bằng mã hex hoặc bảng màu.
- **Cửa sổ Cài đặt**, giao diện Anh / Việt.
- **Thống kê số phím** từng ngày kèm biểu đồ.
- **Chế độ Admin** để nhận phím trong game chạy quyền Admin.
- **Riêng tư:** không ghi lại, không lưu, không gửi phím nào; chỉ đếm tổng số lần bấm mỗi ngày.
### English
- **First public release:** a tiny Windows desktop pet that types along with you.
- **6 characters** (cat, puppy, bunny, bear, panda, fox) or your own PNG character.
- **20 keyboard + mouse styles**, custom colors by hex code or color picker.
- **Settings window**, English / Vietnamese interface.
- **Daily key statistics** with charts.
- **Admin mode** to catch keys in games running as administrator.
- **Privacy:** keys are never recorded, stored or sent; only a daily count is kept.
