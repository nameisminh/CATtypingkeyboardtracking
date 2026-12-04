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
