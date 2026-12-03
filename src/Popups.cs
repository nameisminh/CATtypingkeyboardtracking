// Bảng nổi: chọn nét mặt cho biểu cảm, bảng chọn & pha màu, ô nhập màu.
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
}
