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
    // ================= Màu, cỡ chữ, định dạng =================
    static class UI
    {
        public static Color Bg, Side, Card, CardAlt, CardHi, Field, Border, Text, Sub, Accent, AccentHi, Bar, ToggleHover;
        public static bool Light;
        static UI() { Apply(false); }

        // Bảng màu giao diện sáng / tối (cửa sổ Cài đặt dựng lại toàn bộ khi đổi)
        public static void Apply(bool light)
        {
            Light = light;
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
        public static Font Body(float size) { return TryFont("Segoe UI Variable Text", size) ?? new Font("Segoe UI", size); }
        public static Font Semi(float size) { return TryFont("Segoe UI Variable Text Semibold", size) ?? TryFont("Segoe UI Semibold", size) ?? new Font("Segoe UI", size, FontStyle.Bold); }
        public static Font Display(float size) { return TryFont("Segoe UI Variable Display Semib", size) ?? Semi(size); }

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
            using (var b = new SolidBrush(Gfx.Lerp(offLine, Color.White, pos))) g.FillEllipse(b, cx - k / 2, cyy - k / 2, k, k);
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
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, sel ? Color.White : UI.Text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        }
    }

    // Ô chọn có ảnh xem trước + tên (nhân vật, chủ đề màu, mẫu bàn phím)
    class PickTile : UiControl
    {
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
                using (var pen = new Pen(Color.White, Math.Max(1.5f, r / 9f)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                    g.DrawLines(pen, new[] { Gfx.P(x + r * 0.28f, y + r * 0.52f), Gfx.P(x + r * 0.44f, y + r * 0.68f), Gfx.P(x + r * 0.74f, y + r * 0.34f) });
            }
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

    // Bảng chọn nét mặt cho một sự kiện: Mặc định, Ngẫu nhiên, Không đổi mặt và 23 nét mặt
    class FacePopup : Form
    {
        readonly List<int?> opts = new List<int?>();
        readonly List<Bitmap> imgs = new List<Bitmap>();
        readonly int? current;
        readonly Action<int?> pick;
        readonly string header;
        readonly int defFace;
        int hot = -1;
        const int Cols = 6;
        readonly Font fH, fS;
        int tw, th, top, pad;

        public FacePopup(CatForm cat, string id, Action<int?> pick)
        {
            this.pick = pick;
            current = cat.ExprChoice(id);
            defFace = CatForm.ExprDefault(id);
            header = CatForm.ExprName(id);
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual;
            KeyPreview = true; BackColor = UI.Card; DoubleBuffered = true;
            fH = UI.Semi(9.5f); fS = UI.Body(8f);
            opts.Add(null); opts.Add(CatForm.ExprRandom); opts.Add(CatForm.ExprOff);
            for (int f = 0; f < MiniCat.FaceCount; f++) opts.Add(f);
            int isz = UI.D(44);
            foreach (var o in opts)
            {
                int f = o == null ? defFace : o.Value;
                imgs.Add(cat.FaceImage(f < 0 ? MiniCat.FaceNormal : f, isz));
            }
            pad = UI.D(12); tw = UI.D(74); th = UI.D(84); top = UI.D(44);
            int rows = (opts.Count + Cols - 1) / Cols;
            ClientSize = new Size(2 * pad + Cols * tw + (Cols - 1) * UI.D(4), top + rows * th + (rows - 1) * UI.D(4) + pad);
        }

        protected override CreateParams CreateParams { get { var cp = base.CreateParams; cp.ClassStyle |= 0x20000; return cp; } }
        protected override void OnDeactivate(EventArgs e) { base.OnDeactivate(e); try { if (!IsDisposed && !Disposing && IsHandleCreated) BeginInvoke((Action)delegate { if (!IsDisposed && !Disposing) Close(); }); } catch { } }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Escape) { Close(); e.Handled = true; } base.OnKeyDown(e); }
        protected override void OnFormClosed(FormClosedEventArgs e) { foreach (var b in imgs) b.Dispose(); fH.Dispose(); fS.Dispose(); base.OnFormClosed(e); }

        Rectangle Tile(int i) { return new Rectangle(pad + (i % Cols) * (tw + UI.D(4)), top + (i / Cols) * (th + UI.D(4)), tw, th); }
        int Hit(Point p) { for (int i = 0; i < opts.Count; i++) if (Tile(i).Contains(p)) return i; return -1; }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int h = Hit(e.Location);
            if (h != hot) { hot = h; Cursor = h >= 0 ? Cursors.Hand : Cursors.Default; Invalidate(); }
            base.OnMouseMove(e);
        }
        protected override void OnMouseClick(MouseEventArgs e)
        {
            int h = Hit(e.Location);
            if (h >= 0) { pick(opts[h]); Close(); }
            base.OnMouseClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; UI.Prep(g);
            using (var pen = new Pen(UI.Border)) g.DrawRectangle(pen, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
            TextRenderer.DrawText(g, header, fH, new Point(pad, UI.D(14)), UI.Text, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, L.T("chọn nét mặt", "pick a face"), fS, new Point(pad + TextRenderer.MeasureText(header, fH).Width + UI.D(4), UI.D(16)), UI.Sub,
                TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            for (int i = 0; i < opts.Count; i++)
            {
                var r = Tile(i);
                bool sel = opts[i] == current;
                using (var p = Gfx.RR(r.X + 0.5f, r.Y + 0.5f, r.Width - 1, r.Height - 1, UI.D(8)))
                {
                    using (var b = new SolidBrush(i == hot ? UI.CardHi : UI.CardAlt)) g.FillPath(b, p);
                    using (var pen = new Pen(sel ? UI.Accent : UI.Border, sel ? UI.D(2) : 1f)) g.DrawPath(pen, p);
                }
                var img = imgs[i];
                var ir = new Rectangle(r.X + (r.Width - img.Width) / 2, r.Y + UI.D(6), img.Width, img.Height);
                if (opts[i] == CatForm.ExprOff)
                    using (var ia = new System.Drawing.Imaging.ImageAttributes())
                    {
                        ia.SetColorMatrix(new System.Drawing.Imaging.ColorMatrix { Matrix33 = 0.3f });
                        g.DrawImage(img, ir, 0, 0, img.Width, img.Height, GraphicsUnit.Pixel, ia);
                    }
                else g.DrawImage(img, ir);
                if (opts[i] == CatForm.ExprRandom)
                {
                    float br = UI.D(18);
                    using (var b = new SolidBrush(UI.Accent)) g.FillEllipse(b, ir.Right - br + UI.D(4), ir.Bottom - br, br, br);
                    TextRenderer.DrawText(g, "?", fH, new Rectangle((int)(ir.Right - br + UI.D(4)), (int)(ir.Bottom - br), (int)br + 1, (int)br + 1), Color.White,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                }
                string name = opts[i] == null ? L.T("Mặc định", "Default") : CatForm.FaceName(opts[i].Value);
                TextRenderer.DrawText(g, name, fS, new Rectangle(r.X + UI.D(2), r.Bottom - UI.D(32), r.Width - UI.D(4), UI.D(30)), sel ? UI.Accent : UI.Text,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            }
        }
    }

    // Bảng chọn màu dễ dùng: ô sáng/đậm + dải sắc màu, màu gợi ý, màu vừa dùng, và "pha màu"
    // (bấm một màu sơn để nhỏ thêm một giọt vào màu đang có, như pha màu nước). Đổi màu là áp dụng ngay.
    class ColorPopup : Form
    {
        public event Action<Color> Changed;
        readonly Color original;
        Color cur;
        float h, s, v;
        readonly List<Color> undo = new List<Color>();
        readonly TextBox hex;
        bool settingText;
        int drag; // 1: ô sáng/đậm, 2: dải sắc màu
        static readonly List<Color> recent = new List<Color>();
        readonly Timer throttle = new Timer { Interval = 60 };   // kéo chuột: báo đổi màu tối đa ~16 lần/giây
        bool dirty;

        static readonly string[] Suggest = {
            "FFFFFF", "F2F2F2", "C8C8CC", "8E8E93", "48484A", "1C1C1E", "FFD1DC", "FF8FB1", "F0476A", "E5484D", "B3261E", "7A1C1C",
            "FFE8B0", "FFD166", "FFB347", "F28C28", "C9A44C", "8B5E3C", "C9F2C7", "8FD9A8", "3DBE6E", "2E8B57", "BDEBDD", "5BB3A9",
            "CDE7FF", "8EC5FF", "4A90E2", "2457C5", "1F2A48", "D3C8F7", "B79CFF", "8A74D6", "6A4BAE", "F4E9B8", "E6DFCF", "6B4428" };
        // màu sơn để pha
        static readonly string[] Paints = { "FFFFFF", "1C1C1E", "E5484D", "FFD23F", "2F6FE0", "3DBE6E", "FF8FB1", "8B5E3C" };
        static readonly string[] PaintNames = { "trắng", "đen", "đỏ", "vàng", "xanh dương", "xanh lá", "hồng", "nâu" };
        static readonly string[] PaintNamesEn = { "white", "black", "red", "yellow", "blue", "green", "pink", "brown" };

        Rectangle svR, hueR, sugR, mixR, recR, prevR, undoR;
        const int SugCols = 12;
        readonly ToolTip tip = new ToolTip();
        readonly Font fSmall, fBold;

        public ColorPopup(Color start)
        {
            original = start; cur = start;
            ToHsv(start, out h, out s, out v);
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual;
            KeyPreview = true; BackColor = UI.Card; DoubleBuffered = true;
            fSmall = UI.Body(8.5f); fBold = UI.Semi(9f);
            int pad = UI.D(14), w = UI.D(300);
            svR = new Rectangle(pad, pad, w - 2 * pad - UI.D(32), UI.D(140));
            hueR = new Rectangle(svR.Right + UI.D(10), pad, UI.D(22), svR.Height);
            int cell = (w - 2 * pad - (SugCols - 1) * UI.D(3)) / SugCols;
            int y = svR.Bottom + UI.D(30);
            sugR = new Rectangle(pad, y, SugCols * cell + (SugCols - 1) * UI.D(3), 3 * cell + 2 * UI.D(3));
            y = sugR.Bottom + UI.D(30);
            mixR = new Rectangle(pad, y, w - 2 * pad - UI.D(40), UI.D(26));
            undoR = new Rectangle(mixR.Right + UI.D(8), y, UI.D(32), UI.D(26));
            y = mixR.Bottom + UI.D(28);
            recR = new Rectangle(pad, y, w - 2 * pad, UI.D(22));
            y = recR.Bottom + UI.D(16);
            prevR = new Rectangle(pad, y, UI.D(64), UI.D(30));
            hex = new TextBox { Font = UI.Body(10f), BackColor = UI.Field, ForeColor = UI.Text, BorderStyle = BorderStyle.FixedSingle, Width = UI.D(90),
                MaxLength = 7, CharacterCasing = CharacterCasing.Upper };
            hex.Location = new Point(prevR.Right + UI.D(10), y + (prevR.Height - hex.Height) / 2);
            Controls.Add(hex);
            var done = new Chip(L.T("Xong", "Done"), UI.Semi(9.5f)) { Selected = true };
            done.Location = new Point(w - pad - done.Width, y + (prevR.Height - done.Height) / 2);
            done.Click += delegate { Close(); };
            Controls.Add(done);
            ClientSize = new Size(w, prevR.Bottom + pad);
            hex.TextChanged += delegate
            {
                if (settingText) return;
                Color c;
                if (ColorField.TryParse(hex.Text, out c) && c.ToArgb() != cur.ToArgb()) { Push(); Set(c, true); }
            };
            throttle.Tick += delegate { if (dirty) { dirty = false; if (Changed != null) Changed(cur); } else throttle.Stop(); };
            ShowHex();
        }

        protected override CreateParams CreateParams
        {
            get { var cp = base.CreateParams; cp.ClassStyle |= 0x20000; return cp; } // bóng đổ
        }

        protected override void OnDeactivate(EventArgs e) { base.OnDeactivate(e); try { if (!IsDisposed && !Disposing && IsHandleCreated) BeginInvoke((Action)delegate { if (!IsDisposed && !Disposing) Close(); }); } catch { } }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape) { Set(original, false); Close(); e.Handled = true; }
            else if (e.KeyCode == Keys.Enter) { Close(); e.Handled = true; }
            else if (e.Control && e.KeyCode == Keys.Z) { Undo(); e.Handled = true; }
            base.OnKeyDown(e);
        }
        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (cur.ToArgb() != original.ToArgb())
            {
                recent.RemoveAll(delegate(Color c) { return c.ToArgb() == cur.ToArgb(); });
                recent.Insert(0, cur);
                if (recent.Count > 12) recent.RemoveAt(recent.Count - 1);
            }
            throttle.Stop(); throttle.Dispose();
            if (dirty && Changed != null) { dirty = false; Changed(cur); }
            tip.Dispose(); fSmall.Dispose(); fBold.Dispose();
            base.OnFormClosed(e);
        }

        void Push() { undo.Add(cur); if (undo.Count > 40) undo.RemoveAt(0); }
        void Undo() { if (undo.Count == 0) return; var c = undo[undo.Count - 1]; undo.RemoveAt(undo.Count - 1); Set(c, true); }

        void Set(Color c, bool fromRgb)
        {
            cur = Color.FromArgb(255, c);
            if (fromRgb)
            {
                float hh, ss, vv; ToHsv(cur, out hh, out ss, out vv);
                if (ss > 0.01f && vv > 0.01f) h = hh; // xám / đen: giữ sắc màu cũ cho dải màu khỏi nhảy
                s = ss; v = vv;
            }
            ShowHex();
            Invalidate();
            dirty = true; if (!throttle.Enabled) throttle.Start();
        }
        void SetHsv() { Set(Gfx.Hsv(h, s, v), false); }

        void ShowHex()
        {
            if (hex.Focused) return;
            settingText = true; hex.Text = "#" + cur.R.ToString("X2") + cur.G.ToString("X2") + cur.B.ToString("X2"); settingText = false;
        }

        public static void ToHsv(Color c, out float h, out float s, out float v)
        {
            float r = c.R / 255f, g = c.G / 255f, b = c.B / 255f;
            float max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b)), d = max - min;
            v = max; s = max <= 0 ? 0 : d / max; h = 0;
            if (d > 0)
            {
                if (max == r) h = ((g - b) / d) % 6f;
                else if (max == g) h = (b - r) / d + 2f;
                else h = (r - g) / d + 4f;
                h /= 6f; if (h < 0) h += 1f;
            }
        }

        // Pha màu kiểu sơn: trộn trong không gian tuyến tính cho màu tươi, không bị xỉn như trộn RGB thẳng
        static Color Mix(Color a, Color b, float k)
        {
            Func<int, int, int> m = delegate(int x, int y)
            {
                double lx = Math.Pow(x / 255.0, 2.2), ly = Math.Pow(y / 255.0, 2.2);
                return (int)Math.Round(255 * Math.Pow(lx + (ly - lx) * k, 1 / 2.2));
            };
            return Color.FromArgb(m(a.R, b.R), m(a.G, b.G), m(a.B, b.B));
        }

        Rectangle SugCell(int i)
        {
            int cell = (sugR.Width - (SugCols - 1) * UI.D(3)) / SugCols;
            return new Rectangle(sugR.X + (i % SugCols) * (cell + UI.D(3)), sugR.Y + (i / SugCols) * (cell + UI.D(3)), cell, cell);
        }
        Rectangle PaintCell(int i)
        {
            int d = mixR.Height, gap = (mixR.Width - Paints.Length * d) / (Paints.Length - 1);
            return new Rectangle(mixR.X + i * (d + gap), mixR.Y, d, d);
        }
        Rectangle RecentCell(int i) { int d = recR.Height; return new Rectangle(recR.X + i * (d + UI.D(4)), recR.Y, d, d); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (svR.Contains(e.Location)) { Push(); drag = 1; PickSv(e.Location); return; }
            if (hueR.Contains(e.Location)) { Push(); drag = 2; PickHue(e.Location); return; }
            for (int i = 0; i < Suggest.Length; i++) if (SugCell(i).Contains(e.Location)) { Push(); Set(Gfx.C(Suggest[i]), true); return; }
            for (int i = 0; i < Paints.Length; i++) if (PaintCell(i).Contains(e.Location)) { Push(); Set(Mix(cur, Gfx.C(Paints[i]), 0.18f), true); return; }
            for (int i = 0; i < recent.Count; i++) if (RecentCell(i).Contains(e.Location)) { Push(); Set(recent[i], true); return; }
            if (undoR.Contains(e.Location)) { Undo(); return; }
            if (prevR.Contains(e.Location) && e.X < prevR.X + prevR.Width / 2) { Push(); Set(original, true); } // nửa trái: màu cũ
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (drag == 1) PickSv(e.Location); else if (drag == 2) PickHue(e.Location);
            string t = null;
            for (int i = 0; i < Paints.Length && t == null; i++)
                if (PaintCell(i).Contains(e.Location)) t = L.T("Nhỏ thêm một giọt màu " + PaintNames[i], "Add a drop of " + PaintNamesEn[i]);
            if (t == null && undoR.Contains(e.Location)) t = L.T("Hoàn tác (Ctrl+Z)", "Undo (Ctrl+Z)");
            if (t == null && prevR.Contains(e.Location)) t = L.T("Trái: màu cũ (bấm để lấy lại) · Phải: màu mới", "Left: old color (click to restore) · Right: new color");
            if (tip.GetToolTip(this) != (t ?? "")) tip.SetToolTip(this, t ?? "");
            bool hand = svR.Contains(e.Location) || hueR.Contains(e.Location) || sugR.Contains(e.Location) || mixR.Contains(e.Location) || undoR.Contains(e.Location)
                || (recent.Count > 0 && recR.Contains(e.Location)) || prevR.Contains(e.Location);
            Cursor = svR.Contains(e.Location) ? Cursors.Cross : hand ? Cursors.Hand : Cursors.Default;
        }
        protected override void OnMouseUp(MouseEventArgs e) { drag = 0; base.OnMouseUp(e); }

        void PickSv(Point p)
        {
            s = Gfx.Clamp((p.X - svR.X) / (float)svR.Width, 0, 1);
            v = 1 - Gfx.Clamp((p.Y - svR.Y) / (float)svR.Height, 0, 1);
            SetHsv();
        }
        void PickHue(Point p) { h = Gfx.Clamp((p.Y - hueR.Y) / (float)hueR.Height, 0, 0.999f); SetHsv(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; UI.Prep(g);
            using (var pen = new Pen(UI.Border)) g.DrawRectangle(pen, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
            // ô sáng / đậm: trắng → màu thuần theo chiều ngang, rồi phủ đen từ dưới lên
            using (var path = Gfx.RR(svR.X, svR.Y, svR.Width, svR.Height, UI.D(8)))
            {
                var st = g.Save(); g.SetClip(path);
                using (var b = new LinearGradientBrush(svR, Color.White, Gfx.Hsv(h, 1, 1), 0f)) g.FillRectangle(b, svR);
                using (var b = new LinearGradientBrush(new Rectangle(svR.X, svR.Y - 1, svR.Width, svR.Height + 2), Color.FromArgb(0, 0, 0, 0), Color.Black, 90f)) g.FillRectangle(b, svR);
                g.Restore(st);
                using (var pen = new Pen(UI.Border)) g.DrawPath(pen, path);
            }
            float kx = svR.X + s * svR.Width, ky = svR.Y + (1 - v) * svR.Height, kr = UI.D(7);
            using (var pen = new Pen(Color.White, UI.D(2.5f))) g.DrawEllipse(pen, kx - kr, ky - kr, 2 * kr, 2 * kr);
            using (var pen = new Pen(Color.FromArgb(120, 0, 0, 0), 1f)) g.DrawEllipse(pen, kx - kr - 1.5f, ky - kr - 1.5f, 2 * kr + 3, 2 * kr + 3);
            // dải sắc màu dọc
            using (var path = Gfx.RR(hueR.X, hueR.Y, hueR.Width, hueR.Height, hueR.Width / 2f))
            {
                using (var b = new LinearGradientBrush(hueR, Color.Red, Color.Red, 90f))
                {
                    var cb = new ColorBlend(7);
                    for (int i = 0; i < 7; i++) { cb.Colors[i] = Gfx.Hsv(i / 6f % 1f, 1, 1); cb.Positions[i] = i / 6f; }
                    cb.Colors[6] = Color.Red;
                    b.InterpolationColors = cb;
                    g.FillPath(b, path);
                }
                using (var pen = new Pen(UI.Border)) g.DrawPath(pen, path);
            }
            float hy = hueR.Y + h * hueR.Height;
            using (var b = new SolidBrush(Gfx.Hsv(h, 1, 1))) g.FillEllipse(b, hueR.X - 1, hy - hueR.Width / 2f - 1, hueR.Width + 2, hueR.Width + 2);
            using (var pen = new Pen(Color.White, UI.D(2.5f))) g.DrawEllipse(pen, hueR.X - 1, hy - hueR.Width / 2f - 1, hueR.Width + 2, hueR.Width + 2);

            var tf = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;
            TextRenderer.DrawText(g, L.T("Màu gợi ý", "Suggested"), fBold, new Point(sugR.X, sugR.Y - UI.D(22)), UI.Text, tf);
            for (int i = 0; i < Suggest.Length; i++) Dot(g, SugCell(i), Gfx.C(Suggest[i]), Gfx.C(Suggest[i]).ToArgb() == cur.ToArgb(), false);

            TextRenderer.DrawText(g, L.T("Pha màu", "Mix paint"), fBold, new Point(mixR.X, mixR.Y - UI.D(22)), UI.Text, tf);
            TextRenderer.DrawText(g, L.T("bấm để nhỏ thêm một giọt", "click to add a drop"), fSmall, new Point(mixR.X + UI.D(62), mixR.Y - UI.D(21)), UI.Sub, tf);
            for (int i = 0; i < Paints.Length; i++) Drop(g, PaintCell(i), Gfx.C(Paints[i]));
            using (var path = Gfx.RR(undoR.X, undoR.Y, undoR.Width - 1, undoR.Height - 1, undoR.Height / 2f))
            {
                using (var b = new SolidBrush(UI.Field)) g.FillPath(b, path);
                using (var pen = new Pen(UI.Border)) g.DrawPath(pen, path);
            }
            if (UI.IconFont.Length > 0)
                using (var f = new Font(UI.IconFont, 9f))
                    TextRenderer.DrawText(g, "", f, undoR, undo.Count > 0 ? UI.Text : UI.Sub, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            TextRenderer.DrawText(g, L.T("Vừa dùng", "Recent"), fBold, new Point(recR.X, recR.Y - UI.D(22)), UI.Text, tf);
            if (recent.Count == 0)
                TextRenderer.DrawText(g, L.T("Màu bạn chọn sẽ hiện ở đây", "Colors you pick show up here"), fSmall, new Point(recR.X, recR.Y + UI.D(3)), UI.Sub, tf);
            for (int i = 0; i < recent.Count && RecentCell(i).Right <= recR.Right; i++) Dot(g, RecentCell(i), recent[i], recent[i].ToArgb() == cur.ToArgb(), true);

            // màu cũ | màu mới
            using (var path = Gfx.RR(prevR.X, prevR.Y, prevR.Width, prevR.Height, UI.D(8)))
            {
                var st = g.Save(); g.SetClip(path);
                using (var b = new SolidBrush(original)) g.FillRectangle(b, prevR.X, prevR.Y, prevR.Width / 2, prevR.Height);
                using (var b = new SolidBrush(cur)) g.FillRectangle(b, prevR.X + prevR.Width / 2, prevR.Y, prevR.Width - prevR.Width / 2, prevR.Height);
                g.Restore(st);
                using (var pen = new Pen(UI.Border)) g.DrawPath(pen, path);
            }
        }

        static void Dot(Graphics g, Rectangle r, Color c, bool sel, bool round)
        {
            using (var path = round ? Ellipse(r) : Gfx.RR(r.X, r.Y, r.Width - 1, r.Height - 1, UI.D(5)))
            {
                using (var b = new SolidBrush(c)) g.FillPath(b, path);
                using (var pen = new Pen(sel ? UI.Accent : Color.FromArgb(60, 128, 128, 128), sel ? UI.D(2.5f) : 1f)) g.DrawPath(pen, path);
            }
        }
        static GraphicsPath Ellipse(Rectangle r) { var p = new GraphicsPath(); p.AddEllipse(r.X, r.Y, r.Width - 1, r.Height - 1); return p; }

        // giọt sơn: hình giọt nước có vệt bóng
        static void Drop(Graphics g, Rectangle r, Color c)
        {
            float x = r.X, y = r.Y, w = r.Width - 1, hh = r.Height - 1;
            using (var p = new GraphicsPath())
            {
                p.AddBezier(x + w / 2, y, x + w * 0.62f, y + hh * 0.22f, x + w, y + hh * 0.42f, x + w, y + hh * 0.66f);
                p.AddBezier(x + w, y + hh * 0.66f, x + w, y + hh * 0.9f, x + w * 0.78f, y + hh, x + w / 2, y + hh);
                p.AddBezier(x + w / 2, y + hh, x + w * 0.22f, y + hh, x, y + hh * 0.9f, x, y + hh * 0.66f);
                p.AddBezier(x, y + hh * 0.66f, x, y + hh * 0.42f, x + w * 0.38f, y + hh * 0.22f, x + w / 2, y);
                p.CloseFigure();
                using (var b = new SolidBrush(c)) g.FillPath(b, p);
                using (var pen = new Pen(Color.FromArgb(90, 128, 128, 128), 1f)) g.DrawPath(pen, p);
            }
            using (var b = new SolidBrush(Color.FromArgb(150, 255, 255, 255))) g.FillEllipse(b, x + w * 0.28f, y + hh * 0.5f, w * 0.18f, hh * 0.22f);
        }
    }

    // Nhập màu: ô màu (mở bảng chọn) + ô gõ mã hex "#RRGGBB"
    class ColorField : Panel
    {
        readonly Swatch sw = new Swatch();
        readonly TextBox tb;
        Color val = Color.Empty;
        bool setting;
        public event Action<Color> Picked;

        public ColorField(Color bg, Font font)
        {
            BackColor = bg;
            tb = new TextBox { Font = font, BackColor = UI.Field, ForeColor = UI.Text, BorderStyle = BorderStyle.FixedSingle, Width = UI.D(84),
                MaxLength = 7, CharacterCasing = CharacterCasing.Upper };
            Controls.Add(sw);
            Controls.Add(tb);
            int h = Math.Max(sw.Height, tb.Height);
            sw.Location = new Point(0, (h - sw.Height) / 2);
            tb.Location = new Point(sw.Right + UI.D(8), (h - tb.Height) / 2);
            Size = new Size(tb.Right + 1, h);
            sw.Click += delegate
            {
                var pop = new ColorPopup(val.IsEmpty ? Color.Gray : val);
                pop.Changed += delegate(Color c) { if (!IsDisposed) Commit(c); };
                var wa = Screen.FromControl(this).WorkingArea;
                var pt = sw.PointToScreen(new Point(0, sw.Height + UI.D(6)));
                if (pt.Y + pop.Height > wa.Bottom) pt.Y = sw.PointToScreen(Point.Empty).Y - pop.Height - UI.D(6);
                pt.X = Math.Max(wa.Left, Math.Min(pt.X, wa.Right - pop.Width));
                pt.Y = Math.Max(wa.Top, pt.Y);
                pop.Location = pt;
                pop.Show(FindForm());
            };
            tb.TextChanged += delegate
            {
                if (setting) return;
                Color c;
                if (TryParse(tb.Text, out c) && c.ToArgb() != val.ToArgb()) Commit(c);
            };
            tb.Leave += delegate { ShowText(); };
        }

        public static bool TryParse(string s, out Color c)
        {
            c = Color.Empty;
            s = s.Trim().TrimStart('#');
            if (s.Length != 6) return false;
            foreach (char ch in s) if (!Uri.IsHexDigit(ch)) return false;
            c = Gfx.C(s);
            return true;
        }

        void Commit(Color c)
        {
            val = c; sw.Color = c;
            if (!tb.Focused) ShowText();
            if (Picked != null) Picked(c);
        }

        void ShowText()
        {
            setting = true;
            tb.Text = "#" + val.R.ToString("X2") + val.G.ToString("X2") + val.B.ToString("X2");
            setting = false;
        }

        public Color Value
        {
            get { return val; }
            set
            {
                if (value.ToArgb() == val.ToArgb() && tb.Text.Length > 0) return;
                val = value; sw.Color = value;
                if (!tb.Focused) ShowText();
            }
        }
    }

    // Khung xem trước sống, có góc nhìn 3D: kéo chuột để xoay bàn phím + mèo như đang đặt trên bàn,
    // lăn chuột để phóng to / thu nhỏ, chuột phải kéo để dời, nháy đúp để về mặc định.
    class LivePreview : UiControl
    {
        readonly Action<Graphics, Rectangle> draw;
        readonly Timer tick = new Timer { Interval = 40 };
        // giữ nguyên khi cửa sổ Cài đặt dựng lại (đổi ngôn ngữ, giao diện)
        static float zoom = 1f, panX, panY;
        static float yaw = -0.32f, pitch = 0.5f;   // góc nhìn 3D (radian)
        static bool flip, threeD = true, spin = true;
        Point dragFrom; int dragMode; float a0, b0;  // 1: xoay 3D, 2: dời khung
        int hotBtn = -1;
        Bitmap layer;
        readonly Stopwatch clock = Stopwatch.StartNew();
        static readonly string[] glyphs = { "", "", "3D", "", "", "" };
        static readonly string[] tips = { "Thu nhỏ", "Phóng to", "Bật / tắt góc nhìn 3D", "Tự xoay nhẹ", "Lật ngang", "Về mặc định" };
        static readonly string[] tipsEn = { "Zoom out", "Zoom in", "3D view on / off", "Gentle auto-turn", "Flip", "Reset" };
        readonly ToolTip tip = new ToolTip();
        Font iconFont, textFont;

        public LivePreview(Action<Graphics, Rectangle> draw)
        {
            this.draw = draw;
            Cursor = Cursors.SizeAll;
            tick.Tick += delegate { if (Visible && FindForm() != null && FindForm().WindowState != FormWindowState.Minimized) Invalidate(); };
            tick.Start();
            string fam = "Segoe MDL2 Assets";
            foreach (var f in FontFamily.Families) if (f.Name == "Segoe Fluent Icons") { fam = f.Name; break; }
            iconFont = new Font(fam, 8.5f);
            textFont = new Font("Segoe UI", 7.5f, FontStyle.Bold);
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing) { tick.Dispose(); tip.Dispose(); iconFont.Dispose(); textFont.Dispose(); if (layer != null) layer.Dispose(); }
            base.Dispose(disposing);
        }

        Rectangle Btn(int i)
        {
            int s = UI.D(22), gap = UI.D(3), n = glyphs.Length, w = n * s + (n - 1) * gap;
            return new Rectangle((Width - w) / 2 + i * (s + gap), UI.D(7), s, s); // hàng nút ở mép trên
        }
        int HitBtn(Point p) { for (int i = 0; i < glyphs.Length; i++) if (Btn(i).Contains(p)) return i; return -1; }
        bool On(int i) { return (i == 2 && threeD) || (i == 3 && spin && threeD) || (i == 4 && flip); }

        void Act(int i)
        {
            switch (i)
            {
                case 0: zoom = Math.Max(0.5f, zoom / 1.25f); break;
                case 1: zoom = Math.Min(4f, zoom * 1.25f); break;
                case 2: threeD = !threeD; break;
                case 3: spin = !spin; if (spin) threeD = true; break;
                case 4: flip = !flip; break;
                case 5: zoom = 1; panX = panY = 0; flip = false; yaw = -0.32f; pitch = 0.5f; threeD = true; spin = true; break;
            }
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e) { Focus(); base.OnMouseEnter(e); }
        protected override void OnMouseWheel(MouseEventArgs e)
        {
            zoom = Gfx.Clamp(zoom * (e.Delta > 0 ? 1.15f : 1 / 1.15f), 0.5f, 4f);
            Invalidate();
            base.OnMouseWheel(e);
        }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            int b = HitBtn(e.Location);
            if (b >= 0) { Act(b); return; }
            dragFrom = e.Location;
            if (e.Button == MouseButtons.Right || !threeD) { dragMode = 2; a0 = panX; b0 = panY; }
            else { dragMode = 1; a0 = yaw; b0 = pitch; spin = false; }
            base.OnMouseDown(e);
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (dragMode == 1)
            {
                yaw = Gfx.Clamp(a0 + (e.X - dragFrom.X) * 0.01f, -1.05f, 1.05f);
                pitch = Gfx.Clamp(b0 + (e.Y - dragFrom.Y) * 0.01f, -0.2f, 1.1f);
                Invalidate();
            }
            else if (dragMode == 2) { panX = a0 + e.X - dragFrom.X; panY = b0 + e.Y - dragFrom.Y; Invalidate(); }
            int h = HitBtn(e.Location);
            if (h != hotBtn)
            {
                hotBtn = h;
                Cursor = h >= 0 ? Cursors.Hand : Cursors.SizeAll;
                tip.SetToolTip(this, h >= 0 ? (L.En ? tipsEn[h] : tips[h])
                    : L.T("Kéo: xoay 3D · Chuột phải kéo: dời · Lăn: phóng to · Nháy đúp: về mặc định", "Drag: rotate in 3D · Right-drag: pan · Scroll: zoom · Double-click: reset"));
                Invalidate();
            }
            base.OnMouseMove(e);
        }
        protected override void OnMouseUp(MouseEventArgs e) { dragMode = 0; base.OnMouseUp(e); }
        protected override void OnDoubleClick(EventArgs e) { if (hotBtn < 0) Act(5); base.OnDoubleClick(e); }
        protected override void OnMouseLeave(EventArgs e) { hotBtn = -1; base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; ClearToParent(g); UI.Prep(g);
            float r = UI.D(14);
            using (var p = Gfx.RR(0, 0, Width - 1, Height - 1, r))
            {
                Color top = UI.Light ? Gfx.C("DCE6FB") : Gfx.C("1B2B57"), bottom = UI.Light ? Gfx.C("EEE8FB") : Gfx.C("171230");
                using (var b = new LinearGradientBrush(new Rectangle(0, 0, Width, Height), top, bottom, 90f)) g.FillPath(b, p);
                var st = g.Save();
                g.SetClip(p);
                var dst = new Rectangle(UI.D(6), UI.D(6), Width - UI.D(12), Height - UI.D(10));
                if (threeD && dst.Width > 8 && dst.Height > 8) Paint3D(g, dst);
                else
                {
                    float cx = dst.X + dst.Width / 2f, cy = dst.Y + dst.Height / 2f;
                    g.TranslateTransform(cx + panX, cy + panY);
                    g.ScaleTransform(flip ? -zoom : zoom, zoom);
                    g.TranslateTransform(-cx, -cy);
                    draw(g, dst);
                }
                g.Restore(st);

                // hàng nút điều khiển: mờ khi không trỏ chuột vào
                int alpha = hover ? 235 : 110;
                for (int i = 0; i < glyphs.Length; i++)
                {
                    var br = Btn(i);
                    bool on = On(i);
                    Color bg = i == hotBtn || on ? UI.Accent : (UI.Light ? Color.White : Gfx.C("2C2C30"));
                    using (var b = new SolidBrush(Color.FromArgb(alpha, bg)))
                    using (var rp = Gfx.RR(br.X, br.Y, br.Width, br.Height, UI.D(6))) g.FillPath(b, rp);
                    Color fg = i == hotBtn || on ? Color.White : UI.Text;
                    TextRenderer.DrawText(g, glyphs[i], i == 2 ? textFont : iconFont, br, Color.FromArgb(alpha, fg),
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                }
                using (var pen = new Pen(UI.Border)) g.DrawPath(pen, p);
            }
        }

        // Vẽ cảnh ra một lớp phẳng rồi "dán" lớp đó lên một mặt phẳng nghiêng trong không gian,
        // chiếu phối cảnh, cắt thành lưới ô nhỏ (mỗi ô là một hình bình hành) để GDI+ vẽ được.
        void Paint3D(Graphics g, Rectangle dst)
        {
            int lw = dst.Width, lh = dst.Height;
            if (layer == null || layer.Width != lw || layer.Height != lh)
            {
                if (layer != null) layer.Dispose();
                layer = new Bitmap(lw, lh, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            }
            using (var lg = Graphics.FromImage(layer))
            {
                lg.Clear(Color.Transparent);
                lg.SmoothingMode = SmoothingMode.AntiAlias;
                lg.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                float cx = lw / 2f, cy = lh / 2f;
                // 3D: phóng vùng bàn phím + mèo (nửa dưới cảnh) cho to, đặt vào giữa khung
                lg.TranslateTransform(cx, lh * 0.56f);
                lg.ScaleTransform((flip ? -zoom : zoom) * 1.3f, zoom * 1.3f);
                lg.TranslateTransform(-cx, -lh * 0.76f);
                draw(lg, new Rectangle(0, 0, lw, lh));
            }
            float t = (float)clock.Elapsed.TotalSeconds;
            float ay = yaw + (spin ? 0.22f * (float)Math.Sin(t * 0.6) : 0), ap = pitch;
            float cosA = (float)Math.Cos(ay), sinA = (float)Math.Sin(ay), cosP = (float)Math.Cos(ap), sinP = (float)Math.Sin(ap);
            float D = 2.4f * Math.Max(lw, lh);
            float ox = dst.X + lw / 2f + panX, oy = dst.Y + lh / 2f + panY + lh * 0.06f * sinP;
            Func<float, float, PointF> proj = delegate(float u, float v)
            {
                float x = (u - 0.5f) * lw, y = (v - 0.5f) * lh;
                float y1 = y * cosP, z1 = -y * sinP;            // ngả mặt trên ra xa
                float x2 = x * cosA + z1 * sinA, z2 = -x * sinA + z1 * cosA;
                float f = D / (D + z2);
                return new PointF(ox + x2 * f, oy + y1 * f);
            };
            // bóng mềm của "mặt bàn" bên dưới
            var c0 = proj(0.08f, 0.78f); var c1 = proj(0.92f, 0.78f); var c2 = proj(0.92f, 0.98f); var c3 = proj(0.08f, 0.98f);
            {
                float l = Math.Min(c0.X, c3.X), rr = Math.Max(c1.X, c2.X), tp = Math.Min(c0.Y, c1.Y), bt = Math.Max(c2.Y, c3.Y) + UI.D(10);
                var er = new RectangleF(l, tp, Math.Max(4, rr - l), Math.Max(4, bt - tp));
                using (var path = new GraphicsPath())
                {
                    path.AddEllipse(er);
                    using (var b = new PathGradientBrush(path) { CenterColor = Color.FromArgb(70, 0, 0, 0), SurroundColors = new[] { Color.FromArgb(0, 0, 0, 0) } })
                        g.FillPath(b, path);
                }
            }
            var oldI = g.InterpolationMode; var oldP = g.PixelOffsetMode;
            g.InterpolationMode = InterpolationMode.Bilinear;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            const int NX = 16, NY = 18;
            float cw = lw / (float)NX, ch = lh / (float)NY;
            for (int j = 0; j < NY; j++)
                for (int i = 0; i < NX; i++)
                {
                    // ô hơi tràn sang ô kế bên để không lộ đường nối
                    float u0 = i / (float)NX, v0 = j / (float)NY, u1 = (i + 1.04f) / NX, v1 = (j + 1.04f) / NY;
                    var pts = new[] { proj(u0, v0), proj(u1, v0), proj(u0, v1) };
                    try { g.DrawImage(layer, pts, new RectangleF(i * cw, j * ch, cw * 1.04f, ch * 1.04f), GraphicsUnit.Pixel); } catch { }
                }
            g.InterpolationMode = oldI; g.PixelOffsetMode = oldP;
        }
    }

    // Thẻ nền bo góc
    class CardPanel : Panel
    {
        public CardPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = UI.Card;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : UI.Bg);
            UI.Prep(g);
            using (var p = Gfx.RR(0, 0, Width - 1, Height - 1, UI.D(8)))
            {
                using (var b = new SolidBrush(UI.Card)) g.FillPath(b, p);
                using (var pen = new Pen(UI.Border)) g.DrawPath(pen, p);
            }
            if (Flash > 0)
                using (var pen = new Pen(Color.FromArgb((int)(255 * Math.Min(1f, Flash * 2)), UI.Accent), UI.D(2)))
                using (var p = Gfx.RR(1, 1, Width - 3, Height - 3, UI.D(9))) g.DrawPath(pen, p);
        }
        public float Flash;   // 0..1: viền nhấp nháy khi tìm kiếm dẫn tới thẻ này
    }

    // Thanh điều hướng bên trái
    class NavList : UiControl
    {
        readonly string[] items, icons;
        readonly Font iconFont;
        int sel, hot = -1;
        public event EventHandler SelectedChanged;
        public NavList(string[] items, string[] icons, Font font)
        {
            this.items = items; this.icons = icons; Font = font; Cursor = Cursors.Hand; BackColor = UI.Side;
            if (UI.IconFont.Length > 0) iconFont = new Font(UI.IconFont, 12f);
            itemH = UI.D(42);
            Height = items.Length * itemH;
        }
        int itemH;
        public int ItemH { get { return itemH; } set { itemH = value; Height = items.Length * itemH; Invalidate(); } }
        public int Selected { get { return sel; } set { if (sel != value) { sel = value; Invalidate(); } } }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            int h = e.Y / ItemH; if (h >= items.Length) h = -1;
            if (h != hot) { hot = h; Invalidate(); }
            base.OnMouseMove(e);
        }
        protected override void OnMouseLeave(EventArgs e) { hot = -1; base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            int i = e.Y / ItemH;
            if (i >= 0 && i < items.Length && i != sel)
            {
                Selected = i;
                if (SelectedChanged != null) SelectedChanged(this, e);
            }
            base.OnMouseDown(e);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.Clear(BackColor); UI.Prep(g);
            for (int i = 0; i < items.Length; i++)
            {
                var r = new Rectangle(UI.D(10), i * ItemH + UI.D(3), Width - UI.D(20), ItemH - UI.D(6));
                if (i == sel || i == hot)
                    using (var b = new SolidBrush(i == sel ? UI.CardHi : UI.Card)) using (var p = Gfx.RR(r.X, r.Y, r.Width, r.Height, UI.D(8))) g.FillPath(b, p);
                if (i == sel)
                    using (var b = new SolidBrush(UI.Accent)) using (var p = Gfx.RR(r.X, r.Y + r.Height * 0.28f, UI.D(3), r.Height * 0.44f, UI.D(1.5f))) g.FillPath(b, p);
                Color c = i == sel ? UI.Text : UI.Sub;
                if (iconFont != null)
                    TextRenderer.DrawText(g, icons[i], iconFont, new Rectangle(r.X + UI.D(12), r.Y, UI.D(24), r.Height), c,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, items[i], Font, new Rectangle(r.X + UI.D(44), r.Y, r.Width - UI.D(48), r.Height), c,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            }
        }
        protected override void Dispose(bool disposing) { if (disposing && iconFont != null) iconFont.Dispose(); base.Dispose(disposing); }
    }

    // Biểu đồ cột số phím mỗi ngày; rê chuột lên cột để xem ngày và số phím
    class DayChart : UiControl
    {
        List<KeyValuePair<DateTime, int>> data = new List<KeyValuePair<DateTime, int>>();
        int hot = -1;
        public Font AxisFont, TipFont;
        public DayChart() { BackColor = UI.Card; }
        public void SetData(List<KeyValuePair<DateTime, int>> d) { data = d; if (hot >= d.Count) hot = -1; Invalidate(); }

        Rectangle Plot { get { return new Rectangle(UI.D(58), UI.D(40), Width - UI.D(58) - UI.D(18), Height - UI.D(40) - UI.D(30)); } }

        static int NiceMax(int v)
        {
            if (v <= 10) return 10;
            double p = Math.Pow(10, Math.Floor(Math.Log10(v)));
            foreach (double m in new[] { 1, 2, 2.5, 5, 10 }) if (m * p >= v) return (int)(m * p);
            return (int)(10 * p);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            var pl = Plot; int h = -1;
            if (data.Count > 0 && e.X >= pl.Left && e.X < pl.Right && e.Y >= pl.Top - UI.D(10) && e.Y <= pl.Bottom + UI.D(20))
                h = Math.Min(data.Count - 1, (int)((e.X - pl.Left) / (pl.Width / (float)data.Count)));
            if (h != hot) { hot = h; Invalidate(); }
            base.OnMouseMove(e);
        }
        protected override void OnMouseLeave(EventArgs e) { hot = -1; base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : UI.Bg);
            UI.Prep(g);
            using (var b = new SolidBrush(UI.Card)) using (var p = Gfx.RR(0, 0, Width - 1, Height - 1, UI.D(10))) g.FillPath(b, p);
            if (data.Count == 0) return;

            int max = 0; foreach (var kv in data) max = Math.Max(max, kv.Value);
            int top = NiceMax(max);
            var pl = Plot;

            // tiêu đề / thông tin cột đang rê chuột
            string head = hot >= 0 ? UI.Long(data[hot].Key) + ":  " + UI.Keys(data[hot].Value) : L.T("Số phím mỗi ngày", "Keys per day");
            TextRenderer.DrawText(g, head, TipFont, new Point(UI.D(18), UI.D(12)), hot >= 0 ? UI.Text : UI.Sub, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);

            // lưới ngang + nhãn trục
            for (int k = 0; k <= 2; k++)
            {
                float y = pl.Bottom - pl.Height * k / 2f;
                using (var pen = new Pen(k == 0 ? UI.Border : Gfx.A(UI.Border, 150)) { DashStyle = k == 0 ? DashStyle.Solid : DashStyle.Dash })
                    g.DrawLine(pen, pl.Left, y, pl.Right, y);
                var lr = new Rectangle(0, (int)y - UI.D(9), pl.Left - UI.D(8), UI.D(18));
                TextRenderer.DrawText(g, L.N(top * k / 2), AxisFont, lr, UI.Sub, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            }

            float bw = pl.Width / (float)data.Count;
            float inner = Math.Max(2f, bw * 0.64f);
            for (int i = 0; i < data.Count; i++)
            {
                float x = pl.Left + i * bw;
                if (i == hot)
                    using (var b = new SolidBrush(Color.FromArgb(UI.Light ? 14 : 18, UI.Light ? Color.Black : Color.White))) g.FillRectangle(b, x, pl.Top, bw, pl.Height);
                int v = data[i].Value;
                if (v <= 0) continue;
                float h = Math.Max(2f, pl.Height * v / (float)top);
                bool today = data[i].Key == DateTime.Today;
                Color c = i == hot ? UI.AccentHi : (today ? UI.Accent : UI.Bar);
                using (var b = new SolidBrush(c)) using (var p = Gfx.RR(x + (bw - inner) / 2, pl.Bottom - h, inner, h, Math.Min(inner / 2, UI.D(4))))
                    g.FillPath(b, p);
            }

            // nhãn ngày: đầu, giữa, cuối
            foreach (int i in new[] { 0, data.Count / 2, data.Count - 1 })
            {
                string s = data[i].Key == DateTime.Today ? L.T("Hôm nay", "Today") : UI.Short(data[i].Key);
                int tw = TextRenderer.MeasureText(s, AxisFont).Width;
                int cx = (int)(pl.Left + (i + 0.5f) * bw);
                int x = Math.Max(pl.Left - UI.D(4), Math.Min(pl.Right - tw + UI.D(4), cx - tw / 2));
                TextRenderer.DrawText(g, s, AxisFont, new Point(x, pl.Bottom + UI.D(8)), UI.Sub, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            }
        }
    }

    // ================= Cửa sổ Cài đặt =================
    class SettingsForm : Form
    {
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int val, int size);
        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] static extern int SetWindowTheme(IntPtr h, string app, string id);
        [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);
        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, IntPtr l);
        [DllImport("user32.dll", EntryPoint = "SendMessageW", CharSet = CharSet.Unicode)] static extern IntPtr SendMessageStr(IntPtr h, int msg, IntPtr w, string l);

        public const int PageOverview = 0, PageCharacter = 1, PageKeyboard = 2, PageSound = 3, PageEffects = 4, PagePlay = 5, PageStats = 6, PageWindow = 7, PageGeneral = 8;
        const int LogicalW = 860, LogicalH = 660;
        int SideW { get { return welcome ? 300 : 210; } }   // màn hình chào mừng: cột trái rộng hơn để xem mèo cho rõ

        // Tên + biểu tượng (Segoe MDL2) của từng trang, dùng chung cho thanh bên và tìm kiếm
        static string[] PageNames()
        {
            return new[] { L.T("Tổng quan", "Overview"), L.T("Mèo", "Cat"), L.T("Bàn phím & chuột", "Keyboard & mouse"), L.T("Âm thanh", "Sound"), L.T("Hiệu ứng", "Effects"),
                L.T("Chơi với mèo", "Play"), L.T("Thống kê & thành tựu", "Stats & achievements"), L.T("Cửa sổ mèo", "Cat window"), L.T("Chung", "General") };
        }
        static readonly string[] PageGlyphs = { "", "", "", "", "", "", "", "", "" };
        readonly CatForm cat;
        readonly List<Action> syncers = new List<Action>();
        readonly List<Action> statsLive = new List<Action>();   // thành tựu, WPM: cập nhật mỗi giây khi đang mở trang Thống kê
        readonly List<Action> imageJobs = new List<Action>();   // vẽ lại ảnh xem trước khi ngoại hình đổi
        readonly Timer liveTimer = new Timer { Interval = 1000 };
        readonly Font fTitle, fH, fBody, fBodyBold, fSmall, fSmallBold, fBig, fTile, fTileSub;
        NavList nav;
        Panel[] pages;
        Panel results;          // trang kết quả tìm kiếm
        TextBox searchBox;
        readonly List<SearchHit> hits = new List<SearchHit>();
        readonly Timer flashTimer = new Timer { Interval = 30 };
        CardPanel flashCard;

        class SearchHit { public int Page; public Control Target; public string Title, Where, Hay; }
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
            UI.Apply(cat.LightTheme);
            fTitle = UI.Display(20f); fH = UI.Display(11.5f); fBody = UI.Body(9.75f); fBodyBold = UI.Semi(9.75f);
            fSmall = UI.Body(8.75f); fSmallBold = UI.Semi(8.5f); fBig = UI.Display(18f);
            fTile = UI.Semi(9f); fTileSub = UI.Body(8.25f);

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
            UI.Apply(cat.LightTheme);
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

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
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
                foreach (var f in new[] { fTitle, fH, fBody, fBodyBold, fSmall, fSmallBold, fBig, fTile, fTileSub }) f.Dispose();
                if (hIcon != IntPtr.Zero) { DestroyIcon(hIcon); hIcon = IntPtr.Zero; }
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
                c.KBody, c.KCap, c.KAccent, c.KPress, c.KMouse, c.KGlow, c.KTexture, c.KMouseShape, c.KFade, c.Png1, c.AccHead, c.AccNeck, c.AccFace, c.AccHeadCol, c.AccNeckCol, c.AccFaceCol, c.AccFx, c.MShape, c.MCol, c.MLight, c.MWire });
        }

        Bitmap CurrentHead(int size) { return cat.AppImage(size); }

        // ---------- Dựng giao diện ----------
        void BuildAll()
        {
            if (IsDisposed) return;
            SuspendLayout();
            var old = new List<Control>();
            foreach (Control c in Controls) old.Add(c);
            Controls.Clear();
            foreach (var c in old) c.Dispose();
            syncers.Clear(); statsLive.Clear();
            imageJobs.Clear();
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
            AddLabel(side, "v" + Assembly.GetExecutingAssembly().GetName().Version.ToString(2) + " · " + L.T("bởi ", "by ") + CatForm.Author, fSmall, UI.Sub, UI.D(21), UI.D(196));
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
            pages = new[] { pOverview, pCharacter, pKeyboard, pSound, pEffects, pPlay, pStats, pWindow, pGeneral };
            foreach (var p in pages)
            {
                p.Bounds = new Rectangle(0, 0, content.Width, content.Height);
                p.Visible = false;
                AddJumpBar(p);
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
            string[] themes = { "dark", "light", "auto" };
            Row(p, ref y, L.T("Giao diện", "Theme"),
                L.T("Màu của cửa sổ này và menu chuột phải.", "Colors of this window and the right-click menu."),
                ChipHolder(UI.Card, new[] { L.T("Tối", "Dark"), L.T("Sáng", "Light"), L.T("Theo Windows", "Follow Windows") },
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
                UI.D(56), delegate { return cat.Cfg.CatCol; }, delegate(string k) { cat.SetCatColor(k); });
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
                delegate(string k) { cat.SetKbStyle(k); });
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
                L.T("Mở dần khi bạn gõ và chơi với mèo, có quà là phụ kiện mới. Không cần điểm danh mỗi ngày.",
                    "They unlock as you type and play, some with a new accessory as a gift. No daily check-ins needed."));
            InfoRow(p, ref y, L.T("Xem lại màn hình này", "See this screen again"),
                L.T("Cài đặt › Chung › Màn hình chào mừng.", "Settings › General › Welcome screen."));
            AddSpacer(p, y);
            return p;
        }

        // ---------- Tìm kiếm ----------
        void BuildSearchBox(Panel side, int sideW)
        {
            var box = new CardPanel { Bounds = new Rectangle(UI.D(14), UI.D(222), sideW - UI.D(28), UI.D(36)) };
            side.Controls.Add(box);
            int ix = UI.D(10);
            if (UI.IconFont.Length > 0)
            {
                var ic = AddLabel(box, "", new Font(UI.IconFont, 10f), UI.Sub, ix, 0);
                ic.Top = (box.Height - ic.Height) / 2;
                ix = ic.Right + UI.D(2);
            }
            searchBox = new TextBox { BorderStyle = BorderStyle.None, BackColor = UI.Card, ForeColor = UI.Text, Font = fBody };
            searchBox.Bounds = new Rectangle(ix, (box.Height - searchBox.PreferredHeight) / 2 + 1, box.Width - ix - UI.D(10), searchBox.PreferredHeight);
            searchBox.HandleCreated += delegate
            {
                try { SendMessageStr(searchBox.Handle, 0x1501, (IntPtr)1, L.T("Tìm cài đặt…  (Ctrl+F)", "Search  (Ctrl+F)")); } catch { }
            };
            searchBox.TextChanged += delegate { ShowResults(searchBox.Text); };
            searchBox.KeyDown += delegate(object o, KeyEventArgs e)
            {
                if (e.KeyCode != System.Windows.Forms.Keys.Enter) return;
                e.SuppressKeyPress = true;
                var found = Search(searchBox.Text);
                if (found.Count > 0) GoTo(found[0]);
            };
            box.Controls.Add(searchBox);
            box.Cursor = Cursors.IBeam;
            box.Click += delegate { searchBox.Focus(); };
        }

        // Bỏ dấu tiếng Việt + chữ thường, để gõ "am thanh" vẫn ra "Âm thanh"
        static string Fold(string s)
        {
            var d = (s ?? "").ToLowerInvariant().Replace('đ', 'd').Normalize(System.Text.NormalizationForm.FormD);
            var sb = new System.Text.StringBuilder(d.Length);
            foreach (char c in d) if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);
            return sb.ToString();
        }

        // Ghi lại mọi mục, thẻ, ô chọn của các trang để tìm
        void BuildIndex()
        {
            hits.Clear();
            string[] names = PageNames();
            for (int pi = 0; pi < pages.Length; pi++)
            {
                var kids = new List<Control>();
                foreach (Control c in pages[pi].Controls) kids.Add(c);
                kids.Sort(delegate(Control a, Control b) { return a.Top.CompareTo(b.Top); });
                string section = null;
                foreach (var c in kids)
                {
                    string where = section != null ? names[pi] + " › " + section : names[pi];
                    if (c is Label)
                    {
                        if (c.Tag is string) { section = (string)c.Tag; hits.Add(new SearchHit { Page = pi, Target = c, Title = section, Where = names[pi], Hay = section }); }
                        continue;
                    }
                    var tile = c as PickTile;
                    if (tile != null) { hits.Add(new SearchHit { Page = pi, Target = c, Title = tile.Title, Where = where, Hay = tile.Title + " " + tile.Sub + " " + section }); continue; }
                    if (c is CardPanel)
                    {
                        string title = null, first = null;
                        var sb = new System.Text.StringBuilder();
                        Collect(c, sb, ref title, ref first);
                        hits.Add(new SearchHit { Page = pi, Target = c, Title = title ?? first ?? section ?? names[pi], Where = where, Hay = sb + " " + section });
                    }
                }
            }
        }

        void Collect(Control c, System.Text.StringBuilder sb, ref string title, ref string first)
        {
            foreach (Control k in c.Controls)
            {
                var l = k as Label;
                if (l != null)
                {
                    sb.Append(l.Text).Append(' ');
                    if (title == null && l.Font == fBodyBold) title = l.Text;
                    if (first == null && l.Font == fBody) first = l.Text;
                }
                else if (k is Chip) sb.Append(k.Text).Append(' ');
                else if (k is PickTile) sb.Append(((PickTile)k).Title).Append(' ');
                Collect(k, sb, ref title, ref first);
            }
        }

        List<SearchHit> Search(string q)
        {
            var found = new List<SearchHit>();
            var words = Fold(q).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (words.Length == 0) return found;
            string fq = string.Join(" ", words);
            var top = new List<SearchHit>();
            foreach (var h in hits)
            {
                string hay = Fold(h.Title + " " + h.Where + " " + h.Hay);
                bool all = true;
                foreach (var w in words) if (hay.IndexOf(w, StringComparison.Ordinal) < 0) { all = false; break; }
                if (!all) continue;
                if (Fold(h.Title).Contains(fq)) top.Add(h); else found.Add(h);   // khớp tên lên trước
            }
            top.AddRange(found);
            return top;
        }

        void ShowResults(string q)
        {
            if (results == null) return;
            if (q.Trim().Length == 0) { ShowPage(page); return; }
            results.SuspendLayout();
            var old = new List<Control>();
            foreach (Control c in results.Controls) old.Add(c);
            results.Controls.Clear();
            foreach (var c in old) c.Dispose();
            results.AutoScrollPosition = Point.Empty;
            var found = Search(q);
            AddLabel(results, L.T("Tìm kiếm", "Search"), fTitle, UI.Text, X0 - UI.D(2), UI.D(24));
            AddLabel(results, found.Count == 0 ? L.T("Không thấy cài đặt nào khớp với “" + q.Trim() + "”. Thử từ khác, có dấu hay không dấu đều được.",
                                                    "Nothing matches “" + q.Trim() + "”. Try another word.")
                                               : L.T(found.Count + " kết quả cho “" + q.Trim() + "”. Bấm để tới chỗ đó, Enter để tới kết quả đầu.",
                                                    found.Count + " results for “" + q.Trim() + "”. Click to jump there; Enter opens the first."),
                fSmall, UI.Sub, X0, UI.D(62), PageW);
            int y = UI.D(98);
            for (int i = 0; i < found.Count && i < 60; i++)
            {
                var h = found[i];
                var card = new CardPanel { Bounds = new Rectangle(X0, y, PageW, UI.D(58)), Cursor = Cursors.Hand };
                results.Controls.Add(card);
                var t1 = AddLabel(card, h.Title, fBodyBold, UI.Text, UI.D(20), UI.D(10), PageW - UI.D(40));
                var t2 = AddLabel(card, h.Where, fSmall, UI.Sub, UI.D(20), UI.D(33), PageW - UI.D(40));
                t1.AutoSize = t2.AutoSize = false; t1.Width = t2.Width = PageW - UI.D(40); t1.AutoEllipsis = t2.AutoEllipsis = true;
                t1.Height = UI.D(22); t2.Height = UI.D(18);
                EventHandler go = delegate { GoTo(h); };
                card.Click += go; t1.Click += go; t2.Click += go;
                t1.Cursor = t2.Cursor = Cursors.Hand;
                y += UI.D(66);
            }
            for (int k = 0; k < pages.Length; k++) pages[k].Visible = false;
            results.Visible = true;
            results.BringToFront();
            results.ResumeLayout();
        }

        public void TrySearch(string q, bool go)
        {
            searchBox.Text = q;
            if (go) { var f = Search(q); if (f.Count > 0) GoTo(f[0]); }
        }

        // Mở trang có mục đó, cuộn tới và cho viền nháy sáng
        void GoTo(SearchHit h)
        {
            ShowPage(h.Page);
            var p = pages[h.Page];
            int abs = h.Target.Top - p.AutoScrollPosition.Y;
            p.AutoScrollPosition = new Point(0, Math.Max(0, abs - UI.D(80)));
            var card = h.Target as CardPanel;
            if (card == null)
            {
                // mục / ô chọn: nháy thẻ gần nhất ngay dưới nó
                foreach (Control c in p.Controls)
                    if (c is CardPanel && c.Top >= h.Target.Top && (card == null || c.Top < card.Top)) card = (CardPanel)c;
                if (h.Target is PickTile) card = null;
            }
            if (flashCard != null && !flashCard.IsDisposed) { flashCard.Flash = 0; flashCard.Invalidate(); }
            flashCard = card;
            if (card != null) { card.Flash = 1f; card.Invalidate(); flashTimer.Start(); }
        }

        void SetWindowIcon()
        {
            using (var bmp = CurrentHead(32))
            {
                IntPtr h = bmp.GetHicon();
                Icon = Icon.FromHandle(h);
                if (hIcon != IntPtr.Zero) DestroyIcon(hIcon);
                hIcon = h;
            }
        }

        int X0 { get { return UI.D(32); } }
        int PageW { get { return ClientSize.Width - UI.D(SideW) - 2 * UI.D(32) - SystemInformation.VerticalScrollBarWidth; } }

        Label AddLabel(Control parent, string text, Font f, Color c, int x, int y, int maxW = 0)
        {
            var l = new Label { Text = text, Font = f, ForeColor = c, BackColor = parent.BackColor, AutoSize = true, Location = new Point(x, y), UseMnemonic = false };
            if (maxW > 0) l.MaximumSize = new Size(maxW, 0);
            parent.Controls.Add(l);
            return l;
        }

        Panel NewPage(string title, string sub, out int y)
        {
            var p = new Panel { BackColor = UI.Bg, AutoScroll = true };
            p.HandleCreated += delegate { try { SetWindowTheme(p.Handle, ScrollTheme, null); } catch { } }; // thanh cuộn theo giao diện
            AddLabel(p, title, fTitle, UI.Text, X0 - UI.D(2), UI.D(24));
            var subL = AddLabel(p, sub, fSmall, UI.Sub, X0, UI.D(62), PageW);
            y = Math.Max(UI.D(98), subL.Bottom + UI.D(16));   // mô tả dài 2 dòng thì đẩy nội dung xuống
            p.Tag = y;                                         // chỗ chèn thanh "Trên trang này"
            return p;
        }

        // Thanh "Trên trang này": mỗi mục của trang là một nút, bấm là cuộn tới đúng mục đó.
        // Giúp biết ngay trang có gì và chỉnh ở đâu, không phải cuộn dò.
        void AddJumpBar(Panel p)
        {
            if (!(p.Tag is int)) return;
            int y0 = (int)p.Tag;
            var secs = new List<Label>();
            foreach (Control c in p.Controls) { var l = c as Label; if (l != null && l.Tag is string && l.Top >= y0) secs.Add(l); }
            if (secs.Count < 3) return;
            secs.Sort(delegate(Label a, Label b) { return a.Top.CompareTo(b.Top); });
            var holder = new Panel { BackColor = p.BackColor };
            int x = 0, yy = 0, maxW = PageW, h = 0;
            foreach (var s in secs)
            {
                var target = s;
                var chip = new Chip((string)s.Tag, fSmall);
                chip.Height = UI.D(28);
                if (x > 0 && x + chip.Width > maxW) { x = 0; yy += chip.Height + UI.D(6); }
                chip.Location = new Point(x, yy);
                chip.Click += delegate
                {
                    int abs = target.Top - p.AutoScrollPosition.Y;
                    p.AutoScrollPosition = new Point(0, Math.Max(0, abs - UI.D(16)));
                };
                holder.Controls.Add(chip);
                x += chip.Width + UI.D(6);
                h = Math.Max(h, chip.Bottom + 1);
            }
            holder.Bounds = new Rectangle(X0, y0 - UI.D(4), maxW, h);
            int shift = h + UI.D(14);
            foreach (Control c in p.Controls) if (c.Top >= y0 - UI.D(4)) c.Top += shift;
            p.Controls.Add(holder);
        }

        // Gọn: ẩn bớt chữ giải thích (trừ màn hình chào mừng, nơi cần giải thích)
        bool Compact { get { return !welcome && !cat.Cfg.ShowHelp; } }
        bool forceDesc;   // vài dòng có mô tả là số liệu sống (cá, WPM): luôn hiện
        readonly ToolTip helpTip = new ToolTip { AutoPopDelay = 30000, InitialDelay = 150, ReshowDelay = 50 };

        void Section(Panel p, ref int y, string text, string note = null)
        {
            var sl = AddLabel(p, text.ToUpper(L.Culture), fSmallBold, UI.Sub, X0 + UI.D(2), y);
            sl.Tag = text;  // Tag: tên mục cho tìm kiếm
            y += UI.D(24);
            if (note != null && Compact) { helpTip.SetToolTip(sl, note); sl.Text += "  ⓘ"; sl.Cursor = Cursors.Help; note = null; }
            if (note != null)
            {
                var l = AddLabel(p, note, fSmall, UI.Sub, X0 + UI.D(2), y, PageW);
                y += l.Height + UI.D(10);
            }
        }

        // Tiêu đề nhỏ cho một nhóm ô chọn
        void SubLabel(Panel p, ref int y, string text)
        {
            var l = AddLabel(p, text, fBodyBold, UI.Text, X0 + UI.D(2), y);
            y += l.Height + UI.D(8);
        }

        // Một dòng cài đặt: tiêu đề, mô tả, control bên phải và (tuỳ chọn) control phía dưới
        CardPanel Row(Panel page, ref int y, string title, string desc, Control right, Control below = null, int belowH = 0)
        {
            if (gridRows && Compact && !forceDesc && right is Toggle && below == null) return GridToggleRow(page, ref y, title, desc, (Toggle)right);
            bool compact = Compact && !forceDesc && right != null || Compact && !forceDesc && below != null;
            int baseH = compact ? UI.D(54) : UI.D(70), h = baseH + belowH;
            var card = new CardPanel { Bounds = new Rectangle(X0, y, PageW, h) };
            page.Controls.Add(card);
            int textW = PageW - UI.D(40) - (right != null ? right.Width + UI.D(20) : 0);
            if (compact)
            {
                // gọn: chỉ tiêu đề; giải thích nằm trong ⓘ (trỏ chuột vào để đọc)
                var tl = AddLabel(card, title, fBodyBold, UI.Text, UI.D(20), 0, textW - UI.D(26));
                tl.Top = (baseH - tl.Height) / 2;
                if (!string.IsNullOrEmpty(desc))
                {
                    var info = AddLabel(card, "ⓘ", fBody, UI.Sub, tl.Right + UI.D(4), tl.Top);
                    info.Cursor = Cursors.Help;
                    helpTip.SetToolTip(info, desc); helpTip.SetToolTip(tl, desc);
                    // vẫn giữ một nhãn mô tả ẩn để tìm kiếm (Ctrl+F) còn tìm theo nội dung
                    AddLabel(card, desc, fSmall, UI.Sub, 0, 0).Visible = false;
                }
            }
            else
            {
                AddLabel(card, title, fBodyBold, UI.Text, UI.D(20), UI.D(14), textW);
                var dl = AddLabel(card, desc, fSmall, UI.Sub, UI.D(20), UI.D(38), textW);
                if (dl.Bottom + UI.D(14) > baseH) { baseH = dl.Bottom + UI.D(14); h = baseH + belowH; card.Height = h; }
            }
            if (right != null)
            {
                right.Location = new Point(PageW - UI.D(20) - right.Width, (baseH - right.Height) / 2);
                card.Controls.Add(right);
            }
            if (below != null)
            {
                below.Location = new Point(UI.D(20), baseH - UI.D(4));
                card.Controls.Add(below);
            }
            y += h + UI.D(10);
            return card;
        }

        // Một hàng nút chọn một trong nhiều
        List<Chip> ChipRow(Control parent, int x, int y, string[] labels, Action<int> pick, Func<int> current)
        {
            var chips = new List<Chip>();
            for (int i = 0; i < labels.Length; i++)
            {
                int idx = i;
                var c = new Chip(labels[i], fBody) { Location = new Point(x, y) };
                c.Click += delegate { pick(idx); };
                parent.Controls.Add(c);
                chips.Add(c);
                x += c.Width + UI.D(8);
            }
            if (current != null)
                syncers.Add(delegate { int cur = current(); for (int i = 0; i < chips.Count; i++) chips[i].Selected = i == cur; });
            return chips;
        }

        // maxW > 0: tự xuống dòng khi hàng nút dài quá
        Panel ChipHolder(Color bg, string[] labels, Action<int> pick, Func<int> current, int maxW = 0)
        {
            var holder = new Panel { BackColor = bg };
            var chips = ChipRow(holder, 0, 0, labels, pick, current);
            int w = 0, h = 0;
            if (maxW > 0)
            {
                int x = 0, y = 0;
                foreach (var c in chips)
                {
                    if (x > 0 && x + c.Width > maxW) { x = 0; y += c.Height + UI.D(8); }
                    c.Location = new Point(x, y);
                    x += c.Width + UI.D(8);
                }
            }
            foreach (var c in chips) { w = Math.Max(w, c.Right + 1); h = Math.Max(h, c.Bottom + 1); }
            holder.Size = new Size(w, h);
            return holder;
        }

        // Bề rộng còn lại cho hàng nút trong FieldCard (trừ lề và cột nhãn)
        int LineW { get { return PageW - 2 * UI.D(20) - UI.D(118); } }

        Toggle MakeToggle(Func<bool> get, Action<bool> set)
        {
            var t = new Toggle();
            t.Changed += delegate { set(t.On); };
            syncers.Add(delegate { t.On = get(); });
            return t;
        }

        static string Hex(Color c) { return c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2"); }

        static void Split(string name, out string a, out string b)
        {
            int i = name.IndexOf(" · ");
            if (i > 0) { a = name.Substring(0, i); b = name.Substring(i + 3); } else { a = name; b = ""; }
        }

        // Lưới ô chọn có ảnh
        void TileGrid(Panel p, ref int y, string[] keys, Func<string, string[]> text, Func<string, Bitmap> image, int imgH,
            Func<string> selected, Action<string> click, Func<string, string> locked = null)
        {
            int tw = UI.D(130), cols = Math.Max(1, (PageW + UI.D(12)) / (tw + UI.D(12)));
            int gap = cols > 1 ? (PageW - cols * tw) / (cols - 1) : 0;
            var tiles = new List<PickTile>();
            int th = 0;
            for (int i = 0; i < keys.Length; i++)
            {
                string key = keys[i];
                var tx = text(key);
                var tile = new PickTile(key, tx[0], tx[1], fTile, fTileSub, tw, imgH);
                tile.Location = new Point(X0 + (i % cols) * (tw + gap), y + (i / cols) * (tile.Height + UI.D(12)));
                tile.Click += delegate { click(key); };
                p.Controls.Add(tile);
                tiles.Add(tile);
                th = tile.Height;
            }
            imageJobs.Add(delegate { foreach (var t in tiles) t.SetImage(image(t.Key)); });
            syncers.Add(delegate { string s = selected(); foreach (var t in tiles) { t.Selected = t.Key == s; if (locked != null) t.Lock = locked(t.Key); } });
            y += ((keys.Length + cols - 1) / cols) * (th + UI.D(12)) + UI.D(12);
        }

        ColorField MakeColor(Color bg, Func<string> get, Action<Color> set)
        {
            var f = new ColorField(bg, fBody);
            f.Picked += delegate(Color c) { set(c); };
            syncers.Add(delegate { f.Value = Gfx.C(get()); });
            return f;
        }

        // Thẻ nhập màu: lưới 2 cột "nhãn + ô màu", rồi các hàng nút chọn kéo dài hết chiều ngang
        void FieldCard(Panel p, ref int y, string[] labels, Control[] fields, string[] lineLabels, Control[] lines)
        {
            var card = new CardPanel { Bounds = new Rectangle(X0, y, PageW, 10) };
            p.Controls.Add(card);
            int pad = UI.D(20), colW = (PageW - 2 * pad) / 2, rowH = UI.D(42), labelW = UI.D(118);
            int cy = UI.D(14);
            for (int i = 0; i < fields.Length; i++)
            {
                int x = pad + (i % 2) * colW, ry = cy + (i / 2) * rowH;
                var l = AddLabel(card, labels[i], fBody, UI.Text, x, 0, labelW - UI.D(6));
                l.Top = ry + (fields[i].Height - l.Height) / 2;
                fields[i].Location = new Point(x + labelW, ry);
                card.Controls.Add(fields[i]);
            }
            cy += ((fields.Length + 1) / 2) * rowH + UI.D(4);
            for (int i = 0; i < lines.Length; i++)
            {
                var l = AddLabel(card, lineLabels[i], fBody, UI.Text, pad, 0, labelW - UI.D(6));
                l.Top = cy + (lines[i].Height - l.Height) / 2;
                lines[i].Location = new Point(pad + labelW, cy);
                card.Controls.Add(lines[i]);
                cy += lines[i].Height + UI.D(12);
            }
            card.Height = cy + UI.D(4);
            y += card.Height + UI.D(18);
        }

        // Thẻ bật/tắt gọn kiểu trang Tổng quan: (biểu tượng), tên, công tắc. Bấm chỗ nào trên thẻ cũng bật/tắt.
        CardPanel ToggleCard(Panel p, Rectangle r, string glyph, string title, string tip, Toggle tg)
        {
            var card = new CardPanel { Bounds = r, Cursor = Cursors.Hand };
            p.Controls.Add(card);
            int tx = UI.D(16);
            if (!string.IsNullOrEmpty(glyph) && UI.IconFont.Length > 0)
            {
                var ic = AddLabel(card, glyph, new Font(UI.IconFont, 12f), UI.Accent, UI.D(14), 0);
                ic.Top = (r.Height - ic.Height) / 2; tx = ic.Right + UI.D(8);
                ic.Click += delegate { tg.Flip(); };
            }
            var tl = AddLabel(card, title, fBodyBold, UI.Text, tx, 0, r.Width - tx - tg.Width - UI.D(30));
            if (tl.Height + UI.D(16) > r.Height) card.Height = tl.Height + UI.D(16);
            tl.Top = (card.Height - tl.Height) / 2;
            tl.Cursor = Cursors.Hand;
            tg.Location = new Point(r.Width - UI.D(14) - tg.Width, (card.Height - tg.Height) / 2);
            card.Controls.Add(tg);
            card.Click += delegate { tg.Flip(); };
            tl.Click += delegate { tg.Flip(); };
            if (!string.IsNullOrEmpty(tip))
            {
                helpTip.SetToolTip(card, tip); helpTip.SetToolTip(tl, tip);
                AddLabel(card, tip, fSmall, UI.Sub, 0, 0).Visible = false; // để ô tìm kiếm còn tìm theo nội dung
            }
            return card;
        }

        // Lưới thẻ bật/tắt 2 cột
        void ToggleGrid(Panel p, ref int y, string[] names, string[] glyphs, string[] tips, Func<bool>[] gets, Action<bool>[] sets)
        {
            int gap = UI.D(12), qw = (PageW - gap) / 2, qh = UI.D(50), rowY = y, rowH = 0;
            for (int i = 0; i < names.Length; i++)
            {
                if (i % 2 == 0 && i > 0) { rowY += rowH + UI.D(10); rowH = 0; }
                var card = ToggleCard(p, new Rectangle(X0 + (i % 2) * (qw + gap), rowY, qw, qh), glyphs != null ? glyphs[i] : null, names[i],
                    tips != null ? tips[i] : null, MakeToggle(gets[i], sets[i]));
                rowH = Math.Max(rowH, card.Height);
            }
            y = rowY + rowH + UI.D(22);
        }

        // Từ trang Bàn phím trở xuống: dòng có công tắc (không kèm gì bên dưới) xếp thành thẻ 2 cột như trang Tổng quan
        bool gridRows;
        Panel gridPage; int gridTopY, gridEndY, gridH;
        CardPanel GridToggleRow(Panel page, ref int y, string title, string desc, Toggle tg)
        {
            int gap = UI.D(12), qw = (PageW - gap) / 2, qh = UI.D(50);
            bool second = gridPage == page && gridEndY == y;
            var card = ToggleCard(page, new Rectangle(second ? X0 + qw + gap : X0, second ? gridTopY : y, qw, qh), null, title, desc, tg);
            if (second)
            {
                gridPage = null;
                int bottom = gridTopY + Math.Max(gridH, card.Height) + UI.D(10);
                if (bottom > y) y = bottom;
            }
            else
            {
                gridPage = page; gridTopY = y; gridH = card.Height;
                y += card.Height + UI.D(10); gridEndY = y;
            }
            return card;
        }

        // ---------- Biểu cảm của mèo ----------
        void ExprCards(Panel p, ref int y)
        {
            var ids = CatForm.ExprIds;
            int gap = UI.D(12), cw = (PageW - gap) / 2, ch = UI.D(58);
            var cards = new List<ExprCard>();
            for (int i = 0; i < ids.Length; i++)
            {
                string id = ids[i];
                var c = new ExprCard(CatForm.ExprName(id), fBodyBold, fSmall) { Bounds = new Rectangle(X0 + (i % 2) * (cw + gap), y + (i / 2) * (ch + UI.D(10)), cw, ch) };
                c.Click += delegate
                {
                    var pop = new FacePopup(cat, id, delegate(int? f) { cat.SetExpr(id, f); });
                    var wa = Screen.FromControl(this).WorkingArea;
                    var pt = c.PointToScreen(new Point(0, c.Height + UI.D(4)));
                    if (pt.Y + pop.Height > wa.Bottom) pt.Y = c.PointToScreen(Point.Empty).Y - pop.Height - UI.D(4);
                    pt.X = Math.Max(wa.Left, Math.Min(pt.X, wa.Right - pop.Width));
                    pt.Y = Math.Max(wa.Top, pt.Y);
                    pop.Location = pt;
                    pop.Show(this);
                };
                p.Controls.Add(c);
                cards.Add(c);
                AddLabel(p, CatForm.ExprName(id), fSmall, UI.Sub, 0, 0).Visible = false; // cho ô tìm kiếm
            }
            Action refresh = delegate
            {
                for (int i = 0; i < ids.Length; i++)
                {
                    int? ch2 = cat.ExprChoice(ids[i]);
                    int face = ch2 ?? CatForm.ExprDefault(ids[i]);
                    string sub = CatForm.FaceName(face) + (ch2 == null ? L.T(" · mặc định", " · default") : "");
                    cards[i].Set(face, sub, !cat.Cfg.ExprOn, delegate(int f) { return cat.FaceImage(f, UI.D(40)); });
                }
            };
            syncers.Add(refresh);
            imageJobs.Add(delegate { foreach (var c in cards) c.Face = int.MinValue; refresh(); }); // đổi loại mèo: vẽ lại mặt
            y += ((ids.Length + 1) / 2) * (ch + UI.D(10)) + UI.D(4);
            var reset = new Chip(L.T("Về mặc định", "Reset all"), fBody);
            reset.Click += delegate { cat.ResetExpr(); Sync(); };
            reset.Location = new Point(X0, y); p.Controls.Add(reset);
            y += reset.Height + UI.D(22);
        }

        // ---------- Sao lưu: xuất / nhập cài đặt ----------
        void ExportSettings()
        {
            using (var d = new SaveFileDialog
            {
                Title = L.T("Xuất cài đặt", "Export settings"), FileName = "MeoGoPhim-caidat.txt",
                Filter = L.T("File cài đặt", "Settings file") + " (*.txt)|*.txt", OverwritePrompt = true
            })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    cat.Cfg.Export(d.FileName);
                    MessageBox.Show(this, L.T("Đã lưu cài đặt ra:\n" + d.FileName + "\n\nMang file này sang máy khác rồi bấm \"Nhập từ file…\" là có y hệt (không kèm số liệu, thành tựu).",
                        "Settings saved to:\n" + d.FileName + "\n\nOn another PC, click \"Import from file…\" to get the same setup (stats and achievements stay out)."), Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex) { MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            }
        }

        void ImportSettings()
        {
            using (var d = new OpenFileDialog
            {
                Title = L.T("Nhập cài đặt", "Import settings"), CheckFileExists = true,
                Filter = L.T("File cài đặt", "Settings file") + " (*.txt)|*.txt|" + L.T("Mọi file", "All files") + " (*.*)|*.*"
            })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                int n;
                try { n = cat.ImportSettings(d.FileName); }
                catch (Exception ex) { MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                if (n < 0)
                    MessageBox.Show(this, L.T("File này không phải file cài đặt của Mèo Gõ Phím.", "This isn't a Typing Cat settings file."), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // ---------- Trang: Nhân vật ----------
        Panel BuildCharacter()
        {
            int y;
            var p = NewPage(L.T("Mèo", "Cat"),
                L.T("Chọn loại mèo, màu lông, phụ kiện và tên. Hoặc dùng ảnh nhân vật của riêng bạn (PNG nền trong suốt).",
                    "Pick a breed, fur colors, accessories and a name. Or use your own character image (a PNG with a transparent background)."), out y);

            // ----- Random phối đồ -----
            Section(p, ref y, L.T("Random phối đồ", "Random outfit"),
                L.T("Bấm để bốc thăm một bộ mới. Không ưng thì bấm tiếp, mọi thứ vẫn chỉnh tay được ở dưới.",
                    "Roll a new look. Don't like it? Roll again; everything can still be tweaked by hand below."));
            FieldCard(p, ref y, new string[0], new Control[0],
                new[] { L.T("Bốc thăm", "Roll") },
                new Control[] {
                    ChipHolder(UI.Card, new[] { L.T("🎲 Tất cả", "🎲 Everything"), L.T("Loại mèo", "Cat"), L.T("Phụ kiện", "Accessories"),
                        L.T("Bàn phím & chuột", "Keyboard & mouse"), L.T("Hiệu ứng", "Effects") },
                        delegate(int i) { cat.Randomize(i == 0 ? 15 : 1 << (i - 1)); }, delegate { return -1; }, LineW) });

            Section(p, ref y, L.T("Loại mèo", "Cat breed"),
                L.T("Dùng khi chưa chọn ảnh nhân vật. Mỗi loại có màu lông, hoạ tiết, dáng tai, màu mắt riêng. Đổi màu lông hoặc sọc bên dưới sẽ tự chuyển sang Tùy chỉnh.",
                    "Used when no character image is chosen. Each breed has its own fur, pattern, ears and eye color. Changing the fur or stripe color below switches to Custom."));
            var colIds = new List<string>();
            foreach (var c in CatColors.All) colIds.Add(c.Id);
            colIds.Add("custom");
            TileGrid(p, ref y, colIds.ToArray(),
                delegate(string k) { return k == "custom" ? new[] { L.T("Tùy chỉnh", "Custom"), L.T("Màu của bạn", "Your colors") } : new[] { CatColors.Find(k).DisplayName, "" }; },
                delegate(string k) { return MiniCat.Icon(k == "custom" ? CatColors.Custom(cat.Cfg.CFur, cat.Cfg.CStripe) : CatColors.Find(k), UI.D(54)); },
                UI.D(56), delegate { return cat.Cfg.CatCol; }, delegate(string k) { cat.SetCatColor(k); });
            FieldCard(p, ref y,
                new[] { L.T("Lông", "Fur"), L.T("Sọc & chóp đuôi", "Stripes & tail tip") },
                new Control[] {
                    MakeColor(UI.Card, delegate { return Hex(cat.CurrentCat.Fur); }, delegate(Color c) { cat.SetCatCustom(false, c); }),
                    MakeColor(UI.Card, delegate { return Hex(cat.CurrentCat.Stripe); }, delegate(Color c) { cat.SetCatCustom(true, c); }) },
                new string[0], new Control[0]);

            Section(p, ref y, L.T("Phụ kiện", "Accessories"),
                L.T("Đeo thêm đồ cho mèo. Mỗi nhóm chọn một món, phối thoải mái. Vài món có ổ khoá là quà của thành tựu: chơi với mèo là tự mở, không cần điểm danh.",
                    "Dress up the cat. Pick one item per group and mix freely. Items with a lock are achievement rewards; they unlock as you play, no daily check-ins."));
            string[][] accIds = { CatAcc.HeadIds, CatAcc.NeckIds, CatAcc.FaceIds };
            string[] accGroups = { L.T("Trên đầu", "Head"), L.T("Ở cổ", "Neck"), L.T("Kính", "Glasses") };
            for (int slot = 0; slot < 3; slot++)
            {
                int sl = slot;
                SubLabel(p, ref y, accGroups[sl]);
                TileGrid(p, ref y, accIds[sl],
                    delegate(string k) { return new[] { CatAcc.Name(k), "" }; },
                    delegate(string k)
                    {
                        var a = new CatAcc();
                        if (sl == 0) a.Head = k; else if (sl == 1) a.Neck = k; else a.Face = k;
                        var cur = cat.CurrentAcc;
                        a.HeadCol = cur.HeadCol; a.NeckCol = cur.NeckCol; a.FaceCol = cur.FaceCol; a.Fx = cur.Fx;
                        return MiniCat.Icon(cat.CurrentCat, UI.D(54), a, sl == 0);
                    },
                    UI.D(56),
                    delegate { return sl == 0 ? cat.Cfg.AccHead : sl == 1 ? cat.Cfg.AccNeck : cat.Cfg.AccFace; },
                    delegate(string k) { cat.SetAccessory(sl, k); },
                    delegate(string k)
                    {
                        if (!CatAcc.IsLocked(k)) return null;
                        var a = CatForm.AchForReward(k);
                        return a != null ? a.How : L.T("Chưa mở khoá", "Locked");
                    });
            }

            // Màu riêng cho từng nhóm + hiệu ứng phụ kiện
            Func<int, Func<string>> accHex = delegate(int sl)
            {
                return delegate
                {
                    var a = cat.CurrentAcc; var c = a.Col(sl);
                    return Hex(c.IsEmpty ? CatAcc.DefaultColor(a.Id(sl)) : c);
                };
            };
            FieldCard(p, ref y,
                new[] { L.T("Màu đồ trên đầu", "Head item color"), L.T("Màu đồ ở cổ", "Neck item color"), L.T("Màu kính", "Glasses color") },
                new Control[] {
                    MakeColor(UI.Card, accHex(0), delegate(Color c) { cat.SetAccessoryColor(0, c); }),
                    MakeColor(UI.Card, accHex(1), delegate(Color c) { cat.SetAccessoryColor(1, c); }),
                    MakeColor(UI.Card, accHex(2), delegate(Color c) { cat.SetAccessoryColor(2, c); }) },
                new[] { L.T("Về màu gốc", "Reset color"), L.T("Hiệu ứng đồ", "Item effect") },
                new Control[] {
                    ChipHolder(UI.Card, new[] { L.T("Đồ trên đầu", "Head"), L.T("Đồ ở cổ", "Neck"), L.T("Kính", "Glasses"), L.T("Tất cả", "All") },
                        delegate(int i) { if (i == 3) for (int s = 0; s < 3; s++) cat.SetAccessoryColor(s, Color.Empty); else cat.SetAccessoryColor(i, Color.Empty); },
                        delegate { return -1; }, LineW),
                    ChipHolder(UI.Card, AccFxNames(), delegate(int i) { cat.SetAccessoryFx(CatAcc.FxIds[i]); },
                        delegate { return Array.IndexOf(CatAcc.FxIds, cat.Cfg.AccFx); }, LineW) });

            Section(p, ref y, L.T("Tên", "Name"));
            var name = new TextBox { Font = fBody, BackColor = UI.Field, ForeColor = UI.Text, BorderStyle = BorderStyle.FixedSingle, Width = UI.D(220), MaxLength = 24 };
            name.TextChanged += delegate { cat.SetPetName(name.Text); };
            syncers.Add(delegate { if (!name.Focused && name.Text != cat.Cfg.PetName) name.Text = cat.Cfg.PetName; });
            Row(p, ref y, L.T("Tên nhân vật", "Character name"),
                L.T("Hiện trên đầu khi bạn bấm vào nhân vật, và ở biểu tượng dưới khay.", "Shown above its head when you click it, and on the tray icon."), name);

            Section(p, ref y, L.T("Ảnh nhân vật riêng", "Own character image"),
                L.T("Nên dùng ảnh PNG nền trong suốt; phần dưới ảnh sẽ nằm sau bàn phím. Bạn tự chịu trách nhiệm về bản quyền của ảnh.",
                    "A PNG with a transparent background works best; the bottom of the image sits behind the keyboard. You are responsible for the image's copyright."));

            var mainBtns = new Panel { BackColor = UI.Card };
            var mb = ChipRow(mainBtns, 0, 0, new[] { L.T("Chọn ảnh…", "Choose image…"), L.T("Bỏ ảnh", "Remove") },
                delegate(int i) { if (i == 0) PickPng(0); else cat.SetPng(0, null); }, null);
            mainBtns.Size = new Size(mb[1].Right + 1, mb[1].Height + 1);
            Row(p, ref y, L.T("Ảnh nhân vật", "Character image"),
                L.T("Có ảnh thì dùng ảnh thay cho mèo trắng. Bỏ ảnh để quay lại mèo.", "When set, the image replaces the white cat. Remove it to bring the cat back."), mainBtns);

            var typingBtns = new Panel { BackColor = UI.Card };
            var tb = ChipRow(typingBtns, 0, 0, new[] { L.T("Chọn ảnh…", "Choose image…"), L.T("Bỏ ảnh", "Remove") },
                delegate(int i) { if (i == 0) PickPng(1); else cat.SetPng(1, null); }, null);
            typingBtns.Size = new Size(tb[1].Right + 1, tb[1].Height + 1);
            Row(p, ref y, L.T("Ảnh khi đang gõ (tuỳ chọn)", "Image while typing (optional)"),
                L.T("Đổi sang ảnh này khi bạn gõ phím, ví dụ tư thế đang gõ.", "Switches to this image while you type, e.g. a typing pose."), typingBtns);

            float[] scales = { 0.8f, 1f, 1.2f };
            Row(p, ref y, L.T("Cỡ ảnh", "Image size"), L.T("Phóng to hoặc thu nhỏ ảnh nhân vật.", "Make the character image bigger or smaller."),
                ChipHolder(UI.Card, new[] { L.T("Nhỏ", "Small"), L.T("Vừa", "Medium"), L.T("Lớn", "Large") },
                    delegate(int i) { cat.SetPngScale(scales[i]); },
                    delegate { for (int k = 0; k < scales.Length; k++) if (Math.Abs(cat.Cfg.PngScale - scales[k]) < 0.01f) return k; return -1; }));
            Row(p, ref y, L.T("Hiện tay gõ phím", "Show typing hands"),
                L.T("Hai bàn tay nhỏ gõ theo phím bạn bấm.", "Two little hands tap the keys you press."),
                MakeToggle(delegate { return cat.Cfg.PngHands; }, delegate(bool on) { cat.SetPngHands(on); }));
            Row(p, ref y, L.T("Màu tay", "Hand color"),
                L.T("Nhập mã màu (ví dụ #FFE2D0) hoặc bấm ô màu để chọn.", "Type a color code (e.g. #FFE2D0) or click the swatch to pick."),
                MakeColor(UI.Card, delegate { return cat.Cfg.HandCol; }, delegate(Color c) { cat.SetHandColor(c); }));

            AddSpacer(p, y);
            return p;
        }

        // Kích thước cửa sổ nhân vật: ô nhập % (30 – 300) + các mức có sẵn
        void SizeRow(Panel p, ref int y)
        {
            var holder = new Panel { BackColor = UI.Card };
            var num = new NumericUpDown
            {
                Minimum = (decimal)(Settings.MinScale * 100), Maximum = (decimal)(Settings.MaxScale * 100), Increment = 5, Width = UI.D(72), Font = fBody,
                BackColor = UI.Field, ForeColor = UI.Text, BorderStyle = BorderStyle.FixedSingle, TextAlign = HorizontalAlignment.Center
            };
            holder.Controls.Add(num);
            var unit = AddLabel(holder, "%", fBody, UI.Sub, num.Width + UI.D(8), 0);
            unit.Top = (num.Height - unit.Height) / 2;
            holder.Size = new Size(unit.Right + UI.D(2), num.Height);
            bool syncing = false;
            num.ValueChanged += delegate { if (!syncing) cat.SetScale((float)num.Value / 100f); };
            syncers.Add(delegate
            {
                decimal v = Math.Max(num.Minimum, Math.Min(num.Maximum, (decimal)Math.Round(cat.Cfg.Scale * 100)));
                if (num.Value != v) { syncing = true; num.Value = v; syncing = false; }
            });
            float[] winScales = { 0.5f, 0.75f, 1f, 1.25f, 1.5f, 2f, 3f };
            var chips = ChipHolder(UI.Card, new[] { "50%", "75%", "100%", "125%", "150%", "200%", "300%" },
                delegate(int i) { cat.SetScale(winScales[i]); },
                delegate
                {
                    for (int k = 0; k < winScales.Length; k++) if (Math.Abs(cat.Cfg.Scale - winScales[k]) < 0.01f) return k;
                    return -1;
                });
            Row(p, ref y, L.T("Kích thước nhân vật", "Character size"),
                L.T("Nhập số % (30 – 300) hoặc chọn mức có sẵn. Mẹo: giữ Ctrl và lăn chuột ngay trên nhân vật để phóng to / thu nhỏ.",
                    "Type a percentage (30 – 300) or pick a preset. Tip: hold Ctrl and scroll over the character to zoom."),
                holder, chips, chips.Height + UI.D(16));
        }

        // Nút chọn gói âm thanh + tên gói đang dùng
        Panel PackRow(Chip btn)
        {
            var holder = new Panel { BackColor = UI.Card };
            btn.Location = new Point(0, 0);
            btn.Click += delegate { PickPack(); };
            holder.Controls.Add(btn);
            var name = AddLabel(holder, "", fSmall, UI.Sub, btn.Right + UI.D(12), 0, LineW - btn.Width - UI.D(14));
            name.Top = (btn.Height - name.Height) / 2;
            syncers.Add(delegate { name.Text = KeySound.PackName != "" ? KeySound.PackName : L.T("(chưa có)", "(none)"); });
            holder.Size = new Size(LineW, btn.Height + 1);
            return holder;
        }

        void PickPack()
        {
            using (var d = new OpenFileDialog
            {
                Title = L.T("Chọn config.json của gói Mechvibes, hoặc một file âm thanh", "Pick a Mechvibes pack's config.json, or a sound file"),
                Filter = L.T("Gói âm thanh", "Sound pack") + " (config.json, wav, ogg, mp3…)|config.json;*.wav;*.ogg;*.mp3;*.m4a;*.flac",
                CheckFileExists = true
            })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                string path = d.FileName.EndsWith("config.json", StringComparison.OrdinalIgnoreCase) ? System.IO.Path.GetDirectoryName(d.FileName) : d.FileName;
                string err = cat.SetKeyPack(path);
                if (err != null) MessageBox.Show(this, err, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        void PickPng(int slot)
        {
            using (var d = new OpenFileDialog
            {
                Title = slot == 0 ? L.T("Chọn ảnh nhân vật", "Choose a character image") : L.T("Chọn ảnh khi đang gõ", "Choose the typing image"),
                Filter = L.T("Ảnh", "Images") + " (*.png;*.jpg;*.gif;*.bmp)|*.png;*.jpg;*.jpeg;*.gif;*.bmp",
                CheckFileExists = true
            })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                if (!cat.SetPng(slot, d.FileName))
                    MessageBox.Show(this, L.T("Không mở được ảnh này. Hãy thử một file PNG khác.", "Couldn't open this image. Try another PNG file."),
                        Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // ---------- Trang: Bàn phím & chuột ----------
        Panel BuildKeyboard()
        {
            int y;
            var p = NewPage(L.T("Bàn phím & chuột", "Keyboard & mouse"),
                L.T(KbStyle.All.Length + " mẫu bàn phím, " + Desk.MouseShapeCount + " kiểu chuột, hoặc tự phối màu, chất liệu và phím chuyển màu.",
                    KbStyle.All.Length + " keyboard styles, " + Desk.MouseShapeCount + " mouse shapes, or mix your own colors, materials and gradient keycaps."), out y);

            var layoutNames = new string[KeyLayout.Ids.Length];
            for (int i = 0; i < layoutNames.Length; i++) layoutNames[i] = KeyLayout.Name(KeyLayout.Ids[i]);
            var layoutChips = ChipHolder(UI.Card, layoutNames, delegate(int i) { cat.SetLayout(KeyLayout.Ids[i]); },
                delegate { return Array.IndexOf(KeyLayout.Ids, cat.LayoutId); });
            Row(p, ref y, L.T("Bố cục bàn phím", "Keyboard layout"),
                L.T("60% gọn · 65% thêm mũi tên · 98 và 108 phím có hàng F và bàn số · 108 + núm có màn hình nhỏ hiện giờ và núm xoay · Mac hàng F thấp.",
                    "60% compact · 65% adds arrows · 98 and 108 keys add F-row and numpad · 108 + knob adds a clock screen and a knob · Mac has a low F-row."),
                null, layoutChips, layoutChips.Height + UI.D(16));

            Section(p, ref y, L.T("Mẫu có sẵn", "Presets"));
            var ids = new List<string>();
            foreach (var k in KbStyle.All) ids.Add(k.Id);
            ids.Add("custom");
            TileGrid(p, ref y, ids.ToArray(),
                delegate(string k)
                {
                    if (k == "custom") return new[] { L.T("Tùy chỉnh", "Custom"), L.T("Màu của bạn", "Your colors") };
                    string a, b; Split(KbStyle.Find(k).DisplayName, out a, out b); return new[] { a, b };
                },
                delegate(string k)
                {
                    var s = k == "custom" ? KbStyle.Custom(cat.Cfg) : KbStyle.Find(k);
                    return Desk.Preview(s, UI.D(118), UI.D(40));
                },
                UI.D(40),
                delegate { string id = cat.Cfg.KbStyleId; return id == "custom" || KbStyle.Find(id) != null ? id : KbStyle.All[0].Id; },
                delegate(string k) { cat.SetKbStyle(k); });

            Section(p, ref y, L.T("Tự phối bàn phím & chuột", "Mix your own"),
                L.T("Đổi bất kỳ mục nào ở đây sẽ tự chuyển sang mẫu Tùy chỉnh.", "Changing anything here switches to the Custom style."));
            var cfg = cat.Cfg;
            Func<bool> isCustom = delegate { return cfg.KbStyleId == "custom"; };
            FieldCard(p, ref y,
                new[] { L.T("Thân bàn phím", "Keyboard body"), L.T("Phím", "Keycaps"), L.T("Phím điểm nhấn", "Accent keys"), L.T("Đèn khi bấm", "Press light") },
                new Control[] {
                    MakeColor(UI.Card, delegate { return cfg.KBody; }, delegate(Color c) { cat.SetCustomColor("k_body", c); }),
                    MakeColor(UI.Card, delegate { return cfg.KCap; }, delegate(Color c) { cat.SetCustomColor("k_cap", c); }),
                    MakeColor(UI.Card, delegate { return cfg.KAccent; }, delegate(Color c) { cat.SetCustomColor("k_accent", c); }),
                    MakeColor(UI.Card, delegate { return cfg.KPress; }, delegate(Color c) { cat.SetCustomColor("k_press", c); }) },
                new[] { L.T("Đèn nền", "Underglow"), L.T("Chất liệu", "Material"), L.T("Phím chuyển màu", "Gradient keys") },
                new Control[] {
                    ChipHolder(UI.Card, new[] { L.T("Không", "None"), L.T("RGB cầu vồng", "RGB rainbow"), L.T("Neon 2 màu", "Two-tone neon") },
                        delegate(int i) { cat.SetCustomInt("k_glow", i); }, delegate { return isCustom() ? cfg.KGlow : -1; }),
                    ChipHolder(UI.Card, new[] { L.T("Trơn", "Plain"), L.T("Gỗ", "Wood"), L.T("Trong suốt", "Clear"), L.T("Nhôm", "Aluminum"), L.T("Sợi carbon", "Carbon"), L.T("Cẩm thạch", "Marble") },
                        delegate(int i) { cat.SetCustomInt("k_texture", i); }, delegate { return isCustom() ? cfg.KTexture : -1; }, LineW),
                    ChipHolder(UI.Card, new[] { L.T("Không", "Off"), L.T("Phím → điểm nhấn", "Keys → accent") },
                        delegate(int i) { cat.SetCustomInt("k_fade", i); }, delegate { return isCustom() ? (cfg.KFade ? 1 : 0) : -1; }, LineW) });

            // ----- Góc nghiêng -----
            Section(p, ref y, L.T("Góc đặt", "Angle"),
                L.T("Xoay nghiêng cả bàn phím sang trái hoặc phải (mèo nằm theo).", "Tilt the whole keyboard left or right (the cat tilts with it)."));
            int[] tilts = { -20, -10, -5, 0, 5, 10, 20 };
            FieldCard(p, ref y, new string[0], new Control[0],
                new[] { L.T("Nghiêng", "Tilt") },
                new Control[] {
                    ChipHolder(UI.Card, new[] { L.T("Trái 20°", "Left 20°"), L.T("Trái 10°", "Left 10°"), L.T("Trái 5°", "Left 5°"), L.T("Thẳng", "Level"), L.T("Phải 5°", "Right 5°"), L.T("Phải 10°", "Right 10°"), L.T("Phải 20°", "Right 20°") },
                        delegate(int i) { cat.SetKbTilt(tilts[i]); }, delegate { return Array.IndexOf(tilts, cfg.KbTilt); }, LineW) });
            // ----- Chuột -----
            Section(p, ref y, L.T("Chuột", "Mouse"),
                L.T("Chuột riêng, dùng với mọi mẫu bàn phím. Chọn \"Theo mẫu\" để dùng chuột của mẫu đang chọn.",
                    "Your own mouse, used with any keyboard style. Pick \"From style\" to use the style's mouse."));
            FieldCard(p, ref y,
                new[] { L.T("Màu chuột", "Mouse color") },
                new Control[] { MakeColor(UI.Card, delegate { return Hex(cat.CurrentKb.MouseCol); }, delegate(Color c) { cat.SetMouseColor(c); }) },
                new[] { L.T("Kiểu chuột", "Shape"), L.T("Đèn chuột", "Mouse light"), L.T("Dây", "Cable"), L.T("Màu", "Color") },
                new Control[] {
                    ChipHolder(UI.Card, MouseShapeNames(), delegate(int i) { cat.SetMouseInt("shape", i - 1); }, delegate { return cfg.MShape + 1; }, LineW),
                    ChipHolder(UI.Card, new[] { L.T("Không", "None"), L.T("RGB cầu vồng", "RGB rainbow"), L.T("Màu đèn phím", "Key light color") },
                        delegate(int i) { cat.SetMouseInt("light", i); }, delegate { return cfg.MLight; }, LineW),
                    ChipHolder(UI.Card, new[] { L.T("Có dây", "Wired"), L.T("Không dây", "Wireless") },
                        delegate(int i) { cat.SetMouseInt("wire", i == 0 ? 1 : 0); }, delegate { return cfg.MWire ? 0 : 1; }, LineW),
                    ChipHolder(UI.Card, new[] { L.T("Theo mẫu", "From style") },
                        delegate(int i) { cat.SetMouseColor(Color.Empty); }, delegate { return cfg.MCol == "" ? 0 : -1; }, LineW) });
            AddSpacer(p, y);
            return p;
        }

        static string[] MouseShapeNames()
        {
            var n = new string[Desk.MouseShapeCount + 1];
            n[0] = L.T("Theo mẫu", "From style");
            for (int i = 0; i < Desk.MouseShapeCount; i++) n[i + 1] = Desk.MouseShapeName(i);
            return n;
        }

        static string[] AccFxNames()
        {
            var n = new string[CatAcc.FxIds.Length];
            for (int i = 0; i < n.Length; i++) n[i] = CatAcc.FxName(CatAcc.FxIds[i]);
            return n;
        }

        // Ô nhập chữ (đồng bộ với cài đặt, không ghi đè khi đang gõ)
        TextBox MakeText(int w, Func<string> get, Action<string> set, string hint = null)
        {
            var tb = new TextBox { Font = fBody, BackColor = UI.Field, ForeColor = UI.Text, BorderStyle = BorderStyle.FixedSingle, Width = w, MaxLength = 40 };
            bool syncing = false;
            tb.TextChanged += delegate { if (!syncing) set(tb.Text); };
            syncers.Add(delegate { if (!tb.Focused && tb.Text != get()) { syncing = true; tb.Text = get(); syncing = false; } });
            if (hint != null) tb.HandleCreated += delegate { try { SendMessageStr(tb.Handle, 0x1501, (IntPtr)1, hint); } catch { } };
            return tb;
        }

        // ---------- Trang: Tổng quan ----------
        // Mở Cài đặt là thấy ngay: mèo 3D to, số liệu hôm nay, vài công tắc hay dùng nhất và lối tắt tới từng trang.
        Panel BuildOverview()
        {
            int y;
            var cfg = cat.Cfg;
            var p = NewPage(L.T("Tổng quan", "Overview"),
                L.T("Kéo khung để xoay mèo 3D. Những công tắc hay dùng nhất nằm ngay dưới đây.", "Drag the view to turn the cat in 3D. The most-used switches are right below."), out y);
            p.Tag = null; // trang này không cần thanh "trên trang này"

            var big = new LivePreview(cat.DrawPreview) { Bounds = new Rectangle(X0, y, PageW, UI.D(250)) };
            p.Controls.Add(big);
            y += big.Height + UI.D(14);

            // số liệu hôm nay
            int gap = UI.D(12), cw = (PageW - 2 * gap) / 3, ch = UI.D(76);
            var sToday = StatCard(p, X0, y, cw, ch, L.T("Phím hôm nay", "Keys today"));
            var sWpm = StatCard(p, X0 + cw + gap, y, cw, ch, L.T("Nhanh nhất hôm nay", "Today's top speed"));
            var sAch = StatCard(p, X0 + 2 * (cw + gap), y, cw, ch, L.T("Thành tựu", "Achievements"));
            Action live = delegate
            {
                var d = cat.DailyCounts(); int n; d.TryGetValue(UI.Key(DateTime.Today), out n);
                sToday.Text = L.N(n) + (cfg.Goal > 0 ? " / " + L.N(cfg.Goal) : "");
                int w = cat.WpmBestOn(UI.Key(DateTime.Today)); sWpm.Text = w > 0 ? w + " WPM" : "–";
                int got = 0; foreach (var a in CatForm.Achs) if (cat.HasAch(a.Id)) got++;
                sAch.Text = got + " / " + CatForm.Achs.Length;
            };
            syncers.Add(live); statsLive.Add(live);
            y += ch + UI.D(20);

            Section(p, ref y, L.T("Kiểu có sẵn", "Presets"));
            var presets = ChipHolder(UI.Bg, new[] { L.T("🌙  Yên tĩnh", "🌙  Calm"), L.T("🙂  Vừa phải", "🙂  Balanced"), L.T("🎉  Sôi động", "🎉  Lively") },
                delegate(int i) { ApplyPreset(i); }, CurrentPreset, PageW);
            presets.Location = new Point(X0, y); p.Controls.Add(presets);
            helpTip.SetToolTip(presets, L.T("Yên tĩnh: không tiếng, không hiệu ứng. Vừa phải: tiếng nhẹ, lấp lánh, tên phím. Sôi động: pháo giấy, đèn sóng, combo kêu ting.",
                "Calm: no sound or effects. Balanced: soft sounds, sparkles, key names. Lively: confetti, wave lights, combo dings."));
            y += presets.Height + UI.D(20);

            Section(p, ref y, L.T("Bật nhanh", "Quick switches"));
            string[] names = { L.T("Tiếng gõ phím", "Key sounds"), L.T("Mèo kêu meo", "Cat meows"), L.T("Hiệu ứng khi gõ", "Typing effects"),
                L.T("Hiện tên phím", "Key names"), L.T("Hiện combo", "Combo"), L.T("Nhắc nghỉ mắt", "Eye breaks"),
                L.T("Tốc độ gõ (WPM)", "Typing speed"), L.T("Im lặng khi họp", "Quiet in meetings") };
            string[] glyph = { "", "", "", "", "", "", "", "" };
            Func<bool>[] gets = {
                delegate { return cfg.Sound; }, delegate { return cfg.Meow; }, delegate { return cfg.FxSpark; }, delegate { return cfg.Labels; },
                delegate { return cfg.Combo; }, delegate { return cfg.BreakOn; }, delegate { return cfg.WpmOn; }, delegate { return cfg.MeetOn; } };
            Action<bool>[] sets = {
                delegate(bool on) { cat.SetSound(on); }, delegate(bool on) { cat.SetMeow(on); }, delegate(bool on) { cat.SetFx(false, on); },
                delegate(bool on) { cat.SetLabels(on); }, delegate(bool on) { cat.SetCombo(false, on); }, delegate(bool on) { cat.SetBreak(on, 0); },
                delegate(bool on) { cat.SetWpm(on); }, delegate(bool on) { cat.SetMeet(on); } };
            ToggleGrid(p, ref y, names, glyph, null, gets, sets);

            Section(p, ref y, L.T("Khởi động", "Startup"));
            ToggleGrid(p, ref y,
                new[] { L.T("Khởi động cùng Windows", "Start with Windows"), L.T("Khởi động với quyền Admin", "Start as Admin") },
                new[] { "\uE7E8", "\uEA18" },
                new[] { L.T("Tự mở mèo khi bạn đăng nhập Windows.", "Opens the cat automatically when you sign in to Windows."),
                        L.T("Mở mèo với quyền Admin lúc đăng nhập (qua Task Scheduler, không hỏi lại mỗi lần mở máy), để mèo nghe được phím cả trong game chạy quyền Admin. Lần đầu bật, Windows hỏi quyền một lần.",
                            "Opens the cat as Admin when you sign in (through Task Scheduler, no prompt at every boot), so it hears keys even in games running as Admin. Windows asks once when you turn it on.") },
                new Func<bool>[] { delegate { return cat.StartupOn; }, delegate { return cat.AdminStartupOn; } },
                new Action<bool>[] { delegate(bool on) { cat.SetStartup(on); }, delegate(bool on) { cat.SetAdminStartup(on); } });
            Section(p, ref y, L.T("Muốn chỉnh gì?", "What do you want to change?"));
            string[] go = { L.T("Đổi mèo, phụ kiện", "Cat & accessories"), L.T("Bàn phím & chuột", "Keyboard & mouse"), L.T("Chữ combo & lời khen", "Combo text"),
                L.T("Bấm chuột trái vào mèo", "Left-click action"), L.T("Thành tựu", "Achievements"), L.T("Kích thước, độ mờ", "Size & opacity") };
            int[] to = { PageCharacter, PageKeyboard, PageEffects, PagePlay, PageStats, PageWindow };
            var goChips = ChipHolder(UI.Bg, go, delegate(int i) { ShowPage(to[i]); }, null, PageW);
            goChips.Location = new Point(X0, y); p.Controls.Add(goChips);
            y += goChips.Height + UI.D(12);
            AddSpacer(p, y);
            return p;
        }

        // Combo: chữ hiện, lời khen từng mốc, màu, cỡ (trong trang Hiệu ứng)
        void ComboTextCards(Panel p, ref int y)
        {
            var cfg = cat.Cfg;
            var fmt = MakeText(UI.D(150), delegate { return cfg.ComboFmt; }, delegate(string s) { cat.SetComboFmt(s); }, "Combo ×{n}");
            var colorChips = ChipHolder(UI.Card, new[] { L.T("Tự đổi theo mốc", "Changes by level"), L.T("Màu riêng", "Own color") },
                delegate(int i) { cat.SetComboColor(i == 0 ? Color.Empty : Gfx.C(cfg.ComboCol.Length == 6 ? cfg.ComboCol : "FFD84A")); },
                delegate { return cfg.ComboCol.Length == 6 ? 1 : 0; }, LineW);
            int[] sizes = { 80, 100, 125, 150 };
            var sizeChips = ChipHolder(UI.Card, new[] { "80%", "100%", "125%", "150%" }, delegate(int i) { cat.SetComboScale(sizes[i]); },
                delegate { return Array.IndexOf(sizes, cfg.ComboScale); }, LineW);
            FieldCard(p, ref y,
                new[] { L.T("Chữ hiện", "Counter text"), L.T("Màu riêng", "Own color") },
                new Control[] { fmt, MakeColor(UI.Card, delegate { return cfg.ComboCol.Length == 6 ? cfg.ComboCol : "FFD84A"; }, delegate(Color c) { cat.SetComboColor(c); }) },
                new[] { L.T("Màu chữ", "Text color"), L.T("Cỡ chữ", "Text size") },
                new Control[] { colorChips, sizeChips });
            helpTip.SetToolTip(fmt, L.T("{n} là số phím. Ví dụ: \"🔥 {n} phím liền!\". Để trống = \"Combo ×{n}\".", "{n} is the key count. E.g. \"🔥 {n} in a row!\". Empty = \"Combo ×{n}\"."));

            Row(p, ref y, L.T("Hiện lời khen ở mỗi mốc", "Show praise at milestones"),
                L.T("\"Tuyệt vời!\", \"Siêu đỉnh!\"… hiện ra khi đạt mốc. Sửa từng câu bên dưới; để trống là dùng câu mặc định.",
                    "\"Great!\", \"Awesome!\"… pop up at each milestone. Edit each line below; leave empty for the default."),
                MakeToggle(delegate { return cfg.ComboMsgOn; }, delegate(bool on) { cat.SetComboMsgOn(on); }));
            var defs = CatForm.DefaultComboMsgs();
            var marks = CatForm.ComboMarksPublic;
            var labels = new string[defs.Length]; var boxes = new Control[defs.Length];
            for (int i = 0; i < defs.Length; i++)
            {
                int k = i;
                labels[i] = i < marks.Length ? L.T("Mốc ", "At ") + L.N(marks[i]) : L.T("Mỗi 500 sau 1.000", "Every 500 after 1,000");
                boxes[i] = MakeText(UI.D(128), delegate
                    {
                        var mine = (cfg.ComboMsgs ?? "").Split('|');
                        return k < mine.Length ? mine[k] : "";
                    }, delegate(string s) { cat.SetComboMsg(k, s); }, defs[i]);
            }
            FieldCard(p, ref y, labels, boxes, new string[0], new Control[0]);
            var reset = new Chip(L.T("Về chữ mặc định", "Reset texts"), fBody);
            reset.Click += delegate { cat.ResetComboTexts(); Sync(); };
            Row(p, ref y, L.T("Khôi phục", "Reset"), L.T("Xoá hết chữ tự đặt của combo và lời khen.", "Clear your custom combo and praise texts."), reset);
        }

        // ---------- Trang: Âm thanh ----------
        Panel BuildSound()
        {
            int y;
            var cfg = cat.Cfg;
            var p = NewPage(L.T("Âm thanh", "Sound"),
                L.T("Tiếng gõ phím, tiếng mèo và tiếng \"ting\" khi đạt mốc. Đang họp thì mèo tự im lặng.",
                    "Key sounds, cat sounds and the milestone \"ding\". The cat goes quiet by itself during meetings."), out y);

            Section(p, ref y, L.T("Tiếng gõ phím", "Key sounds"),
                L.T("7 gói tiếng thu từ bàn phím thật, hoặc gói của bạn: tải gói ở mechvibes.com (giải nén ra), bấm \"Chọn gói âm thanh…\" rồi chọn file config.json. Đọc được .wav, .ogg, .mp3.",
                    "7 sound packs recorded from real keyboards, or your own: download one from mechvibes.com (unzip it), click \"Choose a sound pack…\" and pick its config.json. Reads .wav, .ogg and .mp3."));
            Row(p, ref y, L.T("Bật âm thanh", "Sound on"),
                L.T("Công tắc chung cho mọi âm thanh của app. Bật tắt nhanh trong menu chuột phải.", "Master switch for all of the app's sounds. Also in the right-click menu."),
                MakeToggle(delegate { return cfg.Sound; }, delegate(bool on) { cat.SetSound(on); }));
            var vol = new Slider { Font = fBody };
            vol.Changed += delegate { cat.SetVolume(vol.Value, false); };
            vol.Committed += delegate { cat.SetVolume(vol.Value, true); };
            syncers.Add(delegate { vol.Value = cfg.Volume; vol.Enabled = cfg.Sound; });
            Row(p, ref y, L.T("Âm lượng", "Volume"),
                L.T("Kéo từ 0 đến 100. Thả tay ra sẽ nghe thử.", "Drag from 0 to 100. Release to hear a sample."), vol);
            var sndNames = new string[KeySound.Ids.Length];
            for (int i = 0; i < sndNames.Length; i++) sndNames[i] = KeySound.Name(KeySound.Ids[i]);
            var packBtn = new Chip(L.T("Chọn gói âm thanh…", "Choose a sound pack…"), fBody);
            FieldCard(p, ref y, new string[0], new Control[0],
                new[] { L.T("Kiểu tiếng", "Sound"), L.T("Gói của bạn", "Your pack") },
                new Control[] {
                    ChipHolder(UI.Card, sndNames, delegate(int i)
                        {
                            if (KeySound.Ids[i] == "pack" && cfg.KeyPack == "") { PickPack(); return; }
                            cat.SetKeySound(KeySound.Ids[i]);
                        },
                        delegate { return Array.IndexOf(KeySound.Ids, cfg.Sound ? cfg.KeySnd : ""); }, LineW),
                    PackRow(packBtn) });

            Section(p, ref y, L.T("Tiếng mèo & tiếng ting", "Cat sounds & dings"));
            Row(p, ref y, L.T("Mèo kêu meo", "Cat meows"),
                L.T("Meo khi được nhấc lên, ăn xong, nhắc bạn nghỉ mắt. Thỉnh thoảng thôi, không ồn.",
                    "Meows when lifted, after eating or when reminding you to rest. Only now and then, never noisy."),
                MakeToggle(delegate { return cfg.Meow; }, delegate(bool on) { cat.SetMeow(on); }));
            Row(p, ref y, L.T("Tiếng \"ting\" khi đạt mốc combo", "\"Ding\" at combo milestones"),
                L.T("Kêu ting ở mốc 10, 25, 50, 100… phím gõ liền.", "Dings at 10, 25, 50, 100… keys in a row."),
                MakeToggle(delegate { return cfg.ComboSnd; }, delegate(bool on) { cat.SetCombo(true, on); }));

            Section(p, ref y, L.T("Khi đang họp", "During meetings"));
            Row(p, ref y, L.T("Tự im lặng khi họp", "Quiet during meetings"),
                L.T("Khi micro đang được dùng (Zoom, Meet, Teams, Discord…), mèo tắt tiếng gõ phím, đeo tai nghe và nằm yên. App chỉ xem Windows báo micro có đang bật không, không nghe micro.",
                    "While the microphone is in use (Zoom, Meet, Teams, Discord…), the cat mutes key sounds, puts on headphones and keeps still. The app only checks whether Windows reports the mic as in use; it never listens."),
                MakeToggle(delegate { return cfg.MeetOn; }, delegate(bool on) { cat.SetMeet(on); }));
            AddSpacer(p, y);
            return p;
        }

        // ---------- Trang: Hiệu ứng ----------
        Panel BuildEffects()
        {
            int y;
            var p = NewPage(L.T("Hiệu ứng", "Effects"),
                L.T("Những gì hiện lên khi bạn gõ: hạt lấp lánh, tên phím, đèn bàn phím và combo.", "What shows up as you type: sparkles, key names, keyboard lights and combos."), out y);
            var cfg = cat.Cfg;

            // ----- Khi gõ phím -----
            Section(p, ref y, L.T("Hạt bắn lên khi gõ", "Typing particles"),
                L.T("Thứ bắn lên từ phím vừa bấm. Bấm chọn là thấy thử ngay.", "What pops out of each key you press. Each click shows a preview."));
            Row(p, ref y, L.T("Bật hiệu ứng khi gõ", "Typing effects on"),
                L.T("Có cả khi dùng ảnh nhân vật.", "Also works with a character image."),
                MakeToggle(delegate { return cfg.FxSpark; }, delegate(bool on) { cat.SetFx(false, on); }));
            var tfNames = new string[CatForm.TypeFxIds.Length];
            for (int i = 0; i < tfNames.Length; i++) tfNames[i] = CatForm.TypeFxName(CatForm.TypeFxIds[i]);
            FieldCard(p, ref y,
                new[] { L.T("Màu riêng", "Own color") },
                new Control[] { MakeColor(UI.Card, delegate { return cfg.TypeFxCol == "" ? "FFD84A" : cfg.TypeFxCol; }, delegate(Color c) { cat.SetTypeFxColor(c); }) },
                new[] { L.T("Kiểu", "Kind"), L.T("Màu", "Color"), L.T("Số lượng", "Amount"), L.T("Cỡ", "Size") },
                new Control[] {
                    ChipHolder(UI.Card, tfNames, delegate(int i) { cat.SetTypeFx(CatForm.TypeFxIds[i]); },
                        delegate { return Array.IndexOf(CatForm.TypeFxIds, cfg.TypeFx); }, LineW),
                    ChipHolder(UI.Card, new[] { L.T("Nhiều màu", "Rainbow"), L.T("Màu riêng", "Own color") },
                        delegate(int i) { cat.SetTypeFxColor(i == 0 ? Color.Empty : Gfx.C(cfg.TypeFxCol == "" ? "FFD84A" : cfg.TypeFxCol)); },
                        delegate { return cfg.TypeFxCol == "" ? 0 : 1; }, LineW),
                    ChipHolder(UI.Card, new[] { L.T("Ít", "Few"), L.T("Vừa", "Some"), L.T("Nhiều", "Lots") },
                        delegate(int i) { cat.SetTypeFxInt(false, i); }, delegate { return cfg.TypeFxAmt; }, LineW),
                    ChipHolder(UI.Card, new[] { L.T("Nhỏ", "Small"), L.T("Vừa", "Medium"), L.T("To", "Large") },
                        delegate(int i) { cat.SetTypeFxInt(true, i); }, delegate { return cfg.TypeFxSize; }, LineW) });

            // ----- Tên phím -----
            Section(p, ref y, L.T("Tên phím", "Key names"));
            Row(p, ref y, L.T("Hiện tên phím khi gõ", "Show key names while typing"),
                L.T("Tên phím vừa bấm bay lên phía trên bàn phím. Ô mật khẩu thì không bao giờ hiện.", "The key you just pressed floats up above the keyboard. Never shown in password boxes."),
                MakeToggle(delegate { return cfg.Labels; }, delegate(bool on) { cat.SetLabels(on); }));
            var holder = new Panel { BackColor = UI.Card };
            var num = new NumericUpDown
            {
                DecimalPlaces = 1, Increment = 0.1M, Minimum = 0.3M, Maximum = 10M, Width = UI.D(72), Font = fBody,
                BackColor = UI.Field, ForeColor = UI.Text, BorderStyle = BorderStyle.FixedSingle, TextAlign = HorizontalAlignment.Center
            };
            holder.Controls.Add(num);
            var unit = AddLabel(holder, L.T("giây", "sec"), fBody, UI.Sub, num.Width + UI.D(8), 0);
            unit.Top = (num.Height - unit.Height) / 2;
            holder.Size = new Size(unit.Right + UI.D(2), num.Height);
            bool syncing = false;
            num.ValueChanged += delegate { if (!syncing) cat.SetLabelSeconds((float)num.Value); };
            syncers.Add(delegate
            {
                decimal v = Math.Max(num.Minimum, Math.Min(num.Maximum, (decimal)Math.Round(cfg.LabelSec, 1)));
                if (num.Value != v) { syncing = true; num.Value = v; syncing = false; }
            });
            float[] presets = { 0.5f, 0.8f, 1f, 1.5f, 2f, 3f, 5f };
            var labels = new string[presets.Length];
            for (int i = 0; i < presets.Length; i++) labels[i] = presets[i].ToString("0.#", L.Culture) + " s";
            var presetPanel = ChipHolder(UI.Card, labels, delegate(int i) { cat.SetLabelSeconds(presets[i]); },
                delegate
                {
                    for (int k = 0; k < presets.Length; k++) if (Math.Abs(cfg.LabelSec - presets[k]) < 0.01f) return k;
                    return -1;
                });
            Row(p, ref y, L.T("Thời gian hiện tên phím", "Key name display time"),
                L.T("Mỗi tên phím ở lại bao lâu trước khi mờ đi (0,3 – 10 giây).", "How long each key name stays before it fades (0.3 – 10 seconds)."),
                holder, presetPanel, presetPanel.Height + UI.D(16));

            // ----- Đèn bàn phím -----
            Section(p, ref y, L.T("Đèn bàn phím", "Keyboard lights"),
                L.T("Hiệu ứng đèn chạy trên phím. Màu \"Theo bàn phím\" dùng màu đèn bấm (hoặc cầu vồng với bàn phím RGB).",
                    "Light effects on the keys. \"From keyboard\" uses the press light color (or rainbow on RGB keyboards)."));
            var kbFxNames = new string[Desk.FxIds.Length];
            for (int i = 0; i < kbFxNames.Length; i++) kbFxNames[i] = Desk.FxName(Desk.FxIds[i]);
            FieldCard(p, ref y,
                new[] { L.T("Màu riêng", "Own color") },
                new Control[] { MakeColor(UI.Card, delegate { return cfg.KbFxCol == "" ? Hex(cat.CurrentKb.Press) : cfg.KbFxCol; }, delegate(Color c) { cat.SetKbFxColor(c); }) },
                new[] { L.T("Hiệu ứng", "Effect"), L.T("Màu", "Color") },
                new Control[] {
                    ChipHolder(UI.Card, kbFxNames, delegate(int i) { cat.SetKbFx(Desk.FxIds[i]); },
                        delegate { return Array.IndexOf(Desk.FxIds, cfg.KbFx); }, LineW),
                    ChipHolder(UI.Card, new[] { L.T("Theo bàn phím", "From keyboard"), L.T("Cầu vồng", "Rainbow"), L.T("Màu riêng", "Own color") },
                        delegate(int i) { cat.SetKbFxColor(i == 0 ? Color.Empty : i == 1 ? Color.Transparent : Gfx.C(cfg.KbFxCol.Length == 6 ? cfg.KbFxCol : Hex(cat.CurrentKb.Press))); },
                        delegate { return cfg.KbFxCol == "" ? 0 : cfg.KbFxCol == "rainbow" ? 1 : 2; }, LineW) });

            // ----- Combo -----
            Section(p, ref y, L.T("Combo", "Combo"),
                L.T("Đếm số phím gõ liên tục (nghỉ quá 1,3 giây là về 0). Mốc 10, 25, 50, 100… thì bàn phím loé sáng và mèo phấn khích. Tiếng \"ting\" chỉnh ở trang Âm thanh.",
                    "Counts keys typed in a row (a pause over 1.3 s resets it). At 10, 25, 50, 100… the keyboard flashes and the cat gets excited. The \"ding\" is on the Sound page."));
            Row(p, ref y, L.T("Hiện combo", "Show combo"),
                L.T("Chữ \"Combo ×N\" kèm thanh thời gian giữ combo. Bật tắt nhanh trong menu chuột phải.", "\"Combo ×N\" with a bar showing time left. Also in the right-click menu."),
                MakeToggle(delegate { return cfg.Combo; }, delegate(bool on) { cat.SetCombo(false, on); }));
            var posNames = new string[CatForm.ComboPosIds.Length];
            for (int i = 0; i < posNames.Length; i++) posNames[i] = CatForm.ComboPosName(CatForm.ComboPosIds[i]);
            FieldCard(p, ref y, new string[0], new Control[0],
                new[] { L.T("Vị trí", "Position") },
                new Control[] { ChipHolder(UI.Card, posNames, delegate(int i) { cat.SetComboPos(CatForm.ComboPosIds[i]); },
                    delegate { return Array.IndexOf(CatForm.ComboPosIds, cfg.ComboPos); }, LineW) });

            Section(p, ref y, L.T("Chữ combo & lời khen", "Combo text & praise"),
                L.T("Tự đặt chữ hiện combo, từng câu khen như \"Tuyệt vời!\", màu và cỡ chữ. Sửa tới đâu mèo hiện thử tới đó.",
                    "Write your own combo counter text, each praise line like \"Great!\", the color and size. The cat shows each change right away."));
            ComboTextCards(p, ref y);

            Section(p, ref y, L.T("Biểu cảm của mèo", "Cat expressions"),
                L.T("Mèo đổi nét mặt theo việc bạn làm. Bấm một thẻ để chọn nét mặt khác, Ngẫu nhiên, hoặc Không đổi mặt. Chọn xong mèo làm thử ngay.",
                    "The cat changes its face based on what you do. Click a card to pick another face, Random, or No change. The cat shows it right away."));
            Row(p, ref y, L.T("Mèo đổi nét mặt", "Expressions on"),
                L.T("Tắt: mèo giữ mặt bình thường khi bạn gõ phím, bấm chuột (vẫn chớp mắt, ngủ, buồn ngủ).", "Off: the cat keeps a normal face while you type and click (it still blinks and sleeps)."),
                MakeToggle(delegate { return cfg.ExprOn; }, delegate(bool on) { cat.SetExprOn(on); }));
            ExprCards(p, ref y);

            Section(p, ref y, L.T("Mèo chạy", "Running cat"));
            Row(p, ref y, L.T("Bụi khi mèo chạy", "Dust when the cat runs"),
                L.T("Mấy cụm bụi nhỏ bay sau chân khi mèo chạy tới phím bạn bấm.", "Little dust puffs behind its feet as it runs to the key you pressed."),
                MakeToggle(delegate { return cfg.FxDust; }, delegate(bool on) { cat.SetFx(true, on); }));
            AddSpacer(p, y);
            return p;
        }

        // ---------- Trang: Chơi với mèo ----------
        Panel BuildPlay()
        {
            int y;
            var cfg = cat.Cfg;
            var p = NewPage(L.T("Chơi với mèo", "Play with the cat"),
                L.T("Mèo phản ứng với chuột, thích cuộn len, được thưởng cá khi bạn gõ và nhắc bạn nghỉ mắt. Gõ phím là mèo ưu tiên làm việc cùng bạn.",
                    "The cat reacts to your mouse, loves yarn, earns fish as you type and reminds you to rest your eyes. When you type, work comes first."), out y);

            Section(p, ref y, L.T("Khi bạn dùng chuột", "When you use the mouse"));
            var msNames = new string[CatForm.MouseStyleIds.Length];
            for (int i = 0; i < msNames.Length; i++) msNames[i] = CatForm.MouseStyleName(CatForm.MouseStyleIds[i]);
            var msPanel = ChipHolder(UI.Card, msNames, delegate(int i) { cat.SetMouseStyle(CatForm.MouseStyleIds[i]); },
                delegate { return Array.IndexOf(CatForm.MouseStyleIds, cfg.MouseStyle); }, PageW - UI.D(40));
            Row(p, ref y, L.T("Mèo làm gì với con chuột", "What the cat does with the mouse"),
                L.T("Thò chân: mèo ra mép bàn phím, đặt một chân lên chuột và đổi nét mặt khi bạn bấm, bấm đúp, chuột phải hay cuộn. Vươn đuôi: quay lưng lại, quấn đuôi lên chuột. Không làm gì: mèo chỉ đưa mắt nhìn theo.",
                    "Paw: the cat moves to the keyboard's edge, rests a paw on the mouse and reacts when you click, double-click, right-click or scroll. Tail: it turns around and curls its tail onto the mouse. Nothing: it just follows the pointer with its eyes."),
                null, msPanel, msPanel.Height + UI.D(16));

            var lcNames = new string[CatForm.LeftClickIds.Length];
            for (int i = 0; i < lcNames.Length; i++) lcNames[i] = CatForm.LeftClickName(CatForm.LeftClickIds[i]);
            var lcPanel = ChipHolder(UI.Card, lcNames, delegate(int i) { cat.SetLeftClick(CatForm.LeftClickIds[i]); },
                delegate { return Array.IndexOf(CatForm.LeftClickIds, cfg.LeftClick); }, PageW - UI.D(40));
            Row(p, ref y, L.T("Bấm chuột trái vào mèo", "Left-click on the cat"),
                L.T("Chọn việc mèo làm khi bạn bấm chuột trái vào nó. Kéo giữ vẫn là nhấc mèo; chuột phải vẫn mở menu.",
                    "Pick what happens when you left-click the cat. Press-and-drag still lifts it; right-click still opens the menu."),
                null, lcPanel, lcPanel.Height + UI.D(16));

            Section(p, ref y, L.T("Đồ chơi & đồ ăn", "Toys & treats"));
            var yarnBtn = new Chip(L.T("Cất cuộn len", "Put yarn away"), fBody);
            yarnBtn.Width = Math.Max(yarnBtn.Width, new Chip(L.T("Thả cuộn len", "Give yarn"), fBody).Width);
            yarnBtn.Click += delegate { cat.ToggleYarn(); Sync(); };
            syncers.Add(delegate { yarnBtn.Text = cat.YarnOn ? L.T("Cất cuộn len", "Put yarn away") : L.T("Thả cuộn len", "Give yarn"); yarnBtn.Selected = cat.YarnOn; yarnBtn.Invalidate(); });
            Row(p, ref y, L.T("Cuộn len", "Ball of yarn"),
                L.T("Thả một cuộn len lên bàn phím, bấm vào cuộn len để hất nó đi. Lúc bạn không gõ, mèo chạy theo vờn; gõ phím là mèo bỏ ngay.",
                    "Drop a ball of yarn on the keyboard and click it to flick it. While you're not typing the cat chases it; type and it stops right away."),
                yarnBtn);
            var feedBtn = new Chip(L.T("Cho ăn", "Feed"), fBody);
            feedBtn.Click += delegate { cat.Feed(); Sync(); };
            Func<string> feedText = delegate
            {
                int n = cat.Treats;
                return L.T("Cứ 500 phím bạn gõ là được một con cá. Mèo ăn xong sẽ ngủ một giấc ngắn. ", "Every 500 keys you type earn a fish. After eating, the cat takes a short nap. ") +
                    (n > 0 ? L.T("Đang có " + n + " con cá.", "You have " + n + " fish.") : L.T("Gõ thêm " + L.N(cat.KeysToNextTreat) + " phím để có cá.", L.N(cat.KeysToNextTreat) + " more keys for the next fish."));
            };
            forceDesc = true;
            var feedRow = Row(p, ref y, L.T("Cho mèo ăn", "Feed the cat"), feedText(), feedBtn);
            forceDesc = false;
            var feedDesc = (Label)null;
            foreach (Control c in feedRow.Controls) { var l = c as Label; if (l != null && l.Font == fSmall) feedDesc = l; }
            Action feedSync = delegate
            {
                if (feedDesc == null) return;
                feedDesc.Text = feedText();
                feedBtn.Selected = cat.Treats > 0;
            };
            syncers.Add(feedSync); statsLive.Add(feedSync);
            InfoRow(p, ref y, L.T("Vuốt, nhấc, đung đưa", "Pet, lift, swing"),
                L.T("Bấm vào mèo để vuốt (bấm dồn dập là mèo dỗi). Rê chuột qua lại trên mèo vài lần là mèo lim dim thư giãn. Bấm giữ rồi kéo để nhấc mèo lên, đung đưa và thả xuống chỗ khác.",
                    "Click the cat to pet it (too many clicks and it sulks). Sweep the pointer back and forth over it and it relaxes with half-closed eyes. Press and drag to lift it, swing it and drop it elsewhere."));

            Section(p, ref y, L.T("Nhắc nghỉ mắt", "Eye breaks"));
            int[] mins = { 30, 45, 50, 60, 90 };
            var minNames = new string[mins.Length];
            for (int i = 0; i < mins.Length; i++) minNames[i] = mins[i] + L.T(" phút", " min");
            var minPanel = ChipHolder(UI.Card, minNames, delegate(int i) { cat.SetBreak(true, mins[i]); },
                delegate { return cfg.BreakOn ? Array.IndexOf(mins, cfg.BreakMin) : -1; }, PageW - UI.D(40));
            Row(p, ref y, L.T("Mèo nhắc bạn nghỉ mắt", "The cat reminds you to rest"),
                L.T("Làm liền một mạch đủ lâu thì mèo ngáp và nhắc bạn nhìn ra xa 20 giây. Nghỉ quá 3 phút là tự tính lại từ đầu.",
                    "After working this long without a pause, the cat yawns and tells you to look away for 20 seconds. A 3-minute pause resets the timer."),
                MakeToggle(delegate { return cfg.BreakOn; }, delegate(bool on) { cat.SetBreak(on, 0); }), minPanel, minPanel.Height + UI.D(16));

            Row(p, ref y, L.T("Lời nhắc của mèo", "Reminder text"),
                L.T("Câu mèo nói khi nhắc nghỉ. Để trống là dùng câu mặc định.", "What the cat says when reminding you. Leave empty for the default."),
                MakeText(UI.D(240), delegate { return cfg.BreakMsg; }, delegate(string s) { cat.SetBreakMsg(s); }, L.T("Nghỉ mắt 20 giây nhé · nhìn ra xa", "Rest your eyes for 20 s · look far away")));

            Section(p, ref y, L.T("Dịp lễ", "Holidays"));
            Row(p, ref y, L.T("Đồ theo dịp lễ", "Holiday outfits"),
                L.T("Dịp Tết, Giáng sinh, năm mới, Valentine, Halloween: mèo tự diện đồ (chỉ vào ô phụ kiện đang trống) và chúc mừng bạn.",
                    "For Lunar New Year, Christmas, New Year, Valentine's and Halloween the cat dresses up (only in empty accessory slots) and greets you."),
                MakeToggle(delegate { return cfg.Seasonal; }, delegate(bool on) { cat.SetSeasonal(on); }));
            AddSpacer(p, y);
            return p;
        }

        // ---------- Trang: Cửa sổ mèo ----------
        Panel BuildWindow()
        {
            int y;
            var p = NewPage(L.T("Cửa sổ mèo", "Cat window"),
                L.T("Mèo nằm ở đâu, to cỡ nào, đậm hay mờ, và có cho bấm vào hay không.", "Where the cat sits, how big and how see-through it is, and whether it can be clicked."), out y);

            Section(p, ref y, L.T("Kích thước & độ đậm", "Size & opacity"));
            SizeRow(p, ref y);
            float[] ops = { 1f, 0.85f, 0.7f, 0.5f, 0.3f };
            Row(p, ref y, L.T("Độ đậm", "Opacity"),
                L.T("Làm nhân vật mờ đi để không che màn hình.", "Fade the character so it doesn't cover your screen."),
                ChipHolder(UI.Card, new[] { "100%", "85%", "70%", "50%", "30%" }, delegate(int i) { cat.SetOpacity(ops[i]); },
                    delegate { for (int k = 0; k < ops.Length; k++) if (Math.Abs(cat.Cfg.Opacity - ops[k]) < 0.01f) return k; return -1; }));

            Section(p, ref y, L.T("Hiển thị", "Display"));
            Row(p, ref y, L.T("Hiện mèo trên màn hình", "Show the cat on screen"),
                L.T("Tắt để giấu đi; app vẫn đếm phím. Bật lại ở đây hoặc ở biểu tượng dưới khay.", "Turn off to hide it; keys are still counted. Turn it back on here or from the tray icon."),
                MakeToggle(delegate { return cat.Visible; }, delegate(bool on) { cat.SetCatVisible(on); }));
            Row(p, ref y, L.T("Luôn nằm trên cùng", "Always on top"),
                L.T("Nhân vật nằm trên mọi cửa sổ khác.", "Keep the character above all other windows."),
                MakeToggle(delegate { return cat.Cfg.TopMost; }, delegate(bool on) { cat.SetTopMost(on); }));
            var screens = cat.ScreenNames();
            if (screens.Length > 1)
                Row(p, ref y, L.T("Màn hình", "Display"),
                    L.T("Nhân vật ghim vào màn hình này và tự về đúng chỗ khi bạn cắm / rút màn hình.",
                        "The character stays pinned to this display and returns there when displays are plugged in or out."),
                    ChipHolder(UI.Card, screens, delegate(int i) { cat.MoveToScreen(i); }, delegate { return cat.ScreenIndex(); }));

            Section(p, ref y, L.T("Khoá chuột", "Click-through"));
            Row(p, ref y, L.T("Khoá mèo (chuột bấm xuyên qua)", "Lock the cat (clicks pass through)"),
                L.T("Không kéo hay bấm được vào nhân vật nữa; chuột bấm xuống cửa sổ bên dưới. Mở khoá ở đây hoặc chuột phải biểu tượng dưới khay.",
                    "You can't drag or click the character; clicks go to the window below. Unlock here or by right-clicking the tray icon."),
                MakeToggle(delegate { return cat.Cfg.ClickThrough; }, delegate(bool on) { cat.SetClickThrough(on); }));
            Row(p, ref y, L.T("Tự khoá khi chơi game / xem phim toàn màn hình", "Auto-lock over full-screen games / videos"),
                L.T("Khi một cửa sổ toàn màn hình đang mở trên cùng màn hình với mèo, chuột tự bấm xuyên qua mèo để không mở nhầm menu hay kéo nhầm.",
                    "While a full-screen window is open on the cat's display, clicks pass through the cat so you can't open its menu or drag it by mistake."),
                MakeToggle(delegate { return cat.Cfg.AutoLock; }, delegate(bool on) { cat.SetAutoLock(on); }));

            Section(p, ref y, L.T("Pin", "Battery"));
            Row(p, ref y, L.T("Tiết kiệm pin", "Battery saver"),
                L.T("Khi laptop chạy pin: vẽ 30 khung hình/giây thay vì 60, bớt hạt lấp lánh và bụi. Cắm sạc là chạy mượt lại.",
                    "On battery: draws 30 frames per second instead of 60, with fewer sparkles and no dust. Plug in and it's smooth again."),
                MakeToggle(delegate { return cat.Cfg.BatterySaver; }, delegate(bool on) { cat.SetBatterySaver(on); }));
            AddSpacer(p, y);
            return p;
        }

        // ---------- Trang: Chung ----------
        Panel BuildGeneral()
        {
            int y;
            var p = NewPage(L.T("Chung", "General"),
                L.T("Ngôn ngữ, giao diện, khởi động cùng Windows, cập nhật và quyền riêng tư.", "Language, theme, startup, updates and privacy."), out y);

            Section(p, ref y, L.T("Ngôn ngữ & giao diện", "Language & theme"));
            Row(p, ref y, L.T("Ngôn ngữ · Language", "Language · Ngôn ngữ"),
                L.T("Ngôn ngữ của menu, thông báo và cửa sổ này.", "Language of the menu, notifications and this window."),
                ChipHolder(UI.Card, new[] { "Tiếng Việt", "English" }, delegate(int i) { cat.SetLanguage(i == 0 ? "vi" : "en"); }, delegate { return L.En ? 1 : 0; }));
            string[] themes = { "dark", "light", "auto" };
            Row(p, ref y, L.T("Giao diện", "Theme"),
                L.T("Áp dụng cho cửa sổ này và menu chuột phải. \"Theo Windows\" tự đổi khi bạn đổi chế độ màu của Windows.",
                    "Applies to this window and the right-click menu. \"Follow Windows\" switches when you change Windows' color mode."),
                ChipHolder(UI.Card, new[] { L.T("Tối", "Dark"), L.T("Sáng", "Light"), L.T("Theo Windows", "Follow Windows") },
                    delegate(int i) { cat.SetUiTheme(themes[i]); }, delegate { return Array.IndexOf(themes, cat.UiTheme); }));

            Row(p, ref y, L.T("Hiện giải thích", "Show explanations"),
                L.T("Tắt: Cài đặt gọn, chỉ có tiêu đề; trỏ vào ⓘ để đọc giải thích. Bật: hiện đủ chữ dưới mỗi mục.",
                    "Off: a tidy Settings with titles only; hover ⓘ to read more. On: full text under every item."),
                MakeToggle(delegate { return cat.Cfg.ShowHelp; }, delegate(bool on) { if (on != cat.Cfg.ShowHelp) { cat.SetShowHelp(on); BeginInvoke((Action)BuildAll); } }));

            Section(p, ref y, L.T("Khởi động & quyền", "Startup & permissions"));
            Row(p, ref y, L.T("Khởi động cùng Windows", "Start with Windows"),
                L.T("Tự mở app khi bạn đăng nhập Windows.", "Open the app automatically when you sign in."),
                MakeToggle(delegate { return cat.StartupOn; }, delegate(bool on) { cat.SetStartup(on); }));
            string state = cat.Elevated ? L.T("Hiện đang chạy với quyền Admin.", "Currently running as Admin.")
                                        : L.T("Hiện đang chạy quyền thường.", "Currently running without Admin rights.");
            Row(p, ref y, L.T("Chạy với quyền Admin", "Run as Admin"),
                L.T("Cần khi chơi game chạy quyền Admin, nếu không app không nghe được phím trong game. ", "Needed for games that run as Admin, otherwise the app can't hear keys in them. ") + state,
                MakeToggle(delegate { return cat.AdminOn; }, delegate(bool on) { cat.SetAdmin(on); }));

            Section(p, ref y, L.T("Cập nhật & cài đặt", "Updates & install"));
            var checkNow = new Chip(L.T("Kiểm tra ngay", "Check now"), fBody);
            checkNow.Click += delegate { if (cat.PendingUpdate != null) cat.AskInstall(); else cat.CheckUpdate(true); };
            Row(p, ref y, L.T("Tự kiểm tra bản mới", "Check for updates"),
                L.T("Thỉnh thoảng hỏi GitHub xem có bản mới không, có thì báo để bạn cập nhật bằng một cú bấm. Chỉ hỏi số phiên bản, không gửi gì của bạn.",
                    "Asks GitHub now and then whether a new version is out, and lets you update in one click. Only the version number is fetched; nothing of yours is sent."),
                MakeToggle(delegate { return cat.UpdateCheckOn; }, delegate(bool on) { cat.SetUpdateCheck(on); }));
            Row(p, ref y, L.T("Cập nhật", "Update"),
                L.T("Đang dùng v", "You have v") + Assembly.GetExecutingAssembly().GetName().Version.ToString(3) + ".", checkNow);
            bool inst = Installer.IsInstalled;
            var instChip = new Chip(inst ? L.T("Gỡ cài đặt…", "Uninstall…") : L.T("Cài vào máy", "Install"), fBody);
            instChip.Click += delegate
            {
                try { Process.Start(new ProcessStartInfo(Application.ExecutablePath, inst ? "--uninstall" : "--install") { UseShellExecute = true }); } catch { }
            };
            Row(p, ref y, inst ? L.T("Đã cài vào máy", "Installed") : L.T("Cài vào máy", "Install on this PC"),
                inst ? L.T("Có trong Start Menu và Settings › Apps. Bấm để gỡ khỏi máy.", "Listed in the Start Menu and Settings › Apps. Click to remove it.")
                     : L.T("Đang chạy bản portable. Cài vào máy để có lối tắt trong Start Menu và gỡ được trong Settings › Apps.",
                           "You're running the portable copy. Install it to get a Start Menu shortcut and uninstall from Settings › Apps."),
                instChip);
            var notesChip = new Chip(L.T("Xem", "View"), fBody);
            notesChip.Click += delegate { cat.ShowNotesHistory(); };
            Row(p, ref y, L.T("Ghi chú cập nhật", "Release notes"),
                L.T("Xem từng phiên bản đã thêm gì, từ v1.5.0 tới giờ.", "See what each version added, from v1.5.0 until now."), notesChip);
            var again = new Chip(L.T("Mở lại", "Open"), fBody);
            again.Click += delegate { cat.OpenWelcome(); };
            Row(p, ref y, L.T("Màn hình chào mừng", "Welcome screen"),
                L.T("Các bước chỉnh nhanh lúc mới cài: chọn mèo, bàn phím, kiểu chơi.", "The quick setup shown after install: cat, keyboard, play style."), again);

            Section(p, ref y, L.T("Thông báo", "Notifications"),
                L.T("Chọn những thông báo mèo được hiện ở góc màn hình. Báo lỗi khi bạn vừa bấm gì đó thì vẫn luôn hiện.",
                    "Choose which notifications the cat may show in the corner of the screen. Errors about something you just did always show."));
            Row(p, ref y, L.T("Hiện thông báo", "Show notifications"),
                L.T("Tắt: mèo không hiện thông báo nào ở góc màn hình.", "Off: the cat shows no notifications in the corner of the screen."),
                MakeToggle(delegate { return cat.Cfg.Notify; }, delegate(bool on) { cat.SetNotify(on); }));
            {
                var ids = CatForm.NotifyIds;
                var nNames = new string[ids.Length]; var nTips = new string[ids.Length];
                var nGets = new Func<bool>[ids.Length]; var nSets = new Action<bool>[ids.Length];
                string[] nGlyph = { "\uE896", "\uE734", "\uE7B3", "\uE735", "\uEB51", "\uEA18", "\uE82F" };
                for (int i = 0; i < ids.Length; i++)
                {
                    string id = ids[i];
                    nNames[i] = CatForm.NotifyName(id); nTips[i] = CatForm.NotifyTip(id);
                    nGets[i] = delegate { return cat.Cfg.Notify && cat.NotifyTypeOn(id); };
                    nSets[i] = delegate(bool on) { cat.SetNotifyType(id, on); };
                }
                ToggleGrid(p, ref y, nNames, nGlyph, nTips, nGets, nSets);
            }
            var testChip = new Chip(L.T("Xem thử", "Try it"), fBody);
            testChip.Click += delegate { cat.TestNotify(); };
            Row(p, ref y, L.T("Thông báo thử", "Test notification"),
                L.T("Hiện một thông báo mẫu để xem nó trông thế nào.", "Shows a sample notification so you can see how it looks."), testChip);

            Section(p, ref y, L.T("Sao lưu cài đặt", "Back up settings"),
                L.T("Cài đặt và thống kê nằm ngay cạnh file app, trong thư mục " + Settings.DataFolder + ". Xuất ra một file để giữ lại hoặc mang sang máy khác.",
                    "Settings and stats live right next to the app, in the " + Settings.DataFolder + " folder. Export them to a file to keep or move to another PC."));
            var expChip = new Chip(L.T("Xuất ra file…", "Export to file…"), fBody);
            expChip.Click += delegate { ExportSettings(); };
            Row(p, ref y, L.T("Xuất cài đặt", "Export settings"),
                L.T("Lưu mèo, bàn phím, màu, hiệu ứng, âm thanh… ra một file .txt. Không kèm số phím, thành tựu.", "Saves cat, keyboard, colors, effects, sounds… to a .txt file. Key counts and achievements stay out."), expChip);
            var impChip = new Chip(L.T("Nhập từ file…", "Import from file…"), fBody);
            impChip.Click += delegate { ImportSettings(); };
            Row(p, ref y, L.T("Nhập cài đặt", "Import settings"),
                L.T("Đọc file đã xuất, áp dụng rồi mở lại app. Số phím, thành tựu và vị trí mèo của máy này giữ nguyên.", "Reads an exported file, applies it and restarts the app. This PC's key counts, achievements and cat position stay."), impChip);
            var dirChip = new Chip(L.T("Mở thư mục", "Open folder"), fBody);
            dirChip.Click += delegate { try { System.IO.Directory.CreateDirectory(Settings.Dir); Process.Start("explorer.exe", "\"" + Settings.Dir + "\""); } catch { } };
            forceDesc = true;
            Row(p, ref y, L.T("Nơi lưu dữ liệu", "Data folder"), Settings.Dir, dirChip);
            forceDesc = false;

            Section(p, ref y, L.T("Quyền riêng tư & giới thiệu", "Privacy & about"));
            var openDir = new Chip(L.T("Mở thư mục dữ liệu", "Open data folder"), fBody);
            openDir.Click += delegate
            {
                try { System.IO.Directory.CreateDirectory(Settings.Dir); Process.Start("explorer.exe", "\"" + Settings.Dir + "\""); } catch { }
            };
            Row(p, ref y, L.T("Quyền riêng tư", "Privacy"),
                L.T("App không ghi lại, không lưu và không gửi đi phím nào bạn gõ. App chỉ lưu tổng số lần bấm mỗi ngày, trên máy bạn.",
                    "The app never records, stores or sends the keys you type. It only keeps a daily total of key presses, on your PC."),
                openDir);
            var gh = new Chip("GitHub", fBody);
            gh.Click += delegate { try { Process.Start(CatForm.RepoUrl); } catch { } };
            Row(p, ref y, L.T("Giới thiệu", "About"),
                L.T("Mèo Gõ Phím v" + Assembly.GetExecutingAssembly().GetName().Version.ToString(3) + ", do " + CatForm.Author + " làm. Mã nguồn mở (giấy phép MIT) trên GitHub; dùng lại thì nhớ ghi nguồn nhé.",
                    "Typing Cat v" + Assembly.GetExecutingAssembly().GetName().Version.ToString(3) + ", made by " + CatForm.Author + ". Open source (MIT license) on GitHub; please credit the author if you reuse it."),
                gh);
            AddSpacer(p, y);
            return p;
        }

        // ---------- Trang: Thống kê ----------
        Panel BuildStats()
        {
            int y;
            var p = NewPage(L.T("Thống kê & thành tựu", "Stats & achievements"),
                L.T("Số phím mỗi ngày, tốc độ gõ, mục tiêu và thành tựu. Chỉ lưu con số, không lưu nội dung gõ.", "Keys per day, typing speed, goals and achievements. Only numbers are kept, never what you type."), out y);

            int gap = UI.D(12), cw = (PageW - 3 * gap) / 4, ch = UI.D(84);
            stToday = StatCard(p, X0, y, cw, ch, L.T("Hôm nay", "Today"));
            stTotal = StatCard(p, X0 + (cw + gap), y, cw, ch, L.T("Tổng cộng", "All time"));
            stAvg = StatCard(p, X0 + 2 * (cw + gap), y, cw, ch, L.T("Trung bình / ngày", "Daily average"));
            stBest = StatCard(p, X0 + 3 * (cw + gap), y, cw, ch, L.T("Kỷ lục", "Best day"));
            stBestCap = (Label)stBest.Tag;
            y += ch + UI.D(18);

            ChipRow(p, X0, y, new[] { L.T("7 ngày", "7 days"), L.T("30 ngày", "30 days"), L.T("90 ngày", "90 days") },
                delegate(int i) { range = i == 0 ? 7 : (i == 1 ? 30 : 90); Sync(); },
                delegate { return range == 7 ? 0 : (range == 30 ? 1 : 2); });
            y += UI.D(32) + UI.D(12);

            chart = new DayChart { Bounds = new Rectangle(X0, y, PageW, UI.D(170)), AxisFont = fSmall, TipFont = fBodyBold };
            p.Controls.Add(chart);
            y += chart.Height + UI.D(20);

            var goalNames = new string[CatForm.GoalPresets.Length];
            for (int i = 0; i < goalNames.Length; i++) goalNames[i] = CatForm.GoalPresets[i] == 0 ? L.T("Tắt", "Off") : L.N(CatForm.GoalPresets[i]);
            var goalPanel = ChipHolder(UI.Card, goalNames, delegate(int i) { cat.SetGoal(CatForm.GoalPresets[i]); },
                delegate { return Array.IndexOf(CatForm.GoalPresets, cat.Cfg.Goal); }, PageW - UI.D(40));
            Row(p, ref y, L.T("Mục tiêu mỗi ngày", "Daily goal"),
                L.T("Gõ đủ số phím này trong ngày thì mèo ăn mừng. Tiến độ hiện ở dòng đầu menu chuột phải.",
                    "Type this many keys in a day and the cat celebrates. Progress shows at the top of the right-click menu."),
                null, goalPanel, goalPanel.Height + UI.D(16));
            Func<string> wpmText = delegate
            {
                int today = cat.WpmBestOn(UI.Key(DateTime.Today));
                return L.T("Hiện số từ/phút cạnh bàn phím khi bạn gõ liền tay (5 phím chữ = 1 từ).\n", "Shows words per minute next to the keyboard while you type (5 letters = 1 word).\n") +
                    L.T("Hôm nay nhanh nhất: " + (today > 0 ? today + " WPM" : "–") + "  ·  Kỷ lục: " + (cat.Cfg.WpmBest > 0 ? cat.Cfg.WpmBest + " WPM" : "–"),
                        "Today's best: " + (today > 0 ? today + " WPM" : "–") + "  ·  All-time best: " + (cat.Cfg.WpmBest > 0 ? cat.Cfg.WpmBest + " WPM" : "–"));
            };
            forceDesc = true;
            var wpmRow = Row(p, ref y, L.T("Tốc độ gõ (WPM)", "Typing speed (WPM)"), wpmText(),
                MakeToggle(delegate { return cat.Cfg.WpmOn; }, delegate(bool on) { cat.SetWpm(on); }));
            forceDesc = false;
            Label wpmDesc = null;
            foreach (Control c in wpmRow.Controls) { var l = c as Label; if (l != null && l.Font == fSmall) wpmDesc = l; }
            Action wpmSync = delegate { if (wpmDesc != null) wpmDesc.Text = wpmText(); };
            syncers.Add(wpmSync); statsLive.Add(wpmSync);

            // ----- Thành tựu -----
            Section(p, ref y, L.T("Thành tựu", "Achievements"),
                L.T("Mở dần khi bạn gõ phím và chơi với mèo. Không điểm danh, không chuỗi ngày, đã đạt là giữ mãi. Vài thành tựu tặng phụ kiện mới cho mèo.",
                    "They unlock bit by bit as you type and play with the cat. No daily check-ins or streaks, and they're yours forever. Some give the cat a new accessory."));
            int agap = UI.D(12), aw = (PageW - agap) / 2, ah = UI.D(96);
            var achTiles = new List<AchTile>();
            for (int i = 0; i < CatForm.Achs.Length; i++)
            {
                var t = new AchTile(fBodyBold, fSmall, aw, ah) { Location = new Point(X0 + (i % 2) * (aw + agap), y + (i / 2) * (ah + agap)) };
                p.Controls.Add(t); achTiles.Add(t);
            }
            y += ((CatForm.Achs.Length + 1) / 2) * (ah + agap) + UI.D(8);
            Action achSync = delegate
            {
                for (int i = 0; i < achTiles.Count; i++)
                {
                    var a = CatForm.Achs[i]; var t = achTiles[i];
                    long have = cat.AchProgress(a.Id);
                    bool done = cat.HasAch(a.Id);
                    string prog = done ? L.T("Đã đạt", "Done") : L.N(Math.Min(have, a.Need)) + " / " + L.N(a.Need);
                    string rew = a.Reward.Length > 0 ? (done ? L.T("Quà: ", "Reward: ") + CatAcc.Name(a.Reward) + L.T(" · đã mở khoá", " · unlocked")
                                                             : L.T("Quà: ", "Reward: ") + CatAcc.Name(a.Reward)) : "";
                    float k = done ? 1 : Math.Min(1f, have / (float)a.Need);
                    if (t.Title != a.Name || t.Prog != prog || t.Done != done || t.Reward != rew || Math.Abs(t.K - k) > 0.001f)
                    {
                        t.Title = a.Name; t.How = a.How; t.Prog = prog; t.Done = done; t.Reward = rew; t.K = k;
                        t.Invalidate();
                    }
                }
            };
            syncers.Add(achSync); statsLive.Add(achSync);

            // ----- Lưu & chia sẻ -----
            Section(p, ref y, L.T("Lưu & chia sẻ", "Save & share"));
            var week = new Chip(L.T("Lưu ảnh…", "Save image…"), fBody);
            week.Click += delegate { cat.ExportWeekCard(this); };
            Row(p, ref y, L.T("Thẻ tổng kết tuần", "Weekly summary card"),
                L.T("Ảnh PNG 7 ngày qua: tổng phím, ngày nhiều nhất, tốc độ nhanh nhất, kèm hình mèo của bạn. Chỉ có con số, không có nội dung gõ.",
                    "A PNG of the last 7 days: total keys, best day and top speed, with your cat. Numbers only, never what you typed."), week);
            var csv = new Chip(L.T("Xuất CSV…", "Export CSV…"), fBody);
            csv.Click += delegate { cat.ExportCsv(this); };
            Row(p, ref y, L.T("Xuất thống kê", "Export statistics"),
                L.T("Lưu số phím từng ngày ra file CSV, mở bằng Excel hoặc Google Sheets.", "Save your daily key counts to a CSV file for Excel or Google Sheets."), csv);

            Section(p, ref y, L.T("Chi tiết từng ngày", "Day by day"));
            list = new ListView
            {
                Bounds = new Rectangle(X0, y, PageW, UI.D(320)),
                View = View.Details, FullRowSelect = true, HeaderStyle = ColumnHeaderStyle.Nonclickable, BorderStyle = BorderStyle.None,
                BackColor = UI.Card, ForeColor = UI.Text, Font = fBody, OwnerDraw = true, MultiSelect = false,
                SmallImageList = new ImageList { ImageSize = new Size(1, UI.D(30)) }
            };
            int lw = list.Width - SystemInformation.VerticalScrollBarWidth - 2;
            list.Columns.Add(L.T("Ngày", "Date"), (int)(lw * 0.44f));
            list.Columns.Add(L.T("Số phím", "Keys"), (int)(lw * 0.2f), HorizontalAlignment.Right);
            list.Columns.Add("", lw - (int)(lw * 0.44f) - (int)(lw * 0.2f));
            typeof(Control).GetProperty("DoubleBuffered", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(list, true, null);
            list.HandleCreated += delegate
            {
                try
                {
                    SetWindowTheme(list.Handle, ScrollTheme, null);                                          // thanh cuộn theo giao diện
                    SetWindowTheme(SendMessage(list.Handle, 0x101F /*LVM_GETHEADER*/, IntPtr.Zero, IntPtr.Zero), UI.Light ? "ItemsView" : "DarkMode_ItemsView", null);
                }
                catch { }
            };
            list.DrawColumnHeader += delegate(object s, DrawListViewColumnHeaderEventArgs e)
            {
                using (var b = new SolidBrush(UI.Side)) e.Graphics.FillRectangle(b, e.Bounds);
                var r = new Rectangle(e.Bounds.X + UI.D(12), e.Bounds.Y, e.Bounds.Width - UI.D(24), e.Bounds.Height);
                TextRenderer.DrawText(e.Graphics, e.Header.Text, fSmallBold, r, UI.Sub, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix |
                    (e.ColumnIndex == 1 ? TextFormatFlags.Right : TextFormatFlags.Left));
            };
            list.DrawItem += delegate { };
            list.DrawSubItem += delegate(object s, DrawListViewSubItemEventArgs e)
            {
                var g = e.Graphics;
                bool today = e.Item.Name == UI.Key(DateTime.Today);
                Color bg = e.Item.Selected ? UI.CardHi : (e.ItemIndex % 2 == 0 ? UI.Card : UI.CardAlt);
                using (var b = new SolidBrush(bg)) g.FillRectangle(b, e.Bounds);
                if (e.ColumnIndex == 2)
                {
                    int v = (int)e.Item.Tag;
                    float k = listMax > 0 ? v / (float)listMax : 0;
                    float w = (e.Bounds.Width - UI.D(28)) * k;
                    if (w >= 1)
                    {
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        float h = UI.D(8), y0 = e.Bounds.Y + (e.Bounds.Height - h) / 2;
                        using (var b = new SolidBrush(today ? UI.Accent : UI.Bar)) using (var path = Gfx.RR(e.Bounds.X + UI.D(14), y0, Math.Max(h, w), h, h / 2)) g.FillPath(b, path);
                    }
                    return;
                }
                var r = new Rectangle(e.Bounds.X + UI.D(12), e.Bounds.Y, e.Bounds.Width - UI.D(24), e.Bounds.Height);
                TextRenderer.DrawText(g, e.SubItem.Text, today ? fBodyBold : fBody, r, today ? UI.Text : (e.ColumnIndex == 0 ? UI.Text : UI.Sub),
                    TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix |
                    (e.ColumnIndex == 1 ? TextFormatFlags.Right : TextFormatFlags.Left));
            };
            p.Controls.Add(list);
            AddSpacer(p, y + list.Height);
            return p;
        }

        // Thẻ số liệu; nhãn phụ cất trong Tag của nhãn số
        Label StatCard(Panel p, int x, int y, int w, int h, string caption)
        {
            var card = new CardPanel { Bounds = new Rectangle(x, y, w, h) };
            p.Controls.Add(card);
            var val = AddLabel(card, "0", fBig, UI.Text, UI.D(16), UI.D(12));
            val.AutoSize = false;
            val.AutoEllipsis = true;
            val.Size = new Size(w - UI.D(24), UI.D(36));
            var cap = AddLabel(card, caption, fSmall, UI.Sub, UI.D(18), UI.D(52));
            cap.AutoSize = false;
            cap.AutoEllipsis = true;
            cap.Size = new Size(w - UI.D(24), UI.D(20));
            val.Tag = cap;
            return val;
        }

        // Khoảng trống cuối trang để thanh cuộn chừa lề dưới
        void AddSpacer(Panel p, int y) { p.Controls.Add(new Panel { Bounds = new Rectangle(X0, y, 1, UI.D(24)), BackColor = p.BackColor }); }

        // ---------- Số liệu thống kê ----------
        void RefreshStats(bool full)
        {
            if (stToday == null || stToday.IsDisposed) return;
            var counts = cat.DailyCounts();
            DateTime today = DateTime.Today;
            string tk = UI.Key(today);
            int todayN; counts.TryGetValue(tk, out todayN);
            string key = tk + "|" + todayN + "|" + range + "|" + counts.Count;
            if (!full && key == statsKey) return;
            statsKey = key;

            long total = 0; int days = 0, best = 0; string bestKey = "";
            foreach (var kv in counts)
            {
                if (kv.Value <= 0) continue;
                total += kv.Value; days++;
                if (kv.Value > best || (kv.Value == best && string.CompareOrdinal(kv.Key, bestKey) > 0)) { best = kv.Value; bestKey = kv.Key; }
            }
            stToday.Text = L.N(todayN);
            stTotal.Text = L.N(total);
            stAvg.Text = L.N(days > 0 ? (long)Math.Round(total / (double)days) : 0);
            stBest.Text = L.N(best);
            DateTime bd;
            stBestCap.Text = L.T("Kỷ lục", "Best day") +
                (DateTime.TryParseExact(bestKey, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out bd) ? " · " + UI.Short(bd) : "");

            var pts = new List<KeyValuePair<DateTime, int>>();
            for (int i = range - 1; i >= 0; i--)
            {
                var d = today.AddDays(-i);
                int v; counts.TryGetValue(UI.Key(d), out v);
                pts.Add(new KeyValuePair<DateTime, int>(d, v));
            }
            chart.SetData(pts);

            // danh sách: mọi ngày có số liệu, mới nhất ở trên, luôn có dòng hôm nay
            var keys = new List<string>();
            foreach (var kv in counts) if (kv.Value > 0) keys.Add(kv.Key);
            if (!keys.Contains(tk)) keys.Add(tk);
            keys.Sort(StringComparer.Ordinal);
            keys.Reverse();
            int max = 1;
            foreach (var k in keys) { int v; counts.TryGetValue(k, out v); max = Math.Max(max, v); }

            if (!full && keys.Count == listCount && list.Items.Count > 0 && list.Items[0].Name == tk && max == listMax)
            {
                // chỉ số của hôm nay thay đổi: sửa đúng dòng đầu
                list.Items[0].SubItems[1].Text = L.N(todayN);
                list.Items[0].Tag = todayN;
                list.Invalidate(list.Items[0].Bounds);
                return;
            }
            listMax = max;
            listCount = keys.Count;
            list.BeginUpdate();
            list.Items.Clear();
            foreach (var k in keys)
            {
                DateTime d;
                if (!DateTime.TryParseExact(k, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d)) continue;
                int v; counts.TryGetValue(k, out v);
                string name = UI.Long(d) + (k == tk ? "  ·  " + L.T("hôm nay", "today") : "");
                var it = new ListViewItem(name) { Name = k, Tag = v };
                it.SubItems.Add(L.N(v));
                it.SubItems.Add("");
                list.Items.Add(it);
            }
            list.EndUpdate();
        }
    }
}
