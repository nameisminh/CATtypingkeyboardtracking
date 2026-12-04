// Đo thời gian mở bảng chọn có ảnh: từ lúc bấm thanh tới lúc mọi ô của trang đầu đã có ảnh.
// Bảng loại mèo (trang Mèo) và bảng mẫu bàn phím (trang Bàn phím). Không cần chuột thật.
// Đạt: dưới 1,5 giây mỗi bảng, và chỉ vẽ ảnh cho ô của trang đang xem (không vẽ cả bảng).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows.Forms;

static class PickerSpeed
{
    [STAThread]
    static int Main(string[] args)
    {
        Kit.Init(args);
        var cat = Kit.NewCat();
        Form sf = null;
        foreach (var page in new[] { 1, 3 })   // 1 = Mèo, 3 = Bàn phím & chuột
        {
            if (sf != null) sf.Close();
            sf = Kit.OpenSettings(cat, page);
            var bar = Kit.TileBar(sf);
            if (bar == null) { Kit.Check(false, "trang " + page + ": tìm thấy thanh chọn có ảnh"); continue; }
            string name = page == 1 ? "bảng loại mèo" : "bảng bàn phím";
            var times = new List<double>();
            int drawn = 0, total = 0, perPage = 0;
            for (int run = 0; run < 3; run++)
            {
                var sw = Stopwatch.StartNew();
                Kit.Invoke(bar);
                var pop = Kit.Popup();
                if (run == 0) Kit.Info(name + ": dựng + hiện bảng (chưa có ảnh) " + sw.ElapsedMilliseconds + " ms");
                // chờ tới khi mọi ô đang hiện đều đã có ảnh (và đã được vẽ ra)
                while (sw.ElapsedMilliseconds < 15000)
                {
                    Application.DoEvents();
                    pop = pop ?? Kit.Popup();
                    if (pop == null) continue;
                    var vis = Kit.Visible(pop, "PickTile");
                    if (vis.Count > 0 && vis.TrueForAll(delegate(Control t) { return Kit.Get(t, "img") != null; })) break;
                }
                Application.DoEvents();
                times.Add(sw.Elapsed.TotalMilliseconds);
                if (pop != null)
                {
                    var all = Kit.All(pop, "PickTile");
                    total = all.Count; perPage = Kit.Visible(pop, "PickTile").Count; drawn = 0;
                    foreach (var t in all) if (Kit.Get(t, "img") != null) drawn++;
                    pop.Close(); Kit.Pump(450);   // bảng bỏ qua cú bấm trong 300 ms sau khi đóng
                }
            }
            var order = new List<double>(times); times.Sort();
            double med = times[times.Count / 2];
            Kit.Info(string.Format("{0}: {1} ô, mỗi trang {2} ô; mở tới khi trang đầu đủ ảnh: lần 1 {3:F0}, lần 2 {4:F0}, lần 3 {5:F0} ms (giữa {6:F0} ms)",
                name, total, perPage, order[0], order[1], order[2], med));
            Kit.Check(med < 1500, name + ": mở trong dưới 1500 ms (" + med.ToString("F0") + " ms)");
            Kit.Check(drawn <= perPage, name + ": chỉ vẽ ảnh ô của trang đang xem (" + drawn + " / " + total + " ô có ảnh)");
        }
        return Kit.Done(sf, cat);
    }
}
