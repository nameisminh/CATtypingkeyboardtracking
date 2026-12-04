// Công cụ "Ảnh trên bàn phím": chọn một ảnh phủ lên toàn bộ mặt phím, kéo để dời, lăn chuột để phóng to,
// chỉnh độ đậm, có thể phủ cả thân bàn phím. Có nút lưu "khung mẫu" PNG đúng tỉ lệ bàn phím để vẽ ảnh trong app vẽ khác.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MeoGoPhim
{
    class KbArtForm : Form
    {
        static KbArtForm open;
        public static void Open(CatForm cat, IWin32Window owner)
        {
            if (open != null && !open.IsDisposed) { open.Activate(); return; }
            open = new KbArtForm(cat);
            open.Show(owner);
        }

        readonly CatForm cat;
        readonly Stage stage;
        readonly Panel side;
        readonly TrackBar zoomBar, alphaBar;
        readonly Label zoomLbl, alphaLbl, fileLbl;
        readonly CheckBox bodyBox;
        Bitmap img;               // ảnh đang xem thử
        string file, newPath;     // file đã có trong thư mục dữ liệu / file vừa chọn (chưa chép)
        public int Zoom = 100, X, Y, Alpha = 100;
        public bool Body;
        bool loading;

        KbArtForm(CatForm cat)
        {
            this.cat = cat;
            var c = cat.Cfg;
            file = c.KArt; Zoom = c.KArtZoom; X = c.KArtX; Y = c.KArtY; Alpha = c.KArtAlpha; Body = c.KArtBody;
            if (file != "") img = CatForm.LoadArt(System.IO.Path.Combine(CatForm.KbArtDir, file));

            Text = L.T("Ảnh trên bàn phím · Mèo Gõ Phím", "Keyboard image · Mèo Gõ Phím");
            Font = UI.Body(9.75f);
            BackColor = UI.Bg; ForeColor = UI.Text;
            MinimizeBox = false; ShowInTaskbar = false; StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(UI.D(900), UI.D(540));
            MinimumSize = new Size(UI.D(720), UI.D(480));
            KeyPreview = true;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            side = new Panel { Dock = DockStyle.Right, Width = UI.D(320), BackColor = UI.Side, AutoScroll = true };
            stage = new Stage(this) { Dock = DockStyle.Fill };
            var hint = new Label { Dock = DockStyle.Bottom, Height = UI.D(34), ForeColor = UI.Sub, BackColor = UI.Bg, TextAlign = ContentAlignment.MiddleCenter,
                Text = L.T("Kéo ảnh để dời · lăn chuột để phóng to / thu nhỏ", "Drag to move the image · scroll to zoom") };
            Controls.Add(stage); Controls.Add(hint); Controls.Add(side);

            int x = UI.D(16), y = UI.D(14), w = UI.D(320 - 32 - 18);
            var bold = UI.Semi(10.5f);
            Add(new Label { Text = L.T("Ảnh", "Image"), Font = bold, AutoSize = true }, x, ref y, UI.D(26));
            var pick = new Chip(L.T("Chọn ảnh…", "Choose image…"), UI.Semi(9.75f));
            var none = new Chip(L.T("Bỏ ảnh", "Remove"), Font);
            pick.Location = new Point(x, y); none.Location = new Point(pick.Right + UI.D(6), y);
            pick.Click += delegate { PickImage(); };
            none.Click += delegate { if (img != null) img.Dispose(); img = null; file = ""; newPath = null; UpdateFile(); stage.Invalidate(); };
            side.Controls.Add(pick); side.Controls.Add(none);
            y += UI.D(38);
            fileLbl = new Label { Location = new Point(x, y), Size = new Size(w, UI.D(20)), ForeColor = UI.Sub, AutoEllipsis = true };
            side.Controls.Add(fileLbl);
            y += UI.D(30);

            Add(new Label { Text = L.T("Phóng to", "Zoom"), AutoSize = true }, x, ref y, 0);
            zoomLbl = new Label { Location = new Point(x + w - UI.D(60), y), Size = new Size(UI.D(60), UI.D(20)), TextAlign = ContentAlignment.TopRight, ForeColor = UI.Sub };
            side.Controls.Add(zoomLbl); y += UI.D(20);
            zoomBar = new TrackBar { Minimum = 50, Maximum = 400, TickStyle = TickStyle.None, SmallChange = 5, LargeChange = 25, Location = new Point(x - UI.D(6), y), Width = w + UI.D(12), BackColor = UI.Side };
            zoomBar.ValueChanged += delegate { if (loading) return; Zoom = zoomBar.Value; Refresh2(); };
            side.Controls.Add(zoomBar); y += UI.D(40);

            Add(new Label { Text = L.T("Độ đậm", "Opacity"), AutoSize = true }, x, ref y, 0);
            alphaLbl = new Label { Location = new Point(x + w - UI.D(60), y), Size = new Size(UI.D(60), UI.D(20)), TextAlign = ContentAlignment.TopRight, ForeColor = UI.Sub };
            side.Controls.Add(alphaLbl); y += UI.D(20);
            alphaBar = new TrackBar { Minimum = 10, Maximum = 100, TickStyle = TickStyle.None, SmallChange = 5, LargeChange = 10, Location = new Point(x - UI.D(6), y), Width = w + UI.D(12), BackColor = UI.Side };
            alphaBar.ValueChanged += delegate { if (loading) return; Alpha = alphaBar.Value; Refresh2(); };
            side.Controls.Add(alphaBar); y += UI.D(44);

            bodyBox = new CheckBox { Text = L.T("Phủ cả thân bàn phím", "Cover the keyboard body too"), AutoSize = true, ForeColor = UI.Text };
            bodyBox.CheckedChanged += delegate { if (loading) return; Body = bodyBox.Checked; stage.Invalidate(); };
            Add(bodyBox, x, ref y, UI.D(34));
            var center = new Chip(L.T("Căn giữa, vừa khung", "Center & fit"), Font) { Location = new Point(x, y) };
            center.Click += delegate { X = 0; Y = 0; Zoom = 100; Refresh2(); };
            side.Controls.Add(center);
            y += UI.D(48);

            Add(new Label { Text = L.T("Tự vẽ ảnh", "Draw your own"), Font = bold, AutoSize = true }, x, ref y, UI.D(26));
            var note = new Label { Text = L.T("Lưu khung mẫu PNG có đúng vị trí các phím, mở trong app vẽ (Paint, Photoshop, Canva…), tô lên rồi chọn lại ảnh đó ở trên. Để \"Phóng to 100 %\" và căn giữa là ảnh khớp đúng từng phím.",
                "Save a PNG template with every key in place, open it in a drawing app (Paint, Photoshop, Canva…), draw over it, then choose that image above. At 100 % zoom, centered, it lines up with every key."),
                ForeColor = UI.Sub, Font = UI.Body(8.75f), MaximumSize = new Size(w, 0), AutoSize = true };
            Add(note, x, ref y, 0); y += note.PreferredHeight + UI.D(8);
            var tpl = new Chip(L.T("Lưu khung mẫu…", "Save template…"), Font) { Location = new Point(x, y) };
            tpl.Click += delegate { SaveTemplate(); };
            side.Controls.Add(tpl);
            y += UI.D(52);

            var ok = new Chip(L.T("Áp dụng", "Apply"), UI.Semi(9.75f)) { Location = new Point(x, y) };
            var cancel = new Chip(L.T("Huỷ", "Cancel"), Font);
            cancel.Location = new Point(ok.Right + UI.D(6), y);
            ok.Click += delegate { if (Apply()) Close(); };
            cancel.Click += delegate { Close(); };
            side.Controls.Add(ok); side.Controls.Add(cancel);
            y += UI.D(44);
            side.Controls.Add(new Label { Location = new Point(x, y), Size = new Size(1, UI.D(6)) });

            Refresh2(); UpdateFile();
        }

        void Add(Control c, int x, ref int y, int dy) { c.Location = new Point(x, y); side.Controls.Add(c); y += dy; }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (Gfx.Lum(UI.Bg) < 0.4f) try { int on = 1; Native.DwmSetWindowAttribute(Handle, 20, ref on, 4); } catch { }
        }
        protected override void OnFormClosed(FormClosedEventArgs e) { if (img != null) img.Dispose(); img = null; open = null; base.OnFormClosed(e); }
        protected override bool ProcessCmdKey(ref Message msg, Keys k) { if (k == Keys.Escape) { Close(); return true; } return base.ProcessCmdKey(ref msg, k); }

        void Refresh2()
        {
            loading = true;
            zoomBar.Value = Math.Max(50, Math.Min(400, Zoom)); alphaBar.Value = Math.Max(10, Math.Min(100, Alpha)); bodyBox.Checked = Body;
            loading = false;
            zoomLbl.Text = Zoom + " %"; alphaLbl.Text = Alpha + " %";
            stage.Invalidate();
        }
        void UpdateFile()
        {
            string n = newPath != null ? System.IO.Path.GetFileName(newPath) : file;
            fileLbl.Text = img == null ? L.T("Chưa có ảnh", "No image") : n;
        }

        public bool LoadImage(string path)
        {
            var b = CatForm.LoadArt(path);
            if (b == null) return false;
            if (img != null) img.Dispose();
            img = b; newPath = path; X = 0; Y = 0; Zoom = 100;
            Refresh2(); UpdateFile();
            return true;
        }
        void PickImage()
        {
            using (var dlg = new OpenFileDialog { Filter = L.T("Ảnh", "Images") + " (*.png;*.jpg;*.jpeg;*.bmp;*.gif)|*.png;*.jpg;*.jpeg;*.bmp;*.gif", Title = L.T("Chọn ảnh cho bàn phím", "Choose an image for the keyboard") })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                if (!LoadImage(dlg.FileName))
                    MessageBox.Show(this, L.T("Không mở được ảnh này.", "Couldn't open this image."), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        public bool Apply()
        {
            string name = file;
            if (img == null) name = "";
            else if (newPath != null)
            {
                name = CatForm.ImportArt(newPath);
                if (name == null) { MessageBox.Show(this, L.T("Không chép được ảnh vào thư mục dữ liệu.", "Couldn't copy the image into the data folder."), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); return false; }
                file = name; newPath = null;
            }
            cat.SetKbArt(name, Zoom, X, Y, Alpha, Body);
            return true;
        }

        // Khung mẫu: nền trong suốt, viền từng phím, đúng tỉ lệ bàn phím (8 điểm ảnh cho mỗi đơn vị)
        public static Bitmap Template(KeyLayout lay, int scale)
        {
            Desk.Use(lay);
            var bmp = new Bitmap((int)Math.Ceiling(Desk.KW * scale), (int)Math.Ceiling(Desk.KH * scale));
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.ScaleTransform(scale, scale);
                g.TranslateTransform(-Desk.KX, -Desk.KY);
                using (var body = Gfx.RR(Desk.KX + 0.5f, Desk.KY + 0.5f, Desk.KW - 1, Desk.KH - 1, 8))
                using (var p = new Pen(Color.FromArgb(160, 120, 120, 130), 0.4f)) g.DrawPath(p, body);
                using (var fill = new SolidBrush(Color.FromArgb(40, 255, 255, 255)))
                using (var p = new Pen(Color.FromArgb(200, 90, 90, 100), 0.3f))
                    foreach (var k in lay.Keys) { g.FillPath(fill, k.Top); g.DrawPath(p, k.Top); }
            }
            return bmp;
        }
        void SaveTemplate()
        {
            using (var dlg = new SaveFileDialog { Filter = "PNG (*.png)|*.png", FileName = L.T("khung-ban-phim", "keyboard-template") + "-" + cat.LayoutId + ".png" })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try { using (var b = Template(cat.KbLayout, 8)) b.Save(dlg.FileName, System.Drawing.Imaging.ImageFormat.Png); }
                catch (Exception ex) { MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            }
        }

        // ---------- hình xem thử ----------
        RectangleF SceneBox() { return new RectangleF(Desk.KX - 8, Desk.KY - 8, Desk.KW + 16, Desk.KH + 16); }
        Matrix SceneToScreen(Rectangle dst)
        {
            var src = SceneBox();
            float s = Math.Min(dst.Width / src.Width, dst.Height / src.Height);
            var m = new Matrix();
            m.Translate(dst.X + (dst.Width - src.Width * s) / 2, dst.Y + (dst.Height - src.Height * s) / 2);
            m.Scale(s, s); m.Translate(-src.X, -src.Y);
            return m;
        }
        public KbStyle PreviewKb()
        {
            var k = cat.CurrentKb.Clone();
            k.Art = img; k.ArtZoom = Zoom / 100f; k.ArtX = X / 1000f; k.ArtY = Y / 1000f; k.ArtAlpha = Alpha; k.ArtBody = Body;
            return k;
        }
        public void DrawStage(Graphics g, Rectangle dst)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            var lay = cat.KbLayout; Desk.Use(lay);
            var st = g.Save();
            using (var m = SceneToScreen(dst)) g.MultiplyTransform(m);
            g.SetClip(new RectangleF(Desk.KX - 7, Desk.KY - 7, Desk.KW + 14, Desk.KH + 14), CombineMode.Intersect);   // chỉ bàn phím, không có chuột
            bool cache = Desk.CacheKeyboard; Desk.CacheKeyboard = false;   // vẽ thẳng, không đụng ảnh lưu sẵn của mèo
            try { Desk.Paint(g, PreviewKb(), lay, (float)(Environment.TickCount % 1000000) / 1000f, 0, 0); }
            finally { Desk.CacheKeyboard = cache; }
            g.Restore(st);
        }
        float ViewScale(Rectangle dst) { var s = SceneBox(); return Math.Min(dst.Width / s.Width, dst.Height / s.Height); }
        public void Pan(Rectangle dst, int dx, int dy)
        {
            float s = ViewScale(dst);
            X = Math.Max(-1000, Math.Min(1000, X + (int)Math.Round(dx / s / Desk.KW * 1000)));
            Y = Math.Max(-1000, Math.Min(1000, Y + (int)Math.Round(dy / s / Desk.KH * 1000)));
            stage.Invalidate();
        }
        public void ZoomBy(int delta) { Zoom = Math.Max(50, Math.Min(400, Zoom + delta)); Refresh2(); }

        class Stage : Control
        {
            readonly KbArtForm f; Point last; bool drag;
            public Stage(KbArtForm f)
            {
                this.f = f; Cursor = Cursors.SizeAll; BackColor = UI.Bg;
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            }
            Rectangle Box { get { return new Rectangle(UI.D(12), UI.D(12), Width - UI.D(24), Height - UI.D(12)); } }
            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var b = new SolidBrush(UI.Card)) using (var path = Gfx.RR(Box.X, Box.Y, Box.Width, Box.Height, UI.D(12))) g.FillPath(b, path);
                var inner = Rectangle.Inflate(Box, -UI.D(20), -UI.D(20));
                f.DrawStage(g, inner);
            }
            Rectangle Inner { get { return Rectangle.Inflate(Box, -UI.D(20), -UI.D(20)); } }
            protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { drag = true; last = e.Location; Capture = true; } }
            protected override void OnMouseMove(MouseEventArgs e)
            {
                if (!drag) return;
                f.Pan(Inner, e.X - last.X, e.Y - last.Y); last = e.Location;
            }
            protected override void OnMouseUp(MouseEventArgs e) { drag = false; Capture = false; }
            protected override void OnMouseEnter(EventArgs e) { Focus(); base.OnMouseEnter(e); }
            protected override void OnMouseWheel(MouseEventArgs e) { f.ZoomBy(e.Delta > 0 ? 10 : -10); }
        }
    }
}
