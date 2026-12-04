// Tuỳ chọn khung hình/giây: mèo có thật sự chạy đủ nhịp đã chọn không, và tốn bao nhiêu CPU khi gõ / khi rảnh.
// Gõ 12 phím/giây bằng cách đẩy phím vào hàng đợi của mèo (không gõ phím thật), đếm nhịp và đo CPU của tiến trình.
// Đạt: khi gõ, nhịp đo được ít nhất 85% mức chọn; khi rảnh (từ 90 trở lên) chưa tới nửa mức chọn; rảnh mà gõ thì dậy dưới 15 ms.
// Đừng rê chuột khi chạy: mèo nhìn theo chuột thật nên lúc "rảnh" sẽ chạy đủ nhịp.
using System;
using System.Diagnostics;
using System.Windows.Forms;

static class FrameRate
{
    static Form cat;
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern uint MsgWaitForMultipleObjectsEx(uint n, IntPtr h, uint ms, uint mask, uint flags);

    // Đo trong `secs` giây: số nhịp OnTick, số lần vẽ, % CPU (một nhân = 100%)
    static bool mouseMoved;   // chuột thật di chuyển trong lúc đo: mèo nhìn theo nên không "rảnh"
    static void Measure(string name, int fps, bool typing, double secs, out double ticksPerSec)
    {
        var ct = cat.GetType();
        var post = ct.GetMethod("Post", Kit.B);
        byte evKey = (byte)ct.GetField("EvKey", Kit.B).GetValue(null);
        int[] keys = { 0x48, 0x45, 0x4C, 0x4F, 0x20, 0x4D, 0x45, 0x4F };
        var me = Process.GetCurrentProcess();
        Kit.Pump(typing ? 500 : 6000);   // rảnh: đợi hoạt ảnh sau khi gõ tắt; đo xong trước giây thứ 10 (buổi tối mèo buồn ngủ, gật gù sau 10 giây)
        int f0 = (int)Kit.Get(cat, "frameNo");
        me.Refresh(); var cpu0 = me.TotalProcessorTime;
        var wall = Stopwatch.StartNew();
        double nextKey = 0; int k = 0;
        var cur0 = Cursor.Position; mouseMoved = false;
        while (wall.Elapsed.TotalSeconds < secs)
        {
            if (typing && wall.Elapsed.TotalSeconds >= nextKey) { post.Invoke(cat, new object[] { evKey, keys[k++ % keys.Length], 0u }); nextKey += 1.0 / 12; }
            Application.DoEvents();
            if (Cursor.Position != cur0) mouseMoved = true;
            MsgWaitForMultipleObjectsEx(0, IntPtr.Zero, 2, 0x04FF, 0x4);   // chờ như vòng tin nhắn thật: có tin là dậy ngay
        }
        double s = wall.Elapsed.TotalSeconds;
        me.Refresh();
        double cpu = (me.TotalProcessorTime - cpu0).TotalSeconds / s * 100;
        int f1 = (int)Kit.Get(cat, "frameNo");
        ticksPerSec = (f1 - f0) / s;
        Kit.Info(string.Format("{0,-22} nhịp đo được {1,6:F1}/giây · CPU {2,5:F1}% một nhân", name, ticksPerSec, cpu));
    }

    // Mèo đang chạy nhịp rảnh: gõ một phím thì bao lâu sau có nhịp mới
    static double WakeMs()
    {
        var ct = cat.GetType();
        byte evKey = (byte)ct.GetField("EvKey", Kit.B).GetValue(null);
        int f0 = (int)Kit.Get(cat, "frameNo");
        var sw = Stopwatch.StartNew();
        ct.GetMethod("Post", Kit.B).Invoke(cat, new object[] { evKey, 0x41, 0u });
        while ((int)Kit.Get(cat, "frameNo") == f0 && sw.ElapsedMilliseconds < 500) Application.DoEvents();
        double ms = sw.Elapsed.TotalMilliseconds;
        Kit.Info("  đánh thức sau " + ms.ToString("F1") + " ms");
        return ms;
    }

    [STAThread]
    static int Main(string[] args)
    {
        Kit.Init(args);
        cat = Kit.NewCat();
        cat.Show(); Kit.Pump(500);
        cat.GetType().GetMethod("Unhook", Kit.B).Invoke(cat, null);   // bỏ hook phím/chuột thật: chỉ phím của bài đo mới tính
        var setFps = cat.GetType().GetMethod("SetFps");
        int hz = (int)cat.GetType().GetMethod("MonitorHz").Invoke(cat, null);
        Kit.Info("màn hình đang có mèo: " + hz + " Hz");
        foreach (int f in new[] { 30, 60, 144, 0 })
        {
            setFps.Invoke(cat, new object[] { f });
            int want = (int)cat.GetType().GetProperty("FpsNow").GetValue(cat, null);
            string label = f == 0 ? "theo màn hình (" + want + ")" : f.ToString();
            double tps;
            Measure(label + ", đang gõ", want, true, 4, out tps);
            Kit.Check(tps >= want * 0.85, label + ": đang gõ đạt ít nhất 85% nhịp chọn (" + tps.ToString("F0") + " / " + want + ")");
            Measure(label + ", rảnh", want, false, 3, out tps);
            // Rảnh vẫn có lúc chạy đủ nhịp: mèo giật tai (~12% thời gian), mắt theo chuột thật nếu đang rê chuột
            if (want >= 90 && mouseMoved) Kit.Info("  chuột đang di chuyển trong lúc đo rảnh (mèo nhìn theo): bỏ qua mục này");
            else if (want >= 90) Kit.Check(tps < want * 0.45, label + ": lúc rảnh chạy ít hơn nửa nhịp chọn (" + tps.ToString("F0") + " / " + want + ")");
            if (!(bool)Kit.Get(cat, "idleTicks")) Kit.Info("  mèo không ở nhịp rảnh (chuột đang động?): bỏ qua mục đánh thức");
            else Kit.Check(WakeMs() < 15, label + ": rảnh mà gõ một phím thì mèo chạy ngay (dưới 15 ms)");
        }
        setFps.Invoke(cat, new object[] { 60 });
        return Kit.Done(cat);
    }
}
