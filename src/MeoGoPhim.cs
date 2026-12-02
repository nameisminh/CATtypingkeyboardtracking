// Mèo Gõ Phím — một chú mèo nhỏ ngồi trên desktop và gõ phím cùng bạn.
// Không ghi lại, không lưu, không gửi đi bất kỳ phím nào bạn gõ: chỉ dùng để tạo hoạt ảnh
// và đếm tổng số lần bấm trong ngày.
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

[assembly: System.Reflection.AssemblyTitle("Meo Go Phim")]
[assembly: System.Reflection.AssemblyProduct("Meo Go Phim")]
[assembly: System.Reflection.AssemblyVersion("2.1.0.0")]

namespace MeoGoPhim
{
    // ================= Ngôn ngữ giao diện (VI/EN) =================
    // Mỗi chuỗi giao diện viết thành cặp L.T("tiếng Việt", "English").
    static class L
    {
        public static bool En;

        // "vi" / "en"; để trống thì theo ngôn ngữ của Windows (tiếng Việt → vi, còn lại → en)
        public static string Resolve(string lang)
        {
            if (lang == "vi" || lang == "en") return lang;
            return System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "vi" ? "vi" : "en";
        }
        public static void Set(string lang) { En = Resolve(lang) == "en"; }
        public static string T(string vi, string en) { return En ? en : vi; }

        static readonly System.Globalization.CultureInfo vi = new System.Globalization.CultureInfo("vi-VN"), en = new System.Globalization.CultureInfo("en-US");
        // Định dạng số và ngày theo ngôn ngữ đang chọn (1.234 / 1,234)
        public static System.Globalization.CultureInfo Culture { get { return En ? en : vi; } }
        public static string N(long v) { return v.ToString("N0", Culture); }
    }

    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            // --preview <file.png> [vi|en]
            // --preview <file.png> [vi|en] [chars|kb|png:<ảnh>]
            if (args.Length >= 2 && args[0] == "--preview") { CatForm.ExportPreview(args[1], args.Length >= 3 ? args[2] : null, args.Length >= 4 ? args[3] : null); return; }
            // --settings-shot <file.png> [vi|en] [trang 0-4] [cuộn xuống bao nhiêu px]: chụp cửa sổ Cài đặt với dữ liệu mẫu (để kiểm tra)
            // --menu-shot <file.png> [vi|en]: chụp menu chuột phải (để kiểm tra)
            if (args.Length >= 2 && args[0] == "--menu-shot") { CatForm.ExportMenuShot(args[1], args.Length >= 3 ? args[2] : null, args.Length >= 4 && args[3] == "light"); return; }
            if (args.Length >= 2 && args[0] == "--settings-shot")
            {
                int pg = 0, scroll = 0;
                if (args.Length >= 4) int.TryParse(args[3], out pg);
                if (args.Length >= 5) int.TryParse(args[4], out scroll);
                CatForm.ExportSettingsShot(args[1], args.Length >= 3 ? args[2] : null, pg, scroll, args.Length >= 6 && args[5] == "light");
                return;
            }
            bool relaunched = Array.IndexOf(args, "--relaunch") >= 0;
            using (var mutex = new Mutex(false, "MeoGoPhim_SingleInstance_7f3a"))
            {
                bool got;
                try { got = mutex.WaitOne(relaunched ? 10000 : 0); }
                catch (AbandonedMutexException) { got = true; }
                if (!got) return; // đã có một chú mèo đang chạy
                try
                {
                    // Người dùng đã bật "Chạy với quyền Admin" → tự mở lại với quyền Admin
                    if (!relaunched && !Elevation.IsElevated() && Settings.Load().Admin && Elevation.Relaunch(true)) return;
                    try { Native.SetProcessDPIAware(); } catch { }
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);
                    Application.Run(new CatForm());
                }
                finally { try { mutex.ReleaseMutex(); } catch { } }
            }
        }
    }

    // ================= Quyền Admin =================
    // Game chạy quyền Admin (thường do anti-cheat) sẽ chặn ứng dụng quyền thường nhận phím (Windows UIPI).
    static class Elevation
    {
        public const string TaskName = "MeoGoPhim";

        public static bool IsElevated()
        {
            using (var id = WindowsIdentity.GetCurrent())
                return new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator);
        }

        public static bool Relaunch(bool admin)
        {
            try
            {
                var psi = new ProcessStartInfo(Application.ExecutablePath, "--relaunch") { UseShellExecute = true };
                if (admin) psi.Verb = "runas";
                Process.Start(psi);
                return true;
            }
            catch (Win32Exception) { return false; } // người dùng bấm "No" ở hộp UAC
        }

        public static bool IsProcessElevated(int pid)
        {
            IntPtr p = Native.OpenProcess(0x1000 /*QUERY_LIMITED_INFORMATION*/, false, pid);
            if (p == IntPtr.Zero) return false;
            try
            {
                IntPtr tok;
                if (!Native.OpenProcessToken(p, 0x8 /*TOKEN_QUERY*/, out tok)) return true; // bị từ chối → tiến trình quyền cao
                try
                {
                    int v, r;
                    return Native.GetTokenInformation(tok, 20 /*TokenElevation*/, out v, 4, out r) && v != 0;
                }
                finally { Native.CloseHandle(tok); }
            }
            finally { Native.CloseHandle(p); }
        }

        static int Schtasks(string args)
        {
            try
            {
                var psi = new ProcessStartInfo("schtasks.exe", args) { CreateNoWindow = true, UseShellExecute = false };
                using (var pr = Process.Start(psi)) { pr.WaitForExit(8000); return pr.ExitCode; }
            }
            catch { return -1; }
        }

        public static bool TaskExists() { return Schtasks("/Query /TN " + TaskName) == 0; }
        public static bool DeleteTask() { return Schtasks("/Delete /TN " + TaskName + " /F") == 0; }

        // Tác vụ Task Scheduler chạy quyền cao lúc đăng nhập, không hiện hộp UAC
        public static bool CreateTask()
        {
            string user = SecurityElement.Escape(WindowsIdentity.GetCurrent().Name);
            string exe = SecurityElement.Escape(Application.ExecutablePath);
            string xml =
                "<?xml version=\"1.0\" encoding=\"UTF-16\"?>\r\n" +
                "<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">" +
                "<Triggers><LogonTrigger><Enabled>true</Enabled><UserId>" + user + "</UserId><Delay>PT5S</Delay></LogonTrigger></Triggers>" +
                "<Principals><Principal id=\"Author\"><UserId>" + user + "</UserId><LogonType>InteractiveToken</LogonType><RunLevel>HighestAvailable</RunLevel></Principal></Principals>" +
                "<Settings><MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy><DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>" +
                "<StopIfGoingOnBatteries>false</StopIfGoingOnBatteries><ExecutionTimeLimit>PT0S</ExecutionTimeLimit><Priority>7</Priority></Settings>" +
                "<Actions Context=\"Author\"><Exec><Command>" + exe + "</Command></Exec></Actions></Task>";
            string file = Path.Combine(Path.GetTempPath(), "MeoGoPhim_task.xml");
            try
            {
                File.WriteAllText(file, xml, Encoding.Unicode);
                return Schtasks("/Create /TN " + TaskName + " /XML \"" + file + "\" /F") == 0;
            }
            finally { try { File.Delete(file); } catch { } }
        }
    }

    static class Native
    {
        public delegate IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
        [DllImport("user32.dll", SetLastError = true)] public static extern IntPtr SetWindowsHookEx(int idHook, HookProc fn, IntPtr hMod, uint threadId);
        [DllImport("user32.dll")] public static extern bool UnhookWindowsHookEx(IntPtr hhk);
        [DllImport("user32.dll")] public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr GetModuleHandle(string name);
        [DllImport("user32.dll")] public static extern uint MapVirtualKey(uint code, uint mapType);
        [DllImport("user32.dll")] public static extern bool ReleaseCapture();
        [DllImport("user32.dll")] public static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, IntPtr l);
        [DllImport("user32.dll", ExactSpelling = true, SetLastError = true)]
        public static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref POINT pptDst, ref SIZE psize,
            IntPtr hdcSrc, ref POINT pprSrc, int crKey, ref BLENDFUNCTION pblend, int dwFlags);
        [DllImport("user32.dll")] public static extern IntPtr GetDC(IntPtr h);
        [DllImport("user32.dll")] public static extern int ReleaseDC(IntPtr h, IntPtr dc);
        [DllImport("gdi32.dll")] public static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] public static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] public static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
        [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr obj);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out int pid);
        [DllImport("kernel32.dll", SetLastError = true)] public static extern IntPtr OpenProcess(uint access, bool inherit, int pid);
        [DllImport("advapi32.dll", SetLastError = true)] public static extern bool OpenProcessToken(IntPtr p, uint access, out IntPtr tok);
        [DllImport("advapi32.dll", SetLastError = true)] public static extern bool GetTokenInformation(IntPtr tok, int cls, out int val, int len, out int ret);
        [DllImport("kernel32.dll")] public static extern bool CloseHandle(IntPtr h);
        [DllImport("dwmapi.dll")] public static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int val, int size);
        [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int index);
        [DllImport("user32.dll")] public static extern int SetWindowLong(IntPtr h, int index, int value);

        [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; public POINT(int x, int y) { X = x; Y = y; } }
        [StructLayout(LayoutKind.Sequential)] public struct SIZE { public int CX, CY; public SIZE(int x, int y) { CX = x; CY = y; } }
        [StructLayout(LayoutKind.Sequential, Pack = 1)] public struct BLENDFUNCTION { public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat; }
    }

    // ================= Tiện ích vẽ =================
    static class Gfx
    {
        public static Color C(string hex, int a = 255)
        {
            int v = Convert.ToInt32(hex.TrimStart('#'), 16);
            return Color.FromArgb(a, (v >> 16) & 255, (v >> 8) & 255, v & 255);
        }
        public static GraphicsPath RR(float x, float y, float w, float h, float r)
        {
            var p = new GraphicsPath();
            float d = Math.Min(r * 2, Math.Min(w, h));
            p.AddArc(x, y, d, d, 180, 90);
            p.AddArc(x + w - d, y, d, d, 270, 90);
            p.AddArc(x + w - d, y + h - d, d, d, 0, 90);
            p.AddArc(x, y + h - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
        public static float Clamp(float v, float lo, float hi) { return v < lo ? lo : (v > hi ? hi : v); }
        public static Color Lerp(Color a, Color b, float k)
        {
            k = Clamp(k, 0, 1);
            return Color.FromArgb((int)(a.A + (b.A - a.A) * k), (int)(a.R + (b.R - a.R) * k), (int)(a.G + (b.G - a.G) * k), (int)(a.B + (b.B - a.B) * k));
        }
        public static Color Shade(Color c, float k) { return Color.FromArgb(c.A, (int)Clamp(c.R * k, 0, 255), (int)Clamp(c.G * k, 0, 255), (int)Clamp(c.B * k, 0, 255)); }
        public static Color Tint(Color c, float k) { return Lerp(c, Color.FromArgb(c.A, 255, 255, 255), k); }
        public static Color A(Color c, int a) { return Color.FromArgb(Math.Max(0, Math.Min(255, a)), c.R, c.G, c.B); }
        public static float Lum(Color c) { return (0.299f * c.R + 0.587f * c.G + 0.114f * c.B) / 255f; }
        public static Color Hsv(float h, float s, float v)
        {
            h = (h % 1f + 1f) % 1f * 6f;
            int i = (int)h; float f = h - i;
            float p = v * (1 - s), q = v * (1 - s * f), t = v * (1 - s * (1 - f));
            float r, g, b;
            switch (i)
            {
                case 0: r = v; g = t; b = p; break;
                case 1: r = q; g = v; b = p; break;
                case 2: r = p; g = v; b = t; break;
                case 3: r = p; g = q; b = v; break;
                case 4: r = t; g = p; b = v; break;
                default: r = v; g = p; b = q; break;
            }
            return Color.FromArgb(255, (int)(r * 255), (int)(g * 255), (int)(b * 255));
        }
        public static PointF P(float x, float y) { return new PointF(x, y); }
    }

    // ================= Menu: bảng màu sáng / tối =================
    static class MenuPalette
    {
        public static Color Bg, Hover, Border, Text, TextDim, Arrow, Icon, Field;
        public static readonly Color Check = Color.FromArgb(255, 108, 99, 255), CheckHi = Color.FromArgb(255, 128, 120, 255);
        public static bool Light;
        static MenuPalette() { Apply(false); }
        public static void Apply(bool light)
        {
            Light = light;
            if (light)
            {
                Bg = Color.FromArgb(255, 252, 252, 254); Hover = Color.FromArgb(255, 236, 238, 246); Border = Color.FromArgb(255, 218, 221, 230);
                Text = Color.FromArgb(255, 29, 31, 43); TextDim = Color.FromArgb(255, 128, 133, 150); Arrow = Color.FromArgb(255, 90, 95, 110);
                Icon = Color.FromArgb(255, 70, 74, 90); Field = Color.FromArgb(255, 244, 245, 250);
            }
            else
            {
                Bg = Color.FromArgb(255, 32, 32, 40); Hover = Color.FromArgb(255, 52, 52, 66); Border = Color.FromArgb(255, 58, 58, 72);
                Text = Color.FromArgb(255, 235, 235, 245); TextDim = Color.FromArgb(255, 150, 150, 168); Arrow = Color.FromArgb(255, 200, 200, 215);
                Icon = Color.FromArgb(255, 215, 215, 230); Field = Color.FromArgb(255, 42, 42, 52);
            }
        }
    }

    class DarkColors : ProfessionalColorTable
    {
        static Color Bg { get { return MenuPalette.Bg; } }
        static Color Hover { get { return MenuPalette.Hover; } }
        static Color Border { get { return MenuPalette.Border; } }
        public override Color ToolStripDropDownBackground { get { return Bg; } }
        public override Color ImageMarginGradientBegin { get { return Bg; } }
        public override Color ImageMarginGradientMiddle { get { return Bg; } }
        public override Color ImageMarginGradientEnd { get { return Bg; } }
        public override Color MenuBorder { get { return Border; } }
        public override Color MenuItemBorder { get { return Hover; } }
        public override Color MenuItemSelected { get { return Hover; } }
        public override Color MenuItemSelectedGradientBegin { get { return Hover; } }
        public override Color MenuItemSelectedGradientEnd { get { return Hover; } }
        public override Color MenuItemPressedGradientBegin { get { return Hover; } }
        public override Color MenuItemPressedGradientEnd { get { return Hover; } }
        public override Color SeparatorDark { get { return Border; } }
        public override Color SeparatorLight { get { return Bg; } }
        // mục đang bật: nền tím sau biểu tượng (giao diện sáng dùng tím nhạt để biểu tượng tối vẫn rõ)
        public override Color CheckBackground { get { return MenuPalette.Light ? Color.FromArgb(255, 222, 220, 255) : MenuPalette.Check; } }
        public override Color CheckSelectedBackground { get { return MenuPalette.Light ? Color.FromArgb(255, 206, 203, 255) : MenuPalette.CheckHi; } }
        public override Color CheckPressedBackground { get { return MenuPalette.Light ? Color.FromArgb(255, 206, 203, 255) : MenuPalette.CheckHi; } }
        public override Color ButtonSelectedBorder { get { return Hover; } }
    }
    class DarkRenderer : ToolStripProfessionalRenderer
    {
        public DarkRenderer() : base(new DarkColors()) { RoundedEdges = true; }
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled ? MenuPalette.Text : MenuPalette.TextDim;
            base.OnRenderItemText(e);
        }
        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = MenuPalette.Arrow;
            base.OnRenderArrow(e);
        }
        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = e.ImageRectangle;
            var box = new RectangleF(r.X - 2, r.Y - 2, r.Width + 4, r.Height + 4);
            using (var b = new SolidBrush(MenuPalette.Light ? Color.FromArgb(255, 222, 220, 255) : MenuPalette.Check)) // mục đang bật: nền tím (sáng: tím nhạt)
            using (var p = Gfx.RR(box.X, box.Y, box.Width, box.Height, 4)) g.FillPath(b, p);
            if (e.Item.Image == null)
                using (var pen = new Pen(MenuPalette.Light ? MenuPalette.Check : Color.White, Math.Max(1.6f, r.Width / 8f)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                    g.DrawLines(pen, new[] { Gfx.P(r.X + r.Width * 0.22f, r.Y + r.Height * 0.52f), Gfx.P(r.X + r.Width * 0.42f, r.Y + r.Height * 0.72f), Gfx.P(r.X + r.Width * 0.78f, r.Y + r.Height * 0.3f) });
        }
    }

    // ================= Trạng thái hoạt ảnh =================
    class KeyCap
    {
        public float X, Y, W, H = 8f, Glow;
        public int Accent; // 0 thường, 1 Accent1, 2 Accent2
        public GraphicsPath Shade, Top;
        public float CX { get { return X + W / 2f; } }
        public float CY { get { return Y + H / 2f; } }
    }
    class Paw { public float X, Y, RestX, RestY, TX, TY, Press, MinX, MaxX; }
    class Popup { public string Text; public float X, Y, Age; }
    class Heart { public float X, Y, Age, Drift; }

    class Settings
    {
        public int X = int.MinValue, Y = int.MinValue;
        public float Scale = 1f;
        public const float MinScale = 0.3f, MaxScale = 3f; // kích thước cửa sổ nhân vật: 30% – 300%
        public bool Labels = true, TopMost = true, Admin;
        public int Today; public string Date = "";
        public string Lang = ""; // "vi", "en" hoặc trống (theo Windows)
        public string UiTheme = "dark"; // chủ đề giao diện (Cài đặt + menu): "dark", "light" hoặc "auto" (theo Windows)
        public float LabelSec = 0.8f; // số giây hiện tên phím

        // Nhân vật: ảnh PNG của người dùng
        public string PetName = "", Png1 = "", Png2 = "";
        public bool PngHands = true; public float PngScale = 1f; public string HandCol = "FFE2D0";
        // Bàn phím: "custom" hoặc mã mẫu; bố cục 60 / 65 / 98 / 108 / mac
        public string KbStyleId = KbStyle.All[0].Id, Layout = "60";
        // Cửa sổ: độ đậm (0,2–1), khoá cho chuột bấm xuyên qua, âm thanh
        public float Opacity = 1f; public bool ClickThrough, Sound = true; public int Volume = 70; // âm lượng 0–100
        // Ghim theo màn hình: tên thiết bị + vị trí tương đối trong vùng làm việc (0–1)
        public string ScreenDev = ""; public float RelX = -1, RelY = -1;
        // Mèo nhỏ: mẫu màu hoặc "custom" (lông + sọc), và hiệu ứng: bụi khi chạy, lấp lánh ở phím vừa bấm
        public string CatCol = "trang", CFur = "FFFFFF", CStripe = "A8A8AE";
        public bool FxDust = true, FxSpark = true;
        // Màu tùy chỉnh của bàn phím + chuột
        public string KBody = "2B2D42", KCap = "EDF2F4", KAccent = "EF233C", KPress = "FFD166", KMouse = "EDF2F4";
        public int KGlow, KTexture, KMouseShape;

        static string Hex(string v, string def)
        {
            v = v.TrimStart('#');
            if (v.Length != 6) return def;
            foreach (char ch in v) if (!Uri.IsHexDigit(ch)) return def;
            return v.ToUpperInvariant();
        }
        static int Int(string v, int lo, int hi, int def) { int x; return int.TryParse(v, out x) && x >= lo && x <= hi ? x : def; }

        internal static string Dir { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MeoGoPhim"); } }
        static string FilePath { get { return Path.Combine(Dir, "settings.txt"); } }

        public static Settings Load()
        {
            var s = new Settings();
            try
            {
                if (!File.Exists(FilePath)) return s;
                var inv = System.Globalization.CultureInfo.InvariantCulture;
                foreach (var line in File.ReadAllLines(FilePath))
                {
                    int i = line.IndexOf('='); if (i <= 0) continue;
                    string k = line.Substring(0, i).Trim(), v = line.Substring(i + 1).Trim();
                    switch (k)
                    {
                        case "x": int.TryParse(v, out s.X); break;
                        case "y": int.TryParse(v, out s.Y); break;
                        case "scale": float.TryParse(v, System.Globalization.NumberStyles.Float, inv, out s.Scale); break;
                        case "labels": s.Labels = v == "1"; break;
                        case "topmost": s.TopMost = v == "1"; break;
                        case "today": int.TryParse(v, out s.Today); break;
                        case "date": s.Date = v; break;
                        case "admin": s.Admin = v == "1"; break;
                        case "lang": s.Lang = v; break;
                        case "labelsec": float.TryParse(v, System.Globalization.NumberStyles.Float, inv, out s.LabelSec); break;
                        case "petname": s.PetName = v.Length > 24 ? v.Substring(0, 24) : v; break;
                        case "png1": s.Png1 = v; break;
                        case "png2": s.Png2 = v; break;
                        case "pnghands": s.PngHands = v == "1"; break;
                        case "pngscale": float.TryParse(v, System.Globalization.NumberStyles.Float, inv, out s.PngScale); break;
                        case "handcol": s.HandCol = Hex(v, s.HandCol); break;
                        case "kbstyle": s.KbStyleId = v; break;
                        case "layout": s.Layout = KeyLayout.Valid(v) ? v : "60"; break;
                        case "opacity": float.TryParse(v, System.Globalization.NumberStyles.Float, inv, out s.Opacity); break;
                        case "clickthrough": s.ClickThrough = v == "1"; break;
                        case "sound": s.Sound = v == "1"; break;
                        case "volume": s.Volume = Int(v, 0, 100, 70); break;
                        case "uilight": s.UiTheme = v == "1" ? "light" : "dark"; break; // bản cũ chỉ có bật/tắt sáng
                        case "theme": if (v == "dark" || v == "light" || v == "auto") s.UiTheme = v; break;
                        case "screen": s.ScreenDev = v; break;
                        case "relx": float.TryParse(v, System.Globalization.NumberStyles.Float, inv, out s.RelX); break;
                        case "rely": float.TryParse(v, System.Globalization.NumberStyles.Float, inv, out s.RelY); break;
                        case "catcol": s.CatCol = v; break;
                        case "mc_fur": s.CFur = Hex(v, s.CFur); break;
                        case "mc_stripe": s.CStripe = Hex(v, s.CStripe); break;
                        case "fx_dust": s.FxDust = v == "1"; break;
                        case "fx_spark": s.FxSpark = v == "1"; break;
                        case "k_body": s.KBody = Hex(v, s.KBody); break;
                        case "k_cap": s.KCap = Hex(v, s.KCap); break;
                        case "k_accent": s.KAccent = Hex(v, s.KAccent); break;
                        case "k_press": s.KPress = Hex(v, s.KPress); break;
                        case "k_mouse": s.KMouse = Hex(v, s.KMouse); break;
                        case "k_glow": s.KGlow = Int(v, 0, 2, 0); break;
                        case "k_texture": s.KTexture = Int(v, 0, 3, 0); break;
                        case "k_mouseshape": s.KMouseShape = Int(v, 0, 2, 0); break;
                    }
                }
                if (!(s.Scale >= MinScale && s.Scale <= MaxScale)) s.Scale = 1f;
                if (!(s.PngScale >= 0.5f && s.PngScale <= 1.5f)) s.PngScale = 1f;
                if (!(s.LabelSec >= 0.3f && s.LabelSec <= 10f)) s.LabelSec = 0.8f;
                if (!(s.Opacity >= 0.2f && s.Opacity <= 1f)) s.Opacity = 1f;
            }
            catch { }
            return s;
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Dir);
                var inv = System.Globalization.CultureInfo.InvariantCulture;
                File.WriteAllLines(FilePath, new[] {
                    "x=" + X, "y=" + Y, "scale=" + Scale.ToString(inv),
                    "labels=" + (Labels ? "1" : "0"), "topmost=" + (TopMost ? "1" : "0"),
                    "today=" + Today, "date=" + Date, "admin=" + (Admin ? "1" : "0"), "lang=" + Lang,
                    "labelsec=" + LabelSec.ToString(inv),
                    "petname=" + PetName.Replace("\r", "").Replace("\n", " "), "png1=" + Png1, "png2=" + Png2,
                    "pnghands=" + (PngHands ? "1" : "0"), "pngscale=" + PngScale.ToString(inv), "handcol=" + HandCol, "kbstyle=" + KbStyleId,
                    "layout=" + Layout, "opacity=" + Opacity.ToString(inv), "clickthrough=" + (ClickThrough ? "1" : "0"), "sound=" + (Sound ? "1" : "0"), "volume=" + Volume, "theme=" + UiTheme,
                    "screen=" + ScreenDev, "relx=" + RelX.ToString(inv), "rely=" + RelY.ToString(inv),
                    "catcol=" + CatCol, "mc_fur=" + CFur, "mc_stripe=" + CStripe, "fx_dust=" + (FxDust ? "1" : "0"), "fx_spark=" + (FxSpark ? "1" : "0"),
                    "k_body=" + KBody, "k_cap=" + KCap, "k_accent=" + KAccent, "k_press=" + KPress, "k_mouse=" + KMouse,
                    "k_glow=" + KGlow, "k_texture=" + KTexture, "k_mouseshape=" + KMouseShape });
            }
            catch { }
        }
    }

    // ================= Âm thanh tạo bằng code =================
    static class Sounds
    {
        // Tiếng rừ rừ ~1,4 giây: tiếng ồn trầm (lọc thông thấp) đập theo nhịp 24,5 lần/giây, to dần rồi nhỏ dần
        // volume: 0–100. Âm lượng thật theo tai người không tuyến tính, nên dùng đường cong bình phương.
        public static Stream Purr(int volume)
        {
            double gain = Math.Pow(Math.Max(0, Math.Min(100, volume)) / 100.0, 2) * 1.4;
            const int rate = 22050;
            int n = (int)(rate * 1.4);
            var rnd = new Random(3);
            var pcm = new short[n];
            double lp = 0, lp2 = 0;
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)rate;
                lp += (rnd.NextDouble() * 2 - 1 - lp) * 0.06;   // lọc thông thấp 2 lần cho tiếng trầm
                lp2 += (lp - lp2) * 0.08;
                double beat = Math.Pow(0.5 + 0.5 * Math.Sin(2 * Math.PI * 24.5 * t), 2.2);
                double env = Math.Min(1, t / 0.25) * Math.Min(1, (1.4 - t) / 0.35);
                double breath = 0.75 + 0.25 * Math.Sin(2 * Math.PI * 0.7 * t);
                pcm[i] = (short)Math.Max(-32000, Math.Min(32000, lp2 * beat * env * breath * 90000 * gain));
            }
            var ms = new MemoryStream();
            var w = new BinaryWriter(ms);
            w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + n * 2); w.Write(Encoding.ASCII.GetBytes("WAVE"));
            w.Write(Encoding.ASCII.GetBytes("fmt ")); w.Write(16); w.Write((short)1); w.Write((short)1);
            w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16);
            w.Write(Encoding.ASCII.GetBytes("data")); w.Write(n * 2);
            foreach (short s in pcm) w.Write(s);
            w.Flush();
            ms.Position = 0;
            return ms;
        }
    }

    // ================= Lịch sử số phím từng ngày =================
    // %APPDATA%\MeoGoPhim\history.txt, mỗi dòng "yyyy-MM-dd=số phím". Chỉ lưu con số, không lưu phím nào.
    static class History
    {
        static string FilePath { get { return Path.Combine(Settings.Dir, "history.txt"); } }

        public static Dictionary<string, int> Load()
        {
            var d = new Dictionary<string, int>();
            try
            {
                if (!File.Exists(FilePath)) return d;
                foreach (var line in File.ReadAllLines(FilePath))
                {
                    int i = line.IndexOf('='); if (i <= 0) continue;
                    string k = line.Substring(0, i).Trim();
                    int v; DateTime day;
                    if (int.TryParse(line.Substring(i + 1).Trim(), out v) && v >= 0 &&
                        DateTime.TryParseExact(k, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out day))
                        d[k] = v;
                }
            }
            catch { }
            return d;
        }

        public static void Save(Dictionary<string, int> d)
        {
            try
            {
                Directory.CreateDirectory(Settings.Dir);
                var keys = new List<string>(d.Keys);
                keys.Sort(StringComparer.Ordinal);
                var lines = new List<string>();
                foreach (var k in keys) lines.Add(k + "=" + d[k]);
                File.WriteAllLines(FilePath, lines.ToArray());
            }
            catch { }
        }
    }

    // ================= Cửa sổ mèo =================
    class CatForm : Form
    {
        const float W = 300f, H = 320f;
        float KX { get { return layout.KX; } }
        float KY { get { return layout.KY; } }
        float KW { get { return layout.KW; } }
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string AppName = "MeoGoPhim";

        readonly Settings cfg = Settings.Load();
        readonly Dictionary<string, int> history = History.Load();
        bool countDirty; double nextSave = 60;
        SettingsForm settingsForm;
        KbStyle kb;
        Bitmap pngIdle, pngType;
        volatile bool passwordFocus;   // ô đang gõ là ô mật khẩu (theo UI Automation)
        float angryT, zoomT, clickM;   // thời gian còn giận, còn hiện % phóng to, sáng nút giữa chuột
        float judgeT; double nextJudge = 12; // thỉnh thoảng nheo mắt nhìn đểu khi bạn ngồi yên
        readonly Queue<double> petTimes = new Queue<double>();
        // Mèo trắng nhỏ (khi chưa chọn ảnh): nằm trên bàn phím, chạy tới phím vừa bấm, đuôi vươn tới con chuột
        float catX = 150, catTargetX = 150, catWalk, tapT, tailK;
        int catFacing = -1; bool catWalking;
        CatColors catLook = CatColors.All[0];
        // Hiệu ứng: bụi khi mèo chạy (Kind 0), tia lấp lánh ở phím vừa bấm (Kind 1)
        class Fx { public float X, Y, Age, Life, VX, VY, Size, Spin; public int Kind; public Color Col; }
        readonly List<Fx> fxs = new List<Fx>();
        float dustT;
        float CatY { get { return KY + 16; } }
        System.Media.SoundPlayer purr;
        float nameT;           // thời gian còn hiện bong bóng tên
        float dpi = 1f;
        float S { get { return cfg.Scale * dpi; } }

        Bitmap frame;
        readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
        readonly Stopwatch clock = Stopwatch.StartNew();
        readonly Random rng = new Random();
        double t, lastT, lastInput, nextBlink = 2, nextTwitch = 5;
        float blinkT, happyT, excite, clickL, clickR, lookX, lookY, squash, twitchT;
        float mouseDX, mouseDY;   // độ lệch con chuột trên bàn, đi theo con trỏ thật
        double mouseT = -10;      // lần cuối người dùng di / bấm chuột
        int frameNo; Point lastCursor;

        // Biểu cảm tạm thời của mèo trắng (xem CurrentFace) và các bộ đếm để đoán tình huống
        int mood, forceFace = -1; float moodT;
        float hoverT, loveHeartT, shake, lineKeys;
        readonly Queue<double> keyTimes = new Queue<double>(), backTimes = new Queue<double>();
        void SetMood(int face, float sec) { mood = face; moodT = sec; }
        bool CtrlDown { get { return held.Contains(0x11) || held.Contains(0xA2) || held.Contains(0xA3); } }
        // Khuya (23h – 5h): mèo buồn ngủ sớm hơn
        static bool Night { get { int h = DateTime.Now.Hour; return h >= 23 || h < 5; } }

        KeyLayout layout;
        List<KeyCap> keys { get { return layout.Keys; } }
        Dictionary<int, KeyCap> keyMap { get { return layout.Map; } }
        readonly Paw left = new Paw(), right = new Paw();
        readonly List<Popup> popups = new List<Popup>();
        readonly List<Heart> hearts = new List<Heart>();
        readonly HashSet<int> held = new HashSet<int>();

        IntPtr kbHook = IntPtr.Zero, msHook = IntPtr.Zero;
        Native.HookProc kbProc, msProc; // giữ tham chiếu để GC không thu hồi

        NotifyIcon tray;
        ContextMenuStrip menu;
        ToolStripMenuItem miLabels, miTop, miStartup, miShow, miAdmin;
        ToolStripMenuItem miLang, miLangVi, miLangEn, miExit, miReload, miSettings, miStats, miChar, miLock, miSound;
        readonly bool elevated = Elevation.IsElevated();
        readonly HashSet<int> warnedPids = new HashSet<int>();
        double nextFgCheck; int lastFgPid; bool fgBlocked; string fgName = "";
        Font labelFont, zFont;

        public CatForm()
        {
            L.Set(cfg.Lang);
            Text = L.T("Mèo gõ phím", "Typing Cat");
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = cfg.TopMost;
            using (var g = Graphics.FromHwnd(IntPtr.Zero)) dpi = g.DpiX / 96f;

            labelFont = new Font("Segoe UI", 10f, FontStyle.Bold, GraphicsUnit.Pixel);
            zFont = new Font("Segoe UI", 13f, FontStyle.Bold, GraphicsUnit.Pixel);

            RollDay();

            layout = new KeyLayout(cfg.Layout);
            LoadPngs();
            ResolveLook();
            SetupPaws();
            ApplySize();
            PlaceWindow();
            UI.Dpi = dpi; // thanh trượt trong menu dùng chung cỡ theo DPI
            BuildMenu();

            kbProc = KeyboardHook;
            msProc = MouseHook;
            timer.Interval = 16;
            timer.Tick += OnTick;
        }

        // ---------- Đếm phím theo ngày ----------
        // Sang ngày mới thì cất số phím của ngày cũ vào lịch sử rồi đếm lại từ 0
        void RollDay()
        {
            string today = DateTime.Today.ToString("yyyy-MM-dd");
            if (cfg.Date == today) return;
            bool had = cfg.Date.Length > 0;
            Record();
            cfg.Date = today; cfg.Today = 0;
            if (had) SaveAll();
        }

        void Record()
        {
            if (cfg.Date.Length == 0 || cfg.Today <= 0) return;
            int old; history.TryGetValue(cfg.Date, out old);
            history[cfg.Date] = Math.Max(old, cfg.Today);
        }

        void SaveAll() { Record(); History.Save(history); cfg.Save(); countDirty = false; }

        // Số phím mỗi ngày (gồm cả hôm nay), khoá "yyyy-MM-dd"
        public Dictionary<string, int> DailyCounts()
        {
            var d = new Dictionary<string, int>(history);
            if (cfg.Date.Length > 0 && cfg.Today > 0)
            {
                int old; d.TryGetValue(cfg.Date, out old);
                d[cfg.Date] = Math.Max(old, cfg.Today);
            }
            return d;
        }

        // ---------- Ngoại hình: ảnh nhân vật, bàn phím ----------
        void ResolveLook()
        {
            kb = cfg.KbStyleId == "custom" ? KbStyle.Custom(cfg) : (KbStyle.Find(cfg.KbStyleId) ?? KbStyle.All[0]);
            catLook = cfg.CatCol == "custom" ? CatColors.Custom(cfg.CFur, cfg.CStripe) : (CatColors.Find(cfg.CatCol) ?? CatColors.All[0]);
            if (tray != null)
            {
                var oldIcon = tray.Icon;
                tray.Icon = MakeTrayIcon();
                if (oldIcon != null) oldIcon.Dispose();
                UpdateTrayText();
            }
        }

        void LoadPngs()
        {
            if (pngIdle != null) pngIdle.Dispose();
            if (pngType != null) pngType.Dispose();
            pngIdle = CharArt.LoadImage(cfg.Png1);
            pngType = CharArt.LoadImage(cfg.Png2);
        }

        void LookChanged()
        {
            ResolveLook();
            cfg.Save();
            squash = 1f;
            NotifySettings();
        }

        public KbStyle CurrentKb { get { return kb; } }
        public bool HasPng { get { return pngIdle != null; } }
        public Bitmap PngThumb(int size) { return pngIdle == null ? null : CharArt.Thumb(pngIdle, size); }

        // Ảnh đại diện (icon khay, cửa sổ Cài đặt): ảnh nhân vật, chưa có ảnh thì là dấu chân mèo
        public Bitmap AppImage(int size)
        {
            return pngIdle != null ? CharArt.Thumb(pngIdle, size) : MiniCat.Icon(catLook, size);
        }

        // ---------- Mèo nhỏ: màu + hiệu ứng ----------
        public CatColors CurrentCat { get { return catLook; } }

        public void SetCatColor(string id)
        {
            cfg.CatCol = id;
            LookChanged();
            SpawnHeart();
        }

        // Đổi màu lông / sọc: tự chuyển sang "Tùy chỉnh" (lấy màu mẫu đang dùng làm gốc)
        public void SetCatCustom(bool stripe, Color c)
        {
            if (cfg.CatCol != "custom") { cfg.CFur = Hex(catLook.Fur); cfg.CStripe = Hex(catLook.Stripe); }
            if (stripe) cfg.CStripe = Hex(c); else cfg.CFur = Hex(c);
            cfg.CatCol = "custom";
            LookChanged();
        }

        public void SetFx(bool dust, bool on)
        {
            if (dust) cfg.FxDust = on; else cfg.FxSpark = on;
            cfg.Save();
            NotifySettings();
        }

        // Vẽ cảnh hiện tại (đúng như trên màn hình, kể cả đang gõ / nằm / bong bóng) vừa vào khung dst — cho khung xem trước trong Cài đặt
        public void DrawPreview(Graphics g, Rectangle dst)
        {
            var src = new RectangleF(14, 22, 286, 280);
            float s = Math.Min(dst.Width / src.Width, dst.Height / src.Height);
            var st = g.Save();
            g.TranslateTransform(dst.X + (dst.Width - src.Width * s) / 2, dst.Y + (dst.Height - src.Height * s) / 2);
            g.ScaleTransform(s, s);
            g.TranslateTransform(-src.X, -src.Y);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            DrawScene(g);
            g.Restore(st);
        }
        public string LayoutId { get { return layout.Id; } }

        // ---------- Bố cục bàn phím ----------
        public void SetLayout(string id)
        {
            if (!KeyLayout.Valid(id)) return;
            cfg.Layout = id;
            layout = new KeyLayout(id);
            SetupPaws();
            LookChanged();
            foreach (var k in keys) k.Glow = 0.6f;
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
            if (on && tray != null)
                tray.ShowBalloonTip(5000, L.T("Đã khoá nhân vật", "Character locked"),
                    L.T("Chuột giờ bấm xuyên qua nhân vật. Để mở khoá: chuột phải biểu tượng dưới khay → bỏ chọn \"Khoá\".",
                        "Clicks now pass through the character. To unlock: right-click the tray icon → untick \"Lock\"."), ToolTipIcon.Info);
            NotifySettings();
        }

        void ApplyClickThrough()
        {
            if (!IsHandleCreated) return;
            int ex = Native.GetWindowLong(Handle, -20 /*GWL_EXSTYLE*/);
            ex = cfg.ClickThrough ? ex | 0x20 /*WS_EX_TRANSPARENT*/ : ex & ~0x20;
            Native.SetWindowLong(Handle, -20, ex);
        }

        // ---------- Chủ đề giao diện: tối / sáng / theo Windows ----------
        bool appliedLight;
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
            if (theme != "dark" && theme != "light" && theme != "auto") return;
            cfg.UiTheme = theme;
            cfg.Save();
            ApplyTheme(true);
        }

        // Đổi màu menu chuột phải + cửa sổ Cài đặt theo chủ đề hiện tại
        void ApplyTheme(bool force)
        {
            bool light = LightTheme;
            if (!force && light == appliedLight) return;
            appliedLight = light;
            UI.Apply(light);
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

        public void SetSound(bool on) { cfg.Sound = on; cfg.Save(); if (!on) StopPurr(); NotifySettings(); }

        // Đổi âm lượng: tạo lại tiếng rừ rừ theo mức mới; preview = phát thử một lần (khi thả thanh trượt)
        public void SetVolume(int v, bool preview)
        {
            cfg.Volume = Math.Max(0, Math.Min(100, v));
            if (!preview) return;
            cfg.Save();
            StopPurr();
            if (purr != null) { purr.Dispose(); purr = null; }
            PlayPurr();
            NotifySettings();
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
            Location = new Point(wa.X + (int)(rx * (wa.Width - Width)), wa.Y + (int)(ry * (wa.Height - Height)));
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
            LookChanged();
            foreach (var k in keys) k.Glow = 0.6f;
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
            cfg.KbStyleId = "custom";
            LookChanged();
        }

        public void SetCustomInt(string key, int v)
        {
            switch (key)
            {
                case "k_glow": cfg.KGlow = v; cfg.KbStyleId = "custom"; break;
                case "k_texture": cfg.KTexture = v; cfg.KbStyleId = "custom"; break;
                case "k_mouseshape": cfg.KMouseShape = v; cfg.KbStyleId = "custom"; break;
                default: return;
            }
            LookChanged();
        }

        // ---------- Dùng cho cửa sổ Cài đặt ----------
        public Settings Cfg { get { return cfg; } }
        public float DpiScale { get { return dpi; } }
        public bool Elevated { get { return elevated; } }
        public bool AdminOn { get { return elevated && cfg.Admin; } }
        public bool StartupOn { get { return GetStartup(); } }

        public void SetLabels(bool on) { cfg.Labels = on; cfg.Save(); NotifySettings(); }
        public void SetLabelSeconds(float s) { cfg.LabelSec = (float)Math.Round(Gfx.Clamp(s, 0.3f, 10f), 1); cfg.Save(); NotifySettings(); }
        public void SetTopMost(bool on) { cfg.TopMost = on; TopMost = on; cfg.Save(); NotifySettings(); }
        public void SetCatVisible(bool on) { if (on != Visible) ToggleVisible(); }

        public void OpenSettings(int page)
        {
            if (settingsForm == null || settingsForm.IsDisposed)
            {
                settingsForm = new SettingsForm(this, page);
                settingsForm.Show();
            }
            else
            {
                settingsForm.ShowPage(page);
                if (settingsForm.WindowState == FormWindowState.Minimized) settingsForm.WindowState = FormWindowState.Normal;
                settingsForm.Activate();
            }
        }

        void NotifySettings() { if (settingsForm != null && !settingsForm.IsDisposed) settingsForm.Sync(); }

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= 0x80000 /*WS_EX_LAYERED*/ | 0x80 /*WS_EX_TOOLWINDOW*/;
                if (cfg.ClickThrough) cp.ExStyle |= 0x20; // WS_EX_TRANSPARENT: chuột bấm xuyên qua
                return cp;
            }
        }


        void SetupPaws()
        {
            left.RestX = left.X = 84; left.RestY = left.Y = 236;
            left.MinX = KX + 8; left.MaxX = 162;
            right.RestX = right.X = 124; right.RestY = right.Y = 236;
            right.MinX = 138; right.MaxX = KX + KW - 8;
            catX = catTargetX = ClampCat(catX);
        }

        // Mèo luôn nằm trên bàn phím (cho phép thò ra mép một chút)
        float ClampCat(float x) { return Gfx.Clamp(x, KX + 26, KX + KW - 26); }

        void ApplySize()
        {
            int bw = (int)Math.Ceiling(W * S), bh = (int)Math.Ceiling(H * S);
            Size = new Size(bw, bh);
            if (frame != null) frame.Dispose();
            frame = new Bitmap(bw, bh, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        }

        void PlaceWindow()
        {
            // Ưu tiên màn hình đã ghim (nếu còn cắm), đặt theo vị trí tương đối
            if (cfg.ScreenDev.Length > 0 && cfg.RelX >= 0 && cfg.RelY >= 0)
                foreach (var sc in Screen.AllScreens)
                    if (sc.DeviceName == cfg.ScreenDev)
                    {
                        var wa = sc.WorkingArea;
                        Location = new Point(wa.X + (int)(cfg.RelX * (wa.Width - Width)), wa.Y + (int)(cfg.RelY * (wa.Height - Height)));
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
            var panel = new Panel { BackColor = bg, Size = new Size(UI.D(270), UI.D(54)), Margin = Padding.Empty };
            var pic = new PictureBox { Image = MenuIcon(glyph, icon), Size = new Size(icon, icon), Location = new Point(UI.D(8), UI.D(6)), BackColor = bg, Tag = glyph };
            var lbl = new Label { AutoSize = true, ForeColor = MenuPalette.Text, BackColor = bg, Font = menu.Font, Location = new Point(UI.D(8) + icon + UI.D(10), UI.D(6)) };
            s.BackColor = bg;
            s.TextColor = MenuPalette.Text;
            s.Bounds = new Rectangle(UI.D(8) + icon + UI.D(4), UI.D(26), UI.D(250) - icon, UI.D(26));
            panel.Controls.Add(pic); panel.Controls.Add(lbl); panel.Controls.Add(s);
            if (s == sizeSlider) sizeLabel = lbl; else volLabel = lbl;
            return new ToolStripControlHost(panel) { AutoSize = false, Size = panel.Size, Margin = new Padding(0, 2, 0, 2), BackColor = bg };
        }

        Dictionary<ToolStripMenuItem, string> menuGlyphs;
        ToolStripMenuItem miTheme, miThemeDark, miThemeLight, miThemeAuto;

        // Tô lại menu theo bảng màu hiện tại: nền, chữ, biểu tượng, hàng thanh trượt
        void ApplyMenuTheme()
        {
            MenuPalette.Apply(UI.Light);
            if (menu == null) return;
            int icon = menu.ImageScalingSize.Width;
            foreach (var kv in menuGlyphs) { var old = kv.Key.Image; kv.Key.Image = MenuIcon(kv.Value, icon); if (old != null) old.Dispose(); }
            menu.BackColor = MenuPalette.Bg;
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
            menu.Font = new Font("Segoe UI", 9.5f);
            int icon = (int)(20 * dpi);
            menu.ImageScalingSize = new Size(icon, icon);

            miShow = new ToolStripMenuItem("", null, delegate { ToggleVisible(); });

            miChar = new ToolStripMenuItem("", null, delegate { OpenSettings(SettingsForm.PageCharacter); });

            miLabels = new ToolStripMenuItem("", null, delegate { SetLabels(!cfg.Labels); });

            // Tên ngôn ngữ luôn viết bằng chính ngôn ngữ đó để ai cũng tìm được
            miLang = new ToolStripMenuItem("");
            miLang.DropDown.Renderer = renderer;
            miLangVi = new ToolStripMenuItem("Tiếng Việt", null, delegate { SetLanguage("vi"); });
            miLangEn = new ToolStripMenuItem("English", null, delegate { SetLanguage("en"); });
            miLang.DropDownItems.AddRange(new ToolStripItem[] { miLangVi, miLangEn });

            miTop = new ToolStripMenuItem("", null, delegate { SetTopMost(!cfg.TopMost); });
            miLock = new ToolStripMenuItem("", null, delegate { SetClickThrough(!cfg.ClickThrough); });
            miSound = new ToolStripMenuItem("", null, delegate { SetSound(!cfg.Sound); });
            miStartup = new ToolStripMenuItem("", null, delegate { SetStartup(!GetStartup()); });
            miAdmin = new ToolStripMenuItem("", null, delegate { SetAdmin(!AdminOn); });
            var miCount = new ToolStripMenuItem("") { Enabled = false };
            miSettings = new ToolStripMenuItem("", null, delegate { OpenSettings(0); });
            miSettings.Font = new Font(menu.Font, FontStyle.Bold);
            miStats = new ToolStripMenuItem("", null, delegate { OpenSettings(SettingsForm.PageStats); });
            miReload = new ToolStripMenuItem("", null, delegate { Reload(); });
            miExit = new ToolStripMenuItem("", null, delegate { Close(); });

            // biểu tượng (Segoe Fluent Icons / MDL2) cho từng mục
            miTheme = new ToolStripMenuItem("");
            miTheme.DropDown.Renderer = renderer;
            miThemeDark = new ToolStripMenuItem("", null, delegate { SetUiTheme("dark"); });
            miThemeLight = new ToolStripMenuItem("", null, delegate { SetUiTheme("light"); });
            miThemeAuto = new ToolStripMenuItem("", null, delegate { SetUiTheme("auto"); });
            miTheme.DropDownItems.AddRange(new ToolStripItem[] { miThemeDark, miThemeLight, miThemeAuto });
            miTheme.DropDown.Opened += delegate { RoundCorners(miTheme.DropDown.Handle); };

            menuGlyphs = new Dictionary<ToolStripMenuItem, string> { { miTheme, "" },
                { miCount, "" }, { miSettings, "" }, { miStats, "" }, { miChar, "" },
                { miLang, "" }, { miShow, "" }, { miLabels, "" }, { miTop, "" }, { miLock, "" },
                { miSound, "" }, { miStartup, "" }, { miAdmin, "" }, { miReload, "" }, { miExit, "" } };
            MenuPalette.Apply(LightTheme);
            appliedLight = LightTheme;
            UI.Apply(appliedLight);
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

            menu.Items.AddRange(new ToolStripItem[] { miCount, miSettings, miStats, new ToolStripSeparator(), sizeHost, volHost, new ToolStripSeparator(),
                miChar, miTheme, miLang, new ToolStripSeparator(),
                miShow, miLabels, miTop, miLock, miSound, miStartup, miAdmin, new ToolStripSeparator(), miReload, miExit });
            menu.BackColor = MenuPalette.Bg;
            menu.Opened += delegate { RoundCorners(menu.Handle); };
            miLang.DropDown.Opened += delegate { RoundCorners(miLang.DropDown.Handle); };

            menu.Opening += delegate
            {
                RollDay();
                sizeSlider.Value = ScaleToSlider(cfg.Scale);
                volSlider.Value = cfg.Volume;
                volSlider.Enabled = cfg.Sound;
                miThemeDark.Checked = cfg.UiTheme == "dark";
                miThemeLight.Checked = cfg.UiTheme == "light";
                miThemeAuto.Checked = cfg.UiTheme == "auto";
                miCount.Text = L.T("Hôm nay đã gõ: " + L.N(cfg.Today) + " phím", "Keys typed today: " + L.N(cfg.Today));
                miStartup.Checked = GetStartup();
                miLabels.Checked = cfg.Labels;
                miTop.Checked = cfg.TopMost;
                miLock.Checked = cfg.ClickThrough;
                miSound.Checked = cfg.Sound;
                miAdmin.Checked = AdminOn;
                miShow.Text = Visible ? L.T("Ẩn mèo", "Hide cat") : L.T("Hiện mèo", "Show cat");
                miLangVi.Checked = !L.En;
                miLangEn.Checked = L.En;
            };

            tray = new NotifyIcon();
            tray.Icon = MakeTrayIcon();
            UpdateTrayText();
            tray.ContextMenuStrip = menu;
            tray.Visible = true;
            tray.MouseDoubleClick += delegate { OpenSettings(0); };
            ApplyTexts();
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
            miTop.Text = L.T("Luôn nằm trên cùng", "Always on top");
            miLock.Text = L.T("Khoá (chuột bấm xuyên qua)", "Lock (clicks pass through)");
            miSound.Text = L.T("Âm thanh", "Sound");
            sizeLabel.Text = L.T("Kích thước", "Size");
            miTheme.Text = L.T("Giao diện", "Theme");
            miThemeDark.Text = L.T("Tối", "Dark");
            miThemeLight.Text = L.T("Sáng", "Light");
            miThemeAuto.Text = L.T("Theo Windows", "Follow Windows");
            volLabel.Text = L.T("Âm lượng", "Volume");
            miStartup.Text = L.T("Khởi động cùng Windows", "Start with Windows");
            miAdmin.Text = L.T("Chạy với quyền Admin (nhận phím trong game)", "Run as Admin (catch keys in games)");
            miExit.Text = L.T("Thoát", "Exit");
            miReload.Text = L.T("Tải lại (nạp bản mới)", "Reload (load new build)");
            miSettings.Text = L.T("Cài đặt…", "Settings…");
            miStats.Text = L.T("Thống kê số phím…", "Typing statistics…");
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
        void Reload()
        {
            Unhook();   // bản mới sẽ tự cắm hook; bản cũ nhả ra ngay để chuột/phím không bị giữ
            SavePos();
            SaveAll();  // lưu trước để bản mới đọc đúng số phím
            if (Elevation.Relaunch(false)) Close();
        }

        void Unhook()
        {
            if (kbHook != IntPtr.Zero) { Native.UnhookWindowsHookEx(kbHook); kbHook = IntPtr.Zero; }
            if (msHook != IntPtr.Zero) { Native.UnhookWindowsHookEx(msHook); msHook = IntPtr.Zero; }
        }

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
        static bool GetStartup() { return HasRunKey() || Elevation.TaskExists(); }

        public void SetStartup(bool on)
        {
            if (on)
            {
                // Đang chạy quyền Admin → dùng Task Scheduler để lúc đăng nhập mở thẳng quyền Admin, không hỏi UAC
                if (elevated && cfg.Admin && Elevation.CreateTask()) SetRunKey(false);
                else SetRunKey(true);
            }
            else
            {
                SetRunKey(false);
                if (Elevation.TaskExists() && !Elevation.DeleteTask())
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
                tray.ShowBalloonTip(8000, L.T("Mèo không nghe được phím trong " + fgName, "The cat can't hear keys in " + fgName),
                    L.T(fgName + " đang chạy quyền Admin. Chuột phải vào mèo → \"Chạy với quyền Admin (nhận phím trong game)\".",
                        fgName + " is running as Admin. Right-click the cat → \"Run as Admin (catch keys in games)\"."),
                    ToolTipIcon.Info);
        }

        Icon MakeTrayIcon()
        {
            using (var bmp = AppImage(32))
                return Icon.FromHandle(bmp.GetHicon());
        }

        // ---------- Vòng đời ----------
        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            IntPtr mod = Native.GetModuleHandle(null);
            kbHook = Native.SetWindowsHookEx(13 /*WH_KEYBOARD_LL*/, kbProc, mod, 0);
            msHook = Native.SetWindowsHookEx(14 /*WH_MOUSE_LL*/, msProc, mod, 0);
            lastT = clock.Elapsed.TotalSeconds;
            lastInput = lastT;
            squash = 1f;
            ApplyClickThrough();
            Render();
            timer.Start();
            SystemEvents.DisplaySettingsChanged += OnDisplayChanged;
            SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
            // Theo dõi ô đang gõ có phải ô mật khẩu không (chạy nền vì đăng ký UI Automation có thể chậm)
            ThreadPool.QueueUserWorkItem(delegate
            {
                try { System.Windows.Automation.Automation.AddAutomationFocusChangedEventHandler(OnFocusChanged); } catch { }
            });
        }

        void OnFocusChanged(object sender, System.Windows.Automation.AutomationFocusChangedEventArgs e)
        {
            bool pw = false;
            try
            {
                var el = sender as System.Windows.Automation.AutomationElement;
                pw = el != null && el.Current.IsPassword;
            }
            catch { }
            passwordFocus = pw;
        }

        // Cắm / rút / đổi độ phân giải màn hình: đặt lại nhân vật đúng màn hình đã ghim
        void OnDisplayChanged(object sender, EventArgs e)
        {
            if (IsDisposed) return;
            BeginInvoke((Action)delegate { PlaceWindow(); Render(); NotifySettings(); });
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // Gỡ hook TRƯỚC TIÊN: còn hook mà luồng giao diện bận dọn dẹp thì chuột/phím cả máy bị khựng
            Unhook();
            timer.Stop();
            SystemEvents.DisplaySettingsChanged -= OnDisplayChanged;
            SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
            // Không gọi Automation.RemoveAllEventHandlers(): lệnh này có thể treo vài giây; tiến trình thoát là tự gỡ
            if (settingsForm != null && !settingsForm.IsDisposed) settingsForm.Close();
            SavePos();
            SaveAll();
            if (tray != null) { tray.Visible = false; tray.Dispose(); }
            base.OnFormClosing(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                var before = Location;
                Native.ReleaseCapture();
                Native.SendMessage(Handle, 0xA1 /*WM_NCLBUTTONDOWN*/, (IntPtr)2 /*HTCAPTION*/, IntPtr.Zero);
                if (Location == before) Pet();
                else { SavePos(); }
            }
            else if (e.Button == MouseButtons.Right)
            {
                menu.Show(Cursor.Position);
            }
        }

        // Vuốt mèo: vui, thả tim, kêu rừ rừ. Bấm dồn dập (5 lần trong 2,5 giây) thì mèo giận.
        void Pet()
        {
            lastInput = t;
            squash = 1f;
            petTimes.Enqueue(t);
            while (petTimes.Count > 0 && t - petTimes.Peek() > 2.5) petTimes.Dequeue();
            if (petTimes.Count >= 5)
            {
                angryT = 2.5f; happyT = 0;
                petTimes.Clear();
                StopPurr();
                return;
            }
            if (angryT > 0) return; // đang giận thì không vui ngay
            happyT = 1.1f;
            if (cfg.PetName.Length > 0) nameT = 1.8f; // hiện tên nhân vật trên đầu
            for (int i = 0; i < 2; i++) SpawnHeart();
            PlayPurr();
        }

        void PlayPurr()
        {
            if (!cfg.Sound) return;
            try
            {
                if (purr == null) purr = new System.Media.SoundPlayer(Sounds.Purr(cfg.Volume));
                purr.Stop();
                purr.Play();
            }
            catch { }
        }
        void StopPurr() { try { if (purr != null) purr.Stop(); } catch { } }

        void SpawnHeart()
        {
            if (pngIdle != null) { SpawnHeart(150, 66); return; }
            var hd = MiniCat.Head(catX, CatY, catFacing);
            SpawnHeart(hd.X, hd.Y - 8);
        }
        void SpawnHeart(float cx, float cy)
        {
            var h = new Heart();
            h.X = cx + (float)(rng.NextDouble() * 70 - 35);
            h.Y = cy + (float)(rng.NextDouble() * 10);
            h.Drift = (float)(rng.NextDouble() * 16 - 8);
            h.Age = -(float)(rng.NextDouble() * 0.25);
            hearts.Add(h);
        }

        // ---------- Hook bàn phím / chuột ----------
        IntPtr KeyboardHook(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                int msg = wParam.ToInt32();
                int vk = Marshal.ReadInt32(lParam);          // KBDLLHOOKSTRUCT.vkCode
                int flags = Marshal.ReadInt32(lParam, 8);    // KBDLLHOOKSTRUCT.flags
                bool down = msg == 0x100 || msg == 0x104;
                if (vk == 0xE7) // VK_PACKET: bộ gõ (Unikey, EVKey…) gửi chữ có dấu, mã chữ nằm ở trường scanCode
                {
                    if (down) OnTypedChar((char)Marshal.ReadInt32(lParam, 4));
                }
                else if (vk == 0x08 && (flags & 0x10) != 0) { } // Backspace do bộ gõ tự gửi để xoá chữ cũ: bỏ qua
                else if (down)
                {
                    if (held.Add(vk)) OnKey(vk); // bỏ qua lặp phím khi giữ
                }
                else if (msg == 0x101 || msg == 0x105) held.Remove(vk);
            }
            return Native.CallNextHookEx(kbHook, nCode, wParam, lParam);
        }

        IntPtr MouseHook(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                int msg = wParam.ToInt32();
                if (msg == 0x201) OnClick(true);
                else if (msg == 0x204) OnClick(false);
                else if (msg == 0x207) { clickM = 1f; mouseT = t; } // nút giữa
                else if (msg == 0x20A && WheelZoom((short)(Marshal.ReadInt32(lParam, 8) >> 16))) return (IntPtr)1;
            }
            return Native.CallNextHookEx(msHook, nCode, wParam, lParam);
        }

        // Giữ Ctrl + lăn chuột trên nhân vật để phóng to / thu nhỏ (30% – 300%)
        bool WheelZoom(int delta)
        {
            if (cfg.ClickThrough || !Visible || delta == 0) return false;
            bool ctrl = held.Contains(0x11) || held.Contains(0xA2) || held.Contains(0xA3);
            if (!ctrl || !Bounds.Contains(Cursor.Position)) return false;
            float s = (float)Math.Round(cfg.Scale + (delta > 0 ? 0.1f : -0.1f), 1);
            SetScale(s);
            zoomT = 1.2f;
            return true; // nuốt sự kiện để cửa sổ bên dưới không bị phóng theo
        }

        void OnKey(int vk)
        {
            bool wasAsleep = Sleeping;
            lastInput = t;
            if (passwordFocus)
            {
                // Ô mật khẩu: mèo che mắt; không sáng phím, không hiện tên phím, chỉ cộng vào tổng số phím
                RollDay();
                cfg.Today++;
                countDirty = true;
                return;
            }
            excite = 1f;
            ReactToKey(vk, wasAsleep);
            KeyCap cap;
            if (!keyMap.TryGetValue(vk, out cap)) cap = keys[vk % keys.Count];
            cap.Glow = 1f;

            // mèo quay đầu về phía phím rồi chạy tới, đặt chân trước lên đúng phím
            float dxKey = cap.CX - catX;
            if (Math.Abs(dxKey) > 18) catFacing = dxKey < 0 ? -1 : 1;
            catTargetX = ClampCat(cap.CX + catFacing * MiniCat.FrontPawX);
            tapT = 0.22f;
            if (cfg.FxSpark) SpawnSparks(cap.CX, cap.CY);

            Paw p = cap.CX < 150 ? left : right;
            p.TX = Gfx.Clamp(cap.CX, p.MinX, p.MaxX);
            p.TY = cap.CY - 1f;
            p.Press = 0.13f;

            if (cfg.Labels)
            {
                var pop = new Popup();
                pop.Text = KeyName(vk); pop.X = cap.CX; pop.Y = cap.Y - 6;
                popups.Add(pop);
                if (popups.Count > 6) popups.RemoveAt(0);
            }

            RollDay();
            cfg.Today++;
            countDirty = true;
            if (cfg.Today % 100 == 0) { SpawnHeart(); SaveAll(); }
        }

        // Biểu cảm theo phím vừa bấm
        void ReactToKey(int vk, bool wasAsleep)
        {
            hoverT = 0;
            if (wasAsleep) { SetMood(MiniCat.FaceSurprised, 1.2f); return; } // đang ngủ bị đánh thức: giật mình
            bool ctrl = CtrlDown;
            if (ctrl && vk == 'S') { SetMood(MiniCat.FaceSmug, 1.8f); return; }                     // lưu bài: tự hào
            if (ctrl && (vk == 'C' || vk == 'V')) { SetMood(MiniCat.FaceWink, 1.0f); return; }    // chép / dán: nháy mắt
            if (ctrl && vk == 'Z') { SetMood(MiniCat.FaceNervous, 1.2f); return; }                 // hoàn tác: toát mồ hôi
            if (vk == 0x1B) { SetMood(MiniCat.FaceSurprised, 0.8f); return; }                      // Esc: giật mình
            if (vk == 0x0D)
            {
                // Enter sau một dòng dài: hài lòng
                if (lineKeys >= 25) SetMood(MiniCat.FaceSmug, 1.2f);
                lineKeys = 0;
                return;
            }
            lineKeys++;

            // xoá liên tục: lo lắng
            if (vk == 0x08 || vk == 0x2E)
            {
                backTimes.Enqueue(t);
                while (backTimes.Count > 0 && t - backTimes.Peek() > 2) backTimes.Dequeue();
                if (backTimes.Count >= 5) { SetMood(MiniCat.FaceNervous, 1.5f); return; }
            }
            // gõ nhanh (≥ 9 phím trong 1,5 giây): mắt sao, hát nghêu ngao
            keyTimes.Enqueue(t);
            while (keyTimes.Count > 0 && t - keyTimes.Peek() > 1.5) keyTimes.Dequeue();
            if (keyTimes.Count >= 9 && (moodT <= 0 || mood == MiniCat.FaceExcited)) SetMood(MiniCat.FaceExcited, 0.9f);
        }

        // Chữ có dấu do bộ gõ tiếng Việt gửi tới. Người dùng không bấm thêm phím nào,
        // nên không đếm; chỉ thay nhãn của phím vừa bấm (vd "S" → "Á") bằng chữ thật.
        void OnTypedChar(char ch)
        {
            if (!cfg.Labels || passwordFocus || char.IsControl(ch) || char.IsWhiteSpace(ch)) return;
            string s = char.ToUpperInvariant(ch).ToString();
            if (popups.Count > 0 && popups[popups.Count - 1].Age < 0.4f)
            {
                var last = popups[popups.Count - 1];
                last.Text = s;
                last.Age = 0; // hiện lại từ đầu, nảy nhẹ
                return;
            }
            var pop = new Popup();
            pop.Text = s; pop.X = KX + KW / 2; pop.Y = KY - 6;
            popups.Add(pop);
            if (popups.Count > 6) popups.RemoveAt(0);
        }

        void OnClick(bool isLeft)
        {
            if (Sleeping) SetMood(MiniCat.FaceSurprised, 1.2f);
            lastInput = t;
            if (isLeft) clickL = 1f; else clickR = 1f;
            mouseT = t; // bấm chuột: tay trái đặt lên chuột (xem Step)
        }

        static string KeyName(int vk)
        {
            switch (vk)
            {
                case 0x20: return "Space";
                case 0x0D: return "Enter";
                case 0x08: return "⌫";
                case 0x09: return "Tab";
                case 0x1B: return "Esc";
                case 0x14: return "Caps";
                case 0x2E: return "Del";
                case 0x10: case 0xA0: case 0xA1: return "Shift";
                case 0x11: case 0xA2: case 0xA3: return "Ctrl";
                case 0x12: case 0xA4: case 0xA5: return "Alt";
                case 0x5B: case 0x5C: return "Win";
                case 0x25: return "←";
                case 0x26: return "↑";
                case 0x27: return "→";
                case 0x28: return "↓";
            }
            if (vk >= 0x70 && vk <= 0x87) return "F" + (vk - 0x6F);
            if (vk >= 0x60 && vk <= 0x69) return ((char)('0' + vk - 0x60)).ToString();
            if ((vk >= 0x30 && vk <= 0x39) || (vk >= 0x41 && vk <= 0x5A)) return ((char)vk).ToString();
            uint ch = Native.MapVirtualKey((uint)vk, 2) & 0x7FFF;
            if (ch > 32) return ((char)ch).ToString();
            return ((Keys)vk).ToString();
        }

        // ---------- Hoạt ảnh ----------
        void OnTick(object sender, EventArgs e)
        {
            double now = clock.Elapsed.TotalSeconds;
            float dt = (float)Math.Min(0.1, now - lastT);
            lastT = now; t = now;
            bool busy = Step(dt);
            if (t > nextFgCheck) { nextFgCheck = t + 1; bool was = fgBlocked; CheckForeground(); if (was != fgBlocked) busy = true; }
            if (countDirty && t > nextSave) { nextSave = t + 60; SaveAll(); } // lưu số phím mỗi phút, phòng khi tắt máy đột ngột
            frameNo++;
            if (!Visible) return;
            if (busy || frameNo % 3 == 0) Render();
        }

        bool Step(float dt)
        {
            bool busy = false;
            // Con chuột trên bàn đi theo vị trí con trỏ trên màn hình
            Point cur = Cursor.Position;
            if (cur != lastCursor)
            {
                // lắc chuột thật mạnh: mèo chóng mặt
                float mv = (float)Math.Sqrt((cur.X - lastCursor.X) * (double)(cur.X - lastCursor.X) + (cur.Y - lastCursor.Y) * (double)(cur.Y - lastCursor.Y));
                if (mv < 600) shake += mv;
                lastCursor = cur; mouseT = t; busy = true;
            }
            shake *= (float)Math.Exp(-dt * 3);
            if (shake > 2200 * dpi && !Sleeping && pngIdle == null) { shake = 0; SetMood(MiniCat.FaceDizzy, 2.2f); }
            if (moodT > 0) { moodT -= dt; busy = true; }

            // chuột đậu trên đầu mèo: tò mò rồi mắt trái tim, thả tim
            if (pngIdle == null && Visible && !Sleeping)
            {
                var hd = MiniCat.Head(catX, CatY, catFacing);
                float hx0 = Left + hd.X * S - cur.X, hy0 = Top + (hd.Y + 4) * S - cur.Y;
                if (hx0 * hx0 + hy0 * hy0 < 26 * S * 26 * S) hoverT += dt; else hoverT = 0;
            }
            else hoverT = 0;
            if (hoverT > 0) busy = true;
            if (hoverT > 1.6f && moodT <= 0 && angryT <= 0 && happyT <= 0)
            {
                loveHeartT -= dt;
                if (loveHeartT <= 0) { SpawnHeart(); loveHeartT = 0.9f; }
            }
            else loveHeartT = 0;
            Rectangle vs = SystemInformation.VirtualScreen;
            float mtx = ((cur.X - vs.X) / (float)Math.Max(1, vs.Width) - 0.5f) * 18f;
            float mty = ((cur.Y - vs.Y) / (float)Math.Max(1, vs.Height) - 0.5f) * 10f;
            float mk = Math.Min(1f, dt * 14f);
            mouseDX += (mtx - mouseDX) * mk; mouseDY += (mty - mouseDY) * mk;
            bool usingMouse = t - mouseT < 0.9 && !Sleeping; // đang di/bấm chuột: tay trái cầm chuột, ngừng thì rút tay về

            // Mèo trắng: chạy tới phím vừa bấm; dùng chuột thì quay lưng về phía chuột và vươn đuôi ra
            if (pngIdle == null)
            {
                float d = catTargetX - catX;
                catWalking = Math.Abs(d) > 0.6f;
                if (catWalking)
                {
                    catX += Math.Sign(d) * Math.Min(Math.Abs(d), dt * (90 + Math.Abs(d) * 6));
                    catWalk += dt * 4.5f;
                    busy = true;
                    // bụi bay sau chân sau
                    dustT -= dt;
                    if (cfg.FxDust && dustT <= 0)
                    {
                        dustT = 0.06f;
                        var foot = MiniCat.World(catX, CatY, catFacing, 26, -1);
                        fxs.Add(new Fx { Kind = 0, X = foot.X, Y = foot.Y, Life = 0.45f, VX = -Math.Sign(d) * (14 + (float)rng.NextDouble() * 16),
                            VY = -6 - (float)rng.NextDouble() * 10, Size = 3 + (float)rng.NextDouble() * 2, Col = Gfx.C("D9DCE4") });
                    }
                }
                float mx = Desk.MouseX + mouseDX;
                if (usingMouse && !catWalking && tapT <= 0) catFacing = mx < catX ? 1 : -1;
                float tailGoal = usingMouse ? 1f : 0f;
                if (Math.Abs(tailK - tailGoal) > 0.001f) { tailK = tailGoal > tailK ? Math.Min(1, tailK + dt * 5f) : Math.Max(0, tailK - dt * 3f); busy = true; }
                if (tapT > 0) { tapT -= dt; busy = true; }
            }

            foreach (var p in new[] { left, right })
            {
                float gx, gy;
                if (p.Press > 0) { p.Press -= dt; gx = p.TX; gy = p.TY; busy = true; }
                else if (p == left && usingMouse) { gx = Desk.MouseX + mouseDX; gy = Desk.MouseY - 5 + mouseDY; busy = true; }
                else { gx = p.RestX; gy = p.RestY; }
                float k = Math.Min(1f, dt * 32f);
                p.X += (gx - p.X) * k; p.Y += (gy - p.Y) * k;
                if (Math.Abs(gx - p.X) + Math.Abs(gy - p.Y) > 0.3f) busy = true;
            }
            foreach (var c in keys) if (c.Glow > 0) { c.Glow = Math.Max(0, c.Glow - dt * 4f); busy = true; }
            for (int i = popups.Count - 1; i >= 0; i--) { popups[i].Age += dt; if (popups[i].Age > cfg.LabelSec) popups.RemoveAt(i); }
            for (int i = hearts.Count - 1; i >= 0; i--) { hearts[i].Age += dt; if (hearts[i].Age > 1.4f) hearts.RemoveAt(i); }
            for (int i = fxs.Count - 1; i >= 0; i--)
            {
                var e = fxs[i];
                e.Age += dt; e.X += e.VX * dt; e.Y += e.VY * dt;
                if (e.Kind == 1) { e.VY += 120 * dt; e.VX *= 1 - dt * 2; } // tia lấp lánh: bắn lên rồi rơi
                if (e.Age > e.Life) fxs.RemoveAt(i);
            }
            if (popups.Count > 0 || hearts.Count > 0 || fxs.Count > 0) busy = true;

            if (t > nextBlink) { blinkT = 0.15f; nextBlink = t + 2 + rng.NextDouble() * 4; }
            if (t > nextTwitch) { twitchT = 0.35f; nextTwitch = t + 4 + rng.NextDouble() * 8; }
            if (blinkT > 0) { blinkT -= dt; busy = true; }
            if (twitchT > 0) { twitchT -= dt; busy = true; }
            if (happyT > 0) { happyT -= dt; busy = true; }
            if (nameT > 0) { nameT -= dt; busy = true; }
            if (squash > 0) { squash = Math.Max(0, squash - dt * 2.2f); busy = true; }
            if (clickL > 0) { clickL = Math.Max(0, clickL - dt * 6); busy = true; }
            if (clickR > 0) { clickR = Math.Max(0, clickR - dt * 6); busy = true; }
            if (clickM > 0) { clickM = Math.Max(0, clickM - dt * 6); busy = true; }
            if (angryT > 0) { angryT -= dt; busy = true; }
            if (t > nextJudge)
            {
                nextJudge = t + 14 + rng.NextDouble() * 16;
                if (t - lastInput > 3 && !Sleeping) judgeT = 1.8f;
            }
            if (judgeT > 0) { judgeT -= dt; busy = true; }
            if (zoomT > 0) { zoomT -= dt; busy = true; }
            if (Dozy) busy = true; // gật gù
            excite = Math.Max(0, excite - dt * 1.5f);

            // Mắt dõi theo con trỏ chuột
            float hx = Left + 150 * S, hy = Top + 128 * S;
            float dx = cur.X - hx, dy = cur.Y - hy;
            float len = (float)Math.Sqrt(dx * dx + dy * dy) + 0.001f;
            float reach = Math.Min(len / (220f * S), 1f);
            float tx = dx / len * reach * 5f, ty = dy / len * reach * 4.5f;
            float kk = Math.Min(1f, dt * 10f);
            lookX += (tx - lookX) * kk; lookY += (ty - lookY) * kk;
            return busy;
        }

        bool Sleeping { get { return t - lastInput > (Night ? 30 : 45); } }
        bool Dozy { get { double idle = t - lastInput; return idle > (Night ? 10 : 22) && !Sleeping; } } // buồn ngủ: lim dim, gật gù

        // ================= Vẽ =================
        void Render()
        {
            if (frame == null) return;
            using (var g = Graphics.FromImage(frame))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.TextRenderingHint = TextRenderingHint.AntiAlias;
                g.ScaleTransform(S, S);
                DrawScene(g);
            }
            Present();
        }

        void DrawScene(Graphics g)
        {
            float tt = (float)t;
            if (squash > 0)
            {
                float k = (float)Math.Sin(squash * Math.PI * 3) * squash * 0.05f;
                g.TranslateTransform(150, 290); g.ScaleTransform(1 + k, 1 - k); g.TranslateTransform(-150, -290);
            }

            // bóng đổ mềm
            for (int i = 0; i < 4; i++)
                using (var b = new SolidBrush(Color.FromArgb(14, 0, 0, 0)))
                    g.FillEllipse(b, 46 + i * 6, 278 + i * 1.5f, 236 - i * 12, 18 - i * 3);

            if (pngIdle != null) DrawPngCharacter(g, tt);

            Desk.Paint(g, kb, layout, tt, clickL, clickR, clickM, mouseDX, mouseDY);
            if (pngIdle == null) DrawMiniCat(g, tt);
            DrawArms(g);
            DrawFx(g);
            DrawPopups(g);
            DrawHearts(g);
            if (Sleeping) DrawZzz(g, tt);
            if (zoomT > 0) DrawBubble(g, Math.Round(cfg.Scale * 100) + "%", Gfx.C("9AD0FF"), Math.Min(1f, zoomT / 0.3f));
            else if (fgBlocked) DrawBubble(g, L.T("Cần quyền Admin để nghe phím", "Needs Admin to hear keys"), Gfx.C("FFD36B"), 1f);
            else if (nameT > 0) DrawBubble(g, cfg.PetName, Gfx.C("FF9EC0"), Math.Min(1f, nameT / 0.3f));
        }

        // Bàn phím + chuột kiểu pixel: vẽ ở nửa độ phân giải, không khử răng cưa, rồi phóng to giữ ô vuông sắc nét
        const int DeskPixel = 2;
        Bitmap deskBmp;
        void PaintDeskPixel(Graphics g, float tt)
        {
            int bw = (int)(W / DeskPixel), bh = (int)(H / DeskPixel);
            if (deskBmp == null) deskBmp = new Bitmap(bw, bh, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using (var dg = Graphics.FromImage(deskBmp))
            {
                dg.Clear(Color.Transparent);
                dg.SmoothingMode = SmoothingMode.None;
                dg.PixelOffsetMode = PixelOffsetMode.Half;
                dg.ScaleTransform(1f / DeskPixel, 1f / DeskPixel);
                Desk.Paint(dg, kb, layout, tt, clickL, clickR, clickM, mouseDX, mouseDY);
            }
            var st = g.Save();
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(deskBmp, new RectangleF(0, 0, W, H), new RectangleF(0, 0, bw, bh), GraphicsUnit.Pixel);
            g.Restore(st);
        }

        // Mèo trắng nhỏ: đuôi (vươn tới chuột khi đang dùng chuột) rồi thân, mặt theo cảm xúc
        void DrawMiniCat(Graphics g, float tt)
        {
            int eyes = CurrentFace();
            float hop = catWalking ? -Math.Abs((float)Math.Sin(catWalk * Math.PI * 2)) * 2.5f : 0;
            float breath = (float)(0.5 + 0.5 * Math.Sin(tt * (Sleeping ? 1.6 : 2.4))) * 1.2f;
            float y = CatY + hop;
            MiniCat.DrawTail(g, catLook, catX, y, catFacing, tailK, Desk.MouseX + mouseDX, Desk.MouseY - 4 + mouseDY, tt);
            MiniCat.DrawBody(g, catLook, catX, y, catFacing, eyes, catWalking, catWalk, Gfx.Clamp(tapT / 0.22f, 0, 1),
                passwordFocus, breath, lookX, lookY, tt);
        }

        // Chọn biểu cảm theo tình huống, cái nào quan trọng hơn đứng trước
        int CurrentFace()
        {
            if (forceFace >= 0) return forceFace;
            if (angryT > 0) return MiniCat.FaceAngry;                 // bị vuốt dồn dập
            if (happyT > 0) return MiniCat.FaceHappy;                 // được vuốt, đủ mốc 100 phím
            if (moodT > 0) return mood;                               // phản ứng với phím tắt, gõ nhanh, lắc chuột…
            if (fgBlocked) return MiniCat.FaceSad;                    // không nghe được phím trong app quyền Admin
            if (Sleeping) return MiniCat.FaceSleep;
            if (hoverT > 1.6f) return MiniCat.FaceLove;               // để chuột trên đầu lâu: mắt trái tim
            if (hoverT > 0.2f) return MiniCat.FaceCurious;            // chuột vừa lại gần đầu
            if (Dozy) return MiniCat.FaceSleepy;
            if (blinkT > 0) return MiniCat.FaceBlink;
            if (judgeT > 0) return MiniCat.FaceJudge;                 // ngồi không lâu: nhìn khinh khỉnh
            return MiniCat.FaceNormal;
        }

        // Tia lấp lánh nhiều màu bắn lên từ phím vừa bấm
        void SpawnSparks(float x, float y)
        {
            float hue = (float)rng.NextDouble();
            fxs.Add(new Fx { Kind = 2, X = x, Y = y, Life = 0.35f, Col = Gfx.Hsv(hue, 0.5f, 1f) }); // vòng sáng lan ra từ phím
            for (int i = 0; i < 6; i++)
            {
                double a = -Math.PI / 2 + (rng.NextDouble() - 0.5) * 2.4;
                float sp = 80 + (float)rng.NextDouble() * 60;
                fxs.Add(new Fx { Kind = 1, X = x, Y = y - 4, Life = 0.7f, VX = (float)Math.Cos(a) * sp, VY = (float)Math.Sin(a) * sp,
                    Size = 4.5f + (float)rng.NextDouble() * 2.5f, Spin = (float)rng.NextDouble() * 6,
                    Col = Gfx.Hsv(hue + i * 0.12f, 0.6f, 1f) });
            }
            if (fxs.Count > 80) fxs.RemoveRange(0, fxs.Count - 80);
        }

        void DrawFx(Graphics g)
        {
            foreach (var e in fxs)
            {
                float k = e.Age / e.Life, a = 1 - k;
                if (e.Kind == 0)
                {
                    // bụi: vòng tròn mờ, to dần rồi tan
                    float r = e.Size * (1 + k * 1.6f);
                    using (var b = new SolidBrush(Gfx.A(e.Col, (int)(200 * a)))) g.FillEllipse(b, e.X - r, e.Y - r, 2 * r, 2 * r);
                    using (var p = new Pen(Gfx.A(Gfx.C("9EA3B0"), (int)(200 * a)), 1.2f)) g.DrawEllipse(p, e.X - r, e.Y - r, 2 * r, 2 * r);
                }
                else if (e.Kind == 2)
                {
                    float r = 5 + k * 16;
                    using (var p = new Pen(Gfx.A(e.Col, (int)(230 * a)), 2.5f * a + 0.5f)) g.DrawEllipse(p, e.X - r, e.Y - r * 0.7f, 2 * r, 1.4f * r);
                }
                else
                {
                    // ngôi sao 4 cánh xoay nhẹ, viền tối cho nổi trên phím sáng
                    float r = e.Size * (1 - k * 0.4f), rot = e.Spin + e.Age * 5;
                    var pts = new PointF[8];
                    for (int i = 0; i < 8; i++)
                    {
                        float rr = i % 2 == 0 ? r : r * 0.38f;
                        double an = rot + i * Math.PI / 4;
                        pts[i] = new PointF(e.X + (float)Math.Cos(an) * rr, e.Y + (float)Math.Sin(an) * rr);
                    }
                    using (var b = new SolidBrush(Gfx.A(e.Col, (int)(255 * a)))) g.FillPolygon(b, pts);
                    using (var p = new Pen(Gfx.A(Gfx.Shade(e.Col, 0.55f), (int)(200 * a)), 0.9f)) g.DrawPolygon(p, pts);
                }
            }
        }

        // Nhân vật từ ảnh PNG của người dùng: nhún nhẹ khi thở, hơi chúi xuống khi gõ
        void DrawPngCharacter(Graphics g, float tt)
        {
            var img = pngType != null && excite > 0.25f ? pngType : pngIdle;
            float baseY = KY + 26;
            if (img == null)
            {
                using (var pen = new Pen(Color.FromArgb(170, 255, 255, 255), 2f) { DashStyle = DashStyle.Dash })
                using (var b = new SolidBrush(Color.FromArgb(120, 30, 30, 40)))
                using (var path = Gfx.RR(80, 90, 140, 130, 18))
                {
                    g.FillPath(b, path);
                    g.DrawPath(pen, path);
                }
                using (var b = new SolidBrush(Color.FromArgb(230, 255, 255, 255)))
                using (var f = new Font("Segoe UI", 11f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    g.DrawString(L.T("Chọn ảnh PNG\ntrong Cài đặt → Nhân vật", "Pick a PNG in\nSettings → Character"), f, b, new RectangleF(84, 94, 132, 122), fmt);
                return;
            }
            float s = Math.Min(232f / img.Width, 236f / img.Height) * cfg.PngScale;
            s = Math.Min(s, (baseY - 4) / img.Height);
            float w = img.Width * s, h = img.Height * s;
            float bob = (float)Math.Sin(tt * 2.2) * (Sleeping ? 0.8f : 1.6f) + excite * 2.5f;
            var oldMode = g.InterpolationMode;
            g.InterpolationMode = InterpolationMode.HighQualityBilinear;
            if (Sleeping)
            {
                using (var ia = new System.Drawing.Imaging.ImageAttributes())
                {
                    var cm = new System.Drawing.Imaging.ColorMatrix { Matrix00 = 0.8f, Matrix11 = 0.8f, Matrix22 = 0.85f, Matrix33 = 1f, Matrix44 = 1f };
                    ia.SetColorMatrix(cm);
                    g.DrawImage(img, new[] { Gfx.P(150 - w / 2, baseY - h + bob), Gfx.P(150 + w / 2, baseY - h + bob), Gfx.P(150 - w / 2, baseY + bob) },
                        new RectangleF(0, 0, img.Width, img.Height), GraphicsUnit.Pixel, ia);
                }
            }
            else g.DrawImage(img, 150 - w / 2, baseY - h + bob, w, h);
            g.InterpolationMode = oldMode;
        }

        // Bong bóng chữ trên đầu (nhắc quyền Admin, tên nhân vật)
        void DrawBubble(Graphics g, string msg, Color fg, float alpha)
        {
            if (string.IsNullOrEmpty(msg)) return;
            var fmt = StringFormat.GenericTypographic;
            SizeF ts = g.MeasureString(msg, labelFont, 400, fmt);
            float w = ts.Width + 16, h = 18, x = 150 - w / 2, y = 22;
            int a = (int)(255 * Gfx.Clamp(alpha, 0, 1));
            Color bg = Gfx.C("2A2A35");
            using (var b = new SolidBrush(Color.FromArgb(70 * a / 255, 0, 0, 0))) using (var p = Gfx.RR(x, y + 2, w, h, 9)) g.FillPath(b, p);
            using (var b = new SolidBrush(Gfx.A(bg, a)))
            {
                using (var p = Gfx.RR(x, y, w, h, 9)) g.FillPath(b, p);
                g.FillPolygon(b, new[] { Gfx.P(144, y + h - 0.5f), Gfx.P(156, y + h - 0.5f), Gfx.P(150, y + h + 6) });
            }
            using (var b = new SolidBrush(Gfx.A(fg, a))) g.DrawString(msg, labelFont, b, x + 8, y + (h - ts.Height) / 2 - 0.5f, fmt);
        }

        // Hai bàn tay nhỏ gõ phím / cầm chuột (đi kèm nhân vật ảnh)
        void DrawArms(Graphics g)
        {
            if (pngIdle == null || !cfg.PngHands) return;
            Color hand = Gfx.C(cfg.HandCol);
            using (var rim = new Pen(Gfx.Lum(hand) > 0.5f ? Gfx.A(Gfx.Shade(hand, 0.55f), 200) : Color.FromArgb(150, 255, 255, 255), 2f))
            using (var b = new SolidBrush(hand))
            using (var hi = new SolidBrush(Color.FromArgb(90, 255, 255, 255)))
                foreach (var pw in new[] { left, right })
                {
                    g.FillEllipse(b, pw.X - 12, pw.Y - 8.5f, 24, 17);
                    g.DrawEllipse(rim, pw.X - 12, pw.Y - 8.5f, 24, 17);
                    g.FillEllipse(hi, pw.X - 7, pw.Y - 6, 8, 4);
                }
        }

        void DrawPopups(Graphics g)
        {
            var fmt = StringFormat.GenericTypographic;
            foreach (var p in popups)
            {
                // Hiện đủ cfg.LabelSec giây: bay lên chậm dần rồi mờ đi ở đoạn cuối
                float dur = cfg.LabelSec, fade = Math.Min(0.35f, dur * 0.5f);
                float a = Gfx.Clamp((dur - p.Age) / fade, 0, 1);
                float pop = Math.Min(1f, p.Age / 0.08f);
                float y = p.Y - 22f * (1f - (float)Math.Exp(-p.Age * 3.5f)) - 10;
                // nhãn hình keycap trắng nhỏ
                SizeF ts = g.MeasureString(p.Text, labelFont, 200, fmt);
                float h = 17, w = Math.Max(h, ts.Width + 10);
                float x = Gfx.Clamp(p.X - w / 2, 6, W - 6 - w);
                var state = g.Save();
                g.TranslateTransform(x + w / 2, y + h / 2);
                float sc = 0.7f + 0.3f * pop;
                g.ScaleTransform(sc, sc);
                using (var b = new SolidBrush(Color.FromArgb((int)(50 * a), 0, 0, 0)))
                using (var path = Gfx.RR(-w / 2, -h / 2 + 3f, w, h, 4)) g.FillPath(b, path);
                using (var b = new SolidBrush(Color.FromArgb((int)(255 * a), 0xC4, 0xC8, 0xD0)))
                using (var path = Gfx.RR(-w / 2, -h / 2 + 1.8f, w, h, 4)) g.FillPath(b, path);
                using (var b = new SolidBrush(Color.FromArgb((int)(255 * a), 0xFB, 0xFB, 0xFC)))
                using (var pen = new Pen(Color.FromArgb((int)(220 * a), 0xA8, 0xAD, 0xB6), 0.9f))
                using (var path = Gfx.RR(-w / 2, -h / 2, w, h, 4))
                {
                    g.FillPath(b, path);
                    g.DrawPath(pen, path);
                }
                using (var b = new SolidBrush(Color.FromArgb((int)(255 * a), 0x2A, 0x2B, 0x33)))
                    g.DrawString(p.Text, labelFont, b, -ts.Width / 2, -ts.Height / 2 - 0.5f, fmt);
                g.Restore(state);
            }
        }

        void DrawHearts(Graphics g)
        {
            foreach (var h in hearts)
            {
                if (h.Age < 0) continue;
                float a = h.Age < 0.2f ? h.Age / 0.2f : 1f - (h.Age - 0.2f) / 1.2f;
                float x = h.X + h.Drift * h.Age + (float)Math.Sin(h.Age * 6) * 3;
                float y = h.Y - h.Age * 34;
                DrawHeart(g, x, y, 13, Color.FromArgb((int)(255 * Math.Max(0, a)), 240, 98, 120));
            }
        }

        static void DrawHeart(Graphics g, float cx, float cy, float s, Color col)
        {
            using (var path = new GraphicsPath())
            {
                path.AddBezier(cx, cy + s * 0.35f, cx - s * 0.9f, cy - s * 0.25f, cx - s * 0.45f, cy - s * 0.85f, cx, cy - s * 0.35f);
                path.AddBezier(cx, cy - s * 0.35f, cx + s * 0.45f, cy - s * 0.85f, cx + s * 0.9f, cy - s * 0.25f, cx, cy + s * 0.35f);
                path.CloseFigure();
                using (var b = new SolidBrush(col)) g.FillPath(b, path);
                using (var b = new SolidBrush(Color.FromArgb(col.A * 2 / 3, 255, 255, 255))) g.FillEllipse(b, cx - s * 0.42f, cy - s * 0.5f, s * 0.22f, s * 0.16f);
            }
        }

        void DrawZzz(Graphics g, float tt)
        {
            for (int i = 0; i < 3; i++)
            {
                float ph = (tt * 0.45f + i / 3f) % 1f;
                float a = (float)Math.Sin(ph * Math.PI);
                float x = 206 + ph * 26, y = 86 - ph * 44;
                if (pngIdle == null) { var hd = MiniCat.Head(catX, CatY, catFacing); x = hd.X + 12 + ph * 22; y = hd.Y - 6 - ph * 36; } // Zzz bay lên từ đầu mèo
                var st = g.Save();
                g.TranslateTransform(x, y);
                g.ScaleTransform(0.6f + ph * 0.7f, 0.6f + ph * 0.7f);
                using (var b = new SolidBrush(Color.FromArgb((int)(210 * a), kb.Neon ? kb.Accent2 : Gfx.C("7C8CE6"))))
                    g.DrawString("z", zFont, b, 0, 0);
                g.Restore(st);
            }
        }

        void Present()
        {
            IntPtr screenDc = Native.GetDC(IntPtr.Zero);
            IntPtr memDc = Native.CreateCompatibleDC(screenDc);
            IntPtr hBmp = IntPtr.Zero, old = IntPtr.Zero;
            try
            {
                hBmp = frame.GetHbitmap(Color.FromArgb(0));
                old = Native.SelectObject(memDc, hBmp);
                var size = new Native.SIZE(frame.Width, frame.Height);
                var src = new Native.POINT(0, 0);
                var dst = new Native.POINT(Left, Top);
                var blend = new Native.BLENDFUNCTION { BlendOp = 0, BlendFlags = 0, SourceConstantAlpha = (byte)(255 * Gfx.Clamp(cfg.Opacity, 0.2f, 1f)), AlphaFormat = 1 };
                Native.UpdateLayeredWindow(Handle, screenDc, ref dst, ref size, memDc, ref src, 0, ref blend, 2 /*ULW_ALPHA*/);
            }
            finally
            {
                if (hBmp != IntPtr.Zero) { Native.SelectObject(memDc, old); Native.DeleteObject(hBmp); }
                Native.DeleteDC(memDc);
                Native.ReleaseDC(IntPtr.Zero, screenDc);
            }
        }

        // ---------- Xuất ảnh xem trước (dùng để kiểm tra) ----------
        // mode: null hoặc "kb" = các mẫu bàn phím (chưa có ảnh nhân vật), "png:<file>" = thử nhân vật ảnh
        // (chỉ thay đổi trong bộ nhớ, không lưu thiết lập)
        public static void ExportPreview(string path, string lang, string mode = null)
        {
            var f = new CatForm();
            if (lang != null) L.Set(lang);
            bool png = mode != null && mode.StartsWith("png:");
            if (mode == "breeds")
            {
                // tất cả loại mèo, phóng to
                f.cfg.Png1 = ""; f.LoadPngs(); f.layout = new KeyLayout("60"); f.SetupPaws();
                f.catFacing = -1; f.catX = 150; f.tapT = 0; f.tailK = 0; f.catWalking = false; f.t = 100; f.lastInput = 100;
                const int cw = 210, ch = 170;
                int nb = CatColors.All.Length;
                using (var sheet = new Bitmap(cw * 4, ch * ((nb + 3) / 4)))
                using (var g = Graphics.FromImage(sheet))
                using (var font = new Font("Segoe UI", 13f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (var tb = new SolidBrush(Gfx.C("40444F")))
                {
                    g.Clear(Gfx.C("EEF1F6"));
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = TextRenderingHint.AntiAlias;
                    for (int i = 0; i < nb; i++)
                    {
                        f.catLook = CatColors.All[i];
                        var st = g.Save();
                        g.TranslateTransform((i % 4) * cw, (i / 4) * ch);
                        g.DrawString(f.catLook.DisplayName, font, tb, 8, 6);
                        g.TranslateTransform(cw / 2, ch - 22);
                        g.ScaleTransform(2.5f, 2.5f);
                        g.TranslateTransform(-f.catX + 6, -f.CatY);
                        f.DrawMiniCat(g, 100.3f);
                        g.Restore(st);
                    }
                    sheet.Save(path);
                }
                f.tray.Visible = false; f.tray.Dispose();
                return;
            }
            if (mode == "faces")
            {
                // tất cả biểu cảm của mèo trắng, phóng to 3 lần
                f.cfg.Png1 = ""; f.LoadPngs(); f.layout = new KeyLayout("60"); f.SetupPaws(); f.ResolveLook();
                f.catFacing = -1; f.catX = 150; f.tapT = 0; f.tailK = 0; f.catWalking = false; f.t = 100; f.lastInput = 100;
                string[] names = { "Bình thường", "Chớp mắt", "Vui", "Giận", "Khinh khỉnh", "Buồn ngủ", "Ngủ", "Gõ nhanh",
                    "Giật mình", "Lo lắng", "Yêu", "Chóng mặt", "Tự hào", "Nháy mắt", "Tò mò", "Buồn" };
                const int cw = 210, ch = 190;
                using (var sheet = new Bitmap(cw * 4, ch * 4))
                using (var g = Graphics.FromImage(sheet))
                using (var font = new Font("Segoe UI", 13f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (var tb = new SolidBrush(Gfx.C("40444F")))
                {
                    g.Clear(Gfx.C("EEF1F6"));
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = TextRenderingHint.AntiAlias;
                    for (int i = 0; i < MiniCat.FaceCount; i++)
                    {
                        f.forceFace = i;
                        var st = g.Save();
                        g.TranslateTransform((i % 4) * cw, (i / 4) * ch);
                        g.DrawString(names[i], font, tb, 8, 6);
                        g.TranslateTransform(cw / 2, ch - 20);
                        g.ScaleTransform(2.6f, 2.6f);
                        g.TranslateTransform(-f.catX + 6, -f.CatY);
                        f.DrawMiniCat(g, 100.3f + i * 0.07f);
                        g.Restore(st);
                    }
                    sheet.Save(path);
                }
                f.tray.Visible = false; f.tray.Dispose();
                return;
            }
            if (mode == "cat")
            {
                // 6 trạng thái của mèo trắng: gõ J, đang chạy, đuôi cầm chuột, vui, giận, ngủ
                f.cfg.Png1 = ""; f.LoadPngs(); f.cfg.PetName = "";
                f.cfg.KbStyleId = KbStyle.All[0].Id; f.layout = new KeyLayout("60"); f.SetupPaws(); f.ResolveLook();
                using (var sheet = new Bitmap((int)W * 3, (int)H * 2))
                using (var g = Graphics.FromImage(sheet))
                {
                    g.Clear(Gfx.C("EEF1F6"));
                    for (int i = 0; i < 6; i++)
                    {
                        f.t = 100; f.lastInput = 100; f.mouseT = -10; f.happyT = 0; f.angryT = 0; f.tapT = 0; f.tailK = 0; f.catWalking = false;
                        f.popups.Clear(); f.hearts.Clear(); f.fxs.Clear(); foreach (var k in f.keys) k.Glow = 0;
                        f.cfg.CatCol = CatColors.All[i % CatColors.All.Length].Id; f.ResolveLook();
                        var kc = f.keyMap[i == 1 ? 'A' : 'J'];
                        f.catFacing = i == 1 ? -1 : 1;
                        f.catX = f.ClampCat(kc.CX + f.catFacing * MiniCat.FrontPawX);
                        if (i == 0)
                        {
                            kc.Glow = 1; f.tapT = 0.2f; f.popups.Add(new Popup { Text = "J", X = kc.CX, Y = kc.Y - 6, Age = 0.15f });
                            f.SpawnSparks(kc.CX, kc.CY);
                            foreach (var e in f.fxs) { e.Age = 0.2f; e.X += e.VX * 0.25f; e.Y += e.VY * 0.25f; }
                        }
                        if (i == 1)
                        {
                            f.catX += 30; f.catWalking = true; f.catWalk = 0.2f;
                            for (int j = 0; j < 4; j++)
                            {
                                var foot = MiniCat.World(f.catX, f.CatY, f.catFacing, 26, -1);
                                f.fxs.Add(new Fx { Kind = 0, X = foot.X + 7 * j, Y = foot.Y - 3 * j, Life = 0.45f, Age = 0.1f * j, Size = 3.5f, Col = Gfx.C("D9DCE4") });
                            }
                        }
                        if (i == 2) { f.mouseT = 100; f.tailK = 1; f.clickL = 1; }
                        if (i == 3) { f.happyT = 1; f.SpawnHeart(); f.SpawnHeart(); foreach (var h in f.hearts) h.Age = 0.4f; }
                        if (i == 4) f.angryT = 2;
                        if (i == 5) f.lastInput = 0;
                        var st = g.Save();
                        g.TranslateTransform((i % 3) * W, (i / 3) * H);
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        g.TextRenderingHint = TextRenderingHint.AntiAlias;
                        f.DrawScene(g);
                        g.Restore(st);
                        f.clickL = 0;
                    }
                    sheet.Save(path);
                }
                f.tray.Visible = false; f.tray.Dispose();
                return;
            }
            string[] kbx = mode != null && mode.StartsWith("kbx:") ? mode.Split(':') : null; // "kbx:<bố cục>:<mẫu>": một ô
            if (kbx != null && kbx.Length >= 3)
            {
                f.cfg.Png1 = ""; f.LoadPngs();
                f.cfg.KbStyleId = kbx[2];
                f.layout = new KeyLayout(kbx[1]); f.SetupPaws(); f.ResolveLook();
                f.t = 100.0; f.lastInput = 100.0;
                var key = f.keyMap['K']; key.Glow = 1f; f.right.X = key.CX; f.right.Y = key.CY;
                f.left.X = f.left.RestX; f.left.Y = f.left.RestY;
                using (var one = new Bitmap((int)W * 2, (int)H * 2))
                using (var g1 = Graphics.FromImage(one))
                {
                    g1.Clear(Gfx.C("EEF1F6"));
                    g1.SmoothingMode = SmoothingMode.AntiAlias;
                    g1.TextRenderingHint = TextRenderingHint.AntiAlias;
                    g1.ScaleTransform(2, 2);
                    f.DrawScene(g1);
                    one.Save(path);
                }
                f.tray.Visible = false; f.tray.Dispose();
                return;
            }
            f.cfg.Png1 = png ? mode.Substring(4) : "";
            f.cfg.Png2 = "";
            f.LoadPngs();
            int n = png ? 2 : KbStyle.All.Length;
            int cols = png ? 2 : 5, rows = (n + cols - 1) / cols;
            using (var sheet = new Bitmap((int)W * cols, (int)H * rows))
            using (var g = Graphics.FromImage(sheet))
            {
                g.Clear(Gfx.C("8A93A6"));
                for (int i = 0; i < n; i++)
                {
                    f.cfg.PetName = "";
                    f.angryT = 0; f.happyT = 0; f.passwordFocus = false; f.clickL = f.clickR = f.clickM = 0;
                    f.t = 100.0; f.lastInput = 100.0;
                    if (png) { f.cfg.KbStyleId = KbStyle.All[0].Id; f.cfg.PetName = "Mochi"; f.cfg.PngHands = true; }
                    else { f.cfg.KbStyleId = KbStyle.All[i].Id; f.cfg.PngHands = true; }
                    f.ResolveLook();
                    f.fgBlocked = !png && i == n - 1; // minh hoạ bong bóng nhắc quyền Admin
                    f.nameT = png && i == 0 ? 1f : 0f;
                    var kc = f.keyMap['J']; // tay phải gõ phím, tay trái đặt trên chuột
                    kc.Glow = 1f; f.right.X = kc.CX; f.right.Y = kc.CY;
                    // ô lẻ: minh hoạ tay trái đang cầm chuột; ô chẵn: tay trái nghỉ
                    if (i % 2 == 1) { f.left.X = Desk.MouseX; f.left.Y = Desk.MouseY - 5; } else { f.left.X = f.left.RestX; f.left.Y = f.left.RestY; }
                    var pop = new Popup { Text = "J", X = kc.CX, Y = kc.Y - 6, Age = 0.15f };
                    f.popups.Clear(); if (!f.passwordFocus) f.popups.Add(pop);
                    var st = g.Save();
                    g.TranslateTransform((i % cols) * W, (i / cols) * H);
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = TextRenderingHint.AntiAlias;
                    f.DrawScene(g);
                    g.Restore(st);
                }
                sheet.Save(path);
            }
            f.tray.Visible = false;
            f.tray.Dispose();
        }

        // Chụp cửa sổ Cài đặt với dữ liệu mẫu (chỉ trong bộ nhớ, không ghi đè dữ liệu thật)
        public static void ExportMenuShot(string path, string lang, bool light = false)
        {
            try { Native.SetProcessDPIAware(); } catch { }
            Application.EnableVisualStyles();
            var f = new CatForm();
            if (lang != null) { L.Set(lang); f.ApplyTexts(); }
            f.cfg.UiTheme = light ? "light" : "dark"; // chỉ trong bộ nhớ, không lưu
            f.ApplyTheme(true);
            f.menu.Show(new Point(20, 20));
            Application.DoEvents();
            using (var bmp = new Bitmap(f.menu.Width, f.menu.Height))
            {
                f.menu.DrawToBitmap(bmp, new Rectangle(0, 0, bmp.Width, bmp.Height));
                bmp.Save(path);
            }
            f.menu.Close();
            f.tray.Visible = false;
            f.tray.Dispose();
        }

        public static void ExportSettingsShot(string path, string lang, int page, int scroll = 0, bool light = false)
        {
            try { Native.SetProcessDPIAware(); } catch { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            var f = new CatForm();
            if (lang != null) L.Set(lang);
            var rnd = new Random(7);
            f.history.Clear();
            for (int i = 1; i < 75; i++)
                if (rnd.Next(6) > 0) f.history[DateTime.Today.AddDays(-i).ToString("yyyy-MM-dd")] = rnd.Next(300, 9000);
            f.cfg.Date = DateTime.Today.ToString("yyyy-MM-dd");
            f.cfg.Today = 2468;
            f.cfg.UiTheme = light ? "light" : "dark";
            var sf = new SettingsForm(f, page) { StartPosition = FormStartPosition.Manual, Location = new Point(-6000, -6000), ShowInTaskbar = false };
            sf.Show();
            Application.DoEvents();
            sf.Sync();
            if (scroll > 0) sf.ScrollCurrent(scroll);
            Application.DoEvents();
            using (var bmp = new Bitmap(sf.Width, sf.Height))
            {
                sf.DrawToBitmap(bmp, new Rectangle(0, 0, sf.Width, sf.Height));
                bmp.Save(path);
            }
            sf.Dispose();
            f.tray.Visible = false;
            f.tray.Dispose();
        }
    }
}
