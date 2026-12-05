// Tự kiểm tra và cài bản mới từ GitHub Releases.
//
// HỢP ĐỒNG CỐ ĐỊNH GIỮA CÁC PHIÊN BẢN — đừng đổi, nếu không các bản đã cài sẽ không tự cập nhật được nữa:
//   1. Bản cũ hỏi:  https://api.github.com/repos/nameisminh/CATtypingkeyboardtracking/releases/latest
//      → luôn đăng bản mới thành Release "Latest" (không phải Draft / Pre-release) trên đúng repo này.
//   2. Tag có dạng  vX.Y.Z  (ví dụ v2.4.0), lớn hơn AssemblyVersion của bản cũ.
//   3. Release có file đính kèm tên  MeoGoPhim-v<X.Y.Z>-windows.zip  (package.ps1 tạo ra),
//      bên trong có  MeoGoPhim.exe  với FileVersion >= số trong tag.
//   4. Kèm file  MeoGoPhim-v<X.Y.Z>-windows.zip.sha256  (package.ps1 tạo ra) chứa mã SHA-256 của zip.
//      Thiếu file này hoặc mã không khớp thì app KHÔNG cài.
//   Phần mô tả của Release (vài dòng đầu) được hiện trong hộp hỏi cập nhật.
// Đổi tên repo thì GitHub tự chuyển hướng API, nhưng đừng xoá repo cũ.
//
// Chỉ gửi đi một yêu cầu đọc công khai tới GitHub; không gửi phím, số liệu hay thông tin máy.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Reflection;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace MeoGoPhim
{
    static class Updater
    {
        public const string Api = "https://api.github.com/repos/nameisminh/CATtypingkeyboardtracking/releases/latest";

        public class Info { public Version Ver; public string Tag, Zip, Sha, Page, Notes; }

        // Vài dòng đầu của ghi chú phát hành, bỏ ký hiệu Markdown cho dễ đọc trong hộp thoại
        public static string ShortNotes(Info i, int maxLines, int maxChars)
        {
            if (i == null || string.IsNullOrEmpty(i.Notes)) return "";
            var sb = new StringBuilder();
            int n = 0;
            foreach (string raw in i.Notes.Replace("\r", "").Split('\n'))
            {
                string s = raw.Trim().TrimStart('#', ' ').Replace("**", "").Replace("`", "");
                if (s.StartsWith("- ") || s.StartsWith("* ")) s = "• " + s.Substring(2);
                if (s.Length == 0) continue;
                if (n++ >= maxLines || sb.Length + s.Length > maxChars) { sb.Append("…"); break; }
                sb.AppendLine(s);
            }
            return sb.ToString().TrimEnd();
        }

        public static Version Current { get { return Norm(Assembly.GetExecutingAssembly().GetName().Version); } }

        static Version Norm(Version v) { return new Version(v.Major, v.Minor, Math.Max(0, v.Build)); }

        // "v2.4.0", "2.4", "v2.4.0-beta" → 2.4.0
        public static Version Parse(string tag)
        {
            if (string.IsNullOrEmpty(tag)) return null;
            tag = tag.Trim().TrimStart('v', 'V');
            int cut = tag.IndexOfAny(new[] { '-', '+', ' ' });
            if (cut > 0) tag = tag.Substring(0, cut);
            if (tag.IndexOf('.') < 0) tag += ".0";
            Version v;
            return Version.TryParse(tag, out v) ? Norm(v) : null;
        }

        static WebClient Client()
        {
            try { ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; } catch { } // TLS 1.2
            var wc = new WebClient { Encoding = Encoding.UTF8 };
            wc.Headers[HttpRequestHeader.UserAgent] = "MeoGoPhim-Updater";
            wc.Headers[HttpRequestHeader.Accept] = "application/vnd.github+json";
            return wc;
        }

        // Gọi ở luồng nền. null = không mạng / GitHub trả lỗi / Release không đúng hợp đồng.
        public static Info Fetch()
        {
            try
            {
                string json;
                using (var wc = Client()) json = wc.DownloadString(Api);
                var d = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(json);
                if (true.Equals(Get(d, "draft")) || true.Equals(Get(d, "prerelease"))) return null;
                var info = new Info { Tag = Get(d, "tag_name") as string, Page = Get(d, "html_url") as string, Notes = Get(d, "body") as string };
                info.Ver = Parse(info.Tag);
                if (info.Ver == null) return null;
                var assets = Get(d, "assets") as IEnumerable;
                if (assets != null)
                    foreach (object o in assets)
                    {
                        var a = o as Dictionary<string, object>;
                        string name = a == null ? null : Get(a, "name") as string;
                        if (name == null || !name.StartsWith("MeoGoPhim", StringComparison.OrdinalIgnoreCase)) continue;
                        if (name.EndsWith("-windows.zip", StringComparison.OrdinalIgnoreCase)) info.Zip = Get(a, "browser_download_url") as string;
                        else if (name.EndsWith("-windows.zip.sha256", StringComparison.OrdinalIgnoreCase)) info.Sha = Get(a, "browser_download_url") as string;
                    }
                return info;
            }
            catch { return null; }
        }

        public static string Sha256(string path)
        {
            using (var f = File.OpenRead(path))
            using (var h = System.Security.Cryptography.SHA256.Create())
                return BitConverter.ToString(h.ComputeHash(f)).Replace("-", "").ToLowerInvariant();
        }

        static object Get(Dictionary<string, object> d, string k) { object v; return d.TryGetValue(k, out v) ? v : null; }

        public static bool IsNewer(Info i) { return i != null && i.Ver != null && i.Ver > Current; }

        // Xoá exe cũ (.old*.exe) và bản chép dở (.new.exe) còn sót từ lần cập nhật / cài trước
        public static void Cleanup()
        {
            try
            {
                string exe = Application.ExecutablePath, name = Path.GetFileNameWithoutExtension(exe);
                foreach (var f in Directory.GetFiles(Path.GetDirectoryName(exe), name + ".*.exe"))
                {
                    string mid = Path.GetFileName(f).Substring(name.Length + 1);
                    if (mid == "new.exe" || mid.StartsWith("old")) try { File.Delete(f); } catch { }
                }
            }
            catch { }
        }

        // Gọi ở luồng nền. Tải zip → lấy MeoGoPhim.exe → dời exe đang chạy sang .old.exe
        // (Windows cho đổi tên exe đang chạy) → đặt exe mới vào đúng chỗ cũ. null = xong, còn lại là lý do lỗi.
        public static string Install(Info i)
        {
            if (i == null || string.IsNullOrEmpty(i.Zip)) return L.T("Bản mới chưa có file cài đặt.", "The new release has no download file.");
            string exe = Application.ExecutablePath;
            string tmp = Path.Combine(Path.GetTempPath(), "MeoGoPhim-update-" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(tmp);
                string zip = Path.Combine(tmp, "update.zip"), fresh = Path.Combine(tmp, "MeoGoPhim.exe");
                if (string.IsNullOrEmpty(i.Sha)) return L.T("Bản mới thiếu file mã kiểm tra (.sha256), nên không cài để an toàn.", "The release has no checksum file (.sha256), so it won't be installed.");
                string want;
                using (var wc = Client())
                {
                    want = wc.DownloadString(i.Sha).Trim();
                    wc.DownloadFile(i.Zip, zip);
                }
                if (want.Length < 64) return L.T("File mã kiểm tra không hợp lệ.", "The checksum file is invalid.");
                want = want.Substring(0, 64);
                if (!string.Equals(Sha256(zip), want, StringComparison.OrdinalIgnoreCase))
                    return L.T("File tải về bị lỗi hoặc đã bị sửa (mã SHA-256 không khớp).", "The download is damaged or was altered (SHA-256 mismatch).");
                using (var z = ZipFile.OpenRead(zip))
                {
                    ZipArchiveEntry entry = null;
                    foreach (var en in z.Entries)
                        if (en.Name.Equals("MeoGoPhim.exe", StringComparison.OrdinalIgnoreCase)) { entry = en; break; }
                    if (entry == null) return L.T("Không thấy MeoGoPhim.exe trong file tải về.", "MeoGoPhim.exe is missing from the download.");
                    entry.ExtractToFile(fresh, true);
                }
                Version nv;
                if (!Version.TryParse(FileVersionInfo.GetVersionInfo(fresh).FileVersion ?? "", out nv) || Norm(nv) < i.Ver)
                    return L.T("File tải về không đúng phiên bản.", "The downloaded file has the wrong version.");

                Installer.SwapIn(fresh, exe); // chép sẵn bên cạnh rồi mới tráo: tắt máy giữa chừng vẫn còn exe chạy được
                return null;
            }
            catch (UnauthorizedAccessException)
            {
                return L.T("Không có quyền ghi vào thư mục của app. Hãy tải bản mới bằng tay.", "No permission to write to the app's folder. Please download the new version manually.");
            }
            catch (Exception ex) { return ex.Message; }
            finally { try { Directory.Delete(tmp, true); } catch { } }
        }
    }
}
