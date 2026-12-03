// Ghi chú cập nhật: đọc CHANGELOG.md (nhúng trong exe) và ghi chú của bản phát hành trên GitHub,
// hiện trong cửa sổ "Có gì mới" (trước khi cập nhật, ngay sau khi cập nhật, hoặc xem lại toàn bộ lịch sử).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace MeoGoPhim
{
    static class Notes
    {
        public class Entry
        {
            public string Ver = "", Date = "";
            public Version V;
            public readonly List<string> Lines = new List<string>();
        }

        // Toàn bộ lịch sử trong CHANGELOG.md, theo ngôn ngữ đang dùng, bản mới nhất trước
        public static List<Entry> History()
        {
            try
            {
                using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("CHANGELOG.md"))
                {
                    if (s == null) return new List<Entry>();
                    using (var r = new StreamReader(s, Encoding.UTF8)) return Parse(r.ReadToEnd(), L.En);
                }
            }
            catch { return new List<Entry>(); }
        }

        // Các bản mới hơn "from" tới "to" (dùng sau khi cập nhật)
        public static List<Entry> Between(Version from, Version to)
        {
            var list = new List<Entry>();
            foreach (var e in History())
                if (e.V != null && e.V <= to && (from == null ? e.V == to : e.V > from)) list.Add(e);
            return list;
        }

        // Định dạng CHANGELOG: "## v1.2.3 · ngày", rồi "### Tiếng Việt" / "### English", rồi các dòng "- ..."
        public static List<Entry> Parse(string text, bool en)
        {
            var list = new List<Entry>();
            Entry cur = null;
            int sec = 0; // 0 chưa vào phần ngôn ngữ, 1 tiếng Việt, 2 tiếng Anh
            foreach (string raw in (text ?? "").Replace("\r", "").Split('\n'))
            {
                string line = raw.TrimEnd();
                if (line.StartsWith("## "))
                {
                    string h = line.Substring(3).Trim();
                    cur = new Entry();
                    int dot = h.IndexOf('·');
                    cur.Ver = (dot > 0 ? h.Substring(0, dot) : h).Trim();
                    string date = dot > 0 ? h.Substring(dot + 1).Trim() : "";
                    int sl = date.IndexOf(" / ", StringComparison.Ordinal);   // "gộp trong v3.1.0 / included in v3.1.0"
                    if (sl > 0) date = en ? date.Substring(sl + 3) : date.Substring(0, sl);
                    cur.Date = date;
                    cur.V = Updater.Parse(cur.Ver);
                    list.Add(cur); sec = 0;
                    continue;
                }
                if (cur == null) continue;
                if (line.StartsWith("### ")) { sec = line.IndexOf("English", StringComparison.OrdinalIgnoreCase) >= 0 ? 2 : 1; continue; }
                if (line.Trim().Length == 0 || sec == 0) continue;
                if ((sec == 2) == en) cur.Lines.Add(line.Trim());
            }
            return list;
        }

        // Ghi chú của bản trên GitHub. Hiểu cả kiểu CHANGELOG ("### English") lẫn kiểu cũ (tiếng Việt, "---", tiếng Anh).
        public static List<Entry> FromRelease(Updater.Info info, bool en)
        {
            string body = info == null ? "" : (info.Notes ?? "").Replace("\r", "");
            string ver = info != null && info.Ver != null ? "v" + info.Ver : "";
            if (body.IndexOf("\n### ", StringComparison.Ordinal) >= 0 || body.StartsWith("### "))
            {
                var parsed = Parse("## " + ver + "\n" + body, en);
                if (parsed.Count > 0 && parsed[0].Lines.Count > 0) return parsed;
            }
            var e = new Entry { Ver = ver, V = info == null ? null : info.Ver };
            string part = body;
            int cut = body.IndexOf("\n---", StringComparison.Ordinal);
            if (cut >= 0) part = en ? body.Substring(cut + 4) : body.Substring(0, cut);
            foreach (string raw in part.Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("![") || line.StartsWith("#") || line == "---") continue;
                if (line.StartsWith("**Tải") || line.StartsWith("**Download") || line.StartsWith("Made by")) continue;
                e.Lines.Add(line);
            }
            var list = new List<Entry>();
            if (e.Lines.Count > 0) list.Add(e);
            return list;
        }

        // ---------- RTF cho ô chữ ----------
        static string Esc(string s)
        {
            var sb = new StringBuilder();
            foreach (char ch in s)
            {
                if (ch == '\\' || ch == '{' || ch == '}') sb.Append('\\').Append(ch);
                else if (ch < 128) sb.Append(ch);
                else sb.Append("\\u").Append((int)(short)ch).Append('?');
            }
            return sb.ToString();
        }
        // **đậm** trong một dòng; bỏ dấu ` của mã
        static string Inline(string s)
        {
            s = s.Replace("`", "");
            var sb = new StringBuilder();
            bool bold = false;
            int i = 0;
            while (i < s.Length)
            {
                int j = s.IndexOf("**", i, StringComparison.Ordinal);
                if (j < 0) { sb.Append(Esc(s.Substring(i))); break; }
                sb.Append(Esc(s.Substring(i, j - i)));
                bold = !bold; sb.Append(bold ? "\\b " : "\\b0 ");
                i = j + 2;
            }
            if (bold) sb.Append("\\b0 ");
            return sb.ToString();
        }
        static string Rgb(Color c) { return "\\red" + c.R + "\\green" + c.G + "\\blue" + c.B + ";"; }

        public static string ToRtf(List<Entry> entries, bool headings)
        {
            var sb = new StringBuilder();
            sb.Append("{\\rtf1\\ansi\\deff0{\\fonttbl{\\f0\\fnil Segoe UI;}}");
            sb.Append("{\\colortbl ;").Append(Rgb(UI.Text)).Append(Rgb(UI.Sub)).Append(Rgb(UI.Accent)).Append("}");
            sb.Append("\\viewkind4\\uc1\\f0");
            bool first = true;
            foreach (var e in entries)
            {
                if (headings)
                {
                    sb.Append("\\pard\\sb").Append(first ? 0 : 280).Append("\\sa80\\cf3\\b\\fs26 ").Append(Esc(e.Ver)).Append("\\b0");
                    if (e.Date.Length > 0) sb.Append("\\cf2\\fs18   ").Append(Esc(e.Date));
                    sb.Append("\\par");
                }
                first = false;
                foreach (string line in e.Lines)
                {
                    if (line.StartsWith("- ") || line.StartsWith("* "))
                        sb.Append("\\pard\\fi-260\\li300\\tx300\\sa70\\cf1\\fs20 \\bullet\\tab ").Append(Inline(line.Substring(2))).Append("\\par");
                    else
                        sb.Append("\\pard\\sa90\\cf1\\fs20 ").Append(Inline(line)).Append("\\par");
                }
            }
            sb.Append("}");
            return sb.ToString();
        }
    }

    // Cửa sổ "Có gì mới": tiêu đề, dòng phụ, nội dung cuộn được, 1-2 nút ở dưới
    class NotesForm : Form
    {
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int val, int size);
        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] static extern int SetWindowTheme(IntPtr h, string app, string id);

        readonly RichTextBox box;
        readonly ThinBar bar;
        readonly Font fTitle, fSub, fBtn;

        // primary = null: chỉ có nút Đóng. Bấm nút chính → DialogResult.OK
        public NotesForm(string title, string subtitle, List<Notes.Entry> entries, bool headings, string primary, string secondary, Icon icon)
        {
            Text = title;
            if (icon != null) Icon = icon;
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.Sizable; MaximizeBox = false; MinimizeBox = false;
            ShowInTaskbar = true; KeyPreview = true;
            BackColor = UI.Bg; ForeColor = UI.Text;
            ClientSize = new Size(UI.D(560), UI.D(600));
            MinimumSize = new Size(UI.D(420), UI.D(380));
            fTitle = UI.Display(15f); fSub = UI.Body(9.5f); fBtn = UI.Body(9.5f);

            int pad = UI.D(22);
            var lt = new Label { Text = title, Font = fTitle, ForeColor = UI.Text, AutoSize = true, Location = new Point(pad, UI.D(18)), BackColor = Color.Transparent };
            Controls.Add(lt);
            var ls = new Label { Text = subtitle ?? "", Font = fSub, ForeColor = UI.Sub, AutoSize = false, Location = new Point(pad, lt.Bottom + UI.D(4)),
                Size = new Size(ClientSize.Width - pad * 2, UI.D(40)), BackColor = Color.Transparent, Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top };
            using (var g = CreateGraphics())
                ls.Height = Math.Max(UI.D(18), TextRenderer.MeasureText(g, ls.Text, fSub, new Size(ls.Width, 1000), TextFormatFlags.WordBreak).Height + UI.D(2));
            if (ls.Text.Length == 0) ls.Height = 0;
            Controls.Add(ls);

            int top = ls.Bottom + UI.D(14), btnH = UI.D(32), bottom = UI.D(16);
            var card = new Panel { BackColor = UI.Card, Location = new Point(pad, top), Size = new Size(ClientSize.Width - pad * 2, ClientSize.Height - top - btnH - bottom * 2),
                Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top | AnchorStyles.Bottom };
            Controls.Add(card);
            // Thanh cuộn của RichTextBox không theo giao diện tối: đẩy nó ra ngoài mép thẻ (bị che), vẽ thanh cuộn mảnh riêng
            box = new RichTextBox { BorderStyle = BorderStyle.None, ReadOnly = true, BackColor = UI.Card, ForeColor = UI.Text,
                ScrollBars = RichTextBoxScrollBars.ForcedVertical, DetectUrls = false, TabStop = false, Cursor = Cursors.Default };
            card.Controls.Add(box);
            bar = new ThinBar(box) { BackColor = UI.Card };
            card.Controls.Add(bar);
            bar.BringToFront();
            EventHandler layout = delegate
            {
                int l = UI.D(16), t = UI.D(14), b = UI.D(10), sbw = SystemInformation.VerticalScrollBarWidth;
                box.Bounds = new Rectangle(l, t, card.ClientSize.Width - l + sbw, Math.Max(10, card.ClientSize.Height - t - b));
                box.RightMargin = Math.Max(50, card.ClientSize.Width - l - UI.D(22));
                bar.Bounds = new Rectangle(card.ClientSize.Width - UI.D(12), t, UI.D(8), box.Height);
                bar.Sync();
            };
            card.Resize += layout;
            if (entries == null || entries.Count == 0)
                box.Text = L.T("Bản này chưa có ghi chú.", "No notes for this version.");
            else
                box.Rtf = Notes.ToRtf(entries, headings);
            layout(null, EventArgs.Empty);
            box.VScroll += delegate { bar.Sync(); };

            var right = ClientSize.Width - pad;
            Chip main = null, other;
            if (primary != null)
            {
                main = new Chip(primary, fBtn) { Selected = true };
                main.Location = new Point(right - main.Width, ClientSize.Height - bottom - btnH);
                main.Anchor = AnchorStyles.Right | AnchorStyles.Bottom;
                main.Click += delegate { DialogResult = DialogResult.OK; Close(); };
                Controls.Add(main);
                right = main.Left - UI.D(10);
            }
            other = new Chip(secondary ?? L.T("Đóng", "Close"), fBtn);
            other.Location = new Point(right - other.Width, ClientSize.Height - bottom - btnH);
            other.Anchor = AnchorStyles.Right | AnchorStyles.Bottom;
            other.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(other);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            int on = UI.Light ? 0 : 1; // thanh tiêu đề tối / sáng theo giao diện
            try { if (DwmSetWindowAttribute(Handle, 20, ref on, 4) != 0) DwmSetWindowAttribute(Handle, 19, ref on, 4); } catch { }
            try { SetWindowTheme(box.Handle, UI.Light ? "Explorer" : "DarkMode_CFD", null); } catch { }
        }
        protected override void OnShown(EventArgs e) { base.OnShown(e); box.SelectionStart = 0; box.ScrollToCaret(); ActiveControl = null; bar.Sync(); }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Escape) { DialogResult = DialogResult.Cancel; Close(); e.Handled = true; } base.OnKeyDown(e); }
        protected override void Dispose(bool disposing) { if (disposing) { fTitle.Dispose(); fSub.Dispose(); fBtn.Dispose(); } base.Dispose(disposing); }
    }

    // Thanh cuộn mảnh theo màu giao diện, điều khiển RichTextBox (kéo được, bấm vào rãnh để nhảy tới)
    class ThinBar : Control
    {
        [StructLayout(LayoutKind.Sequential)]
        struct SCROLLINFO { public int cbSize, fMask, nMin, nMax, nPage, nPos, nTrackPos; }
        [StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }
        [DllImport("user32.dll")] static extern bool GetScrollInfo(IntPtr h, int bar, ref SCROLLINFO si);
        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, ref POINT p);

        readonly RichTextBox box;
        int min, max, page, pos;
        bool hot, drag; int dragY, dragPos;

        public ThinBar(RichTextBox box)
        {
            this.box = box;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Default;
        }

        public void Sync()
        {
            if (!box.IsHandleCreated) return;
            var si = new SCROLLINFO { cbSize = Marshal.SizeOf(typeof(SCROLLINFO)), fMask = 0x17 /* SIF_ALL */ };
            if (!GetScrollInfo(box.Handle, 1, ref si)) { page = 0; Invalidate(); return; }
            min = si.nMin; max = si.nMax; page = si.nPage; pos = si.nPos;
            Visible = page > 0 && max - min + 1 > page;
            Invalidate();
        }

        Rectangle Thumb()
        {
            int range = Math.Max(1, max - min + 1);
            int h = Math.Max(UI.D(28), (int)((long)Height * page / range));
            int travel = Math.Max(1, range - page);
            int y = (int)((long)(Height - h) * (pos - min) / travel);
            return new Rectangle(0, y, Width, h);
        }

        void ScrollTo(int p)
        {
            p = Math.Max(min, Math.Min(max - page + 1, p));
            var pt = new POINT { X = 0, Y = p };
            SendMessage(box.Handle, 0x4DE /* EM_SETSCROLLPOS */, IntPtr.Zero, ref pt);
            Sync();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            var t = Thumb();
            if (t.Contains(e.Location)) { drag = true; dragY = e.Y; dragPos = pos; Capture = true; }
            else ScrollTo(pos + (e.Y < t.Y ? -page : page));
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (drag)
            {
                var t = Thumb();
                int range = Math.Max(1, max - min + 1 - page);
                ScrollTo(dragPos + (int)((long)(e.Y - dragY) * range / Math.Max(1, Height - t.Height)));
            }
        }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); drag = false; Capture = false; Invalidate(); }
        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hot = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hot = false; Invalidate(); }
        protected override void OnMouseWheel(MouseEventArgs e) { base.OnMouseWheel(e); ScrollTo(pos - e.Delta / 120 * Math.Max(1, page / 8)); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            UI.Prep(g);
            var t = Thumb();
            float w = hot || drag ? Width - 1 : Width * 0.5f, x = Width - w - 0.5f;
            using (var p = Gfx.RR(x, t.Y + 1, w, t.Height - 2, w / 2))
            using (var b = new SolidBrush(drag ? UI.Accent : hot ? UI.Sub : UI.Border)) g.FillPath(b, p);
        }
    }
}
