// Cửa sổ mèo: vòng hoạt ảnh, tiết kiệm CPU/pin, dịp lễ, vẽ cảnh và đưa lên màn hình.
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
        // ---------- Hoạt ảnh ----------
        void OnTick(object sender, EventArgs e)
        {
            double now = clock.Elapsed.TotalSeconds;
            float dt = (float)Math.Min(0.1, now - lastT);
            lastT = now; t = now;
            bool busy = DrainInput();
            if (Step(dt)) busy = true;
            if (t > nextFgCheck) { nextFgCheck = t + 1; bool was = fgBlocked; CheckForeground(); if (was != fgBlocked) busy = true; }
            if (t > nextFsCheck) { nextFsCheck = t + 0.4; CheckFullscreen(); }
            if (t > nextPowerCheck) { nextPowerCheck = t + 20; ApplyPowerMode(); CheckSeason(); }
            if (countDirty && t > nextSave) { nextSave = t + 60; SaveAll(); } // lưu số phím mỗi phút, phòng khi tắt máy đột ngột
            PaceIdle(busy);   // rảnh lâu: hạ nhịp; có gì động: đủ nhịp
            frameNo++;
            if (!Visible) return;
            // Màn hình đang khoá, hoặc mèo bị cửa sổ khác che kín: không ai thấy thì khỏi vẽ. Hiện lại là vẽ ngay.
            if (t > nextCoverCheck) { nextCoverCheck = t + 0.5; bool was = covered; covered = CheckCovered(); if (was && !covered) busy = true; }
            if (sessionLocked || covered) return;
            // Mèo đang ngủ: chỉ thở và zZz bay chậm, 6 khung/giây là đủ. Còn lại khi không có gì chuyển động nhanh: 15 khung/giây.
            // Tính theo thời gian (không theo số nhịp): mở khoá 120/144 khung thì lúc rảnh vẫn không vẽ nhiều hơn.
            double every = Sleeping && holdMode == 0 && relaxT <= 0 ? 1.0 / 6 : 1.0 / 15;
            if (busy || t - lastRenderT >= every - 0.008) Render();
        }

        // ---------- Không ai thấy thì khỏi vẽ ----------
        bool sessionLocked, covered;
        double nextCoverCheck;
        void OnSessionSwitch(object sender, SessionSwitchEventArgs e)
        {
            switch (e.Reason)
            {
                case SessionSwitchReason.SessionLock:
                case SessionSwitchReason.ConsoleDisconnect:
                case SessionSwitchReason.RemoteDisconnect:
                    sessionLocked = true; break;
                case SessionSwitchReason.SessionUnlock:
                case SessionSwitchReason.ConsoleConnect:
                case SessionSwitchReason.RemoteConnect:
                    sessionLocked = false;
                    try { BeginInvoke((Action)Render); } catch { }
                    break;
            }
        }
        // Mèo không nằm trên cùng và cửa sổ đang dùng che kín cả khung mèo (ví dụ cửa sổ phóng to)
        bool CheckCovered()
        {
            if (cfg.TopMost || holdMode != 0) return false;
            IntPtr fg = Native.GetForegroundWindow();
            if (fg == IntPtr.Zero || fg == Handle) return false;
            if (settingsForm != null && !settingsForm.IsDisposed && settingsForm.IsHandleCreated && fg == settingsForm.Handle) return false;
            var cls = new StringBuilder(64);
            Native.GetClassName(fg, cls, cls.Capacity);
            string c = cls.ToString();
            if (c == "Progman" || c == "WorkerW" || c == "Shell_TrayWnd" || c == "Shell_SecondaryTrayWnd") return false;
            Native.RECT r;
            if (!Native.GetWindowRect(fg, out r)) return false;
            // mèo kéo sát mép trên thì cửa sổ thò lên trên màn hình: chỉ xét phần nằm trong màn hình
            return r.Left <= Left && r.Top <= Math.Max(Top, Screen.FromHandle(Handle).Bounds.Top) && r.Right >= Right && r.Bottom >= Bottom;
        }

        // ---------- Tiết kiệm pin ----------
        // Laptop đang chạy pin: vẽ 30 khung/giây thay vì 60 và tắt bụi/tia lấp lánh, giảm hẳn CPU/GPU.
        double nextPowerCheck; bool lowPower;
        public bool OnBattery { get { try { return SystemInformation.PowerStatus.PowerLineStatus == PowerLineStatus.Offline; } catch { return false; } } }
        public bool LowPower { get { return lowPower; } }
        void ApplyPowerMode()
        {
            bool lp = cfg.BatterySaver && OnBattery;
            if (lp == lowPower) return;
            lowPower = lp;
            ApplyFps();
        }
        // ---------- Dịp lễ ----------
        DateTime seasonDay;
        void CheckSeason()
        {
            if (DateTime.Today != seasonDay) { ResolveLook(); Render(); }
            string id = cfg.Seasonal ? Season.Id(DateTime.Today) : "";
            string key = DateTime.Today.ToString("yyyy-MM-dd");
            if (id.Length == 0 || cfg.SeasonGreet == key || t < 15 || tray == null) return;
            cfg.SeasonGreet = key; cfg.Save();
            SetMood(MiniCat.FaceHappy, 2.5f);
            SpawnHeart();
            Balloon("season", 6000, L.T("Mèo Gõ Phím", "Typing Cat"), Season.Greeting(id), ToolTipIcon.Info);
        }
        public void SetSeasonal(bool on) { cfg.Seasonal = on; cfg.Save(); ResolveLook(); Render(); NotifySettings(); }

        public void SetBatterySaver(bool on) { cfg.BatterySaver = on; cfg.Save(); ApplyPowerMode(); NotifySettings(); }

        bool Step(float dt)
        {
            bool busy = StepDemo(dt);
            // Con chuột trên bàn đi theo vị trí con trỏ trên màn hình
            Point cur = Cursor.Position;
            if (cur != lastCursor)
            {
                // lắc chuột thật mạnh: mèo chóng mặt
                float mv = (float)Math.Sqrt((cur.X - lastCursor.X) * (double)(cur.X - lastCursor.X) + (cur.Y - lastCursor.Y) * (double)(cur.Y - lastCursor.Y));
                if (mv < 600) shake += mv;
                if (mv < 600) pawMove += mv;
                lastCursor = cur; mouseT = t; busy = true;
            }
            shake *= (float)Math.Exp(-dt * 3);
            // khều chuột đi nhanh: mắt sáng rỡ đuổi theo
            pawMove *= (float)Math.Exp(-dt * 6);
            if (pawMove > 700 * dpi && PawActive && moodT <= 0) PawMood(Ex("chase", MiniCat.FaceExcited), 0.5f);
            if (shake > 2200 * dpi && !Sleeping && pngIdle == null) { shake = 0; SetMood(Ex("shake", MiniCat.FaceDizzy), 2.2f); }
            if (moodT > 0) { moodT -= dt; busy = true; }
            if (comboT > 0) { comboT -= dt; busy = true; if (comboT <= 0) combo = 0; }
            if (comboPop > 0) comboPop = Math.Max(0, comboPop - dt * 6);
            if (comboMsgT > 0) comboMsgT -= dt;
            // buồn ngủ thì thỉnh thoảng ngáp
            if (Dozy && moodT <= 0 && t > nextYawn) { nextYawn = t + 9 + rng.NextDouble() * 8; SetMood(Ex("yawn", MiniCat.FaceYawn), 2f); }

            // chuột đậu trên đầu mèo: tò mò rồi mắt trái tim, thả tim
            if (pngIdle == null && Visible && !Sleeping && holdMode == 0)
            {
                var hd = MiniCat.Head(catX, CatY, catFacing);
                if (cfg.KbTilt != 0) using (var sm = SceneMatrix()) { var hp = new[] { hd }; sm.TransformPoints(hp); hd = hp[0]; }
                float hx0 = Left + hd.X * S - cur.X, hy0 = Top + (hd.Y + 4) * S - cur.Y;
                if (hx0 * hx0 + hy0 * hy0 < 26 * S * 26 * S) hoverT += dt; else hoverT = 0;
            }
            else hoverT = 0;
            if (hoverT > 0) busy = true;
            if (hoverT > 1.6f && moodT <= 0 && angryT <= 0 && happyT <= 0)
            {
                loveHeartT -= dt;
                if (loveHeartT <= 0) { SpawnHeart(); loveHeartT = 0.9f; }
            }
            else loveHeartT = 0;
            Rectangle vs = SystemInformation.VirtualScreen;
            // Có app toàn màn hình (game, phim): chuột trên bàn đứng yên giữa chỗ, tay mèo cũng yên. Game hay tắt đồng bộ
            // màn hình, vật nào nhúc nhích theo con trỏ (game còn kéo con trỏ về giữa liên tục) đều bị xé ngang.
            float mtx = fsApp ? 0f : ((cur.X - vs.X) / (float)Math.Max(1, vs.Width) - 0.5f) * 18f;
            float mty = fsApp ? 0f : ((cur.Y - vs.Y) / (float)Math.Max(1, vs.Height) - 0.5f) * 10f;
            float mk = Math.Min(1f, dt * 14f);
            mouseDX += (mtx - mouseDX) * mk; mouseDY += (mty - mouseDY) * mk;
            float nearGoal = MouseMode == "paw" ? 1f : 0f;
            if (Math.Abs(mouseNear - nearGoal) > 0.001f) { mouseNear += Math.Sign(nearGoal - mouseNear) * Math.Min(Math.Abs(nearGoal - mouseNear), dt * 3f); busy = true; }
            // Vuốt chuột qua lại trên mèo: mỗi lần con trỏ lướt vào người mèo là một lần vuốt; 3 lần trong 4 giây thì mèo thoải mái
            bool was = overCat;
            overCat = Visible && HitCat(PointToClient(cur));
            if (overCat && !was && t - mouseT < 0.05) // chỉ tính khi con trỏ đang lướt, không tính lúc mèo tự chạy vào dưới con trỏ
            {
                strokes.Enqueue(t);
                while (strokes.Count > 0 && t - strokes.Peek() > 4) strokes.Dequeue();
                if (strokes.Count >= 3 && angryT <= 0)
                {
                    if (relaxT <= 0) { SpawnHeart(); purrT = 0.8f; cfg.Relaxes++; countDirty = true; }
                    relaxT = 3.5f; lastInput = t;
                }
            }
            if (relaxT > 0)
            {
                relaxT -= dt; busy = true;
                purrT -= dt;
                if (purrT <= 0 && moodT <= 0) { SpawnHeart(); purrT = 1.3f; }
            }
            bool usingMouse = t - mouseT < 0.9 && !Sleeping; // đang di/bấm chuột: tay trái cầm chuột, ngừng thì rút tay về

            // Mèo trắng: chạy tới phím vừa bấm; dùng chuột thì quay lưng về phía chuột và vươn đuôi ra
            if (pngIdle == null)
            {
                if (holdMode != 0) { StepHold(dt); busy = true; }
                if (landT > 0) { landT = Math.Max(0, landT - dt); busy = true; }
                float d = holdMode != 0 ? 0 : catTargetX - catX;
                catWalking = Math.Abs(d) > 0.6f;
                if (catWalking)
                {
                    catX += Math.Sign(d) * Math.Min(Math.Abs(d), dt * (90 + Math.Abs(d) * 6));
                    bool toMouse = catTargetX == PawSeatX || catTargetX == KX + KW - 2; // chỉ khi chạy ra chỗ chuột; chạy tới phím thì đã tự quay đúng hướng
                    if (toMouse && Math.Abs(d) > 8 && tailK < 0.05f && pawK < 0.05f) catFacing = d < 0 ? -1 : 1; // chạy thì nhìn về phía trước, không đi giật lùi
                    catWalk += dt * 4.5f;
                    busy = true;
                    // bụi bay sau chân sau
                    dustT -= dt;
                    if (cfg.FxDust && dustT <= 0 && !lowPower)
                    {
                        dustT = 0.06f;
                        var foot = MiniCat.World(catX, CatY, catFacing, 26, -1);
                        fxs.Add(new Fx { Kind = 0, X = foot.X, Y = foot.Y, Life = 0.45f, VX = -Math.Sign(d) * (14 + (float)rng.NextDouble() * 16),
                            VY = -6 - (float)rng.NextDouble() * 10, Size = 3 + (float)rng.NextDouble() * 2, Col = Gfx.C("D9DCE4") });
                    }
                }
                float mx = Desk.MouseX + MDX;
                string ms = MouseMode;
                // Vừa được đặt xuống chỗ khác thì nằm yên một lúc; sau đó cứ dùng chuột (không phải đang vờn mèo) là mèo chạy lại.
                // Thao tác thật luôn được ưu tiên hơn trêu mèo.
                if (stayPut && usingMouse && !overCat && t - landedAt > 2.0) stayPut = false;
                // Thò chân: chạy ra mép bàn phím gần chuột nhất, quay mặt về phía chuột (đang vờn mèo thì mèo nằm yên cho vuốt)
                if (ms == "paw" && usingMouse && tapT <= 0 && holdMode == 0 && !stayPut && !overCat && tailK < 0.05f && !Chasing) // vừa đổi từ vươn đuôi: rút đuôi xong mới chạy
                {
                    catTargetX = mx < KX + KW / 2 ? PawSeatX : KX + KW - 2;
                    if (!catWalking && tailK < 0.05f) catFacing = mx < catX ? -1 : 1; // đuôi rút hẳn rồi mới quay
                }
                // Không thò chân: về lại trong bàn phím (góc thò chân nằm lấn ra mép), nhưng chỉ khi chân đã rút hẳn
                if (ms != "paw" && holdMode == 0 && pawK < 0.05f) catTargetX = ClampCat(catTargetX);
                // Vươn đuôi: quay lưng về phía chuột (chân rút hẳn rồi mới quay, kẻo chân bị kéo dài sang phía bên kia)
                if (ms == "tail" && usingMouse && !catWalking && tapT <= 0 && holdMode == 0 && pawK < 0.05f && !Chasing) catFacing = mx < catX ? 1 : -1;
                float tailGoal = ms == "tail" && usingMouse && holdMode == 0 && pawK < 0.05f && !Chasing && feedT <= 0 ? 1f : 0f;
                if (Math.Abs(tailK - tailGoal) > 0.001f) { tailK = tailGoal > tailK ? Math.Min(1, tailK + dt * 5f) : Math.Max(0, tailK - dt * 3f); busy = true; }
                bool atSeat = Math.Abs(catX - PawSeatX) < 1.5f || Math.Abs(catX - (KX + KW - 2)) < 1.5f; // chỉ thò chân khi đã nằm sát chuột, không vươn dài qua bàn phím
                float pawGoal = ms == "paw" && usingMouse && !catWalking && tapT <= 0 && holdMode == 0 && !stayPut && atSeat && tailK < 0.05f && !Chasing && feedT <= 0 ? 1f : 0f;
                if (Math.Abs(pawK - pawGoal) > 0.001f) { pawK = pawGoal > pawK ? Math.Min(1, pawK + dt * 6f) : Math.Max(0, pawK - dt * 5f); busy = true; }
                if (tapT > 0) { tapT -= dt; busy = true; }
            }
            if (PlayStep(dt)) busy = true; // cuộn len, cho ăn, nhắc nghỉ, WPM, họp, thành tựu

            foreach (var p in new[] { left, right })
            {
                float gx, gy;
                if (p.Press > 0) { p.Press -= dt; gx = p.TX; gy = p.TY; busy = true; }
                else if (p == (Desk.MouseRight ? right : left) && usingMouse && cfg.MouseOn) { gx = Desk.MouseX + MDX; gy = Desk.MousePawY + MDY; busy = true; }
                else { gx = p.RestX; gy = p.RestY; }
                float k = Math.Min(1f, dt * 32f);
                p.X += (gx - p.X) * k; p.Y += (gy - p.Y) * k;
                if (Math.Abs(gx - p.X) + Math.Abs(gy - p.Y) > 0.3f) busy = true;
            }
            float glowFade = cfg.KbFx == "luu" ? 0.7f : 4f; // đèn lưu: phím vừa bấm sáng lâu rồi tắt dần
            foreach (var c in keys) if (c.Glow > 0) { c.Glow = Math.Max(0, c.Glow - dt * glowFade); busy = true; }
            for (int i = Desk.Ripples.Count - 1; i >= 0; i--) { Desk.Ripples[i].Age += dt; if (Desk.Ripples[i].Age > 0.9f) Desk.Ripples.RemoveAt(i); }
            if (Desk.Ripples.Count > 0 || Desk.FxAnimated || kb.MouseLight == 1) busy = true;
            for (int i = popups.Count - 1; i >= 0; i--) { popups[i].Age += dt; if (popups[i].Age > cfg.LabelSec) popups.RemoveAt(i); }
            if (RowLabels) LayoutPopupRow(dt);
            // ô mật khẩu: đuôi vòng lên che mắt (vòng lên nhanh, hạ xuống chậm)
            float coverGoal = passwordFocus ? 1 : 0;
            if (Math.Abs(coverK - coverGoal) > 0.001f) { coverK = coverGoal > coverK ? Math.Min(1, coverK + dt * 4f) : Math.Max(0, coverK - dt * 2.5f); busy = true; }
            // rê chuột: mắt to ra, sáng long lanh; thôi rê thì từ từ bình thường lại
            float eyeGoal = t - mouseT < 0.9 && !Sleeping && !passwordFocus && holdMode == 0 ? 1 : 0;
            if (Math.Abs(eyeK - eyeGoal) > 0.001f) { eyeK = eyeGoal > eyeK ? Math.Min(1, eyeK + dt * 7f) : Math.Max(0, eyeK - dt * 2.2f); busy = true; }
            for (int i = hearts.Count - 1; i >= 0; i--) { hearts[i].Age += dt; if (hearts[i].Age > 1.4f) hearts.RemoveAt(i); }
            for (int i = fxs.Count - 1; i >= 0; i--)
            {
                var e = fxs[i];
                e.Age += dt; e.X += e.VX * dt; e.Y += e.VY * dt;
                if (e.Kind == 1) { e.VY += 120 * dt; e.VX *= 1 - dt * 2; } // tia lấp lánh: bắn lên rồi rơi
                else if (e.Kind == 5) { e.VY += 170 * dt; e.VX *= 1 - dt * 2.5f; }                     // pháo giấy: rơi nhanh, lắc
                else if (e.Kind == 6) { e.VY += 35 * dt; e.VX *= 1 - dt * 3; }                         // bông tuyết: rơi chậm
                else if (e.Kind == 3 || e.Kind == 4 || e.Kind == 7) { e.VX *= 1 - dt * 2.5f; e.VY *= 1 - dt * 1.2f; e.X += (float)Math.Sin(e.Age * 7 + e.Spin) * 12 * dt; } // tim, bong bóng, nốt nhạc: bay lên, đung đưa
                if (e.Age > e.Life) fxs.RemoveAt(i);
            }
            if (popups.Count > 0 || hearts.Count > 0 || fxs.Count > 0) busy = true;

            if (t > nextBlink) { blinkT = 0.15f; nextBlink = t + 2 + rng.NextDouble() * 4; }
            if (t > nextTwitch) { twitchT = 0.35f; nextTwitch = t + 4 + rng.NextDouble() * 8; }
            if (blinkT > 0) { blinkT -= dt; busy = true; }
            if (twitchT > 0) { twitchT -= dt; busy = true; }
            if (happyT > 0) { happyT -= dt; busy = true; }
            if (nameT > 0) { nameT -= dt; busy = true; }
            if (squash > 0) { squash = Math.Max(0, squash - dt * 2.2f); busy = true; }
            if (clickL > 0) { clickL = Math.Max(0, clickL - dt * 6); busy = true; }
            if (clickR > 0) { clickR = Math.Max(0, clickR - dt * 6); busy = true; }
            if (clickM > 0) { clickM = Math.Max(0, clickM - dt * 6); busy = true; }
            if (angryT > 0) { angryT -= dt; busy = true; }
            if (t > nextJudge)
            {
                nextJudge = t + 14 + rng.NextDouble() * 16;
                if (t - lastInput > 3 && !Sleeping) judgeT = 1.8f;
            }
            if (judgeT > 0) { judgeT -= dt; busy = true; }
            if (zoomT > 0) { zoomT -= dt; busy = true; }
            if (Dozy) busy = true; // gật gù
            excite = Math.Max(0, excite - dt * 1.5f);

            // Mắt dõi theo con trỏ chuột
            float hx = Left + 150 * S, hy = Top + 128 * S;
            float dx = cur.X - hx, dy = cur.Y - hy;
            float len = (float)Math.Sqrt(dx * dx + dy * dy) + 0.001f;
            float reach = Math.Min(len / (220f * S), 1f);
            float tx = dx / len * reach * 5f, ty = dy / len * reach * 4.5f;
            // đang thò chân lên chuột: mắt nhìn xuống chân mình
            if (pawK > 0.01f && pngIdle == null)
            {
                var hd = MiniCat.Head(catX, CatY, catFacing);
                float px = Desk.MouseX + MDX - hd.X, py = Desk.MouseY + MDY - hd.Y, pl = (float)Math.Sqrt(px * px + py * py) + 0.001f;
                tx += (px / pl * 5f - tx) * pawK; ty += (py / pl * 4.5f - ty) * pawK;
            }
            float kk = Math.Min(1f, dt * 10f);
            lookX += (tx - lookX) * kk; lookY += (ty - lookY) * kk;
            return busy;
        }

        bool Sleeping { get { return t - lastInput > (Night ? 30 : 45); } }
        bool Dozy { get { double idle = t - lastInput; return idle > (Night ? 10 : 22) && !Sleeping; } } // buồn ngủ: lim dim, gật gù

        // ================= Vẽ =================
        double lastRenderT;
        void Render()
        {
            if (frame == null) return;
            lastRenderT = t;
            using (var g = Graphics.FromImage(frame))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.TextRenderingHint = TextRenderingHint.AntiAlias;
                g.ScaleTransform(S, S);
                // một khung hình vẽ lỗi (GDI+ đôi khi ném OutOfMemory với hình suy biến) thì bỏ khung đó, không làm sập app
                try { DrawScene(g); DrawMeter(g); }
                catch (OutOfMemoryException ex) { ErrorLog.Write("draw", ex); return; }
                catch (System.Runtime.InteropServices.ExternalException ex) { ErrorLog.Write("draw", ex); return; }
                catch (ArgumentException ex) { ErrorLog.Write("draw", ex); return; }
            }
            Present();
            MeterFrame();
        }

        void DrawScene(Graphics g)
        {
            float tt = (float)t;
            if (squash > 0)
            {
                float k = (float)Math.Sin(squash * Math.PI * 3) * squash * 0.05f;
                g.TranslateTransform(150, 290); g.ScaleTransform(1 + k, 1 - k); g.TranslateTransform(-150, -290);
            }

            if (cfg.KbTilt != 0) using (var sm = SceneMatrix()) g.MultiplyTransform(sm);

            // bóng đổ mềm
            for (int i = 0; i < 4; i++)
                using (var b = new SolidBrush(Color.FromArgb(14, 0, 0, 0)))
                    g.FillEllipse(b, 46 + i * 6, 278 + i * 1.5f, 236 - i * 12, 18 - i * 3);

            if (pngIdle != null) DrawPngCharacter(g, tt);

            Desk.Paint(g, kb, layout, tt, clickL, clickR, clickM, MDX, MDY);
            if (pngIdle == null) { DrawYarn(g); DrawMiniCat(g, tt); DrawFeed(g); }
            DrawWpm(g);
            DrawArms(g);
            DrawFx(g);
            DrawPopups(g);
            DrawCombo(g);
            DrawHearts(g);
            if (Sleeping || napT > 0) DrawZzz(g, tt);
            if (zoomT > 0) DrawBubble(g, Math.Round(cfg.Scale * 100) + "%", Gfx.C("9AD0FF"), Math.Min(1f, zoomT / 0.3f));
            else if (fgBlocked) DrawBubble(g, L.T("Cần quyền Admin để nghe phím", "Needs Admin to hear keys"), Gfx.C("FFD36B"), 1f);
            else if (sayT > 0) DrawBubble(g, sayMsg, sayCol, Math.Min(1f, sayT / 0.3f));
            else if (nameT > 0) DrawBubble(g, cfg.PetName, Gfx.C("FF9EC0"), Math.Min(1f, nameT / 0.3f));
        }

        // Bàn phím + chuột kiểu pixel: vẽ ở nửa độ phân giải, không khử răng cưa, rồi phóng to giữ ô vuông sắc nét
        const int DeskPixel = 2;
        Bitmap deskBmp;
        void PaintDeskPixel(Graphics g, float tt)
        {
            int bw = (int)(W / DeskPixel), bh = (int)(H / DeskPixel);
            if (deskBmp == null) deskBmp = new Bitmap(bw, bh, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using (var dg = Graphics.FromImage(deskBmp))
            {
                dg.Clear(Color.Transparent);
                dg.SmoothingMode = SmoothingMode.None;
                dg.PixelOffsetMode = PixelOffsetMode.Half;
                dg.ScaleTransform(1f / DeskPixel, 1f / DeskPixel);
                Desk.Paint(dg, kb, layout, tt, clickL, clickR, clickM, MDX, MDY);
            }
            var st = g.Save();
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(deskBmp, new RectangleF(0, 0, W, H), new RectangleF(0, 0, bw, bh), GraphicsUnit.Pixel);
            g.Restore(st);
        }

        // Mèo trắng nhỏ: đuôi (vươn tới chuột khi đang dùng chuột) rồi thân, mặt theo cảm xúc
        void DrawMiniCat(Graphics g, float tt)
        {
            int eyes = CurrentFace();
            float hop = catWalking ? -Math.Abs((float)Math.Sin(catWalk * Math.PI * 2)) * 2.5f : 0;
            float breath = (float)(0.5 + 0.5 * Math.Sin(tt * (Sleeping || relaxT > 0 ? 1.6 : 2.4))) * 1.2f;
            float y = CatY + hop;
            if (holdMode != 0)
            {
                // bóng mèo trên bàn phím: càng nhấc cao càng mờ và nhỏ, để biết thả xuống sẽ nằm đâu
                float bx = holdX + catFacing * ScruffX, h = Math.Max(0, CatY + ScruffY - holdY);
                float sk = Math.Max(0.35f, 1 - h / 220f);
                using (var sh = new SolidBrush(Color.FromArgb((int)(70 * sk), 0x2A, 0x26, 0x26)))
                    g.FillEllipse(sh, bx - 30 * sk, CatY + 1 - 4 * sk, 60 * sk, 8 * sk);
                // xách gáy: xoay quanh gáy theo góc đung đưa, mông hơi chúc xuống
                var hs = g.Save();
                g.TranslateTransform(holdX, holdY);
                float rot = swingA + holdTilt * -catFacing;
                g.RotateTransform(rot * 180f / (float)Math.PI);
                float hcx = catFacing * ScruffX, hcy = -ScruffY;
                MiniCat.DrawTail(g, catLook, hcx, hcy, catFacing, 0, 0, 0, tt);
                // chân sau: một bàn chân tròn ló ra dưới đùi, khẽ đung đưa (chân trước đã có sẵn dưới ngực)
                using (var fur = new SolidBrush(catLook.PawFur))
                using (var ol = new Pen(MiniCat.Ink, MiniCat.Line))
                {
                    float sway = Math.Max(-2f, Math.Min(2f, -swingV * 0.5f));
                    var hp = new RectangleF(hcx - catFacing * 27 - 6 + sway, hcy - 1, 12, 8);
                    g.FillEllipse(fur, hp); g.DrawEllipse(ol, hp);
                }
                MiniCat.DrawBody(g, catLook, hcx, hcy, catFacing, eyes, false, 0, 0, false, breath, lookX, lookY, tt, AccNow);
                g.Restore(hs);
                return;
            }
            var ls = g.Save();
            if (landT > 0)
            {
                // đáp xuống: bẹp ra một chút rồi nảy lại
                float lk = (float)Math.Sin(landT / 0.3f * Math.PI) * 0.12f;
                g.TranslateTransform(catX, CatY + 4); g.ScaleTransform(1 + lk, 1 - lk); g.TranslateTransform(-catX, -(CatY + 4));
            }
            bool covering = coverK > 0.01f; // nhập mật khẩu: đuôi đang (hoặc sắp) che mắt
            if (!covering) MiniCat.DrawTail(g, catLook, catX, y, catFacing, tailK, Desk.MouseX + MDX, Desk.MouseY - 4 + MDY, tt);
            MiniCat.CoverK = coverK; MiniCat.EyeSparkle = eyeK; MiniCat.TapBack = tapBack;
            MiniCat.DrawBody(g, catLook, catX, y, catFacing, eyes, catWalking, catWalk, Gfx.Clamp(tapT / 0.22f, 0, 1),
                covering, breath, lookX, lookY, tt, AccNow,
                passwordFocus ? 0 : pawK, Desk.MouseX + MDX, Desk.MousePawY + MDY, Math.Max(clickL, Math.Max(clickR, clickM))); // thò chân lên chuột
            MiniCat.CoverK = 1; MiniCat.EyeSparkle = 0; MiniCat.TapBack = false;
            g.Restore(ls);
        }

        // Chọn biểu cảm theo tình huống, cái nào quan trọng hơn đứng trước
        int CurrentFace()
        {
            if (forceFace >= 0) return forceFace;
            if (angryT > 0) return MiniCat.FaceAngry;                 // bị vuốt dồn dập
            if (happyT > 0) return MiniCat.FaceHappy;                 // được vuốt, đủ mốc 100 phím
            if (moodT > 0) return mood;                               // phản ứng với phím tắt, gõ nhanh, lắc chuột…
            if (holdMode == 1) return Math.Abs(swingV) > 2.2f ? MiniCat.FaceExcited : MiniCat.FaceHappy; // bị xách đung đưa: khoái chí
            if (holdMode == 2) return MiniCat.FaceSurprised;          // đang rơi
            if (napT > 0) return MiniCat.FaceSleep;                   // ăn no rồi ngủ một giấc
            if (relaxT > 0) return MiniCat.FaceRelax;                 // được vuốt qua vuốt lại: lim dim, rừ rừ
            if (comboT > 0 && combo >= 60) return MiniCat.FaceFocus;  // gõ một mạch thật dài: tập trung cao độ
            if (fgBlocked) return MiniCat.FaceSad;                    // không nghe được phím trong app quyền Admin
            if (Sleeping) return MiniCat.FaceSleep;
            if (hoverT > 5f) return MiniCat.FaceShy;                  // vuốt đầu lâu quá: ngại đỏ mặt
            if (hoverT > 1.6f) return MiniCat.FaceLove;               // để chuột trên đầu lâu: mắt trái tim
            if (hoverT > 0.2f) return MiniCat.FaceCurious;            // chuột vừa lại gần đầu
            if (Dozy) return MiniCat.FaceSleepy;
            if (blinkT > 0) return MiniCat.FaceBlink;
            if (judgeT > 0) return MiniCat.FaceJudge;                 // ngồi không lâu: nhìn khinh khỉnh
            return MiniCat.FaceNormal;
        }

        // Hiệu ứng bắn lên từ phím vừa bấm: sao, tim, bong bóng, pháo giấy, bông tuyết, nốt nhạc
        public static readonly string[] TypeFxIds = { "sao", "tim", "bong", "phao", "tuyet", "nhac" };
        public static string TypeFxName(string id)
        {
            switch (id)
            {
                case "tim": return L.T("Trái tim", "Hearts");
                case "bong": return L.T("Bong bóng", "Bubbles");
                case "phao": return L.T("Pháo giấy", "Confetti");
                case "tuyet": return L.T("Bông tuyết", "Snow");
                case "nhac": return L.T("Nốt nhạc", "Notes");
                default: return L.T("Ngôi sao", "Stars");
            }
        }

        Color FxColor(float hue, float s)
        {
            if (cfg.TypeFxCol == "") return Gfx.Hsv(hue, s, 1f);
            var c = Gfx.C(cfg.TypeFxCol);
            return Gfx.Lerp(c, Color.White, (float)rng.NextDouble() * 0.3f); // một màu, sáng tối khác nhau chút
        }

        const int MaxFx = 70;
        static readonly Color DustRim = Gfx.C("9EA3B0");
        void SpawnTypeFx(float x, float y)
        {
            float hue = (float)rng.NextDouble();
            int n = new[] { 3, 6, 10 }[Math.Max(0, Math.Min(2, cfg.TypeFxAmt))];
            if (lowPower) n = Math.Min(n, 2); // chạy pin: ít hạt hơn
            // Gõ dồn dập: mỗi phím ít hạt hơn (phím đến liên tục nên nhìn vẫn dày như cũ), và tổng số hạt có trần,
            // để khung hình không nặng dần theo tốc độ gõ.
            float rate = keyTimes.Count / 1.5f;
            if (rate > 6) n = Math.Max(1, (int)Math.Round(n * 6 / rate));
            if (fxs.Count >= MaxFx) return;
            float sz = new[] { 0.75f, 1f, 1.4f }[Math.Max(0, Math.Min(2, cfg.TypeFxSize))];
            string kind = cfg.TypeFx;
            fxs.Add(new Fx { Kind = 2, X = x, Y = y, Life = 0.35f, Size = sz, Col = FxColor(hue, 0.5f) }); // vòng sáng lan ra từ phím
            for (int i = 0; i < n; i++)
            {
                double a = -Math.PI / 2 + (rng.NextDouble() - 0.5) * 2.4;
                float r1 = (float)rng.NextDouble(), r2 = (float)rng.NextDouble();
                var e = new Fx { X = x, Y = y - 4, Spin = (float)rng.NextDouble() * 6, Col = FxColor(hue + i * 0.12f, 0.6f) };
                switch (kind)
                {
                    case "tim":
                        e.Kind = 3; e.Life = 1.0f; e.Size = (5 + r1 * 3) * sz;
                        e.VX = (float)Math.Cos(a) * (30 + r2 * 30); e.VY = -45 - r2 * 35;
                        break;
                    case "bong":
                        e.Kind = 4; e.Life = 1.2f; e.Size = (2.5f + r1 * 3) * sz;
                        e.VX = (float)Math.Cos(a) * (25 + r2 * 25); e.VY = -30 - r2 * 30;
                        e.Col = cfg.TypeFxCol == "" ? Gfx.Hsv(0.5f + r1 * 0.2f, 0.35f, 1f) : e.Col;
                        break;
                    case "phao":
                        e.Kind = 5; e.Life = 0.9f; e.Size = (2.5f + r1 * 1.5f) * sz;
                        e.VX = (float)Math.Cos(a) * (70 + r2 * 70); e.VY = (float)Math.Sin(a) * (110 + r2 * 60);
                        break;
                    case "tuyet":
                        e.Kind = 6; e.Life = 1.1f; e.Size = (3.5f + r1 * 2) * sz;
                        e.VX = (float)Math.Cos(a) * (40 + r2 * 40); e.VY = (float)Math.Sin(a) * (55 + r2 * 30);
                        e.Col = cfg.TypeFxCol == "" ? Gfx.Hsv(0.55f + r1 * 0.1f, 0.25f, 1f) : e.Col;
                        break;
                    case "nhac":
                        e.Kind = 7; e.Life = 1.1f; e.Size = (4 + r1 * 2) * sz;
                        e.VX = (float)Math.Cos(a) * (25 + r2 * 30); e.VY = -40 - r2 * 30;
                        break;
                    default:
                        e.Kind = 1; e.Life = 0.7f; e.Size = (4.5f + r1 * 2.5f) * sz;
                        float sp = 80 + r2 * 60;
                        e.VX = (float)Math.Cos(a) * sp; e.VY = (float)Math.Sin(a) * sp;
                        break;
                }
                fxs.Add(e);
            }
            if (fxs.Count > 120) fxs.RemoveRange(0, fxs.Count - 120);
        }
        void DrawFx(Graphics g)
        {
            foreach (var e in fxs)
            {
                float k = e.Age / e.Life, a = 1 - k;
                if (e.Kind == 0)
                {
                    // bụi: vòng tròn mờ, to dần rồi tan
                    float r = e.Size * (1 + k * 1.6f);
                    using (var b = new SolidBrush(Gfx.A(e.Col, (int)(200 * a)))) g.FillEllipse(b, e.X - r, e.Y - r, 2 * r, 2 * r);
                    using (var p = new Pen(Gfx.A(DustRim, (int)(200 * a)), 1.2f)) g.DrawEllipse(p, e.X - r, e.Y - r, 2 * r, 2 * r);
                }
                else if (e.Kind == 2)
                {
                    float r = 5 + k * 16;
                    using (var p = new Pen(Gfx.A(e.Col, (int)(230 * a)), 2.5f * a + 0.5f)) g.DrawEllipse(p, e.X - r, e.Y - r * 0.7f, 2 * r, 1.4f * r);
                }
                else if (e.Kind == 3)
                {
                    float fade = Math.Min(1f, (1 - k) * 2.5f);
                    DrawHeart(g, e.X, e.Y, e.Size * 2.2f * (0.7f + 0.3f * Math.Min(1f, e.Age * 6)), Gfx.A(e.Col, (int)(255 * fade)));
                }
                else if (e.Kind == 4)
                {
                    // bong bóng xà phòng: viền màu, đốm sáng; cuối đời thì "bụp" to ra
                    float pop = k > 0.85f ? 1 + (k - 0.85f) * 4 : 1;
                    float r = e.Size * (0.8f + 0.4f * Math.Min(1f, e.Age * 3)) * pop;
                    using (var b = new SolidBrush(Gfx.A(e.Col, (int)(60 * a)))) g.FillEllipse(b, e.X - r, e.Y - r, 2 * r, 2 * r);
                    using (var p = new Pen(Gfx.A(Gfx.Shade(e.Col, 0.8f), (int)(230 * a)), 1f)) g.DrawEllipse(p, e.X - r, e.Y - r, 2 * r, 2 * r);
                    using (var b = new SolidBrush(Color.FromArgb((int)(220 * a), 255, 255, 255))) g.FillEllipse(b, e.X - r * 0.55f, e.Y - r * 0.6f, r * 0.5f, r * 0.4f);
                }
                else if (e.Kind == 5)
                {
                    // mẩu giấy màu lật vòng vòng
                    var st = g.Save();
                    g.TranslateTransform(e.X, e.Y);
                    g.RotateTransform((e.Spin + e.Age * 9) * 57.3f);
                    float flip = (float)Math.Abs(Math.Cos(e.Age * 12 + e.Spin)) * 0.8f + 0.2f;
                    using (var b = new SolidBrush(Gfx.A(e.Col, (int)(255 * a)))) g.FillRectangle(b, -e.Size, -e.Size * 0.45f * flip, e.Size * 2, e.Size * 0.9f * flip);
                    g.Restore(st);
                }
                else if (e.Kind == 6)
                {
                    // bông tuyết 6 cánh
                    float r = e.Size, rot = e.Spin + e.Age * 2;
                    using (var p = new Pen(Gfx.A(e.Col, (int)(255 * a)), 1.3f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    using (var o = new Pen(Gfx.A(Gfx.Shade(e.Col, 0.6f), (int)(160 * a)), 2.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        foreach (var pen in new[] { o, p })
                            for (int i = 0; i < 3; i++)
                            {
                                double an = rot + i * Math.PI / 3;
                                float cx = (float)Math.Cos(an) * r, cy = (float)Math.Sin(an) * r;
                                g.DrawLine(pen, e.X - cx, e.Y - cy, e.X + cx, e.Y + cy);
                            }
                }
                else if (e.Kind == 7)
                {
                    // nốt nhạc: đầu nốt nghiêng + thân + cờ
                    float r = e.Size, fade = Math.Min(1f, (1 - k) * 2.5f);
                    var col = Gfx.A(e.Col, (int)(255 * fade));
                    var st = g.Save();
                    g.TranslateTransform(e.X, e.Y);
                    g.RotateTransform((float)Math.Sin(e.Age * 5 + e.Spin) * 12);
                    using (var o = new Pen(Gfx.A(Gfx.Shade(e.Col, 0.5f), (int)(200 * fade)), 1f))
                    using (var b = new SolidBrush(col))
                    using (var p = new Pen(col, r * 0.22f))
                    {
                        g.FillEllipse(b, -r * 0.6f, -r * 0.35f, r * 1.1f, r * 0.75f);
                        g.DrawEllipse(o, -r * 0.6f, -r * 0.35f, r * 1.1f, r * 0.75f);
                        g.DrawLine(p, r * 0.4f, 0, r * 0.4f, -r * 1.7f);
                        g.DrawBezier(p, r * 0.4f, -r * 1.7f, r * 0.9f, -r * 1.4f, r * 1.1f, -r * 1.1f, r * 0.8f, -r * 0.7f);
                    }
                    g.Restore(st);
                }
                else
                {
                    // ngôi sao 4 cánh xoay nhẹ, viền tối cho nổi trên phím sáng
                    float r = e.Size * (1 - k * 0.4f), rot = e.Spin + e.Age * 5;
                    var pts = new PointF[8];
                    for (int i = 0; i < 8; i++)
                    {
                        float rr = i % 2 == 0 ? r : r * 0.38f;
                        double an = rot + i * Math.PI / 4;
                        pts[i] = new PointF(e.X + (float)Math.Cos(an) * rr, e.Y + (float)Math.Sin(an) * rr);
                    }
                    using (var b = new SolidBrush(Gfx.A(e.Col, (int)(255 * a)))) g.FillPolygon(b, pts);
                    using (var p = new Pen(Gfx.A(Gfx.Shade(e.Col, 0.55f), (int)(200 * a)), 0.9f)) g.DrawPolygon(p, pts);
                }
            }
        }

        // Nhân vật từ ảnh PNG của người dùng: nhún nhẹ khi thở, hơi chúi xuống khi gõ
        void DrawPngCharacter(Graphics g, float tt)
        {
            var img = pngType != null && excite > 0.25f ? pngType : pngIdle;
            float baseY = KY + 26;
            if (img == null)
            {
                using (var pen = new Pen(Color.FromArgb(170, 255, 255, 255), 2f) { DashStyle = DashStyle.Dash })
                using (var b = new SolidBrush(Color.FromArgb(120, 30, 30, 40)))
                using (var path = Gfx.RR(80, 90, 140, 130, 18))
                {
                    g.FillPath(b, path);
                    g.DrawPath(pen, path);
                }
                using (var b = new SolidBrush(Color.FromArgb(230, 255, 255, 255)))
                using (var f = AppFonts.Std(11f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    g.DrawString(L.T("Chọn ảnh PNG\ntrong Cài đặt → Nhân vật", "Pick a PNG in\nSettings → Character"), f, b, new RectangleF(84, 94, 132, 122), fmt);
                return;
            }
            float s = Math.Min(232f / img.Width, 236f / img.Height) * cfg.PngScale;
            s = Math.Min(s, (baseY - 4) / img.Height);
            float w = img.Width * s, h = img.Height * s;
            float bob = (float)Math.Sin(tt * 2.2) * (Sleeping ? 0.8f : 1.6f) + excite * 2.5f;
            var oldMode = g.InterpolationMode;
            g.InterpolationMode = InterpolationMode.HighQualityBilinear;
            if (Sleeping)
            {
                using (var ia = new System.Drawing.Imaging.ImageAttributes())
                {
                    var cm = new System.Drawing.Imaging.ColorMatrix { Matrix00 = 0.8f, Matrix11 = 0.8f, Matrix22 = 0.85f, Matrix33 = 1f, Matrix44 = 1f };
                    ia.SetColorMatrix(cm);
                    g.DrawImage(img, new[] { Gfx.P(150 - w / 2, baseY - h + bob), Gfx.P(150 + w / 2, baseY - h + bob), Gfx.P(150 - w / 2, baseY + bob) },
                        new RectangleF(0, 0, img.Width, img.Height), GraphicsUnit.Pixel, ia);
                }
            }
            else g.DrawImage(img, 150 - w / 2, baseY - h + bob, w, h);
            g.InterpolationMode = oldMode;
        }

        // Bong bóng chữ trên đầu (nhắc quyền Admin, tên nhân vật)
        void DrawBubble(Graphics g, string msg, Color fg, float alpha)
        {
            if (string.IsNullOrEmpty(msg)) return;
            var fmt = StringFormat.GenericTypographic;
            SizeF ts = g.MeasureString(msg, bubbleFont, 400, fmt);
            float w = ts.Width + 16, h = 18, x = 150 - w / 2, y = 22;
            int a = (int)(255 * Gfx.Clamp(alpha, 0, 1));
            Color bg = Gfx.C("2A2A35");
            using (var b = new SolidBrush(Color.FromArgb(70 * a / 255, 0, 0, 0))) using (var p = Gfx.RR(x, y + 2, w, h, 9)) g.FillPath(b, p);
            using (var b = new SolidBrush(Gfx.A(bg, a)))
            {
                using (var p = Gfx.RR(x, y, w, h, 9)) g.FillPath(b, p);
                g.FillPolygon(b, new[] { Gfx.P(144, y + h - 0.5f), Gfx.P(156, y + h - 0.5f), Gfx.P(150, y + h + 6) });
            }
            using (var b = new SolidBrush(Gfx.A(fg, a))) g.DrawString(msg, bubbleFont, b, x + 8, y + (h - ts.Height) / 2 - 0.5f, fmt);
        }

        // Hai bàn tay nhỏ gõ phím / cầm chuột (đi kèm nhân vật ảnh)
        void DrawArms(Graphics g)
        {
            if (pngIdle == null || !cfg.PngHands) return;
            Color hand = Gfx.C(cfg.HandCol);
            using (var rim = new Pen(Gfx.Lum(hand) > 0.5f ? Gfx.A(Gfx.Shade(hand, 0.55f), 200) : Color.FromArgb(150, 255, 255, 255), 2f))
            using (var b = new SolidBrush(hand))
            using (var hi = new SolidBrush(Color.FromArgb(90, 255, 255, 255)))
                foreach (var pw in new[] { left, right })
                {
                    g.FillEllipse(b, pw.X - 12, pw.Y - 8.5f, 24, 17);
                    g.DrawEllipse(rim, pw.X - 12, pw.Y - 8.5f, 24, 17);
                    g.FillEllipse(hi, pw.X - 7, pw.Y - 6, 8, 4);
                }
        }

        // ---------- Tên phím xếp hàng chạy ngang ----------
        // Mỗi phím bấm bay từ chỗ phím lên hàng phía trên bàn phím; hàng luôn canh giữa,
        // phím mới vào bên phải nên cả hàng trượt dần sang trái như chữ chạy.
        const int MaxPopups = 10;
        float coverK, eyeK;
        bool RowLabels { get { return cfg.LabelStyle != "up"; } }
        const float RowGap = 3f;
        static bool IsSpace(Popup p) { return p.Text == "Space"; }
        float PopW(Popup p) { return p.W > 0 ? p.W : IsSpace(p) ? 34 : 17; }
        // Nhãn từ đặt cố định giữa bàn phím / trên đầu mèo: không nằm trong hàng, không bay lên
        bool Pinned(Popup p) { return p.Word && cfg.WordPos != "key"; }
        string WordText(Popup p)
        {
            if (!p.Word) return p.Text;
            return cfg.WordCase == "upper" ? p.Text.ToUpper(L.Culture) : cfg.WordCase == "lower" ? p.Text.ToLower(L.Culture) : p.Text;
        }
        static Color Shade(Color c, float k, int a) { return Color.FromArgb(a, (int)(c.R * k), (int)(c.G * k), (int)(c.B * k)); }
        void LayoutPopupRow(float dt)
        {
            if (popups.Count == 0) return;
            float total = -RowGap;
            foreach (var p in popups) if (!Pinned(p)) total += PopW(p) + RowGap;
            float x = KX + KW / 2 - total / 2, rowY = KY - 24;
            float follow = 1f - (float)Math.Exp(-dt * 16);
            foreach (var p in popups)
            {
                if (Pinned(p)) continue;
                float w = PopW(p), tx = Gfx.Clamp(x, 4, W - 4 - w) + w / 2;
                if (!p.Placed) { p.Placed = true; p.RX = p.X; p.RY = p.Y; }
                p.RX += (tx - p.RX) * follow;
                p.RY += (rowY - p.RY) * follow;
                x += w + RowGap;
            }
        }

        void DrawPopups(Graphics g)
        {
            var fmt = StringFormat.GenericTypographic;
            bool row = RowLabels;
            foreach (var p in popups)
            {
                // Hiện đủ cfg.LabelSec giây: bay lên chậm dần rồi mờ đi ở đoạn cuối
                float dur = cfg.LabelSec, fade = Math.Min(0.35f, dur * 0.5f);
                float a = Gfx.Clamp((dur - p.Age) / fade, 0, 1);
                float pop = Math.Min(1f, p.Age / 0.08f);
                float y = p.Y - 22f * (1f - (float)Math.Exp(-p.Age * 3.5f)) - 10;
                // nhãn hình keycap trắng nhỏ; phím cách: keycap dài, không chữ
                bool space = row && IsSpace(p) && !p.Word, pinned = Pinned(p);
                string label = space ? "" : WordText(p);
                float ws = p.Word ? cfg.WordScale / 100f : 1f; // cỡ nhãn từ
                SizeF ts = g.MeasureString(label.Length > 0 ? label : " ", labelFont, 600, fmt);
                float h = 17, w = space ? 34 : Math.Max(h, ts.Width + 10);
                p.W = w * ws;
                float x = Gfx.Clamp(p.X - w / 2, 6, W - 6 - w);
                var state = g.Save();
                if (pinned)
                {
                    float ax, ay, half = w * ws / 2;
                    if (cfg.WordPos == "cat")
                    {
                        var hp = MiniCat.World(catX, CatY, catFacing, -16, -78);
                        ax = hp.X; ay = Math.Max(16, hp.Y + 12);
                    }
                    else { ax = KX + KW / 2; ay = KY - 58; } // cao hơn đầu mèo đang nằm trên bàn phím
                    g.TranslateTransform(Gfx.Clamp(ax, 6 + half, W - 6 - half), ay);
                }
                else if (row && p.Placed)
                {
                    // xếp hàng: nghiêng nhẹ khi đang bay lên, nằm thẳng khi đã vào hàng
                    float fly = Gfx.Clamp(1 - p.Age / 0.25f, 0, 1);
                    g.TranslateTransform(p.RX, p.RY);
                    g.RotateTransform(fly * ((p.Text.Length + (int)p.X) % 2 == 0 ? -14 : 14));
                }
                else g.TranslateTransform(x + w / 2, y + h / 2);
                float sc = (0.7f + 0.3f * pop) * ws;
                g.ScaleTransform(sc, sc);
                using (var b = new SolidBrush(Color.FromArgb((int)(50 * a), 0, 0, 0)))
                using (var path = Gfx.RR(-w / 2, -h / 2 + 3f, w, h, 4)) g.FillPath(b, path);
                // nhãn từ có màu riêng: mặt phím theo màu đó, chữ đen hoặc trắng cho dễ đọc
                bool own = p.Word && cfg.WordCol.Length == 6;
                Color face = own ? Gfx.C(cfg.WordCol) : Color.FromArgb(0xFB, 0xFB, 0xFC);
                Color side = own ? Shade(face, 0.72f, 255) : Color.FromArgb(0xC4, 0xC8, 0xD0);
                Color edge = own ? Shade(face, 0.55f, 255) : Color.FromArgb(0xA8, 0xAD, 0xB6);
                Color ink = own && (face.R * 299 + face.G * 587 + face.B * 114) / 1000 < 150 ? Color.White : Color.FromArgb(0x2A, 0x2B, 0x33);
                using (var b = new SolidBrush(Color.FromArgb((int)(255 * a), side)))
                using (var path = Gfx.RR(-w / 2, -h / 2 + 1.8f, w, h, 4)) g.FillPath(b, path);
                using (var b = new SolidBrush(Color.FromArgb((int)(255 * a), face)))
                using (var pen = new Pen(Color.FromArgb((int)(220 * a), edge), 0.9f))
                using (var path = Gfx.RR(-w / 2, -h / 2, w, h, 4))
                {
                    g.FillPath(b, path);
                    g.DrawPath(pen, path);
                }
                using (var b = new SolidBrush(Color.FromArgb((int)(255 * a), ink)))
                {
                    if (space) g.FillRectangle(b, -8, 1.5f, 16, 1.6f); // vạch ⎵ trên phím cách
                    else g.DrawString(label, labelFont, b, -ts.Width / 2, -ts.Height / 2 - 0.5f, fmt);
                }
                g.Restore(state);
            }
        }

        void DrawHearts(Graphics g)
        {
            foreach (var h in hearts)
            {
                if (h.Age < 0) continue;
                float a = h.Age < 0.2f ? h.Age / 0.2f : 1f - (h.Age - 0.2f) / 1.2f;
                float x = h.X + h.Drift * h.Age + (float)Math.Sin(h.Age * 6) * 3;
                float y = h.Y - h.Age * 34;
                DrawHeart(g, x, y, 13, Color.FromArgb((int)(255 * Math.Max(0, a)), 240, 98, 120));
            }
        }

        static void DrawHeart(Graphics g, float cx, float cy, float s, Color col)
        {
            using (var path = new GraphicsPath())
            {
                path.AddBezier(cx, cy + s * 0.35f, cx - s * 0.9f, cy - s * 0.25f, cx - s * 0.45f, cy - s * 0.85f, cx, cy - s * 0.35f);
                path.AddBezier(cx, cy - s * 0.35f, cx + s * 0.45f, cy - s * 0.85f, cx + s * 0.9f, cy - s * 0.25f, cx, cy + s * 0.35f);
                path.CloseFigure();
                using (var b = new SolidBrush(col)) g.FillPath(b, path);
                using (var b = new SolidBrush(Color.FromArgb(col.A * 2 / 3, 255, 255, 255))) g.FillEllipse(b, cx - s * 0.42f, cy - s * 0.5f, s * 0.22f, s * 0.16f);
            }
        }

        void DrawZzz(Graphics g, float tt)
        {
            for (int i = 0; i < 3; i++)
            {
                float ph = (tt * 0.45f + i / 3f) % 1f;
                float a = (float)Math.Sin(ph * Math.PI);
                float x = 206 + ph * 26, y = 86 - ph * 44;
                if (pngIdle == null) { var hd = MiniCat.Head(catX, CatY, catFacing); x = hd.X + 12 + ph * 22; y = hd.Y - 6 - ph * 36; } // Zzz bay lên từ đầu mèo
                var st = g.Save();
                g.TranslateTransform(x, y);
                g.ScaleTransform(0.6f + ph * 0.7f, 0.6f + ph * 0.7f);
                using (var b = new SolidBrush(Color.FromArgb((int)(210 * a), kb.Neon ? kb.Accent2 : Gfx.C("7C8CE6"))))
                    g.DrawString("z", zFont, b, 0, 0);
                g.Restore(st);
            }
        }

        void Present()
        {
            if (frameDc != IntPtr.Zero)
            {
                var size = new Native.SIZE(frame.Width, frame.Height);
                var src = new Native.POINT(0, 0);
                var dst = new Native.POINT(Left, Top);
                var blend = new Native.BLENDFUNCTION { BlendOp = 0, BlendFlags = 0, SourceConstantAlpha = (byte)(255 * Gfx.Clamp(cfg.Opacity, 0.2f, 1f)), AlphaFormat = 1 };
                Native.UpdateLayeredWindow(Handle, IntPtr.Zero, ref dst, ref size, frameDc, ref src, 0, ref blend, 2 /*ULW_ALPHA*/);
                return;
            }
            IntPtr screenDc = Native.GetDC(IntPtr.Zero);
            IntPtr memDc = Native.CreateCompatibleDC(screenDc);
            IntPtr hBmp = IntPtr.Zero, old = IntPtr.Zero;
            try
            {
                hBmp = frame.GetHbitmap(Color.FromArgb(0));
                old = Native.SelectObject(memDc, hBmp);
                var size = new Native.SIZE(frame.Width, frame.Height);
                var src = new Native.POINT(0, 0);
                var dst = new Native.POINT(Left, Top);
                var blend = new Native.BLENDFUNCTION { BlendOp = 0, BlendFlags = 0, SourceConstantAlpha = (byte)(255 * Gfx.Clamp(cfg.Opacity, 0.2f, 1f)), AlphaFormat = 1 };
                Native.UpdateLayeredWindow(Handle, screenDc, ref dst, ref size, memDc, ref src, 0, ref blend, 2 /*ULW_ALPHA*/);
            }
            finally
            {
                if (hBmp != IntPtr.Zero) { Native.SelectObject(memDc, old); Native.DeleteObject(hBmp); }
                Native.DeleteDC(memDc);
                Native.ReleaseDC(IntPtr.Zero, screenDc);
            }
        }
    }
}
