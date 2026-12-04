// Xuất cài đặt thành gói .zip kèm file (ảnh trên bàn phím, phông nạp thêm, ảnh nhân vật, tiếng mèo riêng, gói tiếng gõ),
// rồi nhập vào một "máy khác" (thư mục dữ liệu khác): mọi file có mặt và thiết lập trỏ đúng vào chỗ mới.
// Không mở cửa sổ nào. Kèm: file .txt kiểu cũ vẫn nhập được; gói có tên file "..\" không ghi được ra ngoài thư mục dữ liệu.
using System;
using System.Drawing;
using System.IO;
using System.IO.Compression;

static class SettingsBundle
{
    static Type ST;
    static void UseDir(string d) { Directory.CreateDirectory(d); Kit.Set(ST, "dir", d); }
    static object Load() { return ST.GetMethod("Load").Invoke(null, null); }
    static string S(object cfg, string f) { return (string)Kit.Get(cfg, f); }
    static bool Same(string a, string b) { return File.Exists(a) && File.Exists(b) && Convert.ToBase64String(File.ReadAllBytes(a)) == Convert.ToBase64String(File.ReadAllBytes(b)); }

    [STAThread]
    static int Main(string[] args)
    {
        Kit.Init(args);
        ST = Kit.T("Settings");
        string root = Kit.DataDir, A = Path.Combine(root, "A"), B = Path.Combine(root, "B"), C = Path.Combine(root, "C"), ext = Path.Combine(root, "ext");

        // ---- máy A: thiết lập trỏ tới đủ loại file ----
        UseDir(A);
        Directory.CreateDirectory(Path.Combine(A, "kbart")); Directory.CreateDirectory(Path.Combine(A, "fonts"));
        Directory.CreateDirectory(Path.Combine(A, "characters")); Directory.CreateDirectory(Path.Combine(ext, "mypack"));
        string pic = Path.Combine(A, "kbart", "anh ban phim.png");
        using (var bm = new Bitmap(40, 20)) { using (var g = Graphics.FromImage(bm)) g.Clear(Color.Teal); bm.Save(pic); }
        string font = Path.Combine(A, "fonts", "myfont.ttf");
        File.Copy(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "arial.ttf"), font);
        string png = Path.Combine(A, "characters", "main-1.png"); File.Copy(pic, png);
        string meow = Path.Combine(ext, "meo cua toi.wav"); File.WriteAllBytes(meow, new byte[] { 82, 73, 70, 70, 1, 2, 3, 4 });
        string pack = Path.Combine(ext, "mypack");
        File.WriteAllText(Path.Combine(pack, "config.json"), "{\"id\":\"x\"}");
        Directory.CreateDirectory(Path.Combine(pack, "sub")); File.WriteAllBytes(Path.Combine(pack, "sub", "a.wav"), new byte[] { 9, 8, 7 });

        var a = Load();
        Kit.Set(a, "KArt", "anh ban phim.png"); Kit.Set(a, "FontUi", "file:myfont.ttf"); Kit.Set(a, "Png1", png);
        Kit.Set(a, "MeowFile", meow); Kit.Set(a, "KeyPack", pack); Kit.Set(a, "Favs", "t:cat/socola|l:font/x");
        Kit.Set(a, "X", 1234);
        a.GetType().GetMethod("Save").Invoke(a, null);
        string zip = Path.Combine(root, "caidat.zip"), txt = Path.Combine(root, "caidat.txt");
        a.GetType().GetMethod("Export").Invoke(a, new object[] { zip });
        a.GetType().GetMethod("Export").Invoke(a, new object[] { txt });
        Kit.Check(File.Exists(zip), "xuất ra được file .zip");
        using (var z = ZipFile.OpenRead(zip))
        {
            Kit.Check(z.GetEntry("settings.txt") != null, "gói có settings.txt");
            Kit.Check(z.GetEntry("files/kbart/anh ban phim.png") != null, "gói có ảnh trên bàn phím");
            Kit.Check(z.GetEntry("files/fonts/myfont.ttf") != null, "gói có phông nạp thêm");
            Kit.Check(z.GetEntry("files/characters/main-1.png") != null, "gói có ảnh nhân vật");
            Kit.Check(z.GetEntry("files/sounds/meo cua toi.wav") != null, "gói có tiếng mèo riêng");
            Kit.Check(z.GetEntry("files/packs/mypack/config.json") != null && z.GetEntry("files/packs/mypack/sub/a.wav") != null, "gói có cả thư mục gói tiếng gõ");
            string st; using (var r = new StreamReader(z.GetEntry("settings.txt").Open())) st = r.ReadToEnd();
            Kit.Check(!st.Contains(A) && !st.Contains(ext), "settings.txt trong gói không còn đường dẫn của máy cũ");
            Kit.Check(!st.Contains("x=1234"), "không kèm vị trí trên màn hình (số liệu riêng của máy)");
        }
        Kit.Check(File.ReadAllText(txt).Contains("kart=anh ban phim.png"), "xuất .txt kiểu cũ vẫn được");

        // ---- máy B: nhập gói ----
        UseDir(B);
        var b0 = Load(); b0.GetType().GetMethod("Save").Invoke(b0, null);
        int n = (int)b0.GetType().GetMethod("Import").Invoke(b0, new object[] { zip });
        Kit.Check(n > 3, "nhập gói: " + n + " mục");
        var b = Load();
        Kit.Check(S(b, "KArt") == "anh ban phim.png" && Same(pic, Path.Combine(B, "kbart", "anh ban phim.png")), "ảnh trên bàn phím có ở máy mới");
        Kit.Check(S(b, "FontUi") == "file:myfont.ttf" && Same(font, Path.Combine(B, "fonts", "myfont.ttf")), "phông nạp thêm có ở máy mới");
        Kit.Check(S(b, "Png1").StartsWith(B) && Same(png, S(b, "Png1")), "ảnh nhân vật trỏ vào thư mục máy mới (" + S(b, "Png1") + ")");
        Kit.Check(S(b, "MeowFile").StartsWith(B) && Same(meow, S(b, "MeowFile")), "tiếng mèo trỏ vào thư mục máy mới (" + S(b, "MeowFile") + ")");
        Kit.Check(S(b, "KeyPack").StartsWith(B) && File.Exists(Path.Combine(S(b, "KeyPack"), "config.json"))
            && File.Exists(Path.Combine(S(b, "KeyPack"), "sub", "a.wav")), "gói tiếng gõ đủ file ở máy mới (" + S(b, "KeyPack") + ")");
        Kit.Check(S(b, "Favs") == "t:cat/socola|l:font/x", "yêu thích đi theo");
        Kit.Check((int)Kit.Get(b, "X") != 1234, "vị trí trên màn hình của máy mới giữ nguyên");

        // ---- máy C: file .txt của bản cũ vẫn nhập được ----
        UseDir(C);
        var c0 = Load(); c0.GetType().GetMethod("Save").Invoke(c0, null);
        n = (int)c0.GetType().GetMethod("Import").Invoke(c0, new object[] { txt });
        Kit.Check(n > 3 && S(Load(), "KArt") == "anh ban phim.png", "nhập file .txt kiểu cũ: " + n + " mục");

        // ---- gói độc: tên file kiểu "..\" không được ghi ra ngoài thư mục dữ liệu ----
        string bad = Path.Combine(root, "bad.zip");
        using (var z = ZipFile.Open(bad, ZipArchiveMode.Create))
        {
            using (var w = new StreamWriter(z.CreateEntry("settings.txt").Open())) w.Write("lang=vi\nsound=1\nmeow=1\nscale=1\n");
            using (var w = new StreamWriter(z.CreateEntry("files/kbart/../../evil1.txt").Open())) w.Write("x");
            using (var w = new StreamWriter(z.CreateEntry("files/../evil2.txt").Open())) w.Write("x");
            using (var w = new StreamWriter(z.CreateEntry("files/windows/evil3.txt").Open())) w.Write("x");
        }
        n = (int)c0.GetType().GetMethod("Import").Invoke(Load(), new object[] { bad });
        Kit.Check(!File.Exists(Path.Combine(root, "evil1.txt")) && !File.Exists(Path.Combine(C, "evil1.txt"))
            && !File.Exists(Path.Combine(root, "evil2.txt")) && !File.Exists(Path.Combine(C, "evil2.txt"))
            && !Directory.Exists(Path.Combine(C, "windows")), "gói độc không ghi được file ra ngoài các thư mục cho phép");

        try { Directory.Delete(root, true); } catch { }
        return Kit.Done();
    }
}
