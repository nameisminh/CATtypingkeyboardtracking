// Cửa sổ mèo: phím tắt toàn hệ thống để ẩn / hiện mèo (RegisterHotKey, chạy cả khi mèo đang ẩn).
// Chỉ bản mèo chính đăng ký (gọi ApplyHideKey từ Main); mèo xem trước / mèo trong test không đụng tới.
// Tổ hợp đã bị app khác giữ thì RegisterHotKey thất bại: HideKeyBusy = true, Cài đặt báo để chọn tổ hợp khác.
using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace MeoGoPhim
{
    partial class CatForm
    {
        public static readonly string[] HideKeyIds = { "off", "cam", "csm", "cah", "csh" };
        public static readonly string[] HideKeyNames = { "", "Ctrl+Alt+M", "Ctrl+Shift+M", "Ctrl+Alt+H", "Ctrl+Shift+H" };
        const int HotkeyId = 0x4D47;   // "MG"
        bool hideKeyWanted;            // bản chính: đăng ký lại khi handle được tạo lại
        public bool HideKeyBusy { get; private set; }

        [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hWnd, int id, uint mods, uint vk);
        [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        public static string HideKeyName(string id)
        {
            int i = Array.IndexOf(HideKeyIds, id);
            return i > 0 ? HideKeyNames[i] : "";
        }

        public void ApplyHideKey()
        {
            hideKeyWanted = true;
            if (!IsHandleCreated) return;
            UnregisterHotKey(Handle, HotkeyId);
            HideKeyBusy = false;
            uint mods, vk;
            switch (cfg.HideKey)
            {
                case "cam": mods = 0x1 | 0x2; vk = (uint)Keys.M; break;   // MOD_ALT | MOD_CONTROL
                case "csm": mods = 0x2 | 0x4; vk = (uint)Keys.M; break;   // MOD_CONTROL | MOD_SHIFT
                case "cah": mods = 0x1 | 0x2; vk = (uint)Keys.H; break;
                case "csh": mods = 0x2 | 0x4; vk = (uint)Keys.H; break;
                default: UpdateHideKeyText(); return;
            }
            // MOD_NOREPEAT: giữ phím không bật/tắt liên tục
            if (!RegisterHotKey(Handle, HotkeyId, mods | 0x4000, vk))
            {
                HideKeyBusy = true;
                ErrorLog.Write("Phím tắt ẩn/hiện mèo", new Exception(HideKeyName(cfg.HideKey) + " đã bị app khác dùng"));
            }
            UpdateHideKeyText();
        }

        public void SetHideKey(string id)
        {
            if (Array.IndexOf(HideKeyIds, id) < 0) return;
            cfg.HideKey = id; cfg.Save();
            ApplyHideKey();
            NotifySettings();
        }

        // hiện tổ hợp phím cạnh mục "Ẩn mèo" trong menu
        void UpdateHideKeyText()
        {
            string k = HideKeyBusy ? "" : HideKeyName(cfg.HideKey);
            if (miShow != null) miShow.ShortcutKeyDisplayString = k;
            if (miHideCat != null) miHideCat.ShortcutKeyDisplayString = k;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (hideKeyWanted) ApplyHideKey();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x0312 /*WM_HOTKEY*/ && (int)m.WParam == HotkeyId) { ToggleVisible(); return; }
            base.WndProc(ref m);
        }
    }
}
