// Thiết lập (settings.txt), nơi lưu dữ liệu, sao lưu, xuất/nhập; lịch sử số phím từng ngày (history.txt).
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

namespace MeoGoPhim
{
    class Settings
    {
        public int X = int.MinValue, Y = int.MinValue;
        public float Scale = 1f;
        public const float MinScale = 0.3f, MaxScale = 3f; // kích thước cửa sổ nhân vật: 30% – 300%
        public bool Labels = true, TopMost = true, Admin;
        // Nhãn tên phím: LabelMode "char" từng chữ, "word" gộp chữ thành từ, "phrase" giữ cả câu (vài từ gần nhất).
        // Nhãn từ: WordCase "upper" / "lower" / "typed" (như khi gõ), WordPos "key" (trên phím vừa gõ) / "mid" / "cat",
        // WordScale cỡ chữ (%), WordCol màu nhãn ("" = trắng như phím).
        public string LabelMode = "word", WordCase = "upper", WordPos = "key", WordCol = ""; public int WordScale = 100;
        public static readonly string[] LabelModeIds = { "char", "word", "phrase" }, WordCaseIds = { "upper", "lower", "typed" }, WordPosIds = { "key", "mid", "cat" };
        public bool LabelWords { get { return LabelMode != "char"; } }
        public int Today; public string Date = "";
        public string Lang = ""; // "vi", "en" hoặc trống (theo Windows)
        public string UiTheme = "dark"; // chủ đề giao diện (Cài đặt + menu): "dark", "light", "auto" (theo Windows) hoặc "web" (màu trang web)
        public float LabelSec = 0.8f; // số giây hiện tên phím
        public string LabelStyle = "row"; // tên phím: "row" xếp hàng chạy ngang, "up" bay lên
        public bool Preview3D = true, PreviewSpin = true; // khung xem trước trong Cài đặt: góc nhìn 3D, tự xoay nhẹ
        public string OpenGroups = "";    // các nhóm "Tuỳ chỉnh" đang mở trong Cài đặt (mã nhóm, cách nhau dấu phẩy)

        // Nhân vật: ảnh PNG của người dùng
        public string PetName = "", Png1 = "", Png2 = "";
        public bool PngHands = true; public float PngScale = 1f; public string HandCol = "FFE2D0";
        // Bàn phím: "custom" hoặc mã mẫu; bố cục 60 / 65 / 98 / 108 / mac
        public string KbStyleId = KbStyle.All[0].Id, Layout = "60";
        // Cửa sổ: độ đậm (0,2–1), khoá cho chuột bấm xuyên qua, âm thanh
        public bool AutoLock = true; // app toàn màn hình (game, phim) đang mở → tự cho chuột bấm xuyên qua nhân vật
        public float Opacity = 1f; public bool ClickThrough, Sound = true; public int Volume = 70; // âm lượng 0–100
        public int MeowVol = -1;  // âm lượng tiếng mèo 0–100, riêng với tiếng gõ (-1: bản cũ chưa có, lấy theo Volume)
        // Ghim theo màn hình: tên thiết bị + vị trí tương đối trong vùng làm việc (0–1)
        public string ScreenDev = ""; public float RelX = -1, RelY = -1, UpFrac; // UpFrac: phần cửa sổ thò lên trên mép màn hình (tỉ lệ chiều cao)
        // Mèo nhỏ: mẫu màu hoặc "custom" (lông + sọc), và hiệu ứng: bụi khi chạy, lấp lánh ở phím vừa bấm
        public string CatCol = "trang", CFur = "FFFFFF", CStripe = "A8A8AE";
        public bool FxDust = true, FxSpark = true;
        public string AccHead = "", AccNeck = "", AccFace = "", AccBody = ""; // phụ kiện của mèo (AccBody: trang phục)
        public string AccHeadCol = "", AccNeckCol = "", AccFaceCol = "", AccBodyCol = "", AccFx = "";
        public string AccBodyNum = "";   // số trên áo bóng đá ("" = số mặc định của áo)
        // Tô màu phủ lên skin (SkinPaint) + chi tiết mèo: kiểu mắt, dáng, kiểu tai (0 = theo giống)
        public string Paint = "";
        // Mục yêu thích trong các bảng chọn: "bảng/mục|bảng/mục|…" (bảng: mã của bảng chọn, mục: mã lựa chọn)
        public string Favs = "";
        static string FavId(string list, string key) { return (list + "/" + key).Replace("|", "").Replace("\n", "").Replace("\r", ""); }
        public bool IsFav(string list, string key) { return Favs.Length > 0 && ("|" + Favs + "|").Contains("|" + FavId(list, key) + "|"); }
        public void ToggleFav(string list, string key)
        {
            string id = FavId(list, key);
            var l = new List<string>(Favs.Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries));
            if (!l.Remove(id)) l.Add(id);
            Favs = string.Join("|", l.ToArray());
            Save();
        }
        // Ảnh phủ bàn phím: tên file trong thư mục kbart, phóng to %, dời (phần nghìn bề rộng / cao), độ đậm %, phủ cả thân
        public string KArt = "";
        public int KArtZoom = 100, KArtX, KArtY, KArtAlpha = 100;
        public bool KArtBody;
        public int CEyeStyle, CShape, CEars; // màu riêng (hex, "" = màu gốc) + hiệu ứng phụ kiện
        // Màu tùy chỉnh của bàn phím + chuột
        public string KBody = "2B2D42", KCap = "EDF2F4", KAccent = "EF233C", KPress = "FFD166", KMouse = "EDF2F4";
        public int KGlow, KTexture, KMouseShape; public bool KFade;
        // Hiệu ứng khi gõ: kiểu (sao, tim, bong, phao, tuyet, nhac), màu ("" = nhiều màu), số lượng / cỡ (0–2)
        public string TypeFx = "sao", TypeFxCol = ""; public int TypeFxAmt = 1, TypeFxSize = 1;
        // Hiệu ứng đèn bàn phím ("" không, luu, gon, nay, song, tho, mua) + góc nghiêng (độ, âm = xoay trái)
        public string KbFx = "", KbFxCol = ""; public int KbTilt = 0; // KbFxCol: "" theo bàn phím, "rainbow", hoặc mã màu
        // Chuột riêng (đè lên mẫu bàn phím): kiểu (-1 = theo mẫu), màu ("" = theo mẫu), đèn (0 không, 1 RGB, 2 màu đèn phím), có dây
        public int MShape = -1, MLight = 0; public string MCol = ""; public bool MWire = true;
        // Tiếng gõ phím (KeySound.Ids, "" = tắt), gói âm thanh của bạn, combo gõ liên tục (cài mới: có sẵn F65)
        public string KeySnd = KeySound.DefaultId, KeyPack = ""; public bool Combo = true, ComboSnd = true; public string ComboPos = "kb"; public bool Welcomed;
        public bool UpdCheck = true; // tự kiểm tra bản mới trên GitHub
        public int Goal = 0; public string GoalDone = "";   // mục tiêu số phím/ngày (0 = tắt), ngày đã ăn mừng
        public int Fps = 60;                                // khung hình/giây: 30, 60, 90…240; 0 = theo màn hình
        public bool ShowMeter;                              // hiện số khung / CPU ở góc mèo
        // Chỗ đặt đồng hồ fps / CPU: tl góc trên trái, kb trên bàn phím, custom tự kéo (MeterX/Y: phần nghìn bề rộng / cao cửa sổ mèo)
        public string MeterPos = "tl"; public int MeterX = 15, MeterY = 15;
        public static readonly string[] MeterPosIds = { "tl", "kb", "custom" };
        public string HideKey = "cam";                      // phím tắt ẩn/hiện mèo (CatForm.HideKeyIds, "off" = tắt)
        public bool BatterySaver = true, Seasonal = true;   // tiết kiệm pin, đồ theo dịp lễ
        public string SeasonGreet = "";                     // ngày đã chúc mừng dịp lễ
        public bool MouseRight = true, MouseOn = true;             // MouseOn: hiện con chuột cạnh bàn phím                              // chuột nằm bên phải bàn phím
        public string MouseStyle = "paw";                   // mèo làm gì khi bạn dùng chuột: paw / tail / off
        // v2.5: tiếng meo, nhắc nghỉ mắt, tốc độ gõ, chế độ họp
        public bool Meow = true, BreakOn = true, WpmOn = true, MeetOn = true; public int BreakMin = 50;
        public string MeetSkip = "";   // app họp KHÔNG tính (tên hiển thị, cách nhau dấu phẩy), Cài đặt › Âm thanh › Khi đang họp
        // Tốc độ gõ: WpmPos vị trí (kbr phải trên bàn phím, kbl trái, mid giữa, cat trên đầu mèo, tr góc cửa sổ),
        // WpmFmt kiểu chữ (wpm "72 WPM", vi "72 từ/phút", num "72", best "72 WPM · kỷ lục 95"), WpmCol "" = tự đổi theo tốc độ,
        // WpmAlways: hiện cả khi không gõ (không thì chỉ hiện lúc đang gõ).
        public string WpmPos = "kbr", WpmFmt = "wpm", WpmCol = ""; public int WpmScale = 100; public bool WpmAlways;
        public static readonly string[] WpmPosIds = { "kbr", "kbl", "mid", "cat", "tr" }, WpmFmtIds = { "wpm", "vi", "num", "best" };
        // v3.3: các nút trong menu chuột phải theo đúng thứ tự (CatForm.MenuOptIds, cách nhau dấu phẩy)
        public string MenuOrder = "size,vol,reload";
        // v3.3: tiếng mèo (KeySound.MeowIds) và file tiếng mèo của bạn
        public string MeowSnd = KeySound.DefaultMeow, MeowFile = "";
        // Phông chữ (AppFonts): cả app, tên phím, chữ combo + lời khen + WPM, bong bóng chữ. "" = mặc định / theo phông app
        public string FontUi = "", FontKey = "", FontCombo = "", FontBubble = "";
        // Bộ đếm cho thành tựu (chỉ cộng dồn)
        public int TreatsUsed, Fed, Pets, Lifts, Relaxes, Swats, BestCombo, GoalHits, Breaks, WpmBest;
        // Ngày dùng app (DayStreak): tổng số ngày (cộng dồn), chuỗi hiện tại, chuỗi cao nhất, số lần bảo vệ chuỗi còn lại, ngày dùng gần nhất
        public int DaysUsed, Streak, BestStreak, Freezes = DayStreak.MaxFreeze; public string LastDay = "";
        // Tuỳ chỉnh chữ: định dạng combo ({n} = số phím), lời khen từng mốc (cách nhau bằng |, để trống = mặc định), màu, cỡ; lời nhắc nghỉ
        public string ComboFmt = "", ComboMsgs = "", ComboCol = "", BreakMsg = "";
        public int ComboScale = 100; public bool ComboMsgOn = true;
        public string LeftClick = "pet";                   // bấm chuột trái vào mèo: pet, settings, feed, yarn, sound, stats, none
        public bool ShowHelp = false;                      // Cài đặt: hiện đủ dòng giải thích (mặc định gọn, giải thích nằm trong ⓘ)
        public string Ach = "", WpmHist = "";              // thành tựu đã mở (id,id,…); tốc độ tốt nhất từng ngày (yyyy-MM-dd:wpm;…)
        public string SeenVer = "";  // phiên bản đã xem "Có gì mới" (để sau khi cập nhật hiện ghi chú một lần)
        public bool Notify = true; public string NotifyOff = "";  // thông báo dưới khay: bật/tắt tất cả, các loại đã tắt ("goal,break")
        public bool ExprOn = true; public string Faces = "";  // biểu cảm theo sự kiện: bật/tắt, mặt riêng ("save:12;copy:-1;…", -1 = không đổi mặt)
        public bool Frozen;                                // đang nhập cài đặt từ file: không ghi đè file nữa

        static string Hex(string v, string def)
        {
            v = v.TrimStart('#');
            if (v.Length != 6) return def;
            foreach (char ch in v) if (!Uri.IsHexDigit(ch)) return def;
            return v.ToUpperInvariant();
        }
        static int Int(string v, int lo, int hi, int def) { int x; return int.TryParse(v, out x) && x >= lo && x <= hi ? x : def; }

        // Dữ liệu (thiết lập + thống kê) nằm cạnh file exe, trong thư mục "MeoGoPhim-data".
        // Thư mục exe không ghi được (vd Program Files) thì dùng %APPDATA%\MeoGoPhim như bản cũ.
        public const string DataFolder = "MeoGoPhim-data";
        internal static string OldDir { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MeoGoPhim"); } }
        static string dir;
        internal static string Dir { get { if (dir == null) dir = PickDir(); return dir; } }
        internal static string FilePath { get { return Path.Combine(Dir, "settings.txt"); } }
        public static bool Portable { get { return !string.Equals(Dir, OldDir, StringComparison.OrdinalIgnoreCase); } }

        static string PickDir()
        {
            try
            {
                string d = Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), DataFolder);
                Directory.CreateDirectory(d);
                string probe = Path.Combine(d, ".probe");
                File.WriteAllText(probe, "1"); File.Delete(probe);
                // lần đầu chạy bản mới: chép dữ liệu cũ từ %APPDATA% sang (giữ nguyên bản cũ làm dự phòng)
                if (!File.Exists(Path.Combine(d, "settings.txt")) && File.Exists(Path.Combine(OldDir, "settings.txt"))) CopyTree(OldDir, d);
                return d;
            }
            catch { return OldDir; }
        }

        public static void CopyTree(string from, string to)
        {
            try
            {
                Directory.CreateDirectory(to);
                foreach (var f in Directory.GetFiles(from))
                {
                    string t = Path.Combine(to, Path.GetFileName(f));
                    if (!File.Exists(t)) File.Copy(f, t);
                }
                foreach (var sub in Directory.GetDirectories(from))
                    if (!string.Equals(Path.GetFileName(sub), "sounds", StringComparison.OrdinalIgnoreCase))
                        CopyTree(sub, Path.Combine(to, Path.GetFileName(sub)));
            }
            catch { }
        }

        // Bản sao dự phòng trong %APPDATA% (khi giải nén đè hay gỡ app mất thư mục cạnh exe, lần sau vẫn lấy lại được)
        static DateTime lastBackup = DateTime.MinValue;
        public static void Backup(bool force = false)
        {
            if (!Portable || (!force && (DateTime.Now - lastBackup).TotalMinutes < 10)) return;
            lastBackup = DateTime.Now;
            try
            {
                Directory.CreateDirectory(OldDir);
                foreach (var n in new[] { "settings.txt", "history.txt" })
                {
                    string a = Path.Combine(Dir, n);
                    if (File.Exists(a)) File.Copy(a, Path.Combine(OldDir, n), true);
                }
            }
            catch { }
        }

        // Thứ không mang theo khi nhập cài đặt từ file: số liệu, thành tựu, vị trí trên màn hình của máy này
        static readonly string[] PersonalKeys = { "x", "y", "today", "date", "admin", "screen", "relx", "rely", "welcomed", "goaldone", "seasongreet", "seenver",
            "treatsused", "fed", "pets", "lifts", "relaxes", "swats", "bestcombo", "goalhits", "breaks", "wpmbest", "ach", "wpmhist",
            "daysused", "streak", "beststreak", "freezes", "lastday" };

        // Xuất: chép file thiết lập (đã lưu mới nhất) ra chỗ người dùng chọn.
        // Đuôi .zip: gói kèm các file thiết lập trỏ tới (ảnh bàn phím, phông nạp thêm, ảnh nhân vật, tiếng mèo, gói tiếng gõ),
        // xem SettingsPack. Đuôi khác: chỉ file chữ như bản cũ.
        public void Export(string path)
        {
            Save();
            var lines = ExportLines();
            if (SettingsPack.IsZipName(path)) { SettingsPack.Write(path, lines); return; }
            File.WriteAllLines(path, lines.ToArray(), new UTF8Encoding(false));
        }
        internal List<string> ExportLines()
        {
            var lines = new List<string> { "# Mèo Gõ Phím · settings v" + System.Reflection.Assembly.GetExecutingAssembly().GetName().Version.ToString(3) };
            foreach (var line in File.ReadAllLines(FilePath))
            {
                int i = line.IndexOf('='); if (i <= 0) continue;
                if (Array.IndexOf(PersonalKeys, line.Substring(0, i)) < 0) lines.Add(line);
            }
            return lines;
        }

        // Nhập: trộn các mục trong file vào thiết lập hiện tại (giữ số liệu, thành tựu, vị trí). Trả về số mục đã nhập, -1 nếu file không hợp lệ.
        // Nhận cả gói .zip (bung các file đi kèm vào thư mục dữ liệu) lẫn file chữ .txt của bản cũ.
        public int Import(string path)
        {
            string[] incoming = SettingsPack.IsZip(path) ? SettingsPack.Read(path) : File.ReadAllLines(path);
            MiniCat.ResetLogos();   // gói có thể mang logo áo mới
            if (incoming == null) return -1;
            var known = new HashSet<string>();
            Save();
            var cur = new List<string>(File.ReadAllLines(FilePath));
            foreach (var line in cur) { int i = line.IndexOf('='); if (i > 0) known.Add(line.Substring(0, i)); }
            var pick = new Dictionary<string, string>();
            foreach (var line in incoming)
            {
                int i = line.IndexOf('='); if (i <= 0 || line.StartsWith("#")) continue;
                string k = line.Substring(0, i).Trim();
                if (known.Contains(k) && Array.IndexOf(PersonalKeys, k) < 0) pick[k] = line.Substring(i + 1).Trim();
            }
            if (pick.Count < 3) return -1;
            for (int j = 0; j < cur.Count; j++)
            {
                int i = cur[j].IndexOf('='); if (i <= 0) continue;
                string v; if (pick.TryGetValue(cur[j].Substring(0, i), out v)) cur[j] = cur[j].Substring(0, i + 1) + v;
            }
            Frozen = true; // từ giờ tới lúc mở lại, không lưu đè thiết lập vừa nhập
            File.WriteAllLines(FilePath, cur.ToArray());
            return pick.Count;
        }

        public static Settings Load()
        {
            var s = new Settings();
            try
            {
                if (!File.Exists(FilePath)) return s;   // chưa có file: lần đầu chạy → hiện màn hình chào mừng
                s.Welcomed = true;                      // bản cũ đã dùng rồi thì không hiện nữa
                var inv = System.Globalization.CultureInfo.InvariantCulture;
                foreach (var line in File.ReadAllLines(FilePath))
                {
                    int i = line.IndexOf('='); if (i <= 0) continue;
                    string k = line.Substring(0, i).Trim(), v = line.Substring(i + 1).Trim();
                    switch (k)
                    {
                        case "x": int.TryParse(v, out s.X); break;
                        case "y": int.TryParse(v, out s.Y); break;
                        case "scale": float.TryParse(v, System.Globalization.NumberStyles.Float, inv, out s.Scale); break;
                        case "labels": s.Labels = v == "1"; break;
                        case "labelwords": if (v == "0") s.LabelMode = "char"; break; // bản cũ: chỉ có bật / tắt
                        case "labelmode": s.LabelMode = Array.IndexOf(LabelModeIds, v) >= 0 ? v : "word"; break;
                        case "wordcase": s.WordCase = Array.IndexOf(WordCaseIds, v) >= 0 ? v : "upper"; break;
                        case "wordpos": s.WordPos = Array.IndexOf(WordPosIds, v) >= 0 ? v : "key"; break;
                        case "wordscale": s.WordScale = Int(v, 60, 200, 100); break;
                        case "wordcol": s.WordCol = Hex(v, ""); break;
                        case "topmost": s.TopMost = v == "1"; break;
                        case "today": int.TryParse(v, out s.Today); break;
                        case "date": s.Date = v; break;
                        case "admin": s.Admin = v == "1"; break;
                        case "lang": s.Lang = v; break;
                        case "labelsec": float.TryParse(v, System.Globalization.NumberStyles.Float, inv, out s.LabelSec); break;
                        case "labelstyle": s.LabelStyle = v == "up" ? "up" : "row"; break;
                        case "opengroups": s.OpenGroups = v; break;
                        case "preview3d": s.Preview3D = v == "1"; break;
                        case "previewspin": s.PreviewSpin = v == "1"; break;
                        case "petname": s.PetName = v.Length > 24 ? v.Substring(0, 24) : v; break;
                        case "png1": s.Png1 = v; break;
                        case "png2": s.Png2 = v; break;
                        case "pnghands": s.PngHands = v == "1"; break;
                        case "pngscale": float.TryParse(v, System.Globalization.NumberStyles.Float, inv, out s.PngScale); break;
                        case "handcol": s.HandCol = Hex(v, s.HandCol); break;
                        case "kbstyle": s.KbStyleId = v; break;
                        case "layout": s.Layout = KeyLayout.Valid(v) ? v : "60"; break;
                        case "opacity": float.TryParse(v, System.Globalization.NumberStyles.Float, inv, out s.Opacity); break;
                        case "clickthrough": s.ClickThrough = v == "1"; break;
                        case "autolock": s.AutoLock = v == "1"; break;
                        case "sound": s.Sound = v == "1"; break;
                        case "volume": s.Volume = Int(v, 0, 100, 70); break;
                        case "meowvol": s.MeowVol = Int(v, 0, 100, -1); break;
                        case "uilight": s.UiTheme = v == "1" ? "light" : "dark"; break; // bản cũ chỉ có bật/tắt sáng
                        case "theme": if (v == "dark" || v == "light" || v == "auto" || v == "web") s.UiTheme = v; break;
                        case "screen": s.ScreenDev = v; break;
                        case "relx": float.TryParse(v, System.Globalization.NumberStyles.Float, inv, out s.RelX); break;
                        case "rely": float.TryParse(v, System.Globalization.NumberStyles.Float, inv, out s.RelY); break;
                        case "upfrac": float.TryParse(v, System.Globalization.NumberStyles.Float, inv, out s.UpFrac); s.UpFrac = Math.Max(0, Math.Min(0.6f, s.UpFrac)); break;
                        case "catcol": s.CatCol = v; break;
                        case "acc_head": s.AccHead = v; break;
                        case "acc_neck": s.AccNeck = v; break;
                        case "acc_face": s.AccFace = v; break;
                        case "acc_body": s.AccBody = v; break;
                        case "acc_bodycol": s.AccBodyCol = v; break;
                        case "acc_bodynum": s.AccBodyNum = v.Length <= 2 ? v : v.Substring(0, 2); break;
                        case "acc_headcol": s.AccHeadCol = v; break;
                        case "acc_neckcol": s.AccNeckCol = v; break;
                        case "acc_facecol": s.AccFaceCol = v; break;
                        case "acc_fx": s.AccFx = v; break;
                        case "favs": s.Favs = v; break;
                        case "paint": s.Paint = SkinPaint.Format(SkinPaint.Parse(v)); break;
                        case "kart": s.KArt = Path.GetFileName(v); break;
                        case "kart_zoom": s.KArtZoom = Int(v, 50, 400, 100); break;
                        case "kart_x": s.KArtX = Int(v, -1000, 1000, 0); break;
                        case "kart_y": s.KArtY = Int(v, -1000, 1000, 0); break;
                        case "kart_alpha": s.KArtAlpha = Int(v, 10, 100, 100); break;
                        case "kart_body": s.KArtBody = v == "1"; break;
                        case "c_eyestyle": s.CEyeStyle = Int(v, 0, 4, 0); break;
                        case "c_shape": s.CShape = Int(v, 0, 4, 0); break;
                        case "c_ears": s.CEars = Int(v, 0, 5, 0); break;
                        case "mc_fur": s.CFur = Hex(v, s.CFur); break;
                        case "mc_stripe": s.CStripe = Hex(v, s.CStripe); break;
                        case "fx_dust": s.FxDust = v == "1"; break;
                        case "fx_spark": s.FxSpark = v == "1"; break;
                        case "k_body": s.KBody = Hex(v, s.KBody); break;
                        case "k_cap": s.KCap = Hex(v, s.KCap); break;
                        case "k_accent": s.KAccent = Hex(v, s.KAccent); break;
                        case "k_press": s.KPress = Hex(v, s.KPress); break;
                        case "k_mouse": s.KMouse = Hex(v, s.KMouse); break;
                        case "k_glow": s.KGlow = Int(v, 0, 2, 0); break;
                        case "k_texture": s.KTexture = Int(v, 0, 5, 0); break;
                        case "k_fade": s.KFade = v == "1"; break;
                        case "expron": s.ExprOn = v != "0"; break;
                        case "notify": s.Notify = v != "0"; break;
                        case "seenver": s.SeenVer = v; break;
                        case "notifyoff": s.NotifyOff = v; break;
                        case "faces": s.Faces = v; break;
                        case "k_mouseshape": s.KMouseShape = Int(v, 0, Desk.MouseShapeCount - 1, 0); break;
                        case "fx_type": s.TypeFx = v; break;
                        case "fx_typecol": s.TypeFxCol = v.Length == 0 ? "" : Hex(v, ""); break;
                        case "fx_typeamt": s.TypeFxAmt = Int(v, 0, 2, 1); break;
                        case "fx_typesize": s.TypeFxSize = Int(v, 0, 2, 1); break;
                        case "kb_fx": s.KbFx = v; break;
                        case "kb_fxcol": s.KbFxCol = v == "rainbow" ? v : (v.Length == 0 ? "" : Hex(v, "")); break;
                        case "kb_tilt": s.KbTilt = Int(v, -30, 30, 0); break;
                        case "m_shape": s.MShape = Int(v, -1, Desk.MouseShapeCount - 1, -1); break;
                        case "m_light": s.MLight = Int(v, 0, 2, 0); break;
                        case "m_col": s.MCol = v.Length == 0 ? "" : Hex(v, ""); break;
                        case "m_wire": s.MWire = v != "0"; break;
                        case "keysnd": s.KeySnd = KeySound.Valid(v) ? v : KeySound.DefaultId; break;   // kiểu tiếng tự tổng hợp cũ → gói có sẵn
                        case "keypack": s.KeyPack = v; break;
                        case "combo": s.Combo = v != "0"; break;
                        case "combosnd": s.ComboSnd = v != "0"; break;
                        case "welcomed": s.Welcomed = v == "1"; break;
                        case "updcheck": s.UpdCheck = v != "0"; break;
                        case "goal": s.Goal = Int(v, 0, 1000000, 0); break;
                        case "goaldone": s.GoalDone = v; break;
                        case "battery": s.BatterySaver = v != "0"; break;
                        case "fps": { int n; if (int.TryParse(v, out n)) s.Fps = n; } break;
                        case "meter": s.ShowMeter = v == "1"; break;
                        case "hidekey": s.HideKey = Array.IndexOf(CatForm.HideKeyIds, v) >= 0 ? v : "cam"; break;
                        case "meterpos": s.MeterPos = Array.IndexOf(MeterPosIds, v) >= 0 ? v : "tl"; break;
                        case "meterx": s.MeterX = Int(v, 0, 1000, 15); break;
                        case "metery": s.MeterY = Int(v, 0, 1000, 15); break;
                        case "seasonal": s.Seasonal = v != "0"; break;
                        case "seasongreet": s.SeasonGreet = v; break;
                        case "mouseon": s.MouseOn = v != "0"; break;
                        case "mouseright": s.MouseRight = v == "1"; break;
                        case "mousestyle": s.MouseStyle = Array.IndexOf(CatForm.MouseStyleIds, v) >= 0 ? v : "paw"; break;
                        case "combo_pos": s.ComboPos = Array.IndexOf(CatForm.ComboPosIds, v) >= 0 ? v : "kb"; break;
                        case "meow": s.Meow = v != "0"; break;
                        case "breakon": s.BreakOn = v != "0"; break;
                        case "breakmin": s.BreakMin = Int(v, 10, 180, 50); break;
                        case "wpmon": s.WpmOn = v != "0"; break;
                        case "wpmpos": s.WpmPos = Array.IndexOf(WpmPosIds, v) >= 0 ? v : "kbr"; break;
                        case "wpmfmt": s.WpmFmt = Array.IndexOf(WpmFmtIds, v) >= 0 ? v : "wpm"; break;
                        case "wpmcol": s.WpmCol = Hex(v, ""); break;
                        case "wpmscale": s.WpmScale = Int(v, 60, 200, 100); break;
                        case "wpmalways": s.WpmAlways = v == "1"; break;
                        case "meeton": s.MeetOn = v != "0"; break;
                        case "meetskip": s.MeetSkip = v; break;
                        case "menuorder": s.MenuOrder = v; break;
                        case "meowsnd": s.MeowSnd = Array.IndexOf(KeySound.MeowIds, v) >= 0 ? v : KeySound.DefaultMeow; break;
                        case "font_ui": s.FontUi = v; break;
                        case "font_key": s.FontKey = v; break;
                        case "font_combo": s.FontCombo = v; break;
                        case "font_bubble": s.FontBubble = v; break;
                        case "meowfile": s.MeowFile = v; break;
                        case "treatsused": s.TreatsUsed = Int(v, 0, int.MaxValue, 0); break;
                        case "fed": s.Fed = Int(v, 0, int.MaxValue, 0); break;
                        case "pets": s.Pets = Int(v, 0, int.MaxValue, 0); break;
                        case "lifts": s.Lifts = Int(v, 0, int.MaxValue, 0); break;
                        case "relaxes": s.Relaxes = Int(v, 0, int.MaxValue, 0); break;
                        case "swats": s.Swats = Int(v, 0, int.MaxValue, 0); break;
                        case "bestcombo": s.BestCombo = Int(v, 0, int.MaxValue, 0); break;
                        case "goalhits": s.GoalHits = Int(v, 0, int.MaxValue, 0); break;
                        case "breaks": s.Breaks = Int(v, 0, int.MaxValue, 0); break;
                        case "wpmbest": s.WpmBest = Int(v, 0, 400, 0); break;
                        case "daysused": s.DaysUsed = Int(v, 0, 1000000, 0); break;
                        case "streak": s.Streak = Int(v, 0, 1000000, 0); break;
                        case "beststreak": s.BestStreak = Int(v, 0, 1000000, 0); break;
                        case "freezes": s.Freezes = Int(v, 0, DayStreak.MaxFreeze, DayStreak.MaxFreeze); break;
                        case "lastday": s.LastDay = v; break;
                        case "ach": s.Ach = v; break;
                        case "wpmhist": s.WpmHist = v; break;
                        case "combofmt": s.ComboFmt = v; break;
                        case "combomsgs": s.ComboMsgs = v; break;
                        case "combocol": s.ComboCol = v.Length == 6 ? v : ""; break;
                        case "breakmsg": s.BreakMsg = v; break;
                        case "comboscale": { int n; if (int.TryParse(v, out n)) s.ComboScale = Math.Max(60, Math.Min(200, n)); } break;
                        case "combomsgon": s.ComboMsgOn = v != "0"; break;
                        case "leftclick": s.LeftClick = v; break;
                        case "showhelp": s.ShowHelp = v == "1"; break;
                    }
                }
                if (!(s.Scale >= MinScale && s.Scale <= MaxScale)) s.Scale = 1f;
                if (!(s.PngScale >= 0.5f && s.PngScale <= 1.5f)) s.PngScale = 1f;
                if (!(s.LabelSec >= 0.3f && s.LabelSec <= 10f)) s.LabelSec = 0.8f;
                if (s.MeowVol < 0) s.MeowVol = s.Volume; // nâng cấp từ bản cũ: tiếng mèo to như trước
                if (!(s.Opacity >= 0.2f && s.Opacity <= 1f)) s.Opacity = 1f;
            }
            catch { }
            return s;
        }

        public void Save()
        {
            if (Frozen) return;
            try
            {
                Directory.CreateDirectory(Dir);
                var inv = System.Globalization.CultureInfo.InvariantCulture;
                File.WriteAllLines(FilePath, new[] {
                    "x=" + X, "y=" + Y, "scale=" + Scale.ToString(inv),
                    "labels=" + (Labels ? "1" : "0"), "labelmode=" + LabelMode, "wordcase=" + WordCase, "wordpos=" + WordPos, "wordscale=" + WordScale, "wordcol=" + WordCol, "topmost=" + (TopMost ? "1" : "0"),
                    "today=" + Today, "date=" + Date, "admin=" + (Admin ? "1" : "0"), "lang=" + Lang,
                    "labelsec=" + LabelSec.ToString(inv), "labelstyle=" + LabelStyle, "opengroups=" + OpenGroups, "preview3d=" + (Preview3D ? "1" : "0"), "previewspin=" + (PreviewSpin ? "1" : "0"),
                    "petname=" + PetName.Replace("\r", "").Replace("\n", " "), "png1=" + Png1, "png2=" + Png2,
                    "pnghands=" + (PngHands ? "1" : "0"), "pngscale=" + PngScale.ToString(inv), "handcol=" + HandCol, "kbstyle=" + KbStyleId,
                    "layout=" + Layout, "opacity=" + Opacity.ToString(inv), "clickthrough=" + (ClickThrough ? "1" : "0"), "autolock=" + (AutoLock ? "1" : "0"),"sound=" + (Sound ? "1" : "0"), "volume=" + Volume, "meowvol=" + MeowVol, "theme=" + UiTheme,
                    "screen=" + ScreenDev, "relx=" + RelX.ToString(inv), "rely=" + RelY.ToString(inv), "upfrac=" + UpFrac.ToString(inv),
                    "catcol=" + CatCol, "mc_fur=" + CFur, "mc_stripe=" + CStripe, "fx_dust=" + (FxDust ? "1" : "0"), "fx_spark=" + (FxSpark ? "1" : "0"), "acc_head=" + AccHead, "acc_neck=" + AccNeck, "acc_face=" + AccFace, "acc_body=" + AccBody, "acc_bodycol=" + AccBodyCol, "acc_bodynum=" + AccBodyNum, "acc_headcol=" + AccHeadCol, "acc_neckcol=" + AccNeckCol, "acc_facecol=" + AccFaceCol, "acc_fx=" + AccFx, "paint=" + Paint, "favs=" + Favs, "kart=" + KArt, "kart_zoom=" + KArtZoom, "kart_x=" + KArtX, "kart_y=" + KArtY, "kart_alpha=" + KArtAlpha, "kart_body=" + (KArtBody ? "1" : "0"), "c_eyestyle=" + CEyeStyle, "c_shape=" + CShape, "c_ears=" + CEars,
                    "k_body=" + KBody, "k_cap=" + KCap, "k_accent=" + KAccent, "k_press=" + KPress, "k_mouse=" + KMouse,
                    "k_glow=" + KGlow, "k_texture=" + KTexture, "k_mouseshape=" + KMouseShape,
                    "fx_type=" + TypeFx, "fx_typecol=" + TypeFxCol, "fx_typeamt=" + TypeFxAmt, "fx_typesize=" + TypeFxSize,
                    "kb_fx=" + KbFx, "kb_fxcol=" + KbFxCol, "kb_tilt=" + KbTilt, "m_shape=" + MShape, "m_light=" + MLight, "m_col=" + MCol, "m_wire=" + (MWire ? "1" : "0"),
                    "keysnd=" + KeySnd, "keypack=" + KeyPack, "combo=" + (Combo ? "1" : "0"), "combosnd=" + (ComboSnd ? "1" : "0"), "combo_pos=" + ComboPos, "welcomed=" + (Welcomed ? "1" : "0"), "updcheck=" + (UpdCheck ? "1" : "0"),
                    "goal=" + Goal, "goaldone=" + GoalDone, "battery=" + (BatterySaver ? "1" : "0"), "fps=" + Fps, "meter=" + (ShowMeter ? "1" : "0"), "meterpos=" + MeterPos, "hidekey=" + HideKey,"meterx=" + MeterX, "metery=" + MeterY, "seasonal=" + (Seasonal ? "1" : "0"), "seasongreet=" + SeasonGreet, "mousestyle=" + MouseStyle,
                    "meow=" + (Meow ? "1" : "0"), "breakon=" + (BreakOn ? "1" : "0"), "breakmin=" + BreakMin, "wpmon=" + (WpmOn ? "1" : "0"), "mouseright=" + (MouseRight ? "1" : "0"), "mouseon=" + (MouseOn ? "1" : "0"), "wpmpos=" + WpmPos, "wpmfmt=" + WpmFmt, "wpmcol=" + WpmCol, "wpmscale=" + WpmScale, "wpmalways=" + (WpmAlways ? "1" : "0"), "meeton=" + (MeetOn ? "1" : "0"), "meetskip=" + MeetSkip,
                    "treatsused=" + TreatsUsed, "fed=" + Fed, "pets=" + Pets, "lifts=" + Lifts, "relaxes=" + Relaxes, "swats=" + Swats,
                    "bestcombo=" + BestCombo, "goalhits=" + GoalHits, "breaks=" + Breaks, "wpmbest=" + WpmBest, "ach=" + Ach, "wpmhist=" + WpmHist,
                    "daysused=" + DaysUsed, "streak=" + Streak, "beststreak=" + BestStreak, "freezes=" + Freezes, "lastday=" + LastDay,
                    "combofmt=" + ComboFmt, "combomsgs=" + ComboMsgs, "combocol=" + ComboCol, "breakmsg=" + BreakMsg, "comboscale=" + ComboScale,
                    "combomsgon=" + (ComboMsgOn ? "1" : "0"), "leftclick=" + LeftClick, "menuorder=" + MenuOrder, "meowsnd=" + MeowSnd, "meowfile=" + MeowFile, "font_ui=" + FontUi, "font_key=" + FontKey, "font_combo=" + FontCombo, "font_bubble=" + FontBubble, "showhelp=" + (ShowHelp ? "1" : "0"),
                    "k_fade=" + (KFade ? "1" : "0"), "expron=" + (ExprOn ? "1" : "0"), "faces=" + Faces,
                    "notify=" + (Notify ? "1" : "0"), "notifyoff=" + NotifyOff, "seenver=" + SeenVer });
            }
            catch { }
        }
    }

    // ================= Lịch sử số phím từng ngày =================
    // MeoGoPhim-data\history.txt (cạnh exe), mỗi dòng "yyyy-MM-dd=số phím". Chỉ lưu con số, không lưu phím nào.
    static class History
    {
        static string FilePath { get { return Path.Combine(Settings.Dir, "history.txt"); } }

        public static Dictionary<string, int> Load()
        {
            var d = new Dictionary<string, int>();
            try
            {
                if (!File.Exists(FilePath)) return d;
                foreach (var line in File.ReadAllLines(FilePath))
                {
                    int i = line.IndexOf('='); if (i <= 0) continue;
                    string k = line.Substring(0, i).Trim();
                    int v; DateTime day;
                    if (int.TryParse(line.Substring(i + 1).Trim(), out v) && v >= 0 &&
                        DateTime.TryParseExact(k, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out day))
                        d[k] = v;
                }
            }
            catch { }
            return d;
        }

        public static void Save(Dictionary<string, int> d)
        {
            try
            {
                Directory.CreateDirectory(Settings.Dir);
                var keys = new List<string>(d.Keys);
                keys.Sort(StringComparer.Ordinal);
                var lines = new List<string>();
                foreach (var k in keys) lines.Add(k + "=" + d[k]);
                File.WriteAllLines(FilePath, lines.ToArray());
            }
            catch { }
        }
    }
}
