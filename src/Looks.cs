// Ngoại hình: nhân vật từ ảnh PNG của người dùng,
// và 22 mẫu bàn phím + chuột (chỉ mô tả phong cách và màu sắc, không dùng logo hay tên thương hiệu).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;

namespace MeoGoPhim
{
    // ================= Nhân vật từ ảnh PNG của người dùng =================
    static class CharArt
    {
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

    // ================= Mèo trắng nhỏ nằm trên bàn phím (khi chưa chọn ảnh PNG) =================
    // Vẽ vector, viền đen dày, mặt ":3", má hồng, 3 sọc xám trên đầu. Toạ độ gốc: mặt quay sang trái,
    // (0, 0) là điểm giữa bụng chạm bàn phím; facing = +1 thì lật sang phải.
    // Màu của mèo: mẫu có sẵn + tuỳ chỉnh (lông, sọc)
    class CatColors
    {
        // Hoạ tiết lông
        public const int PatStripes = 0, PatSolid = 1, PatTabby = 2, PatCalico = 3, PatTuxedo = 4, PatPoint = 5, PatCow = 6;

        public string Id, Name, NameEn;
        public Color Fur, Stripe;
        public int Pattern;              // PatStripes: 3 sọc trên đầu (mặc định)
        public Color Patch, Patch2;      // màu đốm / yếm / mặt nạ
        public Color Eye = Color.Empty;  // màu tròng mắt (Empty = mắt đen tròn)
        public bool Fold, Fluffy;        // tai cụp, lông dài
        public bool SmallEars, Lynx;     // tai nhỏ tròn (Ba Tư), chùm lông nhọn trên chóp tai (lông xù)
        Color faceCol = Color.Empty, eyeInkCol = Color.Empty;
        public string DisplayName { get { return L.En ? NameEn : Name; } }
        public bool Dark { get { return Gfx.Lum(Fur) < 0.35f; } }
        static readonly Color Light = Gfx.C("F4E9B8"), InkC = Gfx.C("2A2626");
        // nét miệng, ria: mèo lông tối thì dùng màu sáng cho dễ thấy
        public Color Face { get { return faceCol != Color.Empty ? faceCol : Dark ? Light : InkC; } }
        // nét mắt, lông mày (có thể khác miệng: vd mèo tuxedo mắt nằm trên lông đen, miệng trên yếm trắng)
        public Color EyeInk { get { return eyeInkCol != Color.Empty ? eyeInkCol : Face; } }
        public bool HeadStripes { get { return Pattern == PatStripes || Pattern == PatTabby; } }
        public Color TailFur { get { return Pattern == PatPoint ? Patch : Fur; } }
        public Color PawFur { get { return Pattern == PatTuxedo || (Pattern == PatTabby && Patch != Color.Empty) ? Patch :Pattern == PatPoint ? Gfx.Lerp(Fur, Patch, 0.75f) : Fur; } }

        static CatColors P(string id, string vi, string en, string fur, string stripe, int pat = PatStripes, string patch = null, string patch2 = null,
            string eye = null, bool fold = false, bool fluffy = false, string face = null, string eyeInk = null)
        {
            return new CatColors { Id = id, Name = vi, NameEn = en, Fur = Gfx.C(fur), Stripe = Gfx.C(stripe), Pattern = pat,
                Patch = patch != null ? Gfx.C(patch) : Color.Empty, Patch2 = patch2 != null ? Gfx.C(patch2) : Color.Empty,
                Eye = eye != null ? Gfx.C(eye) : Color.Empty, Fold = fold, Fluffy = fluffy,
                faceCol = face != null ? Gfx.C(face) : Color.Empty, eyeInkCol = eyeInk != null ? Gfx.C(eyeInk) : Color.Empty };
        }

        CatColors With(bool small = false, bool lynx = false) { SmallEars = small; Lynx = lynx; return this; }

        public static readonly CatColors[] All = {
            P("trang",   "Trắng",          "White",           "FFFFFF", "A8A8AE"),
            P("xam",     "Xám",            "Grey",            "C3C8D2", "7E8594"),
            P("cam",     "Cam",            "Orange",          "FFC690", "E58E3F"),
            P("kem",     "Kem",            "Cream",           "F6E6CC", "CFAE80"),
            P("den",     "Mun mắt vàng",   "Black, gold eyes","2E292D", "17141A", PatSolid, eye: "FFCF3A", face: "F3E9E2"),
            P("hong",    "Hồng",           "Pink",            "FFDCE6", "F29BB5"),
            P("muop",    "Mướp",           "Tabby",           "BFB3A2", "5F554A", PatTabby),
            P("cammuop", "Cam mướp",       "Ginger tabby",    "FFC690", "DD7529", PatTabby),
            P("tamthe",  "Tam thể",        "Calico",          "FFFFFF", "A8A8AE", PatCalico, "F2A04E", "3B3539"),
            P("tuxedo",  "Tuxedo",         "Tuxedo",          "2E292D", "17141A", PatTuxedo, "FFFFFF", eye: "9BD35A", face: "2A2626", eyeInk: "F3E9E2"),
            P("xiem",    "Xiêm",           "Siamese",         "F8F0E3", "4E372C", PatPoint, "4E372C", eye: "5EB8F0", face: "F3E9E2"),
            P("bosua",   "Bò sữa",         "Cow cat",         "FFFFFF", "2F2A2D", PatCow, "2F2A2D"),
            P("nga",     "Xanh Nga",       "Russian Blue",    "97A3B6", "6F7A8C", PatSolid, eye: "7CCB6B"),
            P("taicup",  "Tai cụp",        "Scottish Fold",   "D3D7DF", "8A91A0", fold: true),
            P("batu",    "Ba Tư lông dài", "Persian",         "FFFBF5", "E3D3BE", PatSolid, fluffy: true, eye: "F0A04B").With(small: true),
            P("mainecoon","Lông xù nâu",   "Maine Coon",      "B98E62", "6A4A30", PatTabby, "FFF6EA", fluffy: true, eye: "B8C85A").With(lynx: true),
        };
        public static CatColors Find(string id) { foreach (var c in All) if (c.Id == id) return c; return null; }
        public static CatColors Custom(string fur, string stripe) { return P("custom", "Tùy chỉnh", "Custom", fur, stripe); }
    }

    static class MiniCat
    {
        // Biểu cảm khuôn mặt
        public const int FaceNormal = 0, FaceBlink = 1, FaceHappy = 2, FaceAngry = 3, FaceJudge = 4, FaceSleepy = 5, FaceSleep = 6, FaceExcited = 7,
            FaceSurprised = 8, FaceNervous = 9, FaceLove = 10, FaceDizzy = 11, FaceSmug = 12, FaceWink = 13, FaceCurious = 14, FaceSad = 15;
        public const int FaceCount = 16;
        static readonly Color Ink = Gfx.C("2A2626"), Blush = Gfx.C("FFB0C0");
        const float Line = 3f; // độ dày viền

        // Điểm (cục bộ) → điểm trên màn hình
        public static PointF World(float cx, float cy, int facing, float lx, float ly) { return new PointF(cx - facing * lx, cy + ly); }

        // Gốc đuôi, vị trí đầu (cho tim, Zzz), bàn chân trước (để đặt đúng lên phím)
        public const float FrontPawX = -24f;
        public static PointF Head(float cx, float cy, int facing) { return World(cx, cy, facing, -16, -36); }

        // tailK 0 → 1: đuôi cong sau lưng → vươn dài tới (tx, ty)
        public static void DrawTail(Graphics g, CatColors lk, float cx, float cy, int facing, float tailK, float tx, float ty, float tt)
        {
            float wag = (float)Math.Sin(tt * 2.2) * 3 * (1 - tailK);
            PointF a = World(cx, cy, facing, 30, -9);
            PointF[] idle = { a, World(cx, cy, facing, 44, -8), World(cx, cy, facing, 48 + wag, -24), World(cx, cy, facing, 40 + wag, -32) };
            float rear = -facing; // phía đuôi trên màn hình
            PointF[] far = { a, new PointF(a.X + rear * 22, a.Y - 30), new PointF(tx, ty - 36), new PointF(tx, ty) };
            float k = tailK * tailK * (3 - 2 * tailK);
            var p = new PointF[4];
            for (int i = 0; i < 4; i++) p[i] = new PointF(idle[i].X + (far[i].X - idle[i].X) * k, idle[i].Y + (far[i].Y - idle[i].Y) * k);
            float tw = lk.Fluffy ? 8f : 5.2f; // lông dài: đuôi bông to
            using (var outer = new Pen(Ink, tw + 2 * Line) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            using (var inner = new Pen(lk.TailFur, tw) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                g.DrawBezier(outer, p[0], p[1], p[2], p[3]);
                g.DrawBezier(inner, p[0], p[1], p[2], p[3]);
                if (lk.Pattern == CatColors.PatTabby)
                    using (var ring = new Pen(lk.Stripe, tw) { DashPattern = new[] { 0.55f, 0.75f } }) // khoang đuôi mướp
                        g.DrawBezier(ring, p[0], p[1], p[2], p[3]);
            }
            // chóp đuôi
            using (var tip = new SolidBrush(lk.Stripe)) g.FillEllipse(tip, p[3].X - tw / 2, p[3].Y - tw / 2, tw, tw);
        }

        // walk: pha bước chân (đang chạy), tap: chân trước vừa gõ phím (0 → 1), cover: hai chân che mắt (ô mật khẩu)
        public static void DrawBody(Graphics g, CatColors lk, float cx, float cy, int facing, int face, bool walking, float walk, float tap,
            bool cover, float breath, float lookX, float lookY, float tt = 0)
        {
            var st = g.Save();
            g.TranslateTransform(cx, cy);
            g.ScaleTransform(-facing, 1);

            // tai: cụp xuống khi buồn / sợ / giận, dựng lên khi tò mò, ngạc nhiên
            float earDrop = face == FaceSad || face == FaceNervous ? 4f : face == FaceAngry ? 3f
                          : face == FaceSurprised || face == FaceCurious ? -2f : 0f;
            var body = new RectangleF(-12, -25 - breath, 46, 27 + breath);
            var head = new RectangleF(-36, -34, 40, 32);
            var hind = new RectangleF(23, -9, 13, 9);
            PointF[] earL = { Gfx.P(-33, -22), Gfx.P(-30 - earDrop * 0.9f, -42 + earDrop), Gfx.P(-18, -31) };
            PointF[] earR = { Gfx.P(-13, -32), Gfx.P(-3 + earDrop * 0.9f, -42 + earDrop), Gfx.P(1, -22) };
            if (lk.Fold)
            {
                // tai cụp: tai nhỏ gập về phía trước
                earL = new[] { Gfx.P(-33, -25), Gfx.P(-35, -34 + earDrop * 0.4f), Gfx.P(-23, -32) };
                earR = new[] { Gfx.P(-9, -32), Gfx.P(3, -34 + earDrop * 0.4f), Gfx.P(1, -25) };
            }
            if (lk.SmallEars && !lk.Fold)
            {
                // tai nhỏ, tròn, nằm thấp (mèo Ba Tư)
                earL = new[] { Gfx.P(-34, -21), Gfx.P(-33.5f - earDrop * 0.6f, -36.5f + earDrop * 0.6f), Gfx.P(-22, -31) };
                earR = new[] { Gfx.P(-10, -31), Gfx.P(1.5f + earDrop * 0.6f, -36.5f + earDrop * 0.6f), Gfx.P(2, -21) };
            }
            var parts = new List<PointF[]> { earL, earR };
            // lông dài: má bông xù thành từng múi tròn hai bên mặt
            var puffs = new List<RectangleF>();
            if (lk.Fluffy)
                foreach (var c in new[] { Gfx.P(-39f, -18.5f), Gfx.P(-41.5f, -12f), Gfx.P(-38.5f, -5.5f) })
                {
                    float r = 5f;
                    puffs.Add(new RectangleF(c.X - r, c.Y - r, 2 * r, 2 * r));
                    puffs.Add(new RectangleF(-32 - c.X - r, c.Y - r, 2 * r, 2 * r)); // đối xứng qua giữa mặt (x = -16)
                }
            using (var ol = new Pen(Ink, 2 * Line) { LineJoin = LineJoin.Round })
            using (var ink = new SolidBrush(Ink))
            using (var fur = new SolidBrush(lk.Fur))
            {
                // viền chung: tô bóng đen rộng hơn cho mọi phần, rồi tô trắng đè lên
                foreach (var e in new[] { body, head, hind }) { g.DrawEllipse(ol, e); g.FillEllipse(ink, e); }
                foreach (var e in puffs) { g.DrawEllipse(ol, e); g.FillEllipse(ink, e); }
                foreach (var pt in parts) { g.DrawPolygon(ol, pt); g.FillPolygon(ink, pt); }
                if (lk.Lynx)
                    foreach (var ear in parts.GetRange(0, 2))
                    {
                        // chùm lông nhọn trên chóp tai (lông xù)
                        var tip = ear[1];
                        g.FillPolygon(ink, new[] { Gfx.P(tip.X - 2.8f, tip.Y + 3), Gfx.P(tip.X + (tip.X < -16 ? -2f : 2f), tip.Y - 9), Gfx.P(tip.X + 2.8f, tip.Y + 3) });
                    }
                foreach (var e in new[] { body, hind }) g.FillEllipse(fur, e);
                BodyPattern(g, lk, body, hind);
                // đầu nằm trước thân: viền đầu vẽ đè lên thân, rồi tai, má bông liền vào đầu
                g.DrawEllipse(ol, head);
                foreach (var e in puffs) g.FillEllipse(fur, e);
                g.FillEllipse(fur, head);
                using (var round = new Pen(lk.Fur, 1f) { LineJoin = LineJoin.Round })
                    foreach (var pt in parts) { g.FillPolygon(fur, pt); g.DrawPolygon(round, pt); }
                HeadPattern(g, lk, head, earL, earR);
                // lòng tai: hồng (mèo lông tối) hoặc lông trắng (mèo lông xù)
                if (!lk.Fold && (lk.Dark || lk.Lynx))
                    using (var inner = new SolidBrush(lk.Lynx ? Gfx.A(lk.Patch, 230) : Gfx.A(Blush, 170)))
                        foreach (var ear in new[] { earL, earR })
                        {
                            float mx = (ear[0].X + ear[1].X + ear[2].X) / 3, my = (ear[0].Y + ear[1].Y + ear[2].Y) / 3 + 1.5f;
                            var tri = new PointF[3];
                            for (int i = 0; i < 3; i++) tri[i] = Gfx.P(mx + (ear[i].X - mx) * 0.5f, my + (ear[i].Y - my) * 0.5f);
                            g.FillPolygon(inner, tri);
                        }
                // vài sợi lông nhạt trên má bông
                if (lk.Fluffy)
                    using (var fl = new Pen(Gfx.A(Gfx.Shade(lk.Fur, 0.8f), 170), 1.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        foreach (float s in new[] { 1f, -1f })
                        {
                            float bx = s > 0 ? -38.5f : 6.5f;
                            g.DrawLine(fl, bx, -14.5f, bx + 3 * s, -13f);
                            g.DrawLine(fl, bx - 0.5f * s, -8.5f, bx + 2.5f * s, -7.5f);
                        }
                if (lk.Fold)
                    using (var fl = new Pen(Gfx.A(Ink, 150), 1.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    {
                        g.DrawLine(fl, -33, -28.5f, -26, -31); // nếp gập tai
                        g.DrawLine(fl, -6, -31, 1, -28.5f);
                    }
                // đường đùi sau
                using (var thin = new Pen(lk.Dark ? Gfx.Tint(lk.Fur, 0.3f) : Ink, 2f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    g.DrawArc(thin, 15, -18, 16, 18, 190, 110);
            }

            // ba sọc trên đầu
            if (lk.HeadStripes)
                using (var sp = new Pen(lk.Stripe, 2.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    g.DrawLine(sp, -22, -32, -22.5f, -27);
                    g.DrawLine(sp, -17, -33.3f, -17, -28);
                    g.DrawLine(sp, -12, -32, -11.5f, -27);
                }
            DrawFace(g, lk, face, facing, lookX, lookY, tt);

            // hai chân trước: buông trên mép phím, chạy thì nhấp nhô so le, gõ thì nhấn xuống
            float sw = walking ? (float)Math.Sin(walk * Math.PI * 2) * 2.5f : 0;
            var pawA = new RectangleF(-33 + sw, -6 + tap * 3, 13, 9);
            var pawB = new RectangleF(-18 - sw, -5, 13, 9);
            if (cover) { pawA = new RectangleF(-32, -24, 13, 9); pawB = new RectangleF(-15, -24, 13, 9); }
            using (var ol = new Pen(Ink, Line))
            using (var fur = new SolidBrush(lk.PawFur))
                foreach (var p in new[] { pawB, pawA })
                {
                    g.FillEllipse(fur, p);
                    g.DrawEllipse(ol, p);
                }
            g.Restore(st);

            if (!cover) DrawMark(g, face, cx, cy, facing, tt);
        }

        // Hoạ tiết trên thân + chân sau (cắt gọn trong hình)
        static void BodyPattern(Graphics g, CatColors lk, RectangleF body, RectangleF hind)
        {
            if (lk.Pattern == CatColors.PatStripes || lk.Pattern == CatColors.PatSolid) return;
            var st = g.Save();
            using (var clip = new GraphicsPath())
            {
                clip.AddEllipse(body); clip.AddEllipse(hind);
                g.SetClip(clip, CombineMode.Intersect);
            }
            switch (lk.Pattern)
            {
                case CatColors.PatTabby:
                    using (var sp = new Pen(lk.Stripe, 3.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    {
                        foreach (float x in new[] { 3f, 11f, 19f, 27f }) g.DrawLine(sp, x, body.Top - 2, x + 2.5f, body.Top + 9);
                        g.DrawLine(sp, 29, -10, 31, -4);
                    }
                    break;
                case CatColors.PatCalico:
                    using (var a = new SolidBrush(lk.Patch)) g.FillEllipse(a, 5, -29, 16, 14);
                    using (var b = new SolidBrush(lk.Patch2)) { g.FillEllipse(b, 19, -23, 14, 12); g.FillEllipse(b, 26, -11, 8, 6); }
                    break;
                case CatColors.PatTuxedo:
                    using (var w = new SolidBrush(lk.Patch)) g.FillEllipse(w, -18, -13, 24, 17); // bụng trắng
                    break;
                case CatColors.PatPoint:
                    using (var b = new SolidBrush(Gfx.Lerp(lk.Fur, lk.Patch, 0.55f))) g.FillEllipse(b, hind);
                    break;
                case CatColors.PatCow:
                    using (var b = new SolidBrush(lk.Patch)) { g.FillEllipse(b, 3, -28, 14, 10); g.FillEllipse(b, 19, -15, 10, 8); g.FillEllipse(b, 25, -26, 8, 6); }
                    break;
            }
            g.Restore(st);
        }

        // Hoạ tiết trên đầu + tai
        static void HeadPattern(Graphics g, CatColors lk, RectangleF head, PointF[] earL, PointF[] earR)
        {
            if (lk.Pattern == CatColors.PatStripes || lk.Pattern == CatColors.PatSolid) return;
            if (lk.Pattern == CatColors.PatTabby && lk.Patch == Color.Empty) return;
            var st = g.Save();
            using (var clip = new GraphicsPath())
            {
                clip.AddEllipse(head); clip.AddPolygon(earL); clip.AddPolygon(earR);
                clip.FillMode = FillMode.Winding;
                g.SetClip(clip, CombineMode.Intersect);
            }
            switch (lk.Pattern)
            {
                case CatColors.PatCalico:
                    using (var a = new SolidBrush(lk.Patch)) g.FillEllipse(a, -42, -47, 19, 19);
                    using (var b = new SolidBrush(lk.Patch2)) g.FillEllipse(b, -10, -47, 17, 17);
                    break;
                case CatColors.PatTuxedo:
                    using (var w = new SolidBrush(lk.Patch))
                    {
                        // mõm trắng hình chữ V ngược, đỉnh nhọn lên giữa hai mắt
                        g.FillClosedCurve(w, new[] { Gfx.P(-33, -3), Gfx.P(-25, -12.5f), Gfx.P(-17, -20), Gfx.P(-9, -12.5f), Gfx.P(-1, -3), Gfx.P(-17, 2) }, FillMode.Alternate, 0.35f);
                    }
                    break;
                case CatColors.PatPoint:
                    // mặt nạ sẫm loang dần ra (mèo Xiêm), tai sẫm
                    using (var path = new GraphicsPath())
                    {
                        path.AddEllipse(-31, -25, 30, 24);
                        using (var pb = new PathGradientBrush(path) { CenterColor = lk.Patch, SurroundColors = new[] { Gfx.A(lk.Patch, 0) },
                            CenterPoint = Gfx.P(-16, -12.5f), FocusScales = new PointF(0.72f, 0.66f) })
                            g.FillPath(pb, path);
                    }
                    using (var b = new SolidBrush(lk.Patch)) { g.FillPolygon(b, earL); g.FillPolygon(b, earR); }
                    break;
                case CatColors.PatTabby:
                    using (var w = new SolidBrush(lk.Patch)) g.FillEllipse(w, -27, -14.5f, 22, 15); // cằm, mõm trắng
                    break;
                case CatColors.PatCow:
                    using (var b = new SolidBrush(lk.Patch)) { g.FillEllipse(b, -10, -45, 16, 15); g.FillEllipse(b, -38, -31, 9, 8); }
                    break;
            }
            g.Restore(st);
        }

        // Con ngươi: đen tròn, hoặc tròng màu + con ngươi đen nếu mèo có màu mắt riêng
        static void Pupil(Graphics g, CatColors lk, Brush ink, float x, float y, float w, float h)
        {
            if (lk.Eye == Color.Empty) { g.FillEllipse(ink, x, y, w, h); return; }
            // mắt màu to hơn một chút, tròng loang sáng dần xuống dưới, con ngươi dọc
            float k = 1.3f, cx = x + w / 2, cy = y + h / 2;
            w *= k; h *= k; x = cx - w / 2; y = cy - h / 2;
            using (var path = new GraphicsPath())
            {
                path.AddEllipse(x, y, w, h);
                using (var b = new LinearGradientBrush(new RectangleF(x, y - 0.5f, w, h + 1), Gfx.Shade(lk.Eye, 0.78f), Gfx.Tint(lk.Eye, 0.35f), 90f))
                    g.FillPath(b, path);
            }
            using (var p = new SolidBrush(Ink)) g.FillEllipse(p, cx - w * 0.17f, y + h * 0.12f, w * 0.34f, h * 0.76f);
            using (var o = new Pen(Ink, 0.9f)) g.DrawEllipse(o, x, y, w, h);
            using (var hl = new SolidBrush(Color.White)) g.FillEllipse(hl, x + w * 0.18f, y + h * 0.14f, w * 0.3f, w * 0.3f);
        }

        static readonly Color Gold =Gfx.C("FFC83D"), LoveRed = Gfx.C("F0476A"), TearBlue = Gfx.C("8FD0FF"), Vein = Gfx.C("E8414F");

        // Mắt, lông mày, má, miệng theo biểu cảm (toạ độ cục bộ, mặt quay sang trái)
        static void DrawFace(Graphics g, CatColors lk, int face, int facing, float lookX, float lookY, float tt)
        {
            // má hồng: thẹn / vui thì đỏ hơn, buồn / sợ thì nhạt
            int blushA = face == FaceLove ? 255 : face == FaceHappy || face == FaceExcited || face == FaceWink ? 240
                       : face == FaceSad || face == FaceNervous || face == FaceDizzy ? 120 : 210;
            float bs = face == FaceLove ? 1.35f : 1f;
            using (var b = new SolidBrush(Gfx.A(face == FaceLove ? Gfx.C("FF8DA8") : Blush, blushA)))
            {
                g.FillEllipse(b, -30.25f - 3.75f * bs, -12.9f - 2.1f * bs, 7.5f * bs, 4.2f * bs);
                g.FillEllipse(b, -1.75f - 3.75f * bs, -12.9f - 2.1f * bs, 7.5f * bs, 4.2f * bs);
            }

            using (var pen = new Pen(lk.Face, 1.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            using (var ink = new SolidBrush(lk.Face))
            using (var white = new SolidBrush(Color.White))
            using (var epen = new Pen(lk.EyeInk, 1.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            using (var eink = new SolidBrush(lk.EyeInk))
            {
                float ex = Gfx.Clamp(-facing * lookX * 0.35f, -1.4f, 1.4f), ey = Gfx.Clamp(lookY * 0.3f, -1f, 1.2f);
                float[] xs = { -25.5f, -8.5f };
                for (int i = 0; i < 2; i++)
                {
                    float x = xs[i];
                    switch (face)
                    {
                        case FaceBlink:
                        case FaceSleep:
                            g.DrawArc(epen, x - 3, -21, 6, 5, 20, 140); break;
                        case FaceHappy:
                            g.DrawArc(epen, x - 3, -19, 6, 5, 200, 140); break;
                        case FaceWink:
                            if (i == 1) g.DrawArc(epen, x - 3, -19, 6, 5, 200, 140);
                            else { Pupil(g, lk, eink, x - 2.4f, -20.4f, 4.8f, 4.8f); g.FillEllipse(white, x - 1.2f, -19.6f, 1.7f, 1.7f); }
                            break;
                        case FaceAngry:
                        {
                            float d = i == 0 ? 1 : -1; // > <
                            g.DrawLines(epen, new[] { Gfx.P(x - 2.5f * d, -20.5f), Gfx.P(x + 2f * d, -18), Gfx.P(x - 2.5f * d, -15.5f) });
                            break;
                        }
                        case FaceJudge:
                            Pupil(g, lk, eink, x - 2.4f + ex, -20.4f + ey, 4.8f, 4.8f);
                            g.DrawLine(epen, x - 3.2f, -19.5f, x + 3.2f, -19.5f); // mí sụp
                            break;
                        case FaceSleepy:
                        case FaceSmug:
                        {
                            // mí nặng trĩu: nửa dưới con ngươi; tự mãn thì liếc sang bên
                            float px = face == FaceSmug ? -1.2f : 0f;
                            float sag = face == FaceSleepy ? (float)Math.Sin(tt * 1.3) * 0.5f + 0.5f : 0f;
                            g.FillPie(eink, x - 2.6f + px, -20.4f + sag, 5.2f, 5.2f, 0, 180);
                            g.DrawLine(epen, x - 3.4f, -17.8f + sag + (i == 0 ? 0.4f : -0.4f) * (face == FaceSleepy ? 1 : 0), x + 3.4f, -17.8f + sag);
                            break;
                        }
                        case FaceExcited:
                            Star(g, Gold, x, -18f, 3.9f, 1.7f, tt * 2 + i);
                            break;
                        case FaceSurprised:
                            Pupil(g, lk, eink, x - 3.2f, -21.4f, 6.4f, 6.8f);
                            g.FillEllipse(white, x - 1.8f, -20.4f, 2.4f, 2.4f);
                            g.FillEllipse(white, x + 0.6f, -17.2f, 1.2f, 1.2f);
                            break;
                        case FaceCurious:
                            Pupil(g, lk, eink, x - 2.9f + ex * 0.5f, -21.2f, 5.8f, 6f);
                            g.FillEllipse(white, x - 1.6f + ex * 0.5f, -20.4f, 2.1f, 2.1f);
                            break;
                        case FaceNervous:
                        {
                            // mắt tròn trắng, con ngươi nhỏ run run
                            float jit = (float)Math.Sin(tt * 40 + i) * 0.5f;
                            using (var thin = new Pen(lk.EyeInk, 1.3f)) g.DrawEllipse(thin, x - 3f, -21f, 6f, 6f);
                            Pupil(g, lk, eink, x - 1.1f + jit, -19.1f, 2.2f, 2.2f);
                            break;
                        }
                        case FaceLove:
                        {
                            float beat = 1f + (float)Math.Abs(Math.Sin(tt * 5)) * 0.18f;
                            Heart(g, LoveRed, x, -18f, 3.4f * beat);
                            break;
                        }
                        case FaceDizzy:
                        {
                            float rot = tt * 400 % 360;
                            g.DrawArc(epen, x - 3, -21, 6, 6, rot, 280);
                            g.DrawArc(epen, x - 1.4f, -19.4f, 2.8f, 2.8f, rot + 180, 260);
                            break;
                        }
                        case FaceSad:
                            Pupil(g, lk, eink, x - 2.7f, -20.4f, 5.4f, 5.6f);
                            g.FillEllipse(white, x - 1.5f, -19.6f, 2.2f, 2.2f);
                            g.FillEllipse(white, x + 0.4f, -16.9f, 1.1f, 1.1f);
                            break;
                        default:
                            Pupil(g, lk, eink, x - 2.4f + ex, -20.4f + ey, 4.8f, 4.8f);
                            g.FillEllipse(white, x - 1.2f + ex, -19.6f + ey, 1.7f, 1.7f);
                            break;
                    }
                }

                // lông mày: giận chau xuống giữa, buồn / sợ nhướn lên giữa
                using (var brow = new Pen(lk.EyeInk, 1.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    if (face == FaceAngry) { g.DrawLine(brow, -29.5f, -26f, -22.5f, -23.5f); g.DrawLine(brow, -11.5f, -23.5f, -4.5f, -26f); }
                    else if (face == FaceSad || face == FaceNervous) { g.DrawLine(brow, -29f, -23.5f, -23f, -25.8f); g.DrawLine(brow, -11f, -25.8f, -5f, -23.5f); }
                    else if (face == FaceSmug) g.DrawArc(brow, -11.5f, -27f, 6f, 4f, 200, 140);
                }

                // nước mắt
                if (face == FaceSad)
                {
                    float fall = (float)(tt * 0.9 % 1.0);
                    using (var tb = new SolidBrush(Gfx.A(TearBlue, (int)(255 * (1 - fall * 0.6f)))))
                    {
                        g.FillEllipse(tb, -28.6f, -15.8f + fall * 6, 3.2f, 4.2f);
                        g.FillEllipse(tb, -11.6f, -15.8f + ((fall + 0.5f) % 1f) * 6, 3.2f, 4.2f);
                    }
                }

                // miệng
                switch (face)
                {
                    case FaceHappy:
                    case FaceExcited:
                    case FaceLove:
                        // há miệng cười, lưỡi hồng
                        g.FillPie(ink, -20.4f, -18.2f, 7.2f, 7.2f, 0, 180);
                        using (var tg = new SolidBrush(Gfx.C("FF8FA3"))) g.FillEllipse(tg, -18.6f, -13.5f, 3.6f, 2.4f);
                        break;
                    case FaceSurprised:
                        g.FillEllipse(ink, -18.6f, -15.8f, 3.6f, 4.4f);
                        break;
                    case FaceCurious:
                        g.DrawEllipse(pen, -18.1f, -15.2f, 2.6f, 2.8f);
                        break;
                    case FaceJudge:
                        g.DrawLine(pen, -19.8f, -13.6f, -14.2f, -13.6f);
                        break;
                    case FaceNervous:
                    case FaceDizzy:
                        g.DrawLines(pen, new[] { Gfx.P(-21f, -13.2f), Gfx.P(-19.3f, -14.6f), Gfx.P(-17.6f, -13.2f), Gfx.P(-15.9f, -14.6f), Gfx.P(-14.2f, -13.2f), Gfx.P(-12.6f, -14.6f) });
                        break;
                    case FaceSad:
                    case FaceAngry:
                        g.DrawArc(pen, -20f, -14.4f, 6.4f, 4.4f, 200, 140);
                        break;
                    case FaceSmug:
                        g.DrawArc(pen, -21, -16, 4.2f, 4f, 10, 160);
                        g.DrawLine(pen, -16.8f, -14.3f, -12.8f, -15.8f);
                        break;
                    case FaceWink:
                        g.DrawArc(pen, -21, -16, 4.2f, 4f, 10, 160);
                        g.DrawArc(pen, -16.8f, -16, 4.2f, 4f, 10, 160);
                        using (var tg = new SolidBrush(Gfx.C("FF8FA3"))) g.FillEllipse(tg, -18.3f, -13.4f, 3f, 3.4f);
                        using (var thin = new Pen(lk.Face, 1f)) g.DrawArc(thin, -18.3f, -13.4f, 3f, 3.4f, 0, 180);
                        break;
                    case FaceSleep:
                    case FaceSleepy:
                        g.DrawArc(pen, -19.4f, -15.4f, 3.2f, 3f, 10, 160);
                        g.DrawArc(pen, -16.2f, -15.4f, 3.2f, 3f, 10, 160);
                        break;
                    default:
                        g.DrawArc(pen, -21, -16, 4.2f, 4f, 10, 160);
                        g.DrawArc(pen, -16.8f, -16, 4.2f, 4f, 10, 160);
                        break;
                }

                // ria
                g.DrawLine(pen, -37, -20, -45, -22);
                g.DrawLine(pen, -37, -15.5f, -45, -15);
                g.DrawLine(pen, 4, -21, 11, -24);
                g.DrawLine(pen, 4.5f, -16.5f, 11.5f, -17.5f);
            }
        }

        // Ký hiệu nổi trên đầu (toạ độ màn hình, không lật chữ): ! ? ♪ gân giận, giọt mồ hôi, sao quay vòng
        static void DrawMark(Graphics g, int face, float cx, float cy, int facing, float tt)
        {
            float bob = (float)Math.Sin(tt * 6) * 1.2f;
            switch (face)
            {
                case FaceSurprised: Glyph(g, "!", World(cx, cy, facing, -36, -46), Gold, 17, bob); break;
                case FaceCurious: Glyph(g, "?", World(cx, cy, facing, -38, -44), Color.White, 15, bob); break;
                case FaceExcited: Glyph(g, "♪", World(cx, cy, facing, -40, -42), Gfx.C("7FD6FF"), 15, -Math.Abs(bob) * 2); break;
                case FaceAngry:
                {
                    var p = World(cx, cy, facing, -6, -36);
                    using (var pen = new Pen(Vein, 2.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        for (int k = 0; k < 4; k++)
                        {
                            float a = k * 90 + 45;
                            double r = a * Math.PI / 180;
                            float qx = p.X + (float)Math.Cos(r) * 4.2f, qy = p.Y + (float)Math.Sin(r) * 4.2f;
                            g.DrawArc(pen, qx - 3, qy - 3, 6, 6, a + 90, 90);
                        }
                    break;
                }
                case FaceNervous:
                {
                    // giọt mồ hôi chảy bên đầu
                    var p = World(cx, cy, facing, 1, -30);
                    float slide = (float)(tt * 1.2 % 1.0) * 5;
                    using (var path = new GraphicsPath())
                    {
                        float x = p.X, y = p.Y + slide;
                        path.AddBezier(x, y - 5, x + 1.5f, y - 2, x + 3.5f, y, x + 3.5f, y + 1.5f);
                        path.AddArc(x - 3.5f, y - 2, 7, 7, 0, 180);
                        path.AddBezier(x - 3.5f, y + 1.5f, x - 3.5f, y, x - 1.5f, y - 2, x, y - 5);
                        using (var b = new SolidBrush(TearBlue)) g.FillPath(b, path);
                        using (var pen = new Pen(Gfx.Shade(TearBlue, 0.6f), 1.1f)) g.DrawPath(pen, path);
                    }
                    break;
                }
                case FaceDizzy:
                {
                    // ba ngôi sao quay quanh đầu
                    var h = Head(cx, cy, facing);
                    for (int k = 0; k < 3; k++)
                    {
                        double a = tt * 4 + k * Math.PI * 2 / 3;
                        float sx = h.X + (float)Math.Cos(a) * 20, sy = h.Y - 14 + (float)Math.Sin(a) * 5;
                        Star(g, Gold, sx, sy, 3.6f, 1.6f, (float)a);
                    }
                    break;
                }
                case FaceSmug:
                {
                    var p = World(cx, cy, facing, -40, -40);
                    float tw = 0.75f + 0.25f * (float)Math.Abs(Math.Sin(tt * 5));
                    Star(g, Gold, p.X, p.Y, 5f * tw, 1.3f * tw, 0.3f, 4);
                    break;
                }
            }
        }

        static void Glyph(Graphics g, string s, PointF at, Color fill, float size, float dy)
        {
            using (var path = new GraphicsPath())
            using (var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                path.AddString(s, new FontFamily("Segoe UI"), (int)FontStyle.Bold, size, new PointF(at.X, at.Y + dy), fmt);
                using (var ol = new Pen(Ink, 3f) { LineJoin = LineJoin.Round }) g.DrawPath(ol, path);
                using (var b = new SolidBrush(fill)) g.FillPath(b, path);
            }
        }

        static void Star(Graphics g, Color col, float x, float y, float r, float r2, float rot, int n = 5)
        {
            var pts = new PointF[n * 2];
            for (int i = 0; i < n * 2; i++)
            {
                float rr = i % 2 == 0 ? r : r2;
                double a = rot - Math.PI / 2 + i * Math.PI / n;
                pts[i] = new PointF(x + (float)Math.Cos(a) * rr, y + (float)Math.Sin(a) * rr);
            }
            using (var b = new SolidBrush(col)) g.FillPolygon(b, pts);
            using (var p = new Pen(Gfx.Shade(col, 0.55f), 0.9f) { LineJoin = LineJoin.Round }) g.DrawPolygon(p, pts);
        }

        static void Heart(Graphics g, Color col, float x, float y, float r)
        {
            using (var path = new GraphicsPath())
            {
                path.AddBezier(x, y + r, x - r * 1.6f, y, x - r * 1.1f, y - r * 1.2f, x, y - r * 0.4f);
                path.AddBezier(x, y - r * 0.4f, x + r * 1.1f, y - r * 1.2f, x + r * 1.6f, y, x, y + r);
                using (var b = new SolidBrush(col)) g.FillPath(b, path);
                using (var w = new SolidBrush(Color.FromArgb(200, 255, 255, 255))) g.FillEllipse(w, x - r * 0.75f, y - r * 0.55f, r * 0.45f, r * 0.45f);
            }
        }

        // Icon: đầu mèo (icon khay, cửa sổ Cài đặt)
        public static Bitmap Icon(CatColors lk, int size)
        {
            var bmp = new Bitmap(size, size);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                float s = size / 54f;
                g.ScaleTransform(s, s);
                g.TranslateTransform(27 + 19, 27 + 19 + 2); // đầu ở toạ độ cục bộ khoảng (-19, -19)
                g.SetClip(new RectangleF(-46, -48, 54, 54));
                DrawBody(g, lk, 0, 0, -1, FaceNormal, false, 0, 0, false, 0, 0, 0);
            }
            return bmp;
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
            P("inkwhite",  "Trắng viền đen · Phím cam",       "Ink & White · Orange accents",    "1C1C20", "FAFAF7", "F2A33A", "F2A33A", "FFC266", "F4F4F2"),
            P("bluenavy",  "Trắng xanh navy · Vỏ bạc",        "White & Navy · Silver case",      "DDE1E7", "FBFCFE", "1F2A48", "CFE2F6", "7CF0C8", "F4F6F9", 0, 3),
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

        public static KbStyle Custom(Settings s)
        {
            Color acc = Gfx.C(s.KAccent);
            return Make("custom", "Tùy chỉnh · Màu của bạn", "Custom · Your colors", Gfx.C(s.KBody), Gfx.C(s.KCap), acc,
                Gfx.Lerp(acc, Gfx.C(s.KCap), 0.45f), Gfx.C(s.KPress), Gfx.C(s.KMouse), s.KGlow, s.KTexture, s.KMouseShape, false);
        }
    }

    // ================= Bố cục phím =================
    // 60% (gọn), 65% (thêm cột mũi tên), 98 (1800: có hàng F + bàn số), 108 (đầy đủ), Mac (hàng F thấp, mũi tên chữ T ngược)
    class KeyLayout
    {
        public static readonly string[] Ids = { "60", "65", "98", "108", "f108", "mac" };
        public static string Name(string id)
        {
            switch (id)
            {
                case "65": return "65%";
                case "98": return L.T("98 phím", "98 keys");
                case "108": return L.T("108 phím", "108 keys");
                case "f108": return L.T("108 + núm", "108 + knob");
                case "mac": return "Mac";
                default: return "60%";
            }
        }
        public static bool Valid(string id) { return Array.IndexOf(Ids, id) >= 0; }

        public readonly string Id;
        public float KX, KY = 228f, KW, KH, U, Pitch;
        public readonly List<KeyCap> Keys = new List<KeyCap>();
        public readonly Dictionary<int, KeyCap> Map = new Dictionary<int, KeyCap>();
        // Phụ kiện trên thân (bố cục "f108"): màn hình nhỏ, núm xoay, 3 đèn báo cạnh Esc
        public bool HasExtras;
        public RectangleF Screen;
        public PointF Knob, Leds;
        public float KnobR;
        float cursor, y, rowPitch, keyH;
        bool started;

        // Tính kích thước 1 đơn vị phím để cả bàn phím vừa khung (rộng tối đa 232)
        void Begin(float units, float rows)
        {
            U = Math.Min(13f, (232f - 11f) / units);
            Pitch = U * 0.8f;
            KW = units * U + 11f;
            KH = rows * Pitch + 6f;
            KX = Math.Max(56f, 150f - KW / 2f);
            y = KY + 4f;
        }
        void Row(float hScale = 1f)
        {
            if (started) y += rowPitch;
            started = true;
            rowPitch = Pitch * hScale;
            keyH = Pitch * 0.77f * hScale;
            cursor = 0;
        }
        void Gap(float units) { cursor += units; }
        KeyCap Make(float units, float top, float h, int[] vks)
        {
            var c = new KeyCap();
            float r = 2.2f * U / 13f;
            c.X = KX + 5.5f + cursor * U + 0.75f;
            c.Y = top;
            c.W = units * U - 1.5f;
            c.H = h;
            c.Shade = Gfx.RR(c.X, c.Y + h * 0.19f, c.W, c.H, r);
            c.Top = Gfx.RR(c.X, c.Y, c.W, c.H - h * 0.15f, r);
            Keys.Add(c);
            foreach (int v in vks) if (!Map.ContainsKey(v)) Map[v] = c;
            return c;
        }
        KeyCap Add(float units, params int[] vks) { var c = Make(units, y, keyH, vks); cursor += units; return c; }
        // phím cao 2 hàng (dấu + và Enter của bàn số); hàng dưới cần Gap đúng chỗ này
        KeyCap AddTall(float units, params int[] vks) { var c = Make(units, y, rowPitch + keyH, vks); cursor += units; return c; }
        // hai phím nửa chiều cao chồng lên nhau (mũi tên lên/xuống kiểu Mac)
        void AddStack(float units, int top, int bottom)
        {
            float h = keyH / 2f - 0.5f;
            Make(units, y, h, new[] { top });
            Make(units, y + h + 1f, h, new[] { bottom });
            cursor += units;
        }
        static KeyCap Acc(KeyCap c, int a) { c.Accent = a; return c; }

        void Digits() { for (int i = 0; i < 10; i++) Add(1, i < 9 ? 0x31 + i : 0x30); }
        void Fn(int from, int count) { for (int i = 0; i < count; i++) Add(1, 0x70 + from + i); }
        // các hàng chính 15 đơn vị (dùng chung cho 65/98/108/Mac)
        void MainNumberRow(float back) { Add(1, 0xC0); Digits(); Add(1, 0xBD); Add(1, 0xBB); Acc(Add(back, 0x08), 2); }
        void MainTopRow(float slash) { Add(1.5f, 0x09); foreach (char ch in "QWERTYUIOP") Add(1, ch); Add(1, 0xDB); Add(1, 0xDD); Add(slash, 0xDC); }
        void MainHomeRow(float enter) { Add(1.75f, 0x14); foreach (char ch in "ASDFGHJKL") Add(1, ch); Add(1, 0xBA); Add(1, 0xDE); Acc(Add(enter, 0x0D), 1); }
        void MainShiftRow(float rshift) { Add(2.25f, 0xA0, 0x10); foreach (char ch in "ZXCVBNM") Add(1, ch); Add(1, 0xBC); Add(1, 0xBE); Add(1, 0xBF); Add(rshift, 0xA1); }

        public KeyLayout() : this("60") { }

        public KeyLayout(string id)
        {
            Id = Valid(id) ? id : "60";
            switch (Id)
            {
                case "65": Build65(); break;
                case "98": Build98(); break;
                case "108": Build108(); break;
                case "f108": BuildF108(); break;
                case "mac": BuildMac(); break;
                default: Build60(); break;
            }
        }

        void Build60()
        {
            Begin(13, 5);
            Row();
            Acc(Add(1, 0x1B, 0xC0), 1);
            for (int i = 0; i < 10; i++) Add(1, i < 9 ? 0x31 + i : 0x30, 0x70 + i, 0x60 + (i < 9 ? i + 1 : 0));
            Add(1, 0xBD, 0xBB, 0x7A, 0x7B, 0x6D, 0x6B);
            Acc(Add(1, 0x08, 0x2E), 2);
            Row();
            Add(1.5f, 0x09);
            foreach (char ch in "QWERTYUIOP") Add(1, ch);
            Add(1.5f, 0xDB, 0xDD, 0xDC);
            Row();
            Add(1.75f, 0x14);
            foreach (char ch in "ASDFGHJKL") Add(1, ch);
            Add(1, 0xBA, 0xDE);
            Acc(Add(1.25f, 0x0D), 1);
            Row();
            Add(2, 0xA0, 0x10);
            foreach (char ch in "ZXCVBNM") Add(1, ch);
            Add(1.5f, 0xBC, 0xBE, 0xBF, 0x6E, 0x6F, 0x6A);
            Add(2.5f, 0xA1);
            Row();
            Add(1.5f, 0xA2, 0x11);
            Add(1, 0x5B, 0x5C);
            Add(1.25f, 0xA4, 0x12);
            Add(5.5f, 0x20);
            Add(1.25f, 0xA5);
            Add(1.25f, 0xA3, 0x5D);
            Acc(Add(1.25f, 0x25, 0x26, 0x27, 0x28, 0x2D, 0x24, 0x23, 0x21, 0x22), 2);
        }

        void Build65()
        {
            Begin(16, 5);
            Row(); Acc(Add(1, 0x1B, 0xC0), 1); Digits(); Add(1, 0xBD); Add(1, 0xBB); Acc(Add(2, 0x08), 2); Add(1, 0x2E, 0x2D);
            Row(); MainTopRow(1.5f); Add(1, 0x21, 0x24);
            Row(); MainHomeRow(2.25f); Add(1, 0x22, 0x23);
            Row(); Add(2.25f, 0xA0, 0x10); foreach (char ch in "ZXCVBNM") Add(1, ch); Add(1, 0xBC); Add(1, 0xBE); Add(1, 0xBF); Add(1.75f, 0xA1); Acc(Add(1, 0x26), 2); Add(1, 0x2C);
            Row(); Add(1.25f, 0xA2, 0x11); Add(1.25f, 0x5B, 0x5C); Add(1.25f, 0xA4, 0x12); Add(6.25f, 0x20); Add(1, 0xA5); Add(1, 0x5D); Add(1, 0xA3);
            Acc(Add(1, 0x25), 2); Acc(Add(1, 0x28), 2); Acc(Add(1, 0x27), 2);
        }

        void Build98()
        {
            Begin(19, 6);
            Row(); Acc(Add(1, 0x1B), 1); Gap(0.5f); Fn(0, 4); Gap(0.25f); Fn(4, 4); Gap(0.25f); Fn(8, 4); Gap(0.5f); Add(1, 0x2D); Add(1, 0x2E); Add(1, 0x21); Add(1, 0x22);
            Row(); MainNumberRow(2); Add(1, 0x90); Add(1, 0x6F); Add(1, 0x6A); Add(1, 0x6D);
            Row(); MainTopRow(1.5f); Add(1, 0x67, 0x24); Add(1, 0x68); Add(1, 0x69); Add(1, 0x6B);
            Row(); MainHomeRow(2.25f); Add(1, 0x64); Add(1, 0x65); Add(1, 0x66); Gap(1);
            Row(); Add(2.25f, 0xA0, 0x10); foreach (char ch in "ZXCVBNM") Add(1, ch); Add(1, 0xBC); Add(1, 0xBE); Add(1, 0xBF); Add(1.75f, 0xA1);
            Acc(Add(1, 0x26), 2); Add(1, 0x61, 0x23); Add(1, 0x62); Add(1, 0x63); Gap(1);
            Row(); Add(1.25f, 0xA2, 0x11); Add(1.25f, 0x5B, 0x5C); Add(1.25f, 0xA4, 0x12); Add(6.25f, 0x20); Add(1, 0xA5); Add(1, 0xA3, 0x5D);
            Acc(Add(1, 0x25), 2); Acc(Add(1, 0x28), 2); Acc(Add(1, 0x27), 2); Add(2, 0x60); Add(1, 0x6E); Gap(1);
        }

        void Build108()
        {
            Begin(22.5f, 6);
            Row(); Acc(Add(1, 0x1B), 1); Gap(1); Fn(0, 4); Gap(0.5f); Fn(4, 4); Gap(0.5f); Fn(8, 4); Gap(0.25f); Add(1, 0x2C); Add(1, 0x91); Add(1, 0x13);
            Row(); MainNumberRow(2); Gap(0.25f); Add(1, 0x2D); Add(1, 0x24); Add(1, 0x21); Gap(0.25f); Add(1, 0x90); Add(1, 0x6F); Add(1, 0x6A); Add(1, 0x6D);
            Row(); MainTopRow(1.5f); Gap(0.25f); Add(1, 0x2E); Add(1, 0x23); Add(1, 0x22); Gap(0.25f); Add(1, 0x67); Add(1, 0x68); Add(1, 0x69); Add(1, 0x6B);
            Row(); MainHomeRow(2.25f); Gap(3.5f); Add(1, 0x64); Add(1, 0x65); Add(1, 0x66);
            Row(); MainShiftRow(2.75f); Gap(1.25f); Acc(Add(1, 0x26), 2); Gap(1.25f); Add(1, 0x61); Add(1, 0x62); Add(1, 0x63);
            Row(); Add(1.25f, 0xA2, 0x11); Add(1.25f, 0x5B); Add(1.25f, 0xA4, 0x12); Add(6.25f, 0x20); Add(1.25f, 0xA5); Add(1.25f, 0x5C); Add(1.25f, 0x5D); Add(1.25f, 0xA3);
            Gap(0.25f); Acc(Add(1, 0x25), 2); Acc(Add(1, 0x28), 2); Acc(Add(1, 0x27), 2); Gap(0.25f); Add(2, 0x60); Add(1, 0x6E);
        }

        // 108 phím có màn hình nhỏ + núm xoay góc trên phải, dấu + và Enter bàn số cao 2 hàng.
        // Màu phím: 0 phím chữ, 2 phím chức năng (Accent2), 1 phím điểm nhấn: Esc, Space, Enter, mũi tên (Accent1)
        void BuildF108()
        {
            Begin(22.5f, 6);
            HasExtras = true;
            Row(); Acc(Add(1, 0x1B), 1);
            Leds = new PointF(KX + 5.5f + cursor * U + U * 0.5f, y + keyH / 2f); Gap(1);
            Fn(0, 4); Gap(0.5f); Fn(4, 4); Gap(0.5f); Fn(8, 4); Gap(0.25f);
            Acc(Add(1, 0x2C), 2); Acc(Add(1, 0x91), 2); Acc(Add(1, 0x13), 2); Gap(0.25f);
            Screen = new RectangleF(KX + 5.5f + cursor * U + 0.75f, y - 0.5f, U * 2.3f, keyH + 1f);
            KnobR = keyH * 0.62f;
            Knob = new PointF(KX + 5.5f + 21.85f * U, y + keyH / 2f);
            Row(); Add(1, 0xC0); Digits(); Add(1, 0xBD); Add(1, 0xBB); Acc(Add(2, 0x08), 2); Gap(0.25f);
            Acc(Add(1, 0x2D), 2); Acc(Add(1, 0x24), 2); Acc(Add(1, 0x21), 2); Gap(0.25f);
            Acc(Add(1, 0x90), 2); Acc(Add(1, 0x6F), 2); Acc(Add(1, 0x6A), 2); Acc(Add(1, 0x6D), 2);
            Row(); Acc(Add(1.5f, 0x09), 2); foreach (char ch in "QWERTYUIOP") Add(1, ch); Add(1, 0xDB); Add(1, 0xDD); Add(1.5f, 0xDC); Gap(0.25f);
            Acc(Add(1, 0x2E), 2); Acc(Add(1, 0x23), 2); Acc(Add(1, 0x22), 2); Gap(0.25f);
            Add(1, 0x67); Add(1, 0x68); Add(1, 0x69); Acc(AddTall(1, 0x6B), 2);
            Row(); Acc(Add(1.75f, 0x14), 2); foreach (char ch in "ASDFGHJKL") Add(1, ch); Add(1, 0xBA); Add(1, 0xDE); Acc(Add(2.25f, 0x0D), 1); Gap(3.5f);
            Add(1, 0x64); Add(1, 0x65); Add(1, 0x66);
            Row(); Acc(Add(2.25f, 0xA0, 0x10), 2); foreach (char ch in "ZXCVBNM") Add(1, ch); Add(1, 0xBC); Add(1, 0xBE); Add(1, 0xBF); Acc(Add(2.75f, 0xA1), 2);
            Gap(1.25f); Acc(Add(1, 0x26), 1); Gap(1.25f); Add(1, 0x61); Add(1, 0x62); Add(1, 0x63); Acc(AddTall(1), 1);
            Row(); Acc(Add(1.25f, 0xA2, 0x11), 2); Acc(Add(1.25f, 0x5B), 2); Acc(Add(1.25f, 0xA4, 0x12), 2); Acc(Add(6.25f, 0x20), 1);
            Acc(Add(1.25f, 0xA5), 2); Acc(Add(1.25f, 0xFF), 2); Acc(Add(1.25f, 0x5D, 0x5C), 2); Acc(Add(1.25f, 0xA3), 2);
            Gap(0.25f); Acc(Add(1, 0x25), 1); Acc(Add(1, 0x28), 1); Acc(Add(1, 0x27), 1); Gap(0.25f); Add(2, 0x60); Add(1, 0x6E);
        }

        void BuildMac()
        {
            Begin(15, 5.6f);
            Row(0.6f); Acc(Add(1.5f, 0x1B), 1); Fn(0, 12); Add(1.5f, 0x2E);
            Row(); MainNumberRow(1.5f);
            Row(); MainTopRow(1.5f);
            Row(); MainHomeRow(2.25f);
            Row(); MainShiftRow(2.75f);
            Row(); Add(1, 0xFF); Add(1, 0xA2, 0x11); Add(1, 0xA4, 0x12); Add(1.25f, 0x5B); Add(5.5f, 0x20); Add(1.25f, 0x5C); Add(1, 0xA5, 0xA3, 0x5D);
            Acc(Add(1, 0x25), 2); AddStack(1, 0x26, 0x28); Acc(Add(1, 0x27), 2);
        }
    }

    // ================= Vẽ bàn phím + chuột =================
    static class Desk
    {
        // Kích thước thân bàn phím theo bố cục đang vẽ (đặt bởi Use)
        public static float KX = 60f, KY = 228f, KW = 180f, KH = 58f;
        static readonly KeyLayout previewLayout = new KeyLayout();
        public static void Use(KeyLayout lay) { KX = lay.KX; KY = lay.KY; KW = lay.KW; KH = lay.KH; }

        // Vị trí giữa con chuột trên bàn khi chưa dịch chuyển (mx, my: độ lệch theo con trỏ thật)
        public const float MouseX = 38f, MouseY = 268f;
        // Màu sáng riêng cho từng nút chuột
        public static readonly Color ClickLCol = Gfx.C("5AB4FF"), ClickMCol = Gfx.C("FFD54F"), ClickRCol = Gfx.C("FF7A8A");

        public static void Paint(Graphics g, KbStyle kb, KeyLayout lay, float tt, float clickL, float clickR, float clickM = 0, float mx = 0, float my = 0)
        {
            Use(lay);
            PaintUnderglow(g, kb, tt);
            PaintKeyboard(g, kb, lay.Keys, tt);
            if (lay.HasExtras) PaintExtras(g, kb, lay, tt);
            var st = g.Save();
            g.TranslateTransform(mx, my);
            PaintMouse(g, kb, clickL, clickR, clickM);
            g.Restore(st);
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
            // bóng đổ mềm dưới bàn phím
            for (int i = 3; i >= 1; i--)
                using (var b = new SolidBrush(Color.FromArgb(16, 0, 0, 0)))
                using (var sp = Gfx.RR(KX - i * 0.8f, KY + 2 + i * 0.8f, KW + i * 1.6f, KH, 8 + i)) g.FillPath(b, sp);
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

        // Màn hình nhỏ hiện giờ thật, núm xoay bạc, 3 đèn báo
        static void PaintExtras(Graphics g, KbStyle kb, KeyLayout lay, float tt)
        {
            // 3 đèn báo cạnh Esc
            for (int i = -1; i <= 1; i++)
                using (var b = new SolidBrush(Gfx.A(Gfx.C("6FB7FF"), 220)))
                    g.FillEllipse(b, lay.Leds.X - 1f, lay.Leds.Y + i * lay.Pitch * 0.22f - 1f, 2f, 2f);

            // màn hình
            var r = lay.Screen;
            using (var p = Gfx.RR(r.X - 0.8f, r.Y - 0.8f, r.Width + 1.6f, r.Height + 1.6f, 1.6f))
            using (var b = new SolidBrush(Gfx.C("C9CDD4"))) g.FillPath(b, p);
            using (var p = Gfx.RR(r.X, r.Y, r.Width, r.Height, 1.2f))
            using (var b = new SolidBrush(Gfx.C("0E1220"))) g.FillPath(b, p);
            float fs = Math.Max(3f, r.Height * 0.42f);
            using (var f = new Font("Segoe UI", fs, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var b = new SolidBrush(Gfx.C("E8F1FF")))
            {
                var fmt = StringFormat.GenericTypographic;
                string time = DateTime.Now.ToString("HH:mm");
                SizeF ts = g.MeasureString(time, f, 100, fmt);
                g.DrawString(time, f, b, r.X + (r.Width - ts.Width) / 2, r.Y + r.Height * 0.12f, fmt);
            }
            // dải trạng thái màu dưới giờ
            float bw = r.Width * 0.18f, by = r.Bottom - r.Height * 0.26f;
            string[] cols = { "FFD34D", "6FE38A", "6FB7FF", "FF7FA8" };
            for (int i = 0; i < 4; i++)
                using (var b = new SolidBrush(Gfx.C(cols[i])))
                    g.FillRectangle(b, r.X + r.Width * 0.12f + i * (bw + r.Width * 0.02f), by, bw, r.Height * 0.12f);

            // núm xoay: viền tối, mặt bạc chuyển sắc, vạch chỉ, đốm sáng
            var c = lay.Knob; float rr = lay.KnobR;
            using (var b = new SolidBrush(Color.FromArgb(70, 0, 0, 0))) g.FillEllipse(b, c.X - rr - 0.5f, c.Y - rr + 1f, rr * 2 + 1f, rr * 2 + 1f);
            using (var b = new LinearGradientBrush(new RectangleF(c.X - rr, c.Y - rr, rr * 2, rr * 2), Gfx.C("FBFCFE"), Gfx.C("9AA1AC"), 60f))
                g.FillEllipse(b, c.X - rr, c.Y - rr, rr * 2, rr * 2);
            using (var p = new Pen(Gfx.C("7E8591"), 0.7f)) g.DrawEllipse(p, c.X - rr, c.Y - rr, rr * 2, rr * 2);
            using (var p = new Pen(Color.FromArgb(120, 255, 255, 255), 0.8f)) g.DrawEllipse(p, c.X - rr * 0.68f, c.Y - rr * 0.68f, rr * 1.36f, rr * 1.36f);
            using (var p = new Pen(Gfx.C("5E6570"), 0.9f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                g.DrawLine(p, c.X, c.Y - rr * 0.78f, c.X, c.Y - rr * 0.4f);
        }

        static GraphicsPath MousePath(int shape)
        {
            var p = new GraphicsPath();
            switch (shape)
            {
                // chuột nằm bên trái bàn phím (tay trái cầm chuột)
                case 1: // công thái học
                    p.AddClosedCurve(new[] { Gfx.P(38, 252), Gfx.P(29, 256), Gfx.P(26, 267), Gfx.P(29, 279), Gfx.P(38, 284),
                        Gfx.P(48, 282), Gfx.P(53, 276), Gfx.P(50, 265), Gfx.P(46, 256) }, 0.5f);
                    break;
                case 2: p.AddEllipse(29, 252, 17, 31); break; // esports nhỏ gọn
                default: p.AddEllipse(28, 254, 20, 28); break;
            }
            return p;
        }

        static void PaintMouse(Graphics g, KbStyle kb, float clickL, float clickR, float clickM)
        {
            using (var path = MousePath(kb.MouseShape))
            {
                RectangleF r = path.GetBounds();
                Color shadeCol = Gfx.Shade(kb.MouseCol, Gfx.Lum(kb.MouseCol) < 0.3f ? 0.5f : 0.8f);
                // dây chuột
                float bx = r.X + r.Width / 2, by = r.Bottom - 2;
                using (var p = new Pen(Gfx.C("6E6E78"), 1.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    g.DrawBezier(p, bx, by, bx + 1, by + 8, bx - 6, by + 10, bx - 4, by + 20);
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
                if (clickL > 0) using (var b = new SolidBrush(Gfx.A(ClickLCol, (int)(255 * clickL)))) g.FillRectangle(b, r.X, r.Y, cx - r.X, my - r.Y);
                if (clickR > 0) using (var b = new SolidBrush(Gfx.A(ClickRCol, (int)(255 * clickR)))) g.FillRectangle(b, cx, r.Y, r.Right - cx, my - r.Y);
                using (var p = new Pen(kb.Neon || kb.Rgb ? Gfx.A(kb.Accent2, 200) : shadeCol, 1f))
                {
                    g.DrawLine(p, cx, r.Y, cx, my);
                    g.DrawLine(p, r.X, my, r.Right, my);
                }
                g.Restore(st);
                // con lăn
                Color wheel = kb.Rgb ? Gfx.Hsv(0.55f, 0.7f, 1f) : (kb.Neon ? kb.Accent1 : Gfx.Shade(shadeCol, 0.85f));
                if (clickM > 0) wheel = Gfx.Lerp(wheel, ClickMCol, clickM);
                if (clickM > 0) using (var b = new SolidBrush(Gfx.A(ClickMCol, (int)(110 * clickM)))) g.FillEllipse(b, cx - 5, r.Y + 2.5f, 10, 10);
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
                var src = new RectangleF(22, 218, 224, 74);
                float s = Math.Min(w / src.Width, h / src.Height);
                g.TranslateTransform((w - src.Width * s) / 2, (h - src.Height * s) / 2);
                g.ScaleTransform(s, s);
                g.TranslateTransform(-src.X, -src.Y);
                Paint(g, kb, previewLayout, 0.6f, 0, 0);
            }
            return bmp;
        }
    }
}
