// Đồng hồ khung hình cho mèo và giao diện (khung xem trước trong Cài đặt, ảnh xem thử nổi, cửa sổ Tô màu):
// dùng thay System.Windows.Forms.Timer, chạy theo số khung/giây người dùng chọn (FrameTimer.Fps).
// Đồng hồ WinForms bị làm tròn theo nhịp 15,6 ms của Windows (chọn 16 ms thật ra được ~31 ms, tức ~32 khung/giây),
// nên ở đây một luồng riêng chờ bằng đồng hồ độ phân giải cao, mỗi nhịp nhờ luồng giao diện chạy Tick;
// nhịp trước chưa xong thì bỏ nhịp sau (không dồn hàng). Limit: hạ nhịp tạm thời (mèo rảnh), Kick: chạy ngay một nhịp.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

namespace MeoGoPhim
{
    sealed class FrameTimer : IDisposable
    {
        // ---------- Số khung/giây chung (mèo đặt theo cài đặt "Khung hình mỗi giây") ----------
        static int fps = 60;
        static readonly List<FrameTimer> running = new List<FrameTimer>();
        public static int Fps
        {
            get { return fps; }
            set
            {
                value = Math.Max(15, Math.Min(360, value));
                if (value == fps) return;
                fps = value;
                foreach (var t in running.ToArray()) t.Apply();
            }
        }

        public event EventHandler Tick;
        readonly System.Windows.Forms.Timer slow = new System.Windows.Forms.Timer();   // chỉ khi không có luồng giao diện
        readonly AutoResetEvent wake = new AutoResetEvent(false);
        Thread thread;
        volatile int hzNow;
        int queued, limit;
        SynchronizationContext ui;
        bool on, disposed;

        public FrameTimer() { slow.Tick += delegate { Fire(); }; }

        public bool Enabled { get { return on; } set { if (value) Start(); else Stop(); } }
        public int Hz { get { return limit > 0 ? Math.Min(limit, fps) : fps; } }

        // Hạ nhịp tạm thời (0 = theo Fps). Tăng nhịp thì chạy ngay, không đợi hết nhịp chậm đang chờ.
        public int Limit
        {
            get { return limit; }
            set
            {
                if (value == limit) return;
                bool faster = value == 0 || (limit > 0 && value > limit);
                limit = value;
                Apply();
                if (faster) Kick();
            }
        }

        // Chạy một nhịp ngay (gọi được từ luồng khác, ví dụ hook phím)
        public void Kick() { if (on) try { wake.Set(); } catch { } }

        public void Start()
        {
            if (disposed || on) return;
            on = true;
            ui = SynchronizationContext.Current;
            running.Add(this);
            Apply();
        }

        public void Stop()
        {
            if (!on) return;
            on = false;
            running.Remove(this);
            slow.Stop();
            StopThread();
        }

        public void Dispose()
        {
            Stop();
            disposed = true;
            slow.Dispose();
        }

        void Apply()
        {
            if (!on) return;
            int hz = Hz;
            if (ui == null)
            {
                slow.Interval = Math.Max(10, 1000 / hz);
                slow.Start();
                return;
            }
            hzNow = hz;
            if (thread != null && thread.IsAlive) return;
            thread = new Thread(Loop) { IsBackground = true, Name = "MeoGoPhim frames", Priority = ThreadPriority.AboveNormal };
            thread.Start();
        }

        void StopThread()
        {
            hzNow = 0;
            try { wake.Set(); } catch { }
            var th = thread; thread = null;
            if (th != null && th != Thread.CurrentThread) try { th.Join(200); } catch { }
        }

        void Fire()
        {
            Interlocked.Exchange(ref queued, 0);
            if (!on) return;
            var h = Tick;
            if (h != null) h(this, EventArgs.Empty);
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr CreateWaitableTimerExW(IntPtr attr, string name, uint flags, uint access);
        [DllImport("kernel32.dll")] static extern bool SetWaitableTimer(IntPtr h, ref long due, int period, IntPtr fn, IntPtr arg, bool resume);
        [DllImport("kernel32.dll")] static extern uint WaitForMultipleObjects(uint n, IntPtr[] hs, bool all, uint ms);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
        [DllImport("winmm.dll")] static extern uint timeBeginPeriod(uint ms);
        [DllImport("winmm.dll")] static extern uint timeEndPeriod(uint ms);

        void Loop()
        {
            IntPtr h = IntPtr.Zero;
            try { h = CreateWaitableTimerExW(IntPtr.Zero, null, 0x2 /* độ phân giải cao */, 0x1F0003); } catch { }
            bool coarse = h == IntPtr.Zero;   // Windows cũ: không có đồng hồ độ phân giải cao, chờ với nhịp 1 ms
            if (coarse) try { timeBeginPeriod(1); } catch { }
            var sw = Stopwatch.StartNew();
            double next = 0;
            SendOrPostCallback post = delegate { Fire(); };
            var ctx = ui;
            IntPtr wakeH = wake.SafeWaitHandle.DangerousGetHandle();
            var both = new[] { wakeH, h };
            try
            {
                while (true)
                {
                    int hz = hzNow;
                    if (hz <= 0) break;
                    double period = 1.0 / hz;
                    next += period;
                    double now = sw.Elapsed.TotalSeconds;
                    if (next < now - period) next = now + period;   // trễ nhiều (máy bận): bắt nhịp lại, không chạy bù
                    double wait = next - now;
                    bool kicked = false;
                    if (wait > 0)
                    {
                        if (!coarse)
                        {
                            long due = -(long)(wait * 1e7);
                            if (due < 0 && SetWaitableTimer(h, ref due, 0, IntPtr.Zero, IntPtr.Zero, false))
                                kicked = WaitForMultipleObjects(2, both, false, 1000) == 0;
                        }
                        else kicked = wake.WaitOne(Math.Max(1, (int)(wait * 1000)));
                    }
                    if (hzNow <= 0) break;
                    if (kicked) next = sw.Elapsed.TotalSeconds;   // được đánh thức: chạy ngay, tính nhịp lại từ đây
                    if (Interlocked.Exchange(ref queued, 1) == 0)
                    {
                        try { ctx.Post(post, null); }
                        catch { break; }   // cửa sổ đã đóng
                    }
                }
            }
            finally
            {
                if (h != IntPtr.Zero) CloseHandle(h);
                if (coarse) try { timeEndPeriod(1); } catch { }
            }
        }
    }
}
