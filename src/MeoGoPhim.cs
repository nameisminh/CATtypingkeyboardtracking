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
[assembly: System.Reflection.AssemblyCompany("nameisminh")]
[assembly: System.Reflection.AssemblyCopyright("Copyright (c) 2026 nameisminh · github.com/nameisminh/typingkeyboardtracking")]
[assembly: System.Reflection.AssemblyVersion("3.1.1.0")]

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
            // --task-on / --task-off: được gọi kèm quyền Admin để bật / tắt khởi động với quyền Admin
            if (args.Length >= 1 && (args[0] == "--task-on" || args[0] == "--task-off"))
            {
                bool ok = args[0] == "--task-on" ? Elevation.CreateTask() : Elevation.DeleteTask();
                Environment.Exit(ok ? 0 : 1);
                return;
            }
            if (args.Length >= 1 && (args[0] == "--install" || args[0] == "--uninstall"))
            {
                L.Set(Settings.Load().Lang);
                try { Native.SetProcessDPIAware(); } catch { }
                Application.EnableVisualStyles();
                if (args[0] == "--install") Installer.Install(); else Installer.Uninstall();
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
                    Installer.RefreshVersion(); // sau khi tự cập nhật: sửa số phiên bản trong Settings › Apps
                    var cf = new CatForm();
                    cf.Shown += delegate { if (!cf.Cfg.Welcomed) cf.BeginInvoke((Action)cf.OpenWelcome); cf.StartUpdateChecks(); cf.ShowWhatsNewIfUpdated(); cf.TrimMemorySoon(); };
                    // trình cài / gỡ cài đặt báo bản đang chạy thoát
                    using (var quit = new EventWaitHandle(false, EventResetMode.AutoReset, Installer.QuitEventName))
                    {
                        ThreadPool.RegisterWaitForSingleObject(quit, delegate { try { cf.BeginInvoke((Action)cf.Close); } catch { } }, null, -1, true);
                        Application.Run(cf);
                    }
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

        // Chạy chính exe với quyền Admin (hiện hộp UAC) để tạo / xoá tác vụ khởi động, chờ xong
        public static bool RunElevatedTask(bool create)
        {
            try
            {
                var psi = new ProcessStartInfo(Application.ExecutablePath, create ? "--task-on" : "--task-off") { UseShellExecute = true, Verb = "runas" };
                using (var pr = Process.Start(psi)) { if (pr != null) pr.WaitForExit(20000); }
            }
            catch (Win32Exception) { return false; } // bấm No ở hộp UAC
            catch { }
            return TaskExists() == create;
        }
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
        [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr h);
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
        [StructLayout(LayoutKind.Sequential)]
        public struct BITMAPINFOHEADER
        {
            public int biSize, biWidth, biHeight; public short biPlanes, biBitCount;
            public int biCompression, biSizeImage, biXPelsPerMeter, biYPelsPerMeter, biClrUsed, biClrImportant;
        }
        [DllImport("gdi32.dll")] public static extern IntPtr CreateDIBSection(IntPtr dc, ref BITMAPINFOHEADER bmi, uint usage, out IntPtr bits, IntPtr section, uint offset);
        [DllImport("kernel32.dll")] public static extern bool SetProcessWorkingSetSize(IntPtr proc, IntPtr min, IntPtr max);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
        [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out RECT r);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr hWnd, StringBuilder name, int max);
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
        public static readonly Color Check = Color.FromArgb(255, 0x3D, 0x74, 0xE8), CheckHi = Color.FromArgb(255, 0x56, 0x87, 0xF0);
        public static bool Light;
        static MenuPalette() { Apply(false); }
        public static void Apply(bool light)
        {
            Light = light;
            if (light)
            {
                Bg = Color.FromArgb(255, 252, 252, 253); Hover = Color.FromArgb(255, 236, 236, 241); Border = Color.FromArgb(255, 224, 224, 229);
                Text = Color.FromArgb(255, 29, 29, 31); TextDim = Color.FromArgb(255, 110, 110, 115); Arrow = Color.FromArgb(255, 66, 66, 69);
                Icon = Color.FromArgb(255, 66, 66, 69); Field = Color.FromArgb(255, 245, 245, 247);
            }
            else
            {
                Bg = Color.FromArgb(255, 28, 28, 30); Hover = Color.FromArgb(255, 44, 44, 48); Border = Color.FromArgb(255, 50, 50, 55);
                Text = Color.FromArgb(255, 245, 245, 247); TextDim = Color.FromArgb(255, 161, 161, 166); Arrow = Color.FromArgb(255, 209, 209, 214);
                Icon = Color.FromArgb(255, 220, 220, 225); Field = Color.FromArgb(255, 37, 37, 40);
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
        public override Color CheckBackground { get { return MenuPalette.Light ? Color.FromArgb(255, 220, 230, 251) : MenuPalette.Check; } }
        public override Color CheckSelectedBackground { get { return MenuPalette.Light ? Color.FromArgb(255, 201, 215, 247) : MenuPalette.CheckHi; } }
        public override Color CheckPressedBackground { get { return MenuPalette.Light ? Color.FromArgb(255, 201, 215, 247) : MenuPalette.CheckHi; } }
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
            using (var b = new SolidBrush(MenuPalette.Light ? Color.FromArgb(255, 220, 230, 251) : MenuPalette.Check)) // mục đang bật: nền tím (sáng: tím nhạt)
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
        public bool AutoLock = true; // app toàn màn hình (game, phim) đang mở → tự cho chuột bấm xuyên qua nhân vật
        public float Opacity = 1f; public bool ClickThrough, Sound = true; public int Volume = 70; // âm lượng 0–100
        // Ghim theo màn hình: tên thiết bị + vị trí tương đối trong vùng làm việc (0–1)
        public string ScreenDev = ""; public float RelX = -1, RelY = -1;
        // Mèo nhỏ: mẫu màu hoặc "custom" (lông + sọc), và hiệu ứng: bụi khi chạy, lấp lánh ở phím vừa bấm
        public string CatCol = "trang", CFur = "FFFFFF", CStripe = "A8A8AE";
        public bool FxDust = true, FxSpark = true;
        public string AccHead = "", AccNeck = "", AccFace = ""; // phụ kiện của mèo
        public string AccHeadCol = "", AccNeckCol = "", AccFaceCol = "", AccFx = ""; // màu riêng (hex, "" = màu gốc) + hiệu ứng phụ kiện
        // Màu tùy chỉnh của bàn phím + chuột
        public string KBody = "2B2D42", KCap = "EDF2F4", KAccent = "EF233C", KPress = "FFD166", KMouse = "EDF2F4";
        public int KGlow, KTexture, KMouseShape; public bool KFade;
        // Hiệu ứng khi gõ: kiểu (sao, tim, bong, phao, tuyet, nhac), màu ("" = nhiều màu), số lượng / cỡ (0–2)
        public string TypeFx = "sao", TypeFxCol = ""; public int TypeFxAmt = 1, TypeFxSize = 1;
        // Hiệu ứng đèn bàn phím ("" không, luu, gon, nay, song, tho, mua) + góc nghiêng (độ, âm = xoay trái)
        public string KbFx = "", KbFxCol = ""; public int KbTilt = 0; // KbFxCol: "" theo bàn phím, "rainbow", hoặc mã màu
        // Chuột riêng (đè lên mẫu bàn phím): kiểu (-1 = theo mẫu), màu ("" = theo mẫu), đèn (0 không, 1 RGB, 2 màu đèn phím), có dây
        public int MShape = -1, MLight = 0; public string MCol = ""; public bool MWire = true;
        // Tiếng gõ phím (KeySound.Ids, "" = tắt), gói âm thanh của bạn, combo gõ liên tục
        public string KeySnd = "", KeyPack = ""; public bool Combo = true, ComboSnd = true; public string ComboPos = "kb"; public bool Welcomed;
        public bool UpdCheck = true; // tự kiểm tra bản mới trên GitHub
        public int Goal = 0; public string GoalDone = "";   // mục tiêu số phím/ngày (0 = tắt), ngày đã ăn mừng
        public bool BatterySaver = true, Seasonal = true;   // tiết kiệm pin, đồ theo dịp lễ
        public string SeasonGreet = "";                     // ngày đã chúc mừng dịp lễ
        public string MouseStyle = "paw";                   // mèo làm gì khi bạn dùng chuột: paw / tail / off
        // v2.5: tiếng meo, nhắc nghỉ mắt, tốc độ gõ, chế độ họp
        public bool Meow = true, BreakOn = true, WpmOn = true, MeetOn = true; public int BreakMin = 50;
        // Bộ đếm cho thành tựu (chỉ cộng dồn, không có điểm danh / chuỗi ngày)
        public int TreatsUsed, Fed, Pets, Lifts, Relaxes, Swats, BestCombo, GoalHits, Breaks, WpmBest;
        // Tuỳ chỉnh chữ: định dạng combo ({n} = số phím), lời khen từng mốc (cách nhau bằng |, để trống = mặc định), màu, cỡ; lời nhắc nghỉ
        public string ComboFmt = "", ComboMsgs = "", ComboCol = "", BreakMsg = "";
        public int ComboScale = 100; public bool ComboMsgOn = true;
        public string LeftClick = "pet";                   // bấm chuột trái vào mèo: pet, settings, feed, yarn, sound, stats, none
        public bool ShowHelp = false;                      // Cài đặt: hiện đủ dòng giải thích (mặc định gọn, giải thích nằm trong ⓘ)
        public string Ach = "", WpmHist = "";              // thành tựu đã mở (id,id,…); tốc độ tốt nhất từng ngày (yyyy-MM-dd:wpm;…)
        public string SeenVer = "";  // phiên bản đã xem "Có gì mới" (để sau khi cập nhật hiện ghi chú một lần)
        public bool Notify = true; public string NotifyOff = "";  // thông báo dưới khay: bật/tắt tất cả, các loại đã tắt ("goal,break")
        public bool ExprOn = true; public string Faces = "";  // biểu cảm theo sự kiện: bật/tắt, mặt riêng ("save:12;copy:-1;…", -1 = không đổi mặt)
        public bool Frozen;                                // đang nhập cài đặt từ file: không ghi đè file nữa

        static string Hex(string v, string def)
        {
            v = v.TrimStart('#');
            if (v.Length != 6) return def;
            foreach (char ch in v) if (!Uri.IsHexDigit(ch)) return def;
            return v.ToUpperInvariant();
        }
        static int Int(string v, int lo, int hi, int def) { int x; return int.TryParse(v, out x) && x >= lo && x <= hi ? x : def; }

        // Dữ liệu (thiết lập + thống kê) nằm cạnh file exe, trong thư mục "MeoGoPhim-data".
        // Thư mục exe không ghi được (vd Program Files) thì dùng %APPDATA%\MeoGoPhim như bản cũ.
        public const string DataFolder = "MeoGoPhim-data";
        internal static string OldDir { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MeoGoPhim"); } }
        static string dir;
        internal static string Dir { get { if (dir == null) dir = PickDir(); return dir; } }
        internal static string FilePath { get { return Path.Combine(Dir, "settings.txt"); } }
        public static bool Portable { get { return !string.Equals(Dir, OldDir, StringComparison.OrdinalIgnoreCase); } }

        static string PickDir()
        {
            try
            {
                string d = Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), DataFolder);
                Directory.CreateDirectory(d);
                string probe = Path.Combine(d, ".probe");
                File.WriteAllText(probe, "1"); File.Delete(probe);
                // lần đầu chạy bản mới: chép dữ liệu cũ từ %APPDATA% sang (giữ nguyên bản cũ làm dự phòng)
                if (!File.Exists(Path.Combine(d, "settings.txt")) && File.Exists(Path.Combine(OldDir, "settings.txt"))) CopyTree(OldDir, d);
                return d;
            }
            catch { return OldDir; }
        }

        public static void CopyTree(string from, string to)
        {
            try
            {
                Directory.CreateDirectory(to);
                foreach (var f in Directory.GetFiles(from))
                {
                    string t = Path.Combine(to, Path.GetFileName(f));
                    if (!File.Exists(t)) File.Copy(f, t);
                }
                foreach (var sub in Directory.GetDirectories(from))
                    if (!string.Equals(Path.GetFileName(sub), "sounds", StringComparison.OrdinalIgnoreCase))
                        CopyTree(sub, Path.Combine(to, Path.GetFileName(sub)));
            }
            catch { }
        }

        // Bản sao dự phòng trong %APPDATA% (khi giải nén đè hay gỡ app mất thư mục cạnh exe, lần sau vẫn lấy lại được)
        static DateTime lastBackup = DateTime.MinValue;
        public static void Backup(bool force = false)
        {
            if (!Portable || (!force && (DateTime.Now - lastBackup).TotalMinutes < 10)) return;
            lastBackup = DateTime.Now;
            try
            {
                Directory.CreateDirectory(OldDir);
                foreach (var n in new[] { "settings.txt", "history.txt" })
                {
                    string a = Path.Combine(Dir, n);
                    if (File.Exists(a)) File.Copy(a, Path.Combine(OldDir, n), true);
                }
            }
            catch { }
        }

        // Thứ không mang theo khi nhập cài đặt từ file: số liệu, thành tựu, vị trí trên màn hình của máy này
        static readonly string[] PersonalKeys = { "x", "y", "today", "date", "admin", "screen", "relx", "rely", "welcomed", "goaldone", "seasongreet", "seenver",
            "treatsused", "fed", "pets", "lifts", "relaxes", "swats", "bestcombo", "goalhits", "breaks", "wpmbest", "ach", "wpmhist" };

        // Xuất: chép file thiết lập (đã lưu mới nhất) ra chỗ người dùng chọn
        public void Export(string path)
        {
            Save();
            var lines = new List<string> { "# Mèo Gõ Phím · settings v" + System.Reflection.Assembly.GetExecutingAssembly().GetName().Version.ToString(3) };
            foreach (var line in File.ReadAllLines(FilePath))
            {
                int i = line.IndexOf('='); if (i <= 0) continue;
                if (Array.IndexOf(PersonalKeys, line.Substring(0, i)) < 0) lines.Add(line);
            }
            File.WriteAllLines(path, lines.ToArray(), new UTF8Encoding(false));
        }

        // Nhập: trộn các mục trong file vào thiết lập hiện tại (giữ số liệu, thành tựu, vị trí). Trả về số mục đã nhập, -1 nếu file không hợp lệ.
        public int Import(string path)
        {
            var known = new HashSet<string>();
            Save();
            var cur = new List<string>(File.ReadAllLines(FilePath));
            foreach (var line in cur) { int i = line.IndexOf('='); if (i > 0) known.Add(line.Substring(0, i)); }
            var pick = new Dictionary<string, string>();
            foreach (var line in File.ReadAllLines(path))
            {
                int i = line.IndexOf('='); if (i <= 0 || line.StartsWith("#")) continue;
                string k = line.Substring(0, i).Trim();
                if (known.Contains(k) && Array.IndexOf(PersonalKeys, k) < 0) pick[k] = line.Substring(i + 1).Trim();
            }
            if (pick.Count < 3) return -1;
            for (int j = 0; j < cur.Count; j++)
            {
                int i = cur[j].IndexOf('='); if (i <= 0) continue;
                string v; if (pick.TryGetValue(cur[j].Substring(0, i), out v)) cur[j] = cur[j].Substring(0, i + 1) + v;
            }
            Frozen = true; // từ giờ tới lúc mở lại, không lưu đè thiết lập vừa nhập
            File.WriteAllLines(FilePath, cur.ToArray());
            return pick.Count;
        }

        public static Settings Load()
        {
            var s = new Settings();
            try
            {
                if (!File.Exists(FilePath)) return s;   // chưa có file: lần đầu chạy → hiện màn hình chào mừng
                s.Welcomed = true;                      // bản cũ đã dùng rồi thì không hiện nữa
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
                        case "autolock": s.AutoLock = v == "1"; break;
                        case "sound": s.Sound = v == "1"; break;
                        case "volume": s.Volume = Int(v, 0, 100, 70); break;
                        case "uilight": s.UiTheme = v == "1" ? "light" : "dark"; break; // bản cũ chỉ có bật/tắt sáng
                        case "theme": if (v == "dark" || v == "light" || v == "auto") s.UiTheme = v; break;
                        case "screen": s.ScreenDev = v; break;
                        case "relx": float.TryParse(v, System.Globalization.NumberStyles.Float, inv, out s.RelX); break;
                        case "rely": float.TryParse(v, System.Globalization.NumberStyles.Float, inv, out s.RelY); break;
                        case "catcol": s.CatCol = v; break;
                        case "acc_head": s.AccHead = v; break;
                        case "acc_neck": s.AccNeck = v; break;
                        case "acc_face": s.AccFace = v; break;
                        case "acc_headcol": s.AccHeadCol = v; break;
                        case "acc_neckcol": s.AccNeckCol = v; break;
                        case "acc_facecol": s.AccFaceCol = v; break;
                        case "acc_fx": s.AccFx = v; break;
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
                        case "k_texture": s.KTexture = Int(v, 0, 5, 0); break;
                        case "k_fade": s.KFade = v == "1"; break;
                        case "expron": s.ExprOn = v != "0"; break;
                        case "notify": s.Notify = v != "0"; break;
                        case "seenver": s.SeenVer = v; break;
                        case "notifyoff": s.NotifyOff = v; break;
                        case "faces": s.Faces = v; break;
                        case "k_mouseshape": s.KMouseShape = Int(v, 0, Desk.MouseShapeCount - 1, 0); break;
                        case "fx_type": s.TypeFx = v; break;
                        case "fx_typecol": s.TypeFxCol = v.Length == 0 ? "" : Hex(v, ""); break;
                        case "fx_typeamt": s.TypeFxAmt = Int(v, 0, 2, 1); break;
                        case "fx_typesize": s.TypeFxSize = Int(v, 0, 2, 1); break;
                        case "kb_fx": s.KbFx = v; break;
                        case "kb_fxcol": s.KbFxCol = v == "rainbow" ? v : (v.Length == 0 ? "" : Hex(v, "")); break;
                        case "kb_tilt": s.KbTilt = Int(v, -30, 30, 0); break;
                        case "m_shape": s.MShape = Int(v, -1, Desk.MouseShapeCount - 1, -1); break;
                        case "m_light": s.MLight = Int(v, 0, 2, 0); break;
                        case "m_col": s.MCol = v.Length == 0 ? "" : Hex(v, ""); break;
                        case "m_wire": s.MWire = v != "0"; break;
                        case "keysnd": s.KeySnd = KeySound.Valid(v) ? v : KeySound.DefaultId; break;   // kiểu tiếng tự tổng hợp cũ → gói có sẵn
                        case "keypack": s.KeyPack = v; break;
                        case "combo": s.Combo = v != "0"; break;
                        case "combosnd": s.ComboSnd = v != "0"; break;
                        case "welcomed": s.Welcomed = v == "1"; break;
                        case "updcheck": s.UpdCheck = v != "0"; break;
                        case "goal": s.Goal = Int(v, 0, 1000000, 0); break;
                        case "goaldone": s.GoalDone = v; break;
                        case "battery": s.BatterySaver = v != "0"; break;
                        case "seasonal": s.Seasonal = v != "0"; break;
                        case "seasongreet": s.SeasonGreet = v; break;
                        case "mousestyle": s.MouseStyle = Array.IndexOf(CatForm.MouseStyleIds, v) >= 0 ? v : "paw"; break;
                        case "combo_pos": s.ComboPos = Array.IndexOf(CatForm.ComboPosIds, v) >= 0 ? v : "kb"; break;
                        case "meow": s.Meow = v != "0"; break;
                        case "breakon": s.BreakOn = v != "0"; break;
                        case "breakmin": s.BreakMin = Int(v, 10, 180, 50); break;
                        case "wpmon": s.WpmOn = v != "0"; break;
                        case "meeton": s.MeetOn = v != "0"; break;
                        case "treatsused": s.TreatsUsed = Int(v, 0, int.MaxValue, 0); break;
                        case "fed": s.Fed = Int(v, 0, int.MaxValue, 0); break;
                        case "pets": s.Pets = Int(v, 0, int.MaxValue, 0); break;
                        case "lifts": s.Lifts = Int(v, 0, int.MaxValue, 0); break;
                        case "relaxes": s.Relaxes = Int(v, 0, int.MaxValue, 0); break;
                        case "swats": s.Swats = Int(v, 0, int.MaxValue, 0); break;
                        case "bestcombo": s.BestCombo = Int(v, 0, int.MaxValue, 0); break;
                        case "goalhits": s.GoalHits = Int(v, 0, int.MaxValue, 0); break;
                        case "breaks": s.Breaks = Int(v, 0, int.MaxValue, 0); break;
                        case "wpmbest": s.WpmBest = Int(v, 0, 400, 0); break;
                        case "ach": s.Ach = v; break;
                        case "wpmhist": s.WpmHist = v; break;
                        case "combofmt": s.ComboFmt = v; break;
                        case "combomsgs": s.ComboMsgs = v; break;
                        case "combocol": s.ComboCol = v.Length == 6 ? v : ""; break;
                        case "breakmsg": s.BreakMsg = v; break;
                        case "comboscale": { int n; if (int.TryParse(v, out n)) s.ComboScale = Math.Max(60, Math.Min(200, n)); } break;
                        case "combomsgon": s.ComboMsgOn = v != "0"; break;
                        case "leftclick": s.LeftClick = v; break;
                        case "showhelp": s.ShowHelp = v == "1"; break;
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
            if (Frozen) return;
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
                    "layout=" + Layout, "opacity=" + Opacity.ToString(inv), "clickthrough=" + (ClickThrough ? "1" : "0"), "autolock=" + (AutoLock ? "1" : "0"),"sound=" + (Sound ? "1" : "0"), "volume=" + Volume, "theme=" + UiTheme,
                    "screen=" + ScreenDev, "relx=" + RelX.ToString(inv), "rely=" + RelY.ToString(inv),
                    "catcol=" + CatCol, "mc_fur=" + CFur, "mc_stripe=" + CStripe, "fx_dust=" + (FxDust ? "1" : "0"), "fx_spark=" + (FxSpark ? "1" : "0"), "acc_head=" + AccHead, "acc_neck=" + AccNeck, "acc_face=" + AccFace, "acc_headcol=" + AccHeadCol, "acc_neckcol=" + AccNeckCol, "acc_facecol=" + AccFaceCol, "acc_fx=" + AccFx,
                    "k_body=" + KBody, "k_cap=" + KCap, "k_accent=" + KAccent, "k_press=" + KPress, "k_mouse=" + KMouse,
                    "k_glow=" + KGlow, "k_texture=" + KTexture, "k_mouseshape=" + KMouseShape,
                    "fx_type=" + TypeFx, "fx_typecol=" + TypeFxCol, "fx_typeamt=" + TypeFxAmt, "fx_typesize=" + TypeFxSize,
                    "kb_fx=" + KbFx, "kb_fxcol=" + KbFxCol, "kb_tilt=" + KbTilt, "m_shape=" + MShape, "m_light=" + MLight, "m_col=" + MCol, "m_wire=" + (MWire ? "1" : "0"),
                    "keysnd=" + KeySnd, "keypack=" + KeyPack, "combo=" + (Combo ? "1" : "0"), "combosnd=" + (ComboSnd ? "1" : "0"), "combo_pos=" + ComboPos, "welcomed=" + (Welcomed ? "1" : "0"), "updcheck=" + (UpdCheck ? "1" : "0"),
                    "goal=" + Goal, "goaldone=" + GoalDone, "battery=" + (BatterySaver ? "1" : "0"), "seasonal=" + (Seasonal ? "1" : "0"), "seasongreet=" + SeasonGreet, "mousestyle=" + MouseStyle,
                    "meow=" + (Meow ? "1" : "0"), "breakon=" + (BreakOn ? "1" : "0"), "breakmin=" + BreakMin, "wpmon=" + (WpmOn ? "1" : "0"), "meeton=" + (MeetOn ? "1" : "0"),
                    "treatsused=" + TreatsUsed, "fed=" + Fed, "pets=" + Pets, "lifts=" + Lifts, "relaxes=" + Relaxes, "swats=" + Swats,
                    "bestcombo=" + BestCombo, "goalhits=" + GoalHits, "breaks=" + Breaks, "wpmbest=" + WpmBest, "ach=" + Ach, "wpmhist=" + WpmHist,
                    "combofmt=" + ComboFmt, "combomsgs=" + ComboMsgs, "combocol=" + ComboCol, "breakmsg=" + BreakMsg, "comboscale=" + ComboScale,
                    "combomsgon=" + (ComboMsgOn ? "1" : "0"), "leftclick=" + LeftClick, "showhelp=" + (ShowHelp ? "1" : "0"),
                    "k_fade=" + (KFade ? "1" : "0"), "expron=" + (ExprOn ? "1" : "0"), "faces=" + Faces,
                    "notify=" + (Notify ? "1" : "0"), "notifyoff=" + NotifyOff, "seenver=" + SeenVer });
            }
            catch { }
        }
    }

    // ================= Lịch sử số phím từng ngày =================
    // MeoGoPhim-data\history.txt (cạnh exe), mỗi dòng "yyyy-MM-dd=số phím". Chỉ lưu con số, không lưu phím nào.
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
    partial class CatForm : Form
    {
        const float W = 300f, H = 320f;
        float KX { get { return layout.KX; } }
        float KY { get { return layout.KY; } }
        float KW { get { return layout.KW; } }
        float KH { get { return layout.KH; } }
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
        float catX = 150, catTargetX = 150, catWalk, tapT, tailK, pawK; // pawK: chân trước vươn tới chuột (0 → 1)

        // Nhấc mèo: bấm giữ lên mèo rồi kéo. holdMode 1: đang xách gáy, đung đưa theo tay; 2: vừa thả, đang rơi xuống bàn phím
        int holdMode;
        bool downOnCat, stayPut;      // stayPut: vừa được đặt xuống chỗ mới, nằm yên ở đó một lúc
        double landedAt;
        // Vuốt chuột qua mèo nhiều lần: mèo thoải mái, lim dim, rừ rừ
        bool overCat;
        readonly Queue<double> strokes = new Queue<double>();
        float relaxT, purrT;
        Point downPt;
        float holdX, holdY;           // chỗ gáy mèo (toạ độ cảnh)
        float holdVX, holdVXs;        // vận tốc tay kéo (thô / đã làm mượt)
        float swingA, swingV;         // góc đung đưa (radian, chiều kim đồng hồ) và vận tốc góc
        float holdTilt;               // mông chúc xuống khi bị xách
        float fallV, landX, landT;
        const float ScruffX = -6, ScruffY = -27; // gáy mèo, toạ độ cục bộ của MiniCat
        int catFacing = -1; bool catWalking;
        CatColors catLook = CatColors.All[0];
        CatAcc catAcc = new CatAcc();
        // Hiệu ứng: bụi khi mèo chạy (Kind 0), tia lấp lánh ở phím vừa bấm (Kind 1)
        class Fx { public float X, Y, Age, Life, VX, VY, Size, Spin; public int Kind; public Color Col; }
        // Combo: số phím gõ liên tục (mỗi phím cách nhau < 1,3 giây)
        int combo; float comboT, comboPop, comboMsgT; double comboStart; string comboMsg = "";
        string typedTail = "";                                     // vài chữ cái cuối (chỉ để nhận ra "haha", "huhu"…; không lưu)
        readonly Queue<double> backLong = new Queue<double>();
        double nextYawn;
        readonly List<Fx> fxs = new List<Fx>();
        float dustT;
        float CatY { get { return KY + 16; } }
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
        float mouseNear;          // 0 → 1: chế độ "thò chân" kéo chuột sát vào ngay dưới chân mèo cho dễ với
        float MDX { get { return mouseDX * (1 - 0.6f * mouseNear) + 5f * mouseNear; } }
        float MDY { get { return mouseDY * (1 - 0.6f * mouseNear) - 9f * mouseNear; } }
        double mouseT = -10;      // lần cuối người dùng di / bấm chuột
        int frameNo; Point lastCursor;

        // Biểu cảm tạm thời của mèo trắng (xem CurrentFace) và các bộ đếm để đoán tình huống
        int mood, forceFace = -1; float moodT;
        float hoverT, loveHeartT, shake, lineKeys;
        readonly Queue<double> keyTimes = new Queue<double>(), backTimes = new Queue<double>();
        void SetMood(int face, float sec) { if (face < 0) return; mood = face; moodT = sec; pawMood = false; }

        // ---------- Biểu cảm khi mèo đang khều chuột (kiểu "Thò chân") ----------
        // Chỉ đè lên biểu cảm do chính chuột gây ra; phản ứng với phím, vuốt đầu… vẫn được ưu tiên.
        bool pawMood; double lastPawLeft, lastWheel; int wheelBurst; float pawMove;
        bool PawActive { get { return cfg.MouseStyle == "paw" && pawK > 0.6f && pngIdle == null && !Sleeping && !passwordFocus; } }
        static readonly int[] PawClickFaces = { MiniCat.FaceHappy, MiniCat.FaceWink, MiniCat.FaceExcited, MiniCat.FaceSmug };
        void PawMood(int face, float sec)
        {
            if (face < 0 || angryT > 0 || happyT > 0 || (moodT > 0 && !pawMood)) return;
            mood = face; moodT = sec; pawMood = true;
        }
        // kind: 0 chuột trái, 1 chuột phải, 2 nút giữa, 3 cuộn
        void PawReact(int kind)
        {
            if (!PawActive) return;
            switch (kind)
            {
                case 0:
                    if (t - lastPawLeft < 0.35) PawMood(Ex("dblclick", MiniCat.FaceLaugh), 1.1f);                    // bấm đúp: cười tít
                    else PawMood(Ex("lclick", PawClickFaces[rng.Next(PawClickFaces.Length)]), 0.6f);              // bấm: vui, nháy mắt, phấn khích, đắc ý
                    lastPawLeft = t;
                    break;
                case 1: PawMood(Ex("rclick", MiniCat.FaceSurprised), 0.75f); break;                              // chuột phải: ngạc nhiên vì có menu bật ra
                case 2: PawMood(Ex("mclick", MiniCat.FaceCool), 0.9f); break;                                    // nút giữa: ngầu
                case 3:
                    wheelBurst = t - lastWheel < 0.25 ? wheelBurst + 1 : 1; lastWheel = t;
                    if (wheelBurst >= 14) { PawMood(Ex("scrollfast", MiniCat.FaceDizzy), 1.4f); wheelBurst = 0; }    // cuộn liên tục: chóng mặt
                    else PawMood(Ex("scroll", MiniCat.FaceCurious), 0.5f);                                       // cuộn: tò mò xem trang chạy
                    break;
            }
        }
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
        ContextMenuStrip menu, trayMenu;
        ToolStripMenuItem miSettingsTray;
        ToolStripMenuItem miCombo; ToolStripMenuItem miLabels, miTop, miStartup, miShow, miAdmin;
        ToolStripMenuItem miLang, miLangVi, miLangEn, miExit, miReload, miSettings, miStats, miChar, miLock, miSound, miAutoLock, miMore;
        ToolStripMenuItem miUpdate; ToolStripSeparator miUpdateSep;
        readonly bool elevated = Elevation.IsElevated();
        readonly HashSet<int> warnedPids = new HashSet<int>();
        double nextFgCheck, nextFsCheck; int lastFgPid; bool fgBlocked; string fgName = "";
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
            ApplySound();
            SetupPaws();
            ApplySize();
            PlaceWindow();
            UI.Dpi = dpi; // thanh trượt trong menu dùng chung cỡ theo DPI
            BuildMenu();

            kbProc = KeyboardHook;
            msProc = MouseHook;
            timer.Interval = 16;
            timer.Tick += OnTick;
            PlayInit();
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

        void SaveAll() { Record(); History.Save(history); cfg.Save(); countDirty = false; Settings.Backup(); }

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
            // chuột riêng đè lên mẫu (chép mẫu ra để không sửa mẫu dùng chung)
            if (cfg.MShape >= 0 || cfg.MCol != "" || cfg.MLight > 0 || !cfg.MWire)
            {
                kb = kb.Clone();
                if (cfg.MShape >= 0) kb.MouseShape = cfg.MShape;
                if (cfg.MCol != "") kb.MouseCol = Gfx.C(cfg.MCol);
                kb.MouseLight = cfg.MLight;
                kb.Wireless = !cfg.MWire;
            }
            Desk.Fx = cfg.KbFx;
            Desk.FxRainbow = cfg.KbFxCol == "rainbow";
            Desk.FxCustom = cfg.KbFxCol.Length == 6 ? Gfx.C(cfg.KbFxCol) : Color.Empty;
            catLook = cfg.CatCol == "custom" ? CatColors.Custom(cfg.CFur, cfg.CStripe) : (CatColors.Find(cfg.CatCol) ?? CatColors.All[0]);
            catAcc = new CatAcc
            {
                Head = cfg.AccHead, Neck = cfg.AccNeck, Face = cfg.AccFace, Fx = cfg.AccFx,
                HeadCol = AccCol(cfg.AccHeadCol), NeckCol = AccCol(cfg.AccNeckCol), FaceCol = AccCol(cfg.AccFaceCol),
            };
            seasonDay = DateTime.Today;
            if (cfg.Seasonal) Season.Dress(catAcc, Season.Id(seasonDay));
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
            return pngIdle != null ? CharArt.Thumb(pngIdle, size) : MiniCat.Icon(catLook, size, catAcc);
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

        // slot: 0 đầu, 1 cổ, 2 mặt
        public CatAcc CurrentAcc { get { return catAcc; } }
        public void SetAccessory(int slot, string id)
        {
            if (CatAcc.IsLocked(id)) return; // phần thưởng chưa mở khoá
            if (slot == 0) cfg.AccHead = id; else if (slot == 1) cfg.AccNeck = id; else cfg.AccFace = id;
            LookChanged();
            if (id != "") SpawnHeart();
        }

        static Color AccCol(string hex)
        {
            if (hex == null || hex.Length != 6) return Color.Empty;
            try { return Gfx.C(hex); } catch { return Color.Empty; }
        }

        // c = Color.Empty: về màu gốc
        public void SetAccessoryColor(int slot, Color c)
        {
            string v = c.IsEmpty ? "" : Hex(c);
            if (slot == 0) cfg.AccHeadCol = v; else if (slot == 1) cfg.AccNeckCol = v; else cfg.AccFaceCol = v;
            LookChanged();
        }

        public void SetAccessoryFx(string id)
        {
            cfg.AccFx = id;
            LookChanged();
            if (id != "") SpawnHeart();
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
        void CheckFullscreen()
        {
            bool fs = cfg.AutoLock && Visible && ForegroundFullscreen();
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

        public void SetSound(bool on) { cfg.Sound = on; cfg.Save(); ApplySound(); NotifySettings(); }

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

        // Tiếng gõ: bật theo công tắc Âm thanh + kiểu đã chọn
        void ApplySound()
        {
            KeySound.Volume = cfg.Volume;
            if (KeySound.Use(cfg.Sound ? cfg.KeySnd : "", cfg.KeyPack) != null && cfg.KeySnd == "pack")
                KeySound.Use(KeySound.DefaultId, "");   // gói của bạn bị xoá/hỏng: dùng tạm gói có sẵn
        }
        public void SetKeySound(string id)
        {
            if (KeySound.Use(id, cfg.KeyPack) != null) { ApplySound(); return; }
            cfg.KeySnd = id; if (id != "") cfg.Sound = true;
            cfg.Save(); ApplySound(); NotifySettings();
            KeySound.Demo();
        }
        // Nạp gói âm thanh (thư mục Mechvibes hoặc một file âm thanh). Trả về lời báo lỗi, null nếu được.
        public string SetKeyPack(string path)
        {
            string err = KeySound.LoadPack(path);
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
        public const string RepoUrl = "https://github.com/nameisminh/typingkeyboardtracking";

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
                case "k_fade": cfg.KFade = v != 0; cfg.KbStyleId = "custom"; break;
                default: return;
            }
            LookChanged();
        }

        // ---------- Hiệu ứng gõ, đèn bàn phím, chuột, góc nghiêng ----------
        public void SetTypeFx(string kind)
        {
            cfg.TypeFx = kind; cfg.FxSpark = true; cfg.Save(); NotifySettings();
            SpawnTypeFx(KX + KW / 2, KY + 10); // thử ngay cho thấy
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
            if (id == "gon" || id == "nay") Desk.Ripples.Add(new Desk.Ripple { X = KX + KW / 2, Y = KY + KH / 2 });
        }
        // c: Empty = theo bàn phím, Transparent = cầu vồng, còn lại = màu riêng
        public void SetKbFxColor(Color c)
        {
            cfg.KbFxCol = c.IsEmpty ? "" : c.A == 0 ? "rainbow" : Hex(c);
            if (cfg.KbFx == "") cfg.KbFx = "song"; // chọn màu khi chưa bật hiệu ứng: bật luôn để thấy
            LookChanged();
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
                cfg.AccHeadCol = R(2) == 0 ? "" : pastel();
                cfg.AccNeckCol = R(2) == 0 ? "" : pastel();
                cfg.AccFaceCol = R(3) == 0 ? pastel() : "";
                if (CatAcc.IsLocked(cfg.AccHead)) cfg.AccHead = ""; if (CatAcc.IsLocked(cfg.AccNeck)) cfg.AccNeck = ""; if (CatAcc.IsLocked(cfg.AccFace)) cfg.AccFace = ""; // món chưa mở khoá thì thôi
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
        public void SetMouseColor(Color c) { cfg.MCol = c.IsEmpty ? "" : Hex(c); LookChanged(); }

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

        public void SetLabels(bool on) { cfg.Labels = on; cfg.Save(); NotifySettings(); }
        public void SetLabelSeconds(float s) { cfg.LabelSec = (float)Math.Round(Gfx.Clamp(s, 0.3f, 10f), 1); cfg.Save(); NotifySettings(); }
        public void SetTopMost(bool on) { cfg.TopMost = on; TopMost = on; cfg.Save(); NotifySettings(); }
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
        // Chỗ mèo nằm khi thò chân lên chuột: đầu trái bàn phím, gần chuột nhất
        float PawSeatX { get { return KX + 2; } } // nằm sát mép, đầu hơi ló ra ngoài, để chân thò xuống thật ngắn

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
        ToolStripMenuItem miTheme, miThemeDark, miThemeLight, miThemeAuto;

        // Tô lại menu theo bảng màu hiện tại: nền, chữ, biểu tượng, hàng thanh trượt
        void ApplyMenuTheme()
        {
            MenuPalette.Apply(UI.Light);
            if (menu == null) return;
            int icon = menu.ImageScalingSize.Width;
            foreach (var kv in menuGlyphs) { var old = kv.Key.Image; kv.Key.Image = MenuIcon(kv.Value, icon); if (old != null) old.Dispose(); }
            menu.BackColor = MenuPalette.Bg;
            if (trayMenu != null) { trayMenu.BackColor = MenuPalette.Bg; trayMenu.Invalidate(); }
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
            miCombo = new ToolStripMenuItem("", null, delegate { SetCombo(false, !cfg.Combo); });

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
            miStartup = new ToolStripMenuItem("", null, delegate { SetStartup(!GetStartup()); });
            miAdmin = new ToolStripMenuItem("", null, delegate { SetAdmin(!AdminOn); });
            var miCount = new ToolStripMenuItem("") { Enabled = false };
            miSettings = new ToolStripMenuItem("", null, delegate { OpenSettings(0); });
            miSettings.Font = new Font(menu.Font, FontStyle.Bold);
            miStats = new ToolStripMenuItem("", null, delegate { OpenSettings(SettingsForm.PageStats); });
            miReload = new ToolStripMenuItem("", null, delegate { Reload(); });
            miExit = new ToolStripMenuItem("", null, delegate { Close(); });
            miUpdate = new ToolStripMenuItem("", null, delegate { AskInstall(); }) { Visible = false };
            miUpdate.Font = new Font(menu.Font, FontStyle.Bold);
            miUpdateSep = new ToolStripSeparator { Visible = false };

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
            menuGlyphs.Add(miAutoLock, ""); // tay cầm game
            menuGlyphs.Add(miCombo, ""); // tia sét
            menuGlyphs.Add(miMore, "");     // dấu ba chấm
            menuGlyphs.Add(miUpdate, ""); // mũi tên tải xuống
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

            BuildPlayMenu(renderer, icon);
            // Menu chính: chỉ những thứ hay dùng. Phần còn lại nằm trong "Thêm" và cửa sổ Cài đặt.
            // Menu chuột phải trên mèo: thật gọn, chỉ kích thước, âm lượng, tải lại (và lối vào Cài đặt). Mọi thứ khác nằm trong Cài đặt.
            menu.Items.AddRange(new ToolStripItem[] { miUpdate, miUpdateSep, miSettings, new ToolStripSeparator(), sizeHost, volHost, new ToolStripSeparator(), miReload });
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
                sizeSlider.Value = ScaleToSlider(cfg.Scale);
                volSlider.Value = cfg.Volume;
                volSlider.Enabled = cfg.Sound;
                miThemeDark.Checked = cfg.UiTheme == "dark";
                miThemeLight.Checked = cfg.UiTheme == "light";
                miThemeAuto.Checked = cfg.UiTheme == "auto";
                miCount.Text = cfg.Goal > 0
                    ? L.T("Hôm nay: " + L.N(cfg.Today) + " / " + L.N(cfg.Goal) + " phím", "Today: " + L.N(cfg.Today) + " / " + L.N(cfg.Goal) + " keys") + (cfg.Today >= cfg.Goal ? " ✓" : "")
                    : L.T("Hôm nay đã gõ: " + L.N(cfg.Today) + " phím", "Keys typed today: " + L.N(cfg.Today));
                miStartup.Checked = GetStartup();
                miLabels.Checked = cfg.Labels;
                miCombo.Checked = cfg.Combo;
                miTop.Checked = cfg.TopMost;
                miLock.Checked = cfg.ClickThrough;
                miAutoLock.Checked = cfg.AutoLock;
                miSound.Checked = cfg.Sound;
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
            miTop.Text = L.T("Luôn nằm trên cùng", "Always on top");
            miLock.Text = L.T("Khoá mèo (chuột bấm xuyên qua)", "Lock cat (clicks pass through)");
            miAutoLock.Text = L.T("Tự khoá khi toàn màn hình", "Auto-lock in full screen");
            miMore.Text = L.T("Thêm", "More");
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
            Settings.Backup(true);
            if (tray != null) { tray.Visible = false; tray.Dispose(); }
            base.OnFormClosing(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && HitYarn(e.Location)) { FlickYarn(ToScene(e.Location).X); return; } // hất cuộn len
            if (e.Button == MouseButtons.Left && HitCat(e.Location))
            {
                // bấm lên mèo: thả tay ngay là vuốt, kéo đi là nhấc mèo lên
                downOnCat = true; downPt = e.Location; Capture = true;
                return;
            }
            if (e.Button == MouseButtons.Left)
            {
                var before = Location;
                Native.ReleaseCapture();
                Native.SendMessage(Handle, 0xA1 /*WM_NCLBUTTONDOWN*/, (IntPtr)2 /*HTCAPTION*/, IntPtr.Zero);
                if (Location == before) LeftAction();
                else { SavePos(); }
            }
            else if (e.Button == MouseButtons.Right)
            {
                menu.Show(Cursor.Position);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (downOnCat)
            {
                float mdx = e.X - downPt.X, mdy = e.Y - downPt.Y;
                if (holdMode == 0 && mdx * mdx + mdy * mdy > 25 * dpi * dpi) StartHold();
                return;
            }
            Cursor want = HitCat(e.Location) || HitYarn(e.Location) ? Cursors.Hand : Cursors.Default;
            if (Cursor != want) Cursor = want;
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (!downOnCat) return;
            downOnCat = false;
            Capture = false;
            if (holdMode == 1) DropCat(); else LeftAction();
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            // mất chuột giữa chừng (Alt+Tab, hộp thoại bật lên…): thả mèo xuống, đừng để treo lơ lửng
            if (downOnCat && !Capture) { downOnCat = false; if (holdMode == 1) DropCat(); }
        }

        // Toạ độ trong cửa sổ (pixel) → toạ độ cảnh 300×320, tính cả góc nghiêng bàn phím
        PointF ToScene(Point client)
        {
            var p = new[] { Gfx.P(client.X / S, client.Y / S) };
            if (cfg.KbTilt != 0)
                using (var m = SceneMatrix()) { m.Invert(); m.TransformPoints(p); }
            return p[0];
        }

        bool HitCat(Point client)
        {
            if (pngIdle != null || holdMode != 0 || frame == null) return false;
            var p = ToScene(client);
            return Math.Abs(p.X - catX) < 34 && p.Y > CatY - 40 && p.Y < CatY + 6;
        }

        void StartHold()
        {
            holdMode = 1;
            var sc = MiniCat.World(catX, CatY, catFacing, ScruffX, ScruffY);
            holdX = sc.X; holdY = sc.Y;
            holdVX = holdVXs = 0; swingA = swingV = 0;
            catWalking = false; catTargetX = catX; tapT = 0;
            lastInput = t;
            SetMood(Ex("lift", MiniCat.FaceSurprised), 0.5f); // "ơ!" bị nhấc bổng lên
            cfg.Lifts++; countDirty = true; napT = 0; feedT = 0;
            Meow(1);
            Cursor = Cursors.Hand;
        }

        void DropCat()
        {
            holdMode = 2;
            fallV = 0;
            float x = holdX + catFacing * ScruffX;                 // chỗ thân mèo đang ở
            x = Gfx.Clamp(x, KX + 6, KX + KW - 24);
            if (Math.Abs(x - PawSeatX) < 10) x = PawSeatX;          // thả sát chuột thì nằm đúng chỗ thò chân
            landX = x;
        }

        // Bị xách gáy: gáy bám theo tay, thân đung đưa như con lắc; thả ra thì rơi xuống và đáp nhẹ lên phím
        void StepHold(float dt)
        {
            dt = Math.Min(dt, 0.05f);
            lastInput = t; // đang chơi với mèo: không ngủ
            float rest = CatY + ScruffY;
            if (holdMode == 1)
            {
                var sp = ToScene(PointToClient(Cursor.Position));
                float tx = Gfx.Clamp(sp.X, 40, W - 40), ty = Gfx.Clamp(sp.Y, 36, rest);
                float k = Math.Min(1f, dt * 30f);
                float nx = holdX + (tx - holdX) * k;
                holdVX = (nx - holdX) / Math.Max(dt, 0.001f);
                holdX = nx; holdY += (ty - holdY) * k;
                holdTilt += (0.16f - holdTilt) * Math.Min(1f, dt * 6f);
            }
            else
            {
                fallV += 1100 * dt;
                holdY += fallV * dt;
                holdX += (landX - catFacing * ScruffX - holdX) * Math.Min(1f, dt * 12f);
                holdVX = 0;
                holdTilt *= (float)Math.Exp(-dt * 9);
                swingA *= (float)Math.Exp(-dt * 9);
                if (holdY >= rest) { Land(); return; }
            }
            // con lắc: tay kéo sang phải thì thân lệch về bên trái rồi đung đưa qua lại, tắt dần
            float vs = holdVXs + (holdVX - holdVXs) * Math.Min(1f, dt * 18f);
            float ax = (vs - holdVXs) / Math.Max(dt, 0.001f);
            holdVXs = vs;
            const float L = 24f, G = 700f;
            swingV += (-(G / L) * (float)Math.Sin(swingA) + (ax / L) * (float)Math.Cos(swingA) - 1.6f * swingV) * dt;
            swingA += swingV * dt;
            if (Math.Abs(swingA) > 1.25f) { swingA = Math.Sign(swingA) * 1.25f; swingV *= -0.3f; }
        }

        void Land()
        {
            holdMode = 0;
            holdY = CatY + ScruffY;
            swingA = swingV = holdTilt = 0;
            catX = catTargetX = landX;
            stayPut = landX != PawSeatX; // thả ngay cạnh chuột thì vẫn thò chân như thường
            landedAt = t;
            landT = 0.3f;
            SetMood(Ex("land", MiniCat.FaceHappy), 0.7f);
            if (rng.NextDouble() < 0.4) Meow(0);
            // "phịch": mấy phím dưới bụng sáng lên, bụi bay hai bên
            foreach (var c in keys) if (Math.Abs(c.CX - catX) < 26 && c.CY < KY + KH * 0.6f) c.Glow = Math.Max(c.Glow, 0.7f);
            if (!lowPower)
                for (int i = 0; i < 6; i++)
                {
                    int sd = i % 2 == 0 ? -1 : 1;
                    fxs.Add(new Fx { Kind = 0, X = catX + sd * (24 + (float)rng.NextDouble() * 8), Y = CatY + 2, Life = 0.4f,
                        VX = sd * (20 + (float)rng.NextDouble() * 25), VY = -8 - (float)rng.NextDouble() * 12, Size = 2.5f + (float)rng.NextDouble() * 2, Col = Gfx.C("D9DCE4") });
                }
        }

        // Vuốt mèo: vui, thả tim. Bấm dồn dập (5 lần trong 2,5 giây) thì mèo giận.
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
                return;
            }
            if (angryT > 0) return; // đang giận thì không vui ngay
            happyT = 1.1f;
            cfg.Pets++; countDirty = true;
            if (rng.NextDouble() < 0.3) Meow(0);
            if (cfg.PetName.Length > 0) nameT = 1.8f; // hiện tên nhân vật trên đầu
            for (int i = 0; i < 2; i++) SpawnHeart();
        }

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
                else if (msg == 0x101 || msg == 0x105) { if (held.Remove(vk)) KeySound.Release(vk); } // tiếng nhả phím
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
                else if (msg == 0x207) { clickM = 1f; mouseT = t; PawReact(2); } // nút giữa
                else if (msg == 0x20A)
                {
                    if (WheelZoom((short)(Marshal.ReadInt32(lParam, 8) >> 16))) return (IntPtr)1;
                    mouseT = t; PawReact(3);
                }
            }
            return Native.CallNextHookEx(msHook, nCode, wParam, lParam);
        }

        // Giữ Ctrl + lăn chuột trên nhân vật để phóng to / thu nhỏ (30% – 300%)
        bool WheelZoom(int delta)
        {
            if (Locked || !Visible || delta == 0) return false;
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
            KeySound.Play(vk);
            if (passwordFocus)
            {
                // Ô mật khẩu: mèo che mắt; không sáng phím, không hiện tên phím, chỉ cộng vào tổng số phím
                RollDay();
                cfg.Today++;
                countDirty = true;
                CheckGoal();
                return;
            }
            excite = 1f;
            ReactToKey(vk, wasAsleep);
            BumpCombo();
            KeyCap cap;
            if (!keyMap.TryGetValue(vk, out cap)) cap = keys[vk % keys.Count];
            cap.Glow = 1f;

            // mèo quay đầu về phía phím rồi chạy tới, đặt chân trước lên đúng phím
            if (holdMode == 0 && !meeting) // đang họp thì nằm yên; đang bị nhấc lên thì chỉ ngọ nguậy, không chạy đi được
            {
                float dxKey = cap.CX - catX;
                if (Math.Abs(dxKey) > 18) catFacing = dxKey < 0 ? -1 : 1;
                catTargetX = ClampCat(cap.CX + catFacing * MiniCat.FrontPawX);
                tapT = 0.22f;
                stayPut = false;
                relaxT = 0; // gõ phím là làm việc: thôi nằm ườn
            }
            if (cfg.FxSpark) SpawnTypeFx(cap.CX, cap.CY);
            if (cfg.KbFx == "gon" || cfg.KbFx == "nay")
            {
                Desk.Ripples.Add(new Desk.Ripple { X = cap.CX, Y = cap.CY });
                if (Desk.Ripples.Count > 8) Desk.Ripples.RemoveAt(0);
            }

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
            CheckGoal();
            PlayOnKey(vk);
        }

        // ---------- Mục tiêu số phím mỗi ngày ----------
        public static readonly int[] GoalPresets = { 0, 1000, 3000, 5000, 10000, 20000 };
        public void SetGoal(int goal)
        {
            cfg.Goal = Math.Max(0, goal);
            if (cfg.Goal > 0 && cfg.Today >= cfg.Goal) cfg.GoalDone = cfg.Date; // đã vượt rồi thì không ăn mừng muộn
            cfg.Save(); NotifySettings();
        }

        void CheckGoal()
        {
            if (cfg.Goal <= 0 || cfg.Today < cfg.Goal || cfg.GoalDone == cfg.Date) return;
            cfg.GoalDone = cfg.Date;
            cfg.GoalHits++;
            SaveAll();
            SetMood(Ex("goal", MiniCat.FaceLove), 3f);
            for (int i = 0; i < 6; i++) SpawnHeart();
            if (cfg.Sound) KeySound.Ding(2);
            try
            {
                Balloon("goal", 6000, L.T("Đạt mục tiêu hôm nay! 🎉", "Daily goal reached! 🎉"),
                    L.T("Bạn đã gõ " + L.N(cfg.Today) + " phím hôm nay. Mèo tự hào về bạn!", "You've typed " + L.N(cfg.Today) + " keys today. The cat is proud of you!"), ToolTipIcon.Info);
            }
            catch { }
        }

        // Xuất số phím từng ngày ra CSV (mở được bằng Excel / Google Sheets)
        public void ExportCsv(IWin32Window owner)
        {
            using (var dlg = new SaveFileDialog
            {
                Filter = "CSV (*.csv)|*.csv", FileName = "MeoGoPhim-" + DateTime.Today.ToString("yyyy-MM-dd") + ".csv",
                Title = L.T("Xuất thống kê", "Export statistics")
            })
            {
                if (dlg.ShowDialog(owner) != DialogResult.OK) return;
                try
                {
                    var days = new List<string>(DailyCounts().Keys);
                    days.Sort(StringComparer.Ordinal);
                    var d = DailyCounts();
                    var sb = new StringBuilder();
                    sb.AppendLine("date,keys");
                    foreach (var k in days) sb.Append(k).Append(',').Append(d[k]).AppendLine();
                    File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(true)); // có BOM để Excel đọc đúng
                    Process.Start("explorer.exe", "/select,\"" + dlg.FileName + "\"");
                }
                catch (Exception ex)
                {
                    MessageBox.Show(owner, L.T("Chưa xuất được: ", "Couldn't export: ") + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        // Biểu cảm theo phím vừa bấm
        void ReactToKey(int vk, bool wasAsleep)
        {
            hoverT = 0;
            if (wasAsleep) { SetMood(Ex("wake", MiniCat.FaceSurprised), 1.2f); return; } // đang ngủ bị đánh thức: giật mình
            bool ctrl = CtrlDown;
            if (ctrl && vk == 'S') { SetMood(Ex("save", MiniCat.FaceSmug), 1.8f); return; }                     // lưu bài: tự hào
            if (ctrl && (vk == 'C' || vk == 'V')) { SetMood(Ex("copy", MiniCat.FaceWink), 1.0f); return; }    // chép / dán: nháy mắt
            if (ctrl && vk == 'Z') { SetMood(Ex("undo", MiniCat.FaceNervous), 1.2f); return; }                 // hoàn tác: toát mồ hôi
            if (vk == 0x1B) { SetMood(Ex("esc", MiniCat.FaceSurprised), 0.8f); return; }                      // Esc: giật mình
            if (vk == 0x0D)
            {
                // Enter sau một dòng dài: hài lòng
                if (lineKeys >= 25) SetMood(Ex("enter", MiniCat.FaceSmug), 1.2f);
                lineKeys = 0;
                return;
            }
            lineKeys++;

            // gõ "haha", "hihi", "lol", "xd"…: cười lớn; "huhu", "hichic": khóc
            if (vk >= 0x41 && vk <= 0x5A)
            {
                typedTail += (char)vk;
                if (typedTail.Length > 8) typedTail = typedTail.Substring(typedTail.Length - 8);
                foreach (var w in new[] { "HAHA", "HIHI", "HEHE", "KKKK", "LOL", "XD", "HJHJ" })
                    if (typedTail.EndsWith(w)) { SetMood(Ex("laugh", MiniCat.FaceLaugh), 1.8f); typedTail = ""; return; }
                foreach (var w in new[] { "HUHU", "HICHIC", "HIC", "TT" })
                    if (typedTail.EndsWith(w) && (w != "HIC" || typedTail.Length >= 3)) { SetMood(Ex("cry", MiniCat.FaceCry), 2f); typedTail = ""; return; }
            }
            else if (vk == 0x20 || vk == 0x0D) typedTail = "";

            // xoá liên tục: lo lắng; xoá cả tràng: khóc
            if (vk == 0x08 || vk == 0x2E)
            {
                backLong.Enqueue(t);
                while (backLong.Count > 0 && t - backLong.Peek() > 4) backLong.Dequeue();
                if (backLong.Count >= 14) { SetMood(Ex("backlong", MiniCat.FaceCry), 2f); backLong.Clear(); return; }
                backTimes.Enqueue(t);
                while (backTimes.Count > 0 && t - backTimes.Peek() > 2) backTimes.Dequeue();
                if (backTimes.Count >= 5) { SetMood(Ex("backspace", MiniCat.FaceNervous), 1.5f); return; }
            }
            // gõ nhanh (≥ 9 phím trong 1,5 giây): mắt sao, hát nghêu ngao
            keyTimes.Enqueue(t);
            while (keyTimes.Count > 0 && t - keyTimes.Peek() > 1.5) keyTimes.Dequeue();
            if (keyTimes.Count >= 9 && moodT <= 0) SetMood(Ex("fast", MiniCat.FaceExcited), 0.9f);
            else if (keyTimes.Count >= 9 && mood == Ex("fast", MiniCat.FaceExcited)) moodT = Math.Max(moodT, 0.9f);
        }

        // Combo gõ liên tục: tăng mỗi phím, mốc 10 / 25 / 50 / 100… thì loé sáng, kêu "ting"
        static readonly int[] ComboMarks = { 10, 25, 50, 100, 200, 300, 500, 1000 };
        void BumpCombo()
        {
            if (!cfg.Combo) { combo = 0; return; }
            if (comboT <= 0) { combo = 0; comboStart = t; }
            combo++; comboT = 1.3f; comboPop = 1f;
            if (combo > cfg.BestCombo) cfg.BestCombo = combo;
            int lvl = Array.IndexOf(ComboMarks, combo);
            if (lvl < 0 && combo > 1000 && combo % 500 == 0) lvl = ComboMarks.Length;
            if (lvl < 0) return;
            comboMsg = ComboMsgFor(lvl); comboMsgT = cfg.ComboMsgOn ? 1.6f : 0;
            if (cfg.ComboSnd && cfg.Sound) KeySound.Ding(Math.Min(2, lvl / 2));
            for (int k = 0; k < 1 + Math.Min(3, lvl); k++)
            {
                var kc = keys[rng.Next(keys.Count)];
                kc.Glow = 1f;
                if (cfg.FxSpark) SpawnTypeFx(kc.CX, kc.CY);
            }
            SetMood(Ex("combo", combo >= 50 ? MiniCat.FaceCool : MiniCat.FaceExcited), 1.6f);
        }

        // Chữ "Combo ×N" (vị trí theo cài đặt), nảy lên mỗi phím; thanh nhỏ là thời gian còn lại để giữ combo
        void DrawCombo(Graphics g)
        {
            if (!cfg.Combo || combo < 5 || comboT <= 0) return;
            float a = Math.Min(1f, comboT / 0.3f);
            Color col = cfg.ComboCol.Length == 6 ? Gfx.C(cfg.ComboCol) : combo >= 100 ? Gfx.Hsv((float)t * 0.3f % 1f, 0.6f, 1f) : combo >= 50 ? Gfx.C("FF9F43") : combo >= 25 ? Gfx.C("FFD84A") : Gfx.C("9AD0FF");
            // điểm neo + canh lề: 0 trái, 1 giữa, 2 phải
            float ax, ay; int al;
            switch (cfg.ComboPos)
            {
                case "tr": ax = W - 14; ay = 64; al = 2; break;
                case "kbl": ax = KX + 4; ay = KY - 52; al = 0; break;
                case "mid": ax = KX + KW / 2; ay = KY - 52; al = 1; break;
                case "cat":
                    var hp = MiniCat.World(catX, CatY, catFacing, -16, -78);
                    ax = Gfx.Clamp(hp.X, 50, W - 50); ay = Math.Max(30, hp.Y); al = 1; break;
                default: ax = KX + KW - 4; ay = KY - 52; al = 2; break;
            }
            var align = al == 0 ? StringAlignment.Near : al == 1 ? StringAlignment.Center : StringAlignment.Far;
            float sc = (1f + 0.35f * comboPop) * cfg.ComboScale / 100f;
            string txt = ComboText(combo);
            var st = g.Save();
            g.TranslateTransform(ax, ay);
            g.ScaleTransform(sc, sc);
            using (var path = new GraphicsPath())
            using (var fmt = new StringFormat { Alignment = align, LineAlignment = StringAlignment.Center })
            {
                path.AddString(txt, new FontFamily("Segoe UI"), (int)FontStyle.Bold, 15, new PointF(0, 0), fmt);
                using (var ol = new Pen(Color.FromArgb((int)(230 * a), 0x2A, 0x26, 0x26), 3.2f) { LineJoin = LineJoin.Round }) g.DrawPath(ol, path);
                using (var b = new SolidBrush(Gfx.A(col, (int)(255 * a)))) g.FillPath(b, path);
            }
            g.Restore(st);
            // thanh thời gian
            float bw = 64, k = Gfx.Clamp(comboT / 1.3f, 0, 1);
            float bx = al == 0 ? ax : al == 1 ? ax - bw / 2 : ax - bw, by = ay + 12;
            using (var b = new SolidBrush(Color.FromArgb((int)(90 * a), 0, 0, 0))) using (var pth = Gfx.RR(bx, by, bw, 3.5f, 1.7f)) g.FillPath(b, pth);
            if (k > 0.02f) using (var b = new SolidBrush(Gfx.A(col, (int)(255 * a)))) using (var pth = Gfx.RR(bx, by, bw * k, 3.5f, 1.7f)) g.FillPath(b, pth);
            if (comboMsgT > 0)
            {
                // góc cửa sổ: lời khen nằm dưới; các chỗ khác: nằm trên để không đè lên mèo
                float ma = Math.Min(1f, comboMsgT / 0.4f), rise = (1.6f - comboMsgT) * 6;
                float my = cfg.ComboPos == "tr" ? ay + 26 - rise : ay - 20 - rise;
                using (var path = new GraphicsPath())
                using (var fmt = new StringFormat { Alignment = align, LineAlignment = StringAlignment.Center })
                {
                    path.AddString(comboMsg, new FontFamily("Segoe UI"), (int)FontStyle.Bold, 11, new PointF(ax, my), fmt);
                    using (var ol = new Pen(Color.FromArgb((int)(220 * ma), 0x2A, 0x26, 0x26), 2.6f) { LineJoin = LineJoin.Round }) g.DrawPath(ol, path);
                    using (var b = new SolidBrush(Color.FromArgb((int)(255 * ma), 255, 255, 255))) g.FillPath(b, path);
                }
            }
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
            if (Sleeping) SetMood(Ex("wake", MiniCat.FaceSurprised), 1.2f);
            lastInput = t;
            if (isLeft) clickL = 1f; else clickR = 1f;
            mouseT = t; // bấm chuột: tay trái đặt lên chuột (xem Step)
            PawReact(isLeft ? 0 : 1);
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
            if (t > nextFsCheck) { nextFsCheck = t + 0.4; CheckFullscreen(); }
            if (t > nextPowerCheck) { nextPowerCheck = t + 20; ApplyPowerMode(); CheckSeason(); }
            if (countDirty && t > nextSave) { nextSave = t + 60; SaveAll(); } // lưu số phím mỗi phút, phòng khi tắt máy đột ngột
            frameNo++;
            if (!Visible) return;
            // không có gì chuyển động nhanh: chỉ vẽ 15 khung/giây (mèo thở, chớp mắt, bụi bay vẫn mượt)
            if (busy || frameNo % 4 == 0) Render();
        }

        // ---------- Tiết kiệm pin ----------
        // Laptop đang chạy pin: vẽ 30 khung/giây thay vì 60 và tắt bụi/tia lấp lánh, giảm hẳn CPU/GPU.
        double nextPowerCheck; bool lowPower;
        public bool OnBattery { get { try { return SystemInformation.PowerStatus.PowerLineStatus == PowerLineStatus.Offline; } catch { return false; } } }
        public bool LowPower { get { return lowPower; } }
        void ApplyPowerMode()
        {
            bool lp = cfg.BatterySaver && OnBattery;
            if (lp == lowPower) return;
            lowPower = lp;
            timer.Interval = lp ? 33 : 16;
        }
        // ---------- Dịp lễ ----------
        DateTime seasonDay;
        void CheckSeason()
        {
            if (DateTime.Today != seasonDay) { ResolveLook(); Render(); }
            string id = cfg.Seasonal ? Season.Id(DateTime.Today) : "";
            string key = DateTime.Today.ToString("yyyy-MM-dd");
            if (id.Length == 0 || cfg.SeasonGreet == key || t < 15 || tray == null) return;
            cfg.SeasonGreet = key; cfg.Save();
            SetMood(MiniCat.FaceHappy, 2.5f);
            SpawnHeart();
            Balloon("season", 6000, L.T("Mèo Gõ Phím", "Typing Cat"), Season.Greeting(id), ToolTipIcon.Info);
        }
        public void SetSeasonal(bool on) { cfg.Seasonal = on; cfg.Save(); ResolveLook(); Render(); NotifySettings(); }

        public void SetBatterySaver(bool on) { cfg.BatterySaver = on; cfg.Save(); ApplyPowerMode(); NotifySettings(); }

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
                if (mv < 600) pawMove += mv;
                lastCursor = cur; mouseT = t; busy = true;
            }
            shake *= (float)Math.Exp(-dt * 3);
            // khều chuột đi nhanh: mắt sáng rỡ đuổi theo
            pawMove *= (float)Math.Exp(-dt * 6);
            if (pawMove > 700 * dpi && PawActive && moodT <= 0) PawMood(Ex("chase", MiniCat.FaceExcited), 0.5f);
            if (shake > 2200 * dpi && !Sleeping && pngIdle == null) { shake = 0; SetMood(Ex("shake", MiniCat.FaceDizzy), 2.2f); }
            if (moodT > 0) { moodT -= dt; busy = true; }
            if (comboT > 0) { comboT -= dt; busy = true; if (comboT <= 0) combo = 0; }
            if (comboPop > 0) comboPop = Math.Max(0, comboPop - dt * 6);
            if (comboMsgT > 0) comboMsgT -= dt;
            // buồn ngủ thì thỉnh thoảng ngáp
            if (Dozy && moodT <= 0 && t > nextYawn) { nextYawn = t + 9 + rng.NextDouble() * 8; SetMood(Ex("yawn", MiniCat.FaceYawn), 2f); }

            // chuột đậu trên đầu mèo: tò mò rồi mắt trái tim, thả tim
            if (pngIdle == null && Visible && !Sleeping && holdMode == 0)
            {
                var hd = MiniCat.Head(catX, CatY, catFacing);
                if (cfg.KbTilt != 0) using (var sm = SceneMatrix()) { var hp = new[] { hd }; sm.TransformPoints(hp); hd = hp[0]; }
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
            float nearGoal = cfg.MouseStyle == "paw" ? 1f : 0f;
            if (Math.Abs(mouseNear - nearGoal) > 0.001f) { mouseNear += Math.Sign(nearGoal - mouseNear) * Math.Min(Math.Abs(nearGoal - mouseNear), dt * 3f); busy = true; }
            // Vuốt chuột qua lại trên mèo: mỗi lần con trỏ lướt vào người mèo là một lần vuốt; 3 lần trong 4 giây thì mèo thoải mái
            bool was = overCat;
            overCat = Visible && HitCat(PointToClient(cur));
            if (overCat && !was && t - mouseT < 0.05) // chỉ tính khi con trỏ đang lướt, không tính lúc mèo tự chạy vào dưới con trỏ
            {
                strokes.Enqueue(t);
                while (strokes.Count > 0 && t - strokes.Peek() > 4) strokes.Dequeue();
                if (strokes.Count >= 3 && angryT <= 0)
                {
                    if (relaxT <= 0) { SpawnHeart(); purrT = 0.8f; cfg.Relaxes++; countDirty = true; }
                    relaxT = 3.5f; lastInput = t;
                }
            }
            if (relaxT > 0)
            {
                relaxT -= dt; busy = true;
                purrT -= dt;
                if (purrT <= 0 && moodT <= 0) { SpawnHeart(); purrT = 1.3f; }
            }
            bool usingMouse = t - mouseT < 0.9 && !Sleeping; // đang di/bấm chuột: tay trái cầm chuột, ngừng thì rút tay về

            // Mèo trắng: chạy tới phím vừa bấm; dùng chuột thì quay lưng về phía chuột và vươn đuôi ra
            if (pngIdle == null)
            {
                if (holdMode != 0) { StepHold(dt); busy = true; }
                if (landT > 0) { landT = Math.Max(0, landT - dt); busy = true; }
                float d = holdMode != 0 ? 0 : catTargetX - catX;
                catWalking = Math.Abs(d) > 0.6f;
                if (catWalking)
                {
                    catX += Math.Sign(d) * Math.Min(Math.Abs(d), dt * (90 + Math.Abs(d) * 6));
                    bool toMouse = catTargetX == PawSeatX || catTargetX == KX + KW - 20; // chỉ khi chạy ra chỗ chuột; chạy tới phím thì đã tự quay đúng hướng
                    if (toMouse && Math.Abs(d) > 8 && tailK < 0.05f && pawK < 0.05f) catFacing = d < 0 ? -1 : 1; // chạy thì nhìn về phía trước, không đi giật lùi
                    catWalk += dt * 4.5f;
                    busy = true;
                    // bụi bay sau chân sau
                    dustT -= dt;
                    if (cfg.FxDust && dustT <= 0 && !lowPower)
                    {
                        dustT = 0.06f;
                        var foot = MiniCat.World(catX, CatY, catFacing, 26, -1);
                        fxs.Add(new Fx { Kind = 0, X = foot.X, Y = foot.Y, Life = 0.45f, VX = -Math.Sign(d) * (14 + (float)rng.NextDouble() * 16),
                            VY = -6 - (float)rng.NextDouble() * 10, Size = 3 + (float)rng.NextDouble() * 2, Col = Gfx.C("D9DCE4") });
                    }
                }
                float mx = Desk.MouseX + MDX;
                string ms = cfg.MouseStyle;
                // Vừa được đặt xuống chỗ khác thì nằm yên một lúc; sau đó cứ dùng chuột (không phải đang vờn mèo) là mèo chạy lại.
                // Thao tác thật luôn được ưu tiên hơn trêu mèo.
                if (stayPut && usingMouse && !overCat && t - landedAt > 2.0) stayPut = false;
                // Thò chân: chạy ra mép bàn phím gần chuột nhất, quay mặt về phía chuột (đang vờn mèo thì mèo nằm yên cho vuốt)
                if (ms == "paw" && usingMouse && tapT <= 0 && holdMode == 0 && !stayPut && !overCat && tailK < 0.05f && !Chasing) // vừa đổi từ vươn đuôi: rút đuôi xong mới chạy
                {
                    catTargetX = mx < KX + KW / 2 ? PawSeatX : KX + KW - 20;
                    if (!catWalking && tailK < 0.05f) catFacing = mx < catX ? -1 : 1; // đuôi rút hẳn rồi mới quay
                }
                // Không thò chân: về lại trong bàn phím (góc thò chân nằm lấn ra mép), nhưng chỉ khi chân đã rút hẳn
                if (ms != "paw" && holdMode == 0 && pawK < 0.05f) catTargetX = ClampCat(catTargetX);
                // Vươn đuôi: quay lưng về phía chuột (chân rút hẳn rồi mới quay, kẻo chân bị kéo dài sang phía bên kia)
                if (ms == "tail" && usingMouse && !catWalking && tapT <= 0 && holdMode == 0 && pawK < 0.05f && !Chasing) catFacing = mx < catX ? 1 : -1;
                float tailGoal = ms == "tail" && usingMouse && holdMode == 0 && pawK < 0.05f && !Chasing && feedT <= 0 ? 1f : 0f;
                if (Math.Abs(tailK - tailGoal) > 0.001f) { tailK = tailGoal > tailK ? Math.Min(1, tailK + dt * 5f) : Math.Max(0, tailK - dt * 3f); busy = true; }
                bool atSeat = Math.Abs(catX - PawSeatX) < 1.5f || Math.Abs(catX - (KX + KW - 20)) < 1.5f; // chỉ thò chân khi đã nằm sát chuột, không vươn dài qua bàn phím
                float pawGoal = ms == "paw" && usingMouse && !catWalking && tapT <= 0 && holdMode == 0 && !stayPut && atSeat && tailK < 0.05f && !Chasing && feedT <= 0 ? 1f : 0f;
                if (Math.Abs(pawK - pawGoal) > 0.001f) { pawK = pawGoal > pawK ? Math.Min(1, pawK + dt * 6f) : Math.Max(0, pawK - dt * 5f); busy = true; }
                if (tapT > 0) { tapT -= dt; busy = true; }
            }
            if (PlayStep(dt)) busy = true; // cuộn len, cho ăn, nhắc nghỉ, WPM, họp, thành tựu

            foreach (var p in new[] { left, right })
            {
                float gx, gy;
                if (p.Press > 0) { p.Press -= dt; gx = p.TX; gy = p.TY; busy = true; }
                else if (p == left && usingMouse) { gx = Desk.MouseX + MDX; gy = Desk.MouseY - 5 + MDY; busy = true; }
                else { gx = p.RestX; gy = p.RestY; }
                float k = Math.Min(1f, dt * 32f);
                p.X += (gx - p.X) * k; p.Y += (gy - p.Y) * k;
                if (Math.Abs(gx - p.X) + Math.Abs(gy - p.Y) > 0.3f) busy = true;
            }
            float glowFade = cfg.KbFx == "luu" ? 0.7f : 4f; // đèn lưu: phím vừa bấm sáng lâu rồi tắt dần
            foreach (var c in keys) if (c.Glow > 0) { c.Glow = Math.Max(0, c.Glow - dt * glowFade); busy = true; }
            for (int i = Desk.Ripples.Count - 1; i >= 0; i--) { Desk.Ripples[i].Age += dt; if (Desk.Ripples[i].Age > 0.9f) Desk.Ripples.RemoveAt(i); }
            if (Desk.Ripples.Count > 0 || cfg.KbFx == "song" || cfg.KbFx == "tho" || cfg.KbFx == "mua" || kb.MouseLight == 1) busy = true;
            for (int i = popups.Count - 1; i >= 0; i--) { popups[i].Age += dt; if (popups[i].Age > cfg.LabelSec) popups.RemoveAt(i); }
            for (int i = hearts.Count - 1; i >= 0; i--) { hearts[i].Age += dt; if (hearts[i].Age > 1.4f) hearts.RemoveAt(i); }
            for (int i = fxs.Count - 1; i >= 0; i--)
            {
                var e = fxs[i];
                e.Age += dt; e.X += e.VX * dt; e.Y += e.VY * dt;
                if (e.Kind == 1) { e.VY += 120 * dt; e.VX *= 1 - dt * 2; } // tia lấp lánh: bắn lên rồi rơi
                else if (e.Kind == 5) { e.VY += 170 * dt; e.VX *= 1 - dt * 2.5f; }                     // pháo giấy: rơi nhanh, lắc
                else if (e.Kind == 6) { e.VY += 35 * dt; e.VX *= 1 - dt * 3; }                         // bông tuyết: rơi chậm
                else if (e.Kind == 3 || e.Kind == 4 || e.Kind == 7) { e.VX *= 1 - dt * 2.5f; e.VY *= 1 - dt * 1.2f; e.X += (float)Math.Sin(e.Age * 7 + e.Spin) * 12 * dt; } // tim, bong bóng, nốt nhạc: bay lên, đung đưa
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
            // đang thò chân lên chuột: mắt nhìn xuống chân mình
            if (pawK > 0.01f && pngIdle == null)
            {
                var hd = MiniCat.Head(catX, CatY, catFacing);
                float px = Desk.MouseX + MDX - hd.X, py = Desk.MouseY + MDY - hd.Y, pl = (float)Math.Sqrt(px * px + py * py) + 0.001f;
                tx += (px / pl * 5f - tx) * pawK; ty += (py / pl * 4.5f - ty) * pawK;
            }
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
                // một khung hình vẽ lỗi (GDI+ đôi khi ném OutOfMemory với hình suy biến) thì bỏ khung đó, không làm sập app
                try { DrawScene(g); }
                catch (OutOfMemoryException) { return; }
                catch (System.Runtime.InteropServices.ExternalException) { return; }
                catch (ArgumentException) { return; }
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

            if (cfg.KbTilt != 0) using (var sm = SceneMatrix()) g.MultiplyTransform(sm);

            // bóng đổ mềm
            for (int i = 0; i < 4; i++)
                using (var b = new SolidBrush(Color.FromArgb(14, 0, 0, 0)))
                    g.FillEllipse(b, 46 + i * 6, 278 + i * 1.5f, 236 - i * 12, 18 - i * 3);

            if (pngIdle != null) DrawPngCharacter(g, tt);

            Desk.Paint(g, kb, layout, tt, clickL, clickR, clickM, MDX, MDY);
            if (pngIdle == null) { DrawYarn(g); DrawMiniCat(g, tt); DrawFeed(g); }
            DrawWpm(g);
            DrawArms(g);
            DrawFx(g);
            DrawPopups(g);
            DrawCombo(g);
            DrawHearts(g);
            if (Sleeping || napT > 0) DrawZzz(g, tt);
            if (zoomT > 0) DrawBubble(g, Math.Round(cfg.Scale * 100) + "%", Gfx.C("9AD0FF"), Math.Min(1f, zoomT / 0.3f));
            else if (fgBlocked) DrawBubble(g, L.T("Cần quyền Admin để nghe phím", "Needs Admin to hear keys"), Gfx.C("FFD36B"), 1f);
            else if (sayT > 0) DrawBubble(g, sayMsg, sayCol, Math.Min(1f, sayT / 0.3f));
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
                Desk.Paint(dg, kb, layout, tt, clickL, clickR, clickM, MDX, MDY);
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
            float breath = (float)(0.5 + 0.5 * Math.Sin(tt * (Sleeping || relaxT > 0 ? 1.6 : 2.4))) * 1.2f;
            float y = CatY + hop;
            if (holdMode != 0)
            {
                // bóng mèo trên bàn phím: càng nhấc cao càng mờ và nhỏ, để biết thả xuống sẽ nằm đâu
                float bx = holdX + catFacing * ScruffX, h = Math.Max(0, CatY + ScruffY - holdY);
                float sk = Math.Max(0.35f, 1 - h / 220f);
                using (var sh = new SolidBrush(Color.FromArgb((int)(70 * sk), 0x2A, 0x26, 0x26)))
                    g.FillEllipse(sh, bx - 30 * sk, CatY + 1 - 4 * sk, 60 * sk, 8 * sk);
                // xách gáy: xoay quanh gáy theo góc đung đưa, mông hơi chúc xuống
                var hs = g.Save();
                g.TranslateTransform(holdX, holdY);
                float rot = swingA + holdTilt * -catFacing;
                g.RotateTransform(rot * 180f / (float)Math.PI);
                float hcx = catFacing * ScruffX, hcy = -ScruffY;
                MiniCat.DrawTail(g, catLook, hcx, hcy, catFacing, 0, 0, 0, tt);
                // chân sau: một bàn chân tròn ló ra dưới đùi, khẽ đung đưa (chân trước đã có sẵn dưới ngực)
                using (var fur = new SolidBrush(catLook.PawFur))
                using (var ol = new Pen(MiniCat.Ink, MiniCat.Line))
                {
                    float sway = Math.Max(-2f, Math.Min(2f, -swingV * 0.5f));
                    var hp = new RectangleF(hcx - catFacing * 27 - 6 + sway, hcy - 1, 12, 8);
                    g.FillEllipse(fur, hp); g.DrawEllipse(ol, hp);
                }
                MiniCat.DrawBody(g, catLook, hcx, hcy, catFacing, eyes, false, 0, 0, false, breath, lookX, lookY, tt, AccNow);
                g.Restore(hs);
                return;
            }
            var ls = g.Save();
            if (landT > 0)
            {
                // đáp xuống: bẹp ra một chút rồi nảy lại
                float lk = (float)Math.Sin(landT / 0.3f * Math.PI) * 0.12f;
                g.TranslateTransform(catX, CatY + 4); g.ScaleTransform(1 + lk, 1 - lk); g.TranslateTransform(-catX, -(CatY + 4));
            }
            if (!passwordFocus) MiniCat.DrawTail(g, catLook, catX, y, catFacing, tailK, Desk.MouseX + MDX, Desk.MouseY - 4 + MDY, tt); // nhập mật khẩu: đuôi đang che mắt
            MiniCat.DrawBody(g, catLook, catX, y, catFacing, eyes, catWalking, catWalk, Gfx.Clamp(tapT / 0.22f, 0, 1),
                passwordFocus, breath, lookX, lookY, tt, AccNow,
                passwordFocus ? 0 : pawK, Desk.MouseX + MDX, Desk.MouseY - 5 + MDY, Math.Max(clickL, Math.Max(clickR, clickM))); // thò chân lên chuột
            g.Restore(ls);
        }

        // Chọn biểu cảm theo tình huống, cái nào quan trọng hơn đứng trước
        int CurrentFace()
        {
            if (forceFace >= 0) return forceFace;
            if (angryT > 0) return MiniCat.FaceAngry;                 // bị vuốt dồn dập
            if (happyT > 0) return MiniCat.FaceHappy;                 // được vuốt, đủ mốc 100 phím
            if (moodT > 0) return mood;                               // phản ứng với phím tắt, gõ nhanh, lắc chuột…
            if (holdMode == 1) return Math.Abs(swingV) > 2.2f ? MiniCat.FaceExcited : MiniCat.FaceHappy; // bị xách đung đưa: khoái chí
            if (holdMode == 2) return MiniCat.FaceSurprised;          // đang rơi
            if (napT > 0) return MiniCat.FaceSleep;                   // ăn no rồi ngủ một giấc
            if (relaxT > 0) return MiniCat.FaceRelax;                 // được vuốt qua vuốt lại: lim dim, rừ rừ
            if (comboT > 0 && combo >= 60) return MiniCat.FaceFocus;  // gõ một mạch thật dài: tập trung cao độ
            if (fgBlocked) return MiniCat.FaceSad;                    // không nghe được phím trong app quyền Admin
            if (Sleeping) return MiniCat.FaceSleep;
            if (hoverT > 5f) return MiniCat.FaceShy;                  // vuốt đầu lâu quá: ngại đỏ mặt
            if (hoverT > 1.6f) return MiniCat.FaceLove;               // để chuột trên đầu lâu: mắt trái tim
            if (hoverT > 0.2f) return MiniCat.FaceCurious;            // chuột vừa lại gần đầu
            if (Dozy) return MiniCat.FaceSleepy;
            if (blinkT > 0) return MiniCat.FaceBlink;
            if (judgeT > 0) return MiniCat.FaceJudge;                 // ngồi không lâu: nhìn khinh khỉnh
            return MiniCat.FaceNormal;
        }

        // Hiệu ứng bắn lên từ phím vừa bấm: sao, tim, bong bóng, pháo giấy, bông tuyết, nốt nhạc
        public static readonly string[] TypeFxIds = { "sao", "tim", "bong", "phao", "tuyet", "nhac" };
        public static string TypeFxName(string id)
        {
            switch (id)
            {
                case "tim": return L.T("Trái tim", "Hearts");
                case "bong": return L.T("Bong bóng", "Bubbles");
                case "phao": return L.T("Pháo giấy", "Confetti");
                case "tuyet": return L.T("Bông tuyết", "Snow");
                case "nhac": return L.T("Nốt nhạc", "Notes");
                default: return L.T("Ngôi sao", "Stars");
            }
        }

        Color FxColor(float hue, float s)
        {
            if (cfg.TypeFxCol == "") return Gfx.Hsv(hue, s, 1f);
            var c = Gfx.C(cfg.TypeFxCol);
            return Gfx.Lerp(c, Color.White, (float)rng.NextDouble() * 0.3f); // một màu, sáng tối khác nhau chút
        }

        void SpawnTypeFx(float x, float y)
        {
            float hue = (float)rng.NextDouble();
            int n = new[] { 3, 6, 10 }[Math.Max(0, Math.Min(2, cfg.TypeFxAmt))];
            if (lowPower) n = Math.Min(n, 2); // chạy pin: ít hạt hơn
            float sz = new[] { 0.75f, 1f, 1.4f }[Math.Max(0, Math.Min(2, cfg.TypeFxSize))];
            string kind = cfg.TypeFx;
            fxs.Add(new Fx { Kind = 2, X = x, Y = y, Life = 0.35f, Size = sz, Col = FxColor(hue, 0.5f) }); // vòng sáng lan ra từ phím
            for (int i = 0; i < n; i++)
            {
                double a = -Math.PI / 2 + (rng.NextDouble() - 0.5) * 2.4;
                float r1 = (float)rng.NextDouble(), r2 = (float)rng.NextDouble();
                var e = new Fx { X = x, Y = y - 4, Spin = (float)rng.NextDouble() * 6, Col = FxColor(hue + i * 0.12f, 0.6f) };
                switch (kind)
                {
                    case "tim":
                        e.Kind = 3; e.Life = 1.0f; e.Size = (5 + r1 * 3) * sz;
                        e.VX = (float)Math.Cos(a) * (30 + r2 * 30); e.VY = -45 - r2 * 35;
                        break;
                    case "bong":
                        e.Kind = 4; e.Life = 1.2f; e.Size = (2.5f + r1 * 3) * sz;
                        e.VX = (float)Math.Cos(a) * (25 + r2 * 25); e.VY = -30 - r2 * 30;
                        e.Col = cfg.TypeFxCol == "" ? Gfx.Hsv(0.5f + r1 * 0.2f, 0.35f, 1f) : e.Col;
                        break;
                    case "phao":
                        e.Kind = 5; e.Life = 0.9f; e.Size = (2.5f + r1 * 1.5f) * sz;
                        e.VX = (float)Math.Cos(a) * (70 + r2 * 70); e.VY = (float)Math.Sin(a) * (110 + r2 * 60);
                        break;
                    case "tuyet":
                        e.Kind = 6; e.Life = 1.1f; e.Size = (3.5f + r1 * 2) * sz;
                        e.VX = (float)Math.Cos(a) * (40 + r2 * 40); e.VY = (float)Math.Sin(a) * (55 + r2 * 30);
                        e.Col = cfg.TypeFxCol == "" ? Gfx.Hsv(0.55f + r1 * 0.1f, 0.25f, 1f) : e.Col;
                        break;
                    case "nhac":
                        e.Kind = 7; e.Life = 1.1f; e.Size = (4 + r1 * 2) * sz;
                        e.VX = (float)Math.Cos(a) * (25 + r2 * 30); e.VY = -40 - r2 * 30;
                        break;
                    default:
                        e.Kind = 1; e.Life = 0.7f; e.Size = (4.5f + r1 * 2.5f) * sz;
                        float sp = 80 + r2 * 60;
                        e.VX = (float)Math.Cos(a) * sp; e.VY = (float)Math.Sin(a) * sp;
                        break;
                }
                fxs.Add(e);
            }
            if (fxs.Count > 120) fxs.RemoveRange(0, fxs.Count - 120);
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
                else if (e.Kind == 3)
                {
                    float fade = Math.Min(1f, (1 - k) * 2.5f);
                    DrawHeart(g, e.X, e.Y, e.Size * 2.2f * (0.7f + 0.3f * Math.Min(1f, e.Age * 6)), Gfx.A(e.Col, (int)(255 * fade)));
                }
                else if (e.Kind == 4)
                {
                    // bong bóng xà phòng: viền màu, đốm sáng; cuối đời thì "bụp" to ra
                    float pop = k > 0.85f ? 1 + (k - 0.85f) * 4 : 1;
                    float r = e.Size * (0.8f + 0.4f * Math.Min(1f, e.Age * 3)) * pop;
                    using (var b = new SolidBrush(Gfx.A(e.Col, (int)(60 * a)))) g.FillEllipse(b, e.X - r, e.Y - r, 2 * r, 2 * r);
                    using (var p = new Pen(Gfx.A(Gfx.Shade(e.Col, 0.8f), (int)(230 * a)), 1f)) g.DrawEllipse(p, e.X - r, e.Y - r, 2 * r, 2 * r);
                    using (var b = new SolidBrush(Color.FromArgb((int)(220 * a), 255, 255, 255))) g.FillEllipse(b, e.X - r * 0.55f, e.Y - r * 0.6f, r * 0.5f, r * 0.4f);
                }
                else if (e.Kind == 5)
                {
                    // mẩu giấy màu lật vòng vòng
                    var st = g.Save();
                    g.TranslateTransform(e.X, e.Y);
                    g.RotateTransform((e.Spin + e.Age * 9) * 57.3f);
                    float flip = (float)Math.Abs(Math.Cos(e.Age * 12 + e.Spin)) * 0.8f + 0.2f;
                    using (var b = new SolidBrush(Gfx.A(e.Col, (int)(255 * a)))) g.FillRectangle(b, -e.Size, -e.Size * 0.45f * flip, e.Size * 2, e.Size * 0.9f * flip);
                    g.Restore(st);
                }
                else if (e.Kind == 6)
                {
                    // bông tuyết 6 cánh
                    float r = e.Size, rot = e.Spin + e.Age * 2;
                    using (var p = new Pen(Gfx.A(e.Col, (int)(255 * a)), 1.3f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    using (var o = new Pen(Gfx.A(Gfx.Shade(e.Col, 0.6f), (int)(160 * a)), 2.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        foreach (var pen in new[] { o, p })
                            for (int i = 0; i < 3; i++)
                            {
                                double an = rot + i * Math.PI / 3;
                                float cx = (float)Math.Cos(an) * r, cy = (float)Math.Sin(an) * r;
                                g.DrawLine(pen, e.X - cx, e.Y - cy, e.X + cx, e.Y + cy);
                            }
                }
                else if (e.Kind == 7)
                {
                    // nốt nhạc: đầu nốt nghiêng + thân + cờ
                    float r = e.Size, fade = Math.Min(1f, (1 - k) * 2.5f);
                    var col = Gfx.A(e.Col, (int)(255 * fade));
                    var st = g.Save();
                    g.TranslateTransform(e.X, e.Y);
                    g.RotateTransform((float)Math.Sin(e.Age * 5 + e.Spin) * 12);
                    using (var o = new Pen(Gfx.A(Gfx.Shade(e.Col, 0.5f), (int)(200 * fade)), 1f))
                    using (var b = new SolidBrush(col))
                    using (var p = new Pen(col, r * 0.22f))
                    {
                        g.FillEllipse(b, -r * 0.6f, -r * 0.35f, r * 1.1f, r * 0.75f);
                        g.DrawEllipse(o, -r * 0.6f, -r * 0.35f, r * 1.1f, r * 0.75f);
                        g.DrawLine(p, r * 0.4f, 0, r * 0.4f, -r * 1.7f);
                        g.DrawBezier(p, r * 0.4f, -r * 1.7f, r * 0.9f, -r * 1.4f, r * 1.1f, -r * 1.1f, r * 0.8f, -r * 0.7f);
                    }
                    g.Restore(st);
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
            if (frameDc != IntPtr.Zero)
            {
                var size = new Native.SIZE(frame.Width, frame.Height);
                var src = new Native.POINT(0, 0);
                var dst = new Native.POINT(Left, Top);
                var blend = new Native.BLENDFUNCTION { BlendOp = 0, BlendFlags = 0, SourceConstantAlpha = (byte)(255 * Gfx.Clamp(cfg.Opacity, 0.2f, 1f)), AlphaFormat = 1 };
                Native.UpdateLayeredWindow(Handle, IntPtr.Zero, ref dst, ref size, frameDc, ref src, 0, ref blend, 2 /*ULW_ALPHA*/);
                return;
            }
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
            if (mode == "popups")
            {
                // bảng chọn màu + bảng chọn nét mặt (để kiểm tra giao diện)
                var cp = new ColorPopup(Gfx.C("F28C28")) { Location = new Point(-3000, -3000) };
                var fp = new FacePopup(f, "save", delegate(int? x) { }) { Location = new Point(-3000, -3000) };
                using (var sheet = new Bitmap(cp.Width + fp.Width + 30, Math.Max(cp.Height, fp.Height) + 20))
                using (var g = Graphics.FromImage(sheet))
                using (var a = new Bitmap(cp.Width, cp.Height))
                using (var b = new Bitmap(fp.Width, fp.Height))
                {
                    g.Clear(Gfx.C("808080"));
                    cp.DrawToBitmap(a, new Rectangle(0, 0, cp.Width, cp.Height));
                    fp.DrawToBitmap(b, new Rectangle(0, 0, fp.Width, fp.Height));
                    g.DrawImage(a, 10, 10); g.DrawImage(b, cp.Width + 20, 10);
                    sheet.Save(path);
                }
                cp.Dispose(); fp.Dispose();
                f.tray.Visible = false; f.tray.Dispose();
                return;
            }            if (mode == "mice")
            {
                // mọi kiểu chuột, mỗi hàng một màu
                string[] styles = { "inkwhite", "rgb", "carbon", "milkpink" };
                const int cs = 180;
                using (var sheet = new Bitmap(cs * Desk.MouseShapeCount, cs * styles.Length))
                using (var g = Graphics.FromImage(sheet))
                {
                    g.Clear(Gfx.C("EEF1F6"));
                    for (int r = 0; r < styles.Length; r++)
                        for (int i = 0; i < Desk.MouseShapeCount; i++)
                            using (var b = Desk.MousePreview(KbStyle.Find(styles[r]), i, cs)) g.DrawImage(b, i * cs, r * cs);
                    sheet.Save(path);
                }
                f.tray.Visible = false; f.tray.Dispose();
                return;
            }            if (mode == "breeds")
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
            if (mode == "acc")
            {
                // mọi phụ kiện, mỗi ô một món (mèo trắng, mèo mun, Ba Tư, lông xù xen kẽ)
                f.cfg.Png1 = ""; f.LoadPngs(); f.layout = new KeyLayout("60"); f.SetupPaws();
                f.catFacing = -1; f.catX = 150; f.tapT = 0; f.tailK = 0; f.catWalking = false; f.t = 100; f.lastInput = 100;
                var items = new List<CatAcc>();
                foreach (var h in CatAcc.HeadIds) if (h != "") items.Add(new CatAcc { Head = h });
                foreach (var n2 in CatAcc.NeckIds) if (n2 != "") items.Add(new CatAcc { Neck = n2 });
                foreach (var fc in CatAcc.FaceIds) if (fc != "") items.Add(new CatAcc { Face = fc });
                items.Add(new CatAcc { Head = "vuongmien", Neck = "chuong", Face = "kinhtim" });
                items.Add(new CatAcc { Head = "tainghe", Neck = "khan", Face = "kinhram" });
                // đổi màu + hiệu ứng
                items.Add(new CatAcc { Head = "mulen", Neck = "bandana", HeadCol = Gfx.C("F2558A"), NeckCol = Gfx.C("47B881") });
                items.Add(new CatAcc { Head = "tainghe", Face = "kinhtron", HeadCol = Gfx.C("FFB547"), FaceCol = Gfx.C("D94F8C") });
                items.Add(new CatAcc { Head = "vuongmien", Neck = "chuong", Fx = "laplanh" });
                items.Add(new CatAcc { Head = "haoquang", Neck = "huychuong", Fx = "phatsang" });
                items.Add(new CatAcc { Head = "mutiec", Neck = "nobuom", Face = "kinhtim", Fx = "cauvong" });
                items.Add(new CatAcc { Head = "no", Neck = "chuong", Fx = "nhun" });
                string[] looks = { "trang", "den", "batu", "mainecoon", "tamthe", "xiem" };
                const int cw = 210, ch = 175;
                using (var sheet = new Bitmap(cw * 4, ch * ((items.Count + 3) / 4)))
                using (var g = Graphics.FromImage(sheet))
                using (var font = new Font("Segoe UI", 13f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (var tb = new SolidBrush(Gfx.C("40444F")))
                {
                    g.Clear(Gfx.C("EEF1F6"));
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = TextRenderingHint.AntiAlias;
                    for (int i = 0; i < items.Count; i++)
                    {
                        var a = items[i];
                        f.catAcc = a; f.catLook = CatColors.Find(looks[i % looks.Length]);
                        string nm = a.Fx != "" ? CatAcc.FxName(a.Fx) : !a.HeadCol.IsEmpty ? L.T("Đổi màu", "Recolored")
                            : a.Head != "" && a.Neck != "" ? L.T("Phối đồ", "Mix") : CatAcc.Name(a.Head + a.Neck + a.Face);
                        var st = g.Save();
                        g.TranslateTransform((i % 4) * cw, (i / 4) * ch);
                        g.DrawString(nm, font, tb, 8, 6);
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
                    "Giật mình", "Lo lắng", "Yêu", "Chóng mặt", "Tự hào", "Nháy mắt", "Tò mò", "Buồn",
                    "Cười lớn (haha)", "Khóc (huhu)", "Ngại (vuốt lâu)", "Ngầu (combo 50)", "Ngáp", "Tập trung (combo 60)", "Thoải mái (được vuốt)" };
                const int cw = 210, ch = 190;
                using (var sheet = new Bitmap(cw * 4, ch * ((MiniCat.FaceCount + 3) / 4)))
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
            if (mode == "mouse")
            {
                // Mèo dùng chuột: thò chân (đang vươn / đặt hẳn lên chuột), vươn đuôi; ở 3 màu lông
                f.cfg.Png1 = ""; f.LoadPngs(); f.cfg.PetName = "";
                f.cfg.KbStyleId = KbStyle.All[0].Id; f.layout = new KeyLayout("60"); f.SetupPaws(); f.ResolveLook();
                using (var sheet = new Bitmap((int)W * 3, (int)H * 2))
                using (var g = Graphics.FromImage(sheet))
                {
                    g.Clear(Gfx.C("EEF1F6"));
                    for (int i = 0; i < 6; i++)
                    {
                        // 6 lúc khều chuột: đặt chân (nhìn xuống chân), bấm (vui), chuột phải (ngạc nhiên), bấm đúp (cười), cuộn (tò mò), cuộn mãi (chóng mặt)
                        int[] faces = { MiniCat.FaceNormal,MiniCat.FaceHappy, MiniCat.FaceSurprised, MiniCat.FaceLaugh, MiniCat.FaceCurious, MiniCat.FaceDizzy };
                        f.t = 100; f.lastInput = 100; f.mouseT = 100; f.tapT = 0; f.catWalking = false;
                        f.clickL = i == 1 || i == 3 ? 1 : 0; f.clickR = i == 2 ? 1 : 0;
                        f.popups.Clear(); f.hearts.Clear(); f.fxs.Clear(); foreach (var k in f.keys) k.Glow = 0;
                        f.cfg.CatCol = CatColors.All[(i / 3) * 2 % CatColors.All.Length].Id; f.ResolveLook();
                        f.catX = f.PawSeatX; f.catFacing = -1; f.pawK = 1f; f.tailK = 0f;
                        f.forceFace = faces[i];
                        f.mouseNear = 1; f.lookX = -3.6f; f.lookY = 3.2f; // nhìn xuống chân
                        var st = g.Save();
                        g.TranslateTransform((i % 3) * W, (i / 3) * H);
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        g.TextRenderingHint = TextRenderingHint.AntiAlias;
                        f.DrawScene(g);
                        g.Restore(st);
                        f.clickL = f.clickR = 0;
                    }
                    f.forceFace = -1;
                    sheet.Save(path);
                }
                f.tray.Visible = false; f.tray.Dispose();
                return;
            }
            if (mode == "hold")
            {
                // Nhấc mèo: xách lên, đung đưa trái / phải, đang rơi, vừa đáp xuống chỗ mới
                f.cfg.Png1 = ""; f.LoadPngs(); f.cfg.PetName = "";
                f.cfg.KbStyleId = KbStyle.All[0].Id; f.layout = new KeyLayout("60"); f.SetupPaws(); f.ResolveLook();
                using (var sheet = new Bitmap((int)W * 3, (int)H * 2))
                using (var g = Graphics.FromImage(sheet))
                {
                    g.Clear(Gfx.C("EEF1F6"));
                    float[] hx = { 150, 110, 200, 180, 230, 120 }, hy = { 120, 90, 110, 150, 0, 0 }, sa = { 0, 0.7f, -0.6f, 0.1f, 0, 0 };
                    int[] modes = { 1, 1, 1, 2, 0, 0 };
                    for (int i = 0; i < 6; i++)
                    {
                        f.t = 100; f.lastInput = 100; f.mouseT = 0; f.tapT = 0; f.catWalking = false; f.moodT = 0;
                        f.popups.Clear(); f.hearts.Clear(); f.fxs.Clear(); foreach (var k in f.keys) k.Glow = 0;
                        f.cfg.CatCol = CatColors.All[i % 3 * 2 % CatColors.All.Length].Id; f.ResolveLook();
                        f.catFacing = i % 2 == 0 ? -1 : 1; f.pawK = 0; f.tailK = 0;
                        f.holdMode = modes[i]; f.holdX = hx[i]; f.holdY = hy[i]; f.swingA = sa[i]; f.swingV = i == 1 ? 3 : 0;
                        f.holdTilt = modes[i] == 1 ? 0.16f : 0.05f; f.landT = 0;
                        f.catX = hx[i];
                        if (i == 4) { f.landX = 210; f.Land(); f.landT = 0.22f; f.moodT = 0; }
                        if (i == 5) { f.landX = 100; f.Land(); f.landT = 0; }
                        var st = g.Save();
                        g.TranslateTransform((i % 3) * W, (i / 3) * H);
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        g.TextRenderingHint = TextRenderingHint.AntiAlias;
                        f.DrawScene(g);
                        g.Restore(st);
                    }
                    f.holdMode = 0;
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
                            f.SpawnTypeFx(kc.CX, kc.CY);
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
            if (mode == "fx")
            {
                // hiệu ứng bàn phím, góc nghiêng, hiệu ứng gõ, chuột
                f.cfg.Png1 = ""; f.LoadPngs(); f.cfg.PetName = ""; f.cfg.Labels = false;
                f.cfg.KbStyleId = KbStyle.All[0].Id; f.cfg.CatCol = "trang"; f.cfg.AccHead = ""; f.cfg.AccNeck = ""; f.cfg.AccFace = ""; f.cfg.AccFx = "";
                f.layout = new KeyLayout("65"); f.SetupPaws();
                string[] titles = new string[16];
                using (var sheet = new Bitmap((int)W * 4, (int)H * 4))
                using (var g = Graphics.FromImage(sheet))
                using (var font = new Font("Segoe UI", 13f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (var tb = new SolidBrush(Gfx.C("40444F")))
                {
                    g.Clear(Gfx.C("EEF1F6"));
                    for (int i = 0; i < 16; i++)
                    {
                        f.t = 100; f.lastInput = 100; f.mouseT = -10; f.tapT = 0; f.tailK = 0; f.catWalking = false;
                        f.popups.Clear(); f.hearts.Clear(); f.fxs.Clear(); Desk.Ripples.Clear(); foreach (var k in f.keys) k.Glow = 0;
                        f.cfg.KbTilt = 0; f.cfg.KbFx = ""; f.cfg.MShape = -1; f.cfg.MLight = 0; f.cfg.MWire = true; f.cfg.MCol = "";
                        f.cfg.TypeFx = "sao"; f.cfg.TypeFxCol = ""; f.cfg.KbStyleId = KbStyle.All[0].Id;
                        var kc = f.keyMap['G'];
                        string title = "";
                        switch (i)
                        {
                            case 0: f.cfg.KbTilt = -10; title = "Nghiêng ↺ 10°"; break;
                            case 1: f.cfg.KbTilt = 20; title = "Nghiêng ↻ 20°"; break;
                            case 2: f.cfg.KbFx = "gon"; Desk.Ripples.Add(new Desk.Ripple { X = kc.CX, Y = kc.CY, Age = 0.22f }); title = "Gợn sóng"; break;
                            case 3: f.cfg.KbFx = "nay"; Desk.Ripples.Add(new Desk.Ripple { X = kc.CX, Y = kc.CY, Age = 0.18f }); title = "Phím nảy"; break;
                            case 4: f.cfg.KbFx = "song"; title = "Sóng màu"; break;
                            case 5: f.cfg.KbFx = "mua"; f.cfg.KbStyleId = "neon"; title = "Mưa đèn (neon)"; break;
                            case 6: f.cfg.KbFx = "luu"; title = "Đèn lưu";
                                { int j = 0; foreach (char ch in "HELO") f.keyMap[ch].Glow = 1f - j++ * 0.22f; } break;
                            case 7: f.cfg.KbFx = "tho"; title = "Nhịp thở"; break;
                            case 8: case 9: case 10: case 11: case 12: case 13:
                                f.cfg.TypeFx = TypeFxIds[i - 8]; title = "Gõ: " + TypeFxName(TypeFxIds[i - 8]);
                                if (i == 12) f.cfg.TypeFxCol = "7CC6FF";
                                break;
                            case 14: f.cfg.MShape = 3; f.cfg.MLight = 1; f.cfg.MWire = false; f.cfg.MCol = "FFE3EC"; title = "Chuột tai mèo, RGB, không dây"; break;
                            case 15: f.cfg.MShape = 4; f.cfg.MLight = 2; f.cfg.KbStyleId = "rgb"; title = "Chuột tròn, đèn phím"; break;
                        }
                        f.ResolveLook();
                        f.catFacing = 1; f.catX = f.ClampCat(kc.CX + f.catFacing * MiniCat.FrontPawX);
                        if (i >= 8 && i <= 13)
                        {
                            kc.Glow = 1; f.tapT = 0.2f;
                            f.SpawnTypeFx(kc.CX, kc.CY);
                            float age = i == 9 || i == 13 || i == 10 ? 0.5f : 0.25f;
                            foreach (var e in f.fxs) { e.Age = Math.Min(age, e.Life * 0.6f); e.X += e.VX * age; e.Y += e.VY * age; }
                        }
                        if (i >= 14) { f.mouseT = 100; f.tailK = 1; }
                        var st = g.Save();
                        g.TranslateTransform((i % 4) * W, (i / 4) * H);
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        g.TextRenderingHint = TextRenderingHint.AntiAlias;
                        g.DrawString(title, font, tb, 8, 6);
                        f.DrawScene(g);
                        g.Restore(st);
                    }
                    sheet.Save(path);
                }
                Desk.Fx = "";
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
            var sf = new SettingsForm(f, page >= 10 ? page - 10 : page, page >= 10) { StartPosition = FormStartPosition.Manual, Location = new Point(-6000, -6000), ShowInTaskbar = false };
            sf.Show();
            Application.DoEvents();
            sf.Sync();
            if (scroll > 0) sf.ScrollCurrent(scroll);
            string q = Environment.GetEnvironmentVariable("MEO_SHOT_SEARCH"); // kiểm tra tìm kiếm: ">từ" = tìm rồi tới kết quả đầu
            if (!string.IsNullOrEmpty(q)) sf.TrySearch(q.TrimStart('>'), q.StartsWith(">"));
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
