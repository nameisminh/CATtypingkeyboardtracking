// Cửa sổ mèo: xuất ảnh xem trước/ảnh chụp Cài đặt và menu (dòng lệnh --preview, --settings-shot, --menu-shot; để kiểm tra).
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
        // ---------- Xuất ảnh xem trước (dùng để kiểm tra) ----------
        // mode: null hoặc "kb" = các mẫu bàn phím (chưa có ảnh nhân vật), "png:<file>" = thử nhân vật ảnh
        // (chỉ thay đổi trong bộ nhớ, không lưu thiết lập)
        public static void ExportPreview(string path, string lang, string mode = null)
        {
            var f = new CatForm();
            if (lang != null) L.Set(lang);
            f.sayT = 0;   // ảnh xem trước không kèm bong bóng chữ chuỗi ngày lúc mở app
            bool png = mode != null && mode.StartsWith("png:");
            if (mode == "popups")
            {
                // bảng chọn màu + bảng chọn nét mặt (để kiểm tra giao diện)
                var cp = new ColorPopup(Gfx.C("F28C28")) { Location = new Point(-3000, -3000) };
                var fp = new FacePopup(f, "save", delegate(int? x) { }) { Location = new Point(-3000, -3000) };
                using (var sheet = new Bitmap(cp.Width + fp.Width + 30, Math.Max(cp.Height, fp.Height) + 20))
                using (var g = Graphics.FromImage(sheet))
                using (var a = new Bitmap(cp.Width, cp.Height))
                using (var b = new Bitmap(fp.Width, fp.Height))
                {
                    g.Clear(Gfx.C("808080"));
                    cp.DrawToBitmap(a, new Rectangle(0, 0, cp.Width, cp.Height));
                    fp.DrawToBitmap(b, new Rectangle(0, 0, fp.Width, fp.Height));
                    g.DrawImage(a, 10, 10); g.DrawImage(b, cp.Width + 20, 10);
                    sheet.Save(path);
                }
                cp.Dispose(); fp.Dispose();
                f.tray.Visible = false; f.tray.Dispose();
                return;
            }            if (mode == "mice")
            {
                // mọi kiểu chuột, mỗi hàng một màu
                string[] styles = { "inkwhite", "rgb", "carbon", "milkpink" };
                const int cs = 180;
                using (var sheet = new Bitmap(cs * Desk.MouseShapeCount, cs * styles.Length))
                using (var g = Graphics.FromImage(sheet))
                {
                    g.Clear(Gfx.C("EEF1F6"));
                    for (int r = 0; r < styles.Length; r++)
                        for (int i = 0; i < Desk.MouseShapeCount; i++)
                            using (var b = Desk.MousePreview(KbStyle.Find(styles[r]), i, cs)) g.DrawImage(b, i * cs, r * cs);
                    sheet.Save(path);
                }
                f.tray.Visible = false; f.tray.Dispose();
                return;
            }
            if (mode == "outfits")
            {
                // mọi trang phục trên nhiều giống + dáng mèo, rồi các tư thế (gõ phím, vươn tới chuột, ngủ, quay mặt / bị xách), đổi màu
                string[] ids = new string[CatAcc.BodyIds.Length - 1];
                Array.Copy(CatAcc.BodyIds, 1, ids, 0, ids.Length);
                string only = Environment.GetEnvironmentVariable("MEO_OUTFITS");   // chỉ xem vài bộ: MEO_OUTFITS=aodai,sieunhan
                if (!string.IsNullOrEmpty(only)) ids = only.Split(',');
                string[] looks = { "trang", "cam", "den", "batu", "muop", "xiem", "mainecoon", "tamthe", "nga", "bosua" };
                string[] shapes = { L.T("thường", "normal"), L.T("mũm mĩm", "chubby"), L.T("thon", "slim"), L.T("chibi", "chibi"), L.T("mèo con", "kitten") };
                string[] poses = { L.T("gõ phím", "typing"), L.T("cầm chuột", "on the mouse"), L.T("ngủ", "asleep"), L.T("bị xách", "held") };
                const int cw = 330, ch = 250, ocols = 4;
                int nPose = 12, ocount = ids.Length + nPose + 2;
                var none = new Dictionary<string, Color>();
                // cầm chuột: đích chân lấy đúng chỗ con chuột trong cảnh thật (mèo nằm sát mép bàn phím, chân thò xuống)
                f.layout = new KeyLayout("60"); f.SetupPaws(); f.mouseNear = 1;
                float rx = Desk.MouseX + f.MDX - f.PawSeatX, ry = Desk.MouseY - 5 + f.MDY - f.CatY;
                using (var sheet = new Bitmap(cw * ocols, ch * ((ocount + ocols - 1) / ocols)))
                using (var g = Graphics.FromImage(sheet))
                using (var font = AppFonts.Std(13f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (var tb = new SolidBrush(Gfx.C("40444F")))
                using (var desk = new SolidBrush(Gfx.C("D6DBE4")))
                {
                    g.Clear(Gfx.C("EEF1F6"));
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = TextRenderingHint.AntiAlias;
                    for (int i = 0; i < ocount; i++)
                    {
                        int pose = -1, shape;
                        var a = new CatAcc { Num = Environment.GetEnvironmentVariable("MEO_NUM") ?? "" };
                        string title;
                        CatColors lk;
                        if (i < ids.Length)
                        {
                            a.Body = ids[i]; shape = i % 5; lk = CatColors.Find(looks[i % looks.Length]);
                            title = CatAcc.Name(ids[i]) + " · " + shapes[shape];
                        }
                        else if (i < ids.Length + nPose)
                        {
                            int j = i - ids.Length; pose = j % 4; shape = j / 4 == 1 ? 3 : 0;
                            a.Body = ids[(j * 3 + 1) % ids.Length]; lk = CatColors.Find(looks[(j + 3) % looks.Length]);
                            title = CatAcc.Name(a.Body) + " · " + poses[pose];
                        }
                        else
                        {
                            int j = i - ids.Length - nPose; shape = j == 0 ? 1 : 4;
                            a.Body = j == 0 ? "hoodie" : "aolen"; a.BodyCol = Gfx.C(j == 0 ? "6CC08B" : "5B7BD5"); a.Head = j == 0 ? "" : "mulen"; a.Neck = j == 0 ? "chuong" : "";
                            lk = CatColors.Find(j == 0 ? "cam" : "trang");
                            title = L.T("Đổi màu + phối đồ", "Recolor + mix");
                        }
                        lk = SkinPaint.ApplyCat(lk, none, 0, shape, 0, false);
                        var st = g.Save();
                        g.TranslateTransform((i % ocols) * cw, (i / ocols) * ch);
                        g.DrawString(title, font, tb, 8, 6);
                        g.FillRectangle(desk, 10, ch - 26, cw - 20, 14);
                        g.TranslateTransform(cw / 2 + 8, ch - 26);
                        g.ScaleTransform(3.4f, 3.4f);
                        int facing = -1, face = MiniCat.FaceNormal;
                        float tap = 0, reach = 0, breath = 0.6f;
                        if (pose == 0) { tap = 1; face = MiniCat.FaceFocus; }
                        if (pose == 1)
                        {
                            reach = 1;
                            using (var mb = new SolidBrush(Gfx.C("FAFAFA"))) using (var mo = new Pen(MiniCat.Ink, 1.4f))
                            { g.FillEllipse(mb, rx - 8, ry - 3, 16, 11); g.DrawEllipse(mo, rx - 8, ry - 3, 16, 11); }
                        }
                        if (pose == 2) { face = MiniCat.FaceSleep; breath = 1.2f; }
                        if (pose == 3) { facing = 1; face = MiniCat.FaceHappy; g.TranslateTransform(0, -10); g.RotateTransform(-14); }
                        MiniCat.DrawTail(g, lk, 0, 0, facing, 0, 0, 0, 1.3f);
                        MiniCat.DrawBody(g, lk, 0, 0, facing, face, false, 0, tap, false, breath, 0, 0, 1.3f, a, reach, rx, ry, 0);
                        g.Restore(st);
                    }
                    sheet.Save(path);
                }
                f.tray.Visible = false; f.tray.Dispose();
                return;
            }
            if (mode == "breeds")
            {
                // tất cả loại mèo, phóng to
                f.cfg.Png1 = ""; f.LoadPngs(); f.layout = new KeyLayout("60"); f.SetupPaws();
                f.catFacing = -1; f.catX = 150; f.tapT = 0; f.tailK = 0; f.catWalking = false; f.t = 100; f.lastInput = 100;
                const int cw = 210, ch = 170;
                int nb = CatColors.All.Length;
                using (var sheet = new Bitmap(cw * 4, ch * ((nb + 3) / 4)))
                using (var g = Graphics.FromImage(sheet))
                using (var font = AppFonts.Std(13f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (var tb = new SolidBrush(Gfx.C("40444F")))
                {
                    g.Clear(Gfx.C("EEF1F6"));
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = TextRenderingHint.AntiAlias;
                    for (int i = 0; i < nb; i++)
                    {
                        f.catLook = CatColors.All[i];
                        var st = g.Save();
                        g.TranslateTransform((i % 4) * cw, (i / 4) * ch);
                        g.DrawString(f.catLook.DisplayName, font, tb, 8, 6);
                        g.TranslateTransform(cw / 2, ch - 22);
                        g.ScaleTransform(2.5f, 2.5f);
                        g.TranslateTransform(-f.catX + 6, -f.CatY);
                        f.DrawMiniCat(g, 100.3f);
                        g.Restore(st);
                    }
                    sheet.Save(path);
                }
                f.tray.Visible = false; f.tray.Dispose();
                return;
            }
            if (mode == "acc")
            {
                // mọi phụ kiện, mỗi ô một món (mèo trắng, mèo mun, Ba Tư, lông xù xen kẽ)
                f.cfg.Png1 = ""; f.LoadPngs(); f.layout = new KeyLayout("60"); f.SetupPaws();
                f.catFacing = -1; f.catX = 150; f.tapT = 0; f.tailK = 0; f.catWalking = false; f.t = 100; f.lastInput = 100;
                var items = new List<CatAcc>();
                foreach (var h in CatAcc.HeadIds) if (h != "") items.Add(new CatAcc { Head = h });
                foreach (var n2 in CatAcc.NeckIds) if (n2 != "") items.Add(new CatAcc { Neck = n2 });
                foreach (var fc in CatAcc.FaceIds) if (fc != "") items.Add(new CatAcc { Face = fc });
                items.Add(new CatAcc { Head = "vuongmien", Neck = "chuong", Face = "kinhtim" });
                items.Add(new CatAcc { Head = "tainghe", Neck = "khan", Face = "kinhram" });
                // đổi màu + hiệu ứng
                items.Add(new CatAcc { Head = "mulen", Neck = "bandana", HeadCol = Gfx.C("F2558A"), NeckCol = Gfx.C("47B881") });
                items.Add(new CatAcc { Head = "tainghe", Face = "kinhtron", HeadCol = Gfx.C("FFB547"), FaceCol = Gfx.C("D94F8C") });
                items.Add(new CatAcc { Head = "vuongmien", Neck = "chuong", Fx = "laplanh" });
                items.Add(new CatAcc { Head = "haoquang", Neck = "huychuong", Fx = "phatsang" });
                items.Add(new CatAcc { Head = "mutiec", Neck = "nobuom", Face = "kinhtim", Fx = "cauvong" });
                items.Add(new CatAcc { Head = "no", Neck = "chuong", Fx = "nhun" });
                string[] looks = { "trang", "den", "batu", "mainecoon", "tamthe", "xiem" };
                const int cw = 210, ch = 175;
                using (var sheet = new Bitmap(cw * 4, ch * ((items.Count + 3) / 4)))
                using (var g = Graphics.FromImage(sheet))
                using (var font = AppFonts.Std(13f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (var tb = new SolidBrush(Gfx.C("40444F")))
                {
                    g.Clear(Gfx.C("EEF1F6"));
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = TextRenderingHint.AntiAlias;
                    for (int i = 0; i < items.Count; i++)
                    {
                        var a = items[i];
                        f.catAcc = a; f.catLook = CatColors.Find(looks[i % looks.Length]);
                        string nm = a.Fx != "" ? CatAcc.FxName(a.Fx) : !a.HeadCol.IsEmpty ? L.T("Đổi màu", "Recolored")
                            : a.Head != "" && a.Neck != "" ? L.T("Phối đồ", "Mix") : CatAcc.Name(a.Head + a.Neck + a.Face);
                        var st = g.Save();
                        g.TranslateTransform((i % 4) * cw, (i / 4) * ch);
                        g.DrawString(nm, font, tb, 8, 6);
                        g.TranslateTransform(cw / 2, ch - 22);
                        g.ScaleTransform(2.5f, 2.5f);
                        g.TranslateTransform(-f.catX + 6, -f.CatY);
                        f.DrawMiniCat(g, 100.3f);
                        g.Restore(st);
                    }
                    sheet.Save(path);
                }
                f.tray.Visible = false; f.tray.Dispose();
                return;
            }
            if (mode == "faces")
            {
                // tất cả biểu cảm của mèo trắng, phóng to 3 lần
                f.cfg.Png1 = ""; f.LoadPngs(); f.layout = new KeyLayout("60"); f.SetupPaws(); f.ResolveLook();
                f.catFacing = -1; f.catX = 150; f.tapT = 0; f.tailK = 0; f.catWalking = false; f.t = 100; f.lastInput = 100;
                string[] names = { "Bình thường", "Chớp mắt", "Vui", "Giận", "Khinh khỉnh", "Buồn ngủ", "Ngủ", "Gõ nhanh",
                    "Giật mình", "Lo lắng", "Yêu", "Chóng mặt", "Tự hào", "Nháy mắt", "Tò mò", "Buồn",
                    "Cười lớn (haha)", "Khóc (huhu)", "Ngại (vuốt lâu)", "Ngầu (combo 50)", "Ngáp", "Tập trung (combo 60)", "Thoải mái (được vuốt)" };
                const int cw = 210, ch = 190;
                using (var sheet = new Bitmap(cw * 4, ch * ((MiniCat.FaceCount + 3) / 4)))
                using (var g = Graphics.FromImage(sheet))
                using (var font = AppFonts.Std(13f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (var tb = new SolidBrush(Gfx.C("40444F")))
                {
                    g.Clear(Gfx.C("EEF1F6"));
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = TextRenderingHint.AntiAlias;
                    for (int i = 0; i < MiniCat.FaceCount; i++)
                    {
                        f.forceFace = i;
                        var st = g.Save();
                        g.TranslateTransform((i % 4) * cw, (i / 4) * ch);
                        g.DrawString(names[i], font, tb, 8, 6);
                        g.TranslateTransform(cw / 2, ch - 20);
                        g.ScaleTransform(2.6f, 2.6f);
                        g.TranslateTransform(-f.catX + 6, -f.CatY);
                        f.DrawMiniCat(g, 100.3f + i * 0.07f);
                        g.Restore(st);
                    }
                    sheet.Save(path);
                }
                f.tray.Visible = false; f.tray.Dispose();
                return;
            }
            if (mode == "mouse")
            {
                // Mèo dùng chuột: thò chân (đang vươn / đặt hẳn lên chuột), vươn đuôi; ở 3 màu lông
                f.cfg.Png1 = ""; f.LoadPngs(); f.cfg.PetName = "";
                f.cfg.KbStyleId = KbStyle.All[0].Id; f.layout = new KeyLayout("60"); f.SetupPaws(); f.ResolveLook();
                using (var sheet = new Bitmap((int)W * 3, (int)H * 2))
                using (var g = Graphics.FromImage(sheet))
                {
                    g.Clear(Gfx.C("EEF1F6"));
                    for (int i = 0; i < 6; i++)
                    {
                        // 6 lúc khều chuột: đặt chân (nhìn xuống chân), bấm (vui), chuột phải (ngạc nhiên), bấm đúp (cười), cuộn (tò mò), cuộn mãi (chóng mặt)
                        int[] faces = { MiniCat.FaceNormal,MiniCat.FaceHappy, MiniCat.FaceSurprised, MiniCat.FaceLaugh, MiniCat.FaceCurious, MiniCat.FaceDizzy };
                        f.t = 100; f.lastInput = 100; f.mouseT = 100; f.tapT = 0; f.catWalking = false;
                        f.clickL = i == 1 || i == 3 ? 1 : 0; f.clickR = i == 2 ? 1 : 0;
                        f.popups.Clear(); f.hearts.Clear(); f.fxs.Clear(); foreach (var k in f.keys) k.Glow = 0;
                        f.cfg.CatCol = CatColors.All[(i / 3) * 2 % CatColors.All.Length].Id; f.ResolveLook();
                        f.catX = f.PawSeatX; f.catFacing = Desk.MouseRight ? 1 : -1; f.pawK = 1f; f.tailK = 0f;
                        f.forceFace = faces[i];
                        f.mouseNear = 1; f.lookX = -3.6f; f.lookY = 3.2f; // nhìn xuống chân
                        var st = g.Save();
                        g.TranslateTransform((i % 3) * W, (i / 3) * H);
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        g.TextRenderingHint = TextRenderingHint.AntiAlias;
                        f.DrawScene(g);
                        g.Restore(st);
                        f.clickL = f.clickR = 0;
                    }
                    f.forceFace = -1;
                    sheet.Save(path);
                }
                f.tray.Visible = false; f.tray.Dispose();
                return;
            }
            if (mode == "hold")
            {
                // Nhấc mèo: xách lên, đung đưa trái / phải, đang rơi, vừa đáp xuống chỗ mới
                f.cfg.Png1 = ""; f.LoadPngs(); f.cfg.PetName = "";
                f.cfg.KbStyleId = KbStyle.All[0].Id; f.layout = new KeyLayout("60"); f.SetupPaws(); f.ResolveLook();
                using (var sheet = new Bitmap((int)W * 3, (int)H * 2))
                using (var g = Graphics.FromImage(sheet))
                {
                    g.Clear(Gfx.C("EEF1F6"));
                    float[] hx = { 150, 110, 200, 180, 230, 120 }, hy = { 120, 90, 110, 150, 0, 0 }, sa = { 0, 0.7f, -0.6f, 0.1f, 0, 0 };
                    int[] modes = { 1, 1, 1, 2, 0, 0 };
                    for (int i = 0; i < 6; i++)
                    {
                        f.t = 100; f.lastInput = 100; f.mouseT = 0; f.tapT = 0; f.catWalking = false; f.moodT = 0;
                        f.popups.Clear(); f.hearts.Clear(); f.fxs.Clear(); foreach (var k in f.keys) k.Glow = 0;
                        f.cfg.CatCol = CatColors.All[i % 3 * 2 % CatColors.All.Length].Id; f.ResolveLook();
                        f.catFacing = i % 2 == 0 ? -1 : 1; f.pawK = 0; f.tailK = 0;
                        f.holdMode = modes[i]; f.holdX = hx[i]; f.holdY = hy[i]; f.swingA = sa[i]; f.swingV = i == 1 ? 3 : 0;
                        f.holdTilt = modes[i] == 1 ? 0.16f : 0.05f; f.landT = 0;
                        f.catX = hx[i];
                        if (i == 4) { f.landX = 210; f.Land(); f.landT = 0.22f; f.moodT = 0; }
                        if (i == 5) { f.landX = 100; f.Land(); f.landT = 0; }
                        var st = g.Save();
                        g.TranslateTransform((i % 3) * W, (i / 3) * H);
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        g.TextRenderingHint = TextRenderingHint.AntiAlias;
                        f.DrawScene(g);
                        g.Restore(st);
                    }
                    f.holdMode = 0;
                    sheet.Save(path);
                }
                f.tray.Visible = false; f.tray.Dispose();
                return;
            }
            if (mode == "cat")
            {
                // 6 trạng thái của mèo trắng: gõ J, đang chạy, đuôi cầm chuột, vui, giận, ngủ
                f.cfg.Png1 = ""; f.LoadPngs(); f.cfg.PetName = "";
                f.cfg.KbStyleId = KbStyle.All[0].Id; f.layout = new KeyLayout("60"); f.SetupPaws(); f.ResolveLook();
                using (var sheet = new Bitmap((int)W * 3, (int)H * 2))
                using (var g = Graphics.FromImage(sheet))
                {
                    g.Clear(Gfx.C("EEF1F6"));
                    for (int i = 0; i < 6; i++)
                    {
                        f.t = 100; f.lastInput = 100; f.mouseT = -10; f.happyT = 0; f.angryT = 0; f.tapT = 0; f.tailK = 0; f.catWalking = false;
                        f.popups.Clear(); f.hearts.Clear(); f.fxs.Clear(); foreach (var k in f.keys) k.Glow = 0;
                        f.cfg.CatCol = CatColors.All[i % CatColors.All.Length].Id; f.ResolveLook();
                        var kc = f.keyMap[i == 1 ? 'A' : 'J'];
                        f.catFacing = i == 1 ? -1 : 1;
                        f.catX = f.ClampCat(kc.CX + f.catFacing * MiniCat.FrontPawX);
                        if (i == 0)
                        {
                            kc.Glow = 1; f.tapT = 0.2f; f.popups.Add(new Popup { Text = "J", X = kc.CX, Y = kc.Y - 6, Age = 0.15f });
                            f.SpawnTypeFx(kc.CX, kc.CY);
                            foreach (var e in f.fxs) { e.Age = 0.2f; e.X += e.VX * 0.25f; e.Y += e.VY * 0.25f; }
                        }
                        if (i == 1)
                        {
                            f.catX += 30; f.catWalking = true; f.catWalk = 0.2f;
                            for (int j = 0; j < 4; j++)
                            {
                                var foot = MiniCat.World(f.catX, f.CatY, f.catFacing, 26, -1);
                                f.fxs.Add(new Fx { Kind = 0, X = foot.X + 7 * j, Y = foot.Y - 3 * j, Life = 0.45f, Age = 0.1f * j, Size = 3.5f, Col = Gfx.C("D9DCE4") });
                            }
                        }
                        if (i == 2) { f.mouseT = 100; f.tailK = 1; f.clickL = 1; }
                        if (i == 3) { f.happyT = 1; f.SpawnHeart(); f.SpawnHeart(); foreach (var h in f.hearts) h.Age = 0.4f; }
                        if (i == 4) f.angryT = 2;
                        if (i == 5) f.lastInput = 0;
                        var st = g.Save();
                        g.TranslateTransform((i % 3) * W, (i / 3) * H);
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        g.TextRenderingHint = TextRenderingHint.AntiAlias;
                        f.DrawScene(g);
                        g.Restore(st);
                        f.clickL = 0;
                    }
                    sheet.Save(path);
                }
                f.tray.Visible = false; f.tray.Dispose();
                return;
            }
            if (mode == "led")
            {
                // hiệu ứng LED mới + chuột bên phải (bàn phím nhỏ / to, thò chân / vươn đuôi)
                f.cfg.Png1 = ""; f.LoadPngs(); f.cfg.PetName = ""; f.cfg.Labels = false;
                f.cfg.KbStyleId = KbStyle.All[0].Id; f.cfg.CatCol = "trang"; f.cfg.AccHead = ""; f.cfg.AccNeck = ""; f.cfg.AccFace = ""; f.cfg.AccBody = ""; f.cfg.AccFx = "";
                using (var sheet = new Bitmap((int)W * 4, (int)H * 2))
                using (var g = Graphics.FromImage(sheet))
                using (var font = AppFonts.Std(13f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (var tb = new SolidBrush(Gfx.C("40444F")))
                {
                    g.Clear(Gfx.C("EEF1F6"));
                    string[] fx = { "doimau", "quet", "chuthap", "lua" };
                    for (int i = 0; i < 8; i++)
                    {
                        Desk.MouseRight = i >= 4; Desk.MouseHidden = i == 7; f.cfg.MouseOn = i != 7;
                        f.layout = new KeyLayout(i == 5 || i == 7 ? "108" : "65"); f.SetupPaws();
                        f.t = 100; f.lastInput = 100; f.mouseT = -10; f.tapT = 0; f.tailK = 0; f.pawK = 0; f.catWalking = false;
                        f.popups.Clear(); f.hearts.Clear(); f.fxs.Clear(); Desk.Ripples.Clear(); foreach (var k in f.keys) k.Glow = 0;
                        f.cfg.KbFx = i < 4 ? fx[i] : ""; f.cfg.MouseStyle = i == 6 ? "tail" : "paw";
                        f.ResolveLook();
                        Desk.Fx = f.cfg.KbFx;
                        string title = i < 4 ? Desk.FxName(fx[i]) : (i == 7 ? "Tắt chuột" : "Chuột phải · " + f.layout.Id + (i == 6 ? " · đuôi" : ""));
                        var kc = f.keyMap['G'];
                        if (fx.Length > i && fx[i] == "chuthap") Desk.Ripples.Add(new Desk.Ripple { X = kc.CX, Y = kc.CY, Age = 0.3f });
                        f.catFacing = 1; f.catX = f.ClampCat(kc.CX + f.catFacing * MiniCat.FrontPawX);
                        if (i >= 4)
                        {
                            f.mouseT = 100; f.mouseNear = 1;
                            if (i == 6) { f.tailK = 1; f.catFacing = -1; }
                            else { f.catX = f.PawSeatX; f.catFacing = 1; f.pawK = 1; f.right.X = Desk.MouseX; f.right.Y = Desk.MouseY - 5; }
                        }
                        var st = g.Save();
                        g.TranslateTransform((i % 4) * W, (i / 4) * H);
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        g.TextRenderingHint = TextRenderingHint.AntiAlias;
                        g.DrawString(title, font, tb, 8, 6);
                        f.DrawScene(g);
                        g.Restore(st);
                    }
                    sheet.Save(path);
                }
                Desk.Fx = ""; Desk.MouseRight = false; Desk.MouseHidden = false;
                f.tray.Visible = false; f.tray.Dispose();
                return;
            }
            if (mode == "fx")
            {
                // hiệu ứng bàn phím, góc nghiêng, hiệu ứng gõ, chuột
                f.cfg.Png1 = ""; f.LoadPngs(); f.cfg.PetName = ""; f.cfg.Labels = false;
                f.cfg.KbStyleId = KbStyle.All[0].Id; f.cfg.CatCol = "trang"; f.cfg.AccHead = ""; f.cfg.AccNeck = ""; f.cfg.AccFace = ""; f.cfg.AccBody = ""; f.cfg.AccFx = "";
                f.layout = new KeyLayout("65"); f.SetupPaws();
                string[] titles = new string[16];
                using (var sheet = new Bitmap((int)W * 4, (int)H * 4))
                using (var g = Graphics.FromImage(sheet))
                using (var font = AppFonts.Std(13f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (var tb = new SolidBrush(Gfx.C("40444F")))
                {
                    g.Clear(Gfx.C("EEF1F6"));
                    for (int i = 0; i < 16; i++)
                    {
                        f.t = 100; f.lastInput = 100; f.mouseT = -10; f.tapT = 0; f.tailK = 0; f.catWalking = false;
                        f.popups.Clear(); f.hearts.Clear(); f.fxs.Clear(); Desk.Ripples.Clear(); foreach (var k in f.keys) k.Glow = 0;
                        f.cfg.KbTilt = 0; f.cfg.KbFx = ""; f.cfg.MShape = -1; f.cfg.MLight = 0; f.cfg.MWire = true; f.cfg.MCol = "";
                        f.cfg.TypeFx = "sao"; f.cfg.TypeFxCol = ""; f.cfg.KbStyleId = KbStyle.All[0].Id;
                        var kc = f.keyMap['G'];
                        string title = "";
                        switch (i)
                        {
                            case 0: f.cfg.KbTilt = -10; title = "Nghiêng ↺ 10°"; break;
                            case 1: f.cfg.KbTilt = 20; title = "Nghiêng ↻ 20°"; break;
                            case 2: f.cfg.KbFx = "gon"; Desk.Ripples.Add(new Desk.Ripple { X = kc.CX, Y = kc.CY, Age = 0.22f }); title = "Gợn sóng"; break;
                            case 3: f.cfg.KbFx = "nay"; Desk.Ripples.Add(new Desk.Ripple { X = kc.CX, Y = kc.CY, Age = 0.18f }); title = "Phím nảy"; break;
                            case 4: f.cfg.KbFx = "song"; title = "Sóng màu"; break;
                            case 5: f.cfg.KbFx = "mua"; f.cfg.KbStyleId = "neon"; title = "Mưa đèn (neon)"; break;
                            case 6: f.cfg.KbFx = "luu"; title = "Đèn lưu";
                                { int j = 0; foreach (char ch in "HELO") f.keyMap[ch].Glow = 1f - j++ * 0.22f; } break;
                            case 7: f.cfg.KbFx = "tho"; title = "Nhịp thở"; break;
                            case 8: case 9: case 10: case 11: case 12: case 13:
                                f.cfg.TypeFx = TypeFxIds[i - 8]; title = "Gõ: " + TypeFxName(TypeFxIds[i - 8]);
                                if (i == 12) f.cfg.TypeFxCol = "7CC6FF";
                                break;
                            case 14: f.cfg.MShape = 3; f.cfg.MLight = 1; f.cfg.MWire = false; f.cfg.MCol = "FFE3EC"; title = "Chuột tai mèo, RGB, không dây"; break;
                            case 15: f.cfg.MShape = 4; f.cfg.MLight = 2; f.cfg.KbStyleId = "rgb"; title = "Chuột tròn, đèn phím"; break;
                        }
                        f.ResolveLook();
                        f.catFacing = 1; f.catX = f.ClampCat(kc.CX + f.catFacing * MiniCat.FrontPawX);
                        if (i >= 8 && i <= 13)
                        {
                            kc.Glow = 1; f.tapT = 0.2f;
                            f.SpawnTypeFx(kc.CX, kc.CY);
                            float age = i == 9 || i == 13 || i == 10 ? 0.5f : 0.25f;
                            foreach (var e in f.fxs) { e.Age = Math.Min(age, e.Life * 0.6f); e.X += e.VX * age; e.Y += e.VY * age; }
                        }
                        if (i >= 14) { f.mouseT = 100; f.tailK = 1; }
                        var st = g.Save();
                        g.TranslateTransform((i % 4) * W, (i / 4) * H);
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        g.TextRenderingHint = TextRenderingHint.AntiAlias;
                        g.DrawString(title, font, tb, 8, 6);
                        f.DrawScene(g);
                        g.Restore(st);
                    }
                    sheet.Save(path);
                }
                Desk.Fx = "";
                f.tray.Visible = false; f.tray.Dispose();
                return;
            }
            string[] kbx = mode != null && mode.StartsWith("kbx:") ? mode.Split(':') : null; // "kbx:<bố cục>:<mẫu>": một ô
            if (kbx != null && kbx.Length >= 3)
            {
                f.cfg.Png1 = ""; f.LoadPngs();
                f.cfg.KbStyleId = kbx[2];
                f.layout = new KeyLayout(kbx[1]); f.SetupPaws(); f.ResolveLook();
                f.t = 100.0; f.lastInput = 100.0;
                var key = f.keyMap['K']; key.Glow = 1f; f.right.X = key.CX; f.right.Y = key.CY;
                f.left.X = f.left.RestX; f.left.Y = f.left.RestY;
                using (var one = new Bitmap((int)W * 2, (int)H * 2))
                using (var g1 = Graphics.FromImage(one))
                {
                    g1.Clear(Gfx.C("EEF1F6"));
                    g1.SmoothingMode = SmoothingMode.AntiAlias;
                    g1.TextRenderingHint = TextRenderingHint.AntiAlias;
                    g1.ScaleTransform(2, 2);
                    f.DrawScene(g1);
                    one.Save(path);
                }
                f.tray.Visible = false; f.tray.Dispose();
                return;
            }
            if (mode == "meter")
            {
                // đồng hồ fps / CPU ở 3 chỗ: góc mèo, trên bàn phím, tự kéo (giữa bên phải)
                f.cfg.Png1 = ""; f.LoadPngs(); f.cfg.PetName = ""; f.cfg.KbStyleId = KbStyle.All[0].Id; f.ResolveLook();
                f.cfg.ShowMeter = true; f.MeterText = "60 fps · 60 Hz · CPU 0.8%";
                string[] pos = { "tl", "kb", "custom" };
                float sc = f.S;
                using (var sheet = new Bitmap((int)(W * sc) * 3, (int)(H * sc)))
                using (var g = Graphics.FromImage(sheet))
                {
                    g.Clear(Gfx.C("8A93A6"));
                    for (int i = 0; i < 3; i++)
                    {
                        f.cfg.MeterPos = pos[i]; f.cfg.MeterX = 560; f.cfg.MeterY = 380;
                        f.t = 100.0; f.lastInput = 100.0; f.popups.Clear();
                        using (var cell = new Bitmap((int)(W * sc), (int)(H * sc)))
                        {
                            using (var cg = Graphics.FromImage(cell))
                            {
                                cg.SmoothingMode = SmoothingMode.AntiAlias; cg.TextRenderingHint = TextRenderingHint.AntiAlias;
                                cg.ScaleTransform(sc, sc);
                                f.DrawScene(cg);
                                f.DrawMeter(cg);
                            }
                            g.DrawImage(cell, i * (int)(W * sc), 0);
                        }
                    }
                    sheet.Save(path);
                }
                f.tray.Visible = false; f.tray.Dispose();
                return;
            }
            f.cfg.Png1 = png ? mode.Substring(4) : "";
            f.cfg.Png2 = "";
            f.LoadPngs();
            int n = png ? 2 : KbStyle.All.Length;
            int cols = png ? 2 : 5, rows = (n + cols - 1) / cols;
            using (var sheet = new Bitmap((int)W * cols, (int)H * rows))
            using (var g = Graphics.FromImage(sheet))
            {
                g.Clear(Gfx.C("8A93A6"));
                for (int i = 0; i < n; i++)
                {
                    f.cfg.PetName = "";
                    f.angryT = 0; f.happyT = 0; f.passwordFocus = false; f.clickL = f.clickR = f.clickM = 0;
                    f.t = 100.0; f.lastInput = 100.0;
                    if (png) { f.cfg.KbStyleId = KbStyle.All[0].Id; f.cfg.PetName = "Mochi"; f.cfg.PngHands = true; }
                    else { f.cfg.KbStyleId = KbStyle.All[i].Id; f.cfg.PngHands = true; }
                    f.ResolveLook();
                    f.fgBlocked = !png && i == n - 1; // minh hoạ bong bóng nhắc quyền Admin
                    f.nameT = png && i == 0 ? 1f : 0f;
                    var kc = f.keyMap['J']; // tay phải gõ phím, tay trái đặt trên chuột
                    kc.Glow = 1f; f.right.X = kc.CX; f.right.Y = kc.CY;
                    // ô lẻ: minh hoạ tay trái đang cầm chuột; ô chẵn: tay trái nghỉ
                    var mh = Desk.MouseRight ? f.right : f.left;
                    if (i % 2 == 1) { mh.X = Desk.MouseX; mh.Y = Desk.MouseY - 5; } else { mh.X = mh.RestX; mh.Y = mh.RestY; }
                    var pop = new Popup { Text = "J", X = kc.CX, Y = kc.Y - 6, Age = 0.15f };
                    f.popups.Clear(); if (!f.passwordFocus) f.popups.Add(pop);
                    var st = g.Save();
                    g.TranslateTransform((i % cols) * W, (i / cols) * H);
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = TextRenderingHint.AntiAlias;
                    f.DrawScene(g);
                    g.Restore(st);
                }
                sheet.Save(path);
            }
            f.tray.Visible = false;
            f.tray.Dispose();
        }

        // Chụp cửa sổ Cài đặt với dữ liệu mẫu (chỉ trong bộ nhớ, không ghi đè dữ liệu thật)
        public static void ExportMenuShot(string path, string lang, bool light = false)
        {
            try { Native.SetProcessDPIAware(); } catch { }
            Application.EnableVisualStyles();
            var f = new CatForm();
            if (lang != null) { L.Set(lang); f.ApplyTexts(); }
            f.cfg.UiTheme = light ? "light" : "dark"; // chỉ trong bộ nhớ, không lưu
            f.ApplyTheme(true);
            f.menu.Show(new Point(20, 20));
            Application.DoEvents();
            using (var bmp = new Bitmap(f.menu.Width, f.menu.Height))
            {
                f.menu.DrawToBitmap(bmp, new Rectangle(0, 0, bmp.Width, bmp.Height));
                bmp.Save(path);
            }
            f.menu.Close();
            f.tray.Visible = false;
            f.tray.Dispose();
        }

        public static void ExportSettingsShot(string path, string lang, int page, int scroll = 0, bool light = false)
        {
            try { Native.SetProcessDPIAware(); } catch { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            var f = new CatForm();
            if (lang != null) L.Set(lang);
            var rnd = new Random(7);
            f.history.Clear();
            for (int i = 1; i < 75; i++)
                if (rnd.Next(6) > 0) f.history[DateTime.Today.AddDays(-i).ToString("yyyy-MM-dd")] = rnd.Next(300, 9000);
            f.cfg.Date = DateTime.Today.ToString("yyyy-MM-dd");
            f.cfg.Today = 2468;
            f.cfg.UiTheme = light ? "light" : "dark";
            var sf = new SettingsForm(f, page >= 10 ? page - 10 : page, page >= 10) { StartPosition = FormStartPosition.Manual, Location = new Point(-6000, -6000), ShowInTaskbar = false };
            sf.Show();
            Application.DoEvents();
            sf.Sync();
            if (scroll > 0) sf.ScrollCurrent(scroll);
            string q = Environment.GetEnvironmentVariable("MEO_SHOT_SEARCH"); // kiểm tra tìm kiếm: ">từ" = tìm rồi tới kết quả đầu
            if (!string.IsNullOrEmpty(q)) sf.TrySearch(q.TrimStart('>'), q.StartsWith(">"));
            Application.DoEvents();
            using (var bmp = new Bitmap(sf.Width, sf.Height))
            {
                sf.DrawToBitmap(bmp, new Rectangle(0, 0, sf.Width, sf.Height));
                bmp.Save(path);
            }
            sf.Dispose();
            f.tray.Visible = false;
            f.tray.Dispose();
        }
    }
}
