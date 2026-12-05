// Gói cài đặt .zip: settings.txt + các file mà thiết lập trỏ tới, để sang máy khác nhập vào là đủ ảnh, phông, tiếng.
//   settings.txt              các dòng thiết lập (như file .txt cũ); đường dẫn tới file đi kèm viết thành "@data/<thư mục>/<tên>"
//   files/kbart/<tên>         ảnh trên bàn phím (kart=)
//   files/fonts/<tên>         phông nạp từ file (font_*=file:<tên>)
//   files/characters/<tên>    ảnh nhân vật (png1=, png2=)
//   files/sounds/<tên>        tiếng mèo riêng (meowfile=)
//   files/logos/<id áo>.png   logo trên áo bóng đá (cả thư mục)
//   files/packs/<tên>[/…]     gói tiếng gõ: cả thư mục Mechvibes, hoặc một file âm thanh (keypack=)
// Khi nhập, các file được bung vào thư mục dữ liệu của máy đó (Settings.Dir) và "@data/" đổi thành đường dẫn thật.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace MeoGoPhim
{
    static class SettingsPack
    {
        const string DataTag = "@data/";
        static readonly string[] Folders = { "kbart", "fonts", "characters", "sounds", "packs", "logos" };

        public static bool IsZipName(string path) { return path.EndsWith(".zip", StringComparison.OrdinalIgnoreCase); }
        public static bool IsZip(string path)
        {
            try { using (var fs = File.OpenRead(path)) return fs.ReadByte() == 'P' && fs.ReadByte() == 'K'; }
            catch { return false; }
        }

        // lines: các dòng thiết lập (đã bỏ số liệu cá nhân); dòng nào trỏ ra file ngoài được viết lại thành "@data/…"
        public static void Write(string path, List<string> lines)
        {
            var files = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);   // tên trong gói → file trên máy
            for (int j = 0; j < lines.Count; j++)
            {
                int i = lines[j].IndexOf('='); if (i <= 0) continue;
                string k = lines[j].Substring(0, i), v = lines[j].Substring(i + 1);
                switch (k)
                {
                    case "kart":
                        if (v.Length > 0) Add(files, "kbart/" + v, Path.Combine(CatForm.KbArtDir, v));
                        break;
                    case "font_ui": case "font_key": case "font_combo": case "font_bubble":
                        if (v.StartsWith(AppFonts.FilePrefix))
                        {
                            string fn = v.Substring(AppFonts.FilePrefix.Length);
                            Add(files, "fonts/" + fn, Path.Combine(AppFonts.Dir, fn));
                        }
                        break;
                    case "png1": case "png2": lines[j] = k + "=" + Pack(files, "characters", v); break;
                    case "meowfile": lines[j] = k + "=" + Pack(files, "sounds", v); break;
                    case "keypack": lines[j] = k + "=" + Pack(files, "packs", v); break;
                }
            }
            // logo trên áo: cả thư mục logos (không có dòng thiết lập riêng)
            try { if (Directory.Exists(MiniCat.LogoDir)) foreach (var f in Directory.GetFiles(MiniCat.LogoDir, "*.png")) Add(files, "logos/" + Path.GetFileName(f), f); }
            catch { }
            string tmp = path + ".tmp";
            if (File.Exists(tmp)) File.Delete(tmp);
            using (var z = ZipFile.Open(tmp, ZipArchiveMode.Create))
            {
                using (var w = new StreamWriter(z.CreateEntry("settings.txt").Open(), new UTF8Encoding(false)))
                    foreach (var l in lines) w.WriteLine(l);
                foreach (var f in files) z.CreateEntryFromFile(f.Value, "files/" + f.Key, CompressionLevel.Optimal);
            }
            if (File.Exists(path)) File.Delete(path);
            File.Move(tmp, path);
        }

        static void Add(Dictionary<string, string> files, string key, string src)
        {
            if (File.Exists(src) && !files.ContainsKey(key)) files[key] = src;
        }

        // Đưa file / thư mục v vào gói dưới folder; trả về giá trị mới cho dòng thiết lập (giữ nguyên nếu không thấy file)
        static string Pack(Dictionary<string, string> files, string folder, string v)
        {
            if (v.Length == 0) return v;
            bool dir = Directory.Exists(v);
            if (!dir && !File.Exists(v)) return v;
            string name = Path.GetFileName(v.TrimEnd('\\', '/'));
            // hai file khác nhau trùng tên: đổi tên cái sau
            string baseName = name;
            for (int n = 2; files.ContainsKey(folder + "/" + name) || HasPrefix(files, folder + "/" + name + "/"); n++)
                name = dir ? baseName + "-" + n : Path.GetFileNameWithoutExtension(baseName) + "-" + n + Path.GetExtension(baseName);
            if (dir)
            {
                string root = Path.GetFullPath(v).TrimEnd('\\') + "\\";
                foreach (var f in Directory.GetFiles(v, "*", SearchOption.AllDirectories))
                    files[folder + "/" + name + "/" + Path.GetFullPath(f).Substring(root.Length).Replace('\\', '/')] = f;
            }
            else files[folder + "/" + name] = v;
            return DataTag + folder + "/" + name;
        }
        static bool HasPrefix(Dictionary<string, string> files, string prefix)
        {
            foreach (var k in files.Keys) if (k.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        // Bung các file đi kèm vào thư mục dữ liệu, trả về các dòng thiết lập (đã đổi "@data/" thành đường dẫn thật).
        // null = không phải gói cài đặt của Mèo Gõ Phím.
        public static string[] Read(string path)
        {
            using (var z = ZipFile.OpenRead(path))
            {
                var st = z.GetEntry("settings.txt");
                if (st == null) return null;
                string[] lines;
                using (var r = new StreamReader(st.Open(), Encoding.UTF8)) lines = r.ReadToEnd().Replace("\r", "").Split('\n');
                string root = Path.GetFullPath(Settings.Dir).TrimEnd('\\');
                foreach (var e in z.Entries)
                {
                    if (!e.FullName.StartsWith("files/", StringComparison.Ordinal) || e.Name.Length == 0) continue;
                    string rel = e.FullName.Substring(6).Replace('/', '\\');
                    if (Array.IndexOf(Folders, rel.Split('\\')[0]) < 0) continue;            // chỉ bung vào các thư mục đã biết
                    string dst = Path.GetFullPath(Path.Combine(root, rel));
                    if (!dst.StartsWith(root + "\\", StringComparison.OrdinalIgnoreCase)) continue;   // chặn tên kiểu "..\"
                    try
                    {
                        if (File.Exists(dst) && new FileInfo(dst).Length == e.Length) continue;   // đã có (vd phông đang dùng, bị khoá)
                        Directory.CreateDirectory(Path.GetDirectoryName(dst));
                        e.ExtractToFile(dst, true);
                    }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
                for (int j = 0; j < lines.Length; j++)
                {
                    int i = lines[j].IndexOf('='); if (i <= 0) continue;
                    string v = lines[j].Substring(i + 1).Trim();
                    if (v.StartsWith(DataTag, StringComparison.Ordinal))
                        lines[j] = lines[j].Substring(0, i + 1) + Path.Combine(root, v.Substring(DataTag.Length).Replace('/', '\\'));
                }
                return lines;
            }
        }
    }
}
