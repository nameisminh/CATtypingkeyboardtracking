// Cửa sổ mèo: số khung hình mỗi giây, chạy bằng FrameTimer (đồng hồ WinForms bị làm tròn, 16 ms thành ~31 ms).
// Lúc rảnh hạ còn 15 nhịp/giây (PaceIdle), có phím / chuột là đánh thức ngay.
// Số khung chọn ở đây cũng áp cho khung xem trước trong Cài đặt, ảnh xem thử nổi và cửa sổ Tô màu (FrameTimer.Fps).
// Hoạt ảnh tính theo thời gian thật (dt) nên nhanh/chậm khung không làm mèo chạy nhanh hơn. Khi rảnh vẫn chỉ vẽ
// 15 khung/giây (ngủ 6), xem OnTick. Chạy pin + tiết kiệm pin: luôn 30.
using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace MeoGoPhim
{
    partial class CatForm
    {
        public static readonly int[] FpsChoices = { 30, 60, 90, 120, 144, 165, 240, 0 };   // 0 = theo màn hình


        bool tickerOn;
        public int FpsNow { get; private set; }

        static class FpsNative
        {
            [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern bool EnumDisplaySettingsW(string dev, int mode, ref DEVMODE dm);
            [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
            public struct DEVMODE
            {
                [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
                public short dmSpecVersion, dmDriverVersion, dmSize, dmDriverExtra;
                public int dmFields, dmPositionX, dmPositionY, dmDisplayOrientation, dmDisplayFixedOutput;
                public short dmColor, dmDuplex, dmYResolution, dmTTOption, dmCollate;
                [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmFormName;
                public short dmLogPixels;
                public int dmBitsPerPel, dmPelsWidth, dmPelsHeight, dmDisplayFlags, dmDisplayFrequency;
                public int dmICMMethod, dmICMIntent, dmMediaType, dmDitherType, dmReserved1, dmReserved2, dmPanningWidth, dmPanningHeight;
            }
        }

        // Tần số quét của màn hình đang có mèo (Hz), không đọc được thì 60
        public int MonitorHz()
        {
            try
            {
                var dm = new FpsNative.DEVMODE();
                dm.dmSize = (short)Marshal.SizeOf(typeof(FpsNative.DEVMODE));
                string dev = IsHandleCreated ? Screen.FromHandle(Handle).DeviceName : Screen.PrimaryScreen.DeviceName;
                if (FpsNative.EnumDisplaySettingsW(dev, -1, ref dm) && dm.dmDisplayFrequency > 1) return dm.dmDisplayFrequency;
            }
            catch { }
            return 60;
        }

        int TargetFps()
        {
            if (lowPower) return 30;
            int f = cfg.Fps <= 0 ? MonitorHz() : cfg.Fps;
            return Math.Max(30, Math.Min(360, f));
        }

        public void SetFps(int f) { cfg.Fps = f; cfg.Save(); ApplyFps(); NotifySettings(); }

        void StartTicker() { tickerOn = true; ApplyFps(); }
        void StopTicker() { tickerOn = false; timer.Stop(); }

        // Gọi khi đổi lựa chọn, đổi chế độ pin, đổi màn hình
        public void ApplyFps()
        {
            int f = TargetFps();
            FpsNow = f;
            FrameTimer.Fps = f;   // mèo và các khung xem trước trong Cài đặt / Tô màu chạy theo
            if (tickerOn) timer.Start();
        }

        // ---------- Nhịp rảnh ----------
        // Không gõ, không có gì chuyển động quá 0,2 giây: hạ còn 15 nhịp/giây (lúc rảnh vốn chỉ vẽ 15 khung/giây),
        // để chọn 144/180 không tốn CPU khi ngồi yên. Có phím / chuột (Post) hay có chuyển động là về đủ nhịp ngay.
        const int IdleHz = 15;
        volatile bool idleTicks;
        double lastBusyT;
        void PaceIdle(bool busy)
        {
            MeterTick();
            if (busy) lastBusyT = t;
            bool idle = t - lastBusyT > 0.2 && FpsNow > IdleHz;
            if (idle == idleTicks) return;
            idleTicks = idle;
            timer.Limit = idle ? IdleHz : 0;
        }

        // ---------- Đồng hồ fps / CPU ở góc mèo (Cài đặt › Chung › Độ mượt) ----------
        // Đếm số khung thật sự vẽ ra, số nhịp đồng hồ và phần trăm CPU của app (trên tổng mọi nhân) trong mỗi giây.
        int meterFrames, meterTicks; double meterT0 = -1; TimeSpan meterCpu0; System.Drawing.Font meterFont;
        internal string MeterText = "";
        System.Drawing.RectangleF meterRect;   // chỗ đồng hồ vừa vẽ (đơn vị cửa sổ chưa nhân S), để bấm kéo
        bool meterDrag; System.Drawing.PointF meterGrab;
        public void SetMeterPos(string id)
        {
            cfg.MeterPos = Array.IndexOf(Settings.MeterPosIds, id) >= 0 ? id : "tl";
            if (id == "custom" && meterRect.Width > 0) { cfg.MeterX = (int)(meterRect.X / W * 1000); cfg.MeterY = (int)(meterRect.Y / H * 1000); }
            cfg.Save(); Render(); NotifySettings();
        }
        bool HitMeter(System.Drawing.Point client)
        {
            return cfg.ShowMeter && MeterText.Length > 0 && meterRect.Contains(client.X / S, client.Y / S);
        }
        // Kéo đồng hồ: đổi sang "Tự kéo" và lưu chỗ mới (phần nghìn khung cửa sổ, đổi cỡ mèo vẫn đúng chỗ)
        void MeterDragTo(System.Drawing.Point client)
        {
            float x = Gfx.Clamp(client.X / S - meterGrab.X, 0, W - meterRect.Width), y = Gfx.Clamp(client.Y / S - meterGrab.Y, 0, H - meterRect.Height);
            cfg.MeterPos = "custom"; cfg.MeterX = (int)(x / W * 1000); cfg.MeterY = (int)(y / H * 1000);
            Render();
        }
        public void SetShowMeter(bool on) { cfg.ShowMeter = on; cfg.Save(); meterT0 = -1; MeterText = ""; Render(); NotifySettings(); }
        void MeterTick() { if (cfg.ShowMeter) meterTicks++; }
        static TimeSpan CpuNow() { try { using (var p = System.Diagnostics.Process.GetCurrentProcess()) return p.TotalProcessorTime; } catch { return TimeSpan.Zero; } }
        void MeterFrame()
        {
            if (!cfg.ShowMeter) return;
            meterFrames++;
            if (meterT0 < 0) { meterT0 = t; meterCpu0 = CpuNow(); meterFrames = meterTicks = 0; return; }
            double dt = t - meterT0;
            if (dt < 1) return;
            var cpu = CpuNow();
            double pct = (cpu - meterCpu0).TotalSeconds / dt / Environment.ProcessorCount * 100;
            MeterText = string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:F0} fps · {1:F0} Hz · CPU {2}%", meterFrames / dt, meterTicks / dt, pct.ToString(pct < 1 ? "0.00" : "0.0", System.Globalization.CultureInfo.InvariantCulture));
            meterFrames = meterTicks = 0; meterT0 = t; meterCpu0 = cpu;
        }
        void DrawMeter(System.Drawing.Graphics g)
        {
            if (!cfg.ShowMeter || MeterText.Length == 0) return;
            if (meterFont == null) meterFont = AppFonts.MonoFont(10f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
            var st = g.Save();
            g.ResetTransform(); g.ScaleTransform(S, S);
            var sz = g.MeasureString(MeterText, meterFont);
            float w = sz.Width + 8, h = sz.Height + 2, x, y;
            switch (cfg.MeterPos)
            {
                case "kb": x = KX + KW / 2 - w / 2; y = KY - h - 54; break;          // giữa phía trên bàn phím, cao hơn đầu mèo đang nằm và hàng tên phím
                case "custom": x = cfg.MeterX / 1000f * W; y = cfg.MeterY / 1000f * H; break;
                default: x = 4; y = 4; break;
            }
            x = Gfx.Clamp(x, 0, W - w); y = Gfx.Clamp(y, 0, H - h);
            meterRect = new System.Drawing.RectangleF(x, y, w, h);
            using (var b = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(meterDrag ? 215 : 170, 10, 10, 12)))
            using (var p = Gfx.RR(x, y, w, h, 5)) g.FillPath(b, p);
            using (var b = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(235, 139, 240, 168))) g.DrawString(MeterText, meterFont, b, x + 4, y + 1);
            g.Restore(st);
        }
    }
}
