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
                Bg = Gfx.C("F3F4F8"); Side = Gfx.C("FFFFFF"); Card = Gfx.C("FFFFFF"); CardAlt = Gfx.C("F7F8FB"); CardHi = Gfx.C("ECEEF5");
                Field = Gfx.C("F6F7FB"); Border = Gfx.C("D8DBE5"); Text = Gfx.C("1D1F2B"); Sub = Gfx.C("6A6F82");
                Accent = Gfx.C("6C63FF"); AccentHi = Gfx.C("847CFF"); Bar = Gfx.C("C9C5FF"); ToggleHover = Gfx.C("C4C8D4");
            }
            else
            {
                Bg = Gfx.C("16161D"); Side = Gfx.C("1E1E27"); Card = Gfx.C("24242F"); CardAlt = Gfx.C("282834"); CardHi = Gfx.C("30303E");
                Field = Gfx.C("1B1B24"); Border = Gfx.C("3A3A4A"); Text = Gfx.C("ECECF4"); Sub = Gfx.C("9C9CB2");
                Accent = Gfx.C("6C63FF"); AccentHi = Gfx.C("8F88FF"); Bar = Gfx.C("4A4785"); ToggleHover = Gfx.C("4A4A5E");
            }
        }

        public static float Dpi = 1f;
        public static int D(float v) { return (int)Math.Round(v * Dpi); }

        public static Font Semi(float size)
        {
            var f = new Font("Segoe UI Semibold", size);
            if (f.Name == "Segoe UI Semibold") return f;
            f.Dispose();
            return new Font("Segoe UI", size, FontStyle.Bold);
        }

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
            Color off = hover ? UI.ToggleHover : UI.Border, onC = hover ? UI.AccentHi : UI.Accent;
            using (var b = new SolidBrush(Gfx.Lerp(off, onC, pos))) using (var p = Gfx.RR(0, 0, w, h, h / 2)) g.FillPath(b, p);
            float k = h - UI.D(6), x = UI.D(3) + (w - k - UI.D(6)) * pos;
            using (var b = new SolidBrush(Color.FromArgb(50, 0, 0, 0))) g.FillEllipse(b, x, UI.D(3) + 1, k, k);
            using (var b = new SolidBrush(Color.White)) g.FillEllipse(b, x, UI.D(3), k, k);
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
            TextRenderer.DrawText(g, Sub, fSub, new Rectangle(UI.D(6), ty + UI.D(21), Width - UI.D(12), UI.D(18)), UI.Sub, flags);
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
                using (var d = new ColorDialog { FullOpen = true, AnyColor = true, Color = val })
                    if (d.ShowDialog(FindForm()) == DialogResult.OK) Commit(Color.FromArgb(255, d.Color));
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

    // Thẻ nền bo góc
    // Khung xem trước sống: vẽ lại đúng cảnh của nhân vật đang chạy (~20 hình/giây)
    class LivePreview : UiControl
    {
        readonly Action<Graphics, Rectangle> draw;
        readonly Timer tick = new Timer { Interval = 50 };
        public LivePreview(Action<Graphics, Rectangle> draw)
        {
            this.draw = draw;
            tick.Tick += delegate { if (Visible && FindForm() != null && FindForm().WindowState != FormWindowState.Minimized) Invalidate(); };
            tick.Start();
        }
        protected override void Dispose(bool disposing) { if (disposing) tick.Dispose(); base.Dispose(disposing); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; ClearToParent(g); UI.Prep(g);
            float r = UI.D(14);
            using (var p = Gfx.RR(0, 0, Width - 1, Height - 1, r))
            {
                Color top = UI.Light ? Gfx.C("E9ECF7") : Gfx.C("2C2B45"), bottom = UI.Light ? Gfx.C("F8F9FD") : Gfx.C("1F1F2C");
                using (var b = new LinearGradientBrush(new Rectangle(0, 0, Width, Height), top, bottom, 90f)) g.FillPath(b, p);
                var st = g.Save();
                g.SetClip(p);
                draw(g, new Rectangle(UI.D(6), UI.D(6), Width - UI.D(12), Height - UI.D(10)));
                g.Restore(st);
                using (var pen = new Pen(UI.Border)) g.DrawPath(pen, p);
            }
        }
    }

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
            using (var b = new SolidBrush(UI.Card)) using (var p = Gfx.RR(0, 0, Width - 1, Height - 1, UI.D(10))) g.FillPath(b, p);
        }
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
            Height = items.Length * ItemH;
        }
        int ItemH { get { return UI.D(42); } }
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

        public const int PageCharacter = 0, PageKeyboard = 1, PageTyping = 2, PageSystem = 3, PageStats = 4;
        const int LogicalW = 860, LogicalH = 660, SideW = 210;
        readonly CatForm cat;
        readonly List<Action> syncers = new List<Action>();
        readonly List<Action> imageJobs = new List<Action>();   // vẽ lại ảnh xem trước khi ngoại hình đổi
        readonly Timer liveTimer = new Timer { Interval = 1000 };
        readonly Font fTitle, fH, fBody, fBodyBold, fSmall, fSmallBold, fBig, fTile, fTileSub;
        NavList nav;
        Panel[] pages;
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

        public SettingsForm(CatForm cat, int startPage)
        {
            this.cat = cat;
            page = Math.Max(0, Math.Min(PageStats, startPage));
            UI.Dpi = cat.DpiScale;
            UI.Apply(cat.LightTheme);
            fTitle = UI.Semi(17f); fH = UI.Semi(11f); fBody = new Font("Segoe UI", 9.75f); fBodyBold = UI.Semi(9.75f);
            fSmall = new Font("Segoe UI", 8.75f); fSmallBold = UI.Semi(8.5f); fBig = UI.Semi(18f);
            fTile = UI.Semi(9f); fTileSub = new Font("Segoe UI", 8.25f);

            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = UI.Bg;
            ForeColor = UI.Text;
            Font = fBody;
            ClientSize = new Size(UI.D(LogicalW), UI.D(LogicalH));
            KeyPreview = true;

            BuildAll();
            liveTimer.Tick += delegate { if (page == PageStats) RefreshStats(false); };
            liveTimer.Start();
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
            if (e.KeyCode == System.Windows.Forms.Keys.Escape) Close();
            base.OnKeyDown(e);
        }

        protected override void OnActivated(EventArgs e) { base.OnActivated(e); Sync(); }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            liveTimer.Stop();
            liveTimer.Dispose();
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

        public void ScrollCurrent(int y) { pages[page].AutoScrollPosition = new Point(0, y); }

        public void ShowPage(int i)
        {
            page = Math.Max(0, Math.Min(pages.Length - 1, i));
            nav.Selected = page;
            for (int k = 0; k < pages.Length; k++) pages[k].Visible = k == page;
            if (page == PageStats) RefreshStats(true);
        }

        string LookKey()
        {
            var c = cat.Cfg;
            return string.Join("|", new object[] { c.KbStyleId, c.Layout, c.CatId, c.CFur, c.CCream, c.CEye, c.CEar, c.CPatCol, c.CPattern,
                c.KBody, c.KCap, c.KAccent, c.KPress, c.KMouse, c.KGlow, c.KTexture, c.KMouseShape, c.Png1 });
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
            syncers.Clear();
            imageJobs.Clear();
            lookKey = null;
            builtEn = L.En;
            statsKey = ""; listCount = -1;
            Text = L.T("Cài đặt · Mèo Gõ Phím", "Settings · Typing Cat");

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
            AddLabel(side, "v" + Assembly.GetExecutingAssembly().GetName().Version.ToString(2) + " · " + L.T("xem trước trực tiếp", "live preview"), fSmall, UI.Sub, UI.D(21), UI.D(196));
            imageJobs.Add(delegate { SetWindowIcon(); });
            syncers.Add(delegate { appName.Text = cat.Cfg.PetName.Length > 0 ? cat.Cfg.PetName : L.T("Mèo Gõ Phím", "Typing Cat"); });

            nav = new NavList(
                new[] { L.T("Nhân vật", "Character"), L.T("Bàn phím & chuột", "Keyboard & mouse"),
                        L.T("Gõ phím", "Typing"), L.T("Hệ thống", "System"), L.T("Thống kê", "Statistics") },
                new[] { "", "", "", "", "" }, fBody);
            nav.Bounds = new Rectangle(0, UI.D(226), sideW, nav.Height);
            nav.SelectedChanged += delegate { ShowPage(nav.Selected); };
            side.Controls.Add(nav);

            var foot = AddLabel(side, L.T("Mọi thay đổi được áp dụng\nvà lưu ngay.", "Changes apply and save\ninstantly."), fSmall, UI.Sub, UI.D(20), 0);
            foot.Top = ClientSize.Height - foot.Height - UI.D(18);

            // nút đổi nhanh sáng / tối (bấm để chuyển sang chế độ còn lại)
            var quick = new Chip(UI.Light ? L.T("☾  Chuyển sang tối", "☾  Switch to dark") : L.T("☀  Chuyển sang sáng", "☀  Switch to light"), fBody);
            quick.Location = new Point(UI.D(18), foot.Top - quick.Height - UI.D(12));
            quick.Click += delegate { cat.SetUiTheme(UI.Light ? "dark" : "light"); };
            side.Controls.Add(quick);

            pages = new[] { BuildCharacter(), BuildKeyboard(), BuildTyping(), BuildSystem(), BuildStats() };
            foreach (var p in pages)
            {
                p.Bounds = new Rectangle(0, 0, content.Width, content.Height);
                p.Visible = false;
                content.Controls.Add(p);
            }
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
            AddLabel(p, sub, fSmall, UI.Sub, X0, UI.D(62), PageW);
            y = UI.D(98);
            return p;
        }

        void Section(Panel p, ref int y, string text, string note = null)
        {
            AddLabel(p, text.ToUpper(L.Culture), fSmallBold, UI.Sub, X0 + UI.D(2), y);
            y += UI.D(24);
            if (note != null)
            {
                var l = AddLabel(p, note, fSmall, UI.Sub, X0 + UI.D(2), y, PageW);
                y += l.Height + UI.D(10);
            }
        }

        // Một dòng cài đặt: tiêu đề, mô tả, control bên phải và (tuỳ chọn) control phía dưới
        CardPanel Row(Panel page, ref int y, string title, string desc, Control right, Control below = null, int belowH = 0)
        {
            int baseH = UI.D(70), h = baseH + belowH;
            var card = new CardPanel { Bounds = new Rectangle(X0, y, PageW, h) };
            page.Controls.Add(card);
            int textW = PageW - UI.D(40) - (right != null ? right.Width + UI.D(20) : 0);
            AddLabel(card, title, fBodyBold, UI.Text, UI.D(20), UI.D(14), textW);
            var dl = AddLabel(card, desc, fSmall, UI.Sub, UI.D(20), UI.D(38), textW);
            if (dl.Bottom + UI.D(14) > baseH) { baseH = dl.Bottom + UI.D(14); h = baseH + belowH; card.Height = h; }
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

        Panel ChipHolder(Color bg, string[] labels, Action<int> pick, Func<int> current)
        {
            var holder = new Panel { BackColor = bg };
            var chips = ChipRow(holder, 0, 0, labels, pick, current);
            var last = chips[chips.Count - 1];
            holder.Size = new Size(last.Right + 1, last.Height + 1);
            return holder;
        }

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
            Func<string> selected, Action<string> click)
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
            syncers.Add(delegate { string s = selected(); foreach (var t in tiles) t.Selected = t.Key == s; });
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

        // ---------- Trang: Nhân vật ----------
        Panel BuildCharacter()
        {
            int y;
            var p = NewPage(L.T("Nhân vật", "Character"),
                L.T("Chọn và tô màu chú mèo, hoặc dùng ảnh nhân vật của riêng bạn (PNG nền trong suốt).",
                    "Pick and color your cat, or use your own character image (a PNG with a transparent background)."), out y);

            Section(p, ref y, L.T("Mèo", "Cat"),
                L.T("Dùng khi chưa chọn ảnh nhân vật. Đổi màu bên dưới sẽ tự chuyển sang mèo Tùy chỉnh.",
                    "Used when no character image is chosen. Changing a color below switches to the Custom cat."));
            var catIds = new List<string>();
            foreach (var c in CatLook.All) catIds.Add(c.Id);
            catIds.Add("custom");
            TileGrid(p, ref y, catIds.ToArray(),
                delegate(string k)
                {
                    if (k == "custom") return new[] { L.T("Tùy chỉnh", "Custom"), L.T("Màu của bạn", "Your colors") };
                    return new[] { CatLook.Find(k).DisplayName, "" };
                },
                delegate(string k) { return Cat.MakeHead(k == "custom" ? CatLook.Custom(cat.Cfg) : CatLook.Find(k), UI.D(54)); },
                UI.D(56), delegate { return cat.Cfg.CatId; }, delegate(string k) { cat.SetCat(k); });

            var ccfg = cat.Cfg;
            Func<CatLook> cur = delegate { return cat.CurrentCat; };
            FieldCard(p, ref y,
                new[] { L.T("Lông", "Fur"), L.T("Yếm & mõm", "Chest & muzzle"), L.T("Mắt", "Eyes"), L.T("Tai trong & mũi", "Inner ears & nose"), L.T("Màu hoạ tiết", "Pattern color") },
                new Control[] {
                    MakeColor(UI.Card, delegate { return Hex(cur().Fur); }, delegate(Color c) { cat.SetCatColor("c_fur", c); }),
                    MakeColor(UI.Card, delegate { return Hex(cur().Cream); }, delegate(Color c) { cat.SetCatColor("c_cream", c); }),
                    MakeColor(UI.Card, delegate { return Hex(cur().Eye); }, delegate(Color c) { cat.SetCatColor("c_eye", c); }),
                    MakeColor(UI.Card, delegate { return Hex(cur().EarIn); }, delegate(Color c) { cat.SetCatColor("c_ear", c); }),
                    MakeColor(UI.Card, delegate { return cur().Pattern != 0 ? Hex(cur().PatCol) : ccfg.CPatCol; }, delegate(Color c) { cat.SetCatColor("c_patcol", c); }) },
                new[] { L.T("Hoạ tiết", "Pattern") },
                new Control[] { ChipHolder(UI.Card, new[] { L.T("Trơn", "Plain"), L.T("Sọc mướp", "Tabby"), L.T("Tam thể", "Calico") },
                    delegate(int i) { cat.SetCatPattern(i); }, delegate { return cur().Pattern; }) });

            var name = new TextBox { Font = fBody, BackColor = UI.Field, ForeColor = UI.Text, BorderStyle = BorderStyle.FixedSingle, Width = UI.D(220), MaxLength = 24 };
            name.TextChanged += delegate { cat.SetPetName(name.Text); };
            syncers.Add(delegate { if (!name.Focused && name.Text != cat.Cfg.PetName) name.Text = cat.Cfg.PetName; });
            Row(p, ref y, L.T("Tên nhân vật", "Character name"),
                L.T("Hiện trên đầu khi bạn bấm vào nhân vật, và ở biểu tượng dưới khay.", "Shown above its head when you click it, and on the tray icon."), name);

            Section(p, ref y, L.T("Ảnh nhân vật", "Character image"),
                L.T("Nên dùng ảnh PNG nền trong suốt; phần dưới ảnh sẽ nằm sau bàn phím. Bạn tự chịu trách nhiệm về bản quyền của ảnh.",
                    "A PNG with a transparent background works best; the bottom of the image sits behind the keyboard. You are responsible for the image's copyright."));

            Section(p, ref y, L.T("Mèo nằm", "Lying down"),
                L.T("Mèo hạ người nằm xuống, đầu gối lên bàn phím. Gõ phím hoặc bấm chuột ở chỗ khác thì mèo dậy.",
                    "The cat lies down with its head on the keyboard. Type, or click somewhere else, to wake it."));
            int[] idles = { 0, 30, 60, 180, 300 };
            Row(p, ref y, L.T("Nằm ngủ khi bạn không dùng máy", "Lie down to sleep when you're away"),
                L.T("Sau bao lâu không gõ phím, không bấm chuột.", "After how long without typing or clicking."),
                ChipHolder(UI.Card, new[] { L.T("Tắt", "Off"), L.T("30 giây", "30 s"), L.T("1 phút", "1 min"), L.T("3 phút", "3 min"), L.T("5 phút", "5 min") },
                    delegate(int i) { cat.SetLieIdle(idles[i]); },
                    delegate { return Array.IndexOf(idles, cat.Cfg.LieIdle); }));
            Row(p, ref y, L.T("Nằm ngủ khi khoá màn hình / máy ngủ", "Sleep when you lock the screen or the PC sleeps"),
                L.T("Mở máy lại sẽ thấy mèo đang ngủ chờ bạn.", "When you come back, the cat is asleep waiting for you."),
                MakeToggle(delegate { return cat.Cfg.LieOnLock; }, delegate(bool on) { cat.SetLieOnLock(on); }));
            Row(p, ref y, L.T("Vuốt lông thì nằm ra rừ rừ", "Lie down and purr when stroked"),
                L.T("Rê chuột qua lại trên mèo vài lần (không cần bấm): mèo nằm ra, mắt cười, thả tim.",
                    "Move the mouse back and forth over the cat a few times (no click): it lies down, smiles and sends hearts."),
                MakeToggle(delegate { return cat.Cfg.LieStroke; }, delegate(bool on) { cat.SetLieStroke(on); }));
            Row(p, ref y, L.T("Nháy đúp để mèo nằm / dậy", "Double-click to lie down / get up"),
                L.T("Cũng có trong menu chuột phải: \"Cho mèo nằm ngủ\".", "Also in the right-click menu: \"Let the cat lie down\"."),
                MakeToggle(delegate { return cat.Cfg.LieDouble; }, delegate(bool on) { cat.SetLieDouble(on); }));

            var mainBtns = new Panel { BackColor = UI.Card };
            var mb = ChipRow(mainBtns, 0, 0, new[] { L.T("Chọn ảnh…", "Choose image…"), L.T("Bỏ ảnh", "Remove") },
                delegate(int i) { if (i == 0) PickPng(0); else cat.SetPng(0, null); }, null);
            mainBtns.Size = new Size(mb[1].Right + 1, mb[1].Height + 1);
            Row(p, ref y, L.T("Ảnh nhân vật", "Character image"),
                L.T("Có ảnh thì dùng ảnh thay cho mèo. Bỏ ảnh để quay lại mèo.", "When set, the image replaces the cat. Remove it to bring the cat back."), mainBtns);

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
                L.T("22 mẫu theo các phong cách bàn phím và chuột được ưa chuộng năm 2026, hoặc tự phối màu.",
                    "22 styles inspired by popular 2026 keyboard and mouse looks, or mix your own colors."), out y);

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
                new[] { L.T("Thân bàn phím", "Keyboard body"), L.T("Phím", "Keycaps"), L.T("Phím điểm nhấn", "Accent keys"), L.T("Đèn khi bấm", "Press light"), L.T("Chuột", "Mouse") },
                new Control[] {
                    MakeColor(UI.Card, delegate { return cfg.KBody; }, delegate(Color c) { cat.SetCustomColor("k_body", c); }),
                    MakeColor(UI.Card, delegate { return cfg.KCap; }, delegate(Color c) { cat.SetCustomColor("k_cap", c); }),
                    MakeColor(UI.Card, delegate { return cfg.KAccent; }, delegate(Color c) { cat.SetCustomColor("k_accent", c); }),
                    MakeColor(UI.Card, delegate { return cfg.KPress; }, delegate(Color c) { cat.SetCustomColor("k_press", c); }),
                    MakeColor(UI.Card, delegate { return cfg.KMouse; }, delegate(Color c) { cat.SetCustomColor("k_mouse", c); }) },
                new[] { L.T("Đèn nền", "Underglow"), L.T("Chất liệu", "Material"), L.T("Kiểu chuột", "Mouse shape") },
                new Control[] {
                    ChipHolder(UI.Card, new[] { L.T("Không", "None"), L.T("RGB cầu vồng", "RGB rainbow"), L.T("Neon 2 màu", "Two-tone neon") },
                        delegate(int i) { cat.SetCustomInt("k_glow", i); }, delegate { return isCustom() ? cfg.KGlow : -1; }),
                    ChipHolder(UI.Card, new[] { L.T("Trơn", "Plain"), L.T("Gỗ", "Wood"), L.T("Trong suốt", "Clear"), L.T("Nhôm", "Aluminum") },
                        delegate(int i) { cat.SetCustomInt("k_texture", i); }, delegate { return isCustom() ? cfg.KTexture : -1; }),
                    ChipHolder(UI.Card, new[] { L.T("Cổ điển", "Classic"), L.T("Công thái học", "Ergonomic"), L.T("Esports", "Esports") },
                        delegate(int i) { cat.SetCustomInt("k_mouseshape", i); }, delegate { return isCustom() ? cfg.KMouseShape : -1; }) });
            AddSpacer(p, y);
            return p;
        }

        // ---------- Trang: Gõ phím ----------
        Panel BuildTyping()
        {
            int y;
            var p = NewPage(L.T("Gõ phím", "Typing"),
                L.T("Cách tên phím hiện lên khi bạn gõ, và ngôn ngữ giao diện.", "How key names appear while you type, and the interface language."), out y);

            Row(p, ref y, L.T("Hiện tên phím khi gõ", "Show key names while typing"),
                L.T("Tên phím vừa bấm bay lên phía trên bàn phím của nhân vật.", "The key you just pressed floats up above the keyboard."),
                MakeToggle(delegate { return cat.Cfg.Labels; }, delegate(bool on) { cat.SetLabels(on); }));

            // thời gian hiện tên phím: ô nhập số giây + các mức có sẵn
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
                decimal v = Math.Max(num.Minimum, Math.Min(num.Maximum, (decimal)Math.Round(cat.Cfg.LabelSec, 1)));
                if (num.Value != v) { syncing = true; num.Value = v; syncing = false; }
            });

            float[] presets = { 0.5f, 0.8f, 1f, 1.5f, 2f, 3f, 5f };
            var labels = new string[presets.Length];
            for (int i = 0; i < presets.Length; i++) labels[i] = presets[i].ToString("0.#", L.Culture) + " s";
            var presetPanel = ChipHolder(UI.Card, labels, delegate(int i) { cat.SetLabelSeconds(presets[i]); },
                delegate
                {
                    for (int k = 0; k < presets.Length; k++) if (Math.Abs(cat.Cfg.LabelSec - presets[k]) < 0.01f) return k;
                    return -1;
                });
            Row(p, ref y, L.T("Thời gian hiện tên phím", "Key name display time"),
                L.T("Mỗi tên phím ở lại bao lâu trước khi mờ đi (0,3 – 10 giây).", "How long each key name stays before it fades (0.3 – 10 seconds)."),
                holder, presetPanel, presetPanel.Height + UI.D(16));

            var lang = ChipHolder(UI.Card, new[] { "Tiếng Việt", "English" },
                delegate(int i) { cat.SetLanguage(i == 0 ? "vi" : "en"); }, delegate { return L.En ? 1 : 0; });
            Row(p, ref y, L.T("Ngôn ngữ · Language", "Language · Ngôn ngữ"),
                L.T("Ngôn ngữ của menu, thông báo và cửa sổ này.", "Language of the menu, notifications and this window."), lang);
            AddSpacer(p, y);
            return p;
        }

        // ---------- Trang: Hệ thống ----------
        Panel BuildSystem()
        {
            int y;
            var p = NewPage(L.T("Hệ thống", "System"),
                L.T("Giao diện, kích thước, độ đậm, và cách nhân vật chạy cùng Windows.", "Theme, size, opacity, and how the character runs alongside Windows."), out y);

            string[] themes = { "dark", "light", "auto" };
            Row(p, ref y, L.T("Giao diện", "Theme"),
                L.T("Áp dụng cho cửa sổ này và menu chuột phải. \"Theo Windows\" tự đổi khi bạn đổi chế độ màu của Windows.",
                    "Applies to this window and the right-click menu. \"Follow Windows\" switches when you change Windows' color mode."),
                ChipHolder(UI.Card, new[] { L.T("Tối", "Dark"), L.T("Sáng", "Light"), L.T("Theo Windows", "Follow Windows") },
                    delegate(int i) { cat.SetUiTheme(themes[i]); }, delegate { return Array.IndexOf(themes, cat.UiTheme); }));
            SizeRow(p, ref y);

            Row(p, ref y, L.T("Hiện nhân vật trên màn hình", "Show the character on screen"),
                L.T("Tắt để giấu đi; app vẫn đếm phím. Bật lại ở đây hoặc ở biểu tượng dưới khay.", "Turn off to hide it; keys are still counted. Turn it back on here or from the tray icon."),
                MakeToggle(delegate { return cat.Visible; }, delegate(bool on) { cat.SetCatVisible(on); }));
            Row(p, ref y, L.T("Luôn nằm trên cùng", "Always on top"),
                L.T("Nhân vật nằm trên mọi cửa sổ khác.", "Keep the character above all other windows."),
                MakeToggle(delegate { return cat.Cfg.TopMost; }, delegate(bool on) { cat.SetTopMost(on); }));
            float[] ops = { 1f, 0.85f, 0.7f, 0.5f, 0.3f };
            Row(p, ref y, L.T("Độ đậm", "Opacity"),
                L.T("Làm nhân vật mờ đi để không che màn hình.", "Fade the character so it doesn't cover your screen."),
                ChipHolder(UI.Card, new[] { "100%", "85%", "70%", "50%", "30%" }, delegate(int i) { cat.SetOpacity(ops[i]); },
                    delegate { for (int k = 0; k < ops.Length; k++) if (Math.Abs(cat.Cfg.Opacity - ops[k]) < 0.01f) return k; return -1; }));
            Row(p, ref y, L.T("Khoá nhân vật (chuột bấm xuyên qua)", "Lock character (clicks pass through)"),
                L.T("Không kéo hay bấm được vào nhân vật nữa; chuột bấm xuống cửa sổ bên dưới. Mở khoá ở đây hoặc chuột phải biểu tượng dưới khay.",
                    "You can't drag or click the character; clicks go to the window below. Unlock here or by right-clicking the tray icon."),
                MakeToggle(delegate { return cat.Cfg.ClickThrough; }, delegate(bool on) { cat.SetClickThrough(on); }));
            Row(p, ref y, L.T("Âm thanh", "Sound"),
                L.T("Tiếng rừ rừ khi bạn vuốt mèo.", "A purr when you pet the cat."),
                MakeToggle(delegate { return cat.Cfg.Sound; }, delegate(bool on) { cat.SetSound(on); }));
            var vol = new Slider { Font = fBody };
            vol.Changed += delegate { cat.SetVolume(vol.Value, false); };
            vol.Committed += delegate { cat.SetVolume(vol.Value, true); };
            syncers.Add(delegate { vol.Value = cat.Cfg.Volume; vol.Enabled = cat.Cfg.Sound; });
            Row(p, ref y, L.T("Âm lượng", "Volume"),
                L.T("Kéo từ 0 đến 100. Thả tay ra sẽ nghe thử.", "Drag from 0 to 100. Release to hear a sample."), vol);
            var screens = cat.ScreenNames();
            if (screens.Length > 1)
                Row(p, ref y, L.T("Màn hình", "Display"),
                    L.T("Nhân vật ghim vào màn hình này và tự về đúng chỗ khi bạn cắm / rút màn hình.",
                        "The character stays pinned to this display and returns there when displays are plugged in or out."),
                    ChipHolder(UI.Card, screens, delegate(int i) { cat.MoveToScreen(i); }, delegate { return cat.ScreenIndex(); }));
            Row(p, ref y, L.T("Khởi động cùng Windows", "Start with Windows"),
                L.T("Tự mở app khi bạn đăng nhập Windows.", "Open the app automatically when you sign in."),
                MakeToggle(delegate { return cat.StartupOn; }, delegate(bool on) { cat.SetStartup(on); }));
            string state = cat.Elevated ? L.T("Hiện đang chạy với quyền Admin.", "Currently running as Admin.")
                                        : L.T("Hiện đang chạy quyền thường.", "Currently running without Admin rights.");
            Row(p, ref y, L.T("Chạy với quyền Admin", "Run as Admin"),
                L.T("Cần khi chơi game chạy quyền Admin, nếu không app không nghe được phím trong game. ", "Needed for games that run as Admin, otherwise the app can't hear keys in them. ") + state,
                MakeToggle(delegate { return cat.AdminOn; }, delegate(bool on) { cat.SetAdmin(on); }));

            // quyền riêng tư + thư mục dữ liệu
            var openDir = new Chip(L.T("Mở thư mục dữ liệu", "Open data folder"), fBody);
            openDir.Click += delegate
            {
                try { System.IO.Directory.CreateDirectory(Settings.Dir); Process.Start("explorer.exe", "\"" + Settings.Dir + "\""); } catch { }
            };
            Row(p, ref y, L.T("Quyền riêng tư", "Privacy"),
                L.T("App không ghi lại, không lưu và không gửi đi phím nào bạn gõ. App chỉ lưu tổng số lần bấm mỗi ngày, trên máy bạn.",
                    "The app never records, stores or sends the keys you type. It only keeps a daily total of key presses, on your PC."),
                openDir);
            AddSpacer(p, y);
            return p;
        }

        // ---------- Trang: Thống kê ----------
        Panel BuildStats()
        {
            int y;
            var p = NewPage(L.T("Thống kê", "Statistics"),
                L.T("Số phím bạn gõ mỗi ngày. Chỉ lưu con số, không lưu nội dung gõ.", "How many keys you type each day. Only the count is kept, never what you type."), out y);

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

            Section(p, ref y, L.T("Chi tiết từng ngày", "Day by day"));
            list = new ListView
            {
                Bounds = new Rectangle(X0, y, PageW, Math.Max(UI.D(120), ClientSize.Height - y - UI.D(28))),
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
