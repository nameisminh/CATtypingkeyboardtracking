// Trình cài Mèo Gõ Phím (MeoGoPhim-Setup.exe): một file duy nhất, bên trong chứa sẵn MeoGoPhim.exe.
// Bấm "Cài đặt" thì giải nén app ra thư mục tạm rồi chạy "MeoGoPhim.exe --install --silent":
// chính app tự chép vào %LOCALAPPDATA%\Programs\MeoGoPhim, tạo lối tắt Start Menu (và Desktop nếu chọn),
// đăng ký trong Settings › Apps để gỡ như app bình thường. Không cần quyền Admin.
// Build: build.ps1 (cần build\MeoGoPhim.exe và assets\app.ico). Chỉ dùng cú pháp C# 5.
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Mèo Gõ Phím Setup")]
[assembly: AssemblyProduct("Mèo Gõ Phím (Typing Cat)")]
[assembly: AssemblyCompany("nameisminh")]
[assembly: AssemblyCopyright("MIT License · nameisminh")]

namespace MeoGoPhimSetup
{
    static class Program
    {
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

        [STAThread]
        static void Main()
        {
            try { SetProcessDPIAware(); } catch { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new SetupForm());
        }
    }

    class SetupForm : Form
    {
        // ---- màu kiểu Windows 11 (giống cửa sổ Cài đặt của app) ----
        static bool Dark
        {
            get
            {
                try
                {
                    using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                        return k != null && Convert.ToInt32(k.GetValue("AppsUseLightTheme", 1)) == 0;
                }
                catch { return false; }
            }
        }
        readonly bool dark = Dark;
        Color Bg { get { return dark ? Hex("111114") : Hex("F5F5F7"); } }
        Color Card { get { return dark ? Hex("1C1C1E") : Hex("FFFFFF"); } }
        Color Border { get { return dark ? Hex("2C2C30") : Hex("E0E0E5"); } }
        Color Text1 { get { return dark ? Hex("F2F2F5") : Hex("1D1D1F"); } }
        Color Sub { get { return dark ? Hex("A1A1A8") : Hex("6E6E73"); } }
        Color Accent { get { return dark ? Hex("3D74E8") : Hex("2457C5"); } }
        static Color Hex(string h) { return Color.FromArgb(Convert.ToInt32(h.Substring(0, 2), 16), Convert.ToInt32(h.Substring(2, 2), 16), Convert.ToInt32(h.Substring(4, 2), 16)); }

        bool vi = PickVietnamese();
        // Ngôn ngữ: theo lựa chọn trong app nếu máy đã từng dùng app, không thì theo Windows
        static bool PickVietnamese()
        {
            string[] files =
            {
                Path.Combine(InstallDir, "MeoGoPhim-data", "settings.txt"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MeoGoPhim", "settings.txt")
            };
            foreach (var f in files)
                try
                {
                    if (!File.Exists(f)) continue;
                    foreach (var line in File.ReadAllLines(f))
                        if (line.StartsWith("lang=")) { string v = line.Substring(5).Trim(); if (v == "vi") return true; if (v == "en") return false; }
                }
                catch { }
            return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "vi" || CultureInfo.CurrentCulture.TwoLetterISOLanguageName == "vi";
        }
        string T(string v, string e) { return vi ? v : e; }

        readonly float dpi;
        int D(float v) { return (int)Math.Round(v * dpi); }

        readonly Version version;           // bản nằm trong trình cài
        readonly string installed;          // bản đang có trên máy ("" nếu chưa cài)
        static string InstallDir { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "MeoGoPhim"); } }
        static string InstalledExe { get { return Path.Combine(InstallDir, "MeoGoPhim.exe"); } }

        // 0 = chào, 1 = đang cài, 2 = xong, 3 = lỗi
        int stage;
        string error = "";
        bool optDesktop = true, optOpen = true;
        Image logo;
        readonly Font fTitle, fBody, fSmall, fSemi, fButton;
        Rectangle btnMain, btnSecond, chkDesktop, chkOpen, lnkLang;
        int hover = -1; // 0 = nút chính, 1 = nút phụ, 2/3 = ô chọn, 4 = đổi ngôn ngữ
        float spin;
        readonly System.Windows.Forms.Timer anim = new System.Windows.Forms.Timer { Interval = 16 };

        public SetupForm()
        {
            using (var g = CreateGraphics()) dpi = g.DpiX / 96f;
            var asm = Assembly.GetExecutingAssembly();
            using (var s = asm.GetManifestResourceStream("app.ico")) if (s != null) Icon = new Icon(s);
            logo = LargestIconImage(asm);
            version = AppVersion();
            installed = InstalledVersion();

            fTitle = MakeFont(new[] { "Segoe UI Variable Display", "Segoe UI" }, 20f, FontStyle.Bold);
            fSemi = MakeFont(new[] { "Segoe UI Variable Text", "Segoe UI" }, 10.5f, FontStyle.Bold);
            fBody = MakeFont(new[] { "Segoe UI Variable Text", "Segoe UI" }, 10f, FontStyle.Regular);
            fSmall = MakeFont(new[] { "Segoe UI Variable Text", "Segoe UI" }, 9f, FontStyle.Regular);
            fButton = MakeFont(new[] { "Segoe UI Variable Text", "Segoe UI" }, 10f, FontStyle.Bold);

            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(D(560), D(400));
            BackColor = Bg;
            DoubleBuffered = true;
            UpdateTitle();
            anim.Tick += delegate { spin += 0.06f; Invalidate(); };
            UseDarkTitleBar();
        }

        void UpdateTitle() { Text = T("Cài đặt Mèo Gõ Phím", "Typing Cat Setup"); }

        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int val, int size);
        void UseDarkTitleBar()
        {
            if (!dark) return;
            HandleCreated += delegate { try { int on = 1; DwmSetWindowAttribute(Handle, 20, ref on, 4); } catch { } };
        }

        static Font MakeFont(string[] names, float pt, FontStyle st)
        {
            foreach (var n in names)
                using (var test = new Font(n, pt, st))
                    if (test.Name == n) return new Font(n, pt, st);
            return new Font(FontFamily.GenericSansSerif, pt, st);
        }

        // app.ico chứa ảnh PNG ở mọi cỡ (Icon.ToBitmap không đọc được loại này): lấy ảnh lớn nhất trong file
        static Image LargestIconImage(Assembly asm)
        {
            try
            {
                byte[] ico;
                using (var s = asm.GetManifestResourceStream("app.ico"))
                using (var ms = new MemoryStream()) { s.CopyTo(ms); ico = ms.ToArray(); }
                int n = BitConverter.ToUInt16(ico, 4), best = -1, bestW = 0;
                for (int i = 0; i < n; i++)
                {
                    int w = ico[6 + 16 * i]; if (w == 0) w = 256;
                    if (w > bestW) { bestW = w; best = i; }
                }
                int size = BitConverter.ToInt32(ico, 6 + 16 * best + 8), off = BitConverter.ToInt32(ico, 6 + 16 * best + 12);
                using (var ms = new MemoryStream(ico, off, size)) return new Bitmap(Image.FromStream(ms));
            }
            catch { return null; }
        }

        static Version AppVersion()
        {
            try
            {
                using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("app.exe"))
                {
                    var bytes = new byte[s.Length];
                    s.Read(bytes, 0, bytes.Length);
                    return Assembly.ReflectionOnlyLoad(bytes).GetName().Version;
                }
            }
            catch { return new Version(0, 0, 0); }
        }

        static string InstalledVersion()
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\MeoGoPhim"))
                    if (k != null && File.Exists(InstalledExe)) return Convert.ToString(k.GetValue("DisplayVersion", ""));
            }
            catch { }
            return "";
        }

        string Ver { get { return version.ToString(3); } }

        // ---------------- Vẽ ----------------
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            int pad = D(32);
            int w = ClientSize.Width, h = ClientSize.Height;

            // logo + tên
            int lg = D(72);
            if (logo != null) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.DrawImage(logo, pad, pad, lg, lg); }
            int tx = pad + lg + D(18);
            string title = stage == 2 ? T("Xong rồi!", "All done!") : stage == 3 ? T("Chưa cài được", "Couldn't install") : T("Mèo Gõ Phím", "Typing Cat");
            Txt(g, title, fTitle, Text1, tx, pad + D(4), w - tx - pad);
            string sub = T("Phiên bản " + Ver + " · bởi nameisminh", "Version " + Ver + " · by nameisminh");
            Txt(g, sub, fSmall, Sub, tx, pad + D(46), w - tx - pad);

            int y = pad + lg + D(22);
            string body;
            if (stage == 0)
                body = T("Chú mèo nhỏ nằm trên bàn phím ở góc màn hình và gõ cùng bạn. App không ghi lại phím bạn gõ, chỉ đếm số phím.",
                         "A little cat that lies on a tiny keyboard in the corner of your screen and types along with you. It never records what you type, it only counts keys.");
            else if (stage == 1) body = T("Đang cài Mèo Gõ Phím…", "Installing Typing Cat…");
            else if (stage == 2)
                body = optOpen ? T("Mèo đã nằm ở góc màn hình. Tìm \"Mèo Gõ Phím\" trong Start Menu để mở lại; muốn gỡ thì vào Settings › Apps.",
                                   "The cat is now in the corner of your screen. Find \"Typing Cat\" in the Start Menu to open it again; to remove it, use Settings › Apps.")
                               : T("Tìm \"Mèo Gõ Phím\" trong Start Menu để mở; muốn gỡ thì vào Settings › Apps.",
                                   "Find \"Typing Cat\" in the Start Menu to open it; to remove it, use Settings › Apps.");
            else body = error;
            y += Txt(g, body, fBody, stage == 3 ? Hex(dark ? "FF8A80" : "C42B1C") : Text1, pad, y, w - 2 * pad) + D(16);

            chkDesktop = chkOpen = lnkLang = Rectangle.Empty;
            if (stage == 0)
            {
                // thẻ thông tin
                var card = new Rectangle(pad, y, w - 2 * pad, D(64));
                using (var path = Round(card, D(8)))
                {
                    using (var b = new SolidBrush(Card)) g.FillPath(b, path);
                    using (var p = new Pen(Border)) g.DrawPath(p, path);
                }
                Txt(g, T("Cài vào", "Install to"), fSemi, Text1, card.X + D(16), card.Y + D(11), card.Width - D(32));
                Txt(g, InstallDir, fSmall, Sub, card.X + D(16), card.Y + D(34), card.Width - D(32));
                y = card.Bottom + D(16);

                chkDesktop = new Rectangle(pad, y, w - 2 * pad, D(26));
                Check(g, chkDesktop, optDesktop, T("Tạo lối tắt ngoài Desktop", "Create a desktop shortcut"), hover == 2);
                chkOpen = new Rectangle(pad, y + D(30), w - 2 * pad, D(26));
                Check(g, chkOpen, optOpen, T("Mở mèo khi cài xong", "Open the cat when done"), hover == 3);

                if (installed != "")
                    Txt(g, T("Máy đã có bản " + installed + ". Cài sẽ thay bằng bản " + Ver + ", thiết lập và thống kê vẫn giữ nguyên.",
                             "Version " + installed + " is installed. It will be replaced by " + Ver + "; your settings and stats are kept."),
                        fSmall, Sub, pad, y + D(64), w - 2 * pad);
            }
            else if (stage == 1)
            {
                // thanh chạy qua lại
                var bar = new Rectangle(pad, y + D(4), w - 2 * pad, D(4));
                using (var b = new SolidBrush(Border)) g.FillRectangle(b, bar);
                float k = (float)((Math.Sin(spin) + 1) / 2);
                int seg = bar.Width / 3, x = bar.X + (int)((bar.Width - seg) * k);
                using (var b = new SolidBrush(Accent)) g.FillRectangle(b, x, bar.Y, seg, bar.Height);
            }

            // nút
            int bh = D(36), bw = D(132), by = h - pad - bh;
            btnMain = btnSecond = Rectangle.Empty;
            string main = null, second = null;
            if (stage == 0) { main = installed != "" ? T("Cập nhật", "Update") : T("Cài đặt", "Install"); second = T("Huỷ", "Cancel"); }
            else if (stage == 2) { main = optOpen ? T("Đóng", "Close") : T("Mở Mèo Gõ Phím", "Open Typing Cat"); second = optOpen ? null : T("Đóng", "Close"); }
            else if (stage == 3) { main = T("Thử lại", "Try again"); second = T("Đóng", "Close"); }
            if (main != null)
            {
                int mw = Math.Max(bw, TextRenderer.MeasureText(main, fButton).Width + D(36));
                btnMain = new Rectangle(w - pad - mw, by, mw, bh);
                Button(g, btnMain, main, true, hover == 0);
            }
            if (second != null)
            {
                int sw = Math.Max(D(100), TextRenderer.MeasureText(second, fButton).Width + D(36));
                btnSecond = new Rectangle(btnMain.X - D(10) - sw, by, sw, bh);
                Button(g, btnSecond, second, false, hover == 1);
            }
            // đổi ngôn ngữ
            if (stage == 0)
            {
                string lang = vi ? "English" : "Tiếng Việt";
                var sz = TextRenderer.MeasureText(lang, fSmall);
                lnkLang = new Rectangle(pad, by + (bh - sz.Height) / 2, sz.Width, sz.Height);
                TextRenderer.DrawText(g, lang, fSmall, lnkLang.Location, hover == 4 ? Accent : Sub, TextFormatFlags.NoPadding);
            }
        }

        int Txt(Graphics g, string s, Font f, Color c, int x, int y, int maxW)
        {
            var flags = TextFormatFlags.WordBreak | TextFormatFlags.NoPadding;
            var sz = TextRenderer.MeasureText(g, s, f, new Size(maxW, int.MaxValue), flags);
            TextRenderer.DrawText(g, s, f, new Rectangle(x, y, maxW, sz.Height), c, flags);
            return sz.Height;
        }

        static GraphicsPath Round(Rectangle r, int rad)
        {
            var p = new GraphicsPath();
            int d = rad * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d - 1, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d - 1, r.Bottom - d - 1, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d - 1, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        void Button(Graphics g, Rectangle r, string s, bool primary, bool hot)
        {
            Color bg = primary ? (hot ? ControlPaint.Dark(Accent, 0.08f) : Accent) : (hot ? (dark ? Hex("2A2A2E") : Hex("EDEDF0")) : Card);
            using (var path = Round(r, D(6)))
            {
                using (var b = new SolidBrush(bg)) g.FillPath(b, path);
                if (!primary) using (var p = new Pen(Border)) g.DrawPath(p, path);
            }
            TextRenderer.DrawText(g, s, fButton, r, primary ? Color.White : Text1, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        void Check(Graphics g, Rectangle r, bool on, string s, bool hot)
        {
            int bx = D(20);
            var box = new Rectangle(r.X, r.Y + (r.Height - bx) / 2, bx, bx);
            using (var path = Round(box, D(4)))
            {
                if (on) using (var b = new SolidBrush(Accent)) g.FillPath(b, path);
                else
                {
                    using (var b = new SolidBrush(Card)) g.FillPath(b, path);
                    using (var p = new Pen(hot ? Accent : Sub, 1.2f * dpi)) g.DrawPath(p, path);
                }
            }
            if (on)
                using (var p = new Pen(Color.White, 2f * dpi) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                    g.DrawLines(p, new[] { new PointF(box.X + bx * 0.25f, box.Y + bx * 0.52f), new PointF(box.X + bx * 0.43f, box.Y + bx * 0.7f), new PointF(box.X + bx * 0.76f, box.Y + bx * 0.32f) });
            TextRenderer.DrawText(g, s, fBody, new Point(box.Right + D(10), r.Y + (r.Height - fBody.Height) / 2), Text1, TextFormatFlags.NoPadding);
        }

        // ---------------- Chuột ----------------
        int Hit(Point p)
        {
            if (btnMain.Contains(p)) return 0;
            if (btnSecond.Contains(p)) return 1;
            if (chkDesktop.Contains(p)) return 2;
            if (chkOpen.Contains(p)) return 3;
            if (lnkLang.Contains(p)) return 4;
            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int h = Hit(e.Location);
            Cursor = h >= 0 ? Cursors.Hand : Cursors.Default;
            if (h != hover) { hover = h; Invalidate(); }
        }

        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); if (hover != -1) { hover = -1; Invalidate(); } }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button != MouseButtons.Left) return;
            switch (Hit(e.Location))
            {
                case 0: MainAction(); break;
                case 1: Close(); break;
                case 2: optDesktop = !optDesktop; Invalidate(); break;
                case 3: optOpen = !optOpen; Invalidate(); break;
                case 4: vi = !vi; UpdateTitle(); Invalidate(); break;
            }
        }

        protected override bool ProcessDialogKey(Keys k)
        {
            if (k == Keys.Enter && stage != 1) { MainAction(); return true; }
            if (k == Keys.Escape && stage != 1) { Close(); return true; }
            return base.ProcessDialogKey(k);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (stage == 1) { e.Cancel = true; return; } // đang cài thì chờ xong
            base.OnFormClosing(e);
        }

        void MainAction()
        {
            if (stage == 0 || stage == 3) StartInstall();
            else if (stage == 2)
            {
                if (!optOpen) OpenCat();
                Close();
            }
        }

        static void OpenCat()
        {
            try { Process.Start(new ProcessStartInfo(InstalledExe) { UseShellExecute = true, WorkingDirectory = InstallDir }); } catch { }
        }

        // ---------------- Cài ----------------
        void StartInstall()
        {
            stage = 1; hover = -1; Cursor = Cursors.Default;
            anim.Start(); Invalidate();
            bool desktop = optDesktop;
            var th = new Thread(delegate()
            {
                string err = Install(desktop);
                BeginInvoke((Action)delegate
                {
                    anim.Stop();
                    if (err == null) { stage = 2; if (optOpen) OpenCat(); }
                    else { stage = 3; error = err; }
                    Invalidate();
                });
            });
            th.IsBackground = true;
            th.Start();
        }

        // Trả về null nếu cài được, ngược lại là lời báo lỗi
        string Install(bool desktop)
        {
            string tmp = Path.Combine(Path.GetTempPath(), "MeoGoPhim-setup-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            try
            {
                Directory.CreateDirectory(tmp);
                string exe = Path.Combine(tmp, "MeoGoPhim.exe");
                using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("app.exe"))
                using (var f = File.Create(exe)) s.CopyTo(f);
                string errFile = Path.Combine(Path.GetTempPath(), "MeoGoPhim-install-error.txt");
                try { File.Delete(errFile); } catch { }
                var psi = new ProcessStartInfo(exe, "--install --silent" + (desktop ? " --desktop" : "")) { UseShellExecute = false, WorkingDirectory = tmp };
                using (var p = Process.Start(psi))
                {
                    if (!p.WaitForExit(120000)) { try { p.Kill(); } catch { } return T("Cài quá lâu nên đã dừng. Hãy thử lại.", "Installing took too long and was stopped. Please try again."); }
                    if (p.ExitCode != 0)
                    {
                        string why = File.Exists(errFile) ? File.ReadAllText(errFile) : "";
                        return T("Có lỗi khi cài: ", "Something went wrong: ") + (why != "" ? why : "exit code " + p.ExitCode);
                    }
                }
                if (!File.Exists(InstalledExe)) return T("Không thấy app sau khi cài. Hãy thử lại.", "The app wasn't found after installing. Please try again.");
                return null;
            }
            catch (Exception ex) { return T("Có lỗi khi cài: ", "Something went wrong: ") + ex.Message; }
            finally
            {
                // dọn thư mục tạm (app vừa chạy ở đây có thể còn tạo thư mục dữ liệu bên cạnh)
                for (int i = 0; i < 10 && Directory.Exists(tmp); i++)
                {
                    try { Directory.Delete(tmp, true); } catch { Thread.Sleep(200); }
                }
            }
        }
    }
}
