// Cửa sổ Tô màu: kéo chuột qua nhiều phím tô liền (một lần Hoàn tác), Ctrl + bấm tô cả hàng,
// nút tô theo nhóm (chữ cái / số / phím F / phím khác), chuyển màu ngang bàn phím. Chụp ảnh để xem.
using System;
using System.Collections;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

static class PaintMany
{
    static object Call(object o, string m, params object[] a) { return o.GetType().GetMethod(m, Kit.B).Invoke(o, a); }
    static int KeyCount(string paint) { int n = 0, i = 0; while ((i = paint.IndexOf("kb.k.", i)) >= 0) { n++; i += 5; } return n; }

    [STAThread]
    static int Main(string[] args)
    {
        Kit.Init(args);
        var cat = Kit.NewCat();
        var cfg = Kit.Cfg(cat);
        Kit.T("PaintForm").GetMethod("Open", Kit.B).Invoke(null, new object[] { cat, null });
        Kit.Pump(500);
        Form pf = null; foreach (Form f in Application.OpenForms) if (f.GetType().Name == "PaintForm") pf = f;
        Kit.Check(pf != null, "mở cửa sổ Tô màu");
        if (pf == null) return Kit.Done(cat);
        Call(pf, "SetShowCat", false);
        var stage = (Control)Kit.Get(pf, "stage");
        var box = (Rectangle)stage.GetType().GetProperty("Box", Kit.B).GetValue(stage, null);
        var lay = Kit.Get(cat, "layout");
        var map = (IDictionary)lay.GetType().GetField("Map").GetValue(lay);
        Func<int, Point> at = delegate(int vk) {
            var cap = map[vk];
            var pt = new[] { new PointF((float)cap.GetType().GetProperty("CX").GetValue(cap, null), (float)cap.GetType().GetField("Y").GetValue(cap) + 2) };
            using (var m = (Matrix)pf.GetType().GetMethod("SceneToScreen", Kit.B).Invoke(pf, new object[] { box })) m.TransformPoints(pt);
            return Point.Round(pt[0]); };
        var down = stage.GetType().GetMethod("OnMouseDown", Kit.B); var move = stage.GetType().GetMethod("OnMouseMove", Kit.B); var up = stage.GetType().GetMethod("OnMouseUp", Kit.B);
        Func<Point, MouseButtons, MouseEventArgs> ev = delegate(Point p, MouseButtons b) { return new MouseEventArgs(b, 1, p.X, p.Y, 0); };
        int undo0 = (int)pf.GetType().GetProperty("UndoCount").GetValue(pf, null);

        // ---- 1. Kéo từ Q qua W, E, R ----
        var q = at(0x51); var r = at(0x52);
        down.Invoke(stage, new object[] { ev(q, MouseButtons.Left) });
        for (int i = 1; i <= 12; i++) move.Invoke(stage, new object[] { ev(new Point(q.X + (r.X - q.X) * i / 12, q.Y), MouseButtons.Left) });
        up.Invoke(stage, new object[] { ev(r, MouseButtons.Left) });
        move.Invoke(stage, new object[] { ev(at(0x59), MouseButtons.None) });   // thả chuột rồi rê qua Y: không tô
        string p1 = (string)Kit.Get(cfg, "Paint");
        Kit.Check(p1.Contains("kb.k.81=") && p1.Contains("kb.k.87=") && p1.Contains("kb.k.69=") && p1.Contains("kb.k.82="), "kéo Q → R: tô Q, W, E, R");
        Kit.Check(!p1.Contains("kb.k.84=") && !p1.Contains("kb.k.89="), "không tô T, Y (đã thả chuột)");
        int undo1 = (int)pf.GetType().GetProperty("UndoCount").GetValue(pf, null);
        Kit.Check(undo1 == undo0 + 1, "cả nét kéo là một lần Hoàn tác (" + (undo1 - undo0) + ")");
        Call(pf, "Undo");
        Kit.Check(KeyCount((string)Kit.Get(cfg, "Paint")) == 0, "Hoàn tác: bỏ cả nét");

        // ---- 2. Ctrl + bấm: cả hàng ----
        int n = (int)Call(pf, "PaintRow", 0x41);
        Kit.Info("hàng chứa A: " + n + " phím");
        string p2 = (string)Kit.Get(cfg, "Paint");
        Kit.Check(n >= 10 && p2.Contains("kb.k.65=") && p2.Contains("kb.k.76=") && !p2.Contains("kb.k.81="), "cả hàng A … L, không tô hàng Q");
        Call(pf, "Undo");

        // ---- 3. Nhóm phím ----
        int letters = (int)Call(pf, "PaintCluster", 0);
        string p3 = (string)Kit.Get(cfg, "Paint");
        Kit.Check(letters == 26, "nhóm chữ cái: 26 phím (" + letters + ")");
        Kit.Check(!p3.Contains("kb.k.49=") && !p3.Contains("kb.k.13="), "không tô số 1, Enter");
        Call(pf, "Undo");
        int other = (int)Call(pf, "PaintCluster", 3);
        Kit.Check(other > 10 && ((string)Kit.Get(cfg, "Paint")).Contains("kb.k.13="), "nhóm phím khác: có Enter (" + other + " phím)");
        Call(pf, "Undo");

        // ---- 4. Chuyển màu ----
        Color ca = Color.FromArgb(255, 255, 0, 0), cb = Color.FromArgb(255, 0, 0, 255);
        int all = (int)Call(pf, "PaintGradient", ca, cb);
        Color cq = (Color)Call(cat, "PartColor", "kb.k.81"), cp = (Color)Call(cat, "PartColor", "kb.k.80");
        Kit.Info("chuyển màu " + all + " phím · Q " + cq + " · P " + cp);
        Kit.Check(cq.R > cq.B && cp.B > cp.R, "Q nghiêng đỏ (bên trái), P nghiêng xanh (bên phải)");
        pf.Activate(); Kit.Pump(400);
        string shot = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "meogophim-paint-gradient.png");
        using (var bmp = new Bitmap(pf.Width, pf.Height)) using (var g = Graphics.FromImage(bmp)) { g.CopyFromScreen(pf.Location, Point.Empty, pf.Size); bmp.Save(shot); }
        Kit.Info("ảnh: " + shot);
        Call(pf, "Undo");
        Kit.Check(KeyCount((string)Kit.Get(cfg, "Paint")) == 0, "Hoàn tác: bỏ chuyển màu");
        var chips = (IList)Kit.Get(pf, "clusterChips");
        Kit.Check(chips.Count == 4, "có 4 nút nhóm phím");
        { var side = (ScrollableControl)Kit.Get(pf, "side"); side.ScrollControlIntoView((Control)chips[0]); side.AutoScrollPosition = new Point(0, -side.AutoScrollPosition.Y + 120); Kit.Pump(300);
          string s2 = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "meogophim-paint-side.png");
          using (var bmp = new Bitmap(pf.Width, pf.Height)) using (var g = Graphics.FromImage(bmp)) { g.CopyFromScreen(pf.Location, Point.Empty, pf.Size); bmp.Save(s2); } Kit.Info("ảnh cột phải: " + s2); }
        return Kit.Done(pf, cat);
    }
}
