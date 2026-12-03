// Cửa sổ Cài đặt: tìm kiếm và các hàm dựng dòng/thẻ/mục dùng chung, biểu cảm, sao lưu.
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
    partial class SettingsForm
    {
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
            RevealFold(h.Target);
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
            return p;
        }

        // Gọn: ẩn bớt chữ giải thích (trừ màn hình chào mừng, nơi cần giải thích)
        bool Compact { get { return !welcome && !cat.Cfg.ShowHelp; } }
        bool forceDesc;   // vài dòng có mô tả là số liệu sống (cá, WPM): luôn hiện
        readonly ToolTip helpTip = new ToolTip { AutoPopDelay = 30000, InitialDelay = 150, ReshowDelay = 50 };

        // ---------- Nhóm thu gọn ----------
        // Mỗi nhóm chỉ để lộ công tắc / lựa chọn chính. Phần chỉnh chi tiết (màu, kiểu, số lượng…) gập lại sau chữ
        // "Tuỳ chỉnh ▾" ở cuối dòng tiêu đề nhóm; bấm chữ đó hoặc tiêu đề để mở / đóng. Mở nhóm nào thì nhớ tới khi tắt app.
        // Cách làm: trang xếp control theo toạ độ y, nên gập = ẩn các control của nhóm rồi kéo mọi thứ bên dưới lên.
        class FoldGroup
        {
            public string Key; public Panel Page; public Label Btn, Head; public Control Anchor;
            public readonly List<Control> Items = new List<Control>();
            public readonly List<int> Offsets = new List<int>();
            public int Start, Y0, Span; public bool Open;
        }
        static readonly HashSet<string> openFolds = new HashSet<string>();
        readonly List<FoldGroup> folds = new List<FoldGroup>();
        readonly Dictionary<Control, FoldGroup> foldOf = new Dictionary<Control, FoldGroup>();
        Label lastSection;

        // Bắt đầu phần gập của nhóm vừa đặt tiêu đề (Section). Các control thêm vào trang sau lệnh này thuộc phần gập.
        FoldGroup FoldBegin(Panel p, ref int y, string key)
        {
            var f = new FoldGroup { Key = key, Page = p, Head = lastSection };
            f.Btn = AddLabel(p, "", fSmallBold, UI.Accent, 0, 0);
            f.Btn.Cursor = Cursors.Hand;
            if (f.Head != null)
            {
                f.Btn.Top = f.Head.Top;
                f.Head.Cursor = Cursors.Hand;
                f.Head.Click += delegate { SetFold(f, !f.Open); };
            }
            else { f.Btn.Top = y; y += f.Btn.Height + UI.D(8); }
            f.Btn.Click += delegate { SetFold(f, !f.Open); };
            // mốc vô hình đánh dấu chỗ bắt đầu phần gập (để biết cái gì nằm dưới)
            f.Anchor = new Panel { Bounds = new Rectangle(X0, y, 1, 0), BackColor = p.BackColor, Enabled = false };
            p.Controls.Add(f.Anchor);
            f.Start = p.Controls.Count; f.Y0 = y;
            return f;
        }

        void FoldEnd(Panel p, ref int y, FoldGroup f)
        {
            for (int i = f.Start; i < p.Controls.Count; i++)
            {
                var c = p.Controls[i];
                f.Items.Add(c); f.Offsets.Add(c.Top - f.Anchor.Top); foldOf[c] = f;
            }
            f.Span = y - f.Y0;
            folds.Add(f);
            f.Open = openFolds.Contains(f.Key);
            if (!f.Open)
            {
                foreach (var c in f.Items) { c.Visible = false; c.Top = f.Anchor.Top; }
                y -= f.Span;
            }
            FoldText(f);
        }

        void FoldText(FoldGroup f)
        {
            f.Btn.Text = f.Open ? L.T("Thu gọn ▴", "Less ▴") : L.T("Tuỳ chỉnh ▾", "Customize ▾");
            f.Btn.Left = X0 + PageW - f.Btn.Width - UI.D(4);
        }

        void SetFold(FoldGroup f, bool open)
        {
            if (f.Open == open) return;
            var p = f.Page;
            int delta = open ? f.Span : -f.Span, at = f.Anchor.Top;
            p.SuspendLayout();
            foreach (Control c in p.Controls)
            {
                FoldGroup g;
                if (c == f.Anchor || foldOf.TryGetValue(c, out g) && (g == f || !g.Open)) continue; // phần gập khác đang đóng: đặt lại khi mở
                if (c.Top >= at) c.Top += delta;
            }
            for (int i = 0; i < f.Items.Count; i++) { f.Items[i].Top = at + f.Offsets[i]; f.Items[i].Visible = open; }
            f.Open = open;
            if (open) openFolds.Add(f.Key); else openFolds.Remove(f.Key);
            cat.SetOpenGroups(string.Join(",", new List<string>(openFolds).ToArray()));
            FoldText(f);
            p.ResumeLayout();
        }

        // Tìm kiếm trúng một mục đang gập: mở nhóm đó ra trước
        void RevealFold(Control target)
        {
            FoldGroup f;
            if (target != null && foldOf.TryGetValue(target, out f) && !f.Open) SetFold(f, true);
        }

        void Section(Panel p, ref int y, string text, string note = null)
        {
            var sl = AddLabel(p, text.ToUpper(L.Culture), fSmallBold, UI.Sub, X0 + UI.D(2), y);
            sl.Tag = text;  // Tag: tên mục cho tìm kiếm
            lastSection = sl;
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
            if (maxW <= 0) maxW = PageW - 2 * UI.D(20); // mặc định: rộng tối đa bằng thẻ, thiếu chỗ thì xuống dòng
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
    }
}
