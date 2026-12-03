// Nhật ký lỗi: ghi lỗi bất ngờ vào MeoGoPhim-data\log.txt ngay trên máy, không gửi đi đâu.
// Chỉ ghi thông tin lỗi (loại lỗi, chỗ xảy ra, phiên bản app/Windows), không bao giờ ghi phím bạn gõ.
// Người dùng tự mở hoặc sao chép nhật ký trong Cài đặt › Chung để báo lỗi nếu muốn.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace MeoGoPhim
{
    static class ErrorLog
    {
        const long MaxBytes = 256 * 1024;  // quá thì bỏ bớt nửa cũ
        static readonly object gate = new object();
        static readonly Dictionary<string, DateTime> recent = new Dictionary<string, DateTime>();
        public static int SessionCount;

        public static string FilePath { get { return Path.Combine(Settings.Dir, "log.txt"); } }

        // where: chỗ xảy ra ("ui", "draw", "crash"…). Cùng một lỗi ở cùng chỗ chỉ ghi lại sau 10 phút, khỏi đầy file khi lỗi lặp mỗi khung hình.
        public static void Write(string where, Exception ex)
        {
            if (ex == null) return;
            try
            {
                lock (gate)
                {
                    string key = where + "|" + ex.GetType().FullName + "|" + ex.Message;
                    DateTime last;
                    if (recent.TryGetValue(key, out last) && (DateTime.Now - last).TotalMinutes < 10) return;
                    recent[key] = DateTime.Now;
                    SessionCount++;

                    var sb = new StringBuilder();
                    sb.Append("=== ").Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")).Append("  [").Append(where).Append("]  v")
                      .Append(Updater.Current).Append("  ").Append(WindowsVersion()).AppendLine();
                    sb.AppendLine(ex.ToString());
                    sb.AppendLine();

                    string path = FilePath;
                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    Trim(path);
                    File.AppendAllText(path, sb.ToString(), new UTF8Encoding(false));
                }
            }
            catch { } // ghi nhật ký không được thì thôi, không để lỗi chồng lỗi
        }

        static void Trim(string path)
        {
            var fi = new FileInfo(path);
            if (!fi.Exists || fi.Length < MaxBytes) return;
            string text = File.ReadAllText(path);
            int cut = text.IndexOf("=== ", text.Length / 2, StringComparison.Ordinal);
            File.WriteAllText(path, cut > 0 ? text.Substring(cut) : "", new UTF8Encoding(false));
        }

        // Số lỗi trong file và lúc ghi gần nhất
        public static int Count(out DateTime lastAt)
        {
            lastAt = DateTime.MinValue;
            try
            {
                if (!File.Exists(FilePath)) return 0;
                int n = 0;
                foreach (string line in File.ReadAllLines(FilePath))
                    if (line.StartsWith("=== ", StringComparison.Ordinal))
                    {
                        n++;
                        DateTime d;
                        if (line.Length >= 23 && DateTime.TryParse(line.Substring(4, 19), out d)) lastAt = d;
                    }
                return n;
            }
            catch { return 0; }
        }

        // Nội dung để dán vào báo lỗi: thông tin máy + phần cuối nhật ký
        public static string Report()
        {
            var sb = new StringBuilder();
            sb.AppendLine("Mèo Gõ Phím v" + Updater.Current);
            sb.AppendLine("Windows: " + WindowsVersion() + (Environment.Is64BitOperatingSystem ? " (64-bit)" : " (32-bit)"));
            sb.AppendLine(".NET: " + Environment.Version);
            sb.AppendLine();
            try
            {
                if (File.Exists(FilePath))
                {
                    string text = File.ReadAllText(FilePath);
                    if (text.Length > 30000) text = "…\n" + text.Substring(text.Length - 30000);
                    sb.Append(text);
                }
                else sb.AppendLine(L.T("(chưa có lỗi nào được ghi lại)", "(no errors logged)"));
            }
            catch (Exception ex) { sb.AppendLine("(" + ex.Message + ")"); }
            return sb.ToString();
        }

        // Environment.OSVersion báo sai (6.2.9200) với app không có manifest, nên đọc từ registry: "Windows 11 Pro 24H2 (build 26100.2605)"
        static string winVer;
        static string WindowsVersion()
        {
            if (winVer != null) return winVer;
            try
            {
                using (var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                {
                    string name = (k.GetValue("ProductName") ?? "Windows").ToString();
                    string build = (k.GetValue("CurrentBuild") ?? "").ToString();
                    object ubr = k.GetValue("UBR");
                    string disp = (k.GetValue("DisplayVersion") ?? k.GetValue("ReleaseId") ?? "").ToString();
                    int b;
                    // Windows 11 vẫn ghi ProductName là "Windows 10 …"
                    if (int.TryParse(build, out b) && b >= 22000) name = name.Replace("Windows 10", "Windows 11");
                    winVer = name + (disp.Length > 0 ? " " + disp : "") + " (build " + build + (ubr != null ? "." + ubr : "") + ")";
                }
            }
            catch { winVer = Environment.OSVersion.VersionString; }
            return winVer;
        }

        public static void Clear() { try { lock (gate) { if (File.Exists(FilePath)) File.Delete(FilePath); recent.Clear(); } } catch { } }
    }
}
