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
        public const string ShowEventName = "MeoGoPhim_Show_7f3a"; // mở exe lần nữa: bản đang chạy hiện mèo + Cài đặt

        public static string Dir { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "MeoGoPhim"); } }
        public static string Exe { get { return Path.Combine(Dir, "MeoGoPhim.exe"); } }
        static string Shortcut { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), L.T("Mèo Gõ Phím", "Typing Cat") + ".lnk"); } }
        static string ShortcutOther { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), L.T("Typing Cat", "Mèo Gõ Phím") + ".lnk"); } }
        static string DesktopLnk { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), L.T("Mèo Gõ Phím", "Typing Cat") + ".lnk"); } }
        static string DesktopLnkOther { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), L.T("Typing Cat", "Mèo Gõ Phím") + ".lnk"); } }
        // Trình cài MeoGoPhim-Setup.exe gọi "--install --silent": không hiện hộp thoại, không tự mở mèo; lỗi ghi vào file này
        public static string SilentErrorFile { get { return Path.Combine(Path.GetTempPath(), "MeoGoPhim-install-error.txt"); } }

        // Đặt file exe mới vào chỗ exe cũ mà lúc nào cũng còn một exe chạy được ở đó (kể cả khi máy tắt ngang giữa chừng):
        // 1) chép bản mới thành "<tên>.new.exe" ngay cạnh, ghi hẳn xuống đĩa; phần chép lâu nhất xong mà exe cũ chưa bị đụng tới
        // 2) dời exe cũ sang "<tên>.old.exe" rồi đổi tên bản mới vào: hai lần đổi tên liền nhau trong cùng thư mục, gần như tức thì
        // Lần 2 lỗi thì trả exe cũ về chỗ. Exe đang chạy vẫn đổi tên được (Windows cho phép), nên dùng được cho cả tự cập nhật.
        public static void SwapIn(string fresh, string exe)
        {
            string dir = Path.GetDirectoryName(exe), name = Path.GetFileNameWithoutExtension(exe);
            string tmp = Path.Combine(dir, name + ".new.exe"), old = Path.Combine(dir, name + ".old.exe");
            if (File.Exists(tmp)) File.Delete(tmp);
            using (var src = new FileStream(fresh, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete))
            using (var dst = new FileStream(tmp, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1 << 16, FileOptions.WriteThrough))
            {
                src.CopyTo(dst);
                dst.Flush(true);
            }
            if (!File.Exists(exe)) { File.Move(tmp, exe); return; }
            try { if (File.Exists(old)) File.Delete(old); } catch { old = Path.Combine(dir, name + ".old-" + DateTime.Now.Ticks + ".exe"); } // .old cũ còn bị khoá
            File.Move(exe, old);
            try { File.Move(tmp, exe); }
            catch { try { File.Move(old, exe); } catch { } try { File.Delete(tmp); } catch { } throw; }
            try { File.Delete(old); } catch { } // exe đang chạy thì chưa xoá được: lần mở sau dọn (Updater.Cleanup)
        }

        public static bool IsInstalled
        {
            get { return string.Equals(Path.GetFullPath(Application.ExecutablePath), Path.GetFullPath(Exe), StringComparison.OrdinalIgnoreCase); }
        }

        // Báo bản đang chạy thoát (lưu số phím trước) rồi GIỮ mutex "một bản" cho tới khi chép xong file:
        // trong lúc đó không bản nào mở lên được (vd lệnh --relaunch chạy song song sẽ phải chờ).
        // Bản mới chiếm mutex giữa chừng thì báo thoát lại, mỗi giây một lần, tối đa 20 giây.
        // Nhả mutex xong, tiến trình cũ còn phải dọn dẹp rồi mới thoát hẳn (và nhả file exe): chờ tới lúc đó,
        // chứ không đoán một khoảng cố định. wasRunning = lúc gọi có một chú mèo đang chạy (cài xong thì mở lại).
        // Trả về mutex đang giữ (gọi Release khi xong), null nếu không dừng được mèo đang chạy.
        static Mutex StopRunning(out bool wasRunning)
        {
            wasRunning = false;
            Mutex m = null;
            try
            {
                m = new Mutex(false, "MeoGoPhim_SingleInstance_7f3a");
                var until = DateTime.Now.AddSeconds(20);
                while (DateTime.Now < until)
                {
                    bool got;
                    try { got = m.WaitOne(0); } catch (AbandonedMutexException) { got = true; }
                    if (!got)
                    {
                        wasRunning = true;
                        try { EventWaitHandle ev; if (EventWaitHandle.TryOpenExisting(QuitEventName, out ev)) using (ev) ev.Set(); } catch { }
                        try { got = m.WaitOne(1000); } catch (AbandonedMutexException) { got = true; }
                    }
                    if (got)
                    {
                        if (WaitOldCatsExit(until)) wasRunning = true;
                        return m;
                    }
                }
            }
            catch { }
            if (m != null) m.Dispose();
            return null;
        }

        // Chờ các tiến trình MeoGoPhim mở trước tiến trình này (mèo cũ đang thoát) kết thúc hẳn.
        // Bỏ qua tiến trình mở sau (vd "--relaunch" đang chờ mutex mình giữ, chờ nó thì kẹt nhau).
        // Trả về true nếu có mèo cũ phải chờ.
        static bool WaitOldCatsExit(DateTime until)
        {
            bool any = false;
            try
            {
                var me = Process.GetCurrentProcess();
                DateTime mine = me.StartTime; int myId = me.Id;
                foreach (var p in Process.GetProcessesByName("MeoGoPhim"))
                    using (p)
                    {
                        try
                        {
                            if (p.Id == myId || p.StartTime >= mine || p.HasExited) continue;
                            any = true;
                            p.WaitForExit(Math.Max(3000, (int)(until - DateTime.Now).TotalMilliseconds));
                        }
                        catch { }   // tiến trình của người dùng khác / quyền Admin: không đọc được thì thôi
                    }
            }
            catch { }
            return any;
        }
        static void Release(Mutex m) { if (m == null) return; try { m.ReleaseMutex(); } catch { } m.Dispose(); }

        // Exe trên đĩa không còn là bản tiến trình này đang chạy (bị cài / cập nhật đè trong lúc nó mở lên):
        // so dấu thời gian build (PE TimeDateStamp) của bản trong bộ nhớ với file trên đĩa.
        public static bool StaleImage()
        {
            try
            {
                IntPtr b = Process.GetCurrentProcess().MainModule.BaseAddress;
                int stamp = System.Runtime.InteropServices.Marshal.ReadInt32(b, System.Runtime.InteropServices.Marshal.ReadInt32(b, 0x3C) + 8);
                using (var fs = new FileStream(Application.ExecutablePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (var br = new BinaryReader(fs))
                {
                    fs.Position = 0x3C; fs.Position = br.ReadInt32() + 8;
                    return br.ReadInt32() != stamp;
                }
            }
            catch { return false; }
        }

        // silent: do trình cài gọi (không hộp thoại, không mở mèo). desktop: tạo thêm lối tắt ngoài Desktop.
        // Trả về true nếu cài được.
        public static bool Install(bool silent = false, bool desktop = false)
        {
            string self = Application.ExecutablePath;
            Mutex held = null;
            bool wasRunning;
            try
            {
                try { File.Delete(SilentErrorFile); } catch { }
                held = StopRunning(out wasRunning);
                // mèo cũ không chịu thoát: đừng chép rồi báo "xong" trong khi bản cũ vẫn chạy
                // (mèo mới mở lên sẽ thấy đã có mèo và tự tắt, người dùng vẫn dùng bản cũ mà không biết)
                if (held == null)
                    throw new Exception(L.T("Mèo Gõ Phím đang chạy và chưa thoát được. Hãy chuột phải vào mèo › Thoát, rồi cài lại.",
                                            "Typing Cat is running and couldn't be closed. Right-click the cat › Exit, then install again."));
                Directory.CreateDirectory(Dir);
                if (!IsInstalled)
                {
                    SwapIn(self, Exe); // không xoá exe cũ trước khi bản mới đã nằm sẵn trên đĩa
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
                Release(held); held = null;   // file đã ở chỗ mới: giờ mới cho mèo mở lên
                if (silent)
                {
                    // đã tắt mèo cũ để cài: mở lại đúng bản vừa cài (trình cài có mở thêm thì bản sau tự nhường)
                    if (wasRunning) try { Process.Start(new ProcessStartInfo(Exe, "--relaunch") { UseShellExecute = true, WorkingDirectory = Dir }); } catch { }
                    return true;
                }

                MessageBox.Show(L.T("Đã cài Mèo Gõ Phím vào máy.\n\nTìm \"Mèo Gõ Phím\" trong Start Menu để mở. Muốn gỡ thì vào Settings › Apps hoặc Cài đặt › Hệ thống.",
                                    "Typing Cat is installed.\n\nFind \"Typing Cat\" in the Start Menu. To remove it, use Settings › Apps or the app's Settings › System."),
                    L.T("Mèo Gõ Phím", "Typing Cat"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                Process.Start(new ProcessStartInfo(Exe, "--relaunch") { UseShellExecute = true });
                return true;
            }
            catch (Exception ex)
            {
                Release(held); held = null;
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
            bool wasRunning;
            Release(StopRunning(out wasRunning));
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
            // (thử lại mỗi giây tới 30 lần, phòng khi Windows còn giữ file exe thêm một lúc)
            if (Directory.Exists(Dir) && IsInstalled)
                try
                {
                    string q = "\"" + Dir + "\"";
                    Process.Start(new ProcessStartInfo("cmd.exe", "/c for /l %i in (1,1,30) do (ping 127.0.0.1 -n 2 > nul & rmdir /s /q " + q + " 2> nul & if not exist " + q + " exit)")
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
