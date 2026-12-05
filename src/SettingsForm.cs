// Cửa sổ Cài đặt của Mèo Gõ Phím: giao diện, gõ phím, hệ thống và thống kê số phím từng ngày.
// Mọi thay đổi áp dụng ngay cho chú mèo, không cần bấm Lưu.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace MeoGoPhim
{
    // ================= Cửa sổ Cài đặt =================
    partial class SettingsForm : Form
    {
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int val, int size);
        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] static extern int SetWindowTheme(IntPtr h, string app, string id);
        [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);
        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, IntPtr l);
        [DllImport("user32.dll", EntryPoint = "SendMessageW", CharSet = CharSet.Unicode)] static extern IntPtr SendMessageStr(IntPtr h, int msg, IntPtr w, string l);

        public const int PageOverview = 0, PageCharacter = 1, PageWindow = 2, PageKeyboard = 3, PageSound = 4, PageEffects = 5, PagePlay = 6, PageStats = 7, PageGeneral = 8;
        const int LogicalW = 860, LogicalH = 660;
        int SideW { get { return welcome ? 300 : 210; } }   // màn hình chào mừng: cột trái rộng hơn để xem mèo cho rõ

        // Tên + biểu tượng (Segoe MDL2) của từng trang, dùng chung cho thanh bên và tìm kiếm
        static string[] PageNames()
        {
            return new[] { L.T("Tổng quan", "Overview"), L.T("Mèo", "Cat"), L.T("Hiển thị", "Display"), L.T("Bàn phím & chuột", "Keyboard & mouse"), L.T("Âm thanh", "Sound"),
                L.T("Hiệu ứng", "Effects"), L.T("Chơi với mèo", "Play"), L.T("Thống kê & thành tựu", "Stats & achievements"), L.T("Chung", "General") };
        }
        static readonly string[] PageGlyphs = { "", "", "", "", "", "", "", "", "" };
        readonly CatForm cat;
        readonly List<Action> syncers = new List<Action>();
        readonly List<Action> statsLive = new List<Action>();   // thành tựu, WPM: cập nhật mỗi giây khi đang mở trang Thống kê
        readonly List<Action> imageJobs = new List<Action>();   // vẽ lại ảnh xem trước khi ngoại hình đổi
        readonly Timer liveTimer = new Timer { Interval = 1000 };
        Font fTitle, fH, fBody, fBodyBold, fSmall, fSmallBold, fBig, fTile, fTileSub;
        NavList nav;
        Panel[] pages;
        Panel results;          // trang kết quả tìm kiếm
        Label resHead; readonly List<CardPanel> resCards = new List<CardPanel>();   // dùng lại giữa các lần tìm
        TextBox searchBox;
        readonly List<SearchHit> hits = new List<SearchHit>();
        readonly Timer flashTimer = new Timer { Interval = 30 };
        CardPanel flashCard;

        class SearchHit { public int Page; public Control Target; public string Title, Where, Hay, Key, F, FT; } // Key: một lựa chọn trong thanh thả xuống
        int page;
        bool builtEn;
        IntPtr hIcon = IntPtr.Zero;
        string lookKey;

        // thống kê
        Label stToday, stTotal, stAvg, stBest, stBestCap;
        DayChart chart;
        ListView list;
        int range = 30, listMax = 1, listCount = -1;
        string statsKey = "";

        // Chế độ chào mừng: hướng dẫn chỉnh trước vài bước khi vừa cài app
        readonly bool welcome;
        int step;
        Panel bar;
        public bool Welcome { get { return welcome; } }

        public SettingsForm(CatForm cat, int startPage, bool welcome = false)
        {
            this.cat = cat;
            this.welcome = welcome;
            if (welcome) { step = Math.Max(0, Math.Min(4, startPage)); startPage = 0; }
            page = Math.Max(0, Math.Min(PageGeneral, startPage));
            UI.Dpi = cat.DpiScale;
            UI.Apply(cat.LightTheme, cat.UiTheme == "web");
            MakeFonts();

            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = UI.Bg;
            ForeColor = UI.Text;
            Font = fBody;
            ClientSize = new Size(UI.D(welcome ? 940 : LogicalW), UI.D(LogicalH));
            KeyPreview = true;

            BuildAll();
            liveTimer.Tick += delegate { if ((page == PageStats || page == PageOverview) && !welcome) { RefreshStats(false); foreach (var a in statsLive) a(); } };
            liveTimer.Start();
            flashTimer.Tick += delegate
            {
                if (flashCard == null || flashCard.IsDisposed) { flashTimer.Stop(); return; }
                flashCard.Flash -= 0.025f;
                if (flashCard.Flash <= 0) { flashCard.Flash = 0; flashTimer.Stop(); }
                flashCard.Invalidate();
            };
        }

        void MakeFonts()
        {
            fTitle = UI.Display(20f); fH = UI.Display(11.5f); fBody = UI.Body(9.75f); fBodyBold = UI.Semi(9.75f);
            fSmall = UI.Body(8.75f); fSmallBold = UI.Semi(8.5f); fBig = UI.Display(18f);
            fTile = UI.Semi(9f); fTileSub = UI.Body(8.25f);
        }

        // Đổi phông của app: tạo lại phông rồi dựng lại cả cửa sổ (sau khi sự kiện bấm hiện tại xong)
        public void ApplyUiFont()
        {
            MakeFonts();
            Font = fBody;
            if (IsHandleCreated) BeginInvoke((Action)BuildAll); else BuildAll();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyTitleBar();
        }

        void ApplyTitleBar()
        {
            int on = UI.Light ? 0 : 1; // thanh tiêu đề tối / sáng (Windows 10 1809+ / 11)
            try { if (DwmSetWindowAttribute(Handle, 20, ref on, 4) != 0) DwmSetWindowAttribute(Handle, 19, ref on, 4); } catch { }
        }

        static string ScrollTheme { get { return UI.Light ? "Explorer" : "DarkMode_Explorer"; } }

        // Đổi sáng / tối: đổi bảng màu rồi dựng lại toàn bộ cửa sổ (sau khi sự kiện bấm hiện tại xong)
        public void ApplyTheme()
        {
            UI.Apply(cat.LightTheme, cat.UiTheme == "web");
            BackColor = UI.Bg; ForeColor = UI.Text;
            if (IsHandleCreated) { ApplyTitleBar(); BeginInvoke((Action)BuildAll); } else BuildAll();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == System.Windows.Forms.Keys.F && e.Control && searchBox != null) { searchBox.Focus(); searchBox.SelectAll(); e.Handled = true; e.SuppressKeyPress = true; return; }
            if (e.KeyCode == System.Windows.Forms.Keys.Escape)
            {
                if (searchBox != null && searchBox.Text.Length > 0) { searchBox.Text = ""; e.Handled = true; e.SuppressKeyPress = true; return; }
                Close();
            }
            base.OnKeyDown(e);
        }

        protected override void OnActivated(EventArgs e) { base.OnActivated(e); Sync(); }
        protected override void OnDeactivate(EventArgs e) { if (peekOn != null || peekWant != null) EndPeek(); base.OnDeactivate(e); }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            EndPeek();
            if (peekPop != null) peekPop.Dispose();
            if (peekTimer != null) peekTimer.Dispose();
            liveTimer.Stop();
            liveTimer.Dispose();
            flashTimer.Stop();
            flashTimer.Dispose();
            if (welcome) cat.FinishWelcome();
            base.OnFormClosed(e);
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
            {
                helpTip.Dispose();
                foreach (var f in new[] { fTitle, fH, fBody, fBodyBold, fSmall, fSmallBold, fBig, fTile, fTileSub }) f.Dispose();
                if (hIcon != IntPtr.Zero) { DestroyIcon(hIcon); hIcon = IntPtr.Zero; }
                foreach (var f in fontPreview.Values) if (f != null) f.Dispose();
                // Chương trình trợ năng / bộ gõ (UI Automation) có thể còn giữ cửa sổ đã đóng một lúc lâu:
                // buông hết các trang, danh sách, ảnh để cửa sổ bị giữ lại chỉ còn cái vỏ rỗng.
                fontPreview.Clear(); folds.Clear(); foldOf.Clear(); peekKind.Clear(); dropInfo.Clear();
                syncers.Clear(); statsLive.Clear(); imageJobs.Clear(); hits.Clear(); resCards.Clear();
                pages = null; results = null; resHead = null; flashCard = null; list = null; bar = null; gridPage = null;
            }
        }

        // Cập nhật mọi control theo trạng thái hiện tại của nhân vật
        public void Sync()
        {
            if (IsDisposed) return;
            if (L.En != builtEn)
            {
                // đổi ngôn ngữ: dựng lại toàn bộ sau khi sự kiện click hiện tại xong
                if (IsHandleCreated) BeginInvoke((Action)BuildAll); else BuildAll();
                return;
            }
            foreach (var a in syncers) a();
            if (page == PageStats) RefreshStats(true);
        }

        // Mở Chung › Menu chuột phải (từ nút "Tuỳ chỉnh menu này…" trong menu chuột phải)
        Label menuSection;
        public void ShowMenuEditor()
        {
            if (welcome || menuSection == null || menuSection.IsDisposed) { ShowPage(PageGeneral); return; }
            GoTo(new SearchHit { Page = PageGeneral, Target = menuSection });
        }

        public void ScrollCurrent(int y) { pages[welcome ? step : page].AutoScrollPosition = new Point(0, y); }

        public void ShowPage(int i)
        {
            if (welcome) { ShowStep(step); return; }
            page = Math.Max(0, Math.Min(pages.Length - 1, i));
            nav.Selected = page;
            if (results != null) results.Visible = false;
            for (int k = 0; k < pages.Length; k++) pages[k].Visible = k == page;
            if (page == PageStats) RefreshStats(true);
        }

        string LookKey()
        {
            var c = cat.Cfg;
            return string.Join("|", new object[] { c.KbStyleId, c.Layout, c.CatCol, c.CFur, c.CStripe,
                c.KBody, c.KCap, c.KAccent, c.KPress, c.KMouse, c.KGlow, c.KTexture, c.KMouseShape, c.KFade, c.Png1, c.AccHead, c.AccNeck, c.AccFace, c.AccBody, c.AccHeadCol, c.AccNeckCol, c.AccFaceCol, c.AccBodyCol, c.AccBodyNum, c.AccFx, c.MShape, c.MCol, c.MLight, c.MWire, c.Paint, c.CEyeStyle, c.CShape, c.CEars, c.KArt, c.KArtZoom, c.KArtX, c.KArtY, c.KArtAlpha, c.KArtBody });
        }

        Bitmap CurrentHead(int size) { return cat.AppImage(size); }

        // ---------- Dựng giao diện ----------
        void BuildAll()
        {
            if (IsDisposed) return;
            SuspendLayout();
            if (peekOn != null) EndPeek();
            peekWant = null; peekKind.Clear();
            var old = new List<Control>();
            foreach (Control c in Controls) old.Add(c);
            Controls.Clear();
            foreach (var c in old) c.Dispose();
            syncers.Clear(); statsLive.Clear();
            folds.Clear(); foldOf.Clear(); lastSection = null;
            if (openFolds.Count == 0 && cat.Cfg.OpenGroups.Length > 0) openFolds.UnionWith(cat.Cfg.OpenGroups.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
            LivePreview.LoadView(cat.Cfg.Preview3D, cat.Cfg.PreviewSpin, cat.SetPreviewView);
            imageJobs.Clear(); dropInfo.Clear();
            lookKey = null;
            builtEn = L.En;
            statsKey = ""; listCount = -1;
            Text = L.T("Cài đặt · Mèo Gõ Phím", "Settings · Typing Cat");
            if (welcome) { BuildWelcome(); ResumeLayout(); return; }

            int sideW = UI.D(SideW);
            var side = new Panel { Bounds = new Rectangle(0, 0, sideW, ClientSize.Height), BackColor = UI.Side };
            var content = new Panel { Bounds = new Rectangle(sideW, 0, ClientSize.Width - sideW, ClientSize.Height), BackColor = UI.Bg };
            Controls.Add(side);
            Controls.Add(content);

            // đầu cột trái: khung xem trước sống + tên app
            var preview = new LivePreview(cat.DrawPreview) { Bounds = new Rectangle(UI.D(14), UI.D(14), sideW - UI.D(28), UI.D(150)) };
            side.Controls.Add(preview);
            var appName = AddLabel(side, L.T("Mèo Gõ Phím", "Typing Cat"), fH, UI.Text, UI.D(20), UI.D(172), sideW - UI.D(28));
            appName.AutoEllipsis = true;
            // "v3.4 · bởi nameisminh": bấm vào mở mã nguồn trên GitHub
            var byLine = AddLabel(side, "v" + Assembly.GetExecutingAssembly().GetName().Version.ToString(2) + " · " + L.T("bởi ", "by ") + CatForm.Author, fSmall, UI.Sub, UI.D(21), UI.D(196));
            byLine.Cursor = Cursors.Hand;
            helpTip.SetToolTip(byLine, L.T("Mở mã nguồn trên GitHub", "Open the source code on GitHub") + "\n" + CatForm.RepoUrl);
            var fLink = new Font(fSmall, FontStyle.Underline);
            byLine.Disposed += delegate { fLink.Dispose(); };
            byLine.MouseEnter += delegate { byLine.ForeColor = UI.Accent; byLine.Font = fLink; };
            byLine.MouseLeave += delegate { byLine.ForeColor = UI.Sub; byLine.Font = fSmall; };
            byLine.Click += delegate { try { Process.Start(CatForm.RepoUrl); } catch { } };
            imageJobs.Add(delegate { SetWindowIcon(); });
            syncers.Add(delegate { appName.Text = cat.Cfg.PetName.Length > 0 ? cat.Cfg.PetName : L.T("Mèo Gõ Phím", "Typing Cat"); });

            nav = new NavList(PageNames(), PageGlyphs, fBody) { ItemH = UI.D(36) };
            BuildSearchBox(side, sideW);
            nav.Bounds = new Rectangle(0, UI.D(266), sideW, nav.Height);
            nav.SelectedChanged += delegate { ShowPage(nav.Selected); };
            side.Controls.Add(nav);

            // công tắc "Hiện giải thích": mặc định gọn, chỉ tiêu đề; trỏ vào ⓘ để đọc giải thích
            var helpT = MakeToggle(delegate { return cat.Cfg.ShowHelp; }, delegate(bool on) { if (on != cat.Cfg.ShowHelp) { cat.SetShowHelp(on); BeginInvoke((Action)BuildAll); } });
            helpT.Location = new Point(sideW - UI.D(18) - helpT.Width, ClientSize.Height - helpT.Height - UI.D(16));
            side.Controls.Add(helpT);
            var helpL = AddLabel(side, L.T("Hiện giải thích", "Show explanations"), fSmall, UI.Sub, UI.D(20), 0);
            helpL.Top = helpT.Top + (helpT.Height - helpL.Height) / 2;

            gridRows = false;
            var pOverview = BuildOverview(); var pCharacter = BuildCharacter();
            gridRows = true; // từ trang Bàn phím trở xuống: công tắc xếp thành thẻ 2 cột như trang Tổng quan
            var pKeyboard = BuildKeyboard(); var pSound = BuildSound(); var pEffects = BuildEffects(); var pPlay = BuildPlay();
            var pStats = BuildStats(); var pWindow = BuildWindow(); var pGeneral = BuildGeneral();
            gridRows = false;
            pages = new[] { pOverview, pCharacter, pWindow, pKeyboard, pSound, pEffects, pPlay, pStats, pGeneral };
            foreach (var p in pages)
            {
                p.Bounds = new Rectangle(0, 0, content.Width, content.Height);
                p.Visible = false;
                content.Controls.Add(p);
            }
            results = new Panel { BackColor = UI.Bg, AutoScroll = true, Bounds = new Rectangle(0, 0, content.Width, content.Height), Visible = false };
            results.HandleCreated += delegate { try { SetWindowTheme(results.Handle, ScrollTheme, null); } catch { } };
            content.Controls.Add(results);
            BuildIndex();
            // ảnh xem trước chỉ vẽ lại khi ngoại hình thật sự đổi
            syncers.Insert(0, delegate
            {
                string k = LookKey();
                if (k == lookKey) return;
                lookKey = k;
                foreach (var j in imageJobs) j();
            });
            foreach (var a in syncers) a();
            ShowPage(page);
            ResumeLayout();
        }

        // ---------- Màn hình chào mừng (lần đầu chạy) ----------
        // Cột trái rộng: mèo xem trước thật to (đổi gì là thấy ngay), danh sách bước và một mẹo nhỏ cho bước hiện tại.
        Label stepTip;

        static string[] WelcomeSteps()
        {
            return new[] { L.T("Chào mừng", "Welcome"), L.T("Chọn mèo", "Pick a cat"), L.T("Bàn phím", "Keyboard"),
                L.T("Phong cách", "Style"), L.T("Hoàn tất", "Finish") };
        }

        static string WelcomeTip(int i)
        {
            switch (i)
            {
                case 0: return L.T("Thử gõ vài phím ngay bây giờ: mèo trong khung phía trên sẽ chạy theo.", "Type a few keys now: the cat above runs along.");
                case 1: return L.T("Không biết chọn bé nào? Bấm Bốc thăm, không ưng thì bấm tiếp.", "Can't decide? Hit Random, and again if you don't like it.");
                case 2: return L.T("Bàn phím chỉ để trang trí, chọn kiểu bạn thấy đẹp là được.", "The keyboard is just for looks; pick the one you like.");
                case 3: return L.T("Chọn một kiểu có sẵn trước, sau này tinh chỉnh từng thứ trong Cài đặt.", "Start from a preset; fine-tune each piece later in Settings.");
                default: return L.T("Chuột phải vào mèo bất cứ lúc nào để mở menu và Cài đặt.", "Right-click the cat anytime for the menu and Settings.");
            }
        }

        void BuildWelcome()
        {
            Text = L.T("Chào mừng · Mèo Gõ Phím", "Welcome · Typing Cat");
            int sideW = UI.D(SideW);
            var side = new Panel { Bounds = new Rectangle(0, 0, sideW, ClientSize.Height), BackColor = UI.Side };
            var content = new Panel { Bounds = new Rectangle(sideW, 0, ClientSize.Width - sideW, ClientSize.Height), BackColor = UI.Bg };
            Controls.Add(side);
            Controls.Add(content);

            var preview = new LivePreview(cat.DrawPreview) { Bounds = new Rectangle(UI.D(16), UI.D(16), sideW - UI.D(32), UI.D(220)) };
            side.Controls.Add(preview);
            var hello = AddLabel(side, L.T("Mèo Gõ Phím", "Typing Cat"), fH, UI.Text, UI.D(22), UI.D(248), sideW - UI.D(40));
            syncers.Add(delegate { hello.Text = cat.Cfg.PetName.Length > 0 ? cat.Cfg.PetName : L.T("Mèo Gõ Phím", "Typing Cat"); });
            AddLabel(side, L.T("Thiết lập lần đầu · chừng một phút", "First-time setup · about a minute"), fSmall, UI.Sub, UI.D(23), UI.D(272));
            imageJobs.Add(delegate { SetWindowIcon(); });

            nav = new NavList(WelcomeSteps(), new[] { "", "", "", "", "" }, fBody) { ItemH = UI.D(38) };
            nav.Bounds = new Rectangle(0, UI.D(302), sideW, nav.Height);
            nav.SelectedChanged += delegate { ShowStep(nav.Selected); };
            side.Controls.Add(nav);

            // mẹo của bước hiện tại, trong một thẻ nhỏ ở đáy cột trái
            var tipCard = new CardPanel { Bounds = new Rectangle(UI.D(16), ClientSize.Height - UI.D(96), sideW - UI.D(32), UI.D(80)) };
            side.Controls.Add(tipCard);
            AddLabel(tipCard, L.T("MẸO", "TIP"), fSmallBold, UI.Accent, UI.D(14), UI.D(10));
            stepTip = AddLabel(tipCard, "", fSmall, UI.Text, UI.D(14), UI.D(30), tipCard.Width - UI.D(28));

            int barH = UI.D(68);
            pages = new[] { WelcomeHello(), WelcomeCat(), WelcomeKeyboard(), WelcomeStyle(), WelcomeDone() };
            foreach (var p in pages)
            {
                p.Bounds = new Rectangle(0, 0, content.Width, content.Height - barH);
                p.Visible = false;
                content.Controls.Add(p);
            }
            bar = new Panel { BackColor = UI.Bg, Bounds = new Rectangle(0, content.Height - barH, content.Width, barH) };
            content.Controls.Add(bar);

            syncers.Insert(0, delegate
            {
                string k = LookKey();
                if (k == lookKey) return;
                lookKey = k;
                foreach (var j in imageJobs) j();
            });
            foreach (var a in syncers) a();
            ShowStep(step);
        }

        void ShowStep(int i)
        {
            step = Math.Max(0, Math.Min(pages.Length - 1, i));
            nav.Selected = step;
            for (int k = 0; k < pages.Length; k++) pages[k].Visible = k == step;
            bool last = step == pages.Length - 1;
            if (stepTip != null) stepTip.Text = WelcomeTip(step);

            var old = new List<Control>();
            foreach (Control c in bar.Controls) old.Add(c);
            bar.Controls.Clear();
            foreach (var c in old) c.Dispose();
            bar.Controls.Add(new Panel { BackColor = UI.Border, Bounds = new Rectangle(0, 0, bar.Width, 1) });

            int right = X0 + PageW, cy = bar.Height / 2;
            var next = new Chip(last ? L.T("Bắt đầu thôi!  🐾", "Let's go!  🐾") : L.T("Tiếp tục  →", "Next  →"), fBodyBold) { Selected = true };
            next.Width += UI.D(14);
            next.Location = new Point(right - next.Width, cy - next.Height / 2);
            next.Click += delegate { if (last) Close(); else ShowStep(step + 1); };
            bar.Controls.Add(next);
            if (step > 0)
            {
                var back = new Chip(L.T("←  Quay lại", "←  Back"), fBody);
                back.Location = new Point(next.Left - UI.D(10) - back.Width, cy - back.Height / 2);
                back.Click += delegate { ShowStep(step - 1); };
                bar.Controls.Add(back);
            }
            // chấm tiến độ thay cho chữ "Bước x / y"
            var dots = new DotsBar(pages.Length, step) { Location = new Point(X0, cy - UI.D(5)) };
            bar.Controls.Add(dots);
            if (!last)
            {
                var skip = new LinkLabel { Text = L.T("Bỏ qua, dùng mặc định", "Skip, use defaults"), Font = fSmall, AutoSize = true, BackColor = UI.Bg,
                    LinkColor = UI.Sub, ActiveLinkColor = UI.Text, LinkBehavior = LinkBehavior.HoverUnderline };
                skip.Location = new Point(dots.Right + UI.D(16), cy - skip.PreferredHeight / 2);
                skip.LinkClicked += delegate { Close(); };
                bar.Controls.Add(skip);
            }
            next.Focus();
        }

        // Dòng chỉ có chữ (giới thiệu), không có nút
        void InfoRow(Panel p, ref int y, string title, string desc) { Row(p, ref y, title, desc, null); }

        Panel WelcomeHello()
        {
            int y;
            var p = NewPage(L.T("Chào bạn! Mèo đã về nhà 🐾", "Hi! Your cat has arrived 🐾"),
                L.T("Một chú mèo nhỏ nằm trên bàn phím và gõ cùng bạn. Mình chỉnh vài thứ cho hợp ý bạn nhé; bước nào chưa muốn chỉnh thì cứ bấm Tiếp tục.",
                    "A little cat that lies on your keyboard and types along with you. Let's set a few things up; not sure about a step? Just press Next."), out y);
            Row(p, ref y, L.T("Ngôn ngữ · Language", "Language · Ngôn ngữ"),
                L.T("Ngôn ngữ của menu, thông báo và các cửa sổ.", "Language of the menu, notifications and windows."),
                ChipHolder(UI.Card, new[] { "Tiếng Việt", "English" }, delegate(int i) { cat.SetLanguage(i == 0 ? "vi" : "en"); }, delegate { return L.En ? 1 : 0; }));
            string[] themes = { "dark", "light", "auto", "web" };
            Row(p, ref y, L.T("Giao diện", "Theme"),
                L.T("Màu của cửa sổ này và menu chuột phải.", "Colors of this window and the right-click menu."),
                ChipHolder(UI.Card, new[] { L.T("Tối", "Dark"), L.T("Sáng", "Light"), L.T("Theo Windows", "Follow Windows"), L.T("Trang web", "Website") },
                    delegate(int i) { cat.SetUiTheme(themes[i]); }, delegate { return Array.IndexOf(themes, cat.UiTheme); }));
            Section(p, ref y, L.T("Mèo biết làm gì?", "What does the cat do?"));
            InfoRow(p, ref y, L.T("⌨  Gõ phím cùng bạn", "⌨  Types along with you"),
                L.T("Bạn bấm phím nào, mèo chạy tới đúng phím đó. Dùng chuột thì mèo thò chân đặt lên chuột.", "It runs to whichever key you press, and rests a paw on the mouse when you use it."));
            InfoRow(p, ref y, L.T("🧶  Chơi được với mèo", "🧶  You can play with it"),
                L.T("Bấm để vuốt, kéo để nhấc bổng và đung đưa, rê chuột qua lại để mèo lim dim. Có cuộn len, và cá để thưởng sau mỗi 500 phím.",
                    "Click to pet, drag to lift and swing, sweep the pointer over it to make it relax. There's yarn too, and a fish treat every 500 keys."));
            InfoRow(p, ref y, L.T("🙈  Kín đáo, không ghi gì", "🙈  Private, records nothing"),
                L.T("Mèo che mắt khi bạn nhập mật khẩu và im lặng khi bạn đang họp. App chỉ đếm số phím mỗi ngày, không bao giờ ghi lại bạn gõ gì.",
                    "It covers its eyes for passwords and goes quiet in meetings. The app only counts keys per day and never records what you type."));
            AddSpacer(p, y);
            return p;
        }

        Panel WelcomeCat()
        {
            int y;
            var p = NewPage(L.T("Chọn một bé mèo", "Pick a cat"),
                L.T("Mỗi loại có màu lông, hoạ tiết, dáng tai và màu mắt riêng. Phụ kiện, màu tự chọn và ảnh nhân vật riêng có trong Cài đặt › Mèo.",
                    "Each breed has its own fur, pattern, ears and eye color. Accessories, custom colors and your own image are in Settings › Character."), out y);
            FieldCard(p, ref y, new string[0], new Control[0],
                new[] { L.T("Chưa biết chọn?", "Can't decide?") },
                new Control[] { ChipHolder(UI.Card, new[] { L.T("🎲 Bốc thăm một bé", "🎲 Random cat"), L.T("🎲 Bốc cả bộ đồ", "🎲 Random everything") },
                    delegate(int i) { cat.Randomize(i == 0 ? 1 : 15); }, delegate { return -1; }, LineW) });
            var colIds = new List<string>();
            foreach (var c in CatColors.All) colIds.Add(c.Id);
            TileGrid(p, ref y, colIds.ToArray(),
                delegate(string k) { return new[] { CatColors.Find(k).DisplayName, "" }; },
                delegate(string k) { return MiniCat.Icon(CatColors.Find(k), UI.D(54)); },
                UI.D(56), delegate { return cat.Cfg.CatCol; }, delegate(string k) { cat.SetCatColor(k); }, null, "cat");
            var name = new TextBox { Font = fBody, BackColor = UI.Field, ForeColor = UI.Text, BorderStyle = BorderStyle.FixedSingle, Width = UI.D(220), MaxLength = 24 };
            name.TextChanged += delegate { cat.SetPetName(name.Text); };
            syncers.Add(delegate { if (!name.Focused && name.Text != cat.Cfg.PetName) name.Text = cat.Cfg.PetName; });
            Row(p, ref y, L.T("Đặt tên cho mèo", "Name your cat"), L.T("Không bắt buộc. Tên hiện trên cửa sổ và thông báo.", "Optional. Shown on windows and notifications."), name);
            AddSpacer(p, y);
            return p;
        }

        Panel WelcomeKeyboard()
        {
            int y;
            var p = NewPage(L.T("Chọn bàn phím cho mèo nằm", "Pick a keyboard for the cat"),
                L.T("Bàn phím vẽ bên dưới mèo. Muốn tự phối màu, đổi chuột hay nghiêng bàn phím thì vào Cài đặt › Bàn phím & chuột.",
                    "The keyboard drawn under the cat. Custom colors, mouse and tilt are in Settings › Keyboard & mouse."), out y);
            var layoutNames = new string[KeyLayout.Ids.Length];
            for (int i = 0; i < layoutNames.Length; i++) layoutNames[i] = KeyLayout.Name(KeyLayout.Ids[i]);
            var layoutChips = ChipHolder(UI.Card, layoutNames, delegate(int i) { cat.SetLayout(KeyLayout.Ids[i]); },
                delegate { return Array.IndexOf(KeyLayout.Ids, cat.LayoutId); }, PageW - UI.D(40));
            Row(p, ref y, L.T("Bố cục", "Layout"), L.T("Chọn giống bàn phím thật của bạn cho vui.", "Match your real keyboard, for fun."),
                null, layoutChips, layoutChips.Height + UI.D(16));
            var ids = new List<string>();
            foreach (var k in KbStyle.All) ids.Add(k.Id);
            TileGrid(p, ref y, ids.ToArray(),
                delegate(string k) { string a, b; Split(KbStyle.Find(k).DisplayName, out a, out b); return new[] { a, b }; },
                delegate(string k) { return Desk.Preview(KbStyle.Find(k), UI.D(118), UI.D(40)); },
                UI.D(40),
                delegate { return cat.Cfg.KbStyleId; },
                delegate(string k) { cat.SetKbStyle(k); }, null, "kb");
            AddSpacer(p, y);
            return p;
        }

        // Ba kiểu có sẵn: đổi nhanh âm thanh + hiệu ứng một lượt
        void ApplyPreset(int i)
        {
            var cfg = cat.Cfg;
            bool quiet = i == 0, lively = i == 2;
            if (quiet) cat.SetSound(false);
            else
            {
                if (cfg.KeySnd == "" && KeySound.Ids.Length > 1) cat.SetKeySound(KeySound.Ids[1]);
                cat.SetSound(true);
            }
            cat.SetMeow(!quiet);
            cat.SetFx(false, !quiet);
            if (!quiet) { cat.SetTypeFx(lively ? "phao" : "sao"); cat.SetTypeFxInt(false, lively ? 2 : 1); }
            cat.SetKbFx(lively ? "song" : "");
            cat.SetLabels(!quiet);
            cat.SetCombo(false, !quiet);
            cat.SetCombo(true, lively);
        }

        int CurrentPreset()
        {
            var cfg = cat.Cfg;
            if (!cfg.Sound && !cfg.FxSpark && !cfg.Combo) return 0;
            if (cfg.Sound && cfg.FxSpark && cfg.KbFx == "song" && cfg.TypeFx == "phao") return 2;
            if (cfg.Sound && cfg.KeySnd != "" && cfg.FxSpark && cfg.KbFx == "" && cfg.TypeFx == "sao") return 1;
            return -1;
        }

        Panel WelcomeStyle()
        {
            int y;
            var cfg = cat.Cfg;
            var p = NewPage(L.T("Bạn thích mèo thế nào?", "What kind of cat do you like?"),
                L.T("Chọn một kiểu cho nhanh. Âm thanh, hiệu ứng và từng chi tiết đều chỉnh lại được trong Cài đặt.",
                    "Pick a preset to start. Sound, effects and every detail can be changed later in Settings."), out y);
            var presets = ChipHolder(UI.Card, new[] { L.T("🌙  Yên tĩnh", "🌙  Calm"), L.T("🙂  Vừa phải", "🙂  Balanced"), L.T("🎉  Sôi động", "🎉  Lively") },
                delegate(int i) { ApplyPreset(i); }, CurrentPreset, PageW - UI.D(40));
            Row(p, ref y, L.T("Kiểu có sẵn", "Preset"),
                L.T("Yên tĩnh: không tiếng, không hiệu ứng, hợp chỗ làm. Vừa phải: tiếng gõ nhẹ, ngôi sao lấp lánh, tên phím. Sôi động: pháo giấy, đèn sóng, combo kêu ting.",
                    "Calm: no sound or effects, good for the office. Balanced: soft key sounds, sparkles and key names. Lively: confetti, wave lights and combo dings."),
                null, presets, presets.Height + UI.D(16));

            var sndNames = new string[KeySound.Ids.Length];
            for (int i = 0; i < sndNames.Length; i++) sndNames[i] = KeySound.Name(KeySound.Ids[i]);
            FieldCard(p, ref y, new string[0], new Control[0],
                new[] { L.T("Tiếng gõ phím", "Key sound") },
                new Control[] { ChipHolder(UI.Card, sndNames, delegate(int i)
                    {
                        if (KeySound.Ids[i] == "pack" && cfg.KeyPack == "") { PickPack(); return; }
                        cat.SetKeySound(KeySound.Ids[i]);
                        if (i == 0) cat.SetSound(false); else cat.SetVolume(cfg.Volume, true);
                    },
                    delegate { return Array.IndexOf(KeySound.Ids, cfg.Sound ? cfg.KeySnd : ""); }, LineW) });

            Section(p, ref y, L.T("Mèo và con chuột", "The cat and your mouse"));
            var msNames = new string[CatForm.MouseStyleIds.Length];
            for (int i = 0; i < msNames.Length; i++) msNames[i] = CatForm.MouseStyleName(CatForm.MouseStyleIds[i]);
            var msPanel = ChipHolder(UI.Card, msNames, delegate(int i) { cat.SetMouseStyle(CatForm.MouseStyleIds[i]); },
                delegate { return Array.IndexOf(CatForm.MouseStyleIds, cfg.MouseStyle); }, PageW - UI.D(40));
            Row(p, ref y, L.T("Khi bạn dùng chuột", "When you use the mouse"),
                L.T("Thò chân: mèo đặt một chân lên chuột và đổi nét mặt khi bạn bấm. Vươn đuôi: quấn đuôi lên chuột. Không làm gì: chỉ nhìn theo.",
                    "Paw: the cat rests a paw on the mouse and reacts to clicks. Tail: it curls its tail onto the mouse. Nothing: it just watches."),
                null, msPanel, msPanel.Height + UI.D(16));
            Row(p, ref y, L.T("Mèo kêu meo", "Cat meows"),
                L.T("Thỉnh thoảng meo một tiếng. Cần bật tiếng gõ phím.", "Meows now and then. Needs sound on."),
                MakeToggle(delegate { return cfg.Meow; }, delegate(bool on) { cat.SetMeow(on); }));
            Row(p, ref y, L.T("Nhắc nghỉ mắt", "Eye-break reminders"),
                L.T("Làm liền 50 phút thì mèo ngáp, nhắc bạn nhìn ra xa 20 giây.", "After 50 minutes of non-stop work the cat yawns and reminds you to look away for 20 seconds."),
                MakeToggle(delegate { return cfg.BreakOn; }, delegate(bool on) { cat.SetBreak(on, 0); }));
            AddSpacer(p, y);
            return p;
        }

        Panel WelcomeDone()
        {
            int y;
            var p = NewPage(L.T("Sắp xong rồi!", "Almost done!"),
                L.T("Vài thứ cuối cùng. Bấm \"Bắt đầu thôi!\" là mèo lên bàn phím.", "A few last things. Press \"Let's go!\" and the cat hops on."), out y);
            SizeRow(p, ref y);
            Row(p, ref y, L.T("Khởi động cùng Windows", "Start with Windows"),
                L.T("Tự mở mèo khi bạn đăng nhập Windows.", "Open the cat automatically when you sign in."),
                MakeToggle(delegate { return cat.StartupOn; }, delegate(bool on) { cat.SetStartup(on); }));
            Row(p, ref y, L.T("Luôn nằm trên cùng", "Always on top"),
                L.T("Mèo nằm trên mọi cửa sổ khác.", "Keep the cat above all other windows."),
                MakeToggle(delegate { return cat.Cfg.TopMost; }, delegate(bool on) { cat.SetTopMost(on); }));
            Row(p, ref y, L.T("Tự khoá khi chơi game / xem phim toàn màn hình", "Auto-lock over full-screen games / videos"),
                L.T("Chuột bấm xuyên qua mèo khi có cửa sổ toàn màn hình, để không bấm nhầm.", "Clicks pass through the cat over full-screen windows, so you don't hit it by mistake."),
                MakeToggle(delegate { return cat.Cfg.AutoLock; }, delegate(bool on) { cat.SetAutoLock(on); }));
            Section(p, ref y, L.T("Mẹo nhỏ", "Tips"));
            InfoRow(p, ref y, L.T("Menu & Cài đặt", "Menu & Settings"),
                L.T("Chuột phải vào mèo hoặc biểu tượng dưới khay. \"Chơi với mèo\" có cuộn len, cho ăn và thẻ tổng kết tuần. Trong Cài đặt, bấm Ctrl+F để tìm nhanh.",
                    "Right-click the cat or the tray icon. \"Play with the cat\" has yarn, feeding and the weekly card. In Settings, press Ctrl+F to search."));
            InfoRow(p, ref y, L.T("Thành tựu", "Achievements"),
                L.T("Mở dần khi bạn gõ và chơi với mèo, có quà là phụ kiện và trang phục mới. Mốc ngày tính theo tổng số ngày dùng app, đứt chuỗi cũng không mất.",
                    "They unlock as you type and play, some with a new accessory or outfit as a gift. Day goals count your total days, so a broken streak never takes them away."));
            InfoRow(p, ref y, L.T("Xem lại màn hình này", "See this screen again"),
                L.T("Cài đặt › Chung › Màn hình chào mừng.", "Settings › General › Welcome screen."));
            AddSpacer(p, y);
            return p;
        }
    }
}
