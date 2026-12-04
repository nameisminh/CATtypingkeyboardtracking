// Thanh chọn gọn: thay cho hàng nút dài hay lưới ô dàn kín trang. Thanh chỉ hiện lựa chọn đang dùng;
// bấm vào thì mở bảng chọn có ô tìm, lựa chọn chia trang 1, 2, 3… (không phải cuộn hay kéo).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MeoGoPhim
{
    // Thanh: [ảnh] Tên đang chọn / dòng phụ ............ ▾
    class DropBar : UiControl
    {
        public string Title = "", Sub = "", AllText = "";   // AllText: tên mọi lựa chọn, để ô tìm kiếm Cài đặt tìm ra
        public Font TitleFont, SubFont, PreviewFont;          // PreviewFont: vẽ tên bằng chính phông đó (bộ chọn phông)
        Bitmap img;
        public DateTime ClosedAt;                             // bảng vừa đóng (do bấm lại vào thanh): đừng mở lại ngay
        public DropBar(int w, int h, Font title, Font sub) { TitleFont = title; SubFont = sub; Size = new Size(w, h); Cursor = Cursors.Hand; }
        public void SetImage(Bitmap b) { var o = img; img = b; if (o != null) o.Dispose(); Invalidate(); }
        public void SetText(string title, string sub) { if (title != Title || sub != Sub) { Title = title ?? ""; Sub = sub ?? ""; Invalidate(); } }
        protected override void Dispose(bool disposing) { if (disposing && img != null) { img.Dispose(); img = null; } base.Dispose(disposing); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; ClearToParent(g); UI.Prep(g);
            using (var p = Gfx.RR(0.5f, 0.5f, Width - 2, Height - 2, UI.D(8)))
            {
                using (var b = new SolidBrush(hover ? UI.CardHi : UI.Field)) g.FillPath(b, p);
                using (var pen = new Pen(hover ? UI.Accent : UI.Border)) g.DrawPath(pen, p);
            }
            int x = UI.D(12);
            if (img != null)
            {
                g.DrawImage(img, x, (Height - img.Height) / 2);
                x += img.Width + UI.D(10);
            }
            int arrowW = UI.D(28);
            var flags = TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter;
            var tf = PreviewFont ?? TitleFont;
            if (Sub.Length > 0)
            {
                int th = TextRenderer.MeasureText("Ag", tf).Height, sh = TextRenderer.MeasureText("Ag", SubFont).Height;
                int top = (Height - th - sh) / 2;
                TextRenderer.DrawText(g, Title, tf, new Rectangle(x, top, Width - x - arrowW, th), UI.Text, flags);
                TextRenderer.DrawText(g, Sub, SubFont, new Rectangle(x, top + th, Width - x - arrowW, sh), UI.Sub, flags);
            }
            else TextRenderer.DrawText(g, Title, tf, new Rectangle(x, 0, Width - x - arrowW, Height), UI.Text, flags);
            // mũi tên ▾
            float cx = Width - UI.D(17), cy = Height / 2f;
            using (var pen = new Pen(UI.Sub, UI.D(1.6f)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                g.DrawLines(pen, new[] { new PointF(cx - UI.D(4.5f), cy - UI.D(2)), new PointF(cx, cy + UI.D(2.5f)), new PointF(cx + UI.D(4.5f), cy - UI.D(2)) });
        }
    }

    // Một dòng trong bảng danh sách: tên (có thể vẽ bằng phông riêng), dấu ✓ ở lựa chọn đang dùng
    class DropRow : UiControl, IStarItem
    {
        public readonly int Index;
        public bool Selected;
        public string Hay;   // chữ để lọc khi tìm
        public DropRow(int index, string text, Font font, int w) { Index = index; Text = text; Font = font; Hay = text; Size = new Size(w, UI.D(36)); Cursor = Cursors.Hand; }
        // ngôi sao yêu thích ở đầu dòng (chỉ trong bảng chọn)
        bool starrable, fav;
        public bool Starrable { get { return starrable; } set { if (starrable != value) { starrable = value; Invalidate(); } } }
        public bool Fav { get { return fav; } set { if (fav != value) { fav = value; Invalidate(); } } }
        public event EventHandler StarClick;
        bool rightDown;   // chuột phải chỉ để bật/tắt yêu thích, không phải là chọn
        protected override void OnMouseDown(MouseEventArgs e) { rightDown = e.Button == MouseButtons.Right; base.OnMouseDown(e); }
        protected override void OnClick(EventArgs e)
        {
            if (starrable && rightDown) return;
            if (starrable && PointToClient(Cursor.Position).X < UI.D(34)) { if (StarClick != null) StarClick(this, e); return; }
            base.OnClick(e);
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (starrable && e.Button == MouseButtons.Right && StarClick != null) StarClick(this, e);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; ClearToParent(g); UI.Prep(g);
            if (hover || Selected)
                using (var p = Gfx.RR(UI.D(4), 1, Width - UI.D(8), Height - 2, UI.D(6)))
                using (var b = new SolidBrush(Selected ? UI.Bar : UI.CardHi)) g.FillPath(b, p);
            int tx = UI.D(16);
            if (starrable)
            {
                if (fav || hover) StarArt.Draw(g, new RectangleF(UI.D(12), (Height - UI.D(15)) / 2f, UI.D(15), UI.D(15)), fav);
                tx = UI.D(36);
            }
            TextRenderer.DrawText(g, Text, Font, new Rectangle(tx, 0, Width - tx - UI.D(32), Height), UI.Text,
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            if (Selected)
                using (var pen = new Pen(UI.Accent, UI.D(2)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                {
                    float cx = Width - UI.D(24), cy = Height / 2f;
                    g.DrawLines(pen, new[] { new PointF(cx - UI.D(5), cy), new PointF(cx - UI.D(1.5f), cy + UI.D(3.5f)), new PointF(cx + UI.D(5), cy - UI.D(4)) });
                }
        }
    }

    // Bảng chọn: cửa sổ riêng giữa cửa sổ Cài đặt: ô tìm + một trang lựa chọn + hàng số trang + nút Xong.
    // Không cuộn, không kéo: lựa chọn chia thành trang 1, 2, 3…; bấm số trang (hoặc ‹ ›, lăn chuột, PageUp / PageDown) để sang trang.
    // Bấm một mục là áp dụng ngay, bảng vẫn mở; đóng bảng (Xong, nút ×, Esc) mới quay lại Cài đặt (Cài đặt bị khoá trong lúc bảng mở).
    class DropPopup : Form, IMessageFilter
    {
        public readonly Panel Content;
        public readonly TextBox Search;
        public Func<string, Control, bool> Match;   // ô tìm: mục c có khớp chữ q không
        readonly DropBar bar;
        readonly Panel pager;
        readonly Chip prev, next;
        readonly Label pageLabel, none;
        readonly List<Chip> nums = new List<Chip>();
        readonly Font pagerFont;
        List<Control> items = new List<Control>(), shown = new List<Control>();
        int perPage = 1, page;
        Action<Control, int> place;
        // Yêu thích: mục yêu thích xếp lên đầu (trang 1); nút "★ Yêu thích" cạnh ô tìm chỉ hiện mục yêu thích
        Func<Control, bool> isFav;
        Action<Control> toggleFav;
        Chip favChip;
        bool favOnly;
        const int WM_MOUSEWHEEL = 0x020A;

        public DropPopup(DropBar bar, int width, bool withSearch, Font font)
        {
            this.bar = bar;
            FormBorderStyle = FormBorderStyle.FixedSingle; MinimizeBox = false; MaximizeBox = false; ShowIcon = false;
            ShowInTaskbar = false; StartPosition = FormStartPosition.Manual;
            BackColor = UI.Card; KeyPreview = true; Font = font;
            Text = L.T("Chọn · Mèo Gõ Phím", "Choose · Mèo Gõ Phím");
            ClientSize = new Size(width, UI.D(300));
            pagerFont = UI.Semi(9.75f);
            Content = new Panel { Dock = DockStyle.Fill, BackColor = UI.Card };
            none = new Label { Text = L.T("Không tìm thấy lựa chọn nào", "Nothing matches"), ForeColor = UI.Sub, BackColor = UI.Card, AutoSize = true, MaximumSize = new Size(width - UI.D(32), 0), Location = new Point(UI.D(16), UI.D(16)), Visible = false };
            Content.Controls.Add(none);
            Controls.Add(Content);

            var bottom = new Panel { Dock = DockStyle.Bottom, Width = width, Height = UI.D(52), BackColor = UI.Card };
            var done = new Chip(L.T("Xong", "Done"), pagerFont);
            done.Location = new Point(width - done.Width - UI.D(14), UI.D(10));
            done.Click += delegate { Close(); };
            pager = new Panel { Location = new Point(UI.D(10), UI.D(10)), Size = new Size(done.Left - UI.D(20), UI.D(32)), BackColor = UI.Card };
            int bw = UI.D(34);
            prev = new Chip("‹", pagerFont) { Width = bw };
            prev.Click += delegate { ShowPage(page - 1); };
            next = new Chip("›", pagerFont) { Width = bw };
            next.Click += delegate { ShowPage(page + 1); };
            pageLabel = new Label { AutoSize = false, Size = new Size(UI.D(110), UI.D(32)), TextAlign = ContentAlignment.MiddleCenter, ForeColor = UI.Text, BackColor = UI.Card, Font = pagerFont };
            pager.Controls.Add(prev); pager.Controls.Add(next); pager.Controls.Add(pageLabel);
            bottom.Controls.Add(pager); bottom.Controls.Add(done);
            Controls.Add(bottom);

            if (withSearch)
            {
                var top = new Panel { Dock = DockStyle.Top, Height = UI.D(44), BackColor = UI.Card };
                Search = new TextBox
                {
                    BorderStyle = BorderStyle.FixedSingle, BackColor = UI.Field, ForeColor = UI.Text, Font = font,
                    Location = new Point(UI.D(10), UI.D(9))
                };
                favChip = new Chip(L.T("★ Yêu thích", "★ Favorites"), pagerFont);
                favChip.Location = new Point(width - favChip.Width - UI.D(10), UI.D(6));
                favChip.Click += delegate { favOnly = !favOnly; favChip.Selected = favOnly; ApplyFilter(Search.Text.Trim()); };
                Search.Width = favChip.Left - UI.D(18);
                top.Controls.Add(favChip);
                // Gõ nhanh: lọc sau khi ngừng gõ 120 ms, không lọc + xếp lại ô sau từng phím
                var wait = new Timer { Interval = 120 };
                wait.Tick += delegate { wait.Stop(); if (!IsDisposed) ApplyFilter(Search.Text.Trim()); };
                Search.TextChanged += delegate { wait.Stop(); wait.Start(); };
                Search.KeyDown += delegate(object o, KeyEventArgs e) { if (e.KeyCode == Keys.Enter && wait.Enabled) { wait.Stop(); ApplyFilter(Search.Text.Trim()); } };
                Disposed += delegate { wait.Dispose(); };
                Search.HandleCreated += delegate { SendMessage(Search.Handle, 0x1501, (IntPtr)1, L.T("Tìm…", "Search…")); }; // chữ gợi ý (EM_SETCUEBANNER)
                top.Controls.Add(Search);
                Controls.Add(top);
                Content.BringToFront();
            }
        }

        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
        static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, string l);

        public int Pages { get { return Math.Max(1, (shown.Count + perPage - 1) / perPage); } }
        public int Page { get { return page; } }

        // Nạp các mục; perPage mục mỗi trang; place(c, k) đặt mục c ở vị trí thứ k trong trang
        public void SetItems(List<Control> list, int perPage, Action<Control, int> place)
        {
            items = list; this.perPage = Math.Max(1, perPage); this.place = place;
            Content.SuspendLayout();
            foreach (var c in list)
            {
                c.Visible = false; Content.Controls.Add(c);
                var st = c as IStarItem;
                if (st == null || isFav == null) continue;
                var item = c;
                st.Starrable = true; st.Fav = isFav(c);
                st.StarClick += delegate
                {
                    toggleFav(item); st.Fav = isFav(item);
                    if (favOnly) { int keep = page; ApplyFilter(Search != null ? Search.Text.Trim() : ""); ShowPage(keep); }
                };
            }
            Content.ResumeLayout();
            ApplyFilter("");
        }

        // Bật ngôi sao yêu thích cho các mục (gọi trước SetItems)
        public void EnableFavs(Func<Control, bool> isFav, Action<Control> toggle) { this.isFav = isFav; toggleFav = toggle; }

        // Lọc theo chữ tìm (và "chỉ yêu thích"); mục yêu thích đứng trước, còn lại giữ thứ tự gốc
        void ApplyFilter(string q)
        {
            var favs = new List<Control>(); var rest = new List<Control>();
            foreach (var c in items)
            {
                if (q.Length > 0 && Match != null && !Match(q, c)) continue;
                bool f = isFav != null && isFav(c);
                if (favOnly && !f) continue;
                (f ? favs : rest).Add(c);
            }
            favs.AddRange(rest);
            shown = favs;
            none.Text = favOnly && q.Length == 0
                ? L.T("Chưa có mục yêu thích. Rê chuột lên một ô rồi bấm ☆ ở góc (hoặc chuột phải) để thêm.", "No favorites yet. Hover an item and click the ☆ in its corner (or right-click) to add one.")
                : L.T("Không tìm thấy lựa chọn nào", "Nothing matches");
            ShowPage(0);
        }

        // Báo các mục của trang vừa hiện (để chỉ vẽ ảnh cho những ô đang thấy, ô trang khác vẽ khi sang trang)
        public event Action<List<Control>> PageShown;

        public void ShowPage(int p)
        {
            page = Math.Max(0, Math.Min(Pages - 1, p));
            int from = page * perPage, to = Math.Min(shown.Count, from + perPage);
            var on = new HashSet<Control>();
            var list = new List<Control>();
            Content.SuspendLayout();
            for (int i = from; i < to; i++) { place(shown[i], i - from); on.Add(shown[i]); list.Add(shown[i]); }
            foreach (var c in items) c.Visible = on.Contains(c);
            none.Visible = shown.Count == 0;
            Content.ResumeLayout();
            UpdatePager();
            if (PageShown != null) PageShown(list);
        }

        // Mở đúng trang có mục c (mục đang chọn)
        public void ShowPageOf(Control c) { int i = c == null ? -1 : shown.IndexOf(c); if (i >= 0) ShowPage(i / perPage); }

        // Hàng trang: ‹ 1 2 3 › (nhiều trang quá thì ‹ Trang 2 / 9 ›); chỉ một trang thì ẩn
        void UpdatePager()
        {
            int n = Pages, bw = prev.Width, gap = UI.D(4);
            pager.Visible = n > 1;
            if (n <= 1) return;
            pager.SuspendLayout();
            bool numbers = (n + 2) * (bw + gap) <= pager.Width;
            int x = 0;
            prev.Location = new Point(x, 0); x += bw + gap;
            if (numbers)
            {
                pageLabel.Visible = false;
                while (nums.Count < n)
                {
                    var c = new Chip((nums.Count + 1).ToString(), pagerFont) { Width = bw, Tag = nums.Count };
                    c.Click += delegate(object s, EventArgs e) { ShowPage((int)((Control)s).Tag); };
                    nums.Add(c); pager.Controls.Add(c);
                }
                for (int i = 0; i < nums.Count; i++)
                {
                    nums[i].Visible = i < n;
                    if (i >= n) continue;
                    nums[i].Location = new Point(x, 0); x += bw + gap;
                    nums[i].Selected = i == page;
                }
            }
            else
            {
                foreach (var c in nums) c.Visible = false;
                pageLabel.Visible = true;
                pageLabel.Text = L.T("Trang ", "Page ") + (page + 1) + " / " + n;
                pageLabel.Location = new Point(x, 0); x += pageLabel.Width + gap;
            }
            next.Location = new Point(x, 0);
            prev.Cursor = page > 0 ? Cursors.Hand : Cursors.Default;
            next.Cursor = page < n - 1 ? Cursors.Hand : Cursors.Default;
            pager.ResumeLayout();
        }

        // Hiện bảng giữa cửa sổ Cài đặt; pageH: chiều cao một trang lựa chọn. Khoá Cài đặt tới khi đóng bảng
        Form owner;
        public void Open(int pageH)
        {
            int searchH = Search != null ? UI.D(44) : 0;
            ClientSize = new Size(ClientSize.Width, pageH + searchH + UI.D(52));
            owner = bar.FindForm();
            var ob = owner != null ? owner.Bounds : Screen.PrimaryScreen.WorkingArea;
            bool onScreen = false;
            foreach (var sc in Screen.AllScreens) if (sc.Bounds.IntersectsWith(ob)) onScreen = true;
            int x = ob.Left + (ob.Width - Width) / 2, y = ob.Top + (ob.Height - Height) / 2;
            if (onScreen)
            {
                var wa = Screen.FromRectangle(ob).WorkingArea;
                x = Math.Max(wa.Left, Math.Min(x, wa.Right - Width)); y = Math.Max(wa.Top, Math.Min(y, wa.Bottom - Height));
            }
            Location = new Point(x, y);
            Application.AddMessageFilter(this);
            Show(owner);
            if (owner != null && !TestMode) owner.Enabled = false;
            if (TestMode) return;
            if (Search != null) Search.Focus(); else Content.Focus();
        }

        // Lăn chuột trong bảng: sang trang trước / sau (kể cả khi ô tìm đang giữ bàn phím)
        public bool PreFilterMessage(ref Message m)
        {
            if (m.Msg != WM_MOUSEWHEEL || IsDisposed || !Visible) return false;
            if (!Bounds.Contains(Cursor.Position)) return false;
            int delta = (short)((long)m.WParam >> 16);
            ShowPage(delta > 0 ? page - 1 : page + 1);
            return true;
        }

        // Kiểm tra tự động: không giành bàn phím của người đang dùng máy
        public static bool TestMode;
        protected override bool ShowWithoutActivation { get { return TestMode; } }
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (!UI.Light) try { int on = 1; Native.DwmSetWindowAttribute(Handle, 20, ref on, 4); } catch { }
        }
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (owner != null && !owner.IsDisposed) { owner.Enabled = true; owner.Activate(); }   // mở khoá Cài đặt trước khi bảng biến mất
            base.OnFormClosing(e);
        }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape) { e.Handled = true; Close(); return; }
            if (e.KeyCode == Keys.PageDown) { e.Handled = true; ShowPage(page + 1); return; }
            if (e.KeyCode == Keys.PageUp) { e.Handled = true; ShowPage(page - 1); return; }
            base.OnKeyDown(e);
        }
        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            Application.RemoveMessageFilter(this);
            bar.ClosedAt = DateTime.Now;
            base.OnFormClosed(e);
        }
    }
}
