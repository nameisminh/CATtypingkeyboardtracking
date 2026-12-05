// Trang phục đợt 3: hoàng tử, ninja, cướp biển, đầu bếp, bác sĩ, gấu trúc, tiên cá, áo len cầu vồng, vest, hoa anh đào.
// Gọi từ nhánh default của OutfitSpan2 / OutfitDetail2 / OutfitTop2 (Outfits2.cs).
using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace MeoGoPhim
{
    static partial class MiniCat
    {
        [ThreadStatic] static string shirtNum;
        static string ShirtNum(string def) { return string.IsNullOrEmpty(shirtNum) ? def : shirtNum; }

        // ---- Logo riêng trên áo (người dùng tự chọn ảnh, lưu ở thư mục logos/<id áo>.png, không đi kèm app) ----
        public static readonly string[] LogoShirts = { "jersey", "juve", "mu" };
        public static string LogoDir { get { return System.IO.Path.Combine(Settings.Dir, "logos"); } }
        static readonly System.Collections.Generic.Dictionary<string, Image> logoCache = new System.Collections.Generic.Dictionary<string, Image>();
        public static void ResetLogos()
        {
            lock (logoCache) { foreach (var im in logoCache.Values) if (im != null) im.Dispose(); logoCache.Clear(); }
        }
        static Image ShirtLogo(string id)
        {
            lock (logoCache)
            {
                Image im;
                if (logoCache.TryGetValue(id, out im)) return im;
                im = null;
                try
                {
                    string f = System.IO.Path.Combine(LogoDir, id + ".png");
                    if (System.IO.File.Exists(f)) using (var src = Image.FromFile(f)) im = new Bitmap(src);
                }
                catch { im = null; }
                logoCache[id] = im;
                return im;
            }
        }
        // Bố cục áo bóng đá: huy hiệu ở ngực (phía trước, cao), số áo nằm giữa khoảng trống còn lại tới viền gấu (limit),
        // cỡ số vừa khít khoảng đó (2 chữ số rộng hơn 1 chữ số). Không đủ chỗ (chibi, mèo con) thì chỉ để huy hiệu.
        static void KitLayout(float headR, float R, string num, float limit, out float bx, out float nx, out float ns)
        {
            float span = R - headR;
            bx = headR + Math.Max(11f, span * 0.37f);   // cổ áo và viền đầu che khoảng 8 đơn vị đầu tiên
            float a = bx + 5.2f, room = limit - 0.8f - a;
            ns = Math.Min(10f, room / (num.Length >= 2 ? 1.12f : 0.66f));
            nx = a + room / 2;
            if (ns < 6.5f) ns = 0;
        }

        // Vẽ logo vừa khung vuông cạnh 2r, không bị lật khi mèo quay
        static bool DrawShirtLogo(Graphics g, string id, float x, float y, float r)
        {
            var im = ShirtLogo(id);
            if (im == null) return false;
            float k = Math.Min(2 * r / im.Width, 2 * r / im.Height), w = im.Width * k, h = im.Height * k;
            var st = g.Save();
            g.TranslateTransform(x, y);
            using (var m = g.Transform) if (m.Elements[0] * m.Elements[3] - m.Elements[1] * m.Elements[2] < 0) g.ScaleTransform(-1, 1);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.DrawImage(im, new RectangleF(-w / 2, -h / 2, w, h));
            g.Restore(st);
            return true;
        }

        // Huy hiệu ngực (vẽ đơn giản theo màu và dáng của đội, không chép logo gốc)
        static void ClubBadge(Graphics g, string id, float x, float y, float r)
        {
            if (DrawShirtLogo(g, id, x, y, r * 1.25f)) return;
            if (id == "juve")
            {
                using (var p = Gfx.RR(x - r * 0.8f, y - r, r * 1.6f, r * 2f, r * 0.7f)) Outline(g, p, Color.White, 1f);
                using (var o = new Pen(Gfx.C("1E1E22"), r * 0.42f) { StartCap = LineCap.Flat, EndCap = LineCap.Round })
                {
                    g.DrawLine(o, x + r * 0.15f, y - r * 0.62f, x + r * 0.15f, y + r * 0.2f);
                    g.DrawArc(o, x - r * 0.45f, y - r * 0.2f, r * 0.6f, r * 0.75f, 0, 150);
                }
                using (var o = new Pen(Gfx.C("1E1E22"), r * 0.3f)) g.DrawLine(o, x - r * 0.3f, y - r * 0.62f, x - r * 0.3f, y + r * 0.05f);
            }
            else if (id == "mu")
            {
                Dot(g, Gfx.C("FFD23F"), x, y, r, 1f);
                Dot(g, Gfx.C("D7191F"), x, y, r * 0.66f, 0.8f);
                // đinh ba vàng giữa huy hiệu
                using (var t = new Pen(Gfx.C("FFD23F"), r * 0.16f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    g.DrawLine(t, x, y - r * 0.45f, x, y + r * 0.5f);
                    g.DrawLine(t, x - r * 0.32f, y - r * 0.15f, x + r * 0.32f, y - r * 0.15f);
                    g.DrawLine(t, x - r * 0.32f, y - r * 0.15f, x - r * 0.32f, y - r * 0.42f);
                    g.DrawLine(t, x + r * 0.32f, y - r * 0.15f, x + r * 0.32f, y - r * 0.42f);
                }
            }
        }

        static void OutfitSpan3(string id, RectangleF b, ref float x1)
        {
            if (id == "anhdao") x1 = b.Right - 4f;
            if (id == "juve" || id == "mu") x1 = b.Right - 2f;
            if (id == "hoangtu" || id == "bacsi") x1 = b.Right - 6f;
        }
        static bool OutfitHind3(string id) { return id == "gautruc" || id == "tienca"; }

        static void Nut(Graphics g, Color c, float x, float y, float r)
        {
            Dot(g, c, x, y, r, 0.8f);
            using (var hl = new SolidBrush(Color.FromArgb(200, 255, 255, 255))) g.FillEllipse(hl, x - r * 0.55f, y - r * 0.6f, r * 0.6f, r * 0.6f);
        }
        static void BowTie(Graphics g, Color c, float x, float y, float s)
        {
            Poly(g, c, Gfx.P(x, y), Gfx.P(x - 4.6f * s, y - 3f * s), Gfx.P(x - 4.6f * s, y + 3f * s));
            Poly(g, c, Gfx.P(x, y), Gfx.P(x + 4.6f * s, y - 3f * s), Gfx.P(x + 4.6f * s, y + 3f * s));
            Dot(g, Gfx.Shade(c, 0.8f), x, y, 1.5f * s, 1f);
        }

        static void OutfitDetail3(Graphics g, string id, RectangleF b, RectangleF hd, float hem, float headR, float tt, Color main)
        {
            float L = b.Left, R = b.Right, T = b.Top, W = b.Width, H = b.Height, Bt = b.Bottom;
            switch (id)
            {
                case "hoangtu":
                {
                    // áo hoàng tử: dây thừng vàng ngang ngực, đai chéo đỏ viền vàng, gấu viền vàng
                    using (var cord = new Pen(Gold, 1.3f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        for (int i = 0; i < 4; i++)
                        {
                            float y = T + H * (0.28f + i * 0.17f), x = headR + 5f;
                            g.DrawLine(cord, x, y, x + 9f, y);
                            g.DrawEllipse(cord, x + 9f, y - 1.2f, 2.4f, 2.4f);
                        }
                    using (var sash = new GraphicsPath())
                    {
                        sash.AddPolygon(new[] { Gfx.P(headR + 12f, T - 3), Gfx.P(headR + 16.5f, T - 3), Gfx.P(hem + 2f, Bt + 3), Gfx.P(hem - 2.5f, Bt + 3) });
                        using (var rb = new SolidBrush(Gfx.C("C8283C"))) g.FillPath(rb, sash);
                        using (var gp = new Pen(Gold, 1.1f)) g.DrawPath(gp, sash);
                    }
                    break;
                }
                case "ninja":
                {
                    // đồ ninja: vạt áo bắt chéo, đai đỏ thắt nút, dây buông
                    using (var wrap = new Pen(Gfx.Tint(main, 0.25f), 1.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        g.DrawBezier(wrap, headR + 2, T + 1, headR + 6, T + H * 0.3f, L + W * 0.5f, T + H * 0.55f, L + W * 0.56f, T + H * 0.62f);
                    float a = L + W * 0.6f;
                    using (var belt = Span(b, a, a + 4.6f))
                    using (var rb = new SolidBrush(Gfx.C("D7263D"))) g.FillPath(rb, belt);
                    using (var ed = new Pen(Ink, 1f)) { RingLine(g, ed, b, a); RingLine(g, ed, b, a + 4.6f); }
                    float kx = a + 2.6f, ky = T + H * 0.62f;
                    Poly(g, Gfx.C("D7263D"), Gfx.P(kx, ky), Gfx.P(kx - 2.2f, Bt + 3), Gfx.P(kx + 0.6f, Bt + 3));
                    Poly(g, Gfx.C("D7263D"), Gfx.P(kx, ky), Gfx.P(kx + 2.6f, Bt + 2), Gfx.P(kx + 4.8f, Bt + 1));
                    Dot(g, Gfx.C("B01E30"), kx, ky, 1.9f, 1f);
                    break;
                }
                case "cuopbien":
                {
                    // cướp biển: áo sọc đỏ trắng, áo gilê nâu khuy vàng, đai đỏ
                    using (var sp = new Pen(Gfx.C("D63A3A"), 2.2f))
                        for (float y = T + 1.5f; y < Bt + 3; y += 4.4f) g.DrawLine(sp, L - 4, y, R + 4, y);
                    float vx = L + W * 0.56f;
                    using (var vest = Span(b, float.NaN, vx))
                    using (var vb = new SolidBrush(main)) g.FillPath(vb, vest);
                    using (var ed = new Pen(Ink, 1.3f)) RingLine(g, ed, b, vx);
                    for (int i = 0; i < 3; i++) Nut(g, Gold, vx - 2.6f, T + H * (0.32f + i * 0.22f), 1.2f);
                    using (var sash = Span(b, vx + 2f, vx + 6f))
                    using (var rb = new SolidBrush(Gfx.C("E8B33A"))) g.FillPath(rb, sash);
                    using (var ed = new Pen(Ink, 0.9f)) { RingLine(g, ed, b, vx + 2f); RingLine(g, ed, b, vx + 6f); }
                    break;
                }
                case "aobep":
                {
                    // áo đầu bếp: hai hàng khuy, túi ngực có muỗng
                    for (int i = 0; i < 3; i++)
                    {
                        float y = T + H * (0.3f + i * 0.22f);
                        Nut(g, Gfx.C("E9E4DC"), headR + 7f, y, 1.25f);
                        Nut(g, Gfx.C("E9E4DC"), headR + 12f, y, 1.25f);
                    }
                    float px = L + W * 0.6f, py = T + H * 0.3f;
                    using (var sp = new Pen(Gfx.C("8A8F98"), 1.3f) { StartCap = LineCap.Round }) g.DrawLine(sp, px + 2.4f, py + 1, px + 3.2f, py - 4.6f);
                    using (var hb = new SolidBrush(Gfx.C("8A8F98"))) g.FillEllipse(hb, px + 2f, py - 6.6f, 2.6f, 3f);
                    using (var pk = Gfx.RR(px, py, 7f, 6f, 1.2f)) Outline(g, pk, Color.White, 1.1f);
                    using (var tr = new Pen(Gfx.C("D63A3A"), 0.9f)) g.DrawLine(tr, px + 0.8f, py + 1.4f, px + 6.2f, py + 1.4f);
                    using (var st = new Pen(Gfx.C("C9C4BC"), 0.9f) { DashPattern = new[] { 1.4f, 1.2f } }) RingLine(g, st, b, hem - 2.2f);
                    break;
                }
                case "bacsi":
                {
                    // áo blouse: ve áo, túi có bút, thẻ tên
                    using (var lap = new Pen(Gfx.C("C9D3E0"), 1.3f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        g.DrawBezier(lap, headR + 3, T + 1, headR + 8, T + H * 0.25f, headR + 7, T + H * 0.6f, headR + 5, Bt + 2);
                    float px = L + W * 0.58f, py = T + H * 0.34f;
                    using (var p1 = new Pen(Gfx.C("3D6BE0"), 1.5f)) g.DrawLine(p1, px + 2f, py + 2, px + 2f, py - 3.6f);
                    using (var p2 = new Pen(Gfx.C("E5484D"), 1.5f)) g.DrawLine(p2, px + 4.4f, py + 2, px + 4.4f, py - 2.8f);
                    using (var pk = Gfx.RR(px, py, 7.4f, 6.4f, 1.2f)) Outline(g, pk, Gfx.C("F2F6FB"), 1.1f);
                    using (var tag = Gfx.RR(px + 0.6f, py + 9f, 6.4f, 4.4f, 0.8f)) Outline(g, tag, Gfx.C("8FC8FF"), 0.9f);
                    using (var ln = new Pen(Color.White, 0.8f)) g.DrawLine(ln, px + 2f, py + 11.4f, px + 5.4f, py + 11.4f);
                    // chữ thập nhỏ đỏ
                    using (var cr = new SolidBrush(Gfx.C("E5484D")))
                    {
                        float cx = L + W * 0.78f, cy = T + H * 0.6f;
                        g.FillRectangle(cr, cx - 0.8f, cy - 2.4f, 1.6f, 4.8f);
                        g.FillRectangle(cr, cx - 2.4f, cy - 0.8f, 4.8f, 1.6f);
                    }
                    break;
                }
                case "gautruc":
                {
                    // gấu trúc: dải vai đen, chân sau đen, đuôi tròn, lá trúc
                    var blk = Gfx.C("2E2B2B");
                    using (var sh = Span(b, float.NaN, L + W * 0.42f))
                    using (var bb = new SolidBrush(blk)) g.FillPath(bb, sh);
                    using (var bb = new SolidBrush(blk)) g.FillEllipse(bb, hd.X - 0.6f, hd.Y - 0.6f, hd.Width + 1.2f, hd.Height + 1.2f);
                    Leaf(g, Gfx.C("6CC070"), L + W * 0.6f, T + H * 0.45f, 3.6f, -35);
                    Leaf(g, Gfx.C("8ED48A"), L + W * 0.66f, T + H * 0.62f, 3.2f, 20);
                    using (var st = new Pen(Gfx.C("4E9A50"), 1.1f)) g.DrawLine(st, L + W * 0.56f, T + H * 0.86f, L + W * 0.7f, T + H * 0.24f);
                    Heart(g, Gfx.C("FF9EC0"), L + W * 0.8f, T + H * 0.42f, 2.2f);
                    break;
                }
                case "tienca":
                {
                    // tiên cá: vảy cá, dải ánh sáng
                    var lt = Gfx.Tint(main, 0.4f);
                    using (var sc = new Pen(lt, 1f))
                        for (int r = 0; r < 9; r++)
                            for (int c = 0; c < 12; c++)
                            {
                                float x = L - 2 + c * 4.2f + (r % 2) * 2.1f, y = T - 1 + r * 3.2f;
                                g.DrawArc(sc, x - 2.1f, y - 2.1f, 4.2f, 4.2f, 0, 180);
                            }
                    using (var shine = new Pen(Color.FromArgb(120, 255, 255, 255), 2.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        g.DrawBezier(shine, headR + 6, T + 3, L + W * 0.5f, T + 1.4f, L + W * 0.7f, T + 1.6f, R - 3, T + 4.6f);
                    using (var w = new Pen(Gfx.C("FFF4D6"), 1.6f)) RingLine(g, w, b, L + W * 0.44f);
                    for (float u = 0.1f; u < 0.95f; u += 0.16f)
                    {
                        float x0 = L + W * 0.44f, t0 = T - 3, h0 = H + 6;
                        var q = Bez(Gfx.P(x0 + 1.2f, t0), Gfx.P(x0 + 3.2f, t0 + h0 * 0.35f), Gfx.P(x0 + 2.6f, t0 + h0 * 0.7f), Gfx.P(x0 - 0.6f, t0 + h0), u);
                        Dot(g, Gfx.C("FFFDF7"), q.X, q.Y, 1.15f, 0.6f);
                    }
                    break;
                }
                case "aocauvong":
                {
                    // áo len cầu vồng: sọc vòng bảy màu, gấu bo theo màu chính
                    string[] cs = { "F25C5C", "F79A3E", "F7D046", "6CC070", "4FA3E0", "8C6DD8" };
                    float step = (hem - headR + 2) / cs.Length;
                    for (int i = 0; i < cs.Length; i++)
                    {
                        float a = headR - 4 + i * step;
                        using (var sp = Span(b, a, a + step + 0.2f))
                        using (var br = new SolidBrush(Gfx.C(cs[i]))) g.FillPath(br, sp);
                    }
                    using (var kn = new Pen(Color.FromArgb(70, 255, 255, 255), 0.8f))
                        for (float x = headR; x < hem; x += 2.2f) RingLine(g, kn, b, x);
                    RibBand(g, b, hem, 3.6f, main);
                    break;
                }
                case "vest":
                {
                    // vest: ve áo satin, khăn túi, hai khuy
                    using (var lap = new GraphicsPath())
                    {
                        lap.AddPolygon(new[] { Gfx.P(headR + 3, T - 1), Gfx.P(headR + 9, T - 1), Gfx.P(headR + 10.5f, T + H * 0.6f), Gfx.P(headR + 5, T + H * 0.7f) });
                        using (var sb = new SolidBrush(Gfx.Tint(main, 0.32f))) g.FillPath(sb, lap);
                        using (var ed = new Pen(Ink, 1f)) g.DrawPath(ed, lap);
                    }
                    float px = L + W * 0.6f, py = T + H * 0.3f;
                    Poly(g, Gfx.C("E5484D"), Gfx.P(px, py), Gfx.P(px + 2f, py - 3.6f), Gfx.P(px + 3.6f, py - 1.4f), Gfx.P(px + 5.4f, py - 3.4f), Gfx.P(px + 6.4f, py));
                    using (var pl = new Pen(Gfx.Tint(main, 0.3f), 1.1f)) g.DrawLine(pl, px - 0.6f, py, px + 7.2f, py);
                    Nut(g, Gfx.Tint(main, 0.4f), headR + 12.4f, T + H * 0.72f, 1.2f);
                    Nut(g, Gfx.Tint(main, 0.4f), headR + 13f, T + H * 0.9f, 1.2f);
                    break;
                }
                case "juve":
                {
                    // áo sọc trắng đen (kiểu Juventus): sọc to đều, số vàng, gấu đen
                    for (float x = headR - 6; x < R + 4; x += 9f)
                        using (var sp = Span(b, x, x + 4.5f))
                        using (var br = new SolidBrush(main)) g.FillPath(br, sp);
                    using (var gb = Span(b, R - 3.4f, R + 2))
                    using (var br = new SolidBrush(main)) g.FillPath(br, gb);
                    using (var gl = new Pen(Gold, 0.9f)) RingLine(g, gl, b, R - 3.4f);
                    string jn = ShirtNum("7");
                    float jx, nx, ns; KitLayout(headR, R, jn, R - 3.4f, out jx, out nx, out ns);
                    BigNumber(g, jn, nx, T + H * 0.5f, ns, Gold);
                    ClubBadge(g, id, jx, T + H * 0.4f, 4.2f);
                    for (int s = -1; s <= 1; s++) Star(g, Gold, jx + s * 2.6f, T + H * 0.4f - 6.8f, 1.2f, 0.5f, 0);
                    break;
                }
                case "mu":
                {
                    // áo đỏ (kiểu Manchester United): số trắng, viền gấu trắng đen, vệt sáng
                    using (var sh = new Pen(Gfx.Tint(main, 0.18f), 2.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        g.DrawBezier(sh, headR + 6, T + 2.6f, L + W * 0.5f, T + 1.2f, L + W * 0.7f, T + 1.4f, R - 3, T + 4f);
                    using (var w = Span(b, R - 3.6f, R + 2))
                    using (var br = new SolidBrush(Color.White)) g.FillPath(br, w);
                    using (var k = new Pen(Ink, 1f)) { RingLine(g, k, b, R - 3.6f); RingLine(g, k, b, R - 2.5f); }
                    string mn = ShirtNum("7");
                    float mx, nx, ns; KitLayout(headR, R, mn, R - 3.6f, out mx, out nx, out ns);
                    BigNumber(g, mn, nx, T + H * 0.5f, ns, Color.White);
                    ClubBadge(g, id, mx, T + H * 0.36f, 4.2f);
                    break;
                }
                case "anhdao":
                {
                    // hoa anh đào: hoa năm cánh, cánh hoa bay
                    var pink = Gfx.C("FF8FB1");
                    var pts = new[] { new PointF(0.5f, 0.3f), new PointF(0.68f, 0.62f), new PointF(0.86f, 0.3f), new PointF(0.44f, 0.8f), new PointF(0.92f, 0.82f), new PointF(0.64f, 0.08f) };
                    for (int i = 0; i < pts.Length; i++)
                    {
                        float x = L + W * pts[i].X, y = T + H * pts[i].Y;
                        Flower(g, i % 2 == 0 ? Color.White : pink, Gfx.C("FFD166"), x, y, i < 3 ? 1.9f : 1.5f);
                    }
                    using (var pb = new SolidBrush(Color.FromArgb(220, 255, 143, 177)))
                        foreach (var q in new[] { new PointF(0.58f, 0.48f), new PointF(0.78f, 0.46f), new PointF(0.56f, 0.95f), new PointF(0.76f, 0.95f) })
                            g.FillEllipse(pb, L + W * q.X - 1f, T + H * q.Y - 0.6f, 2f, 1.2f);
                    using (var br = new Pen(Gfx.C("8A5A35"), 0.9f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        g.DrawBezier(br, L + W * 0.42f, T + H * 0.15f, L + W * 0.5f, T + H * 0.22f, L + W * 0.6f, T + H * 0.4f, L + W * 0.66f, T + H * 0.6f);
                    break;
                }
            }
        }

        static void OutfitTop3(Graphics g, string id, RectangleF b, float headR, float tt, Color main)
        {
            float L = b.Left, R = b.Right, T = b.Top, W = b.Width, H = b.Height;
            switch (id)
            {
                case "hoangtu":
                {
                    Band(g, Gold, 3f);
                    // cầu vai vàng có tua
                    float sx = headR + 4.5f, sy = T + 0.6f;
                    using (var fr = new Pen(Gfx.Shade(Gold, 0.85f), 1.1f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        for (int i = -2; i <= 2; i++) g.DrawLine(fr, sx + i * 1.6f, sy + 2f, sx + i * 1.8f, sy + 5.6f);
                    using (var p = new GraphicsPath()) { p.AddEllipse(sx - 5.4f, sy - 3f, 10.8f, 5.6f); Outline(g, p, Gold, 1.3f); }
                    Nut(g, Gfx.C("C8283C"), sx, sy - 0.2f, 1.2f);
                    break;
                }
                case "ninja":
                {
                    // kiếm đeo chéo sau lưng
                    float x0 = headR + 2f, y0 = T - 7f, x1 = R - 2f, y1 = T + H * 0.32f;
                    using (var o = new Pen(Ink, 4.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawLine(o, x0, y0, x1, y1);
                    using (var s = new Pen(Gfx.C("3A3A46"), 2.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawLine(s, x0 + (x1 - x0) * 0.3f, y0 + (y1 - y0) * 0.3f, x1, y1);
                    using (var h = new Pen(Gfx.C("D7263D"), 2.4f) { StartCap = LineCap.Round }) g.DrawLine(h, x0, y0, x0 + (x1 - x0) * 0.26f, y0 + (y1 - y0) * 0.26f);
                    using (var wrap = new Pen(Color.White, 0.7f))
                        for (float u = 0.05f; u < 0.24f; u += 0.06f)
                        {
                            float x = x0 + (x1 - x0) * u, y = y0 + (y1 - y0) * u;
                            g.DrawLine(wrap, x - 0.6f, y - 1f, x + 0.6f, y + 1f);
                        }
                    float gx = x0 + (x1 - x0) * 0.28f, gy = y0 + (y1 - y0) * 0.28f;
                    Dot(g, Gold, gx, gy, 2f, 1f);
                    break;
                }
                case "cuopbien":
                    Band(g, Gfx.C("D63A3A"), 3.2f);
                    break;
                case "aobep":
                {
                    Band(g, Gfx.C("E5484D"), 3.4f);
                    float x = headR + 2.4f, y = T + H * 0.46f;
                    Poly(g, Gfx.C("E5484D"), Gfx.P(x - 3.6f, y - 3f), Gfx.P(x + 3.6f, y - 3f), Gfx.P(x, y + 4.4f));
                    break;
                }
                case "bacsi":
                {
                    Band(g, Color.White, 2.6f);
                    // ống nghe vòng qua cổ, đầu nghe bạc
                    using (var o = new Pen(Ink, 3.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    using (var t = new Pen(Gfx.C("4A4F5A"), 1.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    {
                        var a = NeckAt(16);
                        PointF e = Gfx.P(headR + 6f, T + H * 0.72f);
                        g.DrawArc(o, NeckArc, 0, 56); g.DrawArc(t, NeckArc, 0, 56);
                        g.DrawBezier(o, a, Gfx.P(a.X + 4, a.Y + 4), Gfx.P(e.X + 3, e.Y - 6), e);
                        g.DrawBezier(t, a, Gfx.P(a.X + 4, a.Y + 4), Gfx.P(e.X + 3, e.Y - 6), e);
                        Dot(g, Gfx.C("D9DEE6"), e.X, e.Y + 1.6f, 2.4f, 1.1f);
                        using (var hl = new SolidBrush(Color.White)) g.FillEllipse(hl, e.X - 1.2f, e.Y + 0.4f, 1.2f, 1.2f);
                    }
                    break;
                }
                case "gautruc":
                    // đuôi bông và tai gấu nhỏ trên lưng
                    Dot(g, Gfx.C("2E2B2B"), headR + 5f, T - 0.6f, 2.4f, 1.1f);
                    break;
                case "tienca":
                {
                    Band(g, Gfx.C("FFF4D6"), 2f);
                    // vây lưng nhỏ
                    float fx = L + W * 0.58f;
                    using (var p = new GraphicsPath())
                    {
                        p.AddBezier(fx - 4, T + 0.6f, fx - 2, T - 5f, fx + 4, T - 6.4f, fx + 6.5f, T - 4f);
                        p.AddBezier(fx + 6.5f, T - 4f, fx + 5f, T - 2f, fx + 5f, T, fx + 5f, T + 1.2f);
                        p.CloseFigure();
                        Outline(g, p, Gfx.Tint(main, 0.35f), 1.3f);
                        using (var v = new Pen(Gfx.Shade(main, 0.85f), 0.8f))
                        {
                            g.DrawLine(v, fx - 1, T, fx + 1, T - 4f);
                            g.DrawLine(v, fx + 2, T + 0.4f, fx + 4, T - 3.8f);
                        }
                    }
                    Dot(g, Gfx.C("FFB3C7"), headR + 3f, T + H * 0.5f, 2.2f, 1f);
                    break;
                }
                case "aocauvong":
                    Band(g, main, 4.2f);
                    break;
                case "vest":
                    Band(g, Color.White, 3f);
                    BowTie(g, Gfx.C("E5484D"), headR + 2.4f, T + H * 0.42f, 0.9f);
                    break;
                case "juve":
                    Band(g, Color.White, 3.2f);
                    using (var gl = new Pen(main, 0.9f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawArc(gl, NeckArc, -6, 70);
                    break;
                case "mu":
                    Band(g, Color.White, 3f);
                    using (var k = new Pen(Ink, 0.9f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawArc(k, NeckArc, -6, 70);
                    break;
                case "anhdao":
                    Band(g, Gfx.Shade(main, 0.86f), 2.6f);
                    Flower(g, Color.White, Gfx.C("FFD166"), headR + 3.4f, T + 1f, 2.6f);
                    break;
            }
        }
    }
}
