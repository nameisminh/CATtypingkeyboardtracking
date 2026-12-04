// Mở / đóng cửa sổ Cài đặt nhiều lần: cửa sổ cũ phải được giải phóng, bộ nhớ không tăng dần.
// Chương trình trợ năng / bộ gõ (UI Automation) trên máy có thể còn giữ vài cửa sổ đã đóng qua đối tượng trợ năng;
// app không chặn được việc đó, nên chỉ đòi: cửa sổ không bị giữ kiểu đó phải được giải phóng, và cửa sổ bị giữ thì gần như rỗng.
// Đạt: sau 30 lần, bộ nhớ managed tăng dưới 1,5 MB và không cửa sổ cũ nào sống mà không do trợ năng giữ.
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Windows.Forms;

static class SettingsMemory
{
    // Vài vòng thu gom, xen kẽ xử lý tin nhắn: đồ của cửa sổ đã đóng có thứ cần chạy hàm huỷ trước rồi mới được dọn
    static long Mem() { for (int i = 0; i < 6; i++) { GC.Collect(); GC.WaitForPendingFinalizers(); Kit.Pump(30); } GC.Collect(); return GC.GetTotalMemory(true); }

    static bool HasAccessibility(Control c)
    {
        const BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
        var ps = typeof(Control).GetProperty("Properties", BF).GetValue(c, null);
        int key = (int)typeof(Control).GetField("PropAccessibility", BF).GetValue(null);
        return ps.GetType().GetMethod("GetObject", new[] { typeof(int) }).Invoke(ps, new object[] { key }) != null;
    }

    [STAThread]
    static int Main(string[] args)
    {
        Kit.Init(args);
        var cat = Kit.NewCat();
        // làm nóng: lần đầu nạp phông, ảnh, JIT
        for (int i = 0; i < 3; i++) { var w = Kit.OpenSettings(cat, i % 9); Kit.Pump(150); w.Close(); Kit.Pump(150); }
        long m0 = Mem();
        var refs = new List<WeakReference>();
        int n = 30;
        for (int i = 0; i < n; i++)
        {
            var sf = Kit.OpenSettings(cat, i % 9);
            Kit.Pump(120);
            refs.Add(new WeakReference(sf));
            sf.Close();
            Kit.Pump(120);
        }
        Kit.Pump(300);
        long m1 = Mem();
        int alive = 0, byA11y = 0, other = 0;
        for (int k = 0; k < refs.Count; k++)
        {
            var f = refs[k].Target as Form;
            if (f == null) continue;
            alive++;
            if (HasAccessibility(f)) byA11y++; else if (k < n - 3) other++;   // 3 lần cuối: WinForms còn giữ tạm cửa sổ vừa đóng
        }
        double mb = (m1 - m0) / 1048576.0;
        Kit.Info(string.Format("{0} lần mở / đóng: bộ nhớ managed {1:F1} → {2:F1} MB (+{3:F2} MB, {4:F0} KB mỗi lần) · cửa sổ cũ còn sống: {5} ({6} do trợ năng giữ)",
            n, m0 / 1048576.0, m1 / 1048576.0, mb, mb * 1024 / n, alive, byA11y));
        Kit.Check(other == 0, "cửa sổ Cài đặt cũ được giải phóng (" + other + " cửa sổ cũ còn sống không rõ lý do)");
        Kit.Check(mb < 1.5, "bộ nhớ tăng dưới 1,5 MB sau " + n + " lần (+" + mb.ToString("F2") + " MB)");
        return Kit.Done(cat);
    }
}
