// Cửa sổ mèo: trường dữ liệu, khởi tạo, cảm xúc, đếm phím, ngoại hình.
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
    // ================= Cửa sổ mèo =================
    partial class CatForm : Form
    {
        const float W = 300f, H = 320f;
        float KX { get { return layout.KX; } }
        float KY { get { return layout.KY; } }
        float KW { get { return layout.KW; } }
        float KH { get { return layout.KH; } }
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string AppName = "MeoGoPhim";

        readonly Settings cfg = Settings.Load();
        readonly Dictionary<string, int> history = History.Load();
        bool countDirty; double nextSave = 60;
        SettingsForm settingsForm;
        KbStyle kb;
        Bitmap pngIdle, pngType;
        volatile bool passwordFocus;   // ô đang gõ là ô mật khẩu (theo UI Automation)
        float angryT, zoomT, clickM;   // thời gian còn giận, còn hiện % phóng to, sáng nút giữa chuột
        float judgeT; double nextJudge = 12; // thỉnh thoảng nheo mắt nhìn đểu khi bạn ngồi yên
        readonly Queue<double> petTimes = new Queue<double>();
        // Mèo trắng nhỏ (khi chưa chọn ảnh): nằm trên bàn phím, chạy tới phím vừa bấm, đuôi vươn tới con chuột
        float catX = 150, catTargetX = 150, catWalk, tapT, tailK, pawK; // pawK: chân trước vươn tới chuột (0 → 1)

        // Nhấc mèo: bấm giữ lên mèo rồi kéo. holdMode 1: đang xách gáy, đung đưa theo tay; 2: vừa thả, đang rơi xuống bàn phím
        int holdMode;
        bool downOnCat, stayPut;      // stayPut: vừa được đặt xuống chỗ mới, nằm yên ở đó một lúc
        double landedAt;
        // Vuốt chuột qua mèo nhiều lần: mèo thoải mái, lim dim, rừ rừ
        bool overCat;
        readonly Queue<double> strokes = new Queue<double>();
        float relaxT, purrT;
        Point downPt;
        float holdX, holdY;           // chỗ gáy mèo (toạ độ cảnh)
        float holdVX, holdVXs;        // vận tốc tay kéo (thô / đã làm mượt)
        float swingA, swingV;         // góc đung đưa (radian, chiều kim đồng hồ) và vận tốc góc
        float holdTilt;               // mông chúc xuống khi bị xách
        float fallV, landX, landT;
        const float ScruffX = -6, ScruffY = -27; // gáy mèo, toạ độ cục bộ của MiniCat
        int catFacing = -1; bool catWalking;
        CatColors catLook = CatColors.All[0];
        CatAcc catAcc = new CatAcc();
        // Hiệu ứng: bụi khi mèo chạy (Kind 0), tia lấp lánh ở phím vừa bấm (Kind 1)
        class Fx { public float X, Y, Age, Life, VX, VY, Size, Spin; public int Kind; public Color Col; }
        // Combo: số phím gõ liên tục (mỗi phím cách nhau < 1,3 giây)
        int combo; float comboT, comboPop, comboMsgT; double comboStart; string comboMsg = "";
        string typedTail = "";                                     // vài chữ cái cuối (chỉ để nhận ra "haha", "huhu"…; không lưu)
        readonly Queue<double> backLong = new Queue<double>();
        double nextYawn;
        readonly List<Fx> fxs = new List<Fx>();
        float dustT;
        float CatY { get { return KY + 16; } }
        float nameT;           // thời gian còn hiện bong bóng tên
        float dpi = 1f;
        float S { get { return cfg.Scale * dpi; } }

        Bitmap frame;
        readonly FrameTimer timer = new FrameTimer();   // nhịp khung hình, xem CatForm.Fps.cs
        readonly Stopwatch clock = Stopwatch.StartNew();
        readonly Random rng = new Random();
        double t, lastT, lastInput, nextBlink = 2, nextTwitch = 5;
        float blinkT, happyT, excite, clickL, clickR, lookX, lookY, squash, twitchT;
        float mouseDX, mouseDY;   // độ lệch con chuột trên bàn, đi theo con trỏ thật
        float mouseNear;          // 0 → 1: chế độ "thò chân" kéo chuột sát vào ngay dưới chân mèo cho dễ với
        float MDX { get { return mouseDX * (1 - 0.6f * mouseNear) + (Desk.MouseRight ? -5f : 5f) * mouseNear; } } // kéo về phía bàn phím, hai bên như nhau
        float MDY { get { return mouseDY * (1 - 0.6f * mouseNear) - 9f * mouseNear; } }
        double mouseT = -10;      // lần cuối người dùng di / bấm chuột
        int frameNo; Point lastCursor;

        // Biểu cảm tạm thời của mèo trắng (xem CurrentFace) và các bộ đếm để đoán tình huống
        int mood, forceFace = -1; float moodT;
        float hoverT, loveHeartT, shake, lineKeys;
        readonly Queue<double> keyTimes = new Queue<double>(), backTimes = new Queue<double>();
        void SetMood(int face, float sec) { if (face < 0) return; mood = face; moodT = sec; pawMood = false; }

        // ---------- Biểu cảm khi mèo đang khều chuột (kiểu "Thò chân") ----------
        // Chỉ đè lên biểu cảm do chính chuột gây ra; phản ứng với phím, vuốt đầu… vẫn được ưu tiên.
        bool pawMood; double lastPawLeft, lastWheel; int wheelBurst; float pawMove;
        // Tắt con chuột thì mèo không thò chân / vươn đuôi ra chỗ chuột
        string MouseMode { get { return cfg.MouseOn ? cfg.MouseStyle : "off"; } }
        bool PawActive { get { return MouseMode == "paw" && pawK > 0.6f && pngIdle == null && !Sleeping && !passwordFocus; } }
        static readonly int[] PawClickFaces = { MiniCat.FaceHappy, MiniCat.FaceWink, MiniCat.FaceExcited, MiniCat.FaceSmug };
        void PawMood(int face, float sec)
        {
            if (face < 0 || angryT > 0 || happyT > 0 || (moodT > 0 && !pawMood)) return;
            mood = face; moodT = sec; pawMood = true;
        }
        // kind: 0 chuột trái, 1 chuột phải, 2 nút giữa, 3 cuộn
        void PawReact(int kind)
        {
            if (!PawActive) return;
            switch (kind)
            {
                case 0:
                    if (t - lastPawLeft < 0.35) PawMood(Ex("dblclick", MiniCat.FaceLaugh), 1.1f);                    // bấm đúp: cười tít
                    else PawMood(Ex("lclick", PawClickFaces[rng.Next(PawClickFaces.Length)]), 0.6f);              // bấm: vui, nháy mắt, phấn khích, đắc ý
                    lastPawLeft = t;
                    break;
                case 1: PawMood(Ex("rclick", MiniCat.FaceSurprised), 0.75f); break;                              // chuột phải: ngạc nhiên vì có menu bật ra
                case 2: PawMood(Ex("mclick", MiniCat.FaceCool), 0.9f); break;                                    // nút giữa: ngầu
                case 3:
                    wheelBurst = t - lastWheel < 0.25 ? wheelBurst + 1 : 1; lastWheel = t;
                    if (wheelBurst >= 14) { PawMood(Ex("scrollfast", MiniCat.FaceDizzy), 1.4f); wheelBurst = 0; }    // cuộn liên tục: chóng mặt
                    else PawMood(Ex("scroll", MiniCat.FaceCurious), 0.5f);                                       // cuộn: tò mò xem trang chạy
                    break;
            }
        }
        bool CtrlDown { get { return keyCtrl; } } // Ctrl có đang giữ lúc bấm phím đang xử lý không (luồng hook ghi kèm theo phím)
        // Khuya (23h – 5h): mèo buồn ngủ sớm hơn
        static bool Night { get { int h = DateTime.Now.Hour; return h >= 23 || h < 5; } }

        KeyLayout layout;
        List<KeyCap> keys { get { return layout.Keys; } }
        Dictionary<int, KeyCap> keyMap { get { return layout.Map; } }
        readonly Paw left = new Paw(), right = new Paw();
        readonly List<Popup> popups = new List<Popup>();
        readonly List<Heart> hearts = new List<Heart>();
        readonly HashSet<int> held = new HashSet<int>();

        IntPtr kbHook = IntPtr.Zero, msHook = IntPtr.Zero;
        Native.HookProc kbProc, msProc; // giữ tham chiếu để GC không thu hồi

        NotifyIcon tray;
        ContextMenuStrip menu, trayMenu;
        ToolStripMenuItem miSettingsTray;
        ToolStripMenuItem miCombo, miWpm; ToolStripMenuItem miLabels, miTop, miStartup, miShow, miAdmin;
        ToolStripMenuItem miLang, miLangVi, miLangEn, miExit, miReload, miSettings, miStats, miChar, miLock, miSound, miAutoLock, miMore;
        ToolStripMenuItem miUpdate; ToolStripSeparator miUpdateSep;
        ToolStripMenuItem miCount, miLockCat, miHideCat, miExitCat, miMeow, miEditMenu, miSize, miVol;
        readonly bool elevated = Elevation.IsElevated();
        readonly HashSet<int> warnedPids = new HashSet<int>();
        double nextFgCheck, nextFsCheck; int lastFgPid; bool fgBlocked; string fgName = "";
        Font labelFont, zFont, bubbleFont, wpmFont;   // tên phím, zZz, bong bóng chữ, WPM
        FontFamily comboFamily;                       // chữ combo + lời khen (vẽ thành đường viền)

        public static CatForm Instance;
        // Lần đầu gặp lỗi trong phiên: báo nhẹ một lần, chỉ chỗ xem nhật ký
        public static void ReportError()
        {
            var cf = Instance;
            if (cf == null || cf.IsDisposed || ErrorLog.SessionCount != 1) return;
            cf.Balloon(null, 6000, L.T("Mèo gặp một lỗi nhỏ", "The cat hit a small error"),
                L.T("Mèo vẫn chạy bình thường. Lỗi đã được ghi lại trên máy, xem trong Cài đặt › Chung › Nhật ký lỗi.",
                    "The cat keeps running. The error was saved on this PC; see Settings › General › Error log."), ToolTipIcon.Info);
        }

        public CatForm()
        {
            Instance = this;
            L.Set(cfg.Lang);
            Text = L.T("Mèo gõ phím", "Typing Cat");
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            // "Luôn nằm trên cùng" đặt qua CreateParams (WS_EX_TOPMOST), không qua thuộc tính TopMost:
            // TopMost của WinForms kích hoạt cửa sổ lúc hiện, mèo sẽ giành bàn phím của ô bạn đang gõ.
            using (var g = Graphics.FromHwnd(IntPtr.Zero)) dpi = g.DpiX / 96f;

            zFont = AppFonts.Std(13f, FontStyle.Bold, GraphicsUnit.Pixel);
            ApplyFonts();

            RollDay();

            Desk.MouseRight = cfg.MouseRight; Desk.MouseHidden = !cfg.MouseOn;
            layout = new KeyLayout(cfg.Layout);
            LoadPngs();
            ResolveLook();
            ApplySound();
            SetupPaws();
            ApplySize();
            PlaceWindow();
            UI.Dpi = dpi; // thanh trượt trong menu dùng chung cỡ theo DPI
            BuildMenu();

            kbProc = KeyboardHook;
            msProc = MouseHook;
            timer.Tick += OnTick;
            PlayInit();
        }

        // ---------- Đếm phím theo ngày ----------
        // Sang ngày mới thì cất số phím của ngày cũ vào lịch sử rồi đếm lại từ 0
        void RollDay()
        {
            string today = DateTime.Today.ToString("yyyy-MM-dd");
            MarkDay();
            if (cfg.Date == today) return;
            bool had = cfg.Date.Length > 0;
            Record();
            cfg.Date = today; cfg.Today = 0;
            if (had) SaveAll();
        }

        void Record()
        {
            if (cfg.Date.Length == 0 || cfg.Today <= 0) return;
            int old; history.TryGetValue(cfg.Date, out old);
            history[cfg.Date] = Math.Max(old, cfg.Today);
        }

        void SaveAll() { Record(); History.Save(history); cfg.Save(); countDirty = false; Settings.Backup(); }

        // Số phím mỗi ngày (gồm cả hôm nay), khoá "yyyy-MM-dd"
        public Dictionary<string, int> DailyCounts()
        {
            var d = new Dictionary<string, int>(history);
            if (cfg.Date.Length > 0 && cfg.Today > 0)
            {
                int old; d.TryGetValue(cfg.Date, out old);
                d[cfg.Date] = Math.Max(old, cfg.Today);
            }
            return d;
        }

        // ---------- Ngoại hình: ảnh nhân vật, bàn phím ----------
        void ResolveLook() { ResolveLook(true); }

        // Chuột riêng (Cài đặt › Chuột) đè lên chuột của mẫu bàn phím; chép mẫu ra để không sửa mẫu dùng chung
        KbStyle WithMouse(KbStyle k, int shape)
        {
            if (shape < 0 && cfg.MCol == "" && cfg.MLight == 0 && cfg.MWire) return k;
            k = k.Clone();
            if (shape >= 0) k.MouseShape = shape;
            if (cfg.MCol != "") k.MouseCol = Gfx.C(cfg.MCol);
            k.MouseLight = cfg.MLight;
            k.Wireless = !cfg.MWire;
            return k;
        }
        KbStyle StyleOf(string id) { return id == "custom" ? KbStyle.Custom(cfg) : (KbStyle.Find(id) ?? KbStyle.All[0]); }

        // ---------- Xem thử khi rê chuột lên một ô trong Cài đặt ----------
        // Đổi tạm diện mạo (giống mèo, bàn phím, chuột, phụ kiện) cho mèo trên màn hình và khung xem trước; không lưu gì.
        // kind null: trả lại đúng như thiết lập đang dùng.
        public void Peek(string kind, string key)
        {
            ResolveLook(false);
            if (kind != null && key != null)
                switch (kind)
                {
                    case "cat": catLook = key == "custom" ? CatColors.Custom(cfg.CFur, cfg.CStripe) : (CatColors.Find(key) ?? catLook); break;
                    case "kb": kb = WithArt(WithMouse(StyleOf(key), cfg.MShape)); break;
                    case "mouse": { int sh; if (int.TryParse(key, out sh)) kb = WithMouse(StyleOf(cfg.KbStyleId), sh < 0 ? StyleOf(cfg.KbStyleId).MouseShape : sh); } break;
                    case "head": catAcc = catAcc.Copy(); catAcc.Head = key; break;
                    case "neck": catAcc = catAcc.Copy(); catAcc.Neck = key; break;
                    case "face": catAcc = catAcc.Copy(); catAcc.Face = key; break;
                    case "body": catAcc = catAcc.Copy(); catAcc.Body = key; break;
                }
            if (kind == "cat") catLook = SkinPaint.ApplyCat(catLook, paint, cfg.CEyeStyle, cfg.CShape, cfg.CEars, true);
            Render();
        }

        void ResolveLook(bool trayToo)
        {
            kb = WithMouse(StyleOf(cfg.KbStyleId), cfg.MShape);
            Desk.Fx = cfg.KbFx;
            Desk.FxRainbow = cfg.KbFxCol == "rainbow";
            Desk.FxCustom = cfg.KbFxCol.Length == 6 ? Gfx.C(cfg.KbFxCol) : Color.Empty;
            catLook = cfg.CatCol == "custom" ? CatColors.Custom(cfg.CFur, cfg.CStripe) : (CatColors.Find(cfg.CatCol) ?? CatColors.All[0]);
            catAcc = new CatAcc
            {
                Head = cfg.AccHead, Neck = cfg.AccNeck, Face = cfg.AccFace, Body = cfg.AccBody, Fx = cfg.AccFx,
                HeadCol = AccCol(cfg.AccHeadCol), NeckCol = AccCol(cfg.AccNeckCol), FaceCol = AccCol(cfg.AccFaceCol), BodyCol = AccCol(cfg.AccBodyCol), Num = cfg.AccBodyNum,
            };
            seasonDay = DateTime.Today;
            if (cfg.Seasonal) Season.Dress(catAcc, Season.Id(seasonDay));
            // màu tự tô + chi tiết mèo phủ lên skin đang chọn
            paint = SkinPaint.Parse(cfg.Paint);
            catLook = SkinPaint.ApplyCat(catLook, paint, cfg.CEyeStyle, cfg.CShape, cfg.CEars, false);
            kb = SkinPaint.ApplyKb(kb, paint);
            kb = WithArt(kb);
            if (trayToo && tray != null)
            {
                var oldIcon = tray.Icon;
                tray.Icon = MakeTrayIcon();
                if (oldIcon != null) oldIcon.Dispose();
                UpdateTrayText();
            }
        }

        void LoadPngs()
        {
            if (pngIdle != null) pngIdle.Dispose();
            if (pngType != null) pngType.Dispose();
            pngIdle = CharArt.LoadImage(cfg.Png1);
            pngType = CharArt.LoadImage(cfg.Png2);
        }

        void LookChanged()
        {
            ResolveLook();
            cfg.Save();
            squash = 1f;
            NotifySettings();
        }

        public KbStyle CurrentKb { get { return kb; } }
        public bool HasPng { get { return pngIdle != null; } }
        public Bitmap PngThumb(int size) { return pngIdle == null ? null : CharArt.Thumb(pngIdle, size); }

        // Ảnh đại diện (icon khay, cửa sổ Cài đặt): ảnh nhân vật, chưa có ảnh thì là dấu chân mèo
        public Bitmap AppImage(int size)
        {
            return pngIdle != null ? CharArt.Thumb(pngIdle, size) : MiniCat.Icon(catLook, size, catAcc);
        }

        // ---------- Mèo nhỏ: màu + hiệu ứng ----------
        public CatColors CurrentCat { get { return catLook; } }

        public void SetCatColor(string id)
        {
            cfg.CatCol = id;
            ClearCatPaint();
            LookChanged();
            SpawnHeart();
        }

        // Đổi màu lông / sọc: tự chuyển sang "Tùy chỉnh" (lấy màu mẫu đang dùng làm gốc)
        public void SetCatCustom(bool stripe, Color c)
        {
            if (cfg.CatCol != "custom") { cfg.CFur = Hex(catLook.Fur); cfg.CStripe = Hex(catLook.Stripe); }
            if (stripe) cfg.CStripe = Hex(c); else cfg.CFur = Hex(c);
            ClearPaintPart(stripe ? "cat.stripe" : "cat.fur");
            cfg.CatCol = "custom";
            LookChanged();
        }

        // slot: 0 đầu, 1 cổ, 2 mặt, 3 trang phục
        public CatAcc CurrentAcc { get { return catAcc; } }
        public void SetAccessory(int slot, string id)
        {
            if (CatAcc.IsLocked(id)) return; // phần thưởng chưa mở khoá
            if (slot == 0) cfg.AccHead = id; else if (slot == 1) cfg.AccNeck = id; else if (slot == 2) cfg.AccFace = id; else cfg.AccBody = id;
            LookChanged();
            if (id != "") SpawnHeart();
        }

        static Color AccCol(string hex)
        {
            if (hex == null || hex.Length != 6) return Color.Empty;
            try { return Gfx.C(hex); } catch { return Color.Empty; }
        }

        // c = Color.Empty: về màu gốc
        public void SetAccessoryColor(int slot, Color c)
        {
            string v = c.IsEmpty ? "" : Hex(c);
            if (slot == 0) cfg.AccHeadCol = v; else if (slot == 1) cfg.AccNeckCol = v; else if (slot == 2) cfg.AccFaceCol = v; else cfg.AccBodyCol = v;
            LookChanged();
        }

        // Logo trên áo bóng đá: chép ảnh người dùng chọn thành logos/<id>.png (thu nhỏ còn tối đa 256px). source = null: bỏ logo
        public bool SetShirtLogo(string id, string source)
        {
            try
            {
                string dest = Path.Combine(MiniCat.LogoDir, id + ".png");
                if (source == null) { if (File.Exists(dest)) File.Delete(dest); }
                else
                {
                    using (var src = Image.FromFile(source))
                    {
                        float k = Math.Min(1f, 256f / Math.Max(src.Width, src.Height));
                        int w = Math.Max(1, (int)(src.Width * k)), h = Math.Max(1, (int)(src.Height * k));
                        using (var bmp = new Bitmap(w, h))
                        {
                            using (var g = Graphics.FromImage(bmp))
                            {
                                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                                g.DrawImage(src, 0, 0, w, h);
                            }
                            Directory.CreateDirectory(MiniCat.LogoDir);
                            bmp.Save(dest, System.Drawing.Imaging.ImageFormat.Png);
                        }
                    }
                }
                MiniCat.ResetLogos();
                LookChanged();
                return true;
            }
            catch { return false; }
        }

        // Số áo bóng đá: tối đa 2 chữ số, "" = số mặc định của áo
        public void SetShirtNumber(string s)
        {
            var d = new System.Text.StringBuilder();
            foreach (char ch in s ?? "") if (ch >= '0' && ch <= '9' && d.Length < 2) d.Append(ch);
            if (cfg.AccBodyNum == d.ToString()) return;
            cfg.AccBodyNum = d.ToString();
            LookChanged();
        }

        public void SetAccessoryFx(string id)
        {
            cfg.AccFx = id;
            LookChanged();
            if (id != "") SpawnHeart();
        }

        public void SetFx(bool dust, bool on)
        {
            if (dust) cfg.FxDust = on; else cfg.FxSpark = on;
            cfg.Save();
            NotifySettings();
        }

        // Vẽ cảnh hiện tại (đúng như trên màn hình, kể cả đang gõ / nằm / bong bóng) vừa vào khung dst — cho khung xem trước trong Cài đặt
        public void DrawPreview(Graphics g, Rectangle dst)
        {
            var src = new RectangleF(14, 22, 286, 280);
            float s = Math.Min(dst.Width / src.Width, dst.Height / src.Height);
            var st = g.Save();
            g.TranslateTransform(dst.X + (dst.Width - src.Width * s) / 2, dst.Y + (dst.Height - src.Height * s) / 2);
            g.ScaleTransform(s, s);
            g.TranslateTransform(-src.X, -src.Y);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            DrawScene(g);
            g.Restore(st);
        }
        public string LayoutId { get { return layout.Id; } }
        public KeyLayout KbLayout { get { return layout; } }
    }
}
