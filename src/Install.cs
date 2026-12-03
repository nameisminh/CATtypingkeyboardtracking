// Cài vào máy / gỡ cài đặt mà không cần trình cài riêng: chính file exe làm việc đó.
//   MeoGoPhim.exe --install     chép exe vào %LOCALAPPDATA%\Programs\MeoGoPhim, tạo lối tắt Start Menu,
//                               đăng ký trong Settings › Apps (gỡ được như app bình thường)
//   MeoGoPhim.exe --uninstall   ngược lại; hỏi có xoá luôn thiết lập + thống kê hay không
// Cài vào thư mục của người dùng nên không cần quyền Admin, và phần tự cập nhật luôn ghi được exe.
using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace MeoGoPhim
{
    static class Installer
    {
        const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\MeoGoPhim";
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        public const string QuitEventName = "MeoGoPhim_Quit_7f3a"; // bản đang chạy nghe tín hiệu này để tự thoát

        public static string Dir { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "MeoGoPhim"); } }
        public static string Exe { get { return Path.Combine(Dir, "MeoGoPhim.exe"); } }
        static string Shortcut { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), L.T("Mèo Gõ Phím", "Typing Cat") + ".lnk"); } }
        static string ShortcutOther { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), L.T("Typing Cat", "Mèo Gõ Phím") + ".lnk"); } }
        static string DesktopLnk { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), L.T("Mèo Gõ Phím", "Typing Cat") + ".lnk"); } }
        static string DesktopLnkOther { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), L.T("Typing Cat", "Mèo Gõ Phím") + ".lnk"); } }
        // Trình cài MeoGoPhim-Setup.exe gọi "--install --silent": không hiện hộp thoại, không tự mở mèo; lỗi ghi vào file này
        public static string SilentErrorFile { get { return Path.Combine(Path.GetTempPath(), "MeoGoPhim-install-error.txt"); } }

        public static bool IsInstalled
        {
            get { return string.Equals(Path.GetFullPath(Application.ExecutablePath), Path.GetFullPath(Exe), StringComparison.OrdinalIgnoreCase); }
        }

        // Báo bản đang chạy thoát (lưu số phím trước), rồi chờ nó nhả mutex
        static void StopRunning()
        {
            try { EventWaitHandle ev; if (EventWaitHandle.TryOpenExisting(QuitEventName, out ev)) using (ev) ev.Set(); } catch { }
            try
            {
                using (var m = new Mutex(false, "MeoGoPhim_SingleInstance_7f3a"))
                {
                    bool got;
                    try { got = m.WaitOne(8000); } catch (AbandonedMutexException) { got = true; }
                    if (got) m.ReleaseMutex();
                }
            }
            catch { }
            Thread.Sleep(400); // để tiến trình cũ thoát hẳn, nhả file exe
        }

        // silent: do trình cài gọi (không hộp thoại, không mở mèo). desktop: tạo thêm lối tắt ngoài Desktop.
        // Trả về true nếu cài được.
        public static bool Install(bool silent = false, bool desktop = false)
        {
            string self = Application.ExecutablePath;
            try
            {
                try { File.Delete(SilentErrorFile); } catch { }
                StopRunning();
                Directory.CreateDirectory(Dir);
                if (!IsInstalled)
                {
                    if (File.Exists(Exe))
                    {
                        string old = Path.Combine(Dir, "MeoGoPhim.old.exe");
                        try { if (File.Exists(old)) File.Delete(old); } catch { }
                        try { File.Delete(Exe); } catch { File.Move(Exe, old); } // còn bị khoá thì dời sang bên
                    }
                    File.Copy(self, Exe, true);
                    // mang thiết lập + thống kê của bản portable theo vào chỗ cài
                    string data = Path.Combine(Dir, Settings.DataFolder);
                    if (!File.Exists(Path.Combine(data, "settings.txt")) && File.Exists(Settings.FilePath)) Settings.CopyTree(Settings.Dir, data);
                }
                MakeShortcut(Shortcut, Exe);
                try { if (File.Exists(ShortcutOther)) File.Delete(ShortcutOther); } catch { }
                if (desktop) { MakeShortcut(DesktopLnk, Exe); try { if (File.Exists(DesktopLnkOther)) File.Delete(DesktopLnkOther); } catch { } }
                Register();
                // đang bật khởi động cùng Windows ở chỗ cũ → trỏ sang chỗ mới
                using (var k = Registry.CurrentUser.OpenSubKey(RunKey, true))
                    if (k != null && k.GetValue("MeoGoPhim") != null) k.SetValue("MeoGoPhim", "\"" + Exe + "\"");
                if (silent) return true;

                MessageBox.Show(L.T("Đã cài Mèo Gõ Phím vào máy.\n\nTìm \"Mèo Gõ Phím\" trong Start Menu để mở. Muốn gỡ thì vào Settings › Apps hoặc Cài đặt › Hệ thống.",
                                    "Typing Cat is installed.\n\nFind \"Typing Cat\" in the Start Menu. To remove it, use Settings › Apps or the app's Settings › System."),
                    L.T("Mèo Gõ Phím", "Typing Cat"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                Process.Start(new ProcessStartInfo(Exe, "--relaunch") { UseShellExecute = true });
                return true;
            }
            catch (Exception ex)
            {
                if (silent) { try { File.WriteAllText(SilentErrorFile, ex.Message); } catch { } return false; }
                MessageBox.Show(L.T("Chưa cài được: ", "Couldn't install: ") + ex.Message, L.T("Mèo Gõ Phím", "Typing Cat"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
        }

        public static void Uninstall()
        {
            string title = L.T("Gỡ Mèo Gõ Phím", "Uninstall Typing Cat");
            if (MessageBox.Show(L.T("Gỡ Mèo Gõ Phím khỏi máy?", "Remove Typing Cat from this PC?"), title, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            bool wipe = MessageBox.Show(L.T("Xoá luôn thiết lập và thống kê số phím?\n\nChọn No để giữ lại, lần sau cài lại vẫn còn.",
                                            "Also delete your settings and typing statistics?\n\nChoose No to keep them for a later reinstall."),
                                        title, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
            StopRunning();
            try { using (var k = Registry.CurrentUser.OpenSubKey(RunKey, true)) if (k != null) k.DeleteValue("MeoGoPhim", false); } catch { }
            try { if (Elevation.TaskExists()) Elevation.DeleteTask(); } catch { }
            try { if (File.Exists(Shortcut)) File.Delete(Shortcut); } catch { }
            try { if (File.Exists(ShortcutOther)) File.Delete(ShortcutOther); } catch { }
            try { if (File.Exists(DesktopLnk)) File.Delete(DesktopLnk); } catch { }
            try { if (File.Exists(DesktopLnkOther)) File.Delete(DesktopLnkOther); } catch { }
            try { Registry.CurrentUser.DeleteSubKeyTree(UninstallKey, false); } catch { }
            if (wipe)
            {
                try { if (Directory.Exists(Settings.Dir)) Directory.Delete(Settings.Dir, true); } catch { }
                try { if (Directory.Exists(Settings.OldDir)) Directory.Delete(Settings.OldDir, true); } catch { }
            }
            else Settings.Backup(true); // thư mục cài (có cả dữ liệu) sắp bị xoá: giữ một bản trong %APPDATA% cho lần cài lại
            MessageBox.Show(L.T("Đã gỡ Mèo Gõ Phím. Tạm biệt nhé!", "Typing Cat has been removed. Bye!"), title, MessageBoxButtons.OK, MessageBoxIcon.Information);
            // exe đang chạy không tự xoá được: nhờ cmd xoá thư mục sau khi tiến trình này thoát
            if (Directory.Exists(Dir) && IsInstalled)
                try
                {
                    Process.Start(new ProcessStartInfo("cmd.exe", "/c ping 127.0.0.1 -n 3 > nul & rmdir /s /q \"" + Dir + "\"")
                        { CreateNoWindow = true, UseShellExecute = false, WorkingDirectory = Path.GetTempPath() });
                }
                catch { }
        }

        static void Register()
        {
            using (var k = Registry.CurrentUser.CreateSubKey(UninstallKey))
            {
                var ver = Assembly.GetExecutingAssembly().GetName().Version;
                k.SetValue("DisplayName", L.T("Mèo Gõ Phím", "Typing Cat"));
                k.SetValue("DisplayVersion", ver.ToString(3));
                k.SetValue("Publisher", CatForm.Author);
                k.SetValue("DisplayIcon", Exe);
                k.SetValue("InstallLocation", Dir);
                k.SetValue("UninstallString", "\"" + Exe + "\" --uninstall");
                k.SetValue("URLInfoAbout", CatForm.RepoUrl);
                k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                try { k.SetValue("EstimatedSize", (int)(new FileInfo(Exe).Length / 1024), RegistryValueKind.DWord); } catch { }
            }
        }

        // Sau khi tự cập nhật: sửa số phiên bản hiện trong Settings › Apps
        public static void RefreshVersion() { if (IsInstalled) try { Register(); } catch { } }

        static void MakeShortcut(string lnk, string target)
        {
            Type t = Type.GetTypeFromProgID("WScript.Shell");
            object sh = Activator.CreateInstance(t);
            try
            {
                object sc = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, sh, new object[] { lnk });
                Type st = sc.GetType();
                st.InvokeMember("TargetPath", BindingFlags.SetProperty, null, sc, new object[] { target });
                st.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, sc, new object[] { Path.GetDirectoryName(target) });
                st.InvokeMember("Description", BindingFlags.SetProperty, null, sc, new object[] { L.T("Chú mèo gõ phím cùng bạn", "A little cat that types with you") });
                st.InvokeMember("Save", BindingFlags.InvokeMethod, null, sc, null);
                System.Runtime.InteropServices.Marshal.FinalReleaseComObject(sc);
            }
            finally { System.Runtime.InteropServices.Marshal.FinalReleaseComObject(sh); }
        }
    }
}
