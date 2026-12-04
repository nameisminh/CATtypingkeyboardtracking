// Tô màu từng phím: bấm một phím trong cửa sổ Tô màu chỉ tô phím đó (giữ Shift mới tô cả nhóm),
// màu được lưu và nạp lại, vẽ đúng lên phím đó, "Bỏ màu từng phím" và Hoàn tác chạy đúng.
using System;
using System.Collections;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Windows.Forms;

static class PaintKeys
{
    static Form cat;
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern void keybd_event(byte vk, byte scan, int flags, IntPtr extra);
    static object Call(object o, string m, params object[] a) { return o.GetType().GetMethod(m, Kit.B).Invoke(o, a); }
    static Color Part(string p) { return (Color)Call(cat, "PartColor", p); }
    static bool Same(Color a, Color b) { return a.ToArgb() == b.ToArgb(); }

    // Vẽ bàn phím ra ảnh rồi lấy màu giữa mặt một phím
    static Color Pixel(int vk)
    {
        var kb = Kit.Get(cat, "kb"); var lay = Kit.Get(cat, "layout");
        var desk = Kit.T("Desk");
        var map = (IDictionary)lay.GetType().GetField("Map").GetValue(lay);
        var cap = map[vk];
        float cx = (float)cap.GetType().GetProperty("CX").GetValue(cap, null);
        float y = (float)cap.GetType().GetField("Y").GetValue(cap), h = (float)cap.GetType().GetField("H").GetValue(cap);
        desk.GetMethod("Use", Kit.B).Invoke(null, new[] { lay });
        var cacheF = desk.GetField("CacheKeyboard", Kit.B);
        object old = cacheF.GetValue(null);
        cacheF.SetValue(null, false);
        using (var bmp = new Bitmap(600, 400))
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.Black);
            desk.GetMethod("Paint", Kit.B).Invoke(null, new object[] { g, kb, lay, 0f, 0f, 0f, 0f, 0f, 0f });
            cacheF.SetValue(null, old);
            return bmp.GetPixel((int)cx, (int)(y + h * 0.3f));
        }
    }

    [STAThread]
    static int Main(string[] args)
    {
        Kit.Init(args);
        cat = Kit.NewCat();
        var cfg = Kit.Cfg(cat);
        Color red = Color.FromArgb(255, 230, 30, 60);
        Color capBefore = Part("kb.keys"), sBefore = Pixel(0x53);

        // ---- 1. Tô riêng phím A ----
        Call(cat, "SetPaint", "kb.k.65", red);
        Kit.Check(((string)Kit.Get(cfg, "Paint")).Contains("kb.k.65=E61E3C"), "lưu vào thiết lập: kb.k.65=E61E3C (" + Kit.Get(cfg, "Paint") + ")");
        Kit.Check(Same(Part("kb.k.65"), red), "phím A mang màu đỏ");
        Kit.Check(Same(Part("kb.keys"), capBefore), "màu mặt phím chung không đổi");
        Kit.Check(Same(Part("kb.k.83"), capBefore), "phím S vẫn màu cũ");
        Color pa = Pixel(0x41), ps = Pixel(0x53);
        Kit.Info("điểm ảnh giữa phím A: " + pa + " · phím S: " + ps);
        Kit.Check(pa.R > 180 && pa.G < 90 && pa.B < 110, "vẽ ra: phím A đỏ");
        Kit.Check(Same(ps, sBefore), "vẽ ra: phím S không đổi");

        // ---- 2. Nạp lại từ chuỗi đã lưu ----
        var parse = Kit.T("SkinPaint").GetMethod("Parse", Kit.B);
        var d = (IDictionary)parse.Invoke(null, new object[] { Kit.Get(cfg, "Paint") });
        Kit.Check(d.Contains("kb.k.65"), "đọc lại thiết lập: còn màu riêng của phím A");

        // ---- 3. Cửa sổ Tô màu: bấm vào phím A ----
        Kit.T("PaintForm").GetMethod("Open", Kit.B).Invoke(null, new object[] { cat, null });
        Kit.Pump(500);
        Form pf = null; foreach (Form f in Application.OpenForms) if (f.GetType().Name == "PaintForm") pf = f;
        Kit.Check(pf != null, "mở cửa sổ Tô màu");
        if (pf != null)
        {
            var stage = (Control)Kit.Get(pf, "stage");
            var box = (Rectangle)stage.GetType().GetProperty("Box", Kit.B).GetValue(stage, null);
            var lay = Kit.Get(cat, "layout");
            var cap = ((IDictionary)lay.GetType().GetField("Map").GetValue(lay))[0x46];   // phím F
            var pt = new[] { new PointF((float)cap.GetType().GetProperty("CX").GetValue(cap, null), (float)cap.GetType().GetField("Y").GetValue(cap) + 2) };
            using (var m = (Matrix)pf.GetType().GetMethod("SceneToScreen", Kit.B).Invoke(pf, new object[] { box })) m.TransformPoints(pt);
            var p = Point.Round(pt[0]);
            string hit = (string)Call(pf, "HitTest", box, p);
            Kit.Check(hit == "kb.k.70", "bấm vào phím F: chỉ chọn phím F (" + hit + ")");
            Kit.ClickAt(stage, p);
            Kit.Check(((string)Kit.Get(cfg, "Paint")).Contains("kb.k.70="), "bấm chuột thật vào phím F: F được tô riêng");
            Kit.Check(Same(Part("kb.keys"), capBefore), "các phím khác không bị tô theo");

            // ---- 3a. Giữ Shift + bấm: tô cả nhóm mặt phím, không tô riêng phím đó ----
            {
                var capG = ((IDictionary)lay.GetType().GetField("Map").GetValue(lay))[0x47];   // phím G
                var pg = new[] { new PointF((float)capG.GetType().GetProperty("CX").GetValue(capG, null), (float)capG.GetType().GetField("Y").GetValue(capG) + 2) };
                using (var m = (Matrix)pf.GetType().GetMethod("SceneToScreen", Kit.B).Invoke(pf, new object[] { box })) m.TransformPoints(pg);
                pf.Activate(); Kit.Pump(200);
                keybd_event(0x10, 0, 0, IntPtr.Zero);   // Shift xuống (phím thật, chỉ Shift)
                try
                {
                    Kit.Pump(80);
                    var gp = Point.Round(pg[0]);   // gửi thẳng cú bấm vào khung vẽ (không dời chuột thật), Shift là phím thật
                    stage.GetType().GetMethod("OnMouseDown", Kit.B).Invoke(stage, new object[] { new MouseEventArgs(MouseButtons.Left, 1, gp.X, gp.Y, 0) });
                }
                finally { keybd_event(0x10, 0, 2, IntPtr.Zero); Kit.Pump(80); }   // luôn nhả Shift
                string pst = (string)Kit.Get(cfg, "Paint");
                Kit.Check(pst.Contains("kb.keys=") && !pst.Contains("kb.k.71="), "giữ Shift + bấm phím G: tô cả nhóm mặt phím (" + pst + ")");
                Call(pf, "Undo");
                Kit.Check(Same(Part("kb.keys"), capBefore), "hoàn tác: mặt phím về màu cũ");
            }

            // ---- 3b. Tắt mèo: phím mèo đang nằm lên tô được ----
            {
                string under = null; Point up = Point.Empty;
                var keys = (IList)lay.GetType().GetField("Keys").GetValue(lay);
                foreach (var kc in keys)
                {
                    var q = new[] { new PointF((float)kc.GetType().GetProperty("CX").GetValue(kc, null), (float)kc.GetType().GetField("Y").GetValue(kc) + 2) };
                    using (var m = (Matrix)pf.GetType().GetMethod("SceneToScreen", Kit.B).Invoke(pf, new object[] { box })) m.TransformPoints(q);
                    var qp = Point.Round(q[0]);
                    string h = (string)Call(pf, "HitTest", box, qp);
                    if (h != null && h.StartsWith("cat.")) { under = h; up = qp; break; }
                }
                Kit.Check(under != null, "có phím bị mèo nằm đè (bấm vào ra \"" + under + "\")");
                Func<string, string> snap = delegate(string nm) {
                    string fn = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "meogophim-paint-" + nm + ".png");
                    using (var bmp = new Bitmap(pf.Width, pf.Height)) using (var g = Graphics.FromImage(bmp)) { g.CopyFromScreen(pf.Location, Point.Empty, pf.Size); bmp.Save(fn); }
                    return fn; };
                pf.Activate(); Kit.Pump(300);
                Kit.Info("ảnh có mèo: " + snap("cat-on"));
                var chip = (Control)Kit.Get(pf, "catChip");
                Kit.Click(chip); Kit.Pump(300);
                Kit.Check(!(bool)pf.GetType().GetProperty("ShowCat").GetValue(pf, null), "bấm \"Hiện mèo\": tắt mèo");
                Kit.Info("ảnh tắt mèo: " + snap("cat-off"));
                if (under != null)
                {
                    string h2 = (string)Call(pf, "HitTest", box, up);
                    Kit.Check(h2 != null && h2.StartsWith("kb.k."), "tắt mèo: cùng chỗ đó giờ bấm trúng phím (" + h2 + ")");
                }
                Kit.Click(chip); Kit.Pump(200);
                Kit.Check((bool)pf.GetType().GetProperty("ShowCat").GetValue(pf, null), "bấm lại: mèo hiện lại");
            }

            // ---- 4. Bỏ màu từng phím, rồi Hoàn tác ----
            Call(pf, "ClearKeyPaint");
            string after = (string)Kit.Get(cfg, "Paint");
            Kit.Check(!after.Contains("kb.k."), "Bỏ màu từng phím: hết màu riêng (" + after + ")");
            Call(pf, "Undo");
            Kit.Check(((string)Kit.Get(cfg, "Paint")).Contains("kb.k.65") && ((string)Kit.Get(cfg, "Paint")).Contains("kb.k.70"), "Hoàn tác: màu riêng của A và F quay lại");
            pf.Close(); Kit.Pump(200);
        }
        return Kit.Done(cat);
    }
}
