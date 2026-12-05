// Phím tắt ẩn/hiện mèo: đăng ký được với Windows, WM_HOTKEY bật/tắt mèo, "Tắt" thì gỡ đăng ký, lưu vào settings.txt.
// Không giả lập bấm phím thật (tránh gõ vào app khác của người dùng): gửi thẳng WM_HOTKEY cho cửa sổ mèo.
using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

static class HideHotkey
{
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hWnd, int id, uint mods, uint vk);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hWnd, int id);
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, IntPtr l);

    // tổ hợp còn trống không? (thử giữ chỗ rồi trả lại ngay)
    static bool Free(uint mods, uint vk) { bool ok = RegisterHotKey(IntPtr.Zero, 0x1234, mods, vk); if (ok) UnregisterHotKey(IntPtr.Zero, 0x1234); return ok; }

    [STAThread]
    static int Main(string[] args)
    {
        Kit.Init(args);
        var cat = Kit.NewCat();
        var cfg = Kit.Cfg(cat);
        cat.Show(); Kit.Pump(200);
        var set = cat.GetType().GetMethod("SetHideKey", Kit.B);
        Kit.Check(Free(0x2 | 0x4, (uint)Keys.H), "Ctrl+Shift+H đang trống (trước khi mèo giữ)");
        set.Invoke(cat, new object[] { "csh" });
        Kit.Check(!(bool)Kit.Get(cat, "HideKeyBusy"), "đăng ký Ctrl+Shift+H thành công");
        Kit.Check(!Free(0x2 | 0x4, (uint)Keys.H), "Windows báo tổ hợp đã có chủ (mèo giữ)");

        SendMessage(cat.Handle, 0x0312, (IntPtr)0x4D47, IntPtr.Zero); Kit.Pump(150);
        Kit.Check(!cat.Visible, "bấm phím tắt: mèo ẩn");
        SendMessage(cat.Handle, 0x0312, (IntPtr)0x4D47, IntPtr.Zero); Kit.Pump(150);
        Kit.Check(cat.Visible, "bấm lần nữa: mèo hiện lại");

        var load = Kit.T("Settings").GetMethod("Load", Kit.B);
        Kit.Check((string)Kit.Get(load.Invoke(null, null), "HideKey") == "csh", "đọc lại settings.txt: hidekey=csh");

        set.Invoke(cat, new object[] { "off" });
        Kit.Check(Free(0x2 | 0x4, (uint)Keys.H), "chọn Tắt: trả lại tổ hợp cho Windows");
        set.Invoke(cat, new object[] { "zzz" });
        Kit.Check((string)Kit.Get(cfg, "HideKey") == "off", "giá trị lạ bị bỏ qua");
        return Kit.Done(cat);
    }
}
