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
[assembly: System.Reflection.AssemblyVersion("1.5.0.0")]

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
            // --settings-shot <file.png> [vi|en] [trang 0-3]: chụp cửa sổ Cài đặt với dữ liệu mẫu (để kiểm tra)
            if (args.Length >= 2 && args[0] == "--settings-shot")
            {
                int pg = 0;
                if (args.Length >= 4) int.TryParse(args[3], out pg);
                CatForm.ExportSettingsShot(args[1], args.Length >= 3 ? args[2] : null, pg);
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

    // ================= Chủ đề =================
    class Theme
    {
        public string Id, Name, NameEn;
        public string DisplayName { get { return L.En ? NameEn : Name; } }
        public int Pattern;         // 0 trơn, 1 mướp sọc, 2 tam thể, 3 tuxedo
        public int Glow;             // 0 không, 1 RGB cầu vồng, 2 neon 2 màu
        public bool Rgb, Neon;
        public Color Fur, FurLight, Paw, Rim, Eye, Pupil, InnerEar, Nose, Line, Whisker, Blush, Stripe, Patch2;
        public Color KbBody, KbPlate, Cap, CapShade, Accent1, Accent2, Press, MouseCol, LabelBg, LabelFg;
        public Color Arm; // màu cánh tay (gấu trúc: đen); CharArt.Effective điền vào

        static Color C(string h, int a = 255) { return Gfx.C(h, a); }

        public Theme Clone() { return (Theme)MemberwiseClone(); }

        // Chủ đề "Tùy chỉnh" dựng từ các màu người dùng nhập
        public static Theme Custom(Settings s)
        {
            var b = All[0].Clone();
            b.Id = "custom"; b.Name = "Tùy chỉnh · Màu của bạn"; b.NameEn = "Custom · Your colors";
            Color fur = Gfx.C(s.CFur), pink = Gfx.C(s.CPink);
            bool dark = Gfx.Lum(fur) < 0.45f;
            b.Fur = fur; b.FurLight = Gfx.Tint(fur, 0.32f);
            b.Paw = Gfx.C(s.CPaw); b.Eye = Gfx.C(s.CEye); b.Pupil = Gfx.C("141418");
            b.Rim = dark ? Gfx.C("FFFFFF", 115) : Gfx.A(Gfx.Shade(fur, 0.35f), 90);
            b.InnerEar = Gfx.A(pink, dark ? 170 : 220); b.Nose = pink; b.Blush = Gfx.A(pink, 70);
            b.Line = dark ? Gfx.Tint(fur, 0.55f) : Gfx.Shade(fur, 0.5f);
            b.Whisker = dark ? Gfx.C("E8E8F0", 160) : Gfx.A(Gfx.Shade(fur, 0.6f), 200);
            b.Pattern = Math.Max(0, Math.Min(3, s.CPattern)); b.Stripe = Gfx.C(s.CPatternCol); b.Patch2 = Gfx.C("2F2B2B");
            return b;
        }

        public static readonly Theme[] All = {
            new Theme { Id = "mun", Name = "Đen mun · Bàn phím kem", NameEn = "Jet Black · Cream Keyboard",
                Fur = C("1E1E24"), FurLight = C("40404E"), Paw = C("1E1E24"), Rim = C("FFFFFF", 115),
                Eye = C("C8E063"), Pupil = C("101014"), InnerEar = C("E58C9C", 170), Nose = C("E58C9C"),
                Line = C("9A9AA8"), Whisker = C("E1E1EB", 150), Blush = C("E58C9C", 60),
                KbBody = C("3A332D"), KbPlate = C("4C433B"), Cap = C("F3EBDD"), CapShade = C("C4B8A4"),
                Accent1 = C("F2A65A"), Accent2 = C("9CCB86"), Press = C("FFB866"), MouseCol = C("F3EBDD"),
                LabelBg = C("23232A"), LabelFg = C("FFFFFF") },

            new Theme { Id = "cam", Name = "Cam mướp · Bạc hà", NameEn = "Orange Tabby · Mint", Pattern = 1,
                Fur = C("EE9B45"), FurLight = C("FFC98A"), Paw = C("FBD3A4"), Stripe = C("C4651F"), Rim = C("3A2210", 70),
                Eye = C("9ED26A"), Pupil = C("1E1A14"), InnerEar = C("F7B2A0", 220), Nose = C("E2747A"),
                Line = C("7A4423"), Whisker = C("FFF4E6", 200), Blush = C("FF7F7F", 60),
                KbBody = C("4E9B8E"), KbPlate = C("6DB8A9"), Cap = C("F4FBF8"), CapShade = C("B9D6CE"),
                Accent1 = C("F6C26B"), Accent2 = C("F49A9A"), Press = C("FFD36B"), MouseCol = C("F4FBF8"),
                LabelBg = C("2E6B60"), LabelFg = C("FFFFFF") },

            new Theme { Id = "trang", Name = "Trắng tuyết · Hồng pastel", NameEn = "Snow White · Pastel Pink",
                Fur = C("F4F1EC"), FurLight = C("FFFFFF"), Paw = C("F4F1EC"), Rim = C("5A4A55", 85),
                Eye = C("7EC4F0"), Pupil = C("1C2433"), InnerEar = C("F5AFC0", 230), Nose = C("F29BB0"),
                Line = C("A0949A"), Whisker = C("B8ADB2", 210), Blush = C("FF9CB5", 85),
                KbBody = C("E59BB4"), KbPlate = C("F3BED0"), Cap = C("FFF8FB"), CapShade = C("E6C6D2"),
                Accent1 = C("B79CE8"), Accent2 = C("8FD3C1"), Press = C("FF8FB6"), MouseCol = C("FFF8FB"),
                LabelBg = C("C2577E"), LabelFg = C("FFFFFF") },

            new Theme { Id = "xam", Name = "Xám khói · Gaming RGB", NameEn = "Smoky Grey · Gaming RGB", Glow = 1, Rgb = true,
                Fur = C("697281"), FurLight = C("9AA3B1"), Paw = C("697281"), Rim = C("FFFFFF", 95),
                Eye = C("F4C542"), Pupil = C("15161A"), InnerEar = C("C79AA6", 210), Nose = C("B67F8C"),
                Line = C("3B4049"), Whisker = C("E5E8EE", 170), Blush = C("E58C9C", 45),
                KbBody = C("16181D"), KbPlate = C("20232A"), Cap = C("2B303A"), CapShade = C("101216"),
                Accent1 = C("7C5CFF"), Accent2 = C("00C8FF"), Press = C("00E5FF"), MouseCol = C("2B303A"),
                LabelBg = C("101216"), LabelFg = C("7DF9FF") },

            new Theme { Id = "tamthe", Name = "Tam thể · Oải hương", NameEn = "Calico · Lavender", Pattern = 2,
                Fur = C("FBF8F3"), FurLight = C("FFFFFF"), Paw = C("FBF8F3"), Stripe = C("F0A04E"), Patch2 = C("2F2B2B"), Rim = C("4A3A30", 85),
                Eye = C("A6D86B"), Pupil = C("1E2216"), InnerEar = C("F5B1A6", 220), Nose = C("F09C9C"),
                Line = C("A09088"), Whisker = C("BCB0A8", 210), Blush = C("FF9C9C", 75),
                KbBody = C("8E7DD6"), KbPlate = C("AFA0EA"), Cap = C("F8F5FF"), CapShade = C("D2C9F0"),
                Accent1 = C("FFC56E"), Accent2 = C("FF9DB8"), Press = C("FFB86B"), MouseCol = C("F8F5FF"),
                LabelBg = C("5E4FB0"), LabelFg = C("FFFFFF") },

            new Theme { Id = "tuxedo", Name = "Tuxedo · Gỗ ấm", NameEn = "Tuxedo · Warm Wood", Pattern = 3,
                Fur = C("1C1C22"), FurLight = C("3E3E4C"), Paw = C("F7F5F0"), Stripe = C("F7F5F0"), Rim = C("FFFFFF", 115),
                Eye = C("D8E26A"), Pupil = C("101014"), InnerEar = C("E58C9C", 170), Nose = C("E58C9C"),
                Line = C("9696A2"), Whisker = C("E8E8F0", 170), Blush = C("E58C9C", 55),
                KbBody = C("7A4E2E"), KbPlate = C("9A6842"), Cap = C("F3E6D3"), CapShade = C("C9B29A"),
                Accent1 = C("5E8C61"), Accent2 = C("D96C4F"), Press = C("FFC46B"), MouseCol = C("F3E6D3"),
                LabelBg = C("4A2F1C"), LabelFg = C("FFF1DC") },

            new Theme { Id = "neon", Name = "Đêm Neon · Cyberpunk", NameEn = "Neon Night · Cyberpunk", Glow = 2, Neon = true,
                Fur = C("15151E"), FurLight = C("30304A"), Paw = C("15151E"), Rim = C("FF4FD8", 150),
                Eye = C("4DF3FF"), Pupil = C("0A0A14"), InnerEar = C("FF4FD8", 170), Nose = C("FF7BE0"),
                Line = C("8C8CB0"), Whisker = C("9EF8FF", 170), Blush = C("FF4FD8", 60),
                KbBody = C("0E0E16"), KbPlate = C("181826"), Cap = C("20203A"), CapShade = C("09090F"),
                Accent1 = C("FF4FD8"), Accent2 = C("4DF3FF"), Press = C("4DF3FF"), MouseCol = C("20203A"),
                LabelBg = C("0E0E16"), LabelFg = C("4DF3FF") },
        };

        public static Theme Find(string id)
        {
            foreach (var t in All) if (t.Id == id) return t;
            return All[0];
        }
    }

    // ================= Menu giao diện tối =================
    class DarkColors : ProfessionalColorTable
    {
        static readonly Color Bg = Color.FromArgb(255, 32, 32, 40), Hover = Color.FromArgb(255, 52, 52, 66), Border = Color.FromArgb(255, 58, 58, 72);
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
        public override Color CheckBackground { get { return Color.FromArgb(255, 108, 99, 255); } }
        public override Color CheckSelectedBackground { get { return Color.FromArgb(255, 128, 120, 255); } }
        public override Color CheckPressedBackground { get { return Color.FromArgb(255, 128, 120, 255); } }
        public override Color ButtonSelectedBorder { get { return Hover; } }
    }

    class DarkRenderer : ToolStripProfessionalRenderer
    {
        public DarkRenderer() : base(new DarkColors()) { RoundedEdges = true; }
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled ? Color.FromArgb(235, 235, 245) : Color.FromArgb(150, 150, 168);
            base.OnRenderItemText(e);
        }
        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = Color.FromArgb(200, 200, 215);
            base.OnRenderArrow(e);
        }
        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = e.ImageRectangle;
            var box = new RectangleF(r.X - 2, r.Y - 2, r.Width + 4, r.Height + 4);
            using (var b = new SolidBrush(Color.FromArgb(255, 108, 99, 255)))
            using (var p = Gfx.RR(box.X, box.Y, box.Width, box.Height, 4)) g.FillPath(b, p);
            if (e.Item.Image == null)
                using (var pen = new Pen(Color.White, Math.Max(1.6f, r.Width / 8f)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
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
    class Paw { public float X, Y, RestX, RestY, TX, TY, Press, ShoulderX, ShoulderY, MinX, MaxX; }
    class Popup { public string Text; public float X, Y, Age; }
    class Heart { public float X, Y, Age, Drift; }

    class Settings
    {
        public int X = int.MinValue, Y = int.MinValue;
        public float Scale = 1f;
        public bool Labels = true, TopMost = true, Admin;
        public int Today, Accessory; public string Date = "", Theme = "mun";
        public string Lang = ""; // "vi", "en" hoặc trống (theo Windows)
        public float LabelSec = 0.8f; // số giây hiện tên phím

        // Nhân vật
        public string Species = "cat", PetName = "", Png1 = "", Png2 = "";
        public bool PngHands = true; public float PngScale = 1f; public string HandCol = "FFE2D0";
        // Bàn phím: "theme" (theo chủ đề), "custom" hoặc mã mẫu
        public string KbStyleId = "theme";
        // Màu tùy chỉnh của nhân vật
        public string CFur = "F2A65A", CEye = "7EC4F0", CPink = "F29BB0", CPaw = "FFF4E6", CPatternCol = "FFFFFF"; public int CPattern;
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
                        case "theme": s.Theme = v; break;
                        case "accessory": int.TryParse(v, out s.Accessory); break;
                        case "admin": s.Admin = v == "1"; break;
                        case "lang": s.Lang = v; break;
                        case "labelsec": float.TryParse(v, System.Globalization.NumberStyles.Float, inv, out s.LabelSec); break;
                        case "species": s.Species = MeoGoPhim.Species.Valid(v) ? v : "cat"; break;
                        case "petname": s.PetName = v.Length > 24 ? v.Substring(0, 24) : v; break;
                        case "png1": s.Png1 = v; break;
                        case "png2": s.Png2 = v; break;
                        case "pnghands": s.PngHands = v == "1"; break;
                        case "pngscale": float.TryParse(v, System.Globalization.NumberStyles.Float, inv, out s.PngScale); break;
                        case "handcol": s.HandCol = Hex(v, s.HandCol); break;
                        case "kbstyle": s.KbStyleId = v; break;
                        case "c_fur": s.CFur = Hex(v, s.CFur); break;
                        case "c_eye": s.CEye = Hex(v, s.CEye); break;
                        case "c_pink": s.CPink = Hex(v, s.CPink); break;
                        case "c_paw": s.CPaw = Hex(v, s.CPaw); break;
                        case "c_patcol": s.CPatternCol = Hex(v, s.CPatternCol); break;
                        case "c_pattern": s.CPattern = Int(v, 0, 3, 0); break;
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
                if (s.Scale < 0.5f || s.Scale > 2f) s.Scale = 1f;
                if (!(s.PngScale >= 0.5f && s.PngScale <= 1.5f)) s.PngScale = 1f;
                if (!(s.LabelSec >= 0.3f && s.LabelSec <= 10f)) s.LabelSec = 0.8f;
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
                    "today=" + Today, "date=" + Date, "theme=" + Theme, "accessory=" + Accessory, "admin=" + (Admin ? "1" : "0"), "lang=" + Lang,
                    "labelsec=" + LabelSec.ToString(inv),
                    "species=" + Species, "petname=" + PetName.Replace("\r", "").Replace("\n", " "), "png1=" + Png1, "png2=" + Png2,
                    "pnghands=" + (PngHands ? "1" : "0"), "pngscale=" + PngScale.ToString(inv), "handcol=" + HandCol, "kbstyle=" + KbStyleId,
                    "c_fur=" + CFur, "c_eye=" + CEye, "c_pink=" + CPink, "c_paw=" + CPaw, "c_patcol=" + CPatternCol, "c_pattern=" + CPattern,
                    "k_body=" + KBody, "k_cap=" + KCap, "k_accent=" + KAccent, "k_press=" + KPress, "k_mouse=" + KMouse,
                    "k_glow=" + KGlow, "k_texture=" + KTexture, "k_mouseshape=" + KMouseShape });
            }
            catch { }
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
        const float KX = Desk.KX, KY = Desk.KY, KW = Desk.KW, KH = Desk.KH;
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string AppName = "MeoGoPhim";
        static readonly string[] AccessoryNamesVi = { "Không", "Nơ hồng", "Tai nghe", "Mũ len", "Khăn quàng" };
        static readonly string[] AccessoryNamesEn = { "None", "Pink bow", "Headphones", "Beanie", "Scarf" };
        internal static string[] AccessoryNames { get { return L.En ? AccessoryNamesEn : AccessoryNamesVi; } }

        readonly Settings cfg = Settings.Load();
        readonly Dictionary<string, int> history = History.Load();
        bool countDirty; double nextSave = 60;
        SettingsForm settingsForm;
        Theme baseTheme, th;   // th = baseTheme đã chỉnh theo nhân vật
        KbStyle kb;
        string species = "";
        Bitmap pngIdle, pngType;
        float nameT;           // thời gian còn hiện bong bóng tên
        float dpi = 1f;
        float S { get { return cfg.Scale * dpi; } }

        Bitmap frame;
        readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
        readonly Stopwatch clock = Stopwatch.StartNew();
        readonly Random rng = new Random();
        double t, lastT, lastInput, nextBlink = 2, nextTwitch = 5;
        float blinkT, happyT, excite, clickL, clickR, lookX, lookY, squash, twitchT;
        int frameNo; Point lastCursor;

        readonly KeyLayout layout = new KeyLayout();
        List<KeyCap> keys { get { return layout.Keys; } }
        Dictionary<int, KeyCap> keyMap { get { return layout.Map; } }
        readonly Paw left = new Paw(), right = new Paw();
        readonly List<Popup> popups = new List<Popup>();
        readonly List<Heart> hearts = new List<Heart>();
        readonly HashSet<int> held = new HashSet<int>();

        GraphicsPath catPath;  // hình bóng nhân vật hiện tại (thân + đầu + tai)

        IntPtr kbHook = IntPtr.Zero, msHook = IntPtr.Zero;
        Native.HookProc kbProc, msProc; // giữ tham chiếu để GC không thu hồi

        NotifyIcon tray;
        ContextMenuStrip menu;
        ToolStripMenuItem miLabels, miTop, miStartup, miShow, miSmall, miMedium, miLarge, miTheme, miAcc, miAdmin;
        ToolStripMenuItem miSize, miLang, miLangVi, miLangEn, miExit, miSettings, miStats, miChar;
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

            LoadPngs();
            ResolveLook();
            SetupPaws();
            ApplySize();
            PlaceWindow();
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

        // ---------- Ngoại hình: nhân vật, chủ đề màu, bàn phím ----------
        void ResolveLook()
        {
            baseTheme = cfg.Theme == "custom" ? Theme.Custom(cfg) : Theme.Find(cfg.Theme);
            string sp = Species.Valid(cfg.Species) ? cfg.Species : "cat";
            th = CharArt.Effective(baseTheme, sp);
            kb = cfg.KbStyleId == "custom" ? KbStyle.Custom(cfg) : (KbStyle.Find(cfg.KbStyleId) ?? KbStyle.FromTheme(baseTheme));
            if (sp != species || catPath == null)
            {
                species = sp;
                var old = catPath;
                catPath = CharArt.BuildPath(sp == "png" ? "cat" : sp, true);
                if (old != null) old.Dispose();
            }
            if (tray != null)
            {
                var oldIcon = tray.Icon;
                tray.Icon = MakeTrayIcon();
                if (oldIcon != null) oldIcon.Dispose();
                UpdateTrayText();
                foreach (ToolStripItem it in miTheme.DropDownItems)
                {
                    var mi = it as ToolStripMenuItem;
                    if (mi == null) continue;
                    var oi = mi.Image;
                    mi.Image = HeadPreview((string)mi.Tag, menu.ImageScalingSize.Width);
                    if (oi != null) oi.Dispose();
                }
            }
        }

        Bitmap HeadPreview(string themeId, int size)
        {
            return CharArt.MakeHead(themeId == "custom" ? Theme.Custom(cfg) : Theme.Find(themeId), species, size);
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

        public string SpeciesId { get { return species; } }
        public Theme BaseTheme { get { return baseTheme; } }
        public KbStyle CurrentKb { get { return kb; } }
        public bool HasPng { get { return pngIdle != null; } }
        public Bitmap PngThumb(int size) { return pngIdle == null ? null : CharArt.Thumb(pngIdle, size); }

        public void SetSpecies(string id)
        {
            if (!Species.Valid(id)) return;
            cfg.Species = id;
            LookChanged();
            SpawnHeart();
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
                    if (slot == 0) cfg.Species = "png";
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

        // Đổi một màu tùy chỉnh; tự chuyển sang chủ đề / bàn phím "Tùy chỉnh"
        public void SetCustomColor(string key, Color c)
        {
            string h = Hex(c);
            switch (key)
            {
                case "c_fur": cfg.CFur = h; break;
                case "c_eye": cfg.CEye = h; break;
                case "c_pink": cfg.CPink = h; break;
                case "c_paw": cfg.CPaw = h; break;
                case "c_patcol": cfg.CPatternCol = h; break;
                case "k_body": cfg.KBody = h; break;
                case "k_cap": cfg.KCap = h; break;
                case "k_accent": cfg.KAccent = h; break;
                case "k_press": cfg.KPress = h; break;
                case "k_mouse": cfg.KMouse = h; break;
                default: return;
            }
            if (key.StartsWith("c_")) cfg.Theme = "custom"; else cfg.KbStyleId = "custom";
            LookChanged();
        }

        public void SetCustomInt(string key, int v)
        {
            switch (key)
            {
                case "c_pattern": cfg.CPattern = v; cfg.Theme = "custom"; break;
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

        public void SetAccessory(int i) { cfg.Accessory = i; cfg.Save(); squash = 1f; NotifySettings(); }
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
                return cp;
            }
        }


        void SetupPaws()
        {
            left.RestX = left.X = 116; left.RestY = left.Y = 233; left.ShoulderX = 124; left.ShoulderY = 200;
            left.MinX = KX + 8; left.MaxX = 162;
            right.RestX = right.X = 184; right.RestY = right.Y = 233; right.ShoulderX = 176; right.ShoulderY = 200;
            right.MinX = 138; right.MaxX = KX + KW - 8;
        }

        void ApplySize()
        {
            int bw = (int)Math.Ceiling(W * S), bh = (int)Math.Ceiling(H * S);
            Size = new Size(bw, bh);
            if (frame != null) frame.Dispose();
            frame = new Bitmap(bw, bh, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        }

        void PlaceWindow()
        {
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
        void BuildMenu()
        {
            var renderer = new DarkRenderer();
            menu = new ContextMenuStrip();
            menu.Renderer = renderer;
            menu.Font = new Font("Segoe UI", 9.5f);
            int icon = (int)(20 * dpi);
            menu.ImageScalingSize = new Size(icon, icon);

            miShow = new ToolStripMenuItem("", null, delegate { ToggleVisible(); });

            miTheme = new ToolStripMenuItem("");
            miTheme.DropDown.Renderer = renderer;
            ((ToolStripDropDownMenu)miTheme.DropDown).ImageScalingSize = new Size(icon, icon);
            var themeIds = new List<string>();
            foreach (var theme in Theme.All) themeIds.Add(theme.Id);
            themeIds.Add("custom");
            foreach (var id in themeIds)
            {
                string tid = id;
                var mi = new ToolStripMenuItem("", HeadPreview(id, icon), delegate { SetTheme(tid); });
                mi.Tag = id;
                mi.ImageScaling = ToolStripItemImageScaling.None;
                miTheme.DropDownItems.Add(mi);
            }

            miChar = new ToolStripMenuItem("");
            miChar.DropDown.Renderer = renderer;
            foreach (var id in Species.Ids)
            {
                string sid = id;
                var mi = new ToolStripMenuItem("", null, delegate
                {
                    if (sid == "png" && pngIdle == null) OpenSettings(0); // chưa có ảnh: mở Cài đặt để chọn
                    else SetSpecies(sid);
                });
                mi.Tag = id;
                miChar.DropDownItems.Add(mi);
            }

            miAcc = new ToolStripMenuItem("");
            miAcc.DropDown.Renderer = renderer;
            for (int i = 0; i < AccessoryNamesVi.Length; i++)
            {
                int idx = i;
                var mi = new ToolStripMenuItem("", null, delegate { SetAccessory(idx); });
                mi.Tag = i;
                miAcc.DropDownItems.Add(mi);
            }

            miLabels = new ToolStripMenuItem("", null, delegate { SetLabels(!cfg.Labels); });
            miSize = new ToolStripMenuItem("");
            miSize.DropDown.Renderer = renderer;
            miSmall = new ToolStripMenuItem("", null, delegate { SetScale(0.7f); });
            miMedium = new ToolStripMenuItem("", null, delegate { SetScale(1f); });
            miLarge = new ToolStripMenuItem("", null, delegate { SetScale(1.4f); });
            miSize.DropDownItems.AddRange(new ToolStripItem[] { miSmall, miMedium, miLarge });

            // Tên ngôn ngữ luôn viết bằng chính ngôn ngữ đó để ai cũng tìm được
            miLang = new ToolStripMenuItem("");
            miLang.DropDown.Renderer = renderer;
            miLangVi = new ToolStripMenuItem("Tiếng Việt", null, delegate { SetLanguage("vi"); });
            miLangEn = new ToolStripMenuItem("English", null, delegate { SetLanguage("en"); });
            miLang.DropDownItems.AddRange(new ToolStripItem[] { miLangVi, miLangEn });

            miTop = new ToolStripMenuItem("", null, delegate { SetTopMost(!cfg.TopMost); });
            miStartup = new ToolStripMenuItem("", null, delegate { SetStartup(!GetStartup()); });
            miAdmin = new ToolStripMenuItem("", null, delegate { SetAdmin(!AdminOn); });
            var miCount = new ToolStripMenuItem("") { Enabled = false };
            miSettings = new ToolStripMenuItem("", null, delegate { OpenSettings(0); });
            miSettings.Font = new Font(menu.Font, FontStyle.Bold);
            miStats = new ToolStripMenuItem("", null, delegate { OpenSettings(SettingsForm.PageStats); });
            miExit = new ToolStripMenuItem("", null, delegate { Close(); });
            menu.Items.AddRange(new ToolStripItem[] { miCount, miSettings, miStats, new ToolStripSeparator(), miChar, miTheme, miAcc, miSize, miLang, new ToolStripSeparator(),
                miShow, miLabels, miTop, miStartup, miAdmin, new ToolStripSeparator(), miExit });

            menu.Opening += delegate
            {
                RollDay();
                miCount.Text = L.T("Hôm nay đã gõ: " + L.N(cfg.Today) + " phím", "Keys typed today: " + L.N(cfg.Today));
                miStartup.Checked = GetStartup();
                miLabels.Checked = cfg.Labels;
                miTop.Checked = cfg.TopMost;
                miAdmin.Checked = AdminOn;
                miShow.Text = Visible ? L.T("Ẩn mèo", "Hide cat") : L.T("Hiện mèo", "Show cat");
                miSmall.Checked = Math.Abs(cfg.Scale - 0.7f) < 0.01f;
                miMedium.Checked = Math.Abs(cfg.Scale - 1f) < 0.01f;
                miLarge.Checked = Math.Abs(cfg.Scale - 1.4f) < 0.01f;
                miLangVi.Checked = !L.En;
                miLangEn.Checked = L.En;
                foreach (ToolStripMenuItem mi in miTheme.DropDownItems) mi.Checked = (string)mi.Tag == baseTheme.Id;
                foreach (ToolStripMenuItem mi in miAcc.DropDownItems) mi.Checked = (int)mi.Tag == cfg.Accessory;
                foreach (ToolStripMenuItem mi in miChar.DropDownItems) mi.Checked = (string)mi.Tag == species;
                miAcc.Enabled = species != "png";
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
            miTheme.Text = L.T("Chủ đề màu", "Color theme");
            foreach (ToolStripMenuItem mi in miTheme.DropDownItems)
                mi.Text = (string)mi.Tag == "custom" ? L.T("Tùy chỉnh · Màu của bạn", "Custom · Your colors") : Theme.Find((string)mi.Tag).DisplayName;
            miChar.Text = L.T("Nhân vật", "Character");
            foreach (ToolStripMenuItem mi in miChar.DropDownItems) mi.Text = Species.Name((string)mi.Tag);
            miAcc.Text = L.T("Phụ kiện", "Accessory");
            foreach (ToolStripMenuItem mi in miAcc.DropDownItems) mi.Text = AccessoryNames[(int)mi.Tag];
            miSize.Text = L.T("Kích thước", "Size");
            miSmall.Text = L.T("Nhỏ", "Small");
            miMedium.Text = L.T("Vừa", "Medium");
            miLarge.Text = L.T("Lớn", "Large");
            miLang.Text = L.T("Ngôn ngữ · Language", "Language · Ngôn ngữ");
            miShow.Text = L.T("Ẩn mèo", "Hide cat");
            miLabels.Text = L.T("Hiện tên phím", "Show key names");
            miTop.Text = L.T("Luôn nằm trên cùng", "Always on top");
            miStartup.Text = L.T("Khởi động cùng Windows", "Start with Windows");
            miAdmin.Text = L.T("Chạy với quyền Admin (nhận phím trong game)", "Run as Admin (catch keys in games)");
            miExit.Text = L.T("Thoát", "Exit");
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

        public void SetTheme(string id)
        {
            cfg.Theme = id;
            LookChanged();
            for (int i = 0; i < 3; i++) SpawnHeart();
        }

        void ToggleVisible()
        {
            if (Visible) Hide(); else { Show(); Render(); }
            NotifySettings();
        }

        public void SetScale(float s)
        {
            var anchor = new Point(Left + Width / 2, Top + Height);
            cfg.Scale = s;
            ApplySize();
            Location = new Point(anchor.X - Width / 2, anchor.Y - Height);
            cfg.X = Left; cfg.Y = Top; cfg.Save();
            Render();
            NotifySettings();
        }

        public void SetAdmin(bool on)
        {
            if (on)
            {
                cfg.Admin = true;
                cfg.X = Left; cfg.Y = Top; cfg.Save();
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
            using (var bmp = species == "png" && pngIdle != null ? CharArt.Thumb(pngIdle, 32) : CharArt.MakeHead(baseTheme, species, 32))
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
            Render();
            timer.Start();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            timer.Stop();
            if (kbHook != IntPtr.Zero) Native.UnhookWindowsHookEx(kbHook);
            if (msHook != IntPtr.Zero) Native.UnhookWindowsHookEx(msHook);
            if (settingsForm != null && !settingsForm.IsDisposed) settingsForm.Close();
            cfg.X = Left; cfg.Y = Top;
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
                else { cfg.X = Left; cfg.Y = Top; cfg.Save(); }
            }
            else if (e.Button == MouseButtons.Right)
            {
                menu.Show(Cursor.Position);
            }
        }

        void Pet()
        {
            happyT = 1.1f;
            squash = 1f;
            if (cfg.PetName.Length > 0) nameT = 1.8f; // hiện tên nhân vật trên đầu
            for (int i = 0; i < 2; i++) SpawnHeart();
            lastInput = t;
        }

        void SpawnHeart()
        {
            var h = new Heart();
            h.X = 150 + (float)(rng.NextDouble() * 70 - 35);
            h.Y = 66 + (float)(rng.NextDouble() * 10);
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
                int vk = Marshal.ReadInt32(lParam);
                if (msg == 0x100 || msg == 0x104)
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
            }
            return Native.CallNextHookEx(msHook, nCode, wParam, lParam);
        }

        void OnKey(int vk)
        {
            lastInput = t;
            excite = 1f;
            KeyCap cap;
            if (!keyMap.TryGetValue(vk, out cap)) cap = keys[vk % keys.Count];
            cap.Glow = 1f;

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

        void OnClick(bool isLeft)
        {
            lastInput = t;
            if (isLeft) clickL = 1f; else clickR = 1f;
            right.TX = 262; right.TY = 262; right.Press = 0.13f;
        }

        static string KeyName(int vk)
        {
            switch (vk)
            {
                case 0x20: return "Space";
                case 0x0D: return "Enter";
                case 0x08: return "Back";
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
            foreach (var p in new[] { left, right })
            {
                float gx, gy;
                if (p.Press > 0) { p.Press -= dt; gx = p.TX; gy = p.TY; busy = true; }
                else { gx = p.RestX; gy = p.RestY; }
                float k = Math.Min(1f, dt * 32f);
                p.X += (gx - p.X) * k; p.Y += (gy - p.Y) * k;
                if (Math.Abs(gx - p.X) + Math.Abs(gy - p.Y) > 0.3f) busy = true;
            }
            foreach (var c in keys) if (c.Glow > 0) { c.Glow = Math.Max(0, c.Glow - dt * 4f); busy = true; }
            for (int i = popups.Count - 1; i >= 0; i--) { popups[i].Age += dt; if (popups[i].Age > cfg.LabelSec) popups.RemoveAt(i); }
            for (int i = hearts.Count - 1; i >= 0; i--) { hearts[i].Age += dt; if (hearts[i].Age > 1.4f) hearts.RemoveAt(i); }
            if (popups.Count > 0 || hearts.Count > 0) busy = true;

            if (t > nextBlink) { blinkT = 0.15f; nextBlink = t + 2 + rng.NextDouble() * 4; }
            if (t > nextTwitch) { twitchT = 0.35f; nextTwitch = t + 4 + rng.NextDouble() * 8; }
            if (blinkT > 0) { blinkT -= dt; busy = true; }
            if (twitchT > 0) { twitchT -= dt; busy = true; }
            if (happyT > 0) { happyT -= dt; busy = true; }
            if (nameT > 0) { nameT -= dt; busy = true; }
            if (squash > 0) { squash = Math.Max(0, squash - dt * 2.2f); busy = true; }
            if (clickL > 0) { clickL = Math.Max(0, clickL - dt * 6); busy = true; }
            if (clickR > 0) { clickR = Math.Max(0, clickR - dt * 6); busy = true; }
            excite = Math.Max(0, excite - dt * 1.5f);

            // Mắt dõi theo con trỏ chuột
            Point cur = Cursor.Position;
            if (cur != lastCursor) { lastCursor = cur; busy = true; }
            float hx = Left + 150 * S, hy = Top + 128 * S;
            float dx = cur.X - hx, dy = cur.Y - hy;
            float len = (float)Math.Sqrt(dx * dx + dy * dy) + 0.001f;
            float reach = Math.Min(len / (220f * S), 1f);
            float tx = dx / len * reach * 5f, ty = dy / len * reach * 4.5f;
            float kk = Math.Min(1f, dt * 10f);
            lookX += (tx - lookX) * kk; lookY += (ty - lookY) * kk;
            return busy;
        }

        bool Sleeping { get { return t - lastInput > 45; } }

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

            if (species == "png") DrawPngCharacter(g, tt);
            else DrawCharacter(g, tt);

            Desk.Paint(g, kb, keys, tt, clickL, clickR);
            DrawArms(g);
            DrawPopups(g);
            DrawHearts(g);
            if (Sleeping) DrawZzz(g, tt);
            if (fgBlocked) DrawBubble(g, L.T("Cần quyền Admin để nghe phím", "Needs Admin to hear keys"), Gfx.C("FFD36B"), 1f);
            else if (nameT > 0) DrawBubble(g, cfg.PetName, Gfx.C("FF9EC0"), Math.Min(1f, nameT / 0.3f));
        }

        // Nhân vật vẽ bằng code: thân, đầu, tai, mặt, phụ kiện
        void DrawCharacter(Graphics g, float tt)
        {
            DrawTail(g, tt);

            float twitch = twitchT > 0 ? (float)Math.Sin(twitchT * 40) * 3f * (twitchT / 0.35f) : 0;
            using (var rim = new Pen(th.Rim, 4f) { LineJoin = LineJoin.Round }) g.DrawPath(rim, catPath);
            using (var fur = FurBrush())
            {
                g.FillPath(fur, catPath);
                if (Species.PointyEars(species)) // bo tròn chóp tai
                    using (var p = new Pen(fur, 4f) { LineJoin = LineJoin.Round })
                    {
                        g.DrawPolygon(p, species == "fox" ? CharArt.FoxEarL : CharArt.CatEarL);
                        g.DrawPolygon(p, species == "fox" ? CharArt.FoxEarR : CharArt.CatEarR);
                    }
            }
            var st = g.Save();
            g.SetClip(catPath);
            CharArt.DrawFurDetails(g, th, species);
            // ánh bóng trên đầu
            using (var b = new SolidBrush(Color.FromArgb(Gfx.Lum(th.Fur) < 0.5f ? 26 : 0, 255, 255, 255))) g.FillEllipse(b, 102, 80, 58, 24);
            g.Restore(st);

            CharArt.DrawEars(g, th, species, twitch);
            CharArt.DrawSnout(g, th, species);
            DrawFace(g);
            DrawAccessory(g);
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

        Brush FurBrush()
        {
            float top = catPath.GetBounds().Y - 4;
            var b = new LinearGradientBrush(new RectangleF(70, top, 160, 265 - top), th.FurLight, th.Fur, 90f);
            var bl = new Blend();
            bl.Positions = new[] { 0f, 0.35f, 1f };
            bl.Factors = new[] { 0f, 0.8f, 1f };
            b.Blend = bl;
            return b;
        }

        void DrawTail(Graphics g, float tt)
        {
            switch (species)
            {
                case "dog":
                {
                    bool wagging = excite > 0.2f || happyT > 0;
                    float wag = (float)Math.Sin(tt * (wagging ? 14 : 2.2)) * (Sleeping ? 0.2f : (wagging ? 1f : 0.4f));
                    var tail = new[] { Gfx.P(190, 238), Gfx.P(218, 246), Gfx.P(234, 230), Gfx.P(238 + wag * 9, 204) };
                    using (var p = new Pen(th.Rim, 16f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawBeziers(p, tail);
                    using (var p = new Pen(th.Fur, 12f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawBeziers(p, tail);
                    return;
                }
                case "bunny":
                    using (var p = new Pen(th.Rim, 3f)) g.DrawEllipse(p, 214, 232, 28, 26);
                    using (var b = new SolidBrush(th.FurLight)) g.FillEllipse(b, 214, 232, 28, 26);
                    return;
                case "bear":
                case "panda":
                    using (var b = new SolidBrush(species == "panda" ? CharArt.PandaDark : th.Fur)) g.FillEllipse(b, 214, 240, 18, 16);
                    return;
            }
            // mèo, cáo
            bool fox = species == "fox";
            float sway = (float)Math.Sin(tt * 1.7) * (Sleeping ? 0.3f : 1f);
            var pts = new[] { Gfx.P(185, 238), Gfx.P(238, 248), Gfx.P(266, 212), Gfx.P(252 + sway * 12, 166 + Math.Abs(sway) * 5) };
            Color col = th.Pattern == 2 ? th.Stripe : th.Fur;
            using (var p = new Pen(th.Rim, fox ? 28f : 18f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawBeziers(p, pts);
            using (var p = new Pen(col, fox ? 24f : 14f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawBeziers(p, pts);
            if (th.Pattern == 1)
                using (var p = new Pen(th.Stripe, fox ? 24f : 14f) { DashPattern = new[] { 0.45f, 1.1f } }) g.DrawBeziers(p, pts);
            if (fox) // chóp đuôi trắng
                using (var b = new SolidBrush(Gfx.C("FFF8F0"))) g.FillEllipse(b, pts[3].X - 12, pts[3].Y - 12, 24, 24);
            else if (th.Pattern == 3)
                using (var b = new SolidBrush(th.Stripe)) g.FillEllipse(b, pts[3].X - 7, pts[3].Y - 7, 14, 14);
        }

        void DrawFace(Graphics g)
        {
            bool closed = Sleeping || blinkT > 0;
            bool happy = happyT > 0;
            using (var lid = new Pen(species == "panda" ? Color.FromArgb(230, 235, 235, 240) : th.Line, 2.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                foreach (float ex in new float[] { 124, 176 })
                {
                    if (happy) { g.DrawArc(lid, ex - 11, 122, 22, 14, 200, 140); continue; }  // ^ ^
                    if (closed) { g.DrawArc(lid, ex - 11, 122, 22, 10, 20, 140); continue; } // ‿ ‿
                    var r = new RectangleF(ex - 15, 112, 30, 32);
                    using (var b = new LinearGradientBrush(r, Gfx.Shade(th.Eye, 0.85f), Gfx.Tint(th.Eye, 0.35f), 90f)) g.FillEllipse(b, r);
                    using (var p = new Pen(Gfx.Shade(th.Eye, 0.55f), 1.3f)) g.DrawEllipse(p, r);
                    float pw = 9f + excite * 4f;
                    using (var b = new SolidBrush(th.Pupil)) g.FillEllipse(b, ex - pw / 2 + lookX, 118 + lookY, pw, 20);
                    using (var b = new SolidBrush(Color.FromArgb(240, 255, 255, 255))) g.FillEllipse(b, ex - 4.5f + lookX, 118.5f + lookY, 6, 6);
                    using (var b = new SolidBrush(Color.FromArgb(170, 255, 255, 255))) g.FillEllipse(b, ex + 2.5f + lookX, 132 + lookY, 3, 3);
                }
            using (var b = new SolidBrush(th.Blush))
            {
                g.FillEllipse(b, 99, 146, 18, 9);
                g.FillEllipse(b, 183, 146, 18, 9);
            }
            if (Species.DarkNose(species))
            {
                using (var b = new SolidBrush(CharArt.DarkNose)) g.FillEllipse(b, 142, 138.5f, 16, 11);
                using (var b = new SolidBrush(Color.FromArgb(120, 255, 255, 255))) g.FillEllipse(b, 146, 140, 5, 3);
            }
            else
                using (var b = new SolidBrush(th.Nose))
                using (var nose = new GraphicsPath())
                {
                    nose.AddBezier(145, 145, 147, 143.5f, 153, 143.5f, 155, 145);
                    nose.AddBezier(155, 145, 154, 148, 151.5f, 150.5f, 150, 150.5f);
                    nose.AddBezier(150, 150.5f, 148.5f, 150.5f, 146, 148, 145, 145);
                    g.FillPath(b, nose);
                }
            Color mouth = Species.DarkNose(species) ? Gfx.A(CharArt.DarkNose, 220) : th.Line;
            using (var p = new Pen(mouth, 1.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                if (excite > 0.6f) // há miệng khi gõ hăng (cún thè lưỡi)
                {
                    if (species == "dog") using (var b = new SolidBrush(Gfx.C("F07C8C"))) using (var tg = Gfx.RR(146, 151, 8, 10, 4)) g.FillPath(b, tg);
                    else using (var b = new SolidBrush(Gfx.C("C25A6E"))) g.FillEllipse(b, 146.5f, 151, 7, 5);
                }
                g.DrawArc(p, 144, 147.5f, 6, 6, 0, 180);
                g.DrawArc(p, 150, 147.5f, 6, 6, 0, 180);
            }
            if (species == "bunny") // răng thỏ
                using (var b = new SolidBrush(Color.White))
                using (var p = new Pen(Gfx.A(th.Line, 150), 0.6f))
                {
                    g.FillRectangle(b, 146.6f, 153, 3.2f, 4.4f); g.DrawRectangle(p, 146.6f, 153, 3.2f, 4.4f);
                    g.FillRectangle(b, 150.2f, 153, 3.2f, 4.4f); g.DrawRectangle(p, 150.2f, 153, 3.2f, 4.4f);
                }
            if (Species.Whiskers(species))
                using (var p = new Pen(th.Whisker, 1.1f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    float[,] w = { { 110, 150, 72, 143 }, { 110, 154, 70, 155 }, { 111, 158, 74, 167 } };
                    for (int i = 0; i < 3; i++)
                    {
                        g.DrawLine(p, w[i, 0], w[i, 1], w[i, 2], w[i, 3]);
                        g.DrawLine(p, W - w[i, 0], w[i, 1], W - w[i, 2], w[i, 3]);
                    }
                }
        }

        void DrawAccessory(Graphics g)
        {
            switch (cfg.Accessory)
            {
                case 1: // nơ hồng trên tai phải
                {
                    var st = g.Save();
                    g.TranslateTransform(190, 86); g.RotateTransform(-18);
                    Color c = Gfx.C("FF6F9C"), d = Gfx.C("D94A78");
                    using (var b = new SolidBrush(c))
                    using (var p = new Pen(d, 1.3f) { LineJoin = LineJoin.Round })
                    using (var wing = new GraphicsPath())
                    {
                        wing.AddBezier(0, 0, -6, -12, -18, -12, -16, 0);
                        wing.AddBezier(-16, 0, -18, 12, -6, 12, 0, 0);
                        wing.CloseFigure();
                        wing.AddBezier(0, 0, 6, -12, 18, -12, 16, 0);
                        wing.AddBezier(16, 0, 18, 12, 6, 12, 0, 0);
                        wing.CloseFigure();
                        g.FillPath(b, wing); g.DrawPath(p, wing);
                    }
                    using (var b = new SolidBrush(Gfx.C("E85A88"))) g.FillEllipse(b, -4.5f, -4.5f, 9, 9);
                    using (var b = new SolidBrush(Color.FromArgb(120, 255, 255, 255))) { g.FillEllipse(b, -12, -6, 5, 3); g.FillEllipse(b, 7, -6, 5, 3); }
                    g.Restore(st);
                    break;
                }
                case 2: // tai nghe
                {
                    using (var p = new Pen(Gfx.C("2A2A33"), 7f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawArc(p, 82, 60, 136, 116, 195, 150);
                    using (var p = new Pen(Color.FromArgb(70, 255, 255, 255), 1.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawArc(p, 84, 59, 132, 112, 215, 110);
                    Color cup = kb.Accent1;
                    foreach (float x in new float[] { 74, 206 })
                    {
                        using (var b = new SolidBrush(Gfx.C("2A2A33"))) using (var path = Gfx.RR(x, 108, 20, 36, 8)) g.FillPath(b, path);
                        using (var b = new SolidBrush(cup)) using (var path = Gfx.RR(x + 2.5f, 111, 15, 30, 6)) g.FillPath(b, path);
                        using (var b = new SolidBrush(Color.FromArgb(90, 255, 255, 255))) g.FillEllipse(b, x + 5, 114, 5, 8);
                    }
                    break;
                }
                case 3: // mũ len
                {
                    Color hat = Gfx.C("5B7FD6"), hatD = Gfx.C("4566B8");
                    using (var b = new SolidBrush(hat))
                    using (var path = new GraphicsPath())
                    {
                        path.AddArc(86, 56, 128, 96, 180, 180);
                        path.CloseFigure();
                        g.FillPath(b, path);
                        var st = g.Save();
                        g.SetClip(path);
                        using (var p = new Pen(Color.FromArgb(40, 0, 0, 0), 1.2f))
                            for (float x = 96; x < 210; x += 9) g.DrawLine(p, x, 56, 150 + (x - 150) * 1.15f, 104);
                        g.Restore(st);
                    }
                    using (var b = new SolidBrush(hatD)) using (var path = Gfx.RR(84, 94, 132, 17, 8)) g.FillPath(b, path);
                    using (var p = new Pen(Color.FromArgb(55, 0, 0, 0), 1.3f))
                        for (float x = 90; x < 212; x += 5) g.DrawLine(p, x, 97, x, 108);
                    using (var b = new SolidBrush(Gfx.C("F6F1E7"))) g.FillEllipse(b, 140, 44, 20, 20);
                    using (var b = new SolidBrush(Gfx.C("DCD5C6"))) { g.FillEllipse(b, 145, 53, 3, 3); g.FillEllipse(b, 151, 48, 3, 3); g.FillEllipse(b, 153, 56, 3, 3); }
                    break;
                }
                case 4: // khăn quàng
                {
                    Color sc = Gfx.C("E8655A"), sd = Gfx.C("C24C43");
                    using (var b = new SolidBrush(sd)) using (var path = Gfx.RR(142, 182, 17, 30, 5)) g.FillPath(b, path);
                    using (var p = new Pen(sd, 1.5f)) for (float x = 144.5f; x < 158; x += 3.5f) g.DrawLine(p, x, 211, x, 216);
                    using (var path = Gfx.RR(98, 174, 104, 16, 8))
                    {
                        using (var b = new SolidBrush(sc)) g.FillPath(b, path);
                        var st = g.Save();
                        g.SetClip(path);
                        using (var p = new Pen(Color.FromArgb(150, 246, 210, 139), 3f))
                            for (float x = 92; x < 210; x += 11) g.DrawLine(p, x, 192, x + 12, 172);
                        g.Restore(st);
                    }
                    using (var b = new SolidBrush(Color.FromArgb(60, 255, 255, 255))) g.FillEllipse(b, 108, 176, 40, 4);
                    break;
                }
            }
        }

        void DrawArms(Graphics g)
        {
            if (species == "png")
            {
                // nhân vật ảnh: chỉ hai bàn tay nhỏ gõ phím
                if (!cfg.PngHands) return;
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
                return;
            }
            var st = g.Save();
            g.SetClip(catPath, CombineMode.Exclude); // viền sáng không đè lên thân
            using (var p = new Pen(th.Rim, 23f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                foreach (var pw in new[] { left, right }) g.DrawLine(p, pw.ShoulderX, pw.ShoulderY, pw.X, pw.Y);
            using (var p = new Pen(th.Rim, 4f))
                foreach (var pw in new[] { left, right }) g.DrawEllipse(p, pw.X - 13, pw.Y - 9, 26, 18);
            g.Restore(st);

            bool lightPaw = Gfx.Lum(th.Paw) > 0.5f;
            using (var p = new Pen(th.Arm, 19f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            using (var b = new SolidBrush(th.Paw))
            using (var toe = new Pen(lightPaw ? Gfx.A(th.Line, 170) : Color.FromArgb(110, 255, 255, 255), 1.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                foreach (var pw in new[] { left, right })
                {
                    g.DrawLine(p, pw.ShoulderX, pw.ShoulderY, pw.X, pw.Y);
                    g.FillEllipse(b, pw.X - 13, pw.Y - 9, 26, 18);
                    g.DrawLine(toe, pw.X - 4, pw.Y + 4, pw.X - 4, pw.Y + 7.5f);
                    g.DrawLine(toe, pw.X + 4, pw.Y + 4, pw.X + 4, pw.Y + 7.5f);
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
                SizeF ts = g.MeasureString(p.Text, labelFont, 200, fmt);
                float w = ts.Width + 12, h = 16;
                float x = Gfx.Clamp(p.X - w / 2, 6, W - 6 - w);
                var state = g.Save();
                g.TranslateTransform(x + w / 2, y + h / 2);
                float sc = 0.7f + 0.3f * pop;
                g.ScaleTransform(sc, sc);
                using (var b = new SolidBrush(Color.FromArgb((int)(60 * a), 0, 0, 0)))
                using (var path = Gfx.RR(-w / 2, -h / 2 + 1.5f, w, h, 8)) g.FillPath(b, path);
                using (var b = new SolidBrush(Gfx.A(kb.LabelBg, (int)(235 * a))))
                using (var path = Gfx.RR(-w / 2, -h / 2, w, h, 8))
                {
                    g.FillPath(b, path);
                    if (kb.Neon || kb.Rgb)
                        using (var pen = new Pen(Gfx.A(kb.LabelFg, (int)(180 * a)), 1f)) g.DrawPath(pen, path);
                }
                using (var b = new SolidBrush(Gfx.A(kb.LabelFg, (int)(255 * a))))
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
                var blend = new Native.BLENDFUNCTION { BlendOp = 0, BlendFlags = 0, SourceConstantAlpha = 255, AlphaFormat = 1 };
                Native.UpdateLayeredWindow(Handle, screenDc, ref dst, ref size, memDc, ref src, 0, ref blend, 2 /*ULW_ALPHA*/);
            }
            finally
            {
                if (hBmp != IntPtr.Zero) { Native.SelectObject(memDc, old); Native.DeleteObject(hBmp); }
                Native.DeleteDC(memDc);
                Native.ReleaseDC(IntPtr.Zero, screenDc);
            }
        }

        // ---------- Xuất ảnh xem trước tất cả chủ đề (dùng để kiểm tra) ----------
        // mode: null = 7 chủ đề, "chars" = các nhân vật, "kb" = 20 mẫu bàn phím, "png:<file>" = thử nhân vật ảnh
        // (chỉ thay đổi trong bộ nhớ, không lưu thiết lập)
        public static void ExportPreview(string path, string lang, string mode = null)
        {
            var f = new CatForm();
            if (lang != null) L.Set(lang);
            string[] chars = { "cat", "dog", "bunny", "bear", "panda", "fox" };
            int n = mode == "chars" ? chars.Length : mode == "kb" ? KbStyle.All.Length : (mode != null && mode.StartsWith("png:")) ? 2 : Theme.All.Length;
            if (mode != null && mode.StartsWith("png:"))
            {
                f.cfg.Png1 = mode.Substring(4);
                f.LoadPngs();
            }
            int cols = mode == "kb" ? 5 : 4, rows = (n + cols - 1) / cols;
            using (var sheet = new Bitmap((int)W * cols, (int)H * rows))
            using (var g = Graphics.FromImage(sheet))
            {
                g.Clear(Gfx.C("8A93A6"));
                for (int i = 0; i < n; i++)
                {
                    f.cfg.KbStyleId = "theme";
                    f.cfg.Accessory = 0;
                    f.cfg.PetName = "";
                    if (mode == "chars") { f.cfg.Species = chars[i]; f.cfg.Theme = new[] { "cam", "tuxedo", "trang", "cam", "mun", "cam" }[i]; f.cfg.KbStyleId = KbStyle.All[i * 3].Id; }
                    else if (mode == "kb") { f.cfg.Species = "cat"; f.cfg.Theme = Theme.All[i % Theme.All.Length].Id; f.cfg.KbStyleId = KbStyle.All[i].Id; }
                    else if (n == 2) { f.cfg.Species = "png"; f.cfg.KbStyleId = "rgb"; f.cfg.PetName = "Mochi"; f.cfg.PngHands = i == 0; }
                    else { f.cfg.Species = "cat"; f.cfg.Theme = Theme.All[i].Id; f.cfg.Accessory = i % AccessoryNames.Length; }
                    f.ResolveLook();
                    f.fgBlocked = mode == null && i == n - 1; // minh hoạ bong bóng nhắc quyền Admin
                    f.nameT = n == 2 ? 1f : 0f;
                    f.t = 1.0; f.lastInput = 1.0;
                    f.keys[20].Glow = 1f; f.left.X = f.keys[20].CX; f.left.Y = f.keys[20].CY;
                    var pop = new Popup { Text = "Q", X = f.keys[20].CX, Y = f.keys[20].Y - 6, Age = 0.15f };
                    f.popups.Clear(); f.popups.Add(pop);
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
        public static void ExportSettingsShot(string path, string lang, int page)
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
            var sf = new SettingsForm(f, page) { StartPosition = FormStartPosition.Manual, Location = new Point(-6000, -6000), ShowInTaskbar = false };
            sf.Show();
            Application.DoEvents();
            sf.Sync();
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
