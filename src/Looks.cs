// Ngoại hình: các nhân vật vẽ bằng code (mèo, cún, thỏ, gấu, gấu trúc, cáo), nhân vật từ ảnh PNG,
// và 20 mẫu bàn phím + chuột (chỉ mô tả phong cách và màu sắc, không dùng logo hay tên thương hiệu).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;

namespace MeoGoPhim
{
    // ================= Nhân vật =================
    static class Species
    {
        public static readonly string[] Ids = { "cat", "dog", "bunny", "bear", "panda", "fox", "png" };
        public static bool Valid(string id) { return Array.IndexOf(Ids, id) >= 0; }

        public static string Name(string id)
        {
            switch (id)
            {
                case "dog": return L.T("Cún", "Puppy");
                case "bunny": return L.T("Thỏ", "Bunny");
                case "bear": return L.T("Gấu", "Bear");
                case "panda": return L.T("Gấu trúc", "Panda");
                case "fox": return L.T("Cáo", "Fox");
                case "png": return L.T("Ảnh của bạn", "Your image");
                default: return L.T("Mèo", "Cat");
            }
        }

        public static string Sub(string id)
        {
            switch (id)
            {
                case "dog": return L.T("Tai cụp, vẫy đuôi", "Floppy ears, waggy tail");
                case "bunny": return L.T("Tai dài, đuôi bông", "Long ears, fluffy tail");
                case "bear": return L.T("Tai tròn, mõm nhạt", "Round ears, soft snout");
                case "panda": return L.T("Mắt quầng đen", "Black eye patches");
                case "fox": return L.T("Đuôi xù, má trắng", "Bushy tail, white cheeks");
                case "png": return L.T("Nhân vật PNG tự chọn", "Any PNG character");
                default: return L.T("Nhân vật gốc", "The original");
            }
        }

        public static bool Whiskers(string id) { return id == "cat" || id == "fox" || id == "bunny"; }
        public static bool DarkNose(string id) { return id == "dog" || id == "bear" || id == "panda"; }
        public static bool PointyEars(string id) { return id == "cat" || id == "fox"; }
    }

    // ================= Vẽ nhân vật (dùng chung cho cửa sổ mèo và ảnh xem trước) =================
    static class CharArt
    {
        static PointF P(float x, float y) { return new PointF(x, y); }
        public static readonly PointF[] CatEarL = { P(90, 112), P(98, 56), P(140, 84) }, CatEarR = { P(210, 112), P(202, 56), P(160, 84) };
        public static readonly PointF[] FoxEarL = { P(86, 116), P(90, 42), P(142, 82) }, FoxEarR = { P(214, 116), P(210, 42), P(158, 82) };
        public static readonly Color PandaDark = Gfx.C("26262E"), DarkNose = Gfx.C("2B2326");

        // Bản sao chủ đề đã chỉnh theo nhân vật (gấu trúc luôn trắng đen)
        public static Theme Effective(Theme t, string sp)
        {
            var e = t.Clone();
            e.Arm = e.Fur;
            if (sp == "panda")
            {
                e.Fur = Gfx.C("F2F0EA"); e.FurLight = Gfx.C("FFFFFF");
                e.Arm = PandaDark; e.Paw = PandaDark;
                e.Rim = Gfx.C("3A3A44", 90); e.Line = Gfx.C("5A5A68"); e.Whisker = Gfx.C("9A9AA8", 160);
                e.Pattern = 0;
            }
            return e;
        }

        static void AddRotEllipse(GraphicsPath p, float x, float y, float w, float h, float deg, PointF pivot)
        {
            using (var e = new GraphicsPath())
            using (var m = new Matrix())
            {
                e.AddEllipse(x, y, w, h);
                m.RotateAt(deg, pivot);
                e.Transform(m);
                p.AddPath(e, false);
            }
        }

        // Hình bóng thân + đầu + tai của nhân vật
        public static GraphicsPath BuildPath(string sp, bool withBody)
        {
            var p = new GraphicsPath(FillMode.Winding);
            if (withBody) p.AddEllipse(75, 150, 150, 112);
            p.AddEllipse(84, 74, 132, 110);
            switch (sp)
            {
                case "dog": break; // tai cụp vẽ riêng
                case "bunny":
                    AddRotEllipse(p, 103, 6, 28, 88, -9, P(117, 94));
                    AddRotEllipse(p, 169, 6, 28, 88, 9, P(183, 94));
                    break;
                case "bear":
                case "panda":
                    p.AddEllipse(88, 62, 38, 38);
                    p.AddEllipse(174, 62, 38, 38);
                    break;
                default: // mèo, cáo: tai nhọn + lông má xù
                    p.AddPolygon(sp == "fox" ? FoxEarL : CatEarL);
                    p.AddPolygon(sp == "fox" ? FoxEarR : CatEarR);
                    p.AddPolygon(new[] { P(90, 136), P(77, 148), P(91, 150) });
                    p.AddPolygon(new[] { P(91, 148), P(80, 160), P(96, 158) });
                    p.AddPolygon(new[] { P(210, 136), P(223, 148), P(209, 150) });
                    p.AddPolygon(new[] { P(209, 148), P(220, 160), P(204, 158) });
                    break;
            }
            return p;
        }

        public static void DrawPattern(Graphics g, Theme th)
        {
            switch (th.Pattern)
            {
                case 1: // mướp sọc
                    using (var p = new Pen(th.Stripe, 4.2f) { StartCap = LineCap.Round, EndCap = LineCap.Triangle })
                    {
                        g.DrawLine(p, 150, 78, 150, 97);
                        g.DrawLine(p, 139, 80, 142, 95);
                        g.DrawLine(p, 161, 80, 158, 95);
                        g.DrawLine(p, 80, 134, 99, 137); g.DrawLine(p, 80, 143, 98, 144);
                        g.DrawLine(p, 220, 134, 201, 137); g.DrawLine(p, 220, 143, 202, 144);
                        g.DrawLine(p, 74, 196, 96, 201); g.DrawLine(p, 74, 209, 95, 212); g.DrawLine(p, 76, 222, 96, 223);
                        g.DrawLine(p, 226, 196, 204, 201); g.DrawLine(p, 226, 209, 205, 212); g.DrawLine(p, 224, 222, 204, 223);
                    }
                    break;
                case 2: // tam thể
                    using (var o = new SolidBrush(th.Stripe))
                    using (var k = new SolidBrush(th.Patch2))
                    {
                        g.FillEllipse(o, 68, 48, 72, 66);
                        g.FillEllipse(o, 166, 182, 72, 62);
                        g.FillEllipse(k, 164, 58, 62, 46);
                        g.FillEllipse(k, 70, 198, 48, 42);
                    }
                    break;
                case 3: // tuxedo: mõm và yếm trắng
                    using (var w = new SolidBrush(th.Stripe))
                    {
                        g.FillEllipse(w, 124, 136, 52, 34);
                        g.FillEllipse(w, 120, 168, 60, 100);
                        g.FillPolygon(w, new[] { P(150, 98), P(142, 140), P(158, 140) });
                    }
                    break;
            }
        }

        // Vẽ trong vùng cắt theo hình bóng: hoa văn, má trắng của cáo
        public static void DrawFurDetails(Graphics g, Theme th, string sp)
        {
            DrawPattern(g, th);
            if (sp == "fox" && Gfx.Lum(th.Fur) < 0.8f)
                using (var b = new SolidBrush(Gfx.C("FFF8F0")))
                {
                    g.FillEllipse(b, 92, 136, 56, 44);
                    g.FillEllipse(b, 152, 136, 56, 44);
                    g.FillEllipse(b, 116, 178, 68, 84);
                }
        }

        // Tai trong / tai cụp / tai gấu trúc
        public static void DrawEars(Graphics g, Theme th, string sp, float twitch)
        {
            switch (sp)
            {
                case "dog":
                {
                    Color ear = Gfx.Lum(th.Fur) < 0.3f ? Gfx.Tint(th.Fur, 0.22f) : Gfx.Shade(th.Fur, 0.74f);
                    if (th.Pattern == 2) ear = th.Stripe;
                    if (th.Pattern == 3) ear = Gfx.Shade(th.Fur, 0.9f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var st = g.Save();
                        g.TranslateTransform(150 + s * 58, 96);
                        g.RotateTransform(-s * 20 + (s > 0 ? twitch * 2.5f : 0));
                        using (var path = new GraphicsPath())
                        {
                            path.AddEllipse(-15, -6, 30, 64);
                            using (var pen = new Pen(th.Rim, 3.5f)) g.DrawPath(pen, path);
                            using (var b = new LinearGradientBrush(new RectangleF(-15, -7, 30, 66), Gfx.Tint(ear, 0.12f), Gfx.Shade(ear, 0.82f), 90f)) g.FillPath(b, path);
                        }
                        g.Restore(st);
                    }
                    break;
                }
                case "bunny":
                    using (var b = new SolidBrush(th.InnerEar))
                    using (var p = new GraphicsPath(FillMode.Winding))
                    {
                        AddRotEllipse(p, 110, 18, 14, 66, -9, P(117, 94));
                        AddRotEllipse(p, 176, 18, 14, 66, 9 + twitch, P(183, 94));
                        g.FillPath(b, p);
                    }
                    break;
                case "bear":
                    using (var b = new SolidBrush(Gfx.Lerp(th.Fur, th.InnerEar, 0.55f)))
                    {
                        g.FillEllipse(b, 98, 72, 18, 18);
                        g.FillEllipse(b, 184, 72, 18, 18);
                    }
                    break;
                case "panda":
                    using (var head = new GraphicsPath())
                    using (var b = new SolidBrush(PandaDark))
                    {
                        head.AddEllipse(84, 74, 132, 110);
                        var st = g.Save();
                        g.SetClip(head, CombineMode.Exclude);
                        g.FillEllipse(b, 88, 62, 38, 38);
                        g.FillEllipse(b, 174, 62, 38, 38);
                        g.Restore(st);
                    }
                    break;
                case "fox":
                    using (var b = new SolidBrush(th.InnerEar))
                    {
                        g.FillPolygon(b, new[] { P(99, 104), P(100, 58), P(131, 84) });
                        g.FillPolygon(b, new[] { P(201, 104), P(200 + twitch, 58 + Math.Abs(twitch)), P(169, 84) });
                    }
                    break;
                default: // mèo
                    using (var b = new SolidBrush(th.InnerEar))
                    {
                        g.FillPolygon(b, new[] { P(101, 100), P(105, 70), P(129, 86) });
                        g.FillPolygon(b, new[] { P(199, 100), P(195 + twitch, 70 + Math.Abs(twitch)), P(171, 86) });
                    }
                    break;
            }
        }

        // Quầng mắt gấu trúc, mõm sáng của cún/gấu
        public static void DrawSnout(Graphics g, Theme th, string sp)
        {
            if (sp == "panda")
                using (var b = new SolidBrush(PandaDark))
                    foreach (int s in new[] { -1, 1 })
                    {
                        var st = g.Save();
                        g.TranslateTransform(150 + s * 27, 129);
                        g.RotateTransform(s * -28);
                        g.FillEllipse(b, -19, -23, 38, 46);
                        g.Restore(st);
                    }
            if (Species.DarkNose(sp))
            {
                Color m = Gfx.Lum(th.Fur) < 0.6f ? Gfx.Tint(th.Fur, 0.45f) : Color.White;
                using (var b = new SolidBrush(Gfx.A(m, 235))) g.FillEllipse(b, 126, 134, 48, 30);
            }
        }

        // Ảnh đầu nhân vật nhỏ: icon khay, ô chọn chủ đề / nhân vật
        public static Bitmap MakeHead(Theme baseTheme, string sp, int size)
        {
            if (sp == "png" || !Species.Valid(sp)) sp = "cat";
            var th = Effective(baseTheme, sp);
            var bmp = new Bitmap(size, size);
            using (var g = Graphics.FromImage(bmp))
            using (var head = BuildPath(sp, false))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                RectangleF b = head.GetBounds();
                if (sp == "dog") b = RectangleF.Union(b, new RectangleF(72, 88, 156, 72));
                float s = size / Math.Max(b.Width, b.Height) * 0.94f;
                g.TranslateTransform(size / 2f, size / 2f);
                g.ScaleTransform(s, s);
                g.TranslateTransform(-(b.X + b.Width / 2), -(b.Y + b.Height / 2));
                using (var p = new Pen(Gfx.A(th.Rim, Math.Max((int)th.Rim.A, 140)), 6f) { LineJoin = LineJoin.Round }) g.DrawPath(p, head);
                using (var br = new LinearGradientBrush(new RectangleF(70, b.Y - 2, 160, 190 - b.Y), th.FurLight, th.Fur, 90f)) g.FillPath(br, head);
                var st = g.Save();
                g.SetClip(head);
                DrawFurDetails(g, th, sp);
                g.Restore(st);
                DrawEars(g, th, sp, 0);
                DrawSnout(g, th, sp);
                foreach (float ex in new float[] { 124, 176 })
                {
                    using (var br = new SolidBrush(th.Eye)) g.FillEllipse(br, ex - 16, 111, 32, 34);
                    using (var br = new SolidBrush(th.Pupil)) g.FillEllipse(br, ex - 6, 116, 12, 25);
                    using (var br = new SolidBrush(Color.FromArgb(230, 255, 255, 255))) g.FillEllipse(br, ex - 5, 117, 6, 6);
                }
                if (Species.DarkNose(sp)) using (var br = new SolidBrush(DarkNose)) g.FillEllipse(br, 141, 138, 18, 12);
                else using (var br = new SolidBrush(th.Nose)) g.FillEllipse(br, 143, 143, 14, 9);
            }
            return bmp;
        }

        // Ảnh PNG thu nhỏ vừa khung vuông (icon khay, ô chọn)
        public static Bitmap Thumb(Image img, int size)
        {
            var bmp = new Bitmap(size, size);
            using (var g = Graphics.FromImage(bmp))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                float s = Math.Min(size / (float)img.Width, size / (float)img.Height);
                float w = img.Width * s, h = img.Height * s;
                g.DrawImage(img, (size - w) / 2, (size - h) / 2, w, h);
            }
            return bmp;
        }

        // Đọc ảnh vào bộ nhớ (không khoá file), thu nhỏ nếu quá lớn để vẽ nhanh
        public static Bitmap LoadImage(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
            try
            {
                using (var fs = File.OpenRead(path))
                using (var src = Image.FromStream(fs))
                {
                    float s = Math.Min(1f, 640f / Math.Max(src.Width, src.Height));
                    int w = Math.Max(1, (int)(src.Width * s)), h = Math.Max(1, (int)(src.Height * s));
                    var bmp = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                    using (var g = Graphics.FromImage(bmp))
                    {
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        g.DrawImage(src, 0, 0, w, h);
                    }
                    return bmp;
                }
            }
            catch { return null; }
        }
    }

    // ================= Mẫu bàn phím + chuột =================
    class KbStyle
    {
        public string Id, Name, NameEn;
        public Color Body, Plate, Cap, CapShade, Accent1, Accent2, Press, MouseCol, LabelBg, LabelFg;
        public int Glow;        // 0 không, 1 RGB cầu vồng, 2 neon 2 màu
        public int Texture;     // 0 trơn, 1 gỗ, 2 trong suốt, 3 nhôm xước
        public int MouseShape;  // 0 cổ điển, 1 công thái học, 2 esports nhỏ gọn
        public bool LowProfile; // phím mỏng
        public bool Rgb { get { return Glow == 1; } }
        public bool Neon { get { return Glow == 2; } }
        public string DisplayName { get { return L.En ? NameEn : Name; } }

        static Color C(string h) { return Gfx.C(h); }

        public static KbStyle Make(string id, string vi, string en, Color body, Color cap, Color a1, Color a2, Color press, Color mouse,
            int glow, int tex, int mshape, bool low)
        {
            var k = new KbStyle { Id = id, Name = vi, NameEn = en, Body = body, Cap = cap, Accent1 = a1, Accent2 = a2, Press = press, MouseCol = mouse,
                Glow = glow, Texture = tex, MouseShape = mshape, LowProfile = low };
            k.Plate = tex == 1 ? Gfx.Shade(body, 0.86f) : Gfx.Tint(body, 0.14f);
            k.CapShade = Gfx.Shade(cap, Gfx.Lum(cap) < 0.3f ? 0.5f : 0.8f);
            k.LabelBg = Gfx.Lum(body) < 0.35f ? Gfx.Shade(body, 0.8f) : Gfx.Shade(body, 0.5f);
            if (Gfx.Lum(k.LabelBg) > 0.55f) k.LabelBg = Gfx.C("2A2A33");
            k.LabelFg = glow > 0 ? press : Color.White;
            return k;
        }

        static KbStyle P(string id, string vi, string en, string body, string cap, string a1, string a2, string press, string mouse,
            int glow = 0, int tex = 0, int mshape = 0, bool low = false)
        {
            return Make(id, vi, en, C(body), C(cap), C(a1), C(a2), C(press), C(mouse), glow, tex, mshape, low);
        }

        public static readonly KbStyle[] All = {
            P("white",     "Trắng tối giản · Phím trắng sữa",  "Minimal White · Milky keycaps",    "ECECEA", "FFFFFF", "D9DDE3", "C9CED6", "8EC5FF", "FAFAFA"),
            P("office",    "Đen văn phòng · Phím mỏng",        "Office Black · Slim keys",         "222327", "2E3036", "3A3D45", "3A3D45", "5AA9FF", "2A2C31", 0, 0, 1, true),
            P("retro",     "Retro cổ điển · Kem & cam",        "Retro Classic · Beige & orange",   "CFC6B4", "EDE6D6", "E8743B", "8C8577", "FFB347", "E6DFCF"),
            P("rgb",       "Gaming RGB · Đen cầu vồng",        "Gaming RGB · Black rainbow",       "141519", "22252C", "2C3039", "2C3039", "00E5FF", "1C1E23", 1, 0, 2),
            P("milkpink",  "Hồng sữa · Pastel",                "Milk Pink · Pastel",               "F4C6D3", "FFF3F6", "F59AB5", "FFD3DF", "FF7FA8", "FFE9EF"),
            P("matcha",    "Matcha · Xanh trà & kem",          "Matcha · Green tea & cream",       "8FAE7A", "F2EEDC", "6E8F5A", "C9D9A8", "B8E07A", "EAE6D2"),
            P("navy",      "Navy & vàng · Thanh lịch",         "Navy & Gold · Classy",             "1D2A44", "2B3B5C", "E3B54B", "E3B54B", "FFD36B", "25355A"),
            P("lavender",  "Oải hương · Tím nhạt",             "Lavender · Soft purple",           "A897E0", "F4F0FF", "8A74D6", "D3C8F7", "B79CFF", "EFEAFF"),
            P("walnut",    "Gỗ óc chó · Phím kem",             "Walnut Wood · Cream keycaps",      "6B4428", "F1E7D4", "3F6E52", "C97B4A", "FFC46B", "7A4E2E", 0, 1),
            P("alu",       "Nhôm bạc · Xám kim loại",          "Silver Aluminum · Metal grey",     "A9AEB6", "E9EBEE", "6F7782", "C3C8CF", "7FB2FF", "C9CDD3", 0, 3, 1),
            P("clear",     "Trong suốt · Băng giá RGB",        "Clear Ice · Frosted RGB",          "D9ECF5", "F4FBFF", "BFE3F2", "BFE3F2", "7DF9FF", "E3F4FB", 1, 2),
            P("neon",      "Cyberpunk · Hồng & xanh neon",     "Cyberpunk · Neon pink & cyan",     "0E0E16", "20203A", "FF4FD8", "4DF3FF", "4DF3FF", "20203A", 2, 0, 2),
            P("milktea",   "Trà sữa · Nâu caramel",            "Milk Tea · Caramel cream",         "C9A27E", "F6EBDD", "8B5E3C", "E2C9A8", "FFCF8A", "EFE2D0"),
            P("pinkblack", "Hồng & đen · Tương phản",          "Pink & Black · Contrast",          "1E1A1D", "F4D2D8", "2A2428", "E58FA0", "FF8FB0", "2A2428"),
            P("ocean",     "Đại dương · Ngọc & san hô",        "Ocean · Teal & coral",             "1F6F78", "E8F6F5", "FF7F66", "7CC6C2", "FF9E80", "D8F0EE", 0, 0, 1),
            P("mintchoc",  "Bạc hà sô-cô-la",                  "Mint Chocolate",                   "4A3226", "B9EBD9", "5C3D2E", "8FD9BF", "A8FFE0", "B9EBD9"),
            P("sakura",    "Hoa anh đào · Hồng trắng",         "Sakura · Blossom pink",            "FFE4EC", "FFFFFF", "F7A8C0", "FBD0DD", "FF9EC0", "FFF0F5", 0, 0, 2),
            P("slim",      "Mỏng nhẹ · Xám than",              "Low Profile · Charcoal",           "3A3B40", "4A4C53", "5D6069", "5D6069", "9AD0FF", "3F4146", 0, 3, 0, true),
            P("sunset",    "Hoàng hôn · Cam & tím",            "Sunset · Orange & violet",         "3B2350", "FFD8B0", "FF7A59", "B26BD6", "FFB36B", "FFC9A0", 2),
            P("samurai",   "Samurai · Đỏ & đen",               "Samurai · Red & black",            "18181B", "2A2A2F", "D7263D", "D7263D", "FF4D5E", "222226", 0, 3, 2),
        };

        public static KbStyle Find(string id)
        {
            foreach (var k in All) if (k.Id == id) return k;
            return null;
        }

        // Bàn phím đi kèm chủ đề
        public static KbStyle FromTheme(Theme t)
        {
            return new KbStyle
            {
                Id = "theme", Name = "Theo chủ đề · " + t.Name, NameEn = "Match theme · " + t.NameEn,
                Body = t.KbBody, Plate = t.KbPlate, Cap = t.Cap, CapShade = t.CapShade, Accent1 = t.Accent1, Accent2 = t.Accent2,
                Press = t.Press, MouseCol = t.MouseCol, LabelBg = t.LabelBg, LabelFg = t.LabelFg, Glow = t.Glow
            };
        }

        public static KbStyle Custom(Settings s)
        {
            Color acc = Gfx.C(s.KAccent);
            return Make("custom", "Tùy chỉnh · Màu của bạn", "Custom · Your colors", Gfx.C(s.KBody), Gfx.C(s.KCap), acc,
                Gfx.Lerp(acc, Gfx.C(s.KCap), 0.45f), Gfx.C(s.KPress), Gfx.C(s.KMouse), s.KGlow, s.KTexture, s.KMouseShape, false);
        }
    }

    // ================= Bố cục phím =================
    class KeyLayout
    {
        public readonly List<KeyCap> Keys = new List<KeyCap>();
        public readonly Dictionary<int, KeyCap> Map = new Dictionary<int, KeyCap>();
        float cursor; int row;

        void Row(int r) { row = r; cursor = 0; }
        KeyCap Add(float units, params int[] vks)
        {
            var c = new KeyCap();
            c.X = Desk.KX + 5.5f + cursor * 13f + 0.75f;
            c.Y = Desk.KY + 4f + row * 10.4f;
            c.W = units * 13f - 1.5f;
            c.Shade = Gfx.RR(c.X, c.Y + 1.5f, c.W, c.H, 2.2f);
            c.Top = Gfx.RR(c.X, c.Y, c.W, c.H - 1.2f, 2.2f);
            cursor += units;
            Keys.Add(c);
            foreach (int v in vks) if (!Map.ContainsKey(v)) Map[v] = c;
            return c;
        }
        static void Acc(KeyCap c, int a) { c.Accent = a; }

        public KeyLayout()
        {
            Row(0);
            Acc(Add(1, 0x1B, 0xC0), 1);
            for (int i = 0; i < 10; i++) Add(1, i < 9 ? 0x31 + i : 0x30, 0x70 + i, 0x60 + (i < 9 ? i + 1 : 0));
            Add(1, 0xBD, 0xBB, 0x7A, 0x7B, 0x6D, 0x6B);
            Acc(Add(1, 0x08, 0x2E), 2);

            Row(1);
            Add(1.5f, 0x09);
            foreach (char ch in "QWERTYUIOP") Add(1, ch);
            Add(1.5f, 0xDB, 0xDD, 0xDC);

            Row(2);
            Add(1.75f, 0x14);
            foreach (char ch in "ASDFGHJKL") Add(1, ch);
            Add(1, 0xBA, 0xDE);
            Acc(Add(1.25f, 0x0D), 1);

            Row(3);
            Add(2, 0xA0, 0x10);
            foreach (char ch in "ZXCVBNM") Add(1, ch);
            Add(1.5f, 0xBC, 0xBE, 0xBF, 0x6E, 0x6F, 0x6A);
            Add(2.5f, 0xA1);

            Row(4);
            Add(1.5f, 0xA2, 0x11);
            Add(1, 0x5B, 0x5C);
            Add(1.25f, 0xA4, 0x12);
            Add(5.5f, 0x20);
            Add(1.25f, 0xA5);
            Add(1.25f, 0xA3, 0x5D);
            Acc(Add(1.25f, 0x25, 0x26, 0x27, 0x28, 0x2D, 0x24, 0x23, 0x21, 0x22), 2);
        }
    }

    // ================= Vẽ bàn phím + chuột =================
    static class Desk
    {
        public const float KX = 60f, KY = 228f, KW = 180f, KH = 58f;
        static readonly KeyLayout previewLayout = new KeyLayout();

        public static void Paint(Graphics g, KbStyle kb, List<KeyCap> keys, float tt, float clickL, float clickR)
        {
            PaintUnderglow(g, kb, tt);
            PaintKeyboard(g, kb, keys, tt);
            PaintMouse(g, kb, clickL, clickR);
        }

        static void PaintUnderglow(Graphics g, KbStyle kb, float tt)
        {
            if (kb.Glow == 0) return;
            const int n = 16;
            for (int i = 0; i < n; i++)
            {
                float f = i / (float)(n - 1);
                float x = KX + 4 + f * (KW - 8);
                Color c = kb.Glow == 1 ? Gfx.Hsv(f * 0.8f + tt * 0.15f, 0.75f, 1f) : Gfx.Lerp(kb.Accent1, kb.Accent2, f);
                for (int k = 0; k < 3; k++)
                {
                    float rw = 30 - k * 8, rh = 18 - k * 5;
                    using (var b = new SolidBrush(Color.FromArgb(18 + k * 14, c))) g.FillEllipse(b, x - rw / 2, KY + KH - rh / 2 + 1, rw, rh);
                }
            }
        }

        static Color CapColor(KbStyle kb, KeyCap c, float tt, out Color press)
        {
            Color top = c.Accent == 1 ? kb.Accent1 : c.Accent == 2 ? kb.Accent2 : kb.Cap;
            press = kb.Press;
            if (kb.Rgb)
            {
                Color hue = Gfx.Hsv((c.CX - KX) / KW * 0.8f + tt * 0.15f, 0.7f, 1f);
                if (c.Accent == 0) top = Gfx.Lerp(top, hue, 0.22f);
                press = hue;
            }
            return top;
        }

        static void PaintKeyboard(Graphics g, KbStyle kb, List<KeyCap> keys, float tt)
        {
            var body = new RectangleF(KX, KY, KW, KH);
            int bodyA = kb.Texture == 2 ? 150 : 255;
            using (var path = Gfx.RR(KX, KY, KW, KH, 8))
            {
                using (var b = new LinearGradientBrush(body, Gfx.A(Gfx.Tint(kb.Body, 0.12f), bodyA), Gfx.A(Gfx.Shade(kb.Body, 0.8f), bodyA), 90f)) g.FillPath(b, path);
                if (kb.Texture == 1 || kb.Texture == 3)
                {
                    var st = g.Save();
                    g.SetClip(path);
                    if (kb.Texture == 1) // vân gỗ
                        using (var p = new Pen(Gfx.A(Gfx.Shade(kb.Body, 0.68f), 150), 0.9f))
                            for (int i = 0; i < 10; i++)
                            {
                                float y = KY + 2 + i * 6f;
                                g.DrawBezier(p, KX, y, KX + KW * 0.3f, y + 3.5f, KX + KW * 0.65f, y - 3, KX + KW, y + 1.5f);
                            }
                    else // nhôm xước
                        using (var lt = new Pen(Color.FromArgb(30, 255, 255, 255), 0.6f))
                        using (var dk = new Pen(Color.FromArgb(18, 0, 0, 0), 0.6f))
                            for (int i = 0; KY + i * 1.3f < KY + KH; i++)
                                g.DrawLine(i % 2 == 0 ? lt : dk, KX, KY + i * 1.3f, KX + KW, KY + i * 1.3f);
                    g.Restore(st);
                }
            }
            using (var b = new SolidBrush(Gfx.A(kb.Texture == 2 ? Gfx.Tint(kb.Plate, 0.4f) : kb.Plate, kb.Texture == 2 ? 120 : 255)))
            using (var path = Gfx.RR(KX + 2.5f, KY + 2, KW - 5, KH - 6, 6)) g.FillPath(b, path);
            using (var p = new Pen(Color.FromArgb(kb.Texture == 2 ? 120 : 50, 255, 255, 255), 1f))
            using (var path = Gfx.RR(KX + 0.5f, KY + 0.5f, KW - 1, KH - 1, 8)) g.DrawPath(p, path);

            bool darkCaps = Gfx.Lum(kb.Cap) < 0.4f;
            using (var hi = new Pen(Color.FromArgb(darkCaps ? 35 : 120, 255, 255, 255), 0.8f))
            using (var neon = new Pen(Gfx.A(kb.Accent2, 80), 0.6f))
                foreach (var c in keys)
                {
                    Color press;
                    Color top = CapColor(kb, c, tt, out press);
                    Color shade = c.Accent != 0 ? Gfx.Shade(top, 0.72f) : kb.CapShade;
                    if (c.Glow > 0)
                        using (var b = new SolidBrush(Color.FromArgb((int)(110 * c.Glow), press)))
                            g.FillEllipse(b, c.X - 5, c.Y - 5, c.W + 10, c.H + 10);
                    if (!kb.LowProfile) using (var b = new SolidBrush(shade)) g.FillPath(b, c.Shade);
                    if (c.Glow <= 0)
                    {
                        using (var b = new SolidBrush(top)) g.FillPath(b, c.Top);
                        if (kb.LowProfile) using (var p = new Pen(Gfx.A(shade, 200), 0.6f)) g.DrawPath(p, c.Top);
                        else g.DrawLine(hi, c.X + 1.8f, c.Y + 0.9f, c.X + c.W - 1.8f, c.Y + 0.9f);
                        if (kb.Neon) g.DrawPath(neon, c.Top);
                    }
                    else
                    {
                        using (var b = new SolidBrush(Gfx.Lerp(top, press, c.Glow)))
                        using (var path = Gfx.RR(c.X, c.Y + c.Glow * (kb.LowProfile ? 0.6f : 1.3f), c.W, c.H - 1.2f, 2.2f)) g.FillPath(b, path);
                    }
                }
        }

        static GraphicsPath MousePath(int shape)
        {
            var p = new GraphicsPath();
            switch (shape)
            {
                case 1: // công thái học: phình bên phải, chỗ tựa ngón cái bên trái
                    p.AddClosedCurve(new[] { Gfx.P(262, 252), Gfx.P(271, 256), Gfx.P(274, 267), Gfx.P(271, 279), Gfx.P(262, 284),
                        Gfx.P(252, 282), Gfx.P(247, 276), Gfx.P(250, 265), Gfx.P(254, 256) }, 0.5f);
                    break;
                case 2: p.AddEllipse(254, 252, 17, 31); break; // esports nhỏ gọn
                default: p.AddEllipse(252, 254, 20, 28); break;
            }
            return p;
        }

        static void PaintMouse(Graphics g, KbStyle kb, float clickL, float clickR)
        {
            using (var path = MousePath(kb.MouseShape))
            {
                RectangleF r = path.GetBounds();
                Color shadeCol = Gfx.Shade(kb.MouseCol, Gfx.Lum(kb.MouseCol) < 0.3f ? 0.5f : 0.8f);
                using (var b = new SolidBrush(Color.FromArgb(40, 0, 0, 0))) g.FillEllipse(b, r.X - 1, r.Bottom - 3, r.Width + 2, 6);
                using (var sh = (GraphicsPath)path.Clone())
                using (var m = new Matrix())
                {
                    m.Translate(0, 1.5f);
                    sh.Transform(m);
                    using (var b = new SolidBrush(shadeCol)) g.FillPath(b, sh);
                }
                using (var b = new LinearGradientBrush(new RectangleF(r.X, r.Y - 1, r.Width, r.Height + 2), Gfx.Tint(kb.MouseCol, 0.15f), kb.MouseCol, 90f)) g.FillPath(b, path);

                float cx = r.X + r.Width / 2, my = r.Y + r.Height * 0.45f;
                var st = g.Save();
                g.SetClip(path);
                if (clickL > 0) using (var b = new SolidBrush(Gfx.A(kb.Press, (int)(255 * clickL)))) g.FillRectangle(b, r.X, r.Y, cx - r.X, my - r.Y);
                if (clickR > 0) using (var b = new SolidBrush(Gfx.A(kb.Press, (int)(255 * clickR)))) g.FillRectangle(b, cx, r.Y, r.Right - cx, my - r.Y);
                using (var p = new Pen(kb.Neon || kb.Rgb ? Gfx.A(kb.Accent2, 200) : shadeCol, 1f))
                {
                    g.DrawLine(p, cx, r.Y, cx, my);
                    g.DrawLine(p, r.X, my, r.Right, my);
                }
                g.Restore(st);
                // con lăn
                Color wheel = kb.Rgb ? Gfx.Hsv(0.55f, 0.7f, 1f) : (kb.Neon ? kb.Accent1 : Gfx.Shade(shadeCol, 0.85f));
                using (var b = new SolidBrush(wheel)) using (var wp = Gfx.RR(cx - 1.6f, r.Y + 4.5f, 3.2f, 6, 1.6f)) g.FillPath(b, wp);
                if (kb.MouseShape == 2) // dải đèn bên hông
                    using (var p = new Pen(Gfx.A(kb.Press, 210), 1.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        g.DrawArc(p, r.X + 1.2f, r.Y + 6, r.Width - 2.4f, r.Height - 10, 150, 60);
            }
        }

        // Ảnh bàn phím + chuột thu nhỏ cho ô chọn mẫu
        public static Bitmap Preview(KbStyle kb, int w, int h)
        {
            var bmp = new Bitmap(w, h);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                var src = new RectangleF(54, 218, 224, 74);
                float s = Math.Min(w / src.Width, h / src.Height);
                g.TranslateTransform((w - src.Width * s) / 2, (h - src.Height * s) / 2);
                g.ScaleTransform(s, s);
                g.TranslateTransform(-src.X, -src.Y);
                Paint(g, kb, previewLayout.Keys, 0.6f, 0, 0);
            }
            return bmp;
        }
    }
}
