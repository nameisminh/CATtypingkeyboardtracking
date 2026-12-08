// Cửa sổ mèo: các tuỳ chọn (bố cục, độ đậm, giao diện, màn hình, hiệu ứng), API cho Cài đặt, ghi chú cập nhật, thông báo.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Security;
using System.Security.Principal;
using System.Text;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace MeoGoPhim
{
    partial class CatForm
    {
        // ---------- Bố cục bàn phím ----------
        public void SetLayout(string id)
        {
            if (!KeyLayout.Valid(id)) return;
            cfg.Layout = id;
            layout = new KeyLayout(id);
            SetupPaws();
            LookChanged();
            foreach (var k in keys) k.Glow = 0.6f;
            Demo();
        }

        // ---------- Cửa sổ: độ đậm, khoá click xuyên, âm thanh ----------
        public void SetOpacity(float o)
        {
            cfg.Opacity = Gfx.Clamp(o, 0.2f, 1f);
            cfg.Save();
            Render();
            NotifySettings();
        }

        public void SetClickThrough(bool on)
        {
            cfg.ClickThrough = on;
            cfg.Save();
            ApplyClickThrough();
            if (on)
                Balloon("tips", 5000, L.T("Đã khoá nhân vật", "Character locked"),
                    L.T("Chuột giờ bấm xuyên qua nhân vật. Để mở khoá: chuột phải biểu tượng dưới khay → bỏ chọn \"Khoá\".",
                        "Clicks now pass through the character. To unlock: right-click the tray icon → untick \"Lock\"."), ToolTipIcon.Info);
            NotifySettings();
        }

        void ApplyClickThrough()
        {
            if (!IsHandleCreated) return;
            int ex = Native.GetWindowLong(Handle, -20 /*GWL_EXSTYLE*/);
            ex = Locked ? ex | 0x20 /*WS_EX_TRANSPARENT*/ : ex & ~0x20;
            Native.SetWindowLong(Handle, -20, ex);
        }

        // Khoá thật sự: người dùng tự khoá, hoặc đang có app toàn màn hình phía trước
        bool fsLock;
        bool Locked { get { return cfg.ClickThrough || fsLock; } }

        public void SetAutoLock(bool on)
        {
            cfg.AutoLock = on;
            cfg.Save();
            CheckFullscreen();
            NotifySettings();
        }

        // Cửa sổ đang dùng phủ kín màn hình có mèo (game, phim, trình chiếu) → tự khoá để không bấm nhầm vào mèo
        // fsApp: có app toàn màn hình phía trước (dù bật tự khoá hay không) → con chuột trên bàn đứng yên, xem Step
        bool fsApp;
        void CheckFullscreen()
        {
            fsApp = Visible && ForegroundFullscreen();
            bool fs = cfg.AutoLock && fsApp;
            if (fs == fsLock) return;
            fsLock = fs;
            ApplyClickThrough();
        }

        bool ForegroundFullscreen()
        {
            IntPtr fg = Native.GetForegroundWindow();
            if (fg == IntPtr.Zero || fg == Handle) return false;
            if (settingsForm != null && !settingsForm.IsDisposed && settingsForm.IsHandleCreated && fg == settingsForm.Handle) return false;
            var cls = new StringBuilder(64);
            Native.GetClassName(fg, cls, cls.Capacity);
            string c = cls.ToString();
            if (c == "Progman" || c == "WorkerW" || c == "Shell_TrayWnd" || c == "Shell_SecondaryTrayWnd") return false; // màn hình nền, thanh tác vụ
            Native.RECT r;
            if (!Native.GetWindowRect(fg, out r)) return false;
            Rectangle mon = Screen.FromHandle(fg).Bounds;
            if (r.Left > mon.Left || r.Top > mon.Top || r.Right < mon.Right || r.Bottom < mon.Bottom) return false;
            return Screen.FromHandle(Handle).Bounds == mon; // chỉ khi mèo nằm trên đúng màn hình đó
        }

        // ---------- Chủ đề giao diện: tối / sáng / theo Windows ----------
        bool appliedLight, appliedWeb;
        public string UiTheme { get { return cfg.UiTheme; } }
        public bool LightTheme { get { return cfg.UiTheme == "light" || (cfg.UiTheme == "auto" && WindowsUsesLight()); } }

        static bool WindowsUsesLight()
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    object v = k == null ? null : k.GetValue("AppsUseLightTheme");
                    return v is int && (int)v != 0;
                }
            }
            catch { return false; }
        }

        public void SetUiTheme(string theme)
        {
            if (theme != "dark" && theme != "light" && theme != "auto" && theme != "web") return;
            cfg.UiTheme = theme;
            cfg.Save();
            ApplyTheme(true);
        }

        // ---------- Phông chữ ----------
        // place: ui (cả app: Cài đặt + menu), key (tên phím), combo (combo, lời khen, WPM), bubble (bong bóng chữ trên đầu mèo)
        public static readonly string[] FontPlaces = { "ui", "key", "combo", "bubble" };
        public string FontOf(string place)
        {
            switch (place) { case "ui": return cfg.FontUi; case "key": return cfg.FontKey; case "combo": return cfg.FontCombo; default: return cfg.FontBubble; }
        }
        public void SetFont(string place, string spec)
        {
            spec = spec ?? "";
            switch (place)
            {
                case "ui": cfg.FontUi = spec; break;
                case "key": cfg.FontKey = spec; break;
                case "combo": cfg.FontCombo = spec; break;
                case "bubble": cfg.FontBubble = spec; break;
                default: return;
            }
            cfg.Save();
            ApplyFonts();
            if (place == "ui")
            {
                ApplyMenuFont();
                if (settingsForm != null && !settingsForm.IsDisposed) settingsForm.ApplyUiFont();
            }
            else if (place == "bubble") { nameT = 2.5f; }   // hiện tên mèo một lúc cho thấy phông mới
            if (place == "key" || place == "combo") Demo();
            Render();
            NotifySettings();
        }

        static void SwapFont(ref Font f, Font nf) { var o = f; f = nf; if (o != null && o != nf) o.Dispose(); }

        // Dựng lại phông trên mèo theo thiết lập; chỗ nào để trống thì theo phông app, app để trống thì phông có sẵn
        // (tên phím: JetBrains Mono, bong bóng: Be Vietnam Pro, combo / WPM: Bricolage Grotesque)
        void ApplyFonts()
        {
            UI.Override = AppFonts.Family(cfg.FontUi);
            FontFamily key = AppFonts.Family(cfg.FontKey) ?? UI.Override ?? AppFonts.Mono, bub = AppFonts.Family(cfg.FontBubble) ?? UI.Override ?? AppFonts.Text,
                cmb = AppFonts.Family(cfg.FontCombo) ?? UI.Override ?? AppFonts.Title;
            SwapFont(ref labelFont, AppFonts.Make(key, 10f, FontStyle.Bold, GraphicsUnit.Pixel) ?? new Font("Segoe UI", 10f, FontStyle.Bold, GraphicsUnit.Pixel));
            SwapFont(ref bubbleFont, AppFonts.Make(bub, 10f, FontStyle.Bold, GraphicsUnit.Pixel) ?? new Font("Segoe UI", 10f, FontStyle.Bold, GraphicsUnit.Pixel));
            SwapFont(ref wpmFont, AppFonts.Make(cmb, 10f, FontStyle.Bold, GraphicsUnit.Pixel) ?? new Font("Segoe UI", 10f, FontStyle.Bold, GraphicsUnit.Pixel));
            comboFamily = cmb;
            if (comboPath != null) { comboPath.Dispose(); comboPath = null; }
            if (msgPath != null) { msgPath.Dispose(); msgPath = null; }
        }

        Font MenuFont(FontStyle st) { return AppFonts.Std(9.5f, st); }
        void ApplyMenuFont()
        {
            if (menu == null) return;
            menu.Font = MenuFont(FontStyle.Regular);
            if (trayMenu != null) trayMenu.Font = menu.Font;
            if (miSettings != null) miSettings.Font = MenuFont(FontStyle.Bold);
            if (miUpdate != null) miUpdate.Font = MenuFont(FontStyle.Bold);
            if (sizeSlider != null) sizeSlider.Font = menu.Font;
            if (volSlider != null) volSlider.Font = menu.Font;
            if (sizeLabel != null) sizeLabel.Font = menu.Font;
            if (volLabel != null) volLabel.Font = menu.Font;
        }

        // Đổi màu menu chuột phải + cửa sổ Cài đặt theo chủ đề hiện tại
        void ApplyTheme(bool force)
        {
            bool light = LightTheme, web = cfg.UiTheme == "web";   // "web": màu giống trang web (đen thuần, nhấn xanh lá)
            if (!force && light == appliedLight && web == appliedWeb) return;
            appliedLight = light; appliedWeb = web;
            UI.Apply(light, web);
            ApplyMenuTheme();
            if (settingsForm != null && !settingsForm.IsDisposed) settingsForm.ApplyTheme();
            NotifySettings();
        }

        // Windows đổi chế độ màu: nếu đang "theo Windows" thì đổi theo
        void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
        {
            if (cfg.UiTheme != "auto" || IsDisposed) return;
            BeginInvoke((Action)delegate { ApplyTheme(false); });
        }

        // Bật âm thanh mà chưa chọn kiểu tiếng gõ nào thì chọn luôn gói mặc định, kẻo bật lên vẫn im
        public void SetSound(bool on) { cfg.Sound = on; if (on && cfg.KeySnd == "") cfg.KeySnd = KeySound.DefaultId; cfg.Save(); ApplySound(); NotifySettings(); SayMeetingQuiet(); }

        // Đổi âm lượng; preview = gõ thử một tiếng (khi thả thanh trượt)
        public void SetVolume(int v, bool preview)
        {
            cfg.Volume = Math.Max(0, Math.Min(100, v));
            KeySound.Volume = cfg.Volume;
            if (!preview) return;
            cfg.Save();
            KeySound.Demo();
            NotifySettings();
        }

        // Âm lượng tiếng mèo (riêng với tiếng gõ); preview = kêu thử một tiếng (khi thả thanh trượt)
        public void SetMeowVolume(int v, bool preview)
        {
            cfg.MeowVol = Math.Max(0, Math.Min(100, v));
            KeySound.MeowVolume = cfg.MeowVol;
            if (!preview) return;
            cfg.Save();
            lastMeow = -10; Meow(0);
            NotifySettings();
        }

        // Tiếng gõ: bật theo công tắc Âm thanh + kiểu đã chọn
        void ApplySound()
        {
            KeySound.Volume = cfg.Volume;
            KeySound.MeowVolume = cfg.MeowVol;
            if (KeySound.Use(cfg.Sound ? cfg.KeySnd : "", cfg.KeyPack) != null && cfg.KeySnd == "pack")
                KeySound.Use(KeySound.DefaultId, "");   // gói của bạn bị xoá/hỏng: dùng tạm gói có sẵn
            if (KeySound.UseMeow(cfg.MeowSnd, cfg.MeowFile) != null)
                KeySound.UseMeow(KeySound.DefaultMeow, ""); // file tiếng mèo của bạn bị xoá/hỏng: dùng tạm tiếng có sẵn
        }
        // Chọn tiếng mèo rồi kêu thử một tiếng
        public void SetMeowSound(string id)
        {
            if (KeySound.UseMeow(id, cfg.MeowFile) != null) return;
            cfg.MeowSnd = id; cfg.Meow = true;
            cfg.Save(); NotifySettings();
            lastMeow = -10; Meow(0);
        }
        // Dùng một file âm thanh của bạn làm tiếng mèo. Trả về lời báo lỗi, null nếu được.
        public string SetMeowFile(string path)
        {
            string err = KeySound.UseMeow("file", path);
            if (err != null) return err;
            cfg.MeowFile = path; cfg.MeowSnd = "file"; cfg.Meow = true;
            cfg.Save(); NotifySettings();
            lastMeow = -10; Meow(0);
            return null;
        }
        public void SetKeySound(string id)
        {
            if (KeySound.Use(id, cfg.KeyPack) != null) { ApplySound(); return; }
            cfg.KeySnd = id; if (id != "") cfg.Sound = true;
            cfg.Save(); ApplySound(); NotifySettings();
            KeySound.Demo(); SayMeetingQuiet();
        }
        // Nạp gói âm thanh (thư mục Mechvibes hoặc một file âm thanh). Trả về lời báo lỗi, null nếu được.
        public string SetKeyPack(string path)
        {
            string err = KeySound.LoadPackSafe(path);
            if (err != null) { ApplySound(); return err; }
            cfg.KeyPack = path; cfg.KeySnd = "pack"; cfg.Sound = true;
            cfg.Save(); ApplySound(); NotifySettings();
            KeySound.Demo();
            return null;
        }
        public void SetCombo(bool sound, bool on) { if (sound) cfg.ComboSnd = on; else cfg.Combo = on; cfg.Save(); if (!sound && !on) combo = 0; NotifySettings(); Render(); }

        // Vị trí chữ combo. Đổi xong thì hiện thử một combo để thấy ngay chỗ mới.
        // Tác giả + nơi để mã nguồn (hiện trong Cài đặt › Hệ thống › Giới thiệu)
        public const string Author = "nameisminh";
        public const string RepoUrl = "https://github.com/nameisminh/CATtypingkeyboardtracking";

        // Mèo làm gì khi bạn dùng chuột
        public static readonly string[] MouseStyleIds = { "paw", "tail", "off" };
        public static string MouseStyleName(string id)
        {
            switch (id)
            {
                case "tail": return L.T("Vươn đuôi", "Tail");
                case "off": return L.T("Không làm gì", "Nothing");
                default: return L.T("Thò chân", "Paw");
            }
        }
        // Hiện / tắt con chuột cạnh bàn phím
        public void SetMouseOn(bool on)
        {
            cfg.MouseOn = on; cfg.Save();
            Desk.MouseHidden = !on;
            layout = new KeyLayout(cfg.Layout);
            SetupPaws();
            LookChanged();
            NotifySettings(); Render();
        }
        // Chuột bên trái / bên phải bàn phím
        public void SetMouseRight(bool right)
        {
            cfg.MouseRight = right; cfg.Save();
            Desk.MouseRight = right;
            layout = new KeyLayout(cfg.Layout);
            SetupPaws();
            LookChanged();
            mouseT = t + 1.6; // cho xem mèo thò chân sang phía mới
            NotifySettings(); Render();
        }
        public void SetMouseStyle(string id)
        {
            cfg.MouseStyle = Array.IndexOf(MouseStyleIds, id) >= 0 ? id : "paw"; cfg.Save();
            mouseT = t + 1.6; // cho xem thử ngay (~2,5 giây)
            NotifySettings(); Render();
        }

        public static readonly string[] ComboPosIds = { "kb", "mid", "kbl", "cat", "tr" };
        public static string ComboPosName(string id)
        {
            switch (id)
            {
                case "mid": return L.T("Giữa bàn phím", "Above keyboard, centered");
                case "kbl": return L.T("Trên bàn phím · trái", "Above keyboard, left");
                case "cat": return L.T("Trên đầu mèo", "Above the cat");
                case "tr": return L.T("Góc trên cửa sổ", "Window top corner");
                default: return L.T("Trên bàn phím · phải", "Above keyboard, right");
            }
        }
        public void SetComboPos(string id)
        {
            cfg.ComboPos = Array.IndexOf(ComboPosIds, id) >= 0 ? id : "kb"; cfg.Save();
            if (cfg.Combo) { combo = Math.Max(combo, 25); comboT = 1.3f; comboPop = 1f; comboMsg = L.T("Combo ở đây!", "Combo goes here!"); comboMsgT = 1.6f; }
            NotifySettings(); Render();
        }

        // ---------- Ghim theo màn hình ----------
        // Lưu màn hình đang chứa nhân vật và vị trí tương đối trong vùng làm việc của màn hình đó
        void SavePos()
        {
            cfg.X = Left; cfg.Y = Top;
            var sc = Screen.FromPoint(new Point(Left + Width / 2, Top + Height / 2));
            var wa = sc.WorkingArea;
            cfg.ScreenDev = sc.DeviceName;
            cfg.RelX = Gfx.Clamp((Left - wa.X) / (float)Math.Max(1, wa.Width - Width), 0, 1);
            cfg.RelY = Gfx.Clamp((Top - wa.Y) / (float)Math.Max(1, wa.Height - Height), 0, 1);
            // kéo sát mép trên: phần khoảng trống trên đầu mèo thò ra ngoài, lưu theo tỉ lệ chiều cao cửa sổ (đổi cỡ mèo vẫn đúng)
            cfg.UpFrac = Top < wa.Y ? (wa.Y - Top) / (float)Math.Max(1, Height) : 0;
            cfg.Save();
        }

        public string[] ScreenNames()
        {
            var all = Screen.AllScreens;
            var names = new string[all.Length];
            for (int i = 0; i < all.Length; i++)
                names[i] = L.T("Màn hình ", "Display ") + (i + 1) + (all[i].Primary ? L.T(" (chính)", " (main)") : "");
            return names;
        }

        public int ScreenIndex()
        {
            var all = Screen.AllScreens;
            var cur = Screen.FromPoint(new Point(Left + Width / 2, Top + Height / 2));
            for (int i = 0; i < all.Length; i++) if (all[i].DeviceName == cur.DeviceName) return i;
            return -1;
        }

        // Chuyển nhân vật sang màn hình khác, giữ vị trí tương đối
        public void MoveToScreen(int i)
        {
            var all = Screen.AllScreens;
            if (i < 0 || i >= all.Length) return;
            float rx = cfg.RelX >= 0 ? cfg.RelX : 1f, ry = cfg.RelY >= 0 ? cfg.RelY : 1f;
            var wa = all[i].WorkingArea;
            Location = new Point(wa.X + (int)(rx * (wa.Width - Width)), wa.Y + (int)(ry * (wa.Height - Height)) - UpPx());
            SavePos();
            Render();
            NotifySettings();
        }

        public void SetPetName(string name)
        {
            name = (name ?? "").Replace("\r", "").Replace("\n", " ").Trim();
            if (name.Length > 24) name = name.Substring(0, 24);
            if (name == cfg.PetName) return;
            cfg.PetName = name;
            cfg.Save();
            UpdateTrayText();
        }

        void UpdateTrayText()
        {
            if (tray == null) return;
            string s = L.T("Mèo gõ phím", "Typing Cat");
            if (cfg.PetName.Length > 0) s = cfg.PetName + " · " + s;
            tray.Text = s.Length > 63 ? s.Substring(0, 63) : s;
        }

        // Chép ảnh người dùng chọn vào thư mục dữ liệu (để dùng được cả khi ảnh gốc bị xoá/di chuyển)
        public bool SetPng(int slot, string source)
        {
            try
            {
                if (source == null)
                {
                    if (slot == 0) cfg.Png1 = ""; else cfg.Png2 = "";
                }
                else
                {
                    using (var test = CharArt.LoadImage(source)) if (test == null) return false;
                    string dir = Path.Combine(Settings.Dir, "characters");
                    Directory.CreateDirectory(dir);
                    string dest = Path.Combine(dir, (slot == 0 ? "main-" : "typing-") + DateTime.Now.ToString("yyyyMMddHHmmss") + Path.GetExtension(source).ToLowerInvariant());
                    File.Copy(source, dest, true);
                    string oldPath = slot == 0 ? cfg.Png1 : cfg.Png2;
                    if (slot == 0) cfg.Png1 = dest; else cfg.Png2 = dest;
                    if (oldPath.Length > 0 && oldPath.StartsWith(dir, StringComparison.OrdinalIgnoreCase)) try { File.Delete(oldPath); } catch { }
                }
                LoadPngs();
                LookChanged();
                return true;
            }
            catch { return false; }
        }

        public void SetPngHands(bool on) { cfg.PngHands = on; cfg.Save(); NotifySettings(); }
        public void SetPngScale(float s) { cfg.PngScale = s; cfg.Save(); squash = 1f; NotifySettings(); }
        public void SetHandColor(Color c) { cfg.HandCol = Hex(c); cfg.Save(); NotifySettings(); }

        public void SetKbStyle(string id)
        {
            cfg.KbStyleId = id;
            ClearKbPaint();
            LookChanged();
            foreach (var k in keys) k.Glow = 0.6f;
            Demo();
        }

        static string Hex(Color c) { return c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2"); }

        // Đổi một màu tùy chỉnh của bàn phím; tự chuyển sang mẫu "Tùy chỉnh"
        public void SetCustomColor(string key, Color c)
        {
            string h = Hex(c);
            switch (key)
            {
                case "k_body": cfg.KBody = h; break;
                case "k_cap": cfg.KCap = h; break;
                case "k_accent": cfg.KAccent = h; break;
                case "k_press": cfg.KPress = h; break;
                case "k_mouse": cfg.KMouse = h; break;
                default: return;
            }
            ClearPaintPart(key == "k_body" ? "kb.body" : key == "k_cap" ? "kb.keys" : key == "k_accent" ? "kb.accent" : key == "k_press" ? "kb.press" : "kb.mouse");
            cfg.KbStyleId = "custom";
            LookChanged();
            Demo();
        }

        public void SetCustomInt(string key, int v)
        {
            switch (key)
            {
                case "k_glow": cfg.KGlow = v; cfg.KbStyleId = "custom"; break;
                case "k_texture": cfg.KTexture = v; cfg.KbStyleId = "custom"; break;
                case "k_mouseshape": cfg.KMouseShape = v; cfg.KbStyleId = "custom"; break;
                case "k_fade": cfg.KFade = v != 0; cfg.KbStyleId = "custom"; break;
                default: return;
            }
            LookChanged();
            if (key != "k_mouseshape") Demo();
        }

        // ---------- Hiệu ứng gõ, đèn bàn phím, chuột, góc nghiêng ----------
        public void SetTypeFx(string kind)
        {
            cfg.TypeFx = kind; cfg.FxSpark = true; cfg.Save(); NotifySettings();
            Demo(); // thử ngay cho thấy
        }
        public void SetTypeFxColor(Color c) { cfg.TypeFxCol = c.IsEmpty ? "" : Hex(c); cfg.Save(); NotifySettings(); SpawnTypeFx(KX + KW / 2, KY + 10); }
        public void SetTypeFxInt(bool size, int v)
        {
            if (size) cfg.TypeFxSize = v; else cfg.TypeFxAmt = v;
            cfg.Save(); NotifySettings(); SpawnTypeFx(KX + KW / 2, KY + 10);
        }
        public void SetKbFx(string id)
        {
            cfg.KbFx = id; Desk.Fx = id; Desk.Ripples.Clear(); cfg.Save(); NotifySettings();
            Demo();
        }
        // c: Empty = theo bàn phím, Transparent = cầu vồng, còn lại = màu riêng
        public void SetKbFxColor(Color c)
        {
            cfg.KbFxCol = c.IsEmpty ? "" : c.A == 0 ? "rainbow" : Hex(c);
            if (cfg.KbFx == "") cfg.KbFx = "song"; // chọn màu khi chưa bật hiệu ứng: bật luôn để thấy
            LookChanged();
            Demo();
        }

        // Random phối đồ. what: 1 loại mèo, 2 phụ kiện, 4 bàn phím & chuột, 8 hiệu ứng (cộng lại để bốc nhiều thứ)
        public void Randomize(int what)
        {
            Func<int, int> R = n => rng.Next(n);
            Func<string> pastel = () => Hex(Gfx.Hsv((float)rng.NextDouble(), 0.45f + (float)rng.NextDouble() * 0.3f, 1f));
            if ((what & 1) != 0) cfg.CatCol = CatColors.All[R(CatColors.All.Length)].Id;
            if ((what & 2) != 0)
            {
                cfg.AccHead = R(10) < 8 ? CatAcc.HeadIds[1 + R(CatAcc.HeadIds.Length - 1)] : "";
                cfg.AccNeck = R(10) < 6 ? CatAcc.NeckIds[1 + R(CatAcc.NeckIds.Length - 1)] : "";
                cfg.AccFace = R(10) < 4 ? CatAcc.FaceIds[1 + R(CatAcc.FaceIds.Length - 1)] : "";
                cfg.AccBody = R(10) < 5 ? CatAcc.BodyIds[1 + R(CatAcc.BodyIds.Length - 1)] : "";
                cfg.AccHeadCol = R(2) == 0 ? "" : pastel();
                cfg.AccNeckCol = R(2) == 0 ? "" : pastel();
                cfg.AccFaceCol = R(3) == 0 ? pastel() : "";
                cfg.AccBodyCol = R(3) == 0 ? pastel() : "";
                if (CatAcc.IsLocked(cfg.AccHead)) cfg.AccHead = ""; if (CatAcc.IsLocked(cfg.AccNeck)) cfg.AccNeck = ""; if (CatAcc.IsLocked(cfg.AccFace)) cfg.AccFace = ""; if (CatAcc.IsLocked(cfg.AccBody)) cfg.AccBody = ""; // món chưa mở khoá thì thôi
            }
            if ((what & 4) != 0)
            {
                cfg.KbStyleId = KbStyle.All[R(KbStyle.All.Length)].Id;
                cfg.MShape = R(Desk.MouseShapeCount + 1) - 1; cfg.MLight = R(3); cfg.MWire = R(2) == 0; cfg.MCol = R(3) == 0 ? pastel() : "";
            }
            if ((what & 8) != 0)
            {
                cfg.FxSpark = true;
                cfg.TypeFx = TypeFxIds[R(TypeFxIds.Length)];
                cfg.TypeFxCol = R(2) == 0 ? "" : pastel();
                cfg.KbFx = Desk.FxIds[1 + R(Desk.FxIds.Length - 1)];
                cfg.KbFxCol = new[] { "", "rainbow", pastel() }[R(3)];
                cfg.AccFx = R(2) == 0 ? "" : CatAcc.FxIds[1 + R(CatAcc.FxIds.Length - 1)];
            }
            LookChanged();
            SpawnHeart();
            if ((what & 8) != 0) SpawnTypeFx(KX + KW / 2, KY + 10);
        }

        public void SetKbTilt(int deg) { cfg.KbTilt = Math.Max(-30, Math.Min(30, deg)); cfg.Save(); NotifySettings(); Render(); }
        public void SetMouseInt(string key, int v)
        {
            if (key == "shape") cfg.MShape = v; else if (key == "light") cfg.MLight = v; else if (key == "wire") cfg.MWire = v != 0;
            LookChanged();
        }
        public void SetMouseColor(Color c) { cfg.MCol = c.IsEmpty ? "" : Hex(c); ClearPaintPart("kb.mouse"); LookChanged(); }

        // Xoay cả cảnh quanh tâm bàn phím, thu nhỏ vừa đủ để không bị cắt mép cửa sổ
        Matrix SceneMatrix()
        {
            var m = new Matrix();
            if (cfg.KbTilt == 0) return m;
            float px = KX + KW / 2, py = KY + KH / 2;
            double a = cfg.KbTilt * Math.PI / 180, ca = Math.Cos(a), sa = Math.Sin(a);
            float x0 = Math.Min(KX - 4, 22), x1 = Math.Max(KX + KW + 4, 278), y0 = 30, y1 = 300;
            float s = 1f;
            foreach (var c in new[] { Gfx.P(x0, y0), Gfx.P(x1, y0), Gfx.P(x0, y1), Gfx.P(x1, y1) })
            {
                float dx = c.X - px, dy = c.Y - py;
                float rx = (float)(dx * ca - dy * sa), ry = (float)(dx * sa + dy * ca);
                if (rx < 0) s = Math.Min(s, px / -rx); else if (rx > 0) s = Math.Min(s, (W - px) / rx);
                if (ry < 0) s = Math.Min(s, py / -ry); else if (ry > 0) s = Math.Min(s, (H - py) / ry);
            }
            m.Translate(px, py); m.Rotate(cfg.KbTilt); m.Scale(s, s); m.Translate(-px, -py);
            return m;
        }

        // ---------- Dùng cho cửa sổ Cài đặt ----------
        public Settings Cfg { get { return cfg; } }
        public float DpiScale { get { return dpi; } }
        public bool Elevated { get { return elevated; } }
        public bool AdminOn { get { return elevated && cfg.Admin; } }
        public bool StartupOn { get { return HasRunKey() || AdminStartupOn; } }

        // Có tác vụ Task Scheduler mở app quyền Admin lúc đăng nhập không (hỏi schtasks tốn ~0,1 giây nên nhớ tạm 30 giây)
        bool taskOn; DateTime taskAt = DateTime.MinValue;
        public bool AdminStartupOn
        {
            get
            {
                if ((DateTime.Now - taskAt).TotalSeconds > 30) { taskOn = Elevation.TaskExists(); taskAt = DateTime.Now; }
                return taskOn;
            }
        }

        // Khởi động cùng Windows với quyền Admin: tạo tác vụ chạy quyền cao nhất lúc đăng nhập (không hỏi UAC mỗi lần mở máy).
        // Tạo tác vụ cần quyền Admin: app chưa có thì hỏi UAC một lần.
        public void SetAdminStartup(bool on)
        {
            bool ok;
            if (on)
            {
                ok = elevated ? Elevation.CreateTask() : Elevation.RunElevatedTask(true);
                if (ok) SetRunKey(false); // tác vụ đã lo việc khởi động
            }
            else
            {
                ok = Elevation.DeleteTask() || !Elevation.TaskExists() || Elevation.RunElevatedTask(false);
                if (ok) SetRunKey(true);  // vẫn khởi động cùng Windows, chỉ là quyền thường
            }
            taskAt = DateTime.MinValue;
            if (!ok)
                tray.ShowBalloonTip(5000, L.T("Chưa đổi được", "Could not change it"),
                    L.T("Cần bấm Yes ở hộp hỏi quyền Admin của Windows.", "Windows needs you to click Yes in the Admin prompt."), ToolTipIcon.Warning);
            NotifySettings();
        }

        public void SetLabels(bool on) { cfg.Labels = on; cfg.Save(); NotifySettings(); if (on) Demo(); }
        // Nhãn tên phím: từng chữ / cả từ / cả câu và kiểu nhãn từ. Đổi xong mèo gõ thử cho thấy ngay.
        void WordChanged() { cfg.Save(); wordPop = null; popups.Clear(); NotifySettings(); Demo(); }
        public void SetLabelMode(string id) { cfg.LabelMode = Array.IndexOf(Settings.LabelModeIds, id) >= 0 ? id : "word"; WordChanged(); }
        public void SetWordCase(string id) { cfg.WordCase = Array.IndexOf(Settings.WordCaseIds, id) >= 0 ? id : "upper"; WordChanged(); }
        public void SetWordPos(string id) { cfg.WordPos = Array.IndexOf(Settings.WordPosIds, id) >= 0 ? id : "key"; WordChanged(); }
        public void SetWordScale(int pct) { cfg.WordScale = Math.Max(60, Math.Min(200, pct)); WordChanged(); }
        public void SetWordColor(Color c) { cfg.WordCol = c.IsEmpty ? "" : (c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2")); WordChanged(); }
        public void SetPreviewView(bool d3, bool spin) { if (cfg.Preview3D != d3 || cfg.PreviewSpin != spin) { cfg.Preview3D = d3; cfg.PreviewSpin = spin; cfg.Save(); } }
        public void SetOpenGroups(string s) { if (cfg.OpenGroups != s) { cfg.OpenGroups = s; cfg.Save(); } }
        public void SetLabelStyle(bool row) { cfg.LabelStyle = row ? "row" : "up"; cfg.Save(); popups.Clear(); NotifySettings(); Demo(); }
        public void SetLabelSeconds(float s) { cfg.LabelSec = (float)Math.Round(Gfx.Clamp(s, 0.3f, 10f), 1); cfg.Save(); NotifySettings(); }
        public void SetTopMost(bool on)
        {
            cfg.TopMost = on;
            // đổi tầng mà không kích hoạt cửa sổ mèo (SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE)
            if (IsHandleCreated) Native.SetWindowPos(Handle, on ? (IntPtr)(-1) /*HWND_TOPMOST*/ : (IntPtr)(-2) /*HWND_NOTOPMOST*/, 0, 0, 0, 0, 0x2 | 0x1 | 0x10);
            cfg.Save(); NotifySettings();
        }
        public void SetCatVisible(bool on) { if (on != Visible) ToggleVisible(); }

        // Màn hình chào mừng: lần đầu chạy, hoặc mở lại từ Cài đặt › Hệ thống
        public void OpenWelcome()
        {
            if (settingsForm != null && !settingsForm.IsDisposed)
            {
                if (settingsForm.Welcome) { settingsForm.Activate(); return; }
                var old = settingsForm; settingsForm = null;
                BeginInvoke((Action)delegate { old.Close(); OpenWelcome(); });
                return;
            }
            settingsForm = new SettingsForm(this, 0, true);
            settingsForm.FormClosed += delegate { TrimMemorySoon(); };
            settingsForm.Show();
            settingsForm.Activate();
        }

        public void FinishWelcome()
        {
            if (cfg.Welcomed) return;
            cfg.Welcomed = true; cfg.Save();
            try
            {
                Balloon("tips", 5000, L.T("Mèo đã sẵn sàng!", "Your cat is ready!"),
                    L.T("Gõ thử vài phím xem. Chuột phải vào mèo để mở Cài đặt bất cứ lúc nào.", "Type a few keys. Right-click the cat to open Settings any time."), ToolTipIcon.Info);
            }
            catch { }
        }

        public void OpenSettings(int page)
        {
            if (settingsForm != null && !settingsForm.IsDisposed && settingsForm.Welcome) { settingsForm.Activate(); return; }
            if (settingsForm == null || settingsForm.IsDisposed)
            {
                settingsForm = new SettingsForm(this, page);
                settingsForm.FormClosed += delegate { TrimMemorySoon(); };
                settingsForm.Show();
            }
            else
            {
                settingsForm.ShowPage(page);
                if (settingsForm.WindowState == FormWindowState.Minimized) settingsForm.WindowState = FormWindowState.Normal;
                settingsForm.Activate();
            }
        }

        // Mở Cài đặt ngay chỗ chọn nút cho menu chuột phải
        public void OpenMenuEditor()
        {
            OpenSettings(SettingsForm.PageGeneral);
            var f = settingsForm;
            if (f != null && !f.IsDisposed) f.BeginInvoke((Action)f.ShowMenuEditor);
        }

        // Đóng Cài đặt xong (hoặc vừa khởi động xong): dọn bộ nhớ của cửa sổ đã đóng và trả RAM không dùng cho Windows.
        // Mèo chạy cả ngày nên giữ lại vài chục MB cho cửa sổ đã đóng là phí.
        System.Windows.Forms.Timer trimTimer;
        public void TrimMemorySoon()
        {
            if (trimTimer == null)
            {
                trimTimer = new System.Windows.Forms.Timer { Interval = 1500 };
                trimTimer.Tick += delegate { trimTimer.Stop(); TrimMemory(); };
            }
            trimTimer.Stop(); trimTimer.Start();
        }
        static void TrimMemory()
        {
            try
            {
                GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
                Native.SetProcessWorkingSetSize(System.Diagnostics.Process.GetCurrentProcess().Handle, (IntPtr)(-1), (IntPtr)(-1));
            }
            catch { }
        }

        // ---------- Ghi chú cập nhật ----------
        Icon TrayIcon { get { return tray != null ? tray.Icon : null; } }
        NotesForm notesForm;
        void ShowNotes(NotesForm nf)
        {
            if (notesForm != null && !notesForm.IsDisposed) notesForm.Close();
            notesForm = nf;
            nf.Show();
            nf.Activate();
        }
        // Toàn bộ lịch sử cập nhật (Cài đặt › Chung)
        public void ShowNotesHistory()
        {
            ShowNotes(new NotesForm(L.T("Ghi chú cập nhật", "Release notes"),
                L.T("Những gì đã thay đổi qua từng phiên bản. Bạn đang dùng v" + Updater.Current + ".",
                    "What changed in each version. You have v" + Updater.Current + "."),
                Notes.History(), true, null, null, TrayIcon));
        }
        // Mở app lần đầu sau khi cập nhật: hiện những gì mới (một lần). Cài mới thì chỉ ghi nhận phiên bản.
        public void ShowWhatsNewIfUpdated()
        {
            var cur = Updater.Current;
            var seen = Updater.Parse(cfg.SeenVer);
            bool fresh = cfg.SeenVer.Length == 0 && !cfg.Welcomed;
            if (seen != null && seen >= cur) return;
            cfg.SeenVer = cur.ToString(); cfg.Save();
            if (fresh || !NotifyOn("update")) return;
            var list = Notes.Between(seen, cur);
            if (list.Count == 0) return;
            ShowNotes(new NotesForm(L.T("Đã cập nhật lên v" + cur, "Updated to v" + cur),
                L.T("Mèo vừa lên phiên bản mới. Đây là những gì mới:", "The cat just got an update. Here's what's new:"),
                list, true, null, L.T("Tuyệt!", "Nice!"), TrayIcon));
        }

        // ---------- Thông báo dưới khay ----------
        // Các loại tắt được trong Cài đặt › Chung. Báo lỗi / kết quả của việc bạn vừa bấm thì luôn hiện.
        public static readonly string[] NotifyIds = { "update", "goal", "break", "ach", "season", "admin", "tips" };
        public static string NotifyName(string id)
        {
            switch (id)
            {
                case "update": return L.T("Có bản mới", "New version");
                case "goal": return L.T("Đạt mục tiêu hôm nay", "Daily goal reached");
                case "break": return L.T("Nhắc nghỉ mắt", "Eye break reminder");
                case "ach": return L.T("Mở khoá phụ kiện", "Accessory unlocked");
                case "season": return L.T("Chúc mừng dịp lễ", "Holiday greetings");
                case "admin": return L.T("Không nghe được phím (app Admin)", "Can't hear keys (Admin app)");
                default: return L.T("Mẹo & hướng dẫn", "Tips & hints");
            }
        }
        public static string NotifyTip(string id)
        {
            switch (id)
            {
                case "update": return L.T("Báo khi có phiên bản mới để cập nhật. Tắt thì vẫn thấy trong menu chuột phải.", "Tells you when an update is out. When off, it still shows in the right-click menu.");
                case "goal": return L.T("Báo khi bạn gõ đủ số phím mục tiêu trong ngày.", "When you reach your daily key goal.");
                case "break": return L.T("Báo nghỉ mắt khi mèo đang ẩn (lúc mèo hiện thì mèo tự nhắc).", "Eye break reminder while the cat is hidden (when visible, the cat reminds you itself).");
                case "ach": return L.T("Báo khi một thành tựu mở khoá phụ kiện mới cho mèo.", "When an achievement unlocks a new accessory.");
                case "season": return L.T("Lời chúc Tết, Trung thu, Giáng sinh… vào đúng ngày.", "Greetings on Lunar New Year, Mid-Autumn, Christmas…");
                case "admin": return L.T("Báo khi một app/game chạy quyền Admin nên mèo không nghe được phím trong đó.", "When an app or game runs as Admin so the cat can't hear keys there.");
                default: return L.T("Lời chào lúc mới cài, cách mở khoá khi khoá nhân vật.", "Welcome note after install, how to unlock a locked character.");
            }
        }
        public bool NotifyOn(string id) { return cfg.Notify && ("," + cfg.NotifyOff + ",").IndexOf("," + id + ",", StringComparison.Ordinal) < 0; }
        public bool NotifyTypeOn(string id) { return ("," + cfg.NotifyOff + ",").IndexOf("," + id + ",", StringComparison.Ordinal) < 0; }
        public void SetNotify(bool on) { cfg.Notify = on; cfg.Save(); NotifySettings(); }
        public void SetNotifyType(string id, bool on)
        {
            var off = new List<string>();
            foreach (var x in cfg.NotifyOff.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)) if (x != id && Array.IndexOf(NotifyIds, x) >= 0) off.Add(x);
            if (!on) off.Add(id);
            cfg.NotifyOff = string.Join(",", off.ToArray());
            if (on && !cfg.Notify) cfg.Notify = true; // bật một loại mà đang tắt hết thì bật lại thông báo
            cfg.Save(); NotifySettings();
        }
        public void TestNotify()
        {
            if (tray == null) return;
            try { tray.ShowBalloonTip(5000, L.T("Mèo Gõ Phím", "Typing Cat"), L.T("Thông báo sẽ hiện ở đây. Meo~", "Notifications show up here. Meow~"), ToolTipIcon.Info); } catch { }
        }
        // id = null: luôn hiện (báo lỗi, kết quả việc vừa bấm)
        public bool Balloon(string id, int ms, string title, string text, ToolTipIcon icon)
        {
            if (tray == null || (id != null && !NotifyOn(id))) return false;
            try { tray.ShowBalloonTip(ms, title, text, icon); return true; } catch { return false; }
        }

        void NotifySettings() { if (settingsForm != null && !settingsForm.IsDisposed) settingsForm.Sync(); }

        // Hiện mèo mà không giành bàn phím: mèo mở lên (khởi động cùng Windows, Tải lại, sau khi cập nhật)
        // lúc bạn đang gõ thì chữ vẫn vào đúng ô đang gõ, không rơi vào cửa sổ mèo.
        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= 0x80000 /*WS_EX_LAYERED*/ | 0x80 /*WS_EX_TOOLWINDOW*/;
                if (cfg.ClickThrough) cp.ExStyle |= 0x20; // WS_EX_TRANSPARENT: chuột bấm xuyên qua
                if (cfg.TopMost) cp.ExStyle |= 0x8;       // WS_EX_TOPMOST: luôn nằm trên cùng (xem SetTopMost)
                return cp;
            }
        }


        void SetupPaws()
        {
            left.RestX = left.X = 84; left.RestY = left.Y = 236;
            left.MinX = KX + 8; left.MaxX = KX + KW * 0.62f;   // tay trái với tới G, B, T…
            right.RestX = right.X = 124; right.RestY = right.Y = 236;
            right.MinX = KX + KW * 0.3f; right.MaxX = KX + KW - 8; // tay phải với tới H, N, Y, 6…
            catX = catTargetX = ClampCat(catX);
        }

        // Mèo luôn nằm trên bàn phím (cho phép thò ra mép một chút)
        float ClampCat(float x) { return Gfx.Clamp(x, KX + 26, KX + KW - 26); }
        // Chỗ mèo nằm khi thò chân lên chuột: đầu trái bàn phím, gần chuột nhất
        float PawSeatX { get { return Desk.MouseRight ? KX + KW - 2 : KX + 2; } } // nằm sát mép, đầu hơi ló ra ngoài, để chân thò xuống thật ngắn

        void ApplySize()
        {
            int bw = (int)Math.Ceiling(W * S), bh = (int)Math.Ceiling(H * S);
            Size = new Size(bw, bh);
            FreeFrame();
            // Vẽ thẳng vào một ảnh GDI giữ suốt đời cửa sổ (đã nhân sẵn độ trong), khỏi tạo / chép ảnh mới mỗi khung hình
            var bi = new Native.BITMAPINFOHEADER { biSize = 40, biWidth = bw, biHeight = -bh, biPlanes = 1, biBitCount = 32 };
            IntPtr bits;
            frameBmp = Native.CreateDIBSection(IntPtr.Zero, ref bi, 0, out bits, IntPtr.Zero, 0);
            if (frameBmp != IntPtr.Zero && bits != IntPtr.Zero)
            {
                frameDc = Native.CreateCompatibleDC(IntPtr.Zero);
                frameOld = Native.SelectObject(frameDc, frameBmp);
                frame = new Bitmap(bw, bh, bw * 4, System.Drawing.Imaging.PixelFormat.Format32bppPArgb, bits);
            }
            else
            {
                if (frameBmp != IntPtr.Zero) { Native.DeleteObject(frameBmp); frameBmp = IntPtr.Zero; }
                frame = new Bitmap(bw, bh, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            }
        }

        IntPtr frameBmp, frameDc, frameOld;
        void FreeFrame()
        {
            if (frame != null) { frame.Dispose(); frame = null; }
            if (frameDc != IntPtr.Zero) { Native.SelectObject(frameDc, frameOld); Native.DeleteDC(frameDc); frameDc = IntPtr.Zero; }
            if (frameBmp != IntPtr.Zero) { Native.DeleteObject(frameBmp); frameBmp = IntPtr.Zero; }
        }

        // Phần cửa sổ đang thò lên trên mép màn hình (pixel), không quá khoảng trống trên đầu mèo
        int UpPx() { return cfg.RelY <= 0 ? Math.Min(TopSpace(), (int)(cfg.UpFrac * Height)) : 0; }

        void PlaceWindow()
        {
            // Ưu tiên màn hình đã ghim (nếu còn cắm), đặt theo vị trí tương đối
            if (cfg.ScreenDev.Length > 0 && cfg.RelX >= 0 && cfg.RelY >= 0)
                foreach (var sc in Screen.AllScreens)
                    if (sc.DeviceName == cfg.ScreenDev)
                    {
                        var wa = sc.WorkingArea;
                        Location = new Point(wa.X + (int)(cfg.RelX * (wa.Width - Width)), wa.Y + (int)(cfg.RelY * (wa.Height - Height)) - UpPx());
                        return;
                    }
            var r = new Rectangle(cfg.X, cfg.Y, Width, Height);
            bool ok = false;
            if (cfg.X != int.MinValue)
                foreach (var sc in Screen.AllScreens)
                    if (sc.WorkingArea.IntersectsWith(r)) { ok = true; break; }
            if (!ok)
            {
                var wa = Screen.PrimaryScreen.WorkingArea;
                r.X = wa.Right - Width - 40; r.Y = wa.Bottom - Height;
            }
            Location = r.Location;
        }
    }
}
