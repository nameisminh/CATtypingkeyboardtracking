// Cửa sổ mèo: menu chuột phải, khay hệ thống, kiểm tra và cài bản cập nhật.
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
        // ---------- Menu & khay hệ thống ----------
        Slider sizeSlider, volSlider;
        ToolStripControlHost sizeHost, volHost;
        Label sizeLabel, volLabel;

        static float SliderToScale(int v) { return Settings.MinScale + v / 100f * (Settings.MaxScale - Settings.MinScale); }
        static int ScaleToSlider(float s) { return (int)Math.Round((s - Settings.MinScale) / (Settings.MaxScale - Settings.MinScale) * 100); }

        // Ảnh biểu tượng từ phông Segoe Fluent Icons / MDL2 (không có phông thì không có ảnh)
        static Bitmap MenuIcon(string glyph, int size)
        {
            if (UI.IconFont.Length == 0) return null;
            var bmp = new Bitmap(size, size);
            using (var g = Graphics.FromImage(bmp))
            using (var f = new Font(UI.IconFont, size * 0.62f, GraphicsUnit.Pixel))
            using (var b = new SolidBrush(MenuPalette.Icon))
            using (var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.DrawString(glyph, f, b, new RectangleF(0, 0, size, size), fmt);
            }
            return bmp;
        }

        // Một hàng trong menu: biểu tượng + tên + thanh trượt
        ToolStripControlHost MenuSliderRow(Slider s, string glyph, int icon)
        {
            var bg = MenuPalette.Bg;
            var panel = new Panel { BackColor = bg, Size = new Size(UI.D(200), UI.D(46)), Margin = Padding.Empty };
            var pic = new PictureBox { Image = MenuIcon(glyph, icon), Size = new Size(icon, icon), Location = new Point(UI.D(8), UI.D(4)), BackColor = bg, Tag = glyph };
            var lbl = new Label { AutoSize = true, ForeColor = MenuPalette.Text, BackColor = bg, Font = menu.Font, Location = new Point(UI.D(8) + icon + UI.D(10), UI.D(4)) };
            s.BackColor = bg;
            s.TextColor = MenuPalette.Text;
            s.Bounds = new Rectangle(UI.D(8) + icon + UI.D(4), UI.D(22), UI.D(184) - icon, UI.D(22));
            panel.Controls.Add(pic); panel.Controls.Add(lbl); panel.Controls.Add(s);
            if (s == sizeSlider) sizeLabel = lbl; else volLabel = lbl;
            return new ToolStripControlHost(panel) { AutoSize = false, Size = panel.Size, Margin = new Padding(0, 2, 0, 2), BackColor = bg };
        }

        Dictionary<ToolStripMenuItem, string> menuGlyphs;
        ToolStripMenuItem miTheme, miThemeDark, miThemeLight, miThemeAuto, miThemeWeb;

        // Tô lại menu theo bảng màu hiện tại: nền, chữ, biểu tượng, hàng thanh trượt
        void ApplyMenuTheme()
        {
            MenuPalette.Apply(UI.Light);
            if (menu == null) return;
            int icon = menu.ImageScalingSize.Width;
            foreach (var kv in menuGlyphs) { var old = kv.Key.Image; kv.Key.Image = MenuIcon(kv.Value, icon); if (old != null) old.Dispose(); }
            menu.BackColor = MenuPalette.Bg;
            if (trayMenu != null) { trayMenu.BackColor = MenuPalette.Bg; trayMenu.Invalidate(); }
            if (miSize != null) { miSize.DropDown.BackColor = MenuPalette.Bg; miVol.DropDown.BackColor = MenuPalette.Bg; }
            foreach (var host in new[] { sizeHost, volHost })
            {
                host.BackColor = MenuPalette.Bg;
                foreach (Control c in host.Control.Controls)
                {
                    c.BackColor = MenuPalette.Bg;
                    var pic = c as PictureBox;
                    if (pic != null && pic.Tag is string) { var old = pic.Image; pic.Image = MenuIcon((string)pic.Tag, icon); if (old != null) old.Dispose(); }
                    var lbl = c as Label;
                    if (lbl != null) lbl.ForeColor = MenuPalette.Text;
                    var sl = c as Slider;
                    if (sl != null) { sl.TextColor = MenuPalette.Text; sl.Restyle(); }
                }
                host.Control.BackColor = MenuPalette.Bg;
            }
            menu.Invalidate();
        }

        // Bo tròn góc menu (Windows 11; Windows 10 bỏ qua)
        static void RoundCorners(IntPtr h)
        {
            try { int pref = 2; Native.DwmSetWindowAttribute(h, 33 /*DWMWA_WINDOW_CORNER_PREFERENCE*/, ref pref, 4); } catch { }
        }

        void BuildMenu()
        {
            var renderer = new DarkRenderer();
            menu = new ContextMenuStrip();
            menu.Renderer = renderer;
            menu.Font = MenuFont(FontStyle.Regular);
            int icon = (int)(20 * dpi);
            menu.ImageScalingSize = new Size(icon, icon);

            miShow = new ToolStripMenuItem("", null, delegate { ToggleVisible(); });

            miChar = new ToolStripMenuItem("", null, delegate { OpenSettings(SettingsForm.PageCharacter); });

            miLabels = new ToolStripMenuItem("", null, delegate { SetLabels(!cfg.Labels); });
            miCombo = new ToolStripMenuItem("", null, delegate { SetCombo(false, !cfg.Combo); });
            miWpm = new ToolStripMenuItem("", null, delegate { SetWpm(!cfg.WpmOn); });

            // Tên ngôn ngữ luôn viết bằng chính ngôn ngữ đó để ai cũng tìm được
            miLang = new ToolStripMenuItem("");
            miLang.DropDown.Renderer = renderer;
            miLangVi = new ToolStripMenuItem("Tiếng Việt", null, delegate { SetLanguage("vi"); });
            miLangEn = new ToolStripMenuItem("English", null, delegate { SetLanguage("en"); });
            miLang.DropDownItems.AddRange(new ToolStripItem[] { miLangVi, miLangEn });

            miTop = new ToolStripMenuItem("", null, delegate { SetTopMost(!cfg.TopMost); });
            miLock = new ToolStripMenuItem("", null, delegate { SetClickThrough(!cfg.ClickThrough); });
            miAutoLock = new ToolStripMenuItem("", null, delegate { SetAutoLock(!cfg.AutoLock); });
            // các mục ít dùng gom vào một menu con cho menu chính gọn mắt
            miMore = new ToolStripMenuItem("");
            miMore.DropDown.Renderer = renderer;
            miMore.DropDown.Opened += delegate { RoundCorners(miMore.DropDown.Handle); };
            miSound = new ToolStripMenuItem("", null, delegate { SetSound(!cfg.Sound); });
            miMeow = new ToolStripMenuItem("", null, delegate { SetMeow(!cfg.Meow); });
            miEditMenu = new ToolStripMenuItem("", null, delegate { OpenMenuEditor(); });
            miStartup = new ToolStripMenuItem("", null, delegate { SetStartup(!GetStartup()); });
            miAdmin = new ToolStripMenuItem("", null, delegate { SetAdmin(!AdminOn); });
            miCount = new ToolStripMenuItem("") { Enabled = false };
            // bản riêng cho menu trên mèo (một mục chỉ nằm được trong một menu; bản gốc ở menu khay)
            miLockCat = new ToolStripMenuItem("", null, delegate { SetClickThrough(!cfg.ClickThrough); });
            miHideCat = new ToolStripMenuItem("", null, delegate { ToggleVisible(); });
            miExitCat = new ToolStripMenuItem("", null, delegate { Close(); });
            miSettings = new ToolStripMenuItem("", null, delegate { OpenSettings(0); });
            miSettings.Font = MenuFont(FontStyle.Bold);
            miStats = new ToolStripMenuItem("", null, delegate { OpenSettings(SettingsForm.PageStats); });
            miReload = new ToolStripMenuItem("", null, delegate { Reload(); });
            miExit = new ToolStripMenuItem("", null, delegate { Close(); });
            miUpdate = new ToolStripMenuItem("", null, delegate { AskInstall(); }) { Visible = false };
            miUpdate.Font = MenuFont(FontStyle.Bold);
            miUpdateSep = new ToolStripSeparator { Visible = false };

            // biểu tượng (Segoe Fluent Icons / MDL2) cho từng mục
            miTheme = new ToolStripMenuItem("");
            miTheme.DropDown.Renderer = renderer;
            miThemeDark = new ToolStripMenuItem("", null, delegate { SetUiTheme("dark"); });
            miThemeLight = new ToolStripMenuItem("", null, delegate { SetUiTheme("light"); });
            miThemeAuto = new ToolStripMenuItem("", null, delegate { SetUiTheme("auto"); });
            miThemeWeb = new ToolStripMenuItem("", null, delegate { SetUiTheme("web"); });
            miTheme.DropDownItems.AddRange(new ToolStripItem[] { miThemeDark, miThemeLight, miThemeAuto, miThemeWeb });
            miTheme.DropDown.Opened += delegate { RoundCorners(miTheme.DropDown.Handle); };

            menuGlyphs = new Dictionary<ToolStripMenuItem, string> { { miTheme, "" },
                { miCount, "" }, { miSettings, "" }, { miStats, "" }, { miChar, "" },
                { miLang, "" }, { miShow, "" }, { miLabels, "" }, { miTop, "" }, { miLock, "" },
                { miSound, "" }, { miStartup, "" }, { miAdmin, "" }, { miReload, "" }, { miExit, "" } };
            menuGlyphs.Add(miAutoLock, ""); // tay cầm game
            menuGlyphs.Add(miCombo, ""); // tia sét
            menuGlyphs.Add(miWpm, "\uEC4A"); // đồng hồ tốc độ
            menuGlyphs.Add(miMore, "");     // dấu ba chấm
            menuGlyphs.Add(miUpdate, ""); // mũi tên tải xuống
            menuGlyphs.Add(miMeow, ""); // bong bóng nói
            menuGlyphs.Add(miEditMenu, ""); // bút chì
            menuGlyphs.Add(miLockCat, menuGlyphs[miLock]); menuGlyphs.Add(miHideCat, menuGlyphs[miShow]); menuGlyphs.Add(miExitCat, menuGlyphs[miExit]);
            MenuPalette.Apply(LightTheme);
            appliedLight = LightTheme;
            UI.Apply(appliedLight, appliedWeb);
            foreach (var kv in menuGlyphs) kv.Key.Image = MenuIcon(kv.Value, icon);

            // thanh trượt ngay trong menu: kích thước + âm lượng
            sizeSlider = new Slider { Font = menu.Font, Format = delegate(int v) { return Math.Round(cfg.Scale * 100) + "%"; } };
            sizeSlider.Changed += delegate { SetScale(SliderToScale(sizeSlider.Value)); zoomT = 1f; };
            sizeSlider.Typed = delegate(string s)
            {
                int pct;
                if (!int.TryParse(s, out pct)) return;
                SetScale(pct / 100f); // tự giới hạn 30–300%
                zoomT = 1f;
                sizeSlider.Value = ScaleToSlider(cfg.Scale);
            };
            volSlider = new Slider { Font = menu.Font };
            volSlider.Changed += delegate { SetVolume(volSlider.Value, false); };
            volSlider.Committed += delegate { SetVolume(volSlider.Value, true); };
            sizeHost = MenuSliderRow(sizeSlider, "", icon);
            volHost = MenuSliderRow(volSlider, "", icon);
            // Kích thước / âm lượng là nút "Kích thước: 100%", bấm vào mới mở thanh kéo (menu gọn hơn)
            miSize = new ToolStripMenuItem(""); miVol = new ToolStripMenuItem("");
            foreach (var pair in new[] { Tuple.Create(miSize, sizeHost, ""), Tuple.Create(miVol, volHost, "") })
            {
                var mi = pair.Item1;
                mi.DropDown.Renderer = renderer;
                mi.DropDown.BackColor = MenuPalette.Bg;
                mi.DropDownItems.Add(pair.Item2);
                var dd = mi.DropDown;
                dd.Opened += delegate { RoundCorners(dd.Handle); };
                menuGlyphs.Add(mi, pair.Item3);
                mi.Image = MenuIcon(pair.Item3, icon);
            }
            sizeSlider.Changed += delegate { UpdateSliderItems(); };
            volSlider.Changed += delegate { UpdateSliderItems(); };

            BuildPlayMenu(renderer, icon);
            // Menu chính: chỉ những thứ hay dùng. Phần còn lại nằm trong "Thêm" và cửa sổ Cài đặt.
            // Menu chuột phải trên mèo: thật gọn, chỉ kích thước, âm lượng, tải lại (và lối vào Cài đặt). Mọi thứ khác nằm trong Cài đặt.
            LayoutMenu();
            // Menu ở biểu tượng khay: mở Cài đặt, hiện/ẩn, mở khoá (mèo đang khoá thì không chuột phải được) và thoát
            miSettingsTray = new ToolStripMenuItem("", null, delegate { OpenSettings(0); }) { Font = miSettings.Font };
            trayMenu = new ContextMenuStrip { Renderer = renderer, Font = menu.Font, ImageScalingSize = menu.ImageScalingSize, BackColor = MenuPalette.Bg };
            trayMenu.Items.AddRange(new ToolStripItem[] { miSettingsTray, new ToolStripSeparator(), miShow, miLock, new ToolStripSeparator(), miExit });
            menuGlyphs.Add(miSettingsTray, menuGlyphs[miSettings]);
            miSettingsTray.Image = MenuIcon(menuGlyphs[miSettings], icon);
            trayMenu.Opened += delegate { RoundCorners(trayMenu.Handle); };
            trayMenu.Opening += delegate
            {
                miLock.Checked = cfg.ClickThrough;
                miShow.Text = Visible ? L.T("Ẩn mèo", "Hide cat") : L.T("Hiện mèo", "Show cat");
            };
            menu.BackColor = MenuPalette.Bg;
            menu.Opened += delegate { RoundCorners(menu.Handle); };
            miLang.DropDown.Opened += delegate { RoundCorners(miLang.DropDown.Handle); };

            menu.Opening += delegate
            {
                RollDay();
                LayoutMenu();
                miLockCat.Checked = cfg.ClickThrough;
                sizeSlider.Value = ScaleToSlider(cfg.Scale);
                volSlider.Value = cfg.Volume;
                volSlider.Enabled = cfg.Sound;
                UpdateSliderItems();
                miThemeDark.Checked = cfg.UiTheme == "dark";
                miThemeLight.Checked = cfg.UiTheme == "light";
                miThemeAuto.Checked = cfg.UiTheme == "auto";
                miThemeWeb.Checked = cfg.UiTheme == "web";
                miCount.Text = cfg.Goal > 0
                    ? L.T("Hôm nay: " + L.N(cfg.Today) + " / " + L.N(cfg.Goal) + " phím", "Today: " + L.N(cfg.Today) + " / " + L.N(cfg.Goal) + " keys") + (cfg.Today >= cfg.Goal ? " ✓" : "")
                    : L.T("Hôm nay đã gõ: " + L.N(cfg.Today) + " phím", "Keys typed today: " + L.N(cfg.Today));
                miStartup.Checked = GetStartup();
                miLabels.Checked = cfg.Labels;
                miCombo.Checked = cfg.Combo;
                miWpm.Checked = cfg.WpmOn;
                miTop.Checked = cfg.TopMost;
                miLock.Checked = cfg.ClickThrough;
                miAutoLock.Checked = cfg.AutoLock;
                miSound.Checked = cfg.Sound;
                miMeow.Checked = cfg.Meow; miMeow.Enabled = cfg.Sound;
                miAdmin.Checked = AdminOn;
                miShow.Text = Visible ? L.T("Ẩn mèo", "Hide cat") : L.T("Hiện mèo", "Show cat");
                miLangVi.Checked = !L.En;
                miLangEn.Checked = L.En;
                UpdatePlayMenu();
            };

            tray = new NotifyIcon();
            tray.Icon = MakeTrayIcon();
            UpdateTrayText();
            tray.ContextMenuStrip = trayMenu;
            tray.Visible = true;
            tray.MouseDoubleClick += delegate { OpenSettings(0); };
            tray.BalloonTipClicked += delegate { if (updBalloon) { updBalloon = false; AskInstall(); } };
            tray.BalloonTipClosed += delegate { updBalloon = false; };
            ApplyTexts();
        }

        // ---- Menu chuột phải tuỳ chỉnh được (chuột phải › "Tuỳ chỉnh menu này…" hoặc Cài đặt › Chung › Menu chuột phải) ----
        // "Cài đặt…" luôn ở đầu, "Tuỳ chỉnh menu này…" luôn ở cuối. Ở giữa là các nút bạn chọn, theo đúng thứ tự bạn xếp (cfg.MenuOrder).
        // Kích thước và âm lượng là nút bấm, bấm vào mới hiện thanh kéo.
        public static readonly string[] MenuOptIds = { "size", "vol", "reload", "count", "sound", "meow", "labels", "combo", "wpm", "play", "stats", "char", "top", "lock", "hide", "theme", "lang", "startup", "exit" };
        public static string MenuOptName(string id)
        {
            switch (id)
            {
                case "size": return L.T("Kích thước", "Size");
                case "vol": return L.T("Âm lượng", "Volume");
                case "reload": return L.T("Tải lại", "Reload");
                case "count": return L.T("Số phím hôm nay", "Keys typed today");
                case "sound": return L.T("Âm thanh", "Sound");
                case "meow": return L.T("Mèo kêu meo", "Cat meows");
                case "labels": return L.T("Hiện tên phím", "Show key names");
                case "combo": return L.T("Hiện combo", "Show combo");
                case "wpm": return L.T("Hiện tốc độ gõ (WPM)", "Show typing speed (WPM)");
                case "play": return L.T("Chơi với mèo", "Play with the cat");
                case "stats": return L.T("Thống kê", "Statistics");
                case "char": return L.T("Chọn ảnh nhân vật", "Character image");
                case "top": return L.T("Luôn nằm trên cùng", "Always on top");
                case "lock": return L.T("Khoá mèo", "Lock cat");
                case "hide": return L.T("Ẩn mèo", "Hide cat");
                case "theme": return L.T("Giao diện sáng / tối", "Light / dark theme");
                case "lang": return L.T("Ngôn ngữ", "Language");
                case "startup": return L.T("Khởi động cùng Windows", "Start with Windows");
                case "exit": return L.T("Thoát", "Exit");
            }
            return id;
        }
        ToolStripItem MenuOptItem(string id)
        {
            switch (id)
            {
                case "size": return miSize; case "vol": return miVol; case "reload": return miReload;
                case "count": return miCount; case "sound": return miSound; case "meow": return miMeow; case "labels": return miLabels; case "combo": return miCombo; case "wpm": return miWpm;
                case "play": return miPlay; case "stats": return miStats; case "char": return miChar; case "top": return miTop;
                case "lock": return miLockCat; case "hide": return miHideCat; case "theme": return miTheme; case "lang": return miLang;
                case "startup": return miStartup; case "exit": return miExitCat;
            }
            return null;
        }
        // Biểu tượng của mục (để Cài đặt vẽ cùng biểu tượng với menu)
        public string MenuOptGlyph(string id)
        {
            var mi = MenuOptItem(id) as ToolStripMenuItem; string g;
            return mi != null && menuGlyphs != null && menuGlyphs.TryGetValue(mi, out g) ? g : null;
        }
        // Các nút đang hiện, đúng thứ tự
        public string[] MenuShown()
        {
            var list = new List<string>();
            foreach (var x in cfg.MenuOrder.Split(','))
                if (Array.IndexOf(MenuOptIds, x) >= 0 && !list.Contains(x)) list.Add(x);
            return list.ToArray();
        }
        public void SetMenuShown(string[] ids)
        {
            cfg.MenuOrder = string.Join(",", ids);
            cfg.Save(); NotifySettings();
        }

        ToolStripSeparator menuSep1 = new ToolStripSeparator(), menuSep3 = new ToolStripSeparator();
        string menuLaid;
        void LayoutMenu()
        {
            if (menuLaid == cfg.MenuOrder) return;
            menuLaid = cfg.MenuOrder;
            var items = new List<ToolStripItem> { miUpdate, miUpdateSep, miSettings };
            var shown = MenuShown();
            if (shown.Length > 0) items.Add(menuSep1);
            foreach (var id in shown) items.Add(MenuOptItem(id));
            items.Add(menuSep3); items.Add(miEditMenu);
            menu.SuspendLayout();
            menu.Items.Clear();
            menu.Items.AddRange(items.ToArray());
            menu.ResumeLayout();
        }

        // Chữ trên nút kích thước / âm lượng: kèm số hiện tại
        void UpdateSliderItems()
        {
            if (miSize == null) return;
            miSize.Text = L.T("Kích thước", "Size") + ": " + Math.Round(cfg.Scale * 100) + "%";
            miVol.Text = L.T("Âm lượng", "Volume") + ": " + (cfg.Sound ? cfg.Volume + "%" : L.T("tắt", "off"));
        }

        // Đặt lại toàn bộ chữ trên menu theo ngôn ngữ hiện tại
        void ApplyTexts()
        {
            Text = L.T("Mèo gõ phím", "Typing Cat");
            UpdateTrayText();
            miChar.Text = L.T("Chọn ảnh nhân vật…", "Choose character image…");
            miLang.Text = L.T("Ngôn ngữ · Language", "Language · Ngôn ngữ");
            miShow.Text = L.T("Ẩn mèo", "Hide cat");
            miLabels.Text = L.T("Hiện tên phím", "Show key names");
            miCombo.Text = L.T("Hiện combo", "Show combo");
            miWpm.Text = L.T("Hiện tốc độ gõ (WPM)", "Show typing speed (WPM)");
            miTop.Text = L.T("Luôn nằm trên cùng", "Always on top");
            miLock.Text = L.T("Khoá mèo (chuột bấm xuyên qua)", "Lock cat (clicks pass through)");
            miAutoLock.Text = L.T("Tự khoá khi toàn màn hình", "Auto-lock in full screen");
            miMore.Text = L.T("Thêm", "More");
            miSound.Text = L.T("Âm thanh", "Sound");
            miMeow.Text = L.T("Mèo kêu meo", "Cat meows");
            miEditMenu.Text = L.T("Tuỳ chỉnh menu này…", "Customize this menu…");
            sizeLabel.Text = L.T("Kích thước", "Size");
            miTheme.Text = L.T("Giao diện", "Theme");
            miThemeDark.Text = L.T("Tối", "Dark");
            miThemeLight.Text = L.T("Sáng", "Light");
            miThemeAuto.Text = L.T("Theo Windows", "Follow Windows");
            miThemeWeb.Text = L.T("Trang web", "Website");
            volLabel.Text = L.T("Âm lượng", "Volume");
            UpdateSliderItems();
            miStartup.Text = L.T("Khởi động cùng Windows", "Start with Windows");
            miAdmin.Text = L.T("Chạy với quyền Admin (nhận phím trong game)", "Run as Admin (catch keys in games)");
            miExit.Text = L.T("Thoát", "Exit");
            miExitCat.Text = miExit.Text;
            miLockCat.Text = L.T("Khoá mèo (chuột bấm xuyên qua)", "Lock cat (clicks pass through)");
            miHideCat.Text = L.T("Ẩn mèo", "Hide cat");
            miReload.Text = L.T("Tải lại (nạp bản mới)", "Reload (load new build)");
            miSettings.Text = L.T("Cài đặt…", "Settings…");
            if (miSettingsTray != null) miSettingsTray.Text = miSettings.Text;
            miStats.Text = L.T("Thống kê số phím…", "Typing statistics…");
            PlayTexts();
            if (update != null) miUpdate.Text = L.T("Có bản mới v" + update.Ver + " · bấm để cập nhật", "New version v" + update.Ver + " · click to update");
        }

        public void SetLanguage(string lang)
        {
            cfg.Lang = lang;
            cfg.Save();
            L.Set(lang);
            ApplyTexts();
            squash = 1f; // mèo nảy nhẹ; vòng hoạt ảnh sẽ vẽ lại
            NotifySettings();
        }


        // Mở exe lần nữa trong lúc mèo đang chạy: hiện mèo (nếu đang ẩn), nảy nhẹ, và mở / đưa Cài đặt lên trước
        public void Summon()
        {
            if (!Visible) { Show(); Render(); NotifySettings(); }
            squash = 1f; timer.Kick();
            if (settingsForm != null && !settingsForm.IsDisposed)
            {
                if (settingsForm.WindowState == FormWindowState.Minimized) settingsForm.WindowState = FormWindowState.Normal;
                settingsForm.Activate();
            }
            else OpenSettings(SettingsForm.PageOverview);
        }

        void ToggleVisible()
        {
            if (Visible) Hide(); else { Show(); Render(); }
            NotifySettings();
        }

        public void SetScale(float s)
        {
            var anchor = new Point(Left + Width / 2, Top + Height);
            cfg.Scale = (float)Math.Round(Gfx.Clamp(s, Settings.MinScale, Settings.MaxScale), 2);
            ApplySize();
            Location = new Point(anchor.X - Width / 2, anchor.Y - Height);
            SavePos();
            Render();
            NotifySettings();
        }

        // Mở lại chính file exe (nạp bản vừa build) rồi thoát bản đang chạy.
        // Đang chạy quyền Admin thì bản mới cũng thừa hưởng quyền Admin, không hỏi UAC lại.
        // Nhập cài đặt từ file đã xuất: trộn vào thiết lập rồi mở lại app để áp dụng. -1: file không hợp lệ
        public int ImportSettings(string path)
        {
            int n = cfg.Import(path);
            if (n > 0) BeginInvoke((Action)Reload);
            return n;
        }

        void Reload()
        {
            Unhook();   // bản mới sẽ tự cắm hook; bản cũ nhả ra ngay để chuột/phím không bị giữ
            SavePos();
            SaveAll();  // lưu trước để bản mới đọc đúng số phím
            Settings.Backup(true);
            if (Elevation.Relaunch(false)) Close();
        }

        // ---------- Cập nhật (xem src/Update.cs) ----------
        Updater.Info update;            // bản mới hơn đã tìm thấy, null = chưa có
        string updNotified = "";        // đã báo bản này rồi thì không báo lại trong phiên
        bool updBalloon, updBusy;
        readonly System.Windows.Forms.Timer updTimer = new System.Windows.Forms.Timer();

        public bool UpdateCheckOn { get { return cfg.UpdCheck; } }
        public Updater.Info PendingUpdate { get { return update; } }
        public void SetUpdateCheck(bool on) { cfg.UpdCheck = on; cfg.Save(); NotifySettings(); if (on) CheckUpdate(false); }

        // Kiểm tra 20 giây sau khi mở, rồi cứ 6 tiếng một lần
        public void StartUpdateChecks()
        {
            updTimer.Interval = 20000;
            updTimer.Tick += delegate
            {
                updTimer.Interval = 6 * 3600 * 1000;
                Updater.Cleanup();
                if (cfg.UpdCheck) CheckUpdate(false);
            };
            updTimer.Start();
        }

        // manual = người dùng bấm "Kiểm tra ngay": luôn báo kết quả, kể cả khi đang là bản mới nhất
        public void CheckUpdate(bool manual)
        {
            if (updBusy) return;
            updBusy = true;
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                var info = Updater.Fetch();
                try { BeginInvoke((Action)delegate { updBusy = false; OnUpdateInfo(info, manual); }); } catch { }
            });
        }

        void OnUpdateInfo(Updater.Info info, bool manual)
        {
            if (info == null)
            {
                if (manual) MessageBox.Show(L.T("Không kết nối được GitHub. Thử lại sau nhé.", "Couldn't reach GitHub. Please try again later."),
                    Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (!Updater.IsNewer(info))
            {
                if (manual) MessageBox.Show(L.T("Bạn đang dùng bản mới nhất (v" + Updater.Current + ").", "You're on the latest version (v" + Updater.Current + ")."),
                    Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            update = info;
            miUpdate.Visible = miUpdateSep.Visible = true;
            ApplyTexts();
            NotifySettings();
            if (manual) { AskInstall(); return; }
            if (updNotified == info.Tag) return;
            updNotified = info.Tag;
            try
            {
                updBalloon = NotifyOn("update");
                Balloon("update", 10000, L.T("Có bản mới v" + info.Ver, "New version v" + info.Ver),
                    L.T("Bấm vào đây (hoặc chuột phải vào mèo) để cập nhật. Thiết lập và số phím được giữ nguyên.",
                        "Click here (or right-click the cat) to update. Your settings and key counts are kept."), ToolTipIcon.Info);
            }
            catch { }
        }

        public void AskInstall()
        {
            if (update == null || updBusy) return;
            DialogResult r;
            using (var nf = new NotesForm(L.T("Có bản mới v" + update.Ver, "New version v" + update.Ver),
                L.T("Bạn đang dùng v" + Updater.Current + ". Bản mới có những thay đổi dưới đây. Cập nhật xong app tự mở lại, thiết lập và số phím được giữ nguyên.",
                    "You have v" + Updater.Current + ". Here's what the new version brings. After updating, the app reopens by itself; your settings and key counts are kept."),
                Notes.FromRelease(update, L.En), false, L.T("Cập nhật ngay", "Update now"), L.T("Để sau", "Later"), TrayIcon))
            {
                nf.TopMost = true;
                r = nf.ShowDialog();
            }
            if (r != DialogResult.OK) return;
            updBusy = true;
            var info = update;
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                string err = Updater.Install(info);
                try
                {
                    BeginInvoke((Action)delegate
                    {
                        updBusy = false;
                        if (err == null) { Reload(); return; }
                        var a = MessageBox.Show(L.T("Chưa cập nhật được: " + err + "\n\nMở trang tải về để cài bằng tay?", "Couldn't update: " + err + "\n\nOpen the download page to install it manually?"),
                            Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                        if (a == DialogResult.Yes) try { Process.Start(info.Page ?? (RepoUrl + "/releases/latest")); } catch { }
                    });
                }
                catch { }
            });
        }

        void Unhook() { StopHooks(); }

        public void SetAdmin(bool on)
        {
            if (on)
            {
                cfg.Admin = true;
                SavePos();
                if (!elevated)
                {
                    if (Elevation.Relaunch(true)) { Close(); return; }
                    cfg.Admin = false; cfg.Save(); // người dùng từ chối UAC
                }
            }
            else
            {
                cfg.Admin = false; cfg.Save();
                bool hadTask = Elevation.TaskExists();
                if (hadTask) { Elevation.DeleteTask(); SetRunKey(true); }
                tray.ShowBalloonTip(5000, L.T("Đã tắt chế độ Admin", "Admin mode turned off"),
                    L.T("Từ lần mở sau mèo sẽ chạy quyền thường (sẽ không nhận phím trong game chạy quyền Admin).",
                        "From the next launch the cat runs without Admin rights (it won't catch keys in games running as Admin)."),
                    ToolTipIcon.Info);
            }
            NotifySettings();
        }

        static bool HasRunKey()
        {
            try { using (var k = Registry.CurrentUser.OpenSubKey(RunKey)) return k != null && k.GetValue(AppName) != null; }
            catch { return false; }
        }
        static void SetRunKey(bool on)
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(RunKey, true))
                {
                    if (k == null) return;
                    if (on) k.SetValue(AppName, "\"" + Application.ExecutablePath + "\"");
                    else k.DeleteValue(AppName, false);
                }
            }
            catch { }
        }
        bool GetStartup() { return StartupOn; }

        public void SetStartup(bool on)
        {
            if (on)
            {
                // Đang chạy quyền Admin → dùng Task Scheduler để lúc đăng nhập mở thẳng quyền Admin, không hỏi UAC
                if (elevated && cfg.Admin && Elevation.CreateTask()) SetRunKey(false);
                else SetRunKey(true);
                taskAt = DateTime.MinValue;
            }
            else
            {
                SetRunKey(false);
                taskAt = DateTime.MinValue;
                if (Elevation.TaskExists() && !Elevation.DeleteTask() && !Elevation.RunElevatedTask(false))
                    tray.ShowBalloonTip(5000, L.T("Chưa tắt được", "Couldn't turn it off"),
                        L.T("Hãy bật \"Chạy với quyền Admin\" rồi thử tắt lại.", "Turn on \"Run as Admin\", then try turning it off again."),
                        ToolTipIcon.Warning);
            }
            NotifySettings();
        }

        // Phát hiện cửa sổ đang dùng là ứng dụng quyền Admin (mèo sẽ không nghe được phím ở đó)
        void CheckForeground()
        {
            if (elevated) { fgBlocked = false; return; }
            int pid;
            Native.GetWindowThreadProcessId(Native.GetForegroundWindow(), out pid);
            if (pid == lastFgPid) return;
            lastFgPid = pid;
            fgBlocked = pid != 0 && pid != Process.GetCurrentProcess().Id && Elevation.IsProcessElevated(pid);
            if (!fgBlocked) return;
            try { fgName = Process.GetProcessById(pid).ProcessName; } catch { fgName = L.T("ứng dụng này", "this app"); }
            if (warnedPids.Add(pid))
                Balloon("admin", 8000, L.T("Mèo không nghe được phím trong " + fgName, "The cat can't hear keys in " + fgName),
                    L.T(fgName + " đang chạy quyền Admin. Chuột phải vào mèo → \"Chạy với quyền Admin (nhận phím trong game)\".",
                        fgName + " is running as Admin. Right-click the cat → \"Run as Admin (catch keys in games)\"."),
                    ToolTipIcon.Info);
        }

        // Icon.FromHandle không giữ quyền sở hữu HICON nên Dispose() không giải phóng nó:
        // chép ra Icon tự quản lý rồi huỷ HICON ngay, để đổi giao diện nhiều lần không rò bộ nhớ.
        Icon MakeTrayIcon()
        {
            using (var bmp = AppImage(32))
            {
                IntPtr h = bmp.GetHicon();
                try { using (var tmp = Icon.FromHandle(h)) return (Icon)tmp.Clone(); }
                finally { Native.DestroyIcon(h); }
            }
        }
    }
}
