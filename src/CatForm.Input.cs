// Cửa sổ mèo: vòng đời cửa sổ, hook bàn phím/chuột, mục tiêu số phím mỗi ngày.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Security;
using System.Security.Principal;
using System.Text;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace MeoGoPhim
{
    partial class CatForm
    {
        // ---------- Vòng đời ----------
        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            StartHooks();
            lastT = clock.Elapsed.TotalSeconds;
            lastInput = lastT;
            squash = 1f;
            ApplyClickThrough();
            Render();
            StartTicker();
            SystemEvents.DisplaySettingsChanged += OnDisplayChanged;
            SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
            SystemEvents.SessionSwitch += OnSessionSwitch;
            // Theo dõi ô đang gõ có phải ô mật khẩu không (chạy nền vì đăng ký UI Automation có thể chậm)
            ThreadPool.QueueUserWorkItem(delegate
            {
                try { System.Windows.Automation.Automation.AddAutomationFocusChangedEventHandler(OnFocusChanged); } catch { }
            });
        }

        void OnFocusChanged(object sender, System.Windows.Automation.AutomationFocusChangedEventArgs e)
        {
            bool pw = false;
            try
            {
                var el = sender as System.Windows.Automation.AutomationElement;
                pw = el != null && el.Current.IsPassword;
            }
            catch { }
            passwordFocus = pw;
        }

        // Cắm / rút / đổi độ phân giải màn hình: đặt lại nhân vật đúng màn hình đã ghim
        void OnDisplayChanged(object sender, EventArgs e)
        {
            if (IsDisposed) return;
            BeginInvoke((Action)delegate { PlaceWindow(); ApplyFps(); Render(); NotifySettings(); });
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // Gỡ hook TRƯỚC TIÊN: còn hook mà luồng giao diện bận dọn dẹp thì chuột/phím cả máy bị khựng
            Unhook();
            StopTicker();
            SystemEvents.DisplaySettingsChanged -= OnDisplayChanged;
            SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
            SystemEvents.SessionSwitch -= OnSessionSwitch;
            // Không gọi Automation.RemoveAllEventHandlers(): lệnh này có thể treo vài giây; tiến trình thoát là tự gỡ
            if (settingsForm != null && !settingsForm.IsDisposed) settingsForm.Close();
            SavePos();
            SaveAll();
            Settings.Backup(true);
            if (tray != null) { tray.Visible = false; tray.Dispose(); }
            KeySound.Shutdown();
            base.OnFormClosing(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && HitMeter(e.Location))
            {
                meterDrag = true; meterGrab = new PointF(e.X / S - meterRect.X, e.Y / S - meterRect.Y); Capture = true;
                return;
            }
            if (e.Button == MouseButtons.Left && HitYarn(e.Location)) { FlickYarn(ToScene(e.Location).X); return; } // hất cuộn len
            if (e.Button == MouseButtons.Left && HitCat(e.Location))
            {
                // bấm lên mèo: thả tay ngay là vuốt, kéo đi là nhấc mèo lên
                downOnCat = true; downPt = e.Location; Capture = true;
                return;
            }
            if (e.Button == MouseButtons.Left)
            {
                // Tự kéo cửa sổ (không nhờ Windows): Windows giữ mép trên cửa sổ trong màn hình, mà phía trên mèo còn
                // một khoảng trong suốt, nên mèo không lên được sát mép trên. Tự kéo thì cho khoảng trống đó ra ngoài màn hình.
                winDrag = true; winMoved = false; winStart = Location;
                var cp = Cursor.Position; winGrab = new Point(cp.X - Left, cp.Y - Top);
                Capture = true;
            }
            else if (e.Button == MouseButtons.Right)
            {
                menu.Show(Cursor.Position);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (meterDrag) { MeterDragTo(e.Location); return; }
            if (winDrag) { WinDragTo(Cursor.Position); return; }
            if (HitMeter(e.Location)) { if (Cursor != Cursors.SizeAll) Cursor = Cursors.SizeAll; return; }
            if (downOnCat)
            {
                float mdx = e.X - downPt.X, mdy = e.Y - downPt.Y;
                if (holdMode == 0 && mdx * mdx + mdy * mdy > 25 * dpi * dpi) StartHold();
                return;
            }
            Cursor want = HitCat(e.Location) || HitYarn(e.Location) ? Cursors.Hand : Cursors.Default;
            if (Cursor != want) Cursor = want;
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (meterDrag) { meterDrag = false; Capture = false; cfg.Save(); NotifySettings(); Render(); return; }
            if (winDrag) { winDrag = false; Capture = false; if (winMoved) SavePos(); else LeftAction(); return; }
            if (!downOnCat) return;
            downOnCat = false;
            Capture = false;
            if (holdMode == 1) DropCat(); else LeftAction();
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (meterDrag && !Capture) { meterDrag = false; cfg.Save(); NotifySettings(); }
            if (winDrag && !Capture) { winDrag = false; if (winMoved) SavePos(); }
            // mất chuột giữa chừng (Alt+Tab, hộp thoại bật lên…): thả mèo xuống, đừng để treo lơ lửng
            if (downOnCat && !Capture) { downOnCat = false; if (holdMode == 1) DropCat(); }
        }

        bool winDrag, winMoved;
        Point winGrab, winStart;
        void WinDragTo(Point cursor)
        {
            var p = new Point(cursor.X - winGrab.X, cursor.Y - winGrab.Y);
            if (!winMoved && Math.Abs(p.X - winStart.X) + Math.Abs(p.Y - winStart.Y) < 4 * dpi) return; // rung tay khi bấm: vẫn là bấm
            winMoved = true;
            Location = ClampWin(p, Screen.FromPoint(cursor).WorkingArea);
        }

        // Khoảng trong suốt phía trên đầu mèo (pixel): phần cửa sổ được phép thò lên trên mép màn hình
        internal int TopSpace() { return Math.Max(0, (int)((CatY - 74) * S)); }

        // Giữ mèo trong màn hình: mép trên chỉ được thò ra bằng khoảng trống trên đầu mèo, còn lại luôn thấy một phần bàn phím
        Point ClampWin(Point p, Rectangle wa)
        {
            int keep = (int)(60 * dpi);
            p.X = Math.Max(wa.X - Width + keep, Math.Min(wa.Right - keep, p.X));
            p.Y = Math.Max(wa.Y - TopSpace(), Math.Min(wa.Bottom - keep, p.Y));
            return p;
        }

        // Toạ độ trong cửa sổ (pixel) → toạ độ cảnh 300×320, tính cả góc nghiêng bàn phím
        PointF ToScene(Point client)
        {
            var p = new[] { Gfx.P(client.X / S, client.Y / S) };
            if (cfg.KbTilt != 0)
                using (var m = SceneMatrix()) { m.Invert(); m.TransformPoints(p); }
            return p[0];
        }

        bool HitCat(Point client)
        {
            if (pngIdle != null || holdMode != 0 || frame == null) return false;
            var p = ToScene(client);
            return Math.Abs(p.X - catX) < 34 && p.Y > CatY - 40 && p.Y < CatY + 6;
        }

        void StartHold()
        {
            holdMode = 1;
            var sc = MiniCat.World(catX, CatY, catFacing, ScruffX, ScruffY);
            holdX = sc.X; holdY = sc.Y;
            holdVX = holdVXs = 0; swingA = swingV = 0;
            catWalking = false; catTargetX = catX; tapT = 0;
            lastInput = t;
            SetMood(Ex("lift", MiniCat.FaceSurprised), 0.5f); // "ơ!" bị nhấc bổng lên
            cfg.Lifts++; countDirty = true; napT = 0; feedT = 0;
            Meow(1);
            Cursor = Cursors.Hand;
        }

        void DropCat()
        {
            holdMode = 2;
            fallV = 0;
            float x = holdX + catFacing * ScruffX;                 // chỗ thân mèo đang ở
            x = Gfx.Clamp(x, KX + 6, KX + KW - 24);
            if (Math.Abs(x - PawSeatX) < 10) x = PawSeatX;          // thả sát chuột thì nằm đúng chỗ thò chân
            landX = x;
        }

        // Bị xách gáy: gáy bám theo tay, thân đung đưa như con lắc; thả ra thì rơi xuống và đáp nhẹ lên phím
        void StepHold(float dt)
        {
            dt = Math.Min(dt, 0.05f);
            lastInput = t; // đang chơi với mèo: không ngủ
            float rest = CatY + ScruffY;
            if (holdMode == 1)
            {
                var sp = ToScene(PointToClient(Cursor.Position));
                float tx = Gfx.Clamp(sp.X, 40, W - 40), ty = Gfx.Clamp(sp.Y, 36, rest);
                float k = Math.Min(1f, dt * 30f);
                float nx = holdX + (tx - holdX) * k;
                holdVX = (nx - holdX) / Math.Max(dt, 0.001f);
                holdX = nx; holdY += (ty - holdY) * k;
                holdTilt += (0.16f - holdTilt) * Math.Min(1f, dt * 6f);
            }
            else
            {
                fallV += 1100 * dt;
                holdY += fallV * dt;
                holdX += (landX - catFacing * ScruffX - holdX) * Math.Min(1f, dt * 12f);
                holdVX = 0;
                holdTilt *= (float)Math.Exp(-dt * 9);
                swingA *= (float)Math.Exp(-dt * 9);
                if (holdY >= rest) { Land(); return; }
            }
            // con lắc: tay kéo sang phải thì thân lệch về bên trái rồi đung đưa qua lại, tắt dần
            float vs = holdVXs + (holdVX - holdVXs) * Math.Min(1f, dt * 18f);
            float ax = (vs - holdVXs) / Math.Max(dt, 0.001f);
            holdVXs = vs;
            const float L = 24f, G = 700f;
            swingV += (-(G / L) * (float)Math.Sin(swingA) + (ax / L) * (float)Math.Cos(swingA) - 1.6f * swingV) * dt;
            swingA += swingV * dt;
            if (Math.Abs(swingA) > 1.25f) { swingA = Math.Sign(swingA) * 1.25f; swingV *= -0.3f; }
        }

        void Land()
        {
            holdMode = 0;
            holdY = CatY + ScruffY;
            swingA = swingV = holdTilt = 0;
            catX = catTargetX = landX;
            stayPut = landX != PawSeatX; // thả ngay cạnh chuột thì vẫn thò chân như thường
            landedAt = t;
            landT = 0.3f;
            SetMood(Ex("land", MiniCat.FaceHappy), 0.7f);
            if (rng.NextDouble() < 0.4) Meow(0);
            // "phịch": mấy phím dưới bụng sáng lên, bụi bay hai bên
            foreach (var c in keys) if (Math.Abs(c.CX - catX) < 26 && c.CY < KY + KH * 0.6f) c.Glow = Math.Max(c.Glow, 0.7f);
            if (!lowPower)
                for (int i = 0; i < 6; i++)
                {
                    int sd = i % 2 == 0 ? -1 : 1;
                    fxs.Add(new Fx { Kind = 0, X = catX + sd * (24 + (float)rng.NextDouble() * 8), Y = CatY + 2, Life = 0.4f,
                        VX = sd * (20 + (float)rng.NextDouble() * 25), VY = -8 - (float)rng.NextDouble() * 12, Size = 2.5f + (float)rng.NextDouble() * 2, Col = Gfx.C("D9DCE4") });
                }
        }

        // Vuốt mèo: vui, thả tim. Bấm dồn dập (5 lần trong 2,5 giây) thì mèo giận.
        void Pet()
        {
            lastInput = t;
            squash = 1f;
            petTimes.Enqueue(t);
            while (petTimes.Count > 0 && t - petTimes.Peek() > 2.5) petTimes.Dequeue();
            if (petTimes.Count >= 5)
            {
                angryT = 2.5f; happyT = 0;
                petTimes.Clear();
                return;
            }
            if (angryT > 0) return; // đang giận thì không vui ngay
            happyT = 1.1f;
            cfg.Pets++; countDirty = true;
            if (rng.NextDouble() < 0.3) Meow(0);
            if (cfg.PetName.Length > 0) nameT = 1.8f; // hiện tên nhân vật trên đầu
            for (int i = 0; i < 2; i++) SpawnHeart();
        }

        void SpawnHeart()
        {
            if (pngIdle != null) { SpawnHeart(150, 66); return; }
            var hd = MiniCat.Head(catX, CatY, catFacing);
            SpawnHeart(hd.X, hd.Y - 8);
        }
        void SpawnHeart(float cx, float cy)
        {
            var h = new Heart();
            h.X = cx + (float)(rng.NextDouble() * 70 - 35);
            h.Y = cy + (float)(rng.NextDouble() * 10);
            h.Drift = (float)(rng.NextDouble() * 16 - 8);
            h.Age = -(float)(rng.NextDouble() * 0.25);
            hearts.Add(h);
        }

        // ---------- Hook bàn phím / chuột: chạy trên luồng riêng ----------
        // Windows gọi hook cho MỌI phím và cú chuột trên máy rồi chờ hook trả lời. Hook mà nằm chung luồng với phần vẽ mèo
        // thì mỗi phím phải đợi khung hình đang vẽ xong; gõ nhanh (nhiều hiệu ứng) là cả máy gõ bị khựng.
        // Nên hook chạy ở luồng riêng: phát tiếng gõ ngay, bỏ phím vào hàng đợi rồi trả lời liền.
        // Mèo lấy phím ra xử lý ở đầu mỗi khung hình (DrainInput); gõ dồn dập thì nhiều phím gộp vào một khung.
        struct InputEv { public byte Kind; public int Code; public uint Time; } // Time: mốc ms của Windows (KBDLLHOOKSTRUCT.time)
        const byte EvKey = 1, EvChar = 2, EvClickL = 3, EvClickR = 4, EvClickM = 5, EvWheel = 6, EvZoom = 7, EvImeBack = 8;
        const int CtrlBit = 0x10000, UpperBit = 0x20000; // UpperBit: chữ cái gõ ra là chữ hoa (Shift xor Caps Lock)
        volatile bool capsOn;    // Caps Lock đang bật (luồng hook tự theo dõi)
        readonly System.Collections.Concurrent.ConcurrentQueue<InputEv> inputQ = new System.Collections.Concurrent.ConcurrentQueue<InputEv>();
        Thread hookThread;
        volatile uint hookThreadId;
        bool keyCtrl;              // Ctrl lúc bấm phím đang xử lý (xem CtrlDown)
        bool keyUpper;             // phím đang xử lý gõ ra chữ hoa / ký hiệu có Shift
        // để luồng hook tự quyết có nuốt cú lăn chuột (Ctrl + lăn trên mèo = phóng to) mà không phải hỏi luồng giao diện
        volatile bool zoomable;
        volatile int zoomL, zoomTop, zoomR, zoomB;

        void StartHooks()
        {
            if (hookThread != null) return;
            var ready = new ManualResetEvent(false);
            hookThread = new Thread(delegate()
            {
                hookThreadId = Native.GetCurrentThreadId();
                capsOn = (Native.GetKeyState(0x14) & 1) != 0;
                IntPtr mod = Native.GetModuleHandle(null);
                kbHook = Native.SetWindowsHookEx(13 /*WH_KEYBOARD_LL*/, kbProc, mod, 0);
                msHook = Native.SetWindowsHookEx(14 /*WH_MOUSE_LL*/, msProc, mod, 0);
                ready.Set();
                Native.MSG m;
                while (Native.GetMessage(out m, IntPtr.Zero, 0, 0) > 0) { } // hook LL cần vòng nhận tin nhắn
                if (kbHook != IntPtr.Zero) { Native.UnhookWindowsHookEx(kbHook); kbHook = IntPtr.Zero; }
                if (msHook != IntPtr.Zero) { Native.UnhookWindowsHookEx(msHook); msHook = IntPtr.Zero; }
            });
            hookThread.IsBackground = true;
            hookThread.Name = "MeoGoPhim hooks";
            hookThread.Priority = ThreadPriority.AboveNormal;
            hookThread.Start();
            ready.WaitOne(3000);
        }

        void StopHooks()
        {
            var th = hookThread;
            if (th == null) return;
            hookThread = null;
            Native.PostThreadMessage(hookThreadId, 0x0012 /*WM_QUIT*/, IntPtr.Zero, IntPtr.Zero);
            th.Join(1500);
        }

        void Post(byte kind, int code, uint time = 0) { inputQ.Enqueue(new InputEv { Kind = kind, Code = code, Time = time }); if (idleTicks) timer.Kick(); }   // mèo đang chạy nhịp rảnh: đánh thức ngay

        // Luồng giao diện, đầu mỗi khung hình: xử lý các phím / cú chuột đang chờ. Trả về true nếu có gì mới.
        bool DrainInput()
        {
            zoomable = !Locked && Visible;
            zoomL = Left; zoomTop = Top; zoomR = Right; zoomB = Bottom;
            InputEv e;
            int n = 0;
            while (n < 300 && inputQ.TryDequeue(out e))
            {
                n++;
                switch (e.Kind)
                {
                    case EvKey: keyCtrl = (e.Code & CtrlBit) != 0; keyUpper = (e.Code & UpperBit) != 0; evTime = e.Time; OnKey(e.Code & 0xFFFF); break;
                    case EvChar: evTime = e.Time; OnTypedChar((char)e.Code); break;
                    case EvImeBack: evTime = e.Time; OnImeBack(); break;
                    case EvClickL: OnClick(true); break;
                    case EvClickR: OnClick(false); break;
                    case EvClickM: clickM = 1f; mouseT = t; PawReact(2); break; // nút giữa
                    case EvWheel: mouseT = t; PawReact(3); break;
                    case EvZoom: WheelZoom(e.Code); break;
                }
            }
            return n > 0;
        }

        // Hỏi Windows phím có đang giữ thật không, thay vì tin vào held: nhả phím trên màn hình khoá, Ctrl+Alt+Del
        // hay hộp UAC thì hook không được báo, held sẽ tưởng phím (nhất là Ctrl) vẫn đang giữ mãi.
        // Trong hook, trạng thái này chưa tính phím đang xử lý, chỉ tính các phím trước đó.
        static bool KeyIsDown(int vk) { return (Native.GetAsyncKeyState(vk) & 0x8000) != 0; }
        static bool CtrlIsDown() { return KeyIsDown(0x11); }

        // ---- trên luồng hook: chỉ việc nhẹ ----
        IntPtr KeyboardHook(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                int msg = wParam.ToInt32();
                int vk = Marshal.ReadInt32(lParam);          // KBDLLHOOKSTRUCT.vkCode
                int flags = Marshal.ReadInt32(lParam, 8);    // KBDLLHOOKSTRUCT.flags
                uint time = (uint)Marshal.ReadInt32(lParam, 12); // KBDLLHOOKSTRUCT.time
                bool down = msg == 0x100 || msg == 0x104;
                if (vk == 0xE7) // VK_PACKET: bộ gõ (Unikey, EVKey…) gửi chữ có dấu, mã chữ nằm ở trường scanCode
                {
                    if (down) Post(EvChar, Marshal.ReadInt32(lParam, 4) & 0xFFFF, time);
                }
                else if (vk == 0x08 && (flags & 0x10) != 0) { if (down) Post(EvImeBack, 0, time); } // Backspace do bộ gõ tự gửi để xoá chữ cũ: không đếm, chỉ sửa nhãn từ
                else if (down)
                {
                    // bỏ qua lặp phím khi giữ. Phím có trong held mà thật ra đã nhả (Windows không báo lúc nhả
                    // trên màn hình khoá / Ctrl+Alt+Del / hộp UAC) thì vẫn tính là một lần bấm mới.
                    if (held.Add(vk) || !KeyIsDown(vk))
                    {
                        KeySound.Play(vk); // tiếng gõ phát ngay, không đợi khung hình
                        if (vk == 0x14) capsOn = !capsOn;
                        bool shift = KeyIsDown(0x10);
                        bool upper = vk >= 0x41 && vk <= 0x5A ? shift != capsOn : shift; // chữ: Shift xor Caps; ký hiệu: theo Shift
                        Post(EvKey, vk | (CtrlIsDown() ? CtrlBit : 0) | (upper ? UpperBit : 0), time);
                    }
                }
                else if (msg == 0x101 || msg == 0x105) { if (held.Remove(vk)) KeySound.Release(vk); } // tiếng nhả phím
            }
            return Native.CallNextHookEx(kbHook, nCode, wParam, lParam);
        }

        IntPtr MouseHook(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                int msg = wParam.ToInt32();
                if (msg == 0x201) Post(EvClickL, 0);
                else if (msg == 0x204) Post(EvClickR, 0);
                else if (msg == 0x207) Post(EvClickM, 0);
                else if (msg == 0x20A)
                {
                    int delta = (short)(Marshal.ReadInt32(lParam, 8) >> 16);
                    int x = Marshal.ReadInt32(lParam), y = Marshal.ReadInt32(lParam, 4); // MSLLHOOKSTRUCT.pt
                    bool ctrl = CtrlIsDown();
                    if (ctrl && zoomable && delta != 0 && x >= zoomL && x < zoomR && y >= zoomTop && y < zoomB)
                    {
                        Post(EvZoom, delta);
                        return (IntPtr)1; // nuốt sự kiện để cửa sổ bên dưới không bị phóng theo
                    }
                    Post(EvWheel, 0);
                }
            }
            return Native.CallNextHookEx(msHook, nCode, wParam, lParam);
        }

        // Giữ Ctrl + lăn chuột trên nhân vật để phóng to / thu nhỏ (30% – 300%). Luồng hook đã kiểm Ctrl và vị trí chuột.
        bool WheelZoom(int delta)
        {
            if (Locked || !Visible || delta == 0) return false;
            float s = (float)Math.Round(cfg.Scale + (delta > 0 ? 0.1f : -0.1f), 1);
            SetScale(s);
            zoomT = 1.2f;
            return true; // nuốt sự kiện để cửa sổ bên dưới không bị phóng theo
        }

        // ---------- Ô mật khẩu ----------
        // Sự kiện đổi ô của UI Automation không phải app nào cũng gửi (nhất là trình duyệt), nên mỗi lần gõ hỏi lại:
        // 1) ô nhập Win32 kiểu mật khẩu (hộp thoại cổ điển): xem ngay trong lúc gõ, rất nhanh;
        // 2) UI Automation (trình duyệt, app mới): hỏi nền, mỗi lúc chỉ một lệnh.
        // Vừa chuyển sang ô khác mà chưa biết có phải ô mật khẩu không thì cũng giấu tên phím cho chắc.
        volatile bool pwChecking, pwUnsure, win32Pw;
        IntPtr lastFocusHwnd;
        static readonly int MyPid = Process.GetCurrentProcess().Id;
        double pwAskedAt;
        // chưa biết ô mới có phải ô mật khẩu không: giấu tên phím, nhưng chỉ chờ câu trả lời tối đa 0,6 giây
        bool PwUnsure { get { return pwUnsure && t - pwAskedAt < 0.6; } }
        void CheckPasswordNow()
        {
            try
            {
                var gti = new Native.GUITHREADINFO();
                gti.cbSize = Marshal.SizeOf(typeof(Native.GUITHREADINFO));
                if (Native.GetGUIThreadInfo(0, ref gti) && gti.hwndFocus != IntPtr.Zero)
                {
                    // đang gõ trong cửa sổ của chính app (Cài đặt…): không có ô mật khẩu nào, khỏi hỏi
                    // (hỏi UI Automation về cửa sổ của mình phải đợi chính luồng giao diện đang bận xử lý phím)
                    int pid;
                    Native.GetWindowThreadProcessId(gti.hwndFocus, out pid);
                    if (pid == MyPid) { lastFocusHwnd = gti.hwndFocus; win32Pw = false; passwordFocus = false; pwUnsure = false; return; }
                    if (gti.hwndFocus != lastFocusHwnd) { lastFocusHwnd = gti.hwndFocus; pwUnsure = true; }
                    var cls = new StringBuilder(64);
                    Native.GetClassName(gti.hwndFocus, cls, cls.Capacity);
                    win32Pw = cls.ToString().IndexOf("EDIT", StringComparison.OrdinalIgnoreCase) >= 0
                              && (Native.GetWindowLong(gti.hwndFocus, -16 /*GWL_STYLE*/) & 0x20 /*ES_PASSWORD*/) != 0;
                    if (win32Pw) passwordFocus = true;
                }
            }
            catch { }
            if (pwChecking) return;
            pwChecking = true; pwAskedAt = t;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    var el = System.Windows.Automation.AutomationElement.FocusedElement;
                    passwordFocus = win32Pw || (el != null && el.Current.IsPassword);
                }
                catch { }
                finally { pwUnsure = false; pwChecking = false; }
            });
        }

        // Gõ mười ngón: các phím này tay trái bấm, còn lại tay phải
        static readonly HashSet<int> LeftHandKeys = new HashSet<int>
        {
            0x1B, 0xC0, 0x31, 0x32, 0x33, 0x34, 0x35, 0x70, 0x71, 0x72, 0x73, 0x74, // Esc ` 1-5 F1-F5
            0x09, (int)'Q', (int)'W', (int)'E', (int)'R', (int)'T',
            0x14, (int)'A', (int)'S', (int)'D', (int)'F', (int)'G',
            0xA0, 0x10, 0xE2, (int)'Z', (int)'X', (int)'C', (int)'V', (int)'B', // Shift trái, phím \ cạnh Shift (ISO)
            0xA2, 0x11, 0x5B, 0xA4, 0x12                                           // Ctrl, Win, Alt trái
        };
        bool spaceLeft; // phím cách: hai tay thay nhau
        bool LeftHand(int vk)
        {
            if (vk == 0x20) { spaceLeft = !spaceLeft; return spaceLeft; }
            return LeftHandKeys.Contains(vk);
        }
        bool tapBack; // mèo: chân trước phía sau (không phải chân đang dẫn) là chân gõ

        void OnKey(int vk) { PressKey(vk, false); }

        // ---------- Gõ thử: bấm một lựa chọn về bàn phím trong Cài đặt thì mèo tự gõ vài phím cho thấy hiệu ứng ----------
        // Gõ thử không tính vào số phím, combo, mục tiêu hay cá; cũng không phát tiếng.
        readonly Queue<int> demoKeys = new Queue<int>();
        float demoT;
        static readonly int[] DemoSeq = { 0x4D, 0x45, 0x4F, 0x57, 0x20, 0x47, 0x4F, 0x4B, 0x41 }; // M E O W ␣ G O K A: đủ hai tay
        public void Demo()
        {
            demoKeys.Clear();
            foreach (int vk in DemoSeq) demoKeys.Enqueue(vk);
            demoT = 0.05f;
        }
        bool StepDemo(float dt)
        {
            if (demoKeys.Count == 0) return false;
            demoT -= dt;
            if (demoT <= 0) { keyCtrl = keyUpper = false; PressKey(demoKeys.Dequeue(), true); demoT = 0.11f; }
            return true;
        }

        void PressKey(int vk, bool demo)
        {
            bool wasAsleep = Sleeping;
            lastInput = t;
            if (!demo) CheckPasswordNow();
            if (!demo && (passwordFocus || PwUnsure))
            {
                // Ô mật khẩu: mèo che mắt; không sáng phím, không hiện tên phím, chỉ cộng vào tổng số phím
                wordPop = null;
                RollDay();
                cfg.Today++;
                countDirty = true;
                CheckGoal();
                return;
            }
            excite = 1f;
            ReactToKey(vk, wasAsleep);
            if (!demo) BumpCombo();
            KeyCap cap;
            if (!keyMap.TryGetValue(vk, out cap)) cap = keys[vk % keys.Count];
            cap.Glow = 1f;

            // mèo quay đầu về phía phím rồi chạy tới, đặt chân trước lên đúng phím:
            // phím bên tay trái (QWERT, ASDFG…) thì chân bên trái màn hình bấm, còn lại chân bên phải
            bool leftHand = LeftHand(vk);
            if (holdMode == 0 && !meeting) // đang họp thì nằm yên; đang bị nhấc lên thì chỉ ngọ nguậy, không chạy đi được
            {
                float dxKey = cap.CX - catX;
                if (Math.Abs(dxKey) > 18) catFacing = dxKey < 0 ? -1 : 1;
                // quay trái (facing -1) thì chân dẫn ở bên trái màn hình; quay phải thì chân dẫn ở bên phải
                tapBack = leftHand ? catFacing == 1 : catFacing == -1;
                catTargetX = ClampCat(cap.CX + catFacing * (tapBack ? MiniCat.BackPawX : MiniCat.FrontPawX));
                tapT = 0.22f;
                stayPut = false;
                relaxT = 0; // gõ phím là làm việc: thôi nằm ườn
            }
            if (cfg.FxSpark) SpawnTypeFx(cap.CX, cap.CY);
            if (Desk.FxReactive)
            {
                Desk.Ripples.Add(new Desk.Ripple { X = cap.CX, Y = cap.CY });
                if (Desk.Ripples.Count > 8) Desk.Ripples.RemoveAt(0);
            }

            Paw p = leftHand ? left : right;
            p.TX = Gfx.Clamp(cap.CX, p.MinX, p.MaxX);
            p.TY = cap.CY - 1f;
            p.Press = 0.13f;

            if (cfg.Labels && !(cfg.LabelWords && WordLabel(vk, cap)))
            {
                var pop = new Popup();
                pop.Text = KeyName(vk); pop.X = cap.CX; pop.Y = cap.Y - 6;
                popups.Add(pop);
                if (popups.Count > MaxPopups) popups.RemoveAt(0);
            }
            if (demo) return;

            RollDay();
            cfg.Today++;
            countDirty = true;
            if (cfg.Today % 100 == 0) { SpawnHeart(); SaveAll(); }
            CheckGoal();
            PlayOnKey(vk);
        }

        // ---------- Mục tiêu số phím mỗi ngày ----------
        public static readonly int[] GoalPresets = { 0, 1000, 3000, 5000, 10000, 20000 };
        public void SetGoal(int goal)
        {
            cfg.Goal = Math.Max(0, goal);
            if (cfg.Goal > 0 && cfg.Today >= cfg.Goal) cfg.GoalDone = cfg.Date; // đã vượt rồi thì không ăn mừng muộn
            cfg.Save(); NotifySettings();
        }

        void CheckGoal()
        {
            if (cfg.Goal <= 0 || cfg.Today < cfg.Goal || cfg.GoalDone == cfg.Date) return;
            cfg.GoalDone = cfg.Date;
            cfg.GoalHits++;
            SaveAll();
            SetMood(Ex("goal", MiniCat.FaceLove), 3f);
            for (int i = 0; i < 6; i++) SpawnHeart();
            if (cfg.Sound) KeySound.Ding(2);
            try
            {
                Balloon("goal", 6000, L.T("Đạt mục tiêu hôm nay! 🎉", "Daily goal reached! 🎉"),
                    L.T("Bạn đã gõ " + L.N(cfg.Today) + " phím hôm nay. Mèo tự hào về bạn!", "You've typed " + L.N(cfg.Today) + " keys today. The cat is proud of you!"), ToolTipIcon.Info);
            }
            catch { }
        }

        // Xuất số phím từng ngày ra CSV (mở được bằng Excel / Google Sheets)
        public void ExportCsv(IWin32Window owner)
        {
            using (var dlg = new SaveFileDialog
            {
                Filter = "CSV (*.csv)|*.csv", FileName = "MeoGoPhim-" + DateTime.Today.ToString("yyyy-MM-dd") + ".csv",
                Title = L.T("Xuất thống kê", "Export statistics")
            })
            {
                if (dlg.ShowDialog(owner) != DialogResult.OK) return;
                try
                {
                    var days = new List<string>(DailyCounts().Keys);
                    days.Sort(StringComparer.Ordinal);
                    var d = DailyCounts();
                    var sb = new StringBuilder();
                    sb.AppendLine("date,keys");
                    foreach (var k in days) sb.Append(k).Append(',').Append(d[k]).AppendLine();
                    File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(true)); // có BOM để Excel đọc đúng
                    Process.Start("explorer.exe", "/select,\"" + dlg.FileName + "\"");
                }
                catch (Exception ex)
                {
                    MessageBox.Show(owner, L.T("Chưa xuất được: ", "Couldn't export: ") + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        // Biểu cảm theo phím vừa bấm
        void ReactToKey(int vk, bool wasAsleep)
        {
            hoverT = 0;
            if (wasAsleep) { SetMood(Ex("wake", MiniCat.FaceSurprised), 1.2f); return; } // đang ngủ bị đánh thức: giật mình
            bool ctrl = CtrlDown;
            if (ctrl && vk == 'S') { SetMood(Ex("save", MiniCat.FaceSmug), 1.8f); return; }                     // lưu bài: tự hào
            if (ctrl && (vk == 'C' || vk == 'V')) { SetMood(Ex("copy", MiniCat.FaceWink), 1.0f); return; }    // chép / dán: nháy mắt
            if (ctrl && vk == 'Z') { SetMood(Ex("undo", MiniCat.FaceNervous), 1.2f); return; }                 // hoàn tác: toát mồ hôi
            if (vk == 0x1B) { SetMood(Ex("esc", MiniCat.FaceSurprised), 0.8f); return; }                      // Esc: giật mình
            if (vk == 0x0D)
            {
                // Enter sau một dòng dài: hài lòng
                if (lineKeys >= 25) SetMood(Ex("enter", MiniCat.FaceSmug), 1.2f);
                lineKeys = 0;
                return;
            }
            lineKeys++;

            // gõ "haha", "hihi", "lol", "xd"…: cười lớn; "huhu", "hichic": khóc
            if (vk >= 0x41 && vk <= 0x5A)
            {
                typedTail += (char)vk;
                if (typedTail.Length > 8) typedTail = typedTail.Substring(typedTail.Length - 8);
                foreach (var w in new[] { "HAHA", "HIHI", "HEHE", "KKKK", "LOL", "XD", "HJHJ" })
                    if (typedTail.EndsWith(w)) { SetMood(Ex("laugh", MiniCat.FaceLaugh), 1.8f); typedTail = ""; return; }
                foreach (var w in new[] { "HUHU", "HICHIC", "HIC", "TT" })
                    if (typedTail.EndsWith(w) && (w != "HIC" || typedTail.Length >= 3)) { SetMood(Ex("cry", MiniCat.FaceCry), 2f); typedTail = ""; return; }
            }
            else if (vk == 0x20 || vk == 0x0D) typedTail = "";

            // xoá liên tục: lo lắng; xoá cả tràng: khóc
            if (vk == 0x08 || vk == 0x2E)
            {
                backLong.Enqueue(t);
                while (backLong.Count > 0 && t - backLong.Peek() > 4) backLong.Dequeue();
                if (backLong.Count >= 14) { SetMood(Ex("backlong", MiniCat.FaceCry), 2f); backLong.Clear(); return; }
                backTimes.Enqueue(t);
                while (backTimes.Count > 0 && t - backTimes.Peek() > 2) backTimes.Dequeue();
                if (backTimes.Count >= 5) { SetMood(Ex("backspace", MiniCat.FaceNervous), 1.5f); return; }
            }
            // gõ nhanh (≥ 9 phím trong 1,5 giây): mắt sao, hát nghêu ngao
            keyTimes.Enqueue(t);
            while (keyTimes.Count > 0 && t - keyTimes.Peek() > 1.5) keyTimes.Dequeue();
            if (keyTimes.Count >= 9 && moodT <= 0) SetMood(Ex("fast", MiniCat.FaceExcited), 0.9f);
            else if (keyTimes.Count >= 9 && mood == Ex("fast", MiniCat.FaceExcited)) moodT = Math.Max(moodT, 0.9f);
        }

        // Combo gõ liên tục: tăng mỗi phím, mốc 10 / 25 / 50 / 100… thì loé sáng, kêu "ting"
        static readonly int[] ComboMarks = { 10, 25, 50, 100, 200, 300, 500, 1000 };
        void BumpCombo()
        {
            if (!cfg.Combo) { combo = 0; return; }
            if (comboT <= 0) { combo = 0; comboStart = t; }
            combo++; comboT = 1.3f; comboPop = 1f;
            if (combo > cfg.BestCombo) cfg.BestCombo = combo;
            int lvl = Array.IndexOf(ComboMarks, combo);
            if (lvl < 0 && combo > 1000 && combo % 500 == 0) lvl = ComboMarks.Length;
            if (lvl < 0) return;
            comboMsg = ComboMsgFor(lvl); comboMsgT = cfg.ComboMsgOn ? 1.6f : 0;
            if (cfg.ComboSnd && cfg.Sound) KeySound.Ding(Math.Min(2, lvl / 2));
            for (int k = 0; k < 1 + Math.Min(3, lvl); k++)
            {
                var kc = keys[rng.Next(keys.Count)];
                kc.Glow = 1f;
                if (cfg.FxSpark) SpawnTypeFx(kc.CX, kc.CY);
            }
            SetMood(Ex("combo", combo >= 50 ? MiniCat.FaceCool : MiniCat.FaceExcited), 1.6f);
        }

        // Hình chữ có viền (GraphicsPath) dựng sẵn tại gốc toạ độ, giữ lại tới khi chữ đổi
        GraphicsPath comboPath, msgPath;
        string comboPathKey, msgPathKey;
        static readonly FontFamily SegoeUi = new FontFamily("Segoe UI");
        static GraphicsPath TextPath(ref GraphicsPath cache, ref string key, string text, float size, StringAlignment align, FontFamily fam = null)
        {
            if (fam == null) fam = SegoeUi;
            string k = text + "|" + size + "|" + (int)align + "|" + fam.Name;
            if (cache != null && key == k) return cache;
            if (cache != null) cache.Dispose();
            cache = new GraphicsPath();
            using (var fmt = new StringFormat { Alignment = align, LineAlignment = StringAlignment.Center })
                cache.AddString(text, fam, (int)AppFonts.BestStyle(fam, FontStyle.Bold), size, new PointF(0, 0), fmt);
            key = k;
            return cache;
        }

        // Chữ "Combo ×N" (vị trí theo cài đặt), nảy lên mỗi phím; thanh nhỏ là thời gian còn lại để giữ combo
        void DrawCombo(Graphics g)
        {
            if (!cfg.Combo || combo < 5 || comboT <= 0) return;
            float a = Math.Min(1f, comboT / 0.3f);
            Color col = cfg.ComboCol.Length == 6 ? Gfx.C(cfg.ComboCol) : combo >= 100 ? Gfx.Hsv((float)t * 0.3f % 1f, 0.6f, 1f) : combo >= 50 ? Gfx.C("FF9F43") : combo >= 25 ? Gfx.C("FFD84A") : Gfx.C("9AD0FF");
            // điểm neo + canh lề: 0 trái, 1 giữa, 2 phải
            float ax, ay; int al;
            switch (cfg.ComboPos)
            {
                case "tr": ax = W - 14; ay = 64; al = 2; break;
                case "kbl": ax = KX + 4; ay = KY - 52; al = 0; break;
                case "mid": ax = KX + KW / 2; ay = KY - 52; al = 1; break;
                case "cat":
                    var hp = MiniCat.World(catX, CatY, catFacing, -16, -78);
                    ax = Gfx.Clamp(hp.X, 50, W - 50); ay = Math.Max(30, hp.Y); al = 1; break;
                default: ax = KX + KW - 4; ay = KY - 52; al = 2; break;
            }
            var align = al == 0 ? StringAlignment.Near : al == 1 ? StringAlignment.Center : StringAlignment.Far;
            float sc = (1f + 0.35f * comboPop) * cfg.ComboScale / 100f;
            string txt = ComboText(combo);
            var st = g.Save();
            g.TranslateTransform(ax, ay);
            g.ScaleTransform(sc, sc);
            // hình chữ chỉ dựng lại khi số combo đổi, không phải mỗi khung hình
            var path = TextPath(ref comboPath, ref comboPathKey, txt, 15, align, comboFamily);
            using (var ol = new Pen(Color.FromArgb((int)(230 * a), 0x2A, 0x26, 0x26), 3.2f) { LineJoin = LineJoin.Round }) g.DrawPath(ol, path);
            using (var b = new SolidBrush(Gfx.A(col, (int)(255 * a)))) g.FillPath(b, path);
            g.Restore(st);
            // thanh thời gian
            float bw = 64, k = Gfx.Clamp(comboT / 1.3f, 0, 1);
            float bx = al == 0 ? ax : al == 1 ? ax - bw / 2 : ax - bw, by = ay + 12;
            using (var b = new SolidBrush(Color.FromArgb((int)(90 * a), 0, 0, 0))) using (var pth = Gfx.RR(bx, by, bw, 3.5f, 1.7f)) g.FillPath(b, pth);
            if (k > 0.02f) using (var b = new SolidBrush(Gfx.A(col, (int)(255 * a)))) using (var pth = Gfx.RR(bx, by, bw * k, 3.5f, 1.7f)) g.FillPath(b, pth);
            if (comboMsgT > 0)
            {
                // góc cửa sổ: lời khen nằm dưới; các chỗ khác: nằm trên để không đè lên mèo
                float ma = Math.Min(1f, comboMsgT / 0.4f), rise = (1.6f - comboMsgT) * 6;
                float my = cfg.ComboPos == "tr" ? ay + 26 - rise : ay - 20 - rise;
                var mpath = TextPath(ref msgPath, ref msgPathKey, comboMsg, 11, align, comboFamily);
                var ms = g.Save();
                g.TranslateTransform(ax, my);
                using (var ol = new Pen(Color.FromArgb((int)(220 * ma), 0x2A, 0x26, 0x26), 2.6f) { LineJoin = LineJoin.Round }) g.DrawPath(ol, mpath);
                using (var b = new SolidBrush(Color.FromArgb((int)(255 * ma), 255, 255, 255))) g.FillPath(b, mpath);
                g.Restore(ms);
            }
        }

        // Chữ có dấu do bộ gõ tiếng Việt gửi tới. Người dùng không bấm thêm phím nào,
        // nên không đếm; chỉ thay nhãn của phím vừa bấm (vd "S" → "Á") bằng chữ thật.
        void OnTypedChar(char ch)
        {
            if (!cfg.Labels || passwordFocus || PwUnsure) { wordPop = null; return; }
            bool phrase = cfg.LabelMode == "phrase";
            if (char.IsControl(ch)) { wordPop = null; return; }
            if (char.IsWhiteSpace(ch))
            {
                if (phrase && WordAlive()) { ImeTrigger(); AppendWord(' '); } else wordPop = null;
                return;
            }
            string s = char.ToUpperInvariant(ch).ToString();
            if (cfg.LabelWords && (char.IsLetterOrDigit(ch) || phrase && WordAlive()))
            {
                if (WordAlive()) { ImeTrigger(); AppendWord(ch); return; }
                wordPop = new Popup { Text = ch.ToString(), Word = true, X = wordX > 0 ? wordX : KX + KW / 2, Y = wordX > 0 ? wordY : KY - 6 };
                AddPopup(wordPop);
                return;
            }
            wordPop = null;
            if (popups.Count > 0 && popups[popups.Count - 1].Age < 0.4f)
            {
                var last = popups[popups.Count - 1];
                last.Text = s;
                last.Age = 0; // hiện lại từ đầu, nảy nhẹ
                return;
            }
            var pop = new Popup();
            pop.Text = s; pop.X = KX + KW / 2; pop.Y = KY - 6;
            popups.Add(pop);
            if (popups.Count > MaxPopups) popups.RemoveAt(0);
        }

        // ---------- Gộp chữ thành từ ----------
        // Gõ liền các chữ cái / chữ số thì gộp vào một nhãn (vd "MEOW") nằm trên phím vừa gõ, thay vì mỗi chữ một nhãn.
        // Dấu cách, Enter, dấu câu, phím tắt… kết thúc từ. Backspace xoá chữ cuối của từ. Shift / Caps giữa từ không cắt từ.
        // Bộ gõ tiếng Việt (Unikey, EVKey): phím dấu (s f r x j w, aa, dd…) bị bộ gõ nuốt, rồi bộ gõ gửi Backspace (EvImeBack)
        // và chữ có dấu (EvChar). Mèo có thể đã thấy phím dấu (hook của mèo chạy trước bộ gõ) hoặc không (chạy sau):
        // nếu sự kiện đầu tiên của bộ gõ tới ngay sau một chữ (≤ 35 ms, người gõ hiếm khi nhanh vậy) thì chữ đó là phím dấu, bỏ đi.
        Popup wordPop;
        float wordX, wordY;      // chỗ nhãn từ đang đứng (để chữ bộ gõ gửi tới mọc lại đúng chỗ)
        uint evTime;             // mốc ms của sự kiện đang xử lý
        uint lastLetterTime;     // mốc ms của chữ vừa gõ (0: phím vừa rồi không phải chữ)
        bool imeBurst;           // đã bắt đầu một loạt sự kiện của bộ gõ sau phím vừa rồi
        int MaxWord { get { return cfg.LabelMode == "phrase" ? 32 : 18; } }

        bool WordAlive() { return wordPop != null && wordPop.Age < cfg.LabelSec && popups.Contains(wordPop); }

        void AddPopup(Popup pop)
        {
            popups.Add(pop);
            if (popups.Count > MaxPopups) popups.RemoveAt(0);
        }

        void SetWord(string text)
        {
            if (text.Length > MaxWord) text = "…" + text.Substring(text.Length - (MaxWord - 1));
            wordPop.Text = text;
            wordPop.Age = 0; // hiện lại từ đầu, nảy nhẹ mỗi chữ
        }

        // Thêm một ký tự vào nhãn từ; cả câu: không để hai dấu cách liền nhau
        void AppendWord(char c)
        {
            string w = wordPop.Text;
            if (c == ' ' && (w.Length == 0 || w[w.Length - 1] == ' ')) { wordPop.Age = 0; return; }
            SetWord(w + c);
        }

        // Xoá chữ cuối của từ. keepEmpty: bộ gõ xoá để gõ lại ngay, giữ nhãn rỗng chờ chữ mới.
        void DropChar(bool keepEmpty)
        {
            string w = wordPop.Text;
            if (w.Length > 0) w = w.Substring(0, w.Length - 1);
            if (!keepEmpty) w = w.TrimEnd(' ').Length == 0 ? "" : w;
            if (w == "…") w = "";
            if (w.Length == 0 && !keepEmpty) { popups.Remove(wordPop); wordPop = null; return; }
            SetWord(w);
        }

        // Chữ cái / chữ số của phím (theo chữ hoa / thường thật khi gõ); 0 nếu không phải
        static char WordChar(int vk, bool upper)
        {
            if (vk >= 0x41 && vk <= 0x5A) return upper ? (char)vk : char.ToLowerInvariant((char)vk);
            if (vk >= 0x30 && vk <= 0x39 && !upper) return (char)vk;   // Shift + số là ký hiệu (! @ #…)
            if (vk >= 0x60 && vk <= 0x69) return (char)('0' + vk - 0x60);
            return (char)0;
        }

        // Dấu câu / ký hiệu của phím theo bàn phím Mỹ (dùng cho chế độ cả câu); 0 nếu không phải
        static char PunctChar(int vk, bool shift)
        {
            if (vk >= 0x30 && vk <= 0x39 && shift) return ")!@#$%^&*("[vk - 0x30];
            switch (vk)
            {
                case 0xBA: return shift ? ':' : ';';
                case 0xBB: return shift ? '+' : '=';
                case 0xBC: return shift ? '<' : ',';
                case 0xBD: return shift ? '_' : '-';
                case 0xBE: return shift ? '>' : '.';
                case 0xBF: return shift ? '?' : '/';
                case 0xC0: return shift ? '~' : '`';
                case 0xDB: return shift ? '{' : '[';
                case 0xDC: return shift ? '|' : '\\';
                case 0xDD: return shift ? '}' : ']';
                case 0xDE: return shift ? '"' : '\'';
                case 0x6A: return '*'; case 0x6B: return '+'; case 0x6D: return '-'; case 0x6E: return '.'; case 0x6F: return '/';
            }
            return (char)0;
        }

        // Trả về true nếu phím đã được ghép vào nhãn từ (không cần nhãn riêng)
        bool WordLabel(int vk, KeyCap cap)
        {
            imeBurst = false;
            bool alive = WordAlive();
            bool shortcut = keyCtrl || KeyIsDown(0x12); // Ctrl / Alt + phím là phím tắt, không phải gõ chữ
            char c = WordChar(vk, keyUpper);
            if (c != (char)0 && !shortcut)
            {
                lastLetterTime = evTime == 0 ? 1 : evTime;
                if (alive) AppendWord(c);
                else { wordPop = new Popup { Text = c.ToString(), Word = true }; AddPopup(wordPop); }
                wordPop.X = wordX = cap.CX; wordPop.Y = wordY = cap.Y - 6;
                return true;
            }
            lastLetterTime = 0;
            if (alive && vk == 0x08) { DropChar(false); return true; }
            if (alive && !shortcut && cfg.LabelMode == "phrase")
            {
                // cả câu: dấu cách và dấu câu nằm trong câu; Enter, Tab, mũi tên… mới kết thúc
                char pc = vk == 0x20 ? ' ' : PunctChar(vk, keyUpper);
                if (pc != (char)0) { AppendWord(pc); wordPop.X = wordX = cap.CX; wordPop.Y = wordY = cap.Y - 6; return true; }
            }
            if (alive && (vk == 0x10 || vk == 0xA0 || vk == 0xA1 || vk == 0x14)) return true; // Shift / Caps để viết hoa
            wordPop = null;
            return false;
        }

        // Sự kiện đầu tiên của bộ gõ sau một phím: nếu tới ngay sau chữ vừa gõ thì chữ đó là phím dấu bộ gõ đã nuốt
        void ImeTrigger()
        {
            if (imeBurst) return;
            imeBurst = true;
            if (lastLetterTime != 0 && unchecked(evTime - lastLetterTime) <= 35 && WordAlive()) DropChar(true);
        }

        void OnImeBack()
        {
            if (!cfg.Labels || !cfg.LabelWords || passwordFocus || PwUnsure || !WordAlive()) return;
            ImeTrigger();
            if (wordPop != null) DropChar(true);
        }

        void OnClick(bool isLeft)
        {
            if (Sleeping) SetMood(Ex("wake", MiniCat.FaceSurprised), 1.2f);
            lastInput = t;
            if (isLeft) clickL = 1f; else clickR = 1f;
            mouseT = t; // bấm chuột: tay trái đặt lên chuột (xem Step)
            PawReact(isLeft ? 0 : 1);
        }

        internal static string KeyName(int vk)
        {
            switch (vk)
            {
                case 0x20: return "Space";
                case 0x0D: return "Enter";
                case 0x08: return "⌫";
                case 0x09: return "Tab";
                case 0x1B: return "Esc";
                case 0x14: return "Caps";
                case 0x2E: return "Del";
                case 0x10: case 0xA0: case 0xA1: return "Shift";
                case 0x11: case 0xA2: case 0xA3: return "Ctrl";
                case 0x12: case 0xA4: case 0xA5: return "Alt";
                case 0x5B: case 0x5C: return "Win";
                case 0x25: return "←";
                case 0x26: return "↑";
                case 0x27: return "→";
                case 0x28: return "↓";
            }
            if (vk >= 0x70 && vk <= 0x87) return "F" + (vk - 0x6F);
            if (vk >= 0x60 && vk <= 0x69) return ((char)('0' + vk - 0x60)).ToString();
            if ((vk >= 0x30 && vk <= 0x39) || (vk >= 0x41 && vk <= 0x5A)) return ((char)vk).ToString();
            uint ch = Native.MapVirtualKey((uint)vk, 2) & 0x7FFF;
            if (ch > 32) return ((char)ch).ToString();
            return ((Keys)vk).ToString();
        }
    }
}
