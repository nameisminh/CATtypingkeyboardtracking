// Mèo Gõ Phím — phần "chơi với mèo": cuộn len, tiếng meo, cho ăn, nhắc nghỉ mắt, tốc độ gõ (WPM),
// chế độ họp (micro đang bật thì im lặng), thành tựu nhẹ nhàng và thẻ tổng kết tuần.
// Vẫn như cũ: không ghi lại phím nào, chỉ đếm số lần bấm.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace MeoGoPhim
{
    // Một thành tựu: chỉ cộng dồn, không bao giờ mất (mốc ngày tính theo tổng số ngày dùng app, chuỗi tính theo chuỗi cao nhất)
    public class AchDef
    {
        public string Id, Vi, En, HowVi, HowEn, Reward = "";
        public long Need;
        public string Name { get { return L.T(Vi, En); } }
        public string How { get { return L.T(HowVi, HowEn); } }
    }

    partial class CatForm
    {
        public static readonly AchDef[] Achs =
        {
            new AchDef { Id = "first100", Need = 100, Vi = "Những phím đầu tiên", En = "First keys", HowVi = "Gõ 100 phím", HowEn = "Type 100 keys" },
            new AchDef { Id = "lift", Need = 1, Vi = "Nhấc bổng", En = "Up we go", HowVi = "Kéo mèo nhấc lên", HowEn = "Drag the cat to lift it" },
            new AchDef { Id = "relax", Need = 1, Vi = "Mát-xa cho mèo", En = "Cat massage", HowVi = "Vuốt chuột qua mèo vài lần", HowEn = "Stroke the cat with the pointer" },
            new AchDef { Id = "goal", Need = 1, Vi = "Về đích", En = "Goal!", HowVi = "Đạt mục tiêu ngày lần đầu", HowEn = "Reach a daily goal" },
            new AchDef { Id = "k10", Need = 10000, Vi = "Mười nghìn phím", En = "Ten thousand keys", HowVi = "Gõ tổng cộng 10.000 phím", HowEn = "Type 10,000 keys in total", Reward = "nonla" },
            new AchDef { Id = "combo100", Need = 100, Vi = "Combo trăm phím", En = "Combo 100", HowVi = "Đạt combo ×100", HowEn = "Reach a ×100 combo", Reward = "nguyetque" },
            new AchDef { Id = "fed10", Need = 10, Vi = "Mèo no nê", En = "Well fed", HowVi = "Cho mèo ăn 10 lần", HowEn = "Feed the cat 10 times", Reward = "buaca" },
            new AchDef { Id = "wpm50", Need = 50, Vi = "Ngón tay thần tốc", En = "Speedy fingers", HowVi = "Gõ nhanh 50 từ/phút", HowEn = "Type at 50 WPM", Reward = "matna" },
            new AchDef { Id = "yarn", Need = 20, Vi = "Mèo mê len", En = "Yarn lover", HowVi = "Mèo vờn cuộn len 20 lần", HowEn = "The cat swats the yarn 20 times" },
            new AchDef { Id = "pet50", Need = 50, Vi = "Bạn thân của mèo", En = "Best friends", HowVi = "Vuốt mèo 50 lần", HowEn = "Pet the cat 50 times" },
            new AchDef { Id = "breaks", Need = 5, Vi = "Đôi mắt khoẻ", En = "Happy eyes", HowVi = "Nghỉ mắt 5 lần khi mèo nhắc", HowEn = "Take 5 eye breaks when reminded" },
            new AchDef { Id = "k100", Need = 100000, Vi = "Trăm nghìn phím", En = "100K club", HowVi = "Gõ tổng cộng 100.000 phím", HowEn = "Type 100,000 keys in total" },
            // mốc ngày dùng app: cộng dồn, đứt chuỗi cũng không mất; quà là trang phục chỉ có ở đây
            new AchDef { Id = "day2", Need = 2, Vi = "Làm quen", En = "Getting cosy", HowVi = "Dùng app 2 ngày", HowEn = "Use the app on 2 days", Reward = "bomber" },
            new AchDef { Id = "day3", Need = 3, Vi = "Ba ngày bên nhau", En = "Three days together", HowVi = "Dùng app 3 ngày", HowEn = "Use the app on 3 days", Reward = "yukata" },
            new AchDef { Id = "day5", Need = 5, Vi = "Năm ngày gõ phím", En = "Five days in", HowVi = "Dùng app 5 ngày", HowEn = "Use the app on 5 days", Reward = "khunglong" },
            new AchDef { Id = "day7", Need = 7, Vi = "Một tuần bên nhau", En = "A week together", HowVi = "Dùng app 7 ngày", HowEn = "Use the app on 7 days", Reward = "phapsu" },
            new AchDef { Id = "day8", Need = 8, Vi = "Không rời nhau", En = "Inseparable", HowVi = "Dùng app 8 ngày", HowEn = "Use the app on 8 days", Reward = "vutru" },
            new AchDef { Id = "day10", Need = 10, Vi = "Tròn mười ngày", En = "Ten whole days", HowVi = "Dùng app 10 ngày", HowEn = "Use the app on 10 days", Reward = "aodai" },
            new AchDef { Id = "streak3", Need = 3, Vi = "Chuỗi ba ngày", En = "3-day streak", HowVi = "Chuỗi 3 ngày liền", HowEn = "A 3-day streak" },
            new AchDef { Id = "streak7", Need = 7, Vi = "Chuỗi một tuần", En = "Week streak", HowVi = "Chuỗi 7 ngày liền", HowEn = "A 7-day streak" },
        };

        // ---------- Trạng thái ----------
        double lastKeyAt = -10;
        string sayMsg = ""; float sayT; Color sayCol;
        double lastMeow = -10;
        // cuộn len
        bool yarnOn; float yarnX, yarnVX, yarnRot; double yarnPlayUntil = -10, nextSwat;
        // cho ăn
        float feedT, napT;
        // nhắc nghỉ mắt
        double activeSince = -1, breakSnooze; bool breakShown;
        // tốc độ gõ
        readonly Queue<double> wpmKeys = new Queue<double>();
        int wpmNow; float wpmAlpha;
        Dictionary<string, int> wpmDays;
        // chế độ họp
        bool meeting; double nextMicCheck; volatile string micState; string meetApp = ""; bool micBusy;
        CatAcc meetAcc, meetSrc;
        // thành tựu
        double nextAchCheck = 3, nextHistSum; long histSum = -1; bool achPrimed;

        const float YarnR = 7f;
        float YarnY { get { return CatY - YarnR + 1; } }
        public bool YarnOn { get { return yarnOn; } }
        public bool Meeting { get { return meeting; } }

        void PlayInit()
        {
            CatAcc.IsLocked = delegate(string id) { return IsRewardLocked(id); };
        }

        // ---------- Menu "Chơi với mèo" ----------
        ToolStripMenuItem miPlay, miYarn, miFeed, miWeek, miAch;

        void BuildPlayMenu(ToolStripRenderer renderer, int icon)
        {
            miPlay = new ToolStripMenuItem("");
            miPlay.DropDown.Renderer = renderer;
            miPlay.DropDown.Opened += delegate { RoundCorners(miPlay.DropDown.Handle); };
            miFeed = new ToolStripMenuItem("", null, delegate { Feed(); });
            miYarn = new ToolStripMenuItem("", null, delegate { ToggleYarn(); });
            miWeek = new ToolStripMenuItem("", null, delegate { ExportWeekCard(null); });
            miAch = new ToolStripMenuItem("", null, delegate { OpenSettings(SettingsForm.PageStats); });
            miPlay.DropDownItems.AddRange(new ToolStripItem[] { miFeed, miYarn, new ToolStripSeparator(), miAch, miWeek });
            menuGlyphs.Add(miPlay, "");  // trái tim
            menuGlyphs.Add(miAch, "");   // ngôi sao
            menuGlyphs.Add(miWeek, "");  // ảnh
            foreach (var mi in new[] { miPlay, miAch, miWeek }) mi.Image = MenuIcon(menuGlyphs[mi], icon);
        }

        void PlayTexts()
        {
            if (miPlay == null) return;
            miPlay.Text = L.T("Chơi với mèo", "Play with the cat");
            miWeek.Text = L.T("Lưu thẻ tổng kết tuần…", "Save weekly summary card…");
            miAch.Text = L.T("Thành tựu…", "Achievements…");
            UpdatePlayMenu();
        }

        void UpdatePlayMenu()
        {
            if (miPlay == null) return;
            int n = Treats;
            miFeed.Text = n > 0 ? L.T("Cho mèo ăn · còn " + n + " cá", "Feed the cat · " + n + " fish left")
                                : L.T("Cho mèo ăn · gõ thêm " + L.N(KeysToNextTreat) + " phím", "Feed the cat · " + L.N(KeysToNextTreat) + " keys to go");
            miYarn.Text = yarnOn ? L.T("Cất cuộn len", "Put the yarn away") : L.T("Thả cuộn len cho mèo chơi", "Give the cat a ball of yarn");
            bool cat = pngIdle == null;
            miFeed.Enabled = cat; miYarn.Enabled = cat;
            int got = 0; foreach (var a in Achs) if (HasAch(a.Id)) got++;
            miAch.Text = L.T("Thành tựu · " + got + "/" + Achs.Length, "Achievements · " + got + "/" + Achs.Length);
        }

        // ---------- Bấm chuột trái vào mèo: tuỳ chọn ----------
        public static readonly string[] LeftClickIds = { "pet", "feed", "yarn", "sound", "settings", "stats", "none" };
        public static string LeftClickName(string id)
        {
            switch (id)
            {
                case "feed": return L.T("Cho mèo ăn", "Feed the cat");
                case "yarn": return L.T("Thả / cất cuộn len", "Yarn on / off");
                case "sound": return L.T("Bật / tắt tiếng", "Sound on / off");
                case "settings": return L.T("Mở Cài đặt", "Open Settings");
                case "stats": return L.T("Xem thống kê", "Open statistics");
                case "none": return L.T("Không làm gì", "Nothing");
                default: return L.T("Vuốt mèo", "Pet the cat");
            }
        }
        public void SetLeftClick(string id) { cfg.LeftClick = Array.IndexOf(LeftClickIds, id) >= 0 ? id : "pet"; cfg.Save(); NotifySettings(); }

        void LeftAction()
        {
            switch (cfg.LeftClick)
            {
                case "feed": if (pngIdle == null) Feed(); else Pet(); break;
                case "yarn": if (pngIdle == null) ToggleYarn(); else Pet(); break;
                case "sound":
                    SetSound(!cfg.Sound);
                    Say(cfg.Sound ? L.T("Đã bật tiếng", "Sound on") : L.T("Đã tắt tiếng", "Sound off"), 1.5f, Gfx.C("BFD7FF"));
                    squash = 1f;
                    break;
                case "settings": OpenSettings(0); break;
                case "stats": OpenSettings(SettingsForm.PageStats); break;
                case "none": break;
                default: Pet(); break;
            }
        }

        public void SetShowHelp(bool on) { cfg.ShowHelp = on; cfg.Save(); }

        // ---------- Chữ combo & lời khen: tuỳ chỉnh được ----------
        public static string[] DefaultComboMsgs()
        {
            return new[] { L.T("Khởi động!", "Warming up!"), L.T("Tốt lắm!", "Nice!"), L.T("Tuyệt vời!", "Great!"), L.T("Siêu đỉnh!", "Awesome!"),
                L.T("Thần tốc!", "Lightning!"), L.T("Không thể cản!", "Unstoppable!"), L.T("Huyền thoại!", "Legendary!"), L.T("Bậc thầy gõ phím!", "Typing master!"), L.T("Vô đối!", "Godlike!") };
        }
        // Mốc combo tương ứng từng lời khen (lời cuối dùng cho mỗi 500 phím sau 1000)
        public static int[] ComboMarksPublic { get { return ComboMarks; } }

        public string[] ComboMsgList()
        {
            var def = DefaultComboMsgs();
            var mine = (cfg.ComboMsgs ?? "").Split('|');
            for (int i = 0; i < def.Length; i++) if (i < mine.Length && mine[i].Trim().Length > 0) def[i] = mine[i].Trim();
            return def;
        }
        string ComboMsgFor(int lvl) { var m = ComboMsgList(); return m[Math.Min(lvl, m.Length - 1)]; }

        string ComboText(int n)
        {
            string f = cfg.ComboFmt.Trim();
            if (f.Length == 0) return "Combo ×" + n;
            return f.Contains("{n}") ? f.Replace("{n}", n.ToString()) : f + " " + n;
        }

        static string Clean(string s) { return (s ?? "").Replace("|", "/").Replace("\r", " ").Replace("\n", " ").Trim(); }

        public void SetComboFmt(string f) { cfg.ComboFmt = Clean(f); cfg.Save(); PreviewCombo(); }
        public void SetComboMsg(int i, string text)
        {
            var cur = (cfg.ComboMsgs ?? "").Split('|');
            var arr = new string[DefaultComboMsgs().Length];
            for (int k = 0; k < arr.Length; k++) arr[k] = k < cur.Length ? cur[k] : "";
            if (i >= 0 && i < arr.Length) arr[i] = Clean(text);
            string joined = string.Join("|", arr);
            cfg.ComboMsgs = joined.Replace("|", "").Length == 0 ? "" : joined;
            cfg.Save(); PreviewCombo(i);
        }
        public void ResetComboTexts() { cfg.ComboFmt = ""; cfg.ComboMsgs = ""; cfg.Save(); NotifySettings(); PreviewCombo(); }
        public void SetComboColor(Color c) { cfg.ComboCol = c.IsEmpty ? "" : (c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2")); cfg.Save(); NotifySettings(); PreviewCombo(); }
        public void SetComboScale(int pct) { cfg.ComboScale = Math.Max(60, Math.Min(200, pct)); cfg.Save(); NotifySettings(); PreviewCombo(); }
        public void SetComboMsgOn(bool on) { cfg.ComboMsgOn = on; cfg.Save(); NotifySettings(); PreviewCombo(); }
        public void SetBreakMsg(string s) { cfg.BreakMsg = Clean(s); cfg.Save(); }
        string BreakText() { return cfg.BreakMsg.Length > 0 ? cfg.BreakMsg : L.T("Nghỉ mắt 20 giây nhé · nhìn ra xa", "Rest your eyes for 20 s · look far away"); }

        // Cho xem thử ngay trên mèo khi đang chỉnh chữ combo
        void PreviewCombo(int lvl = 2)
        {
            if (!cfg.Combo) return;
            combo = ComboMarks[Math.Max(0, Math.Min(ComboMarks.Length - 1, lvl))]; comboT = 1.3f; comboPop = 1f;
            comboMsg = ComboMsgFor(lvl); comboMsgT = 1.6f;
            Render();
        }

        // ---------- Bong bóng nói ----------
        void Say(string msg, float sec, Color col) { sayMsg = msg; sayT = sec; sayCol = col; }

        // ---------- Tiếng meo ----------
        void Meow(int kind)
        {
            if (!cfg.Sound || !cfg.Meow || meeting || t - lastMeow < 0.8) return;
            lastMeow = t;
            KeySound.Meow(kind);
        }
        // Cài đặt › Âm thanh › Kiểm tra: xem từng khâu vì sao không có tiếng, rồi gõ thử và kêu thử một tiếng
        public string SoundReport(out bool ok)
        {
            ApplySound();   // nạp lại gói tiếng và tiếng mèo (lần trước lỗi thì giờ thử lại)
            var lines = KeySound.Check(out ok);
            if (!cfg.Sound) { ok = false; lines.Insert(0, "✗ " + L.T("Công tắc \"Bật âm thanh\" đang tắt", "\"Sound on\" is switched off")); }
            if (meeting) { ok = false; lines.Insert(0, "✗ " + L.T("Đang họp (" + meetApp + " đang dùng micro) nên mèo im. Tắt \"Tự im lặng khi họp\" nếu không đúng.", "In a meeting (" + meetApp + " is using the mic), so the cat is quiet. Turn off \"Quiet during meetings\" if that's wrong.")); }
            if (cfg.Sound && cfg.Volume == 0) { ok = false; lines.Add("✗ " + L.T("Âm lượng tiếng gõ đang là 0", "Key sound volume is 0")); }
            if (cfg.Sound && cfg.Meow && cfg.MeowVol == 0) { ok = false; lines.Add("✗ " + L.T("Âm lượng tiếng mèo đang là 0", "Cat sound volume is 0")); }
            if (cfg.Sound && !cfg.Meow) lines.Add("· " + L.T("\"Mèo kêu meo\" đang tắt", "\"Cat meows\" is off"));
            lines.Add("· v" + Updater.Current + " · " + Environment.OSVersion.VersionString);
            if (cfg.Sound && !meeting)
            {
                KeySound.Demo();
                if (cfg.Meow) KeySound.Meow(0);
            }
            return string.Join(Environment.NewLine, lines.ToArray());
        }
        public void SetMeow(bool on) { cfg.Meow = on; cfg.Save(); NotifySettings(); if (on) { lastMeow = -10; Meow(0); } }

        // ---------- Tổng số phím từ trước tới nay ----------
        public long LifetimeKeys
        {
            get
            {
                if (histSum < 0 || t > nextHistSum)
                {
                    long s = 0;
                    foreach (var kv in history) if (kv.Key != cfg.Date) s += kv.Value;
                    histSum = s; nextHistSum = t + 30;
                }
                return histSum + Math.Max(0, cfg.Today);
            }
        }

        // ---------- Phím: gọi cuối OnKey ----------
        void PlayOnKey(int vk)
        {
            lastKeyAt = t;
            napT = 0;
            if (IsTextKey(vk) && !CtrlDown) wpmKeys.Enqueue(t);
            // cứ mỗi 500 phím là có thêm một con cá để thưởng cho mèo
            long life = LifetimeKeys;
            if (life > 0 && life % 500 == 0 && sayT <= 0)
                Say(L.T("+1 cá cho mèo · đang có " + Treats, "+1 fish for the cat · " + Treats + " saved"), 2.2f, Gfx.C("FFB46B"));
        }

        static bool IsTextKey(int vk)
        {
            return (vk >= 0x30 && vk <= 0x39) || (vk >= 0x41 && vk <= 0x5A) || vk == 0x20 || (vk >= 0x60 && vk <= 0x69)
                || (vk >= 0xBA && vk <= 0xC0) || (vk >= 0xDB && vk <= 0xDF);
        }

        // ---------- Mỗi khung hình ----------
        bool PlayStep(float dt)
        {
            bool busy = false;
            if (sayT > 0) { sayT -= dt; busy = true; }
            if (feedT > 0)
            {
                feedT -= dt; busy = true;
                if (!lowPower && rng.NextDouble() < dt * 10)
                {
                    var hd = MiniCat.Head(catX, CatY, catFacing);
                    fxs.Add(new Fx { Kind = 0, X = hd.X + catFacing * -6, Y = CatY - 6, Life = 0.35f, VX = (float)(rng.NextDouble() - 0.5) * 40,
                        VY = -20 - (float)rng.NextDouble() * 20, Size = 1.6f, Col = Gfx.C("FFB46B") });
                }
                if (feedT <= 0) { napT = 10; Meow(0); for (int i = 0; i < 3; i++) SpawnHeart(); }
            }
            if (napT > 0) { napT -= dt; busy = true; lastInput = t; }
            if (YarnStep(dt)) busy = true;
            BreakStep();
            if (WpmStep(dt)) busy = true;
            MeetStep();
            SpeakerStep();
            if (t > nextAchCheck) { nextAchCheck = t + 2; CheckAchievements(); }
            return busy;
        }

        // =============== Cuộn len ===============
        // Bấm vào cuộn len để hất nó đi; lúc bạn không gõ phím, mèo chạy theo vờn. Gõ phím là mèo bỏ ngay để làm việc.
        bool Chasing
        {
            get { return yarnOn && t < yarnPlayUntil && t - lastKeyAt > 1 && holdMode == 0 && !meeting && pngIdle == null && feedT <= 0 && !passwordFocus; }
        }

        public void ToggleYarn()
        {
            yarnOn = !yarnOn;
            if (yarnOn)
            {
                yarnX = Gfx.Clamp(catX + (catX < KX + KW / 2 ? 46 : -46), KX + 10, KX + KW - 10);
                yarnVX = 0;
                FlickYarn(yarnX - 1);
            }
            Render();
        }

        void FlickYarn(float fromX)
        {
            float dir = yarnX >= fromX ? 1 : -1;
            yarnVX = dir * (160 + (float)rng.NextDouble() * 80);
            yarnPlayUntil = t + 6;
            lastInput = t;
            if (pngIdle == null && holdMode == 0 && rng.NextDouble() < 0.4) SetMood(Ex("yarn", MiniCat.FaceCurious), 0.6f);
        }

        bool HitYarn(Point client)
        {
            if (!yarnOn || pngIdle != null) return false;
            var p = ToScene(client);
            float dx = p.X - yarnX, dy = p.Y - YarnY;
            return dx * dx + dy * dy < 12 * 12;
        }

        bool YarnStep(float dt)
        {
            if (!yarnOn || pngIdle != null) return false;
            bool busy = Math.Abs(yarnVX) > 1;
            yarnX += yarnVX * dt;
            yarnRot += yarnVX * dt / YarnR;
            yarnVX *= (float)Math.Exp(-1.6f * dt);
            if (Math.Abs(yarnVX) < 2) yarnVX = 0;
            float lo = KX + 9, hi = KX + KW - 9;
            if (yarnX < lo) { yarnX = lo; yarnVX = Math.Abs(yarnVX) * 0.6f; }
            if (yarnX > hi) { yarnX = hi; yarnVX = -Math.Abs(yarnVX) * 0.6f; }
            // mèo đi ngang qua thì cuộn len lăn ra chỗ khác, không bị đè lên
            if (holdMode == 0 && catWalking && !Chasing && Math.Abs(catX - yarnX) < 18)
                yarnVX += Math.Sign(yarnX - catX + 0.01f) * 240 * dt;

            if (Chasing)
            {
                busy = true;
                float want = yarnX < catX ? -1 : 1;
                if (want != catFacing && tailK < 0.05f && pawK < 0.05f && Math.Abs(yarnX - catX) > 6) catFacing = (int)want;
                catTargetX = ClampCat(yarnX + catFacing * MiniCat.FrontPawX);
                var paw = MiniCat.World(catX, CatY, catFacing, MiniCat.FrontPawX, 0);
                if (!catWalking && Math.Abs(paw.X - yarnX) < 14 && tapT <= 0 && t > nextSwat && Math.Abs(yarnVX) < 60)
                {
                    tapT = 0.22f; nextSwat = t + 0.7;
                    yarnVX = catFacing * (110 + (float)rng.NextDouble() * 90);
                    cfg.Swats++; countDirty = true;
                    SetMood(Ex("yarn", rng.NextDouble() < 0.5 ? MiniCat.FaceExcited : MiniCat.FaceHappy), 0.6f);
                    if (rng.NextDouble() < 0.25) Meow(1);
                }
            }
            return busy;
        }

        void DrawYarn(Graphics g)
        {
            if (!yarnOn || pngIdle != null) return;
            float cx = yarnX, cy = YarnY, r = YarnR;
            Color col = Gfx.C("F06A8A"), dark = Gfx.Shade(col, 0.72f);
            using (var sh = new SolidBrush(Color.FromArgb(50, 0x2A, 0x26, 0x26))) g.FillEllipse(sh, cx - r, cy + r - 2.5f, r * 2, 4);
            // sợi len lòng thòng phía sau
            float back = yarnVX > 0 ? -1 : 1;
            using (var thread = new Pen(dark, 1.3f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                g.DrawBezier(thread, cx + back * r * 0.6f, cy + r * 0.6f, cx + back * (r + 6), cy + r + 1, cx + back * (r + 10), cy + r - 3,
                    cx + back * (r + 14), cy + r + 1);
            using (var b = new SolidBrush(col)) g.FillEllipse(b, cx - r, cy - r, r * 2, r * 2);
            var st = g.Save();
            using (var clip = new GraphicsPath())
            {
                clip.AddEllipse(cx - r, cy - r, r * 2, r * 2);
                g.SetClip(clip, CombineMode.Intersect);
                g.TranslateTransform(cx, cy);
                g.RotateTransform(yarnRot * 180f / (float)Math.PI);
                using (var p = new Pen(dark, 1f))
                    for (int i = -2; i <= 2; i++) g.DrawArc(p, -r * 1.6f + i * 3.2f, -r * 1.2f, r * 2.2f, r * 2.4f, -60, 120);
                using (var p = new Pen(Color.FromArgb(120, 255, 255, 255), 0.9f))
                    g.DrawArc(p, -r * 0.9f, -r * 1.4f, r * 1.8f, r * 1.2f, 200, 120);
            }
            g.Restore(st);
            using (var ol = new Pen(MiniCat.Ink, MiniCat.Line * 0.8f)) g.DrawEllipse(ol, cx - r, cy - r, r * 2, r * 2);
        }

        // =============== Cho ăn ===============
        // Cứ 500 phím gõ được một con cá; đem cho mèo ăn thì mèo vui, rồi ngủ một giấc ngắn.
        public int Treats { get { return (int)Math.Max(0, LifetimeKeys / 500 - cfg.TreatsUsed); } }
        public int KeysToNextTreat { get { return (int)(500 - LifetimeKeys % 500); } }

        public void Feed()
        {
            if (pngIdle != null || !Visible) { if (!Visible) ToggleVisible(); }
            if (Treats <= 0)
            {
                Say(L.T("Gõ thêm " + L.N(KeysToNextTreat) + " phím để có cá nhé", "Type " + L.N(KeysToNextTreat) + " more keys to earn a fish"), 3f, Gfx.C("FFB46B"));
                SetMood(Ex("nofish", MiniCat.FaceSad), 1.2f);
                Render();
                return;
            }
            if (holdMode != 0) return;
            cfg.TreatsUsed++; cfg.Fed++; cfg.Save();
            catTargetX = catX; catWalking = false; tapT = 0; relaxT = 0;

            feedT = 2.6f; napT = 0; lastInput = t;
            SetMood(Ex("feed", MiniCat.FaceHappy), 2.6f);
            Meow(1);
            NotifySettings();
            Render();
        }

        void DrawFeed(Graphics g)
        {
            if (feedT <= 0 || pngIdle != null) return;
            float a = Gfx.Clamp(feedT / 0.3f, 0, 1) * Gfx.Clamp((2.6f - feedT) / 0.2f, 0, 1);
            int A = (int)(255 * a);
            float bx = MiniCat.World(catX, CatY, catFacing, -28, 0).X, by = CatY + 1; // ngay dưới cằm
            // bát
            using (var b = new SolidBrush(Gfx.A(Gfx.C("5AA9E6"), A)))
            using (var ol = new Pen(Gfx.A(MiniCat.Ink, A), MiniCat.Line * 0.8f))
            using (var p = new GraphicsPath())
            {
                p.AddLine(bx - 11, by - 7, bx + 11, by - 7);
                p.AddBezier(bx + 11, by - 7, bx + 10, by, bx + 6, by + 1, bx, by + 1);
                p.AddBezier(bx, by + 1, bx - 6, by + 1, bx - 10, by, bx - 11, by - 7);
                p.CloseFigure();
                // cá trong bát, nhỏ dần khi mèo ăn
                float k = Gfx.Clamp((feedT - 0.4f) / 2.0f, 0, 1);
                if (k > 0.05f) DrawFish(g, bx, by - 9, 9 * k, A);
                g.FillPath(b, p); g.DrawPath(ol, p);
            }
            using (var hi = new SolidBrush(Color.FromArgb(A * 90 / 255, 255, 255, 255))) g.FillEllipse(hi, bx - 7, by - 5.5f, 6, 2);
        }

        static void DrawFish(Graphics g, float cx, float cy, float s, int A)
        {
            Color col = Gfx.C("FF9F43");
            using (var b = new SolidBrush(Gfx.A(col, A)))
            using (var ol = new Pen(Gfx.A(MiniCat.Ink, A), 0.9f))
            {
                var body = new RectangleF(cx - s * 0.75f, cy - s * 0.38f, s * 1.3f, s * 0.76f);
                var tail = new[] { Gfx.P(cx + s * 0.5f, cy), Gfx.P(cx + s, cy - s * 0.38f), Gfx.P(cx + s, cy + s * 0.38f) };
                g.FillPolygon(b, tail); g.DrawPolygon(ol, tail);
                g.FillEllipse(b, body); g.DrawEllipse(ol, body);
                using (var eye = new SolidBrush(Gfx.A(MiniCat.Ink, A))) g.FillEllipse(eye, cx - s * 0.45f, cy - s * 0.12f, s * 0.16f, s * 0.16f);
            }
        }

        // =============== Nhắc nghỉ mắt ===============
        void BreakStep()
        {
            double lastAct = Math.Max(lastKeyAt, mouseT);
            double idle = t - lastAct;
            if (breakShown && idle > 20) { breakShown = false; cfg.Breaks++; countDirty = true; activeSince = -1; }
            if (idle > 180) activeSince = -1;                               // nghỉ tự nhiên 3 phút: đếm lại từ đầu
            else if (activeSince < 0 && idle < 2) activeSince = t;
            if (!cfg.BreakOn || activeSince < 0 || meeting || t < breakSnooze) return;
            if (t - activeSince < cfg.BreakMin * 60.0) return;
            breakSnooze = t + 600; breakShown = true;
            Say(BreakText(), 10f, Gfx.C("9AE6B4"));
            if (pngIdle == null) SetMood(Ex("break", MiniCat.FaceYawn), 2f);
            Meow(0);
            if (!Visible)
                try
                {
                    Balloon("break", 6000, L.T("Mèo nhắc nghỉ mắt", "Eye break"),
                        L.T("Bạn đã làm " + cfg.BreakMin + " phút liền. Nhìn ra xa 20 giây cho mắt đỡ mỏi nhé.",
                            "You've been at it for " + cfg.BreakMin + " minutes. Look away for 20 seconds."), ToolTipIcon.Info);
                }
                catch { }
        }
        public void SetBreak(bool on, int minutes)
        {
            cfg.BreakOn = on;
            if (minutes > 0) cfg.BreakMin = Math.Max(10, Math.Min(180, minutes));
            cfg.Save(); NotifySettings();
        }

        // =============== Tốc độ gõ (WPM) ===============
        // Tính trong 10 giây gần nhất: 5 phím chữ = 1 từ.
        bool WpmStep(float dt)
        {
            while (wpmKeys.Count > 0 && t - wpmKeys.Peek() > 10) wpmKeys.Dequeue();
            bool typing = wpmKeys.Count >= 12 && t - lastKeyAt < 2.5;
            bool show = cfg.WpmOn && (typing || cfg.WpmAlways) && !passwordFocus;
            if (typing)
            {
                double win = Math.Max(4, t - wpmKeys.Peek());
                wpmNow = (int)Math.Round(wpmKeys.Count / 5.0 * 60 / win);
                if (wpmKeys.Count >= 25 && wpmNow < 250) RecordWpm(wpmNow);
            }
            else if (cfg.WpmAlways) wpmNow = (int)Math.Round(wpmKeys.Count / 5.0 * 60 / 10); // luôn hiện: nghỉ gõ thì tụt dần về 0
            if (wpmSampleT > 0) { wpmSampleT -= dt; if (cfg.WpmOn && !passwordFocus) show = true; }
            float goal = show ? 1 : 0;
            if (Math.Abs(wpmAlpha - goal) < 0.001f) return show;
            wpmAlpha = goal > wpmAlpha ? Math.Min(1, wpmAlpha + dt * 5) : Math.Max(0, wpmAlpha - dt * 2);
            return true;
        }

        Dictionary<string, int> WpmDays()
        {
            if (wpmDays != null) return wpmDays;
            wpmDays = new Dictionary<string, int>();
            foreach (var part in (cfg.WpmHist ?? "").Split(';'))
            {
                int c = part.IndexOf(':'); int v;
                if (c > 0 && int.TryParse(part.Substring(c + 1), out v)) wpmDays[part.Substring(0, c)] = v;
            }
            return wpmDays;
        }

        public int WpmBestOn(string day) { int v; return WpmDays().TryGetValue(day, out v) ? v : 0; }

        void RecordWpm(int w)
        {
            var d = WpmDays();
            string day = DateTime.Today.ToString("yyyy-MM-dd");
            int old; d.TryGetValue(day, out old);
            if (w > cfg.WpmBest) { cfg.WpmBest = w; countDirty = true; }
            if (w <= old) return;
            d[day] = w;
            var keys = new List<string>(d.Keys); keys.Sort();
            while (keys.Count > 60) { d.Remove(keys[0]); keys.RemoveAt(0); }
            var parts = new List<string>();
            foreach (var k in keys) parts.Add(k + ":" + d[k]);
            cfg.WpmHist = string.Join(";", parts.ToArray());
            countDirty = true;
        }

        public void SetWpm(bool on) { cfg.WpmOn = on; cfg.Save(); NotifySettings(); ShowWpmSample(); }
        // Đổi kiểu hiện WPM: hiện thử vài giây cho thấy ngay
        void ShowWpmSample() { if (cfg.WpmOn && wpmNow == 0) wpmNow = 72; wpmSampleT = 3f; Render(); }
        float wpmSampleT;
        public void SetWpmPos(string id) { cfg.WpmPos = Array.IndexOf(Settings.WpmPosIds, id) >= 0 ? id : "kbr"; cfg.Save(); NotifySettings(); ShowWpmSample(); }
        public void SetWpmFmt(string id) { cfg.WpmFmt = Array.IndexOf(Settings.WpmFmtIds, id) >= 0 ? id : "wpm"; cfg.Save(); NotifySettings(); ShowWpmSample(); }
        public void SetWpmScale(int pct) { cfg.WpmScale = Math.Max(60, Math.Min(200, pct)); cfg.Save(); NotifySettings(); ShowWpmSample(); }
        public void SetWpmColor(Color c) { cfg.WpmCol = c.IsEmpty ? "" : (c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2")); cfg.Save(); NotifySettings(); ShowWpmSample(); }
        public void SetWpmAlways(bool on) { cfg.WpmAlways = on; cfg.Save(); NotifySettings(); ShowWpmSample(); }
        string WpmText()
        {
            switch (cfg.WpmFmt)
            {
                case "vi": return wpmNow + L.T(" từ/phút", " words/min");
                case "num": return wpmNow.ToString();
                case "best": return wpmNow + " WPM" + (cfg.WpmBest > 0 ? L.T(" · kỷ lục ", " · best ") + cfg.WpmBest : "");
                default: return wpmNow + " WPM";
            }
        }

        void DrawWpm(Graphics g)
        {
            if (wpmAlpha <= 0.01f) return;
            int A = (int)(255 * wpmAlpha);
            string txt = WpmText();
            var fmt = StringFormat.GenericTypographic;
            SizeF ts = g.MeasureString(txt, wpmFont, 400, fmt);
            float sc = cfg.WpmScale / 100f, h = 16, w = ts.Width + 12;
            // điểm neo (ax, ay) là cạnh dưới của nhãn; al: 0 canh trái, 1 giữa, 2 phải
            float ax, ay; int al;
            switch (cfg.WpmPos)
            {
                case "kbl": ax = KX + 2; ay = KY - 4; al = 0; break;
                case "mid": ax = KX + KW / 2; ay = KY - 48; al = 1; break; // cao hơn đầu mèo đang nằm
                case "tr": ax = W - 10; ay = 30; al = 2; break;
                case "cat":
                    var hp = MiniCat.World(catX, CatY, catFacing, -16, -78);
                    ax = hp.X; ay = Math.Max(h * sc + 4, hp.Y + 18); al = 1; break;
                default: ax = KX + KW - 2; ay = KY - 4; al = 2; break;
            }
            float ww = w * sc, left = al == 0 ? ax : al == 1 ? ax - ww / 2 : ax - ww;
            left = Gfx.Clamp(left, 4, W - 4 - ww);
            Color fg = cfg.WpmCol.Length == 6 ? Gfx.C(cfg.WpmCol) : wpmNow >= 60 ? Gfx.C("FFD84A") : wpmNow >= 40 ? Gfx.C("9AE6B4") : Gfx.C("BFD7FF");
            var st = g.Save();
            g.TranslateTransform(left, ay - h * sc);
            g.ScaleTransform(sc, sc);
            using (var b = new SolidBrush(Color.FromArgb(A * 200 / 255, 0x2A, 0x2A, 0x35))) using (var p = Gfx.RR(0, 0, w, h, 8)) g.FillPath(b, p);
            using (var b = new SolidBrush(Gfx.A(fg, A))) g.DrawString(txt, wpmFont, b, 6, (h - ts.Height) / 2 - 0.5f, fmt);
            g.Restore(st);
        }

        // =============== Chế độ họp ===============
        // Một app gọi điện / họp (Zoom, Teams, Meet trên trình duyệt, Zalo, Discord…) đang dùng micro thì mèo tắt tiếng phím,
        // đeo tai nghe và nằm yên. Windows ghi lại app nào đang dùng micro trong registry: chỉ đọc, không nghe micro.
        // Chỉ tính app họp/gọi thật: phần mềm tai nghe, NVIDIA Broadcast, Voicemeeter… giữ micro suốt nên không tính,
        // và bỏ qua dấu "đang dùng" do app bị tắt ngang để lại (app không còn chạy, hoặc đã "dùng" quá 12 giờ).
        void MeetStep()
        {
            if (!cfg.MeetOn) { if (meeting) SetMeeting(false); return; }
            string st = micState;
            if (st != null) { micState = null; micBusy = false; meetApp = st; if ((st != "") != meeting) SetMeeting(st != ""); }
            if (t < nextMicCheck || micBusy) return;
            nextMicCheck = t + 3; micBusy = true;
            string skip = "," + cfg.MeetSkip + ",";
            ThreadPool.QueueUserWorkItem(delegate { micState = MeetingApp(skip) ?? ""; });
        }

        // Không mở được loa: nói cho người dùng biết vì sao mèo câm (mỗi lần lỗi mới báo một lần)
        string speakerSaid;
        void SpeakerStep()
        {
            string e = KeySound.SpeakerError;
            if (e == speakerSaid) return;
            speakerSaid = e;
            if (e != null) Say(e, 6f, Gfx.C("FFD2A6"));
        }

        void SetMeeting(bool on)
        {
            meeting = on;
            KeySound.Muted = on;
            if (on)
            {
                Say(L.T("Đang họp (" + meetApp + " dùng micro) · mèo im lặng", "In a meeting (" + meetApp + " is using the mic) · cat is quiet"), 4f, Gfx.C("BFD7FF"));
                if (pngIdle == null && holdMode == 0) { catTargetX = catX; relaxT = 0; }
            }
            Render();
            NotifySettings(); // trang Âm thanh hiện app nào đang làm mèo im
        }

        // Bật tiếng lúc đang họp: nói rõ vì sao vẫn im
        void SayMeetingQuiet()
        {
            if (meeting && cfg.Sound)
                Say(L.T("Đang họp (" + meetApp + ") nên mèo vẫn im · bỏ chọn " + meetApp + " ở Cài đặt › Âm thanh", "In a meeting (" + meetApp + "), so the cat stays quiet · untick " + meetApp + " in Settings › Sound"), 4f, Gfx.C("BFD7FF"));
        }

        // App họp đang làm mèo im ("" nếu không)
        public string MeetNow { get { return meeting ? meetApp : ""; } }
        public bool MeetAppOn(string name) { return ("," + cfg.MeetSkip + ",").IndexOf("," + name + ",", StringComparison.Ordinal) < 0; }
        // Bật / tắt tính một app là đang họp
        public void SetMeetApp(string name, bool on)
        {
            var list = new List<string>();
            foreach (var s in cfg.MeetSkip.Split(',')) if (s.Length > 0 && s != name) list.Add(s);
            if (!on) list.Add(name);
            cfg.MeetSkip = string.Join(",", list.ToArray());
            cfg.Save();
            if (!on && meeting && meetApp == name) SetMeeting(false);
            nextMicCheck = 0; // xét lại ngay
            NotifySettings();
        }
        // Tên các app họp (mỗi tên một lần), theo thứ tự trong bảng
        public static string[] MeetAppNames
        {
            get
            {
                var l = new List<string>();
                for (int i = 0; i < MeetApps.GetLength(0); i++) if (!l.Contains(MeetApps[i, 1])) l.Add(MeetApps[i, 1]);
                return l.ToArray();
            }
        }

        public void SetMeet(bool on) { cfg.MeetOn = on; cfg.Save(); if (!on && meeting) SetMeeting(false); NotifySettings(); }

        // Tên app họp/gọi đang dùng micro, null nếu không có
        static readonly string[,] MeetApps = {
            { "zoom", "Zoom" }, { "teams", "Teams" }, { "skype", "Skype" }, { "webex", "Webex" }, { "slack", "Slack" },
            { "discord", "Discord" }, { "zalo", "Zalo" }, { "telegram", "Telegram" }, { "whatsapp", "WhatsApp" },
            { "messenger", "Messenger" }, { "signal", "Signal" }, { "viber", "Viber" }, { "lark", "Lark" }, { "feishu", "Lark" },
            { "dingtalk", "DingTalk" }, { "wechat", "WeChat" }, { "weixin", "WeChat" }, { "ringcentral", "RingCentral" }, { "gotomeeting", "GoTo" },
            { "chrome", "Chrome" }, { "msedge", "Edge" }, { "firefox", "Firefox" }, { "opera", "Opera" }, { "brave", "Brave" },
            { "vivaldi", "Vivaldi" }, { "coccoc", "Cốc Cốc" }, { "browser", "Cốc Cốc" }, { "arc", "Arc" } };

        static string MeetingApp(string skip)
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\microphone"))
                    return k == null ? null : MicScan(k, false, skip);
            }
            catch { return null; }
        }

        // Có tiến trình nào đang chạy đúng file exe này không (so cả đường dẫn: app khác trùng tên, ở chỗ khác, không tính).
        // Không đọc được đường dẫn (tiến trình quyền Admin…) thì coi như trùng tên là đủ.
        [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern IntPtr OpenProcess(int access, bool inherit, int pid);
        [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
        [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr h, int flags, System.Text.StringBuilder buf, ref int size);
        internal static bool RunningAt(string path, string exe)
        {
            var ps = Process.GetProcessesByName(exe);
            bool found = false;
            foreach (var x in ps)
            {
                if (!found)
                {
                    string p = null;
                    IntPtr h = OpenProcess(0x1000 /* PROCESS_QUERY_LIMITED_INFORMATION */, false, x.Id);
                    if (h != IntPtr.Zero)
                    {
                        var sb = new System.Text.StringBuilder(1024); int len = sb.Capacity;
                        if (QueryFullProcessImageName(h, 0, sb, ref len)) p = sb.ToString(0, len);
                        CloseHandle(h);
                    }
                    found = p == null || string.Equals(p, path, StringComparison.OrdinalIgnoreCase);
                }
                x.Dispose();
            }
            return found;
        }

        // Có tiến trình nào tên chứa key không (app Store: "MSTeams" chạy thành ms-teams.exe…)
        static bool AnyProcessLike(string pkg)
        {
            string key = null;
            for (int i = 0; i < MeetApps.GetLength(0) && key == null; i++) if (pkg.Contains(MeetApps[i, 0])) key = MeetApps[i, 0];
            if (key == null) return true;
            bool found = false;
            foreach (var x in Process.GetProcesses())
            {
                if (!found && x.ProcessName.ToLowerInvariant().Replace("-", "").Contains(key)) found = true;
                x.Dispose();
            }
            return found;
        }

        static string MicScan(RegistryKey k, bool nonPackaged, string skip)
        {
            foreach (var n in k.GetSubKeyNames())
                using (var s = k.OpenSubKey(n))
                {
                    if (s == null) continue;
                    if (!nonPackaged && n == "NonPackaged") { string r = MicScan(s, true, skip); if (r != null) return r; continue; }
                    object a = s.GetValue("LastUsedTimeStart"), b = s.GetValue("LastUsedTimeStop");
                    if (!(a is long && b is long && (long)a > 0 && (long)b == 0)) continue;
                    try { if (DateTime.UtcNow - DateTime.FromFileTimeUtc((long)a) > TimeSpan.FromHours(12)) continue; } catch { continue; }
                    // NonPackaged: tên khoá là đường dẫn exe với "#" thay cho "\" (C:#...#Zoom.exe); app gói: tên gói (MSTeams_8wekyb3d8bbwe)
                    string exe = nonPackaged ? Path.GetFileNameWithoutExtension(n.Substring(n.LastIndexOf('#') + 1)) : null;
                    string name = (nonPackaged ? exe : n.Split('_')[0]).ToLowerInvariant();
                    string hit = null;
                    for (int i = 0; i < MeetApps.GetLength(0) && hit == null; i++)
                        if (MeetApps[i, 0] == "browser" || MeetApps[i, 0] == "arc" ? name == MeetApps[i, 0] : name.Contains(MeetApps[i, 0])) hit = MeetApps[i, 1];
                    if (hit == null || skip.IndexOf("," + hit + ",", StringComparison.Ordinal) >= 0) continue; // không có trong danh sách / bạn đã bỏ chọn
                    if (!nonPackaged && !AnyProcessLike(name)) continue;                  // app Store đã tắt, dấu cũ còn sót
                    if (nonPackaged && !RunningAt(n.Replace('#', '\\'), exe)) continue;   // app đã tắt, dấu cũ còn sót
                    return hit;
                }
            return null;
        }

        // Phụ kiện dùng để vẽ: đang họp thì đội tai nghe (không đổi cài đặt của bạn)
        CatAcc AccNow
        {
            get
            {
                if (!meeting) return catAcc;
                if (meetAcc == null || meetSrc != catAcc)
                {
                    meetSrc = catAcc;
                    meetAcc = new CatAcc { Head = "tainghe", Neck = catAcc.Neck, Face = catAcc.Face, Body = catAcc.Body, NeckCol = catAcc.NeckCol, FaceCol = catAcc.FaceCol, BodyCol = catAcc.BodyCol, Fx = catAcc.Fx };
                }
                return meetAcc;
            }
        }

        // =============== Ngày dùng app + chuỗi ngày ===============
        // Gọi mỗi lần xét sang ngày mới (lúc mở app, khi gõ, theo đồng hồ). Mèo báo chuỗi bằng bong bóng chữ.
        void MarkDay()
        {
            DayStreak.Backfill(cfg, history, DateTime.Today);
            int r = DayStreak.Mark(cfg, DateTime.Today);
            if (r == DayStreak.Same) return;
            countDirty = true;
            var fire = Gfx.C("FF9F43");
            if (r > 0)
                Say(L.T("Chuỗi " + cfg.Streak + " ngày · đã dùng " + r + " lần bảo vệ, còn " + cfg.Freezes,
                        cfg.Streak + "-day streak · used " + r + " streak " + (r == 1 ? "save" : "saves") + ", " + cfg.Freezes + " left"), 5f, fire);
            else if (r == DayStreak.Broken)
                Say(L.T("Bắt đầu chuỗi mới! Cao nhất: " + cfg.BestStreak + " ngày", "A new streak begins! Best: " + cfg.BestStreak + " days"), 5f, fire);
            else if (cfg.Streak >= 2)
                Say(L.T("Chuỗi " + cfg.Streak + " ngày liền!", cfg.Streak + " days in a row!"), 4f, fire);
        }

        // =============== Thành tựu ===============
        public bool HasAch(string id) { return ("," + cfg.Ach + ",").Contains("," + id + ","); }

        public long AchProgress(string id)
        {
            switch (id)
            {
                case "first100": case "k10": case "k100": return LifetimeKeys;
                case "lift": return cfg.Lifts;
                case "relax": return cfg.Relaxes;
                case "goal": return cfg.GoalHits;
                case "combo100": return cfg.BestCombo;
                case "fed10": return cfg.Fed;
                case "wpm50": return cfg.WpmBest;
                case "yarn": return cfg.Swats;
                case "pet50": return cfg.Pets;
                case "breaks": return cfg.Breaks;
                case "day2": case "day3": case "day5": case "day7": case "day8": case "day10": return cfg.DaysUsed;
                case "streak3": case "streak7": return cfg.BestStreak;
            }
            return 0;
        }

        // Phụ kiện là phần thưởng của một thành tựu chưa đạt thì còn khoá
        bool IsRewardLocked(string acc)
        {
            if (string.IsNullOrEmpty(acc)) return false;
            foreach (var a in Achs) if (a.Reward == acc) return !HasAch(a.Id);
            return false;
        }

        public static AchDef AchForReward(string acc)
        {
            foreach (var a in Achs) if (a.Reward == acc && acc != "") return a;
            return null;
        }

        void CheckAchievements()
        {
            foreach (var a in Achs)
            {
                if (HasAch(a.Id) || AchProgress(a.Id) < a.Need) continue;
                cfg.Ach = cfg.Ach.Length == 0 ? a.Id : cfg.Ach + "," + a.Id;
                countDirty = true;
                if (achPrimed) DayStreak.Refill(cfg);   // thành tựu mới: hồi một lần bảo vệ chuỗi
                // lần kiểm tra đầu (vừa mở app): ghi nhận lặng lẽ những gì đã đạt từ trước, không ăn mừng dồn dập
                if (achPrimed) { Celebrate(a); NotifySettings(); return; } // mỗi lần một cái
            }
            if (!achPrimed) { achPrimed = true; cfg.Save(); NotifySettings(); }
        }

        void Celebrate(AchDef a)
        {
            cfg.Save();
            Say(L.T("Thành tựu: ", "Achievement: ") + a.Name, 4f, Gfx.C("FFD84A"));
            if (cfg.Sound) KeySound.Ding(1);
            SetMood(Ex("ach", MiniCat.FaceExcited), 1.5f);
            float cx = pngIdle == null ? MiniCat.Head(catX, CatY, catFacing).X : 150, cy = pngIdle == null ? CatY - 40 : 80;
            if (!lowPower)
                for (int i = 0; i < 18; i++)
                {
                    double ang = -Math.PI / 2 + (rng.NextDouble() - 0.5) * 2.6;
                    float sp = 90 + (float)rng.NextDouble() * 90;
                    fxs.Add(new Fx { Kind = 5, X = cx, Y = cy, Life = 1.1f, Size = 2.5f + (float)rng.NextDouble() * 1.5f, Spin = (float)rng.NextDouble() * 6,
                        VX = (float)Math.Cos(ang) * sp, VY = (float)Math.Sin(ang) * sp, Col = Gfx.Hsv((float)rng.NextDouble(), 0.6f, 1f) });
                }
            if (a.Reward.Length > 0)
                try
                {
                    Balloon("ach", 6000, (Array.IndexOf(CatAcc.BodyIds, a.Reward) >= 0 ? L.T("Mở khoá trang phục: ", "Unlocked outfit: ") : L.T("Mở khoá phụ kiện: ", "Unlocked: ")) + CatAcc.Name(a.Reward),
                        L.T("Thành tựu \"" + a.Name + "\". Thử cho mèo trong Cài đặt › Mèo.", "Achievement \"" + a.Name + "\". Try it on in Settings › Cat."), ToolTipIcon.Info);
                }
                catch { }
        }

        // =============== Thẻ tổng kết tuần ===============
        public void ExportWeekCard(IWin32Window owner)
        {
            using (var dlg = new SaveFileDialog
            {
                Filter = "PNG (*.png)|*.png", FileName = "MeoGoPhim-tuan-" + DateTime.Today.ToString("yyyy-MM-dd") + ".png",
                Title = L.T("Lưu thẻ tổng kết tuần", "Save weekly summary card")
            })
            {
                if (dlg.ShowDialog(owner) != DialogResult.OK) return;
                try
                {
                    using (var bmp = RenderWeekCard()) bmp.Save(dlg.FileName, System.Drawing.Imaging.ImageFormat.Png);
                    Process.Start("explorer.exe", "/select,\"" + dlg.FileName + "\"");
                }
                catch (Exception ex)
                {
                    MessageBox.Show(owner, L.T("Không lưu được ảnh: ", "Couldn't save the image: ") + ex.Message, L.T("Mèo Gõ Phím", "Typing Cat"),
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        public Bitmap RenderWeekCard()
        {
            const int CW = 1200, CH = 675;
            var bmp = new Bitmap(CW, CH);
            var counts = DailyCounts();
            var days = new DateTime[7]; var vals = new int[7];
            long total = 0; int best = 0, bestIdx = 0, active = 0, goalDays = 0, bestWpm = 0;
            for (int i = 0; i < 7; i++)
            {
                days[i] = DateTime.Today.AddDays(i - 6);
                string key = days[i].ToString("yyyy-MM-dd");
                int v; counts.TryGetValue(key, out v); vals[i] = v;
                total += v; if (v > 0) active++;
                if (v > best) { best = v; bestIdx = i; }
                if (cfg.Goal > 0 && v >= cfg.Goal) goalDays++;
                bestWpm = Math.Max(bestWpm, WpmBestOn(key));
            }
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                using (var bg = new LinearGradientBrush(new Rectangle(0, 0, CW, CH), Gfx.C("2B2F4A"), Gfx.C("4A3157"), 30f)) g.FillRectangle(bg, 0, 0, CW, CH);
                using (var glow = new SolidBrush(Color.FromArgb(28, 255, 255, 255))) { g.FillEllipse(glow, -120, 330, 520, 520); g.FillEllipse(glow, 900, -180, 420, 420); }

                // cảnh mèo bên trái
                using (var card = Gfx.RR(40, 40, 440, 595, 28))
                using (var b = new SolidBrush(Color.FromArgb(36, 255, 255, 255))) g.FillPath(b, card);
                var keepSay = sayT; sayT = 0; var keepWpm = wpmAlpha; wpmAlpha = 0;
                try
                {
                    // cắt sát bàn phím + mèo cho to, rõ
                    var src = new RectangleF(KX - 46, KY - 92, KW + 62, KH + 112);
                    float s = Math.Min(400 / src.Width, 380 / src.Height);
                    var gs = g.Save();
                    g.TranslateTransform(60 + (400 - src.Width * s) / 2, 160 + (380 - src.Height * s) / 2);
                    g.ScaleTransform(s, s);
                    g.TranslateTransform(-src.X, -src.Y);
                    DrawScene(g);
                    g.Restore(gs);
                }
                catch { }
                sayT = keepSay; wpmAlpha = keepWpm;
                using (var f = AppFonts.Std(20f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (var b = new SolidBrush(Color.FromArgb(220, 255, 255, 255)))
                using (var fmt = new StringFormat { Alignment = StringAlignment.Center })
                    g.DrawString(cfg.PetName.Length > 0 ? cfg.PetName : L.T("Mèo Gõ Phím", "Typing Cat"), f, b, new RectangleF(40, 96, 440, 40), fmt);

                int got = 0; foreach (var a in Achs) if (HasAch(a.Id)) got++;
                using (var f = AppFonts.Std(18f, FontStyle.Regular, GraphicsUnit.Pixel))
                using (var b = new SolidBrush(Color.FromArgb(190, 255, 255, 255)))
                using (var fmt = new StringFormat { Alignment = StringAlignment.Center })
                    g.DrawString(L.T("Tổng cộng " + L.N((int)Math.Min(int.MaxValue, LifetimeKeys)) + " phím\n" + got + "/" + Achs.Length + " thành tựu",
                        "All time " + L.N((int)Math.Min(int.MaxValue, LifetimeKeys)) + " keys\n" + got + "/" + Achs.Length + " achievements"), f, b, new RectangleF(40, 540, 440, 60), fmt);
                // tiêu đề
                float X = 520;
                using (var f = AppFonts.Std(44f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (var b = new SolidBrush(Color.White))
                    g.DrawString(L.T("Tuần gõ phím của bạn", "Your typing week"), f, b, X, 44);
                using (var f = AppFonts.Std(22f, FontStyle.Regular, GraphicsUnit.Pixel))
                using (var b = new SolidBrush(Color.FromArgb(190, 255, 255, 255)))
                    g.DrawString(days[0].ToString("dd/MM") + " – " + days[6].ToString("dd/MM/yyyy"), f, b, X + 2, 104);

                // các ô số liệu
                string[] labels = { L.T("Cả tuần", "This week"), L.T("Trung bình/ngày", "Daily average"), L.T("Ngày nhiều nhất", "Best day"),
                    bestWpm > 0 ? L.T("Nhanh nhất", "Top speed") : L.T("Ngày có gõ", "Active days") };
                string[] values = { L.N((int)Math.Min(int.MaxValue, total)), L.N((int)(total / 7)), best > 0 ? L.N(best) : "–",
                    bestWpm > 0 ? bestWpm + " WPM" : active + "/7" };
                string[] subs = { L.T("phím", "keys"), L.T("phím", "keys"), best > 0 ? DayName(days[bestIdx]) : "",
                    bestWpm > 0 ? L.T("từ/phút", "words/min") : (cfg.Goal > 0 ? L.T("đạt mục tiêu " + goalDays + " ngày", "goal met " + goalDays + " days") : "") };
                Color[] accents = { Gfx.C("FFD84A"), Gfx.C("9AD0FF"), Gfx.C("FF9EC0"), Gfx.C("9AE6B4") };
                for (int i = 0; i < 4; i++)
                {
                    float tx = X + i * 162, ty = 160, tw = 150, th = 132;
                    using (var p = Gfx.RR(tx, ty, tw, th, 18)) using (var b = new SolidBrush(Color.FromArgb(34, 255, 255, 255))) g.FillPath(b, p);
                    using (var b = new SolidBrush(accents[i])) using (var p = Gfx.RR(tx + 16, ty + 16, 26, 5, 2.5f)) g.FillPath(b, p);
                    using (var f = AppFonts.Std(15f, FontStyle.Regular, GraphicsUnit.Pixel))
                    using (var b = new SolidBrush(Color.FromArgb(200, 255, 255, 255))) g.DrawString(labels[i], f, b, tx + 14, ty + 28);
                    float vs = values[i].Length > 7 ? 26f : 32f;
                    using (var f = AppFonts.Std(vs, FontStyle.Bold, GraphicsUnit.Pixel))
                    using (var b = new SolidBrush(Color.White)) g.DrawString(values[i], f, b, tx + 12, ty + 52);
                    using (var f = AppFonts.Std(14f, FontStyle.Regular, GraphicsUnit.Pixel))
                    using (var b = new SolidBrush(Color.FromArgb(170, 255, 255, 255))) g.DrawString(subs[i], f, b, new RectangleF(tx + 14, ty + 98, tw - 20, 22));
                }

                // biểu đồ cột 7 ngày
                float cx0 = X, cy0 = 318, cw = 636, ch = 236;
                using (var p = Gfx.RR(cx0, cy0, cw, ch + 60, 20)) using (var b = new SolidBrush(Color.FromArgb(26, 255, 255, 255))) g.FillPath(b, p);
                int max = Math.Max(1, best);
                if (cfg.Goal > 0) max = Math.Max(max, cfg.Goal);
                float barW = 56, gap = (cw - 40 - 7 * barW) / 6, baseY = cy0 + ch + 6, topY = cy0 + 40;
                if (cfg.Goal > 0)
                {
                    float gy = baseY - (baseY - topY) * cfg.Goal / (float)max;
                    using (var pen = new Pen(Color.FromArgb(120, 255, 216, 74), 2f) { DashStyle = DashStyle.Dash }) g.DrawLine(pen, cx0 + 16, gy, cx0 + cw - 16, gy);
                }
                for (int i = 0; i < 7; i++)
                {
                    float bx = cx0 + 20 + i * (barW + gap);
                    float bh = Math.Max(vals[i] > 0 ? 6 : 3, (baseY - topY) * vals[i] / (float)max);
                    Color bc = i == 6 ? Gfx.C("FFD84A") : i == bestIdx && best > 0 ? Gfx.C("FF9EC0") : Gfx.C("9AD0FF");
                    using (var p = Gfx.RR(bx, baseY - bh, barW, bh, Math.Min(10, bh / 2)))
                    using (var b = new SolidBrush(vals[i] > 0 ? bc : Color.FromArgb(60, 255, 255, 255))) g.FillPath(b, p);
                    using (var fmt = new StringFormat { Alignment = StringAlignment.Center })
                    {
                        if (vals[i] > 0)
                            using (var f = AppFonts.Std(14f, FontStyle.Bold, GraphicsUnit.Pixel))
                            using (var b = new SolidBrush(Color.FromArgb(230, 255, 255, 255)))
                                g.DrawString(Short(vals[i]), f, b, new RectangleF(bx - 20, baseY - bh - 22, barW + 40, 20), fmt);
                        using (var f = AppFonts.Std(15f, FontStyle.Regular, GraphicsUnit.Pixel))
                        using (var b = new SolidBrush(Color.FromArgb(200, 255, 255, 255)))
                            g.DrawString(DayShort(days[i]), f, b, new RectangleF(bx - 20, baseY + 10, barW + 40, 22), fmt);
                    }
                }
                using (var f = AppFonts.Std(15f, FontStyle.Regular, GraphicsUnit.Pixel))
                using (var b = new SolidBrush(Color.FromArgb(150, 255, 255, 255)))
                    g.DrawString(L.T("Mèo Gõ Phím · github.com/nameisminh/CATtypingkeyboardtracking", "Typing Cat · github.com/nameisminh/CATtypingkeyboardtracking"), f, b, X, CH - 34);
            }
            return bmp;
        }

        static string Short(int v) { return v >= 10000 ? (v / 1000) + "k" : v >= 1000 ? (v / 1000.0).ToString("0.#") + "k" : v.ToString(); }
        static string DayShort(DateTime d)
        {
            if (L.En) return d.ToString("ddd", System.Globalization.CultureInfo.InvariantCulture);
            return d.DayOfWeek == DayOfWeek.Sunday ? "CN" : "T" + ((int)d.DayOfWeek + 1);
        }
        static string DayName(DateTime d)
        {
            if (L.En) return d.ToString("dddd, MMM d", System.Globalization.CultureInfo.InvariantCulture);
            return (d.DayOfWeek == DayOfWeek.Sunday ? "Chủ nhật" : "Thứ " + ((int)d.DayOfWeek + 1)) + ", " + d.ToString("dd/MM");
        }

        // ---------- Biểu cảm theo sự kiện (tuỳ chỉnh được) ----------
        // Mỗi sự kiện có mặt mặc định; người dùng có thể đổi sang mặt khác, "Ngẫu nhiên" (-2) hoặc "Không đổi mặt" (-1).
        public static readonly string[] ExprIds = { "lclick", "dblclick", "rclick", "mclick", "scroll", "scrollfast", "chase", "save", "copy", "undo", "esc", "enter",
            "laugh", "cry", "backspace", "backlong", "fast", "combo", "lift", "land", "wake", "shake", "yawn", "goal", "feed", "nofish", "yarn", "ach", "break" };
        public const int ExprOff = -1, ExprRandom = -2;
        static readonly int[] RandomFaces = { MiniCat.FaceHappy, MiniCat.FaceWink, MiniCat.FaceExcited, MiniCat.FaceSmug, MiniCat.FaceLaugh, MiniCat.FaceLove, MiniCat.FaceCool, MiniCat.FaceShy };

        public static string ExprName(string id)
        {
            switch (id)
            {
                case "lclick": return L.T("Bấm chuột trái", "Left click");
                case "dblclick": return L.T("Bấm đúp chuột", "Double click");
                case "rclick": return L.T("Bấm chuột phải", "Right click");
                case "mclick": return L.T("Bấm nút giữa", "Middle click");
                case "scroll": return L.T("Cuộn chuột", "Scroll");
                case "scrollfast": return L.T("Cuộn liên tục", "Scrolling a lot");
                case "chase": return L.T("Rê chuột thật nhanh", "Fast mouse moves");
                case "save": return L.T("Ctrl + S (lưu)", "Ctrl + S (save)");
                case "copy": return L.T("Ctrl + C / V", "Ctrl + C / V");
                case "undo": return L.T("Ctrl + Z (hoàn tác)", "Ctrl + Z (undo)");
                case "esc": return L.T("Phím Esc", "Esc key");
                case "enter": return L.T("Enter sau dòng dài", "Enter after a long line");
                case "laugh": return L.T("Gõ haha, hihi, lol…", "Typing haha, lol…");
                case "cry": return L.T("Gõ huhu, hic…", "Typing huhu, T_T…");
                case "backspace": return L.T("Xoá liên tục", "Backspacing");
                case "backlong": return L.T("Xoá rất nhiều", "Deleting a lot");
                case "fast": return L.T("Gõ nhanh", "Typing fast");
                case "combo": return L.T("Đạt mốc combo", "Combo milestone");
                case "lift": return L.T("Bị nhấc lên", "Picked up");
                case "land": return L.T("Được thả xuống", "Put down");
                case "wake": return L.T("Bị đánh thức", "Woken up");
                case "shake": return L.T("Lắc chuột mạnh", "Mouse shaken");
                case "yawn": return L.T("Buồn ngủ, ngáp", "Sleepy yawn");
                case "goal": return L.T("Đạt mục tiêu ngày", "Daily goal reached");
                case "feed": return L.T("Được cho ăn", "Fed a fish");
                case "nofish": return L.T("Chưa có cá", "No fish yet");
                case "yarn": return L.T("Vờn cuộn len", "Playing with yarn");
                case "ach": return L.T("Mở thành tựu", "Achievement");
                case "break": return L.T("Nhắc nghỉ mắt", "Eye-break reminder");
                default: return id;
            }
        }

        // Mặt mặc định của từng sự kiện (để hiện trong Cài đặt)
        public static int ExprDefault(string id)
        {
            switch (id)
            {
                case "lclick": return ExprRandom;
                case "dblclick": case "laugh": return MiniCat.FaceLaugh;
                case "rclick": case "lift": case "wake": case "esc": return MiniCat.FaceSurprised;
                case "mclick": return MiniCat.FaceCool;
                case "scroll": return MiniCat.FaceCurious;
                case "scrollfast": case "shake": return MiniCat.FaceDizzy;
                case "save": case "enter": return MiniCat.FaceSmug;
                case "copy": return MiniCat.FaceWink;
                case "undo": case "backspace": return MiniCat.FaceNervous;
                case "cry": case "backlong": return MiniCat.FaceCry;
                case "land": case "feed": return MiniCat.FaceHappy;
                case "yawn": case "break": return MiniCat.FaceYawn;
                case "goal": return MiniCat.FaceLove;
                case "nofish": return MiniCat.FaceSad;
                default: return MiniCat.FaceExcited; // chase, fast, combo, yarn, ach
            }
        }

        public static string FaceName(int f)
        {
            switch (f)
            {
                case ExprOff: return L.T("Không đổi mặt", "No change");
                case ExprRandom: return L.T("Ngẫu nhiên", "Random");
                case MiniCat.FaceNormal: return L.T("Bình thường", "Normal");
                case MiniCat.FaceBlink: return L.T("Chớp mắt", "Blink");
                case MiniCat.FaceHappy: return L.T("Vui", "Happy");
                case MiniCat.FaceAngry: return L.T("Dỗi", "Grumpy");
                case MiniCat.FaceJudge: return L.T("Khinh khỉnh", "Judging");
                case MiniCat.FaceSleepy: return L.T("Lim dim", "Sleepy");
                case MiniCat.FaceSleep: return L.T("Ngủ", "Asleep");
                case MiniCat.FaceExcited: return L.T("Phấn khích", "Excited");
                case MiniCat.FaceSurprised: return L.T("Ngạc nhiên", "Surprised");
                case MiniCat.FaceNervous: return L.T("Toát mồ hôi", "Nervous");
                case MiniCat.FaceLove: return L.T("Mắt trái tim", "In love");
                case MiniCat.FaceDizzy: return L.T("Chóng mặt", "Dizzy");
                case MiniCat.FaceSmug: return L.T("Đắc ý", "Smug");
                case MiniCat.FaceWink: return L.T("Nháy mắt", "Wink");
                case MiniCat.FaceCurious: return L.T("Tò mò", "Curious");
                case MiniCat.FaceSad: return L.T("Buồn", "Sad");
                case MiniCat.FaceLaugh: return L.T("Cười tít", "Laughing");
                case MiniCat.FaceCry: return L.T("Khóc", "Crying");
                case MiniCat.FaceShy: return L.T("Ngại", "Shy");
                case MiniCat.FaceCool: return L.T("Ngầu", "Cool");
                case MiniCat.FaceYawn: return L.T("Ngáp", "Yawn");
                case MiniCat.FaceFocus: return L.T("Tập trung", "Focused");
                case MiniCat.FaceRelax: return L.T("Thư giãn", "Relaxed");
                default: return "?";
            }
        }

        string faceMapKey; Dictionary<string, int> faceMap = new Dictionary<string, int>();
        Dictionary<string, int> FaceMap()
        {
            if (faceMapKey != cfg.Faces)
            {
                faceMapKey = cfg.Faces; faceMap = new Dictionary<string, int>();
                foreach (var part in (cfg.Faces ?? "").Split(';'))
                {
                    int i = part.IndexOf(':'), v;
                    if (i > 0 && int.TryParse(part.Substring(i + 1), out v) && v >= ExprRandom && v < MiniCat.FaceCount) faceMap[part.Substring(0, i)] = v;
                }
            }
            return faceMap;
        }

        // Mặt cho một sự kiện: -1 = không đổi mặt (SetMood bỏ qua)
        int Ex(string id, int def)
        {
            if (!cfg.ExprOn) return ExprOff;
            int v;
            if (!FaceMap().TryGetValue(id, out v)) return def;
            return v == ExprRandom ? RandomFaces[rng.Next(RandomFaces.Length)] : v;
        }

        // Mặt người dùng chọn cho sự kiện; null = đang dùng mặc định
        public int? ExprChoice(string id) { int v; return FaceMap().TryGetValue(id, out v) ? (int?)v : null; }

        public void SetExpr(string id, int? face)
        {
            var m = new Dictionary<string, int>(FaceMap());
            if (face == null) m.Remove(id); else m[id] = face.Value;
            var parts = new List<string>();
            foreach (var e in ExprIds) { int v; if (m.TryGetValue(e, out v)) parts.Add(e + ":" + v); }
            cfg.Faces = string.Join(";", parts.ToArray());
            cfg.Save(); NotifySettings();
            int show = face != null ? face.Value : ExprDefault(id);
            if (show >= 0) { mood = show; moodT = 2f; pawMood = false; } // cho xem thử ngay trên mèo
        }
        public void ResetExpr() { cfg.Faces = ""; cfg.Save(); NotifySettings(); }
        public void SetExprOn(bool on) { cfg.ExprOn = on; cfg.Save(); NotifySettings(); }

        // Ảnh đầu mèo hiện tại với biểu cảm f (cho ô chọn trong Cài đặt)
        public Bitmap FaceImage(int f, int size)
        {
            var lk = CatColors.Find(cfg.CatCol) ?? CatColors.Custom(cfg.CFur, cfg.CStripe);
            return MiniCat.Icon(lk, size, null, false, f < 0 ? MiniCat.FaceNormal : f);
        }
    }
}
