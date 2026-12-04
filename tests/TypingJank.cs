// Đo độ giật khi gõ dồn: 20 phím/giây trong 6 giây, mèo vẽ 60 khung/giây, đo thời gian từng khung (OnTick:
// lấy phím, hoạt ảnh, vẽ). Phím được đẩy thẳng vào hàng đợi của mèo (như hook phím làm), không gõ phím thật,
// nên không gõ nhầm vào app khác. Bốn cách bày: mặc định; ảnh phủ bàn phím; + tô màu; + phông chữ riêng.
// Mốc so sánh: sau bản v3.2.0 một khung lúc gõ 20 phím/giây mất khoảng 3,6–4 ms (trước đó 4,6 ms).
// Đạt: khung chậm nhất 95% (p95) dưới 16 ms (một khung ở 60 hình/giây) ở mọi cách bày.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Threading;
using System.Windows.Forms;

static class TypingJank
{
    static Form cat;
    static object cfg;

    // Ảnh thử để phủ lên bàn phím: dải màu + chữ, 1200×420
    static string MakeArt()
    {
        string dir = Path.Combine(Kit.DataDir, "kbart");
        Directory.CreateDirectory(dir);
        string fn = Path.Combine(dir, "test-art.png");
        using (var b = new Bitmap(1200, 420))
        using (var g = Graphics.FromImage(b))
        using (var br = new LinearGradientBrush(new Rectangle(0, 0, 1200, 420), Color.MediumPurple, Color.Orange, 30f))
        {
            g.FillRectangle(br, 0, 0, 1200, 420);
            using (var f = new Font("Segoe UI", 90, FontStyle.Bold)) g.DrawString("MEO GO PHIM", f, Brushes.White, 40, 110);
            b.Save(fn, System.Drawing.Imaging.ImageFormat.Png);
        }
        return "test-art.png";
    }

    static bool Has(string field) { return cfg.GetType().GetField(field, Kit.B) != null; }

    // Một lượt đo: trả về các thời gian khung (ms)
    static List<double> Run(double seconds)
    {
        var ct = cat.GetType();
        var tick = ct.GetMethod("OnTick", Kit.B);
        var post = ct.GetMethod("Post", Kit.B);
        byte evKey = (byte)ct.GetField("EvKey", Kit.B).GetValue(null);
        var clock = (Stopwatch)Kit.Get(cat, "clock");
        int[] keys = { 0x48, 0x45, 0x4C, 0x4C, 0x4F, 0x20, 0x4D, 0x45, 0x4F, 0x20, 0x47, 0x4F, 0x20, 0x50, 0x48, 0x49, 0x4D, 0x0D };
        var times = new List<double>();
        var wall = Stopwatch.StartNew();
        double nextKey = 0; int k = 0;
        while (wall.Elapsed.TotalSeconds < seconds)
        {
            double now = wall.Elapsed.TotalSeconds;
            while (now >= nextKey) { post.Invoke(cat, new object[] { evKey, keys[k++ % keys.Length], 0u }); nextKey += 1.0 / 20; }
            var sw = Stopwatch.StartNew();
            tick.Invoke(cat, new object[] { null, EventArgs.Empty });
            times.Add(sw.Elapsed.TotalMilliseconds);
            Application.DoEvents();
            double wait = 1000.0 / 60 - sw.Elapsed.TotalMilliseconds;
            if (wait > 1) Thread.Sleep((int)wait);
        }
        return times;
    }

    static void Report(string name, List<double> t)
    {
        var s = new List<double>(t); s.Sort();
        if (s.Count == 0) { Kit.Check(false, name + ": không đo được khung nào"); return; }
        double sum = 0; foreach (var x in s) sum += x;
        double med = s[s.Count / 2], p95 = s[(int)(s.Count * 0.95)], max = s[s.Count - 1];
        int over = 0; foreach (var x in s) if (x > 16.7) over++;
        Kit.Info(string.Format("{0,-34} {1} khung · trung bình {2:F1} ms · giữa {3:F1} · p95 {4:F1} · chậm nhất {5:F1} ms · quá 16,7 ms: {6}",
            name, s.Count, sum / s.Count, med, p95, max, over));
        Kit.Check(p95 < 16, name + ": p95 dưới 16 ms (" + p95.ToString("F1") + " ms)");
    }

    [STAThread]
    static int Main(string[] args)
    {
        Kit.Init(args);
        cat = Kit.NewCat();
        cfg = Kit.Cfg(cat);
        cat.Show(); Kit.Pump(300);
        var timer = Kit.Get(cat, "timer"); var stop = timer.GetType().GetMethod("Stop");
        stop.Invoke(timer, null); Kit.Pump(300); stop.Invoke(timer, null);   // tự gọi OnTick theo nhịp của bài đo
        Kit.Set(cfg, "Labels", true);                // tên phím hiện khi gõ (phông chữ có tác dụng)

        Run(1.5);   // làm nóng (JIT, nạp ảnh)
        Report("mặc định", Run(6));

        if (Has("KArt"))
        {
            Kit.Set(cfg, "KArt", MakeArt()); Kit.Set(cfg, "KArtAlpha", 100);
            if (Has("KArtBody")) Kit.Set(cfg, "KArtBody", true);
            Run(1);
            Report("ảnh phủ bàn phím (cả thân)", Run(6));
        }
        else Kit.Info("bản này chưa có ảnh phủ bàn phím: bỏ qua");

        if (Has("Paint"))
        {
            Kit.Set(cfg, "Paint", "cat.fur=FFD1DC;cat.stripe=8E7CC3;kb.keys=FFF2CC;kb.body=3D2B56;kb.label=5B3A8A");
            var rl = cat.GetType().GetMethod("ResolveLook", Kit.B, null, Type.EmptyTypes, null); if (rl != null) try { rl.Invoke(cat, null); } catch { }
            Run(1);
            Report("ảnh phủ + tô màu", Run(6));
        }

        if (Has("FontKey"))
        {
            string fam = "Comic Sans MS";
            foreach (var ff in FontFamily.Families) if (ff.Name == "Comic Sans MS" || ff.Name == "Segoe Print") { fam = ff.Name; break; }
            Kit.Set(cfg, "FontKey", fam); Kit.Set(cfg, "FontCombo", fam); Kit.Set(cfg, "FontBubble", fam);
            var af = cat.GetType().GetMethod("ApplyFonts", Kit.B); if (af != null) try { af.Invoke(cat, null); } catch { }
            Run(1);
            Report("ảnh phủ + tô màu + phông " + fam, Run(6));
        }
        return Kit.Done(cat);
    }
}
