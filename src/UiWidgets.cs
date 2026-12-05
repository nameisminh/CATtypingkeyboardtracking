// Khung xem trước 3D, thẻ, thanh điều hướng bên trái, biểu đồ số phím.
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
    // Khung xem trước sống, có góc nhìn 3D: kéo chuột để xoay bàn phím + mèo như đang đặt trên bàn,
    // lăn chuột để phóng to / thu nhỏ, chuột phải kéo để dời, nháy đúp để về mặc định.
    class LivePreview : UiControl
    {
        readonly Action<Graphics, Rectangle> draw;
        readonly FrameTimer tick = new FrameTimer();
        // giữ nguyên khi cửa sổ Cài đặt dựng lại (đổi ngôn ngữ, giao diện)
        static float zoom = 1f, panX, panY;
        static float yaw = -0.32f, pitch = 0.5f;   // góc nhìn 3D (radian)
        static bool flip, threeD = true, spin = true;
        // Bật / tắt 3D và tự xoay được lưu vào thiết lập (đọc một lần khi mở Cài đặt lần đầu)
        static bool viewLoaded;
        static Action<bool, bool> saveView;
        public static void LoadView(bool d3, bool sp, Action<bool, bool> save)
        {
            saveView = save;
            if (viewLoaded) return;
            viewLoaded = true; threeD = d3; spin = sp && d3;
        }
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
            textFont = AppFonts.Std(7.5f, FontStyle.Bold);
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
                case 5: zoom = 1; panX = panY = 0; flip = false; yaw = -0.32f; pitch = 0.5f; break; // giữ nguyên bật / tắt 3D, tự xoay (người dùng đã chọn, có lưu)
            }
            if ((i == 2 || i == 3) && saveView != null) saveView(threeD, spin);
            Invalidate();
        }

        // Giành focus để lăn chuột phóng to được. Nhưng khung đang khuất một phần trong trang cuộn thì không:
        // focus vào sẽ làm trang tự cuộn để hiện đủ khung (trang giật khi bạn đang lăn, để lại vệt vẽ cũ).
        protected override void OnMouseEnter(EventArgs e)
        {
            var sp = Parent as ScrollableControl;
            if (sp == null || !sp.AutoScroll || sp.ClientRectangle.Contains(Bounds)) Focus();
            base.OnMouseEnter(e);
        }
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
                    Color fg = i == hotBtn || on ? UI.OnAccent : UI.Text;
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

    // Ảnh xem thử to, nổi cạnh ô đang rê chuột trong Cài đặt (giống mèo, bàn phím, chuột, phụ kiện).
    // Không cướp focus, không có viền cửa sổ; vẽ lại liên tục để mèo cử động như thật.
    class PeekPopup : Form
    {
        readonly Action<Graphics, Rectangle> draw;
        readonly FrameTimer tick = new FrameTimer();
        readonly Font titleFont;
        string title = "";

        public PeekPopup(Action<Graphics, Rectangle> draw)
        {
            this.draw = draw;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            DoubleBuffered = true;
            Size = new Size(UI.D(300), UI.D(268));
            titleFont = UI.Semi(10.5f);
            tick.Tick += delegate { if (Visible) Invalidate(); };
        }
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= 0x08000000 | 0x80 | 0x8; // WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW | WS_EX_TOPMOST
                cp.ClassStyle |= 0x20000;              // CS_DROPSHADOW
                return cp;
            }
        }
        protected override void Dispose(bool disposing) { if (disposing) { tick.Dispose(); titleFont.Dispose(); } base.Dispose(disposing); }

        // Hiện cạnh ô (toạ độ màn hình): bên phải nếu đủ chỗ, không thì bên trái
        public void ShowNear(Rectangle tile, string text)
        {
            title = text ?? "";
            var wa = Screen.FromRectangle(tile).WorkingArea;
            int gap = UI.D(10);
            int x = tile.Right + gap + Width <= wa.Right ? tile.Right + gap : tile.Left - gap - Width;
            int y = Math.Max(wa.Top, Math.Min(tile.Top + tile.Height / 2 - Height / 2, wa.Bottom - Height));
            x = Math.Max(wa.Left, Math.Min(x, wa.Right - Width));
            Location = new Point(x, y);
            if (!Visible) Show();
            tick.Start();
            Invalidate();
        }
        public void HidePeek() { tick.Stop(); if (Visible) Hide(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; UI.Prep(g);
            var r = new Rectangle(0, 0, Width - 1, Height - 1);
            Color top = UI.Light ? Gfx.C("DCE6FB") : Gfx.C("1B2B57"), bottom = UI.Light ? Gfx.C("EEE8FB") : Gfx.C("171230");
            using (var b = new LinearGradientBrush(r, top, bottom, 90f)) g.FillRectangle(b, r);
            using (var pen = new Pen(UI.Border)) g.DrawRectangle(pen, r);
            int th = UI.D(34);
            using (var b = new SolidBrush(Color.FromArgb(UI.Light ? 200 : 170, UI.Card))) g.FillRectangle(b, 1, 1, Width - 2, th);
            TextRenderer.DrawText(g, title, titleFont, new Rectangle(UI.D(12), 1, Width - UI.D(24), th), UI.Text,
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            var dst = new Rectangle(UI.D(8), th + UI.D(4), Width - UI.D(16), Height - th - UI.D(12));
            var st = g.Save();
            g.SetClip(dst);
            // phóng to vào chỗ mèo + bàn phím (nửa dưới cảnh), bỏ bớt khoảng trời trống phía trên
            float z = 1.38f;
            var big = new Rectangle((int)(dst.X + dst.Width * 0.5f - dst.Width * z * 0.46f), (int)(dst.Y + dst.Height * 0.55f - dst.Height * z * 0.7f),
                (int)(dst.Width * z), (int)(dst.Height * z));
            draw(g, big);
            g.Restore(st);
        }
    }
}
