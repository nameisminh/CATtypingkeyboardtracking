// Danh sách xếp thứ tự các nút trong menu chuột phải (Cài đặt › Chung › Menu chuột phải).
// Phần trên: các nút đang hiện, đúng thứ tự trong menu. Kéo thả hoặc bấm ↑ ↓ để đổi chỗ, bấm ✕ để bỏ khỏi menu.
// Phần dưới: các nút chưa dùng, bấm + để thêm vào cuối menu.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace MeoGoPhim
{
    class MenuOrderList : UiControl
    {
        readonly string[] all;
        readonly Func<string, string> name, glyph;
        readonly Func<string[]> getShown;
        readonly Action<string[]> setShown;
        readonly Font fName, fHead, fIcon;
        readonly int rowH = UI.D(38), headH = UI.D(30);

        public MenuOrderList(string[] allIds, Func<string, string> name, Func<string, string> glyph,
            Func<string[]> getShown, Action<string[]> setShown, Font body, Font head, int width)
        {
            all = allIds; this.name = name; this.glyph = glyph; this.getShown = getShown; this.setShown = setShown;
            fName = body; fHead = head;
            if (UI.IconFont.Length > 0) fIcon = new Font(UI.IconFont, 10f);
            Cursor = Cursors.Default;
            Size = new Size(width, headH * 2 + rowH * all.Length + UI.D(6));
        }

        // ---- Bố cục: tiêu đề 1, các nút đang hiện, tiêu đề 2, các nút chưa dùng ----
        List<string> Shown() { return new List<string>(getShown()); }
        List<string> Hidden(List<string> shown) { var h = new List<string>(); foreach (var x in all) if (!shown.Contains(x)) h.Add(x); return h; }
        int ShownTop { get { return headH; } }
        int HiddenHead(int nShown) { return headH + nShown * rowH + UI.D(6); }
        int HiddenTop(int nShown) { return HiddenHead(nShown) + headH; }

        // Ô nút nhỏ bên phải mỗi hàng: 0 = ✕/+, 1 = ↓, 2 = ↑ (tính từ phải sang)
        Rectangle Btn(int rowTop, int k) { int s = UI.D(28); return new Rectangle(Width - UI.D(8) - s * (k + 1) - UI.D(4) * k, rowTop + (rowH - s) / 2, s, s); }

        int hotRow = -1, hotBtn = -1; bool hotHidden;
        int dragFrom = -1, dragTo = -1, downY; bool dragging;

        void HitTest(Point p, out int row, out bool hidden, out int btn)
        {
            var shown = Shown();
            row = -1; hidden = false; btn = -1;
            if (p.Y >= ShownTop && p.Y < ShownTop + shown.Count * rowH) row = (p.Y - ShownTop) / rowH;
            else if (p.Y >= HiddenTop(shown.Count)) { row = (p.Y - HiddenTop(shown.Count)) / rowH; hidden = true; if (row >= all.Length - shown.Count) row = -1; }
            if (row < 0) return;
            int top = hidden ? HiddenTop(shown.Count) + row * rowH : ShownTop + row * rowH;
            int nb = hidden ? 1 : 3;
            for (int k = 0; k < nb; k++) if (Btn(top, k).Contains(p)) btn = k;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (dragFrom >= 0 && e.Button == MouseButtons.Left)
            {
                if (!dragging && Math.Abs(e.Y - downY) > UI.D(4)) dragging = true;
                if (dragging)
                {
                    int n = Shown().Count;
                    dragTo = Math.Max(0, Math.Min(n - 1, (e.Y - ShownTop) / rowH));
                    Cursor = Cursors.SizeNS;
                    Invalidate();
                    return;
                }
            }
            int r, b; bool h;
            HitTest(e.Location, out r, out h, out b);
            if (r != hotRow || b != hotBtn || h != hotHidden) { hotRow = r; hotBtn = b; hotHidden = h; Invalidate(); }
            Cursor = b >= 0 ? Cursors.Hand : (r >= 0 && !h ? Cursors.SizeNS : Cursors.Default);
        }
        protected override void OnMouseLeave(EventArgs e) { hotRow = -1; hotBtn = -1; base.OnMouseLeave(e); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            int r, b; bool h;
            HitTest(e.Location, out r, out h, out b);
            if (r >= 0 && !h && b < 0) { dragFrom = r; dragTo = r; downY = e.Y; dragging = false; Capture = true; }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left) return;
            var shown = Shown();
            if (dragFrom >= 0)
            {
                bool moved = dragging && dragTo != dragFrom;
                int from = dragFrom, to = dragTo;
                dragFrom = -1; dragTo = -1; dragging = false; Capture = false; Cursor = Cursors.Default;
                if (moved) { var id = shown[from]; shown.RemoveAt(from); shown.Insert(to, id); setShown(shown.ToArray()); }
                Invalidate();
                return;
            }
            int r, b; bool h;
            HitTest(e.Location, out r, out h, out b);
            if (r < 0 || b < 0) return;
            if (h) { shown.Add(Hidden(shown)[r]); }
            else if (b == 0) shown.RemoveAt(r);
            else if (b == 1 && r < shown.Count - 1) { var id = shown[r]; shown.RemoveAt(r); shown.Insert(r + 1, id); }
            else if (b == 2 && r > 0) { var id = shown[r]; shown.RemoveAt(r); shown.Insert(r - 1, id); }
            else return;
            setShown(shown.ToArray());
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; ClearToParent(g); UI.Prep(g);
            var shown = Shown(); var hidden = Hidden(shown);
            // thứ tự khi đang kéo: xem trước vị trí mới
            var order = new List<string>(shown);
            if (dragging && dragFrom >= 0 && dragTo >= 0 && dragFrom < order.Count) { var id = order[dragFrom]; order.RemoveAt(dragFrom); order.Insert(dragTo, id); }

            Head(g, 0, L.T("Đang hiện trong menu (kéo để đổi thứ tự)", "In the menu (drag to reorder)") + "  ·  " + shown.Count);
            if (order.Count == 0)
                TextRenderer.DrawText(g, L.T("(chưa có nút nào: menu chỉ còn Cài đặt)", "(nothing yet: the menu only has Settings)"), fName,
                    new Rectangle(UI.D(12), ShownTop, Width, rowH), UI.Sub, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            for (int i = 0; i < order.Count; i++)
            {
                bool lifted = dragging && i == dragTo;
                Row(g, ShownTop + i * rowH, order[i], i + 1, false, !dragging && !hotHidden && hotRow == i, lifted, i > 0, i < order.Count - 1);
            }
            Head(g, HiddenHead(shown.Count), L.T("Chưa dùng (bấm + để thêm)", "Not used (click + to add)"));
            for (int i = 0; i < hidden.Count; i++)
                Row(g, HiddenTop(shown.Count) + i * rowH, hidden[i], 0, true, !dragging && hotHidden && hotRow == i, false, false, false);
        }

        void Head(Graphics g, int y, string text)
        {
            TextRenderer.DrawText(g, text, fHead, new Rectangle(UI.D(2), y, Width, headH), UI.Sub,
                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }

        void Row(Graphics g, int top, string id, int num, bool hidden, bool hot, bool lifted, bool canUp, bool canDown)
        {
            var r = new Rectangle(0, top + UI.D(2), Width - 1, rowH - UI.D(4));
            using (var p = Gfx.RR(r.X + 0.5f, r.Y + 0.5f, r.Width - 1, r.Height - 1, UI.D(8)))
            {
                using (var b = new SolidBrush(lifted ? UI.CardHi : hot ? UI.CardHi : hidden ? UI.CardAlt : UI.Card)) g.FillPath(b, p);
                using (var pen = new Pen(lifted ? UI.Accent : UI.Border, lifted ? UI.D(2) : 1)) g.DrawPath(pen, p);
            }
            int x = UI.D(10);
            Color fg = hidden ? UI.Sub : UI.Text;
            if (!hidden)
            {
                // số thứ tự + tay kéo
                if (fIcon != null) TextRenderer.DrawText(g, "", fIcon, new Rectangle(x, top, UI.D(18), rowH), UI.Sub, TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter);
                x += UI.D(20);
                TextRenderer.DrawText(g, num.ToString(), fHead, new Rectangle(x, top, UI.D(20), rowH), UI.Sub, TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter);
                x += UI.D(22);
            }
            string gl = glyph(id);
            if (fIcon != null && !string.IsNullOrEmpty(gl))
                TextRenderer.DrawText(g, gl, fIcon, new Rectangle(x, top, UI.D(22), rowH), hidden ? UI.Sub : UI.Accent, TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter);
            x += UI.D(30);
            TextRenderer.DrawText(g, name(id), fName, new Rectangle(x, top, Width - x - UI.D(110), rowH), fg,
                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            if (hidden) { Button(g, Btn(top, 0), "", "+", true, hot && hotBtn == 0); return; }
            Button(g, Btn(top, 0), "", "✕", true, hot && hotBtn == 0);
            Button(g, Btn(top, 1), "", "↓", canDown, hot && hotBtn == 1);
            Button(g, Btn(top, 2), "", "↑", canUp, hot && hotBtn == 2);
        }

        void Button(Graphics g, Rectangle r, string icon, string fallback, bool on, bool hot)
        {
            if (hot && on)
                using (var p = Gfx.RR(r.X, r.Y, r.Width - 1, r.Height - 1, UI.D(6)))
                using (var b = new SolidBrush(UI.Field)) g.FillPath(b, p);
            var c = on ? (hot ? UI.Accent : UI.Text) : Gfx.A(UI.Sub, 90);
            TextRenderer.DrawText(g, fIcon != null ? icon : fallback, fIcon ?? fName, r, c, TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter);
        }
    }
}
