// Bảng chọn không tự đóng khi rê chuột, lăn chuột, kéo bằng nút trái hay nút giữa (lỗi "bảng chọn tự đóng").
using System;
using System.Drawing;
using System.Windows.Forms;

static class PickerStaysOpen
{
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern void mouse_event(int f, int dx, int dy, int data, IntPtr extra);

    [STAThread]
    static int Main(string[] args)
    {
        Kit.Init(args);
        var cat = Kit.NewCat();
        var sf = Kit.OpenSettings(cat, 1);
        Kit.Click(Kit.TileBar(sf)); Kit.Pump(900);
        var pop = Kit.Popup();
        Kit.Check(pop != null, "mở bảng chọn mèo bằng chuột thật");
        if (pop == null) return Kit.Done(sf, cat);
        string why = null;
        pop.FormClosing += delegate(object s, FormClosingEventArgs e) { why = e.CloseReason.ToString(); };
        var c = pop.PointToScreen(new Point(pop.ClientSize.Width / 2, pop.ClientSize.Height / 2));

        for (int i = 0; i < 12 && Kit.Popup() != null; i++)
        {
            Kit.MoveTo(c.X + (i % 3 - 1) * 120, c.Y + (i % 2) * 60);
            Kit.Wheel(-120);
        }
        Kit.Check(Kit.Popup() != null, "rê + lăn chuột 12 lần: bảng vẫn mở" + (why != null ? " (đóng vì " + why + ")" : ""));

        if (Kit.Popup() != null)
        {
            Kit.MoveTo(c.X, c.Y + 100);
            mouse_event(2, 0, 0, 0, IntPtr.Zero);
            for (int k = 0; k < 10; k++) Kit.MoveTo(c.X, c.Y + 100 - k * 15);
            mouse_event(4, 0, 0, 0, IntPtr.Zero); Kit.Pump(400);
            Kit.Check(Kit.Popup() != null, "kéo bằng nút trái: bảng vẫn mở");
        }
        if (Kit.Popup() != null)
        {
            mouse_event(0x20, 0, 0, 0, IntPtr.Zero);
            for (int k = 0; k < 10; k++) Kit.MoveTo(c.X, c.Y + k * 15);
            mouse_event(0x40, 0, 0, 0, IntPtr.Zero); Kit.Pump(400);
            Kit.Check(Kit.Popup() != null, "kéo bằng nút giữa: bảng vẫn mở");
        }
        return Kit.Done(sf, cat);
    }
}
