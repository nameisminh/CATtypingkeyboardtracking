// Cửa sổ Tô màu: hình lớn của mèo + bàn phím + chuột; bấm thẳng vào một chỗ để tô màu đang chọn.
// Chuột phải vào một chỗ = lấy màu chỗ đó. Có hoàn tác / làm lại, xoá hết, lưu và mở file skin (.meoskin).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace MeoGoPhim
{
    class PaintForm : Form
    {
        static PaintForm open;
        public static void Open(CatForm cat, IWin32Window owner)
        {
            if (open != null && !open.IsDisposed) { open.Activate(); return; }
            open = new PaintForm(cat);
            open.Show(owner);
        }

        class Snap { public Dictionary<string, Color> Map; public int Eye, Shape, Ears; }

        readonly CatForm cat;
        readonly Stage stage;
        readonly Panel side;
        readonly Label hoverLbl, curLbl;
        readonly Swatch cur;
        readonly List<PartRow> rows = new List<PartRow>();
        readonly Stack<Snap> undo = new Stack<Snap>(), redo = new Stack<Snap>();
        readonly Chip undoBtn, redoBtn;
        readonly FrameTimer timer = new FrameTimer();
        Color brush = Gfx.C("FF8FB1");
        static readonly string[] Palette = {
            "FFFFFF", "F4E9B8", "FFD1DC", "FF8FB1", "F0476A", "E5484D", "FF9F43", "FFC83D", "FFE89A", "B8E986", "6DBE6A", "2FA36B",
            "5BB3A9", "8FD0FF", "4A90E2", "3F5BD6", "6C8EF5", "9C82E0", "6A4BAE", "C98B53", "8A5530", "8E949E", "3B3539", "1E1A1E" };

        PaintForm(CatForm cat)
        {
            this.cat = cat;
            Text = L.T("Tô màu skin · Mèo Gõ Phím", "Paint the skin · Mèo Gõ Phím");
            Font = UI.Body(9.75f);
            BackColor = UI.Bg; ForeColor = UI.Text;
            FormBorderStyle = FormBorderStyle.Sizable; MinimizeBox = false; ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(UI.D(940), UI.D(620));
            MinimumSize = new Size(UI.D(760), UI.D(520));
            KeyPreview = true;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            side = new Panel { Dock = DockStyle.Right, Width = UI.D(330), BackColor = UI.Side, AutoScroll = true, Padding = new Padding(UI.D(14)) };
            stage = new Stage(this) { Dock = DockStyle.Fill };
            hoverLbl = new Label { Dock = DockStyle.Bottom, Height = UI.D(34), ForeColor = UI.Sub, BackColor = UI.Bg, TextAlign = ContentAlignment.MiddleCenter, Font = UI.Body(9.5f),
                Text = L.T("Bấm vào một chỗ trên hình để tô · chuột phải để lấy màu chỗ đó", "Click a part to paint it · right-click to pick up its color") };
            Controls.Add(stage); Controls.Add(hoverLbl); Controls.Add(side);
            // Bật / tắt mèo trên hình: mèo nằm đè lên bàn phím thì tắt đi để tô các phím bên dưới
            catChip = new Chip(L.T("Hiện mèo", "Show cat"), Font) { Location = new Point(UI.D(24), UI.D(22)), Selected = true };
            catChip.Click += delegate { SetShowCat(!showCat); };
            stage.Controls.Add(catChip);

            int y = UI.D(4), x = UI.D(14), w = UI.D(330 - 28 - 18);
            var bold = UI.Semi(10.5f);
            AddLabel(L.T("Màu đang tô", "Paint color"), bold, x, ref y);
            cur = new Swatch { Location = new Point(x, y), Size = new Size(UI.D(44), UI.D(44)), Color = brush, Cursor = Cursors.Hand };
            cur.Click += delegate { PickCustom(); };
            curLbl = new Label { Location = new Point(x + UI.D(54), y + UI.D(4)), AutoSize = true, ForeColor = UI.Text };
            var more = new Chip(L.T("Màu khác…", "More colors…"), Font) { Location = new Point(x + UI.D(150), y + UI.D(6)) };
            more.Click += delegate { PickCustom(); };
            side.Controls.Add(cur); side.Controls.Add(curLbl); side.Controls.Add(more);
            y += UI.D(54);
            int sw = UI.D(30), gap = UI.D(5);
            for (int i = 0; i < Palette.Length; i++)
            {
                var c = Gfx.C(Palette[i]);
                var s = new Swatch { Color = c, Size = new Size(sw, sw), Location = new Point(x + (i % 8) * (sw + gap), y + (i / 8) * (sw + gap)), Cursor = Cursors.Hand };
                s.Click += delegate { SetBrush(c); };
                side.Controls.Add(s);
            }
            y += 3 * (sw + gap) + UI.D(12);

            AddLabel(L.T("Các chỗ tô được", "Paintable parts"), bold, x, ref y);
            AddNote(L.T("Bấm một dòng để tô màu đang chọn, × để trả về màu gốc.", "Click a row to apply the paint color, × to go back to the original."), x, w, ref y);
            var groups = new[] { new { T = L.T("Mèo", "Cat"), P = SkinPaint.CatParts }, new { T = L.T("Đồ đeo", "Accessories"), P = SkinPaint.AccParts },
                new { T = L.T("Bàn phím & chuột", "Keyboard & mouse"), P = SkinPaint.KbParts } };
            foreach (var gr in groups)
            {
                var sub = new Label { Text = gr.T.ToUpperInvariant(), Location = new Point(x, y), AutoSize = true, ForeColor = UI.Sub, Font = UI.Semi(8.25f) };
                side.Controls.Add(sub); y += UI.D(20);
                foreach (var part in gr.P)
                {
                    var r = new PartRow(this, part) { Location = new Point(x, y), Size = new Size(w, UI.D(30)) };
                    side.Controls.Add(r); rows.Add(r); y += UI.D(32);
                }
                if (gr.P == SkinPaint.KbParts)
                {
                    AddNote(L.T("Bấm một phím trên hình để tô riêng phím đó, bấm rồi kéo qua các phím khác để tô liền. Ctrl + bấm: cả hàng phím. Giữ Shift khi bấm: cả nhóm mặt phím.",
                        "Click a key in the picture to paint just that key, or click and drag across keys. Ctrl + click: the whole row. Hold Shift: the whole keycap group."), x, w, ref y);
                    var sub2 = new Label { Text = L.T("Tô cả nhóm phím bằng màu đang chọn:", "Paint a set of keys with the paint color:"), Location = new Point(x, y), AutoSize = true, ForeColor = UI.Sub };
                    side.Controls.Add(sub2); y += UI.D(22);
                    int cx = x;
                    for (int ci = 0; ci < ClusterNames.Length; ci++)
                    {
                        int cl = ci;
                        var cc = new Chip(L.T(ClusterNames[ci], ClusterNamesEn[ci]), Font);
                        if (cx > x && cx + cc.Width > x + w) { cx = x; y += UI.D(36); }
                        cc.Location = new Point(cx, y);
                        cc.Click += delegate { PaintCluster(cl); };
                        side.Controls.Add(cc); clusterChips.Add(cc);
                        cx += cc.Width + UI.D(6);
                    }
                    y += UI.D(38);
                    var grad = new Chip(L.T("Chuyển màu ngang bàn phím…", "Gradient across the keyboard…"), Font) { Location = new Point(x, y) };
                    grad.Click += delegate { PickGradient(); };
                    side.Controls.Add(grad);
                    y += UI.D(36);
                    AddNote(L.T("Từ màu đang chọn (trái) sang màu bạn chọn tiếp (phải).", "From the paint color (left) to the color you pick next (right)."), x, w, ref y);
                    var clearKeys = new Chip(L.T("Bỏ màu từng phím", "Clear single-key colors"), Font) { Location = new Point(x, y) };
                    clearKeys.Click += delegate { ClearKeyPaint(); };
                    side.Controls.Add(clearKeys);
                    y += UI.D(38);
                }
                y += UI.D(6);
            }

            AddLabel(L.T("Chi tiết mèo", "Cat details"), bold, x, ref y);
            y = DetailRow(L.T("Kiểu mắt", "Eye type"), "eyestyle", CatColors.EyeStyleNames(), x, w, y);
            y = DetailRow(L.T("Dáng mèo", "Body shape"), "shape", CatColors.ShapeNames(), x, w, y);
            y = DetailRow(L.T("Kiểu tai", "Ears"), "ears", CatColors.EarNames(), x, w, y);
            y += UI.D(8);

            AddLabel(L.T("Lịch sử & file", "History & files"), bold, x, ref y);
            undoBtn = new Chip(L.T("↶ Hoàn tác", "↶ Undo"), Font) { Location = new Point(x, y) };
            redoBtn = new Chip(L.T("↷ Làm lại", "↷ Redo"), Font) { Location = new Point(undoBtn.Right + UI.D(6), y) };
            undoBtn.Click += delegate { Undo(); }; redoBtn.Click += delegate { Redo(); };
            side.Controls.Add(undoBtn); side.Controls.Add(redoBtn);
            y += UI.D(38);
            var clear = new Chip(L.T("Xoá hết màu đã tô", "Clear all paint"), Font) { Location = new Point(x, y) };
            clear.Click += delegate { Push(); cat.SetPaintAll(new Dictionary<string, Color>()); Changed(); };
            side.Controls.Add(clear);
            y += UI.D(38);
            var save = new Chip(L.T("Lưu skin…", "Save skin…"), Font) { Location = new Point(x, y) };
            var load = new Chip(L.T("Mở skin…", "Open skin…"), Font) { Location = new Point(save.Right + UI.D(6), y) };
            save.Click += delegate { SaveSkin(); }; load.Click += delegate { LoadSkin(); };
            side.Controls.Add(save); side.Controls.Add(load);
            y += UI.D(44);
            side.Controls.Add(new Label { Location = new Point(x, y), Size = new Size(1, UI.D(8)) });

            SetBrush(brush);
            UpdateButtons();
            timer.Tick += delegate { stage.Invalidate(); };
            timer.Start();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (Gfx.Lum(UI.Bg) < 0.4f) try { int on = 1; Native.DwmSetWindowAttribute(Handle, 20, ref on, 4); } catch { }
        }
        protected override void OnFormClosed(FormClosedEventArgs e) { timer.Stop(); timer.Dispose(); open = null; base.OnFormClosed(e); }
        protected override bool ProcessCmdKey(ref Message msg, Keys k)
        {
            if (k == (Keys.Control | Keys.Z)) { Undo(); return true; }
            if (k == (Keys.Control | Keys.Y) || k == (Keys.Control | Keys.Shift | Keys.Z)) { Redo(); return true; }
            if (k == Keys.Escape) { Close(); return true; }
            return base.ProcessCmdKey(ref msg, k);
        }

        void AddLabel(string t, Font f, int x, ref int y)
        {
            side.Controls.Add(new Label { Text = t, Font = f, Location = new Point(x, y), AutoSize = true, ForeColor = UI.Text });
            y += UI.D(26);
        }
        void AddNote(string t, int x, int w, ref int y)
        {
            var l = new Label { Text = t, Location = new Point(x, y), ForeColor = UI.Sub, Font = UI.Body(8.75f), MaximumSize = new Size(w, 0), AutoSize = true };
            side.Controls.Add(l);
            y += l.PreferredHeight + UI.D(6);
        }
        int DetailRow(string title, string what, string[] names, int x, int w, int y)
        {
            side.Controls.Add(new Label { Text = title, Location = new Point(x, y + UI.D(5)), AutoSize = true, ForeColor = UI.Sub });
            var box = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(x + UI.D(90), y), Width = w - UI.D(90), FlatStyle = FlatStyle.Flat,
                BackColor = UI.Field, ForeColor = UI.Text };
            box.Items.AddRange(names);
            box.SelectedIndex = Math.Max(0, Math.Min(names.Length - 1, cat.CatDetail(what)));
            box.Tag = what;
            box.SelectedIndexChanged += delegate
            {
                if (syncing || box.SelectedIndex == cat.CatDetail(what)) return;
                Push(); cat.SetCatDetail(what, box.SelectedIndex); Changed();
            };
            side.Controls.Add(box);
            return y + UI.D(34);
        }
        bool syncing;

        void SetBrush(Color c)
        {
            brush = Color.FromArgb(255, c);
            cur.Color = brush; cur.Invalidate();
            curLbl.Text = "#" + SkinPaint.Hex(brush);
        }
        void PickCustom()
        {
            using (var dlg = new ColorDialog { Color = brush, FullOpen = true, AnyColor = true })
                if (dlg.ShowDialog(this) == DialogResult.OK) SetBrush(dlg.Color);
        }

        // ---------- tô, hoàn tác ----------
        Snap Take() { return new Snap { Map = cat.PaintMap(), Eye = cat.CatDetail("eyestyle"), Shape = cat.CatDetail("shape"), Ears = cat.CatDetail("ears") }; }
        void Restore(Snap s)
        {
            cat.SetPaintAll(s.Map);
            if (cat.CatDetail("eyestyle") != s.Eye) cat.SetCatDetail("eyestyle", s.Eye);
            if (cat.CatDetail("shape") != s.Shape) cat.SetCatDetail("shape", s.Shape);
            if (cat.CatDetail("ears") != s.Ears) cat.SetCatDetail("ears", s.Ears);
        }
        void Push() { undo.Push(Take()); redo.Clear(); UpdateButtons(); }
        public void Undo() { if (undo.Count == 0) return; redo.Push(Take()); Restore(undo.Pop()); Changed(); }
        public void Redo() { if (redo.Count == 0) return; undo.Push(Take()); Restore(redo.Pop()); Changed(); }
        public int UndoCount { get { return undo.Count; } }

        public void PaintPart(string part, Color c)
        {
            if (part == null) return;
            if (!c.IsEmpty && cat.IsPainted(part) && cat.PartColor(part).ToArgb() == c.ToArgb()) return;
            if (c.IsEmpty && !cat.IsPainted(part)) return;
            Push();
            cat.SetPaint(part, c);
            Changed();
        }
        public void ApplyBrush(string part) { PaintPart(part, brush); }

        // Mèo trên hình: tắt thì không vẽ, không bấm trúng mèo, tô được cả phím mèo đang nằm lên
        bool showCat = true;
        Chip catChip;
        public bool ShowCat { get { return showCat; } }
        public void SetShowCat(bool on)
        {
            showCat = on;
            if (catChip != null) catChip.Selected = on;
            stage.Invalidate();
        }

        // Bỏ hết màu tô riêng từng phím (giữ các màu khác)
        public void ClearKeyPaint()
        {
            var m = cat.PaintMap();
            var drop = new List<string>();
            int vk;
            foreach (var k in m.Keys) if (SkinPaint.IsKey(k, out vk)) drop.Add(k);
            if (drop.Count == 0) return;
            Push();
            foreach (var k in drop) m.Remove(k);
            cat.SetPaintAll(m);
            Changed();
        }

        // ---------- tô nhiều phím một lúc ----------
        // Nhóm phím cho nút "Tô cả nhóm": 0 chữ cái, 1 số (cả bàn số), 2 phím F, 3 phím còn lại (Shift, Ctrl, Enter, mũi tên…)
        public static readonly string[] ClusterNames = { "Chữ cái", "Số", "Phím F", "Phím khác" };
        public static readonly string[] ClusterNamesEn = { "Letters", "Numbers", "F keys", "Other keys" };
        public static int Cluster(int vk)
        {
            if (vk >= 0x41 && vk <= 0x5A) return 0;
            if ((vk >= 0x30 && vk <= 0x39) || (vk >= 0x60 && vk <= 0x69)) return 1;
            if (vk >= 0x70 && vk <= 0x87) return 2;
            return 3;
        }
        List<KeyCap> Caps()
        {
            var l = new List<KeyCap>();
            var lay = cat.KbLayout;
            if (lay != null) foreach (var k in lay.Keys) if (k.Vk >= 0) l.Add(k);
            return l;
        }
        // Tô các phím thoả điều kiện, một lần Hoàn tác cho cả lượt
        public int PaintKeys(Func<KeyCap, bool> which, Func<KeyCap, Color> col)
        {
            var m = cat.PaintMap(); int n = 0;
            foreach (var k in Caps()) if (which(k)) { m[SkinPaint.KeyPart(k.Vk)] = Color.FromArgb(255, col(k)); n++; }
            if (n == 0) return 0;
            Push(); cat.SetPaintAll(m); Changed();
            return n;
        }
        public int PaintCluster(int c) { return PaintKeys(k => Cluster(k.Vk) == c, k => brush); }
        // Cả hàng phím chứa phím vk (các phím cùng hàng có cùng Y)
        public int PaintRow(int vk)
        {
            KeyCap row = null;
            foreach (var k in Caps()) if (k.Vk == vk) row = k;
            if (row == null) return 0;
            float y = row.Y;
            return PaintKeys(k => Math.Abs(k.Y - y) < 1f, k => brush);
        }
        // Chuyển màu từ trái sang phải bàn phím
        public int PaintGradient(Color from, Color to)
        {
            float x0 = float.MaxValue, x1 = float.MinValue;
            foreach (var k in Caps()) { x0 = Math.Min(x0, k.CX); x1 = Math.Max(x1, k.CX); }
            if (x1 <= x0) return 0;
            return PaintKeys(k => true, k => Gfx.Lerp(from, to, (k.CX - x0) / (x1 - x0)));
        }
        void PickGradient()
        {
            using (var dlg = new ColorDialog { Color = brush, FullOpen = true, AnyColor = true })
                if (dlg.ShowDialog(this) == DialogResult.OK) PaintGradient(brush, dlg.Color);
        }

        // Kéo chuột qua nhiều phím: tô liền một nét, cả nét là một lần Hoàn tác
        readonly List<Chip> clusterChips = new List<Chip>();
        Snap strokeSnap; HashSet<string> strokeDone;
        public void StrokeStart(string part) { strokeSnap = Take(); strokeDone = new HashSet<string>(); StrokeTo(part); }
        public void StrokeTo(string part)
        {
            int vk;
            if (strokeDone == null || !SkinPaint.IsKey(part, out vk) || !strokeDone.Add(part)) return;
            if (cat.IsPainted(part) && cat.PartColor(part).ToArgb() == brush.ToArgb()) return;
            if (strokeSnap != null) { undo.Push(strokeSnap); redo.Clear(); strokeSnap = null; }
            cat.SetPaint(part, brush);
            Changed();
        }
        public void StrokeEnd() { strokeSnap = null; strokeDone = null; }
        public bool Stroking { get { return strokeDone != null; } }

        public void PickFrom(string part) { if (part != null) SetBrush(cat.PartColor(part)); }

        void Changed()
        {
            UpdateButtons();
            foreach (var r in rows) r.Invalidate();
            syncing = true;
            foreach (Control c in side.Controls)
            {
                var box = c as ComboBox;
                if (box != null && box.Tag is string) { int v = cat.CatDetail((string)box.Tag); if (box.SelectedIndex != v) box.SelectedIndex = v; }
            }
            syncing = false;
            stage.Invalidate();
        }
        void UpdateButtons()
        {
            if (undoBtn == null) return;
            undoBtn.Enabled = undo.Count > 0; redoBtn.Enabled = redo.Count > 0;
            undoBtn.Invalidate(); redoBtn.Invalidate();
        }

        void SaveSkin()
        {
            using (var dlg = new SaveFileDialog { Filter = L.T("Skin Mèo Gõ Phím", "Mèo Gõ Phím skin") + " (*" + SkinPaint.Ext + ")|*" + SkinPaint.Ext, FileName = "skin" + SkinPaint.Ext })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try { File.WriteAllText(dlg.FileName, cat.ExportSkin()); }
                catch (Exception ex) { MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            }
        }
        void LoadSkin()
        {
            using (var dlg = new OpenFileDialog { Filter = L.T("Skin Mèo Gõ Phím", "Mèo Gõ Phím skin") + " (*" + SkinPaint.Ext + ")|*" + SkinPaint.Ext + "|" + L.T("Mọi file", "All files") + " (*.*)|*.*" })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                string text = null;
                try { if (new FileInfo(dlg.FileName).Length < 64 * 1024) text = File.ReadAllText(dlg.FileName); } catch { }
                Push();
                if (!cat.ImportSkin(text))
                {
                    undo.Pop(); UpdateButtons();
                    MessageBox.Show(this, L.T("File này không phải skin của Mèo Gõ Phím.", "This file isn't a Mèo Gõ Phím skin."), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                Changed();
            }
        }

        // ---------- hình lớn ----------
        // Cảnh vẽ theo toạ độ của cửa sổ mèo (bàn phím ở KX, KY…), mèo ngồi giữa bàn phím quay sang trái.
        public const int Facing = -1;
        public float CatX { get { return Desk.KX + Desk.KW * 0.5f; } }
        public float CatBaseY { get { return Desk.KY + 16; } }

        RectangleF SceneBox()
        {
            float x0 = Math.Min(Desk.KX, Desk.MouseX - 24) - 10, x1 = Math.Max(Desk.KX + Desk.KW, Desk.MouseX + 24) + 10;
            float y0 = CatBaseY - 62, y1 = Desk.KY + Desk.KH + 14;
            return new RectangleF(x0, y0, x1 - x0, y1 - y0);
        }
        Matrix SceneToScreen(Rectangle dst)
        {
            var src = SceneBox();
            float s = Math.Min(dst.Width / src.Width, dst.Height / src.Height) * 0.94f;
            var m = new Matrix();
            m.Translate(dst.X + (dst.Width - src.Width * s) / 2, dst.Y + (dst.Height - src.Height * s) / 2);
            m.Scale(s, s);
            m.Translate(-src.X, -src.Y);
            return m;
        }

        public void DrawStage(Graphics g, Rectangle dst, string hover)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            var lay = cat.KbLayout;
            Desk.Use(lay);
            float tt = (float)(Environment.TickCount % 1000000) / 1000f;
            var st = g.Save();
            using (var m = SceneToScreen(dst)) g.MultiplyTransform(m);
            bool cache = Desk.CacheKeyboard; Desk.CacheKeyboard = false;   // vẽ thẳng, không làm hỏng ảnh lưu sẵn của mèo
            try { Desk.Paint(g, cat.CurrentKb, lay, tt, 0, 0); } finally { Desk.CacheKeyboard = cache; }
            // phím đang rê chuột: viền sáng
            if (hover != null && hover.StartsWith("kb.", StringComparison.Ordinal) && hoverKey != null)
                using (var p = new Pen(Color.FromArgb(220, 255, 255, 255), 1.2f)) g.DrawRectangle(p, hoverKey.X - 0.5f, hoverKey.Y - 0.5f, hoverKey.W + 1, hoverKey.H + 1);
            float breath = (float)(0.5 + 0.5 * Math.Sin(tt * 2.4)) * 1.2f;
            if (showCat) MiniCat.DrawTail(g, cat.CurrentCat, CatX, CatBaseY, Facing, 0, 0, 0, tt);
            if (showCat) MiniCat.DrawBody(g, cat.CurrentCat, CatX, CatBaseY, Facing, MiniCat.FaceNormal, false, 0, 0, false, breath, 0, 0, tt, cat.CurrentAcc);
            g.Restore(st);
        }

        KeyCap hoverKey;
        // Chỗ nằm dưới điểm (toạ độ khung vẽ); null = không trúng gì
        public string HitTest(Rectangle dst, Point pt)
        {
            hoverKey = null;
            var pts = new[] { new PointF(pt.X, pt.Y) };
            using (var m = SceneToScreen(dst)) { m.Invert(); m.TransformPoints(pts); }
            float sx = pts[0].X, sy = pts[0].Y;
            var lay = cat.KbLayout;
            Desk.Use(lay);
            string c = showCat ? HitCat(sx, sy) : null;
            if (c != null) return c;
            using (var mp = Desk.MousePath(cat.CurrentKb.MouseShape)) if (mp.IsVisible(sx, sy)) return "kb.mouse";
            foreach (var k in lay.Keys)
                if (sx >= k.X && sx <= k.X + k.W && sy >= k.Y && sy <= k.Y + k.H + 1.5f)
                {
                    hoverKey = k;
                    if (sy > k.Y + k.H - 1.6f && !cat.CurrentKb.LowProfile) return "kb.shade";
                    // Bấm thường: chỉ phím này. Giữ Shift: cả nhóm (mọi mặt phím / mọi phím điểm nhấn)
                    if ((Control.ModifierKeys & Keys.Shift) == 0) return SkinPaint.KeyPart(k.Vk);
                    return k.Accent == 1 ? "kb.accent" : k.Accent == 2 ? "kb.accent2" : "kb.keys";
                }
            if (sx >= Desk.KX + 3 && sx <= Desk.KX + Desk.KW - 3 && sy >= Desk.KY + 2.5f && sy <= Desk.KY + Desk.KH - 4) return "kb.plate";
            if (sx >= Desk.KX && sx <= Desk.KX + Desk.KW && sy >= Desk.KY && sy <= Desk.KY + Desk.KH) return "kb.body";
            return null;
        }

        static bool InTri(PointF[] t, float x, float y)
        {
            Func<PointF, PointF, float> cr = delegate(PointF a, PointF b) { return (b.X - a.X) * (y - a.Y) - (b.Y - a.Y) * (x - a.X); };
            float d1 = cr(t[0], t[1]), d2 = cr(t[1], t[2]), d3 = cr(t[2], t[0]);
            bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0;
            return !(neg && pos);
        }
        static bool InEll(float x, float y, float l, float t, float w, float h)
        {
            float cx = l + w / 2, cy = t + h / 2, dx = (x - cx) / (w / 2), dy = (y - cy) / (h / 2);
            return dx * dx + dy * dy <= 1;
        }

        string HitCat(float sx, float sy)
        {
            var lk = cat.CurrentCat; var acc = cat.CurrentAcc;
            float lx = (CatX - sx) * Facing, ly = sy - CatBaseY;   // toạ độ cục bộ của mèo (mặt quay sang trái)
            // đầu: bỏ phóng to theo dáng mèo
            float hs = CatColors.HeadScale(lk.Shape);
            float hx = -16 + (lx + 16) / hs, hy = -5 + (ly + 5) / hs;
            bool inHead = InEll(hx, hy, -36, -34, 40, 32);
            PointF[] earL = { Gfx.P(-33, -22), Gfx.P(-30, -42), Gfx.P(-18, -31) }, earR = { Gfx.P(-13, -32), Gfx.P(-3, -42), Gfx.P(1, -22) };
            if (lk.BigEars) { earL = new[] { Gfx.P(-35, -20), Gfx.P(-34, -48), Gfx.P(-17, -31) }; earR = new[] { Gfx.P(-14, -32), Gfx.P(1, -48), Gfx.P(3, -20) }; }
            bool inEar = (InTri(earL, hx, hy) || InTri(earR, hx, hy)) && !inHead;
            if (acc.Head != "" && (hy < -27 || inEar) && hx > -42 && hx < 9 && hy > -60) return "acc.head";
            if (acc.Face != "" && hy > -24 && hy < -13 && hx > -32 && hx < -2) return "acc.face";
            if (inEar || ((InTri(earL, hx, hy) || InTri(earR, hx, hy)) && hy < -28))
            {
                foreach (var ear in new[] { earL, earR })
                {
                    if (!InTri(ear, hx, hy)) continue;
                    float mx = (ear[0].X + ear[1].X + ear[2].X) / 3, my = (ear[0].Y + ear[1].Y + ear[2].Y) / 3 + 1.5f;
                    var tri = new PointF[3];
                    for (int i = 0; i < 3; i++) tri[i] = Gfx.P(mx + (ear[i].X - mx) * 0.6f, my + (ear[i].Y - my) * 0.6f);
                    return InTri(tri, hx, hy) && !lk.Fold ? "cat.ear" : "cat.fur";
                }
            }
            if (inHead)
            {
                float r = lk.EyeStyle == 2 ? 5.5f : 4.5f;
                if ((hx + 25.5f) * (hx + 25.5f) + (hy + 18) * (hy + 18) < r * r) return "cat.eye";
                if ((hx + 8.5f) * (hx + 8.5f) + (hy + 18) * (hy + 18) < r * r) return "cat.eye2";
                if (hx > -22 && hx < -12 && hy > -15 && hy < -8) return "cat.face";
                if (lk.HeadStripes && hx > -24 && hx < -10 && hy < -26) return "cat.stripe";
                return "cat.fur";
            }
            if (acc.Neck != "" && InEll(lx, ly, -20, -12, 20, 14)) return "acc.neck";
            if (acc.Body != "" && (InEll(lx, ly, -14, -29, 51, 31) || InEll(lx, ly, 19, -10, 19, 10)) && ly < -4) return "acc.body"; // áo trên thân
            // thân, đùi sau, chân trước
            if (InEll(lx, ly, -14, -29, 51, 31) || InEll(lx, ly, 19, -10, 19, 10) || InEll(lx, ly, -33, -7, 28, 11))
                return lk.Pattern == CatColors.PatSolid || lk.Patch == Color.Empty ? "cat.fur" : (InEll(lx, ly, -14, -14, 20, 16) ? "cat.patch" : "cat.fur");
            // đuôi: chóp là màu sọc
            if ((lx - 40) * (lx - 40) + (ly + 32) * (ly + 32) < 16) return "cat.stripe";
            if (lx > 28 && lx < 52 && ly > -36 && ly < -4) return "cat.fur";
            return null;
        }

        // ---------- control con ----------
        class Stage : Control
        {
            readonly PaintForm f;
            string hover;
            public Stage(PaintForm f)
            {
                this.f = f;
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
                BackColor = UI.Card;   // nút "Hiện mèo" nằm trên thẻ lấy màu nền này cho các góc bo
            }
            Rectangle Box { get { return new Rectangle(UI.D(12), UI.D(12), Width - UI.D(24), Height - UI.D(12)); } }
            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.Clear(UI.Bg);
                using (var b = new SolidBrush(UI.Card)) using (var path = Gfx.RR(Box.X, Box.Y, Box.Width, Box.Height, UI.D(12))) { g.SmoothingMode = SmoothingMode.AntiAlias; g.FillPath(b, path); }
                f.DrawStage(g, Box, hover);
            }
            protected override void OnMouseMove(MouseEventArgs e)
            {
                string h = f.HitTest(Box, e.Location);
                if (f.Stroking && (e.Button & MouseButtons.Left) != 0) f.StrokeTo(h);
                if (h != hover)
                {
                    hover = h;
                    Cursor = h != null ? Cursors.Hand : Cursors.Default;
                    int vk;
                    bool key = SkinPaint.IsKey(h, out vk), group = h == "kb.keys" || h == "kb.accent" || h == "kb.accent2";
                    f.hoverLbl.Text = h != null ? SkinPaint.Name(h) + (key ? L.T("  ·  bấm để tô phím này, kéo để tô liền, Ctrl: cả hàng, Shift: cả nhóm, chuột phải: lấy màu", "  ·  click to paint this key, drag to paint more, Ctrl: whole row, Shift: whole group, right-click: pick color")
                                                      : group ? L.T("  ·  cả nhóm (đang giữ Shift), bấm để tô", "  ·  whole group (Shift held), click to paint")
                                                      : L.T("  ·  bấm để tô, chuột phải để lấy màu", "  ·  click to paint, right-click to pick its color"))
                        : L.T("Bấm vào một chỗ trên hình để tô · chuột phải để lấy màu chỗ đó", "Click a part to paint it · right-click to pick up its color");
                    Invalidate();
                }
            }
            protected override void OnMouseLeave(EventArgs e) { hover = null; Invalidate(); base.OnMouseLeave(e); }
            protected override void OnMouseDown(MouseEventArgs e)
            {
                string h = f.HitTest(Box, e.Location);
                if (h == null) return;
                int vk;
                if (e.Button == MouseButtons.Right) f.PickFrom(h);
                else if (e.Button == MouseButtons.Left)
                {
                    if (SkinPaint.IsKey(h, out vk) && (ModifierKeys & Keys.Control) != 0) f.PaintRow(vk);   // Ctrl + bấm: cả hàng phím
                    else if (SkinPaint.IsKey(h, out vk)) f.StrokeStart(h);   // bấm rồi kéo qua các phím khác: tô liền
                    else f.ApplyBrush(h);
                }
            }
            protected override void OnMouseUp(MouseEventArgs e) { f.StrokeEnd(); base.OnMouseUp(e); }
            protected override void OnMouseCaptureChanged(EventArgs e) { f.StrokeEnd(); base.OnMouseCaptureChanged(e); }
        }

        class Swatch : Control
        {
            public Color Color;
            public Swatch() { SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true); BackColor = Color.Transparent; }
            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var path = Gfx.RR(1, 1, Width - 3, Height - 3, UI.D(5)))
                using (var b = new SolidBrush(Color))
                using (var p = new Pen(Color.FromArgb(90, UI.Text), 1f)) { g.FillPath(b, path); g.DrawPath(p, path); }
            }
        }

        class PartRow : Control
        {
            readonly PaintForm f; readonly string part; bool hot;
            public PartRow(PaintForm f, string part)
            {
                this.f = f; this.part = part; Cursor = Cursors.Hand; Font = f.Font;
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
                BackColor = UI.Side;
            }
            Rectangle X { get { return new Rectangle(Width - Height, 0, Height, Height); } }
            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(hot ? UI.CardHi : UI.Side);
                bool painted = f.cat.IsPainted(part);
                int s = Height - UI.D(10);
                using (var path = Gfx.RR(UI.D(4), UI.D(5), s, s, UI.D(4)))
                using (var b = new SolidBrush(Color.FromArgb(255, f.cat.PartColor(part))))
                using (var p = new Pen(Color.FromArgb(90, UI.Text), 1f)) { g.FillPath(b, path); g.DrawPath(p, path); }
                TextRenderer.DrawText(g, SkinPaint.Name(part), painted ? UI.Semi(9.25f) : Font, new Rectangle(s + UI.D(12), 0, Width - s - UI.D(12) - Height, Height),
                    painted ? UI.Text : UI.Sub, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                if (painted) TextRenderer.DrawText(g, "×", UI.Semi(11f), X, UI.Sub, TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter);
            }
            protected override void OnMouseEnter(EventArgs e) { hot = true; Invalidate(); base.OnMouseEnter(e); }
            protected override void OnMouseLeave(EventArgs e) { hot = false; Invalidate(); base.OnMouseLeave(e); }
            protected override void OnMouseUp(MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Right) { f.PickFrom(part); return; }
                if (e.Button != MouseButtons.Left) return;
                if (f.cat.IsPainted(part) && X.Contains(e.Location)) f.PaintPart(part, Color.Empty);
                else f.ApplyBrush(part);
            }
        }
    }
}
