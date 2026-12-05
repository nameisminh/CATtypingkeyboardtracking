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
[assembly: System.Reflection.AssemblyCopyright("Copyright (c) 2026 nameisminh · github.com/nameisminh/CATtypingkeyboardtracking")]
[assembly: System.Reflection.AssemblyVersion("3.8.2.0")]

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
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int pid);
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
                if (args[0] == "--uninstall") { Installer.Uninstall(); Environment.Exit(0); return; }   // thoát ngay sau OK cuối, không đợi luồng nền / dọn dẹp của .NET
                bool ok = Installer.Install(Array.IndexOf(args, "--silent") >= 0, Array.IndexOf(args, "--desktop") >= 0);
                Environment.ExitCode = ok ? 0 : 1;
                return;
            }
            // Lỗi bất ngờ: ghi vào nhật ký trên máy (Cài đặt › Chung) thay vì hiện hộp lỗi của .NET; app chạy tiếp
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e) { ErrorLog.Write("ui", e.Exception); CatForm.ReportError(); };
            AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e) { ErrorLog.Write("crash", e.ExceptionObject as Exception); };
            bool relaunched = Array.IndexOf(args, "--relaunch") >= 0;
            using (var mutex = new Mutex(false, "MeoGoPhim_SingleInstance_7f3a"))
            {
                bool got;
                try { got = mutex.WaitOne(relaunched ? 30000 : 0); }   // mở lại sau cài / cập nhật: chờ mèo cũ thoát (tối đa 30 giây)
                catch (AbandonedMutexException) { got = true; }
                if (!got)
                {
                    // đã có một chú mèo đang chạy: báo nó hiện ra (mèo + Cài đặt) thay vì im lặng thoát
                    try { AllowSetForegroundWindow(-1); } catch { }   // cho mèo đang chạy được đưa Cài đặt lên trước
                    try { EventWaitHandle ev; if (EventWaitHandle.TryOpenExisting(Installer.ShowEventName, out ev)) using (ev) ev.Set(); } catch { }
                    return;
                }
                try
                {
                    // Exe đã bị cài / cập nhật đè trong lúc bản này đang mở lên (vd cài và --relaunch chạy song song):
                    // mở lại từ file mới thay vì chạy tiếp bản cũ. "--fresh" để không lặp vô hạn.
                    if (Array.IndexOf(args, "--fresh") < 0 && Installer.StaleImage())
                    {
                        Process.Start(new ProcessStartInfo(Application.ExecutablePath, "--relaunch --fresh") { UseShellExecute = true });
                        return;
                    }
                    // Người dùng đã bật "Chạy với quyền Admin" → tự mở lại với quyền Admin
                    if (!relaunched && !Elevation.IsElevated() && Settings.Load().Admin && Elevation.Relaunch(true)) return;
                    try { Native.SetProcessDPIAware(); } catch { }
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);
                    Installer.RefreshVersion(); // sau khi tự cập nhật: sửa số phiên bản trong Settings › Apps
                    var cf = new CatForm();
                    cf.Shown += delegate { cf.ApplyHideKey(); ThreadPool.QueueUserWorkItem(delegate { Elevation.FixTaskPath(); }); if (!cf.Cfg.Welcomed) cf.BeginInvoke((Action)cf.OpenWelcome); cf.StartUpdateChecks(); cf.ShowWhatsNewIfUpdated(); cf.TrimMemorySoon(); };
                    // trình cài / gỡ cài đặt báo bản đang chạy thoát
                    using (var quit = new EventWaitHandle(false, EventResetMode.AutoReset, Installer.QuitEventName))
                    {
                        ThreadPool.RegisterWaitForSingleObject(quit, delegate { try { cf.BeginInvoke((Action)cf.Close); } catch { } }, null, -1, true);
                        using (var show = new EventWaitHandle(false, EventResetMode.AutoReset, Installer.ShowEventName))
                        {
                            ThreadPool.RegisterWaitForSingleObject(show, delegate { try { cf.BeginInvoke((Action)cf.Summon); } catch { } }, null, -1, false);
                            Application.Run(cf);
                        }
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

        // Tác vụ khởi động còn trỏ vào exe khác (bản build thử, bản cũ đã xoá) thì trỏ lại vào bản đã cài.
        // Chỉ làm khi đang chạy quyền Admin từ chỗ cài: tạo lại tác vụ không cần hỏi UAC.
        public static void FixTaskPath()
        {
            try
            {
                if (!IsElevated() || !string.Equals(Application.ExecutablePath, Installer.Exe, StringComparison.OrdinalIgnoreCase)) return;
                var psi = new ProcessStartInfo("schtasks.exe", "/Query /TN " + TaskName + " /XML") { CreateNoWindow = true, UseShellExecute = false, RedirectStandardOutput = true };
                string xml;
                using (var pr = Process.Start(psi)) { xml = pr.StandardOutput.ReadToEnd(); pr.WaitForExit(8000); if (pr.ExitCode != 0) return; }
                int a = xml.IndexOf("<Command>"), b = xml.IndexOf("</Command>");
                if (a < 0 || b < a) return;
                string cmd = SecurityElement.FromString("<c>" + xml.Substring(a + 9, b - a - 9) + "</c>").Text.Trim('"', ' ');
                if (!string.Equals(cmd, Installer.Exe, StringComparison.OrdinalIgnoreCase)) CreateTask();
            }
            catch { }
        }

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
        [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int vk);
        [DllImport("user32.dll")] public static extern short GetKeyState(int vk);
        [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr GetModuleHandle(string name);
        [StructLayout(LayoutKind.Sequential)] public struct MSG { public IntPtr hwnd; public uint message; public IntPtr wParam, lParam; public uint time; public int ptX, ptY; }
        [DllImport("user32.dll")] public static extern int GetMessage(out MSG msg, IntPtr hwnd, uint min, uint max);
        [DllImport("user32.dll")] public static extern bool PostThreadMessage(uint thread, uint msg, IntPtr w, IntPtr l);
        [DllImport("kernel32.dll")] public static extern uint GetCurrentThreadId();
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
        [StructLayout(LayoutKind.Sequential)]
        public struct GUITHREADINFO { public int cbSize, flags; public IntPtr hwndActive, hwndFocus, hwndCapture, hwndMenuOwner, hwndMoveSize, hwndCaret; public RECT rcCaret; }
        [DllImport("user32.dll")] public static extern bool GetGUIThreadInfo(uint thread, ref GUITHREADINFO info);
        [DllImport("user32.dll")] public static extern int SetWindowLong(IntPtr h, int index, int value);

        [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; public POINT(int x, int y) { X = x; Y = y; } }
        [StructLayout(LayoutKind.Sequential)] public struct SIZE { public int CX, CY; public SIZE(int x, int y) { CX = x; CY = y; } }
        [StructLayout(LayoutKind.Sequential, Pack = 1)] public struct BLENDFUNCTION { public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat; }
    }
}
