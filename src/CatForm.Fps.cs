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
            using (var b = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(170, 10, 10, 12)))
            using (var p = Gfx.RR(4, 4, sz.Width + 8, sz.Height + 2, 5)) g.FillPath(b, p);
            using (var b = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(235, 139, 240, 168))) g.DrawString(MeterText, meterFont, b, 8, 5);
            g.Restore(st);
        }
    }
}
