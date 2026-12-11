// Màu, cỡ chữ của giao diện và các control tự vẽ nhỏ (công tắc, thanh trượt, chip, ô chọn, thẻ biểu cảm).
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
    // ================= Màu, cỡ chữ, định dạng =================
    static class UI
    {
        public static Color Bg, Side, Card, CardAlt, CardHi, Field, Border, Text, Sub, Accent, AccentHi, Bar, ToggleHover;
        public static Color OnAccent = Color.White;   // chữ / dấu trên nền màu nhấn (nút đang chọn, công tắc bật)
        public static bool Light, Web;
        static UI() { Apply(false); }

        // Bảng màu giao diện sáng / tối (cửa sổ Cài đặt dựng lại toàn bộ khi đổi)
        public static void Apply(bool light, bool web = false)
        {
            Light = light && !web; Web = web; OnAccent = Color.White;
            if (web)
            {
                // giống trang web: nền đen thuần, thẻ gần đen viền mảnh, chữ trắng phấn, nhấn xanh lá phosphor (chữ đen trên nút đang chọn)
                Bg = Gfx.C("000000"); Side = Gfx.C("000000"); Card = Gfx.C("0C0C0C"); CardAlt = Gfx.C("101010"); CardHi = Gfx.C("1E1E1E");
                Field = Gfx.C("161616"); Border = Gfx.C("232323"); Text = Gfx.C("F5F5F5"); Sub = Gfx.C("8F8F8F");
                Accent = Gfx.C("8BF0A8"); AccentHi = Gfx.C("B4F7C7"); Bar = Gfx.C("1F3A29"); ToggleHover = Gfx.C("D9D9D9");
                OnAccent = Gfx.C("0A0A0A");
                return;
            }
            if (light)
            {
                // tông sáng kiểu Windows 11 / ciiboard: nền xám nhạt, thẻ trắng viền mảnh, nhấn màu xanh
                Bg = Gfx.C("F5F5F7"); Side = Gfx.C("F5F5F7"); Card = Gfx.C("FFFFFF"); CardAlt = Gfx.C("FAFAFC"); CardHi = Gfx.C("E8E8ED");
                Field = Gfx.C("F5F5F7"); Border = Gfx.C("E0E0E5"); Text = Gfx.C("1D1D1F"); Sub = Gfx.C("6E6E73");
                Accent = Gfx.C("2457C5"); AccentHi = Gfx.C("1C49A8"); Bar = Gfx.C("C9D7F7"); ToggleHover = Gfx.C("424245");
            }
            else
            {
                // tông tối: gần đen, thẻ xám than, xanh sáng hơn cho dễ đọc
                Bg = Gfx.C("111114"); Side = Gfx.C("111114"); Card = Gfx.C("1C1C1E"); CardAlt = Gfx.C("202023"); CardHi = Gfx.C("2C2C30");
                Field = Gfx.C("252528"); Border = Gfx.C("2E2E33"); Text = Gfx.C("F5F5F7"); Sub = Gfx.C("A1A1A6");
                Accent = Gfx.C("3D74E8"); AccentHi = Gfx.C("5687F0"); Bar = Gfx.C("26375E"); ToggleHover = Gfx.C("D1D1D6");
            }
        }

        public static float Dpi = 1f;
        public static int D(float v) { return (int)Math.Round(v * Dpi); }

        // Font Windows 11 (Segoe UI Variable), máy cũ thì về Segoe UI
        static Font TryFont(string name, float size, FontStyle st = FontStyle.Regular)
        {
            var f = new Font(name, size, st);
            if (f.Name == name) return f;
            f.Dispose();
            return null;
        }
        // Phông của cả app do người dùng chọn (Cài đặt › Chung › Phông chữ); null = phông có sẵn trong app (AppFonts: Be Vietnam Pro, tiêu đề Bricolage Grotesque)
        public static FontFamily Override;
        public static Font Body(float size) { return AppFonts.Make(Override ?? AppFonts.Text, size, FontStyle.Regular) ?? TryFont("Segoe UI Variable Text", size) ?? new Font("Segoe UI", size); }
        public static Font Semi(float size) { return (Override != null ? AppFonts.Make(Override, size, FontStyle.Bold) : AppFonts.Make(AppFonts.TextSemi, size, FontStyle.Regular)) ?? TryFont("Segoe UI Variable Text Semibold", size) ?? TryFont("Segoe UI Semibold", size) ?? new Font("Segoe UI", size, FontStyle.Bold); }
        public static Font Display(float size) { return AppFonts.Make(Override ?? AppFonts.Title, size, FontStyle.Bold) ?? TryFont("Segoe UI Variable Display Semib", size) ?? Semi(size); }

        static string iconFont;
        public static string IconFont
        {
            get
            {
                if (iconFont == null)
                {
                    iconFont = "";
                    foreach (var n in new[] { "Segoe Fluent Icons", "Segoe MDL2 Assets" })
                        using (var f = new Font(n, 10f)) if (f.Name == n) { iconFont = n; break; }
                }
                return iconFont;
            }
        }

        public static void Prep(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        }

        public static string Key(DateTime d) { return d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture); }
        public static string Short(DateTime d) { return L.En ? d.ToString("MMM d", L.Culture) : d.ToString("dd/MM", L.Culture); }
        public static string Long(DateTime d)
        {
            string s = L.En ? d.ToString("ddd, MMM d, yyyy", L.Culture) : d.ToString("dddd, dd/MM/yyyy", L.Culture);
            return s.Length > 0 ? char.ToUpper(s[0]) + s.Substring(1) : s;
        }
        public static string Keys(long n) { return L.En ? L.N(n) + (n == 1 ? " key" : " keys") : L.N(n) + " phím"; }
    }

    // ================= Các control tự vẽ =================
    class UiControl : Control
    {
        protected bool hover;
        public UiControl()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected void ClearToParent(Graphics g) { g.Clear(Parent != null ? Parent.BackColor : UI.Bg); }
    }

    // Trang cuộn của Cài đặt. Panel thường cuộn bằng cách chép điểm ảnh cũ rồi chỉ vẽ lại dải mới lộ ra;
    // có máy (vd. Windows mới cài) dải đó bị sót nên để lại vệt vẽ cũ (hàng "Kiểu có sẵn" in đè lên ô số liệu).
    // Cuộn xong thì vẽ lại cả trang, và giấu tooltip đang hiện (nó không đi theo nội dung).
    class PagePanel : Panel
    {
        public Action Scrolled;
        [DllImport("user32.dll")] static extern bool RedrawWindow(IntPtr hWnd, IntPtr rc, IntPtr rgn, uint flags);
        const uint RDW_INVALIDATE = 0x1, RDW_ERASE = 0x4, RDW_ALLCHILDREN = 0x80;

        void AfterScroll()
        {
            if (IsHandleCreated) RedrawWindow(Handle, IntPtr.Zero, IntPtr.Zero, RDW_INVALIDATE | RDW_ERASE | RDW_ALLCHILDREN);
            if (Scrolled != null) Scrolled();
        }
        protected override void OnScroll(ScrollEventArgs se) { base.OnScroll(se); AfterScroll(); }
        protected override void OnMouseWheel(MouseEventArgs e) { base.OnMouseWheel(e); AfterScroll(); }
        protected override Point ScrollToControl(Control activeControl)
        {
            var pt = base.ScrollToControl(activeControl);
            if (pt != AutoScrollPosition) BeginInvoke((Action)AfterScroll);   // focus làm trang tự cuộn
            return pt;
        }
    }

    // Mục trong bảng chọn có ngôi sao "yêu thích": bấm ngôi sao (hoặc chuột phải) để thêm / bỏ
    interface IStarItem
    {
        bool Starrable { get; set; }   // hiện ngôi sao
        bool Fav { get; set; }
        event EventHandler StarClick;
    }

    static class StarArt
    {
        public static readonly Color Gold = Color.FromArgb(255, 245, 179, 1);
        // Ngôi sao 5 cánh trong ô r: on = tô vàng, không thì chỉ viền mờ
        public static void Draw(Graphics g, RectangleF r, bool on)
        {
            var pts = new PointF[10];
            float cx = r.X + r.Width / 2, cy = r.Y + r.Height / 2 + r.Height * 0.04f, ro = r.Width / 2, ri = ro * 0.45f;
            for (int i = 0; i < 10; i++)
            {
                double a = -Math.PI / 2 + i * Math.PI / 5;
                float rr = i % 2 == 0 ? ro : ri;
                pts[i] = new PointF(cx + (float)Math.Cos(a) * rr, cy + (float)Math.Sin(a) * rr);
            }
            if (on) using (var b = new SolidBrush(Gold)) g.FillPolygon(b, pts);
            using (var pen = new Pen(on ? Gold : UI.Sub, Math.Max(1.2f, r.Width / 12f)) { LineJoin = LineJoin.Round }) g.DrawPolygon(pen, pts);
        }
    }

    // Công tắc bật/tắt
    // Công tắc có hiệu ứng: núm trượt mượt, màu chuyển dần
    class Toggle : UiControl
    {
        bool on;
        float pos;                       // 0 = tắt, 1 = bật (đang chạy hiệu ứng)
        readonly Timer anim = new Timer { Interval = 15 };
        public event EventHandler Changed;
        public Toggle()
        {
            Size = new Size(UI.D(44), UI.D(24)); Cursor = Cursors.Hand;
            anim.Tick += delegate
            {
                float goal = on ? 1f : 0f;
                pos += (goal - pos) * 0.35f;
                if (Math.Abs(goal - pos) < 0.01f) { pos = goal; anim.Stop(); }
                Invalidate();
            };
        }
        public bool On
        {
            get { return on; }
            set
            {
                if (on == value) return;
                on = value;
                if (IsHandleCreated && Visible) anim.Start(); else { pos = on ? 1f : 0f; Invalidate(); }
            }
        }
        protected override void Dispose(bool disposing) { if (disposing) anim.Dispose(); base.Dispose(disposing); }
        public void Flip() { OnClick(EventArgs.Empty); }   // bấm vào thẻ chứa công tắc
        protected override void OnClick(EventArgs e)
        {
            On = !on;
            if (Changed != null) Changed(this, e);
            base.OnClick(e);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; ClearToParent(g); UI.Prep(g);
            float w = Width - 1, h = Height - 1;
            Color offLine = hover ? UI.ToggleHover : UI.Sub, onC = hover ? UI.AccentHi : UI.Accent;
            using (var p = Gfx.RR(0.5f, 0.5f, w - 1, h - 1, (h - 1) / 2))
            {
                using (var b = new SolidBrush(Gfx.Lerp(UI.Card, onC, pos))) g.FillPath(b, p);
                if (pos < 0.99f) using (var pen = new Pen(Color.FromArgb((int)(255 * (1 - pos)), offLine), 1f)) g.DrawPath(pen, p);
            }
            float k = (h - UI.D(10)) + (hover ? UI.D(2) : 0) + pos * UI.D(2);
            float cx = h / 2 + (w - h) * pos, cyy = h / 2;
            using (var b = new SolidBrush(Gfx.Lerp(offLine, UI.OnAccent, pos))) g.FillEllipse(b, cx - k / 2, cyy - k / 2, k, k);
        }
    }

    // Thanh trượt 0–100 (kéo hoặc bấm; phím mũi tên chỉnh từng nấc) + ô nhập số bên phải
    class Slider : UiControl
    {
        int val;
        bool dragging, syncing;
        readonly TextBox box;
        public event EventHandler Changed;    // trong lúc kéo
        public event EventHandler Committed;  // thả chuột / bấm phím / nhập số xong
        public Func<int, string> Format;      // chữ trong ô số (mặc định là số 0–100)
        // Tự xử lý chữ người dùng gõ vào ô số (vd ô Kích thước nhận %). Không đặt thì ô nhận số 0–100 cho chính thanh trượt.
        public Action<string> Typed;
        public Color TextColor = Color.Empty;

        public Slider()
        {
            Size = new Size(UI.D(250), UI.D(28)); Cursor = Cursors.Hand; TabStop = true;
            box = new TextBox { BorderStyle = BorderStyle.FixedSingle, TextAlign = HorizontalAlignment.Center, Width = UI.D(52) };
            box.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == System.Windows.Forms.Keys.Enter) { e.SuppressKeyPress = true; CommitText(); }
                else if (e.KeyCode == System.Windows.Forms.Keys.Escape) { e.SuppressKeyPress = true; UpdateBox(true); }
            };
            box.Leave += delegate { CommitText(); };
            Controls.Add(box);
        }

        public int Value
        {
            get { return val; }
            set { int v = Math.Max(0, Math.Min(100, value)); if (v != val) { val = v; Invalidate(); } UpdateBox(false); }
        }

        int TrackLeft { get { return UI.D(9); } }
        int TrackRight { get { return Width - (box != null ? box.Width : UI.D(52)) - UI.D(18); } }

        // Các hàm dưới có thể chạy ngay trong hàm dựng của Control, trước khi ô số được tạo: luôn kiểm tra box != null
        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            if (box != null) box.Location = new Point(Width - box.Width - UI.D(2), (Height - box.Height) / 2);
        }
        protected override void OnFontChanged(EventArgs e) { base.OnFontChanged(e); if (box != null) box.Font = Font; }
        protected override void OnResize(EventArgs e) { base.OnResize(e); if (box != null) box.Location = new Point(Width - box.Width - UI.D(2), (Height - box.Height) / 2); }
        protected override void OnParentBackColorChanged(EventArgs e) { base.OnParentBackColorChanged(e); StyleBox(); }
        protected override void OnCreateControl() { base.OnCreateControl(); StyleBox(); UpdateBox(true); }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); if (box != null) box.Enabled = Enabled; Invalidate(); }

        public void Restyle() { StyleBox(); Invalidate(); }

        void StyleBox()
        {
            if (box == null) return;
            Color bg = Parent != null ? Parent.BackColor : UI.Bg;
            box.BackColor = TextColor.IsEmpty ? UI.Field : Gfx.Lum(bg) < 0.4f ? Gfx.Tint(bg, 0.08f) : Gfx.Shade(bg, 0.96f);
            box.ForeColor = TextColor.IsEmpty ? UI.Text : TextColor;
        }

        void UpdateBox(bool force)
        {
            if (box == null || (box.Focused && !force) || syncing) return;
            string s = Format != null ? Format(val) : val.ToString();
            if (box.Text != s) box.Text = s;
        }

        void CommitText()
        {
            string s = box.Text.Trim().TrimEnd('%').Trim();
            syncing = true;
            try
            {
                if (Typed != null) Typed(s);
                else
                {
                    int v;
                    if (int.TryParse(s, out v))
                    {
                        Value = v;
                        if (Changed != null) Changed(this, EventArgs.Empty);
                        if (Committed != null) Committed(this, EventArgs.Empty);
                    }
                }
            }
            finally { syncing = false; }
            UpdateBox(true);
        }

        void SetFromX(int x)
        {
            int v = (int)Math.Round((x - TrackLeft) * 100.0 / Math.Max(1, TrackRight - TrackLeft));
            v = Math.Max(0, Math.Min(100, v));
            if (v != val) { val = v; Invalidate(); if (Changed != null) Changed(this, EventArgs.Empty); UpdateBox(true); }
        }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); Focus(); dragging = true; Capture = true; SetFromX(e.X); }
        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); if (dragging) SetFromX(e.X); }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (!dragging) return;
            dragging = false; Capture = false;
            if (Committed != null) Committed(this, EventArgs.Empty);
        }
        protected override bool IsInputKey(System.Windows.Forms.Keys k)
        {
            return k == System.Windows.Forms.Keys.Left || k == System.Windows.Forms.Keys.Right || base.IsInputKey(k);
        }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            int step = e.KeyCode == System.Windows.Forms.Keys.Left ? -5 : e.KeyCode == System.Windows.Forms.Keys.Right ? 5 : 0;
            if (step == 0) return;
            Value = val + step;
            if (Changed != null) Changed(this, EventArgs.Empty);
            if (Committed != null) Committed(this, EventArgs.Empty);
            UpdateBox(true);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; ClearToParent(g); UI.Prep(g);
            float cy = Height / 2f, th = UI.D(6), l = TrackLeft, r = TrackRight;
            float x = l + (r - l) * val / 100f;
            using (var b = new SolidBrush(UI.Border)) using (var p = Gfx.RR(l, cy - th / 2, r - l, th, th / 2)) g.FillPath(b, p);
            Color fill = !Enabled ? UI.Sub : (hover || dragging ? UI.AccentHi : UI.Accent);
            if (x > l) using (var b = new SolidBrush(fill)) using (var p = Gfx.RR(l, cy - th / 2, x - l, th, th / 2)) g.FillPath(b, p);
            float k = UI.D(18);
            using (var b = new SolidBrush(Color.FromArgb(60, 0, 0, 0))) g.FillEllipse(b, x - k / 2, cy - k / 2 + 1, k, k);
            using (var b = new SolidBrush(Color.White)) g.FillEllipse(b, x - k / 2, cy - k / 2, k, k);
            using (var pen = new Pen(UI.Light ? UI.Border : Color.FromArgb(40, 0, 0, 0), 1f)) g.DrawEllipse(pen, x - k / 2, cy - k / 2, k, k);
            if (Focused) using (var pen = new Pen(UI.AccentHi, 2f)) g.DrawEllipse(pen, x - k / 2 - 2, cy - k / 2 - 2, k + 4, k + 4);
        }
    }

    // Nút dạng viên thuốc, có trạng thái đang chọn
    class Chip : UiControl
    {
        bool sel;
        public Chip(string text, Font font)
        {
            Text = text; Font = font; Cursor = Cursors.Hand;
            Size sz = TextRenderer.MeasureText(text, font);
            Size = new Size(sz.Width + UI.D(26), UI.D(32));
        }
        public bool Selected { get { return sel; } set { if (sel != value) { sel = value; Invalidate(); } } }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; ClearToParent(g); UI.Prep(g);
            float h = Height - 1;
            using (var p = Gfx.RR(0.5f, 0.5f, Width - 2, h - 1, h / 2))
            {
                using (var b = new SolidBrush(sel ? (hover ? UI.AccentHi : UI.Accent) : (hover ? UI.CardHi : UI.Field))) g.FillPath(b, p);
                if (!sel) using (var pen = new Pen(UI.Border)) g.DrawPath(pen, p);
            }
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, sel ? UI.OnAccent : UI.Text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        }
    }

    // Ô chọn có ảnh xem trước + tên (nhân vật, chủ đề màu, mẫu bàn phím)
    class PickTile : UiControl, IStarItem
    {
        // ngôi sao yêu thích ở góc trên trái (chỉ trong bảng chọn)
        bool starrable, fav;
        public bool Starrable { get { return starrable; } set { if (starrable != value) { starrable = value; Invalidate(); } } }
        public bool Fav { get { return fav; } set { if (fav != value) { fav = value; Invalidate(); } } }
        public event EventHandler StarClick;
        Rectangle StarRect { get { return new Rectangle(UI.D(4), UI.D(4), UI.D(30), UI.D(30)); } }
        bool rightDown;   // chuột phải chỉ để bật/tắt yêu thích, không phải là chọn
        protected override void OnMouseDown(MouseEventArgs e) { rightDown = e.Button == MouseButtons.Right; base.OnMouseDown(e); }
        protected override void OnClick(EventArgs e)
        {
            if (starrable && rightDown) return;
            if (starrable && StarRect.Contains(PointToClient(Cursor.Position))) { if (StarClick != null) StarClick(this, e); return; }
            base.OnClick(e);
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (starrable && e.Button == MouseButtons.Right && StarClick != null) StarClick(this, e);
        }
        public readonly string Key;
        public string Title, Sub;
        readonly Font fName, fSub;
        readonly int imgH;
        Bitmap img;
        bool sel;
        public PickTile(string key, string title, string sub, Font name, Font subFont, int w, int imgH)
        {
            Key = key; Title = title; Sub = sub; fName = name; fSub = subFont; this.imgH = imgH; Cursor = Cursors.Hand;
            Size = new Size(w, imgH + UI.D(60));
        }
        public bool Selected { get { return sel; } set { if (sel != value) { sel = value; Invalidate(); } } }
        string lockHint;   // khác null: ô còn khoá (phần thưởng thành tựu), dòng phụ là cách mở khoá
        public string Lock { get { return lockHint; } set { if (lockHint != value) { lockHint = value; Cursor = value != null ? Cursors.Default : Cursors.Hand; Invalidate(); } } }
        public void SetImage(Bitmap b) { var o = img; img = b; if (o != null) o.Dispose(); Invalidate(); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; ClearToParent(g); UI.Prep(g);
            float bw = sel ? UI.D(2) : 1f;
            using (var p = Gfx.RR(bw / 2, bw / 2, Width - bw - 1, Height - bw - 1, UI.D(10)))
            {
                using (var b = new SolidBrush(sel || hover ? UI.CardHi : UI.Card)) g.FillPath(b, p);
                using (var pen = new Pen(sel ? UI.Accent : UI.Border, bw)) g.DrawPath(pen, p);
            }
            int top = UI.D(10);
            if (img != null) g.DrawImage(img, (Width - img.Width) / 2, top + (imgH - img.Height) / 2);
            else
            {
                // chưa có ảnh: ô "+"
                float s = Math.Min(imgH, UI.D(50)), x = (Width - s) / 2, y = top + (imgH - s) / 2;
                using (var pen = new Pen(UI.Sub, 1.5f) { DashStyle = DashStyle.Dash }) using (var rr = Gfx.RR(x, y, s, s, UI.D(8))) g.DrawPath(pen, rr);
                using (var pen = new Pen(UI.Sub, UI.D(2.5f)) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    g.DrawLine(pen, x + s / 2, y + s * 0.3f, x + s / 2, y + s * 0.7f);
                    g.DrawLine(pen, x + s * 0.3f, y + s / 2, x + s * 0.7f, y + s / 2);
                }
            }
            var flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;
            int ty = top + imgH + UI.D(8);
            TextRenderer.DrawText(g, Title, fName, new Rectangle(UI.D(6), ty, Width - UI.D(12), UI.D(20)), UI.Text, flags);
            TextRenderer.DrawText(g, lockHint ?? Sub, fSub, new Rectangle(UI.D(6), ty + UI.D(21), Width - UI.D(12), UI.D(18)), lockHint != null ? UI.Accent : UI.Sub, flags);
            if (lockHint != null)
            {
                // phủ mờ phần ảnh + ổ khoá nhỏ ở góc
                using (var b = new SolidBrush(Color.FromArgb(150, UI.Card))) g.FillRectangle(b, UI.D(4), top - UI.D(4), Width - UI.D(8), imgH + UI.D(8));
                float r = UI.D(22), lx = Width - r - UI.D(8), ly = UI.D(8);
                using (var bb = new SolidBrush(UI.Field)) g.FillEllipse(bb, lx, ly, r, r);
                using (var pen = new Pen(UI.Border)) g.DrawEllipse(pen, lx, ly, r, r);
                if (UI.IconFont.Length > 0)
                    using (var f = new Font(UI.IconFont, 8.5f))
                        TextRenderer.DrawText(g, "", f, new Rectangle((int)lx, (int)ly, (int)r + 1, (int)r + 1), UI.Sub,
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
            if (sel)
            {
                float r = UI.D(18), x = Width - r - UI.D(8), y = UI.D(8);
                using (var bb = new SolidBrush(UI.Accent)) g.FillEllipse(bb, x, y, r, r);
                using (var pen = new Pen(UI.OnAccent, Math.Max(1.5f, r / 9f)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                    g.DrawLines(pen, new[] { Gfx.P(x + r * 0.28f, y + r * 0.52f), Gfx.P(x + r * 0.44f, y + r * 0.68f), Gfx.P(x + r * 0.74f, y + r * 0.34f) });
            }
            if (starrable && (fav || hover)) StarArt.Draw(g, new RectangleF(UI.D(10), UI.D(10), UI.D(18), UI.D(18)), fav);
        }
        protected override void Dispose(bool disposing) { if (disposing && img != null) { img.Dispose(); img = null; } base.Dispose(disposing); }
    }

    // Chấm tiến độ của màn hình chào mừng
    class DotsBar : UiControl
    {
        readonly int n, cur;
        public DotsBar(int n, int cur) { this.n = n; this.cur = cur; Size = new Size(UI.D(10) * n + UI.D(14) + UI.D(8) * (n - 1), UI.D(10)); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; ClearToParent(g); UI.Prep(g);
            float x = 0, d = UI.D(10) - 1;
            for (int i = 0; i < n; i++)
            {
                float w = i == cur ? d + UI.D(14) : d;
                using (var b = new SolidBrush(i <= cur ? UI.Accent : UI.Border)) using (var p = Gfx.RR(x, 0, w, d, d / 2)) g.FillPath(b, p);
                x += w + UI.D(8);
            }
        }
    }

    // Thẻ thành tựu: huy hiệu, tên, cách đạt, thanh tiến độ, quà (nếu có)
    class AchTile : UiControl
    {
        public string Title, How, Reward, Prog;
        public float K;
        public bool Done;
        readonly Font fName, fSub;
        public AchTile(Font name, Font sub, int w, int h) { fName = name; fSub = sub; Size = new Size(w, h); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; ClearToParent(g); UI.Prep(g);
            using (var p = Gfx.RR(0.5f, 0.5f, Width - 2, Height - 2, UI.D(10)))
            {
                using (var b = new SolidBrush(UI.Card)) g.FillPath(b, p);
                using (var pen = new Pen(Done ? UI.Accent : UI.Border, Done ? UI.D(1.5f) : 1f)) g.DrawPath(pen, p);
            }
            // huy hiệu
            float r = UI.D(40), mx = UI.D(14), my = UI.D(14);
            Color gold = Color.FromArgb(0xF5, 0xC5, 0x42);
            using (var b = new SolidBrush(Done ? gold : UI.Field)) g.FillEllipse(b, mx, my, r, r);
            using (var pen = new Pen(Done ? Color.FromArgb(0xD9, 0xA2, 0x1B) : UI.Border, UI.D(1.5f))) g.DrawEllipse(pen, mx, my, r, r);
            if (UI.IconFont.Length > 0)
                using (var f = new Font(UI.IconFont, 13f))
                    TextRenderer.DrawText(g, Done ? "" : "", f, new Rectangle((int)mx, (int)my, (int)r + 1, (int)r + 1),
                        Done ? Color.FromArgb(0x7A, 0x52, 0x00) : UI.Sub, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            int tx = (int)(mx + r + UI.D(12)), tw = Width - tx - UI.D(12);
            var fl = TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;
            TextRenderer.DrawText(g, Title, fName, new Rectangle(tx, UI.D(12), tw, UI.D(20)), UI.Text, fl);
            TextRenderer.DrawText(g, How, fSub, new Rectangle(tx, UI.D(33), tw, UI.D(18)), UI.Sub, fl);
            // tiến độ
            float by = UI.D(58), bh = UI.D(6), bw = tw - UI.D(84);
            using (var b = new SolidBrush(UI.Field)) using (var p = Gfx.RR(tx, by, bw, bh, bh / 2)) g.FillPath(b, p);
            if (K > 0.01f) using (var b = new SolidBrush(Done ? gold : UI.Accent)) using (var p = Gfx.RR(tx, by, Math.Max(bh, bw * Math.Min(1, K)), bh, bh / 2)) g.FillPath(b, p);
            TextRenderer.DrawText(g, Prog, fSub, new Rectangle(tx + (int)bw + UI.D(6), (int)by - UI.D(6), UI.D(78), UI.D(18)), UI.Sub,
                TextFormatFlags.Right | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            if (!string.IsNullOrEmpty(Reward))
                TextRenderer.DrawText(g, Reward, fSub, new Rectangle(tx, UI.D(70), tw, UI.D(18)), Done ? UI.Text : UI.Accent, fl);
        }
    }

    // Ô màu: bấm để mở bảng chọn màu
    class Swatch : UiControl
    {
        Color c = Color.Gray;
        public Swatch() { Size = new Size(UI.D(32), UI.D(26)); Cursor = Cursors.Hand; }
        public Color Color { get { return c; } set { if (c.ToArgb() != value.ToArgb()) { c = value; Invalidate(); } } }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; ClearToParent(g); UI.Prep(g);
            using (var p = Gfx.RR(0.5f, 0.5f, Width - 2, Height - 2, UI.D(6)))
            {
                using (var b = new SolidBrush(c)) g.FillPath(b, p);
                using (var pen = new Pen(hover ? UI.AccentHi : UI.Border, hover ? 2f : 1f)) g.DrawPath(pen, p);
            }
        }
    }

    // Thẻ một sự kiện biểu cảm: mặt mèo đang dùng, tên sự kiện, tên nét mặt. Bấm để đổi.
    class ExprCard : UiControl
    {
        readonly string title;
        readonly Font fT, fS;
        string sub = "";
        Bitmap img;
        bool dim;
        public int Face = int.MinValue;
        public ExprCard(string title, Font t, Font s) { this.title = title; fT = t; fS = s; Cursor = Cursors.Hand; }
        public void Set(int face, string sub, bool dim, Func<int, Bitmap> render)
        {
            if (face != Face || img == null) { Face = face; var o = img; img = render(face); if (o != null) o.Dispose(); }
            if (this.sub != sub || this.dim != dim) { this.sub = sub; this.dim = dim; }
            Invalidate();
        }
        protected override void Dispose(bool disposing) { if (disposing && img != null) { img.Dispose(); img = null; } base.Dispose(disposing); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; ClearToParent(g); UI.Prep(g);
            using (var p = Gfx.RR(0.5f, 0.5f, Width - 2, Height - 2, UI.D(8)))
            {
                using (var b = new SolidBrush(hover ? UI.CardHi : UI.Card)) g.FillPath(b, p);
                using (var pen = new Pen(hover ? UI.Accent : UI.Border)) g.DrawPath(pen, p);
            }
            int d = Height - UI.D(14), x = UI.D(8), y = UI.D(7);
            using (var b = new SolidBrush(UI.Field)) g.FillEllipse(b, x, y, d, d);
            if (img != null)
            {
                var r = new Rectangle(x + (d - img.Width) / 2, y + (d - img.Height) / 2, img.Width, img.Height);
                if (dim || Face == CatForm.ExprOff)
                    using (var ia = new System.Drawing.Imaging.ImageAttributes())
                    {
                        var cm = new System.Drawing.Imaging.ColorMatrix { Matrix33 = 0.35f };
                        ia.SetColorMatrix(cm);
                        g.DrawImage(img, r, 0, 0, img.Width, img.Height, GraphicsUnit.Pixel, ia);
                    }
                else g.DrawImage(img, r);
            }
            if (Face == CatForm.ExprRandom || Face == CatForm.ExprOff)
            {
                float br = UI.D(16), bx = x + d - br + UI.D(2), by = y + d - br + UI.D(2);
                using (var b = new SolidBrush(Face == CatForm.ExprRandom ? UI.Accent : UI.Sub)) g.FillEllipse(b, bx, by, br, br);
                TextRenderer.DrawText(g, Face == CatForm.ExprRandom ? "?" : "–", fT, new Rectangle((int)bx, (int)by, (int)br + 1, (int)br + 1), Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
            int tx = x + d + UI.D(10), tw = Width - tx - UI.D(26);
            var fl = TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;
            TextRenderer.DrawText(g, title, fT, new Rectangle(tx, UI.D(10), tw, UI.D(20)), dim ? UI.Sub : UI.Text, fl);
            TextRenderer.DrawText(g, sub, fS, new Rectangle(tx, UI.D(31), tw, UI.D(18)), UI.Sub, fl);
            TextRenderer.DrawText(g, "›", fT, new Rectangle(Width - UI.D(24), 0, UI.D(16), Height), UI.Sub,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }
}
