// Phông chữ tuỳ chọn: phông có sẵn trong máy, hoặc file .ttf / .otf người dùng nạp vào (chép vào thư mục fonts của dữ liệu).
// Mã phông (spec): "" = mặc định; tên phông trong máy (vd "Comic Sans MS"); "file:tên-file.ttf" = phông nạp từ file.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;

namespace MeoGoPhim
{
    static class AppFonts
    {
        public const string FilePrefix = "file:";
        [DllImport("gdi32.dll", CharSet = CharSet.Unicode)] static extern int AddFontResourceEx(string name, uint fl, IntPtr res);
        const uint FR_PRIVATE = 0x10;
        // mỗi file một bộ riêng để biết chắc phông nào đến từ file nào
        static readonly Dictionary<string, PrivateFontCollection> files = new Dictionary<string, PrivateFontCollection>(StringComparer.OrdinalIgnoreCase);
        static readonly Dictionary<string, FontFamily> installed = new Dictionary<string, FontFamily>(StringComparer.OrdinalIgnoreCase);

        public static string Dir { get { return Path.Combine(Settings.Dir, "fonts"); } }

        // ---------- Phông có sẵn trong app (assets\fonts, nhúng vào exe dạng font/<file>.ttf) ----------
        // Giống trang web: Be Vietnam Pro cho chữ, Bricolage Grotesque cho tiêu đề / combo, JetBrains Mono cho phím và số.
        // Đây là phông mặc định; người dùng chọn phông khác trong Cài đặt thì phông đó thắng.
        static PrivateFontCollection builtin;
        static readonly object loadLock = new object();   // nạp một lần; luồng khác (vẽ ảnh nền) hỏi giữa chừng thì chờ
        static volatile bool loaded;
        static FontFamily text, semi, title, mono;
        public static FontFamily Text { get { LoadBuiltIn(); return text; } }    // Be Vietnam Pro (thường + đậm)
        public static FontFamily TextSemi { get { LoadBuiltIn(); return semi; } } // Be Vietnam Pro SemiBold
        public static FontFamily Title { get { LoadBuiltIn(); return title; } }   // Bricolage Grotesque (đậm)
        public static FontFamily Mono { get { LoadBuiltIn(); return mono; } }     // JetBrains Mono (thường + đậm)

        static void LoadBuiltIn()
        {
            if (loaded) return;
            lock (loadLock)
            {
            if (loaded) return;   // luồng khác vừa nạp xong
            var pfc = new PrivateFontCollection();
            try
            {
                // Chép từng phông ra thư mục dữ liệu (một lần, hoặc khi bản mới đổi file) rồi nạp như phông người dùng nạp:
                // nạp thẳng từ bộ nhớ (AddMemoryFont) có lúc mất một họ phông, nạp từ file thì chắc chắn.
                var asm = System.Reflection.Assembly.GetExecutingAssembly();
                string dir = Path.Combine(Settings.Dir, "fonts-builtin");
                Directory.CreateDirectory(dir);
                foreach (string res in asm.GetManifestResourceNames())
                {
                    if (!res.StartsWith("font/", StringComparison.Ordinal)) continue;
                    string path = Path.Combine(dir, Path.GetFileName(res.Substring(5)));
                    using (var s = asm.GetManifestResourceStream(res))
                    {
                        bool same = false;
                        try { same = File.Exists(path) && new FileInfo(path).Length == s.Length; } catch { }
                        if (!same)
                            try { using (var o = File.Create(path)) s.CopyTo(o); } catch { }
                    }
                    try
                    {
                        pfc.AddFontFile(path);
                        AddFontResourceEx(path, FR_PRIVATE, IntPtr.Zero);   // để chữ của control Windows (GDI) cũng dùng được
                    }
                    catch { }
                }
                foreach (var f in pfc.Families)
                {
                    if (f.Name == "Be Vietnam Pro") text = f;
                    else if (f.Name.StartsWith("Be Vietnam Pro Semi", StringComparison.Ordinal)) semi = f;
                    else if (f.Name.StartsWith("Bricolage Grotesque", StringComparison.Ordinal)) title = f;
                    else if (f.Name == "JetBrains Mono") mono = f;
                }
            }
            catch { }
            builtin = pfc;
            loaded = true;   // chỉ báo xong khi đã gán đủ text / semi / title / mono
            }
        }

        // Phông chữ thường của app (thay cho "Segoe UI" viết cứng): phông người dùng chọn → Be Vietnam Pro → Segoe UI
        public static Font Std(float size, FontStyle style = FontStyle.Regular, GraphicsUnit unit = GraphicsUnit.Point)
        {
            return Make(UI.Override ?? Text, size, style, unit) ?? new Font("Segoe UI", size, style, unit);
        }
        // Số / giờ: JetBrains Mono → Segoe UI
        public static Font MonoFont(float size, FontStyle style = FontStyle.Regular, GraphicsUnit unit = GraphicsUnit.Point)
        {
            return Make(Mono, size, style, unit) ?? new Font("Segoe UI", size, style, unit);
        }

        // Họ phông theo mã; null = mặc định hoặc không dùng được (file mất, tên sai)
        public static FontFamily Family(string spec)
        {
            if (string.IsNullOrEmpty(spec)) return null;
            try
            {
                if (spec.StartsWith(FilePrefix, StringComparison.Ordinal))
                {
                    string fn = Path.GetFileName(spec.Substring(FilePrefix.Length));
                    PrivateFontCollection pfc;
                    if (!files.TryGetValue(fn, out pfc))
                    {
                        string path = Path.Combine(Dir, fn);
                        if (!File.Exists(path)) return null;
                        pfc = new PrivateFontCollection();
                        pfc.AddFontFile(path);
                        AddFontResourceEx(path, FR_PRIVATE, IntPtr.Zero); // để chữ của control Windows (GDI) cũng dùng được phông này
                        files[fn] = pfc;
                    }
                    return pfc.Families.Length > 0 ? pfc.Families[0] : null;
                }
                FontFamily f;
                if (!installed.TryGetValue(spec, out f)) { f = new FontFamily(spec); installed[spec] = f; }
                return f;
            }
            catch { return null; }
        }

        // Tạo phông với kiểu gần nhất mà phông đó có (phông chỉ có kiểu thường thì không ép đậm)
        public static Font Make(FontFamily fam, float size, FontStyle style, GraphicsUnit unit = GraphicsUnit.Point)
        {
            if (fam == null) return null;
            try
            {
                foreach (var st in new[] { style, FontStyle.Regular, FontStyle.Bold, FontStyle.Italic })
                    if (fam.IsStyleAvailable(st)) return new Font(fam, size, st, unit);
            }
            catch { }
            return null;
        }

        public static FontStyle BestStyle(FontFamily fam, FontStyle want)
        {
            if (fam == null || fam.IsStyleAvailable(want)) return want;
            return fam.IsStyleAvailable(FontStyle.Regular) ? FontStyle.Regular : FontStyle.Bold;
        }

        // Tên hiện cho người dùng
        public static string Name(string spec)
        {
            if (string.IsNullOrEmpty(spec)) return "";
            var f = Family(spec);
            if (spec.StartsWith(FilePrefix, StringComparison.Ordinal))
                return (f != null ? f.Name : Path.GetFileNameWithoutExtension(spec.Substring(FilePrefix.Length))) + L.T(" (file)", " (file)");
            return spec;
        }

        // Chép file phông vào thư mục dữ liệu. Trả về mã phông, hoặc null nếu Windows không đọc được file này.
        public static string Import(string path)
        {
            try
            {
                var test = new PrivateFontCollection();
                test.AddFontFile(path);
                if (test.Families.Length == 0) { test.Dispose(); return null; }
                test.Dispose();
                Directory.CreateDirectory(Dir);
                string fn = Path.GetFileName(path), dst = Path.Combine(Dir, fn);
                if (!string.Equals(Path.GetFullPath(path), Path.GetFullPath(dst), StringComparison.OrdinalIgnoreCase))
                {
                    if (File.Exists(dst) && new FileInfo(dst).Length != new FileInfo(path).Length)
                        fn = Path.GetFileNameWithoutExtension(fn) + "-" + DateTime.Now.ToString("HHmmss") + Path.GetExtension(fn);
                    File.Copy(path, Path.Combine(Dir, fn), true);
                }
                string spec = FilePrefix + fn;
                return Family(spec) != null ? spec : null;
            }
            catch { return null; }
        }

        // Phông đã nạp từ file (trong thư mục fonts) + phông có trong máy, mỗi loại theo ABC
        public static List<string> All()
        {
            var list = new List<string>();
            try
            {
                if (Directory.Exists(Dir))
                {
                    var fl = new List<string>();
                    foreach (var f in Directory.GetFiles(Dir))
                    {
                        string ext = Path.GetExtension(f).ToLowerInvariant();
                        if (ext == ".ttf" || ext == ".otf" || ext == ".ttc") fl.Add(FilePrefix + Path.GetFileName(f));
                    }
                    fl.Sort(StringComparer.OrdinalIgnoreCase);
                    list.AddRange(fl);
                }
            }
            catch { }
            try
            {
                using (var ifc = new InstalledFontCollection())
                    foreach (var fam in ifc.Families)
                        if (fam.IsStyleAvailable(FontStyle.Regular) || fam.IsStyleAvailable(FontStyle.Bold)) list.Add(fam.Name);
            }
            catch { }
            return list;
        }
    }
}
