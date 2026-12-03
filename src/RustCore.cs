// Cầu nối tới phần Rust (core\, file meogo_core.dll nhúng trong exe).
// Lần đầu cần tới thì giải nén DLL ra %LOCALAPPDATA%\MeoGoPhim\core rồi nạp. Không có DLL hoặc nạp lỗi
// thì Available = false và app làm theo cách cũ (C#), không báo lỗi gì.
using System;
using System.IO;
using System.Runtime.InteropServices;

namespace MeoGoPhim
{
    static class RustCore
    {
        const int ApiVersion = 1;
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr LoadLibraryW(string path);
        [DllImport("meogo_core.dll")] static extern int meogo_version();
        [DllImport("meogo_core.dll", CharSet = CharSet.Unicode)] static extern IntPtr meogo_decode(string path, out int len, out int rate);
        [DllImport("meogo_core.dll")] static extern void meogo_free(IntPtr ptr, int len);

        static readonly object gate = new object();
        static bool tried;
        static bool ok;

        public static bool Available
        {
            get
            {
                lock (gate)
                {
                    if (tried) return ok;
                    tried = true;
                    try { ok = Load(); } catch { ok = false; }
                    return ok;
                }
            }
        }

        static bool Load()
        {
            var asm = System.Reflection.Assembly.GetExecutingAssembly();
            using (var s = asm.GetManifestResourceStream("meogo_core.dll"))
            {
                if (s == null) return false;
                var bytes = new byte[s.Length];
                int got = 0;
                while (got < bytes.Length) { int n = s.Read(bytes, got, bytes.Length - got); if (n <= 0) break; got += n; }
                // Tên file kèm mã băm: bản mới không phải ghi đè DLL mà bản cũ (đang chạy) còn giữ
                string hash;
                using (var sha = System.Security.Cryptography.SHA1.Create())
                    hash = BitConverter.ToString(sha.ComputeHash(bytes), 0, 6).Replace("-", "").ToLowerInvariant();
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MeoGoPhim", "core", hash);
                string fp = Path.Combine(dir, "meogo_core.dll");
                if (!File.Exists(fp) || new FileInfo(fp).Length != bytes.Length)
                {
                    Directory.CreateDirectory(dir);
                    string tmp = fp + ".tmp";
                    File.WriteAllBytes(tmp, bytes);
                    if (File.Exists(fp)) File.Delete(fp);
                    File.Move(tmp, fp);
                }
                if (LoadLibraryW(fp) == IntPtr.Zero) return false;
            }
            return meogo_version() == ApiVersion;
        }

        // Đọc file âm thanh thành mono f32 (tần số gốc của file). null nếu không đọc được.
        public static float[] Decode(string path, out int rate)
        {
            rate = 0;
            if (!Available) return null;
            int len;
            IntPtr p = meogo_decode(path, out len, out rate);
            if (p == IntPtr.Zero) return null;
            try
            {
                var a = new float[len];
                Marshal.Copy(p, a, 0, len);
                return a;
            }
            finally { meogo_free(p, len); }
        }
    }
}
