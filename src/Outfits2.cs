// Trang phục đợt 2 (big update): nhiều chi tiết trang trí hơn — cánh, bờm, ren, hoa văn, số áo.
// Dùng chung khung với Outfits.cs: DrawOutfit gọi OutfitSpan2 (vùng áo), OutfitDetail2 (họa tiết trong vùng áo),
// OutfitTop2 (đồ nằm trên lưng, dưới đầu). Toạ độ cục bộ của mèo, mặt quay sang trái.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace MeoGoPhim
{
    static partial class MiniCat
    {

        // Vùng áo: x1 = gấu (NaN = phủ cả mông và đùi sau, xem OutfitHind)
        static void OutfitSpan2(string id, RectangleF b, ref float x1)
        {
            switch (id)
            {
                case "congchua": case "thienthan": x1 = b.Right - 3f; break;
                case "vaydautay": x1 = b.Right - 4f; break;
                case "bingo": x1 = b.Right - 2f; break;
                case "jersey": x1 = b.Right - 4f; break;
                default: OutfitSpan3(id, b, ref x1); break;
            }
        }
        static bool OutfitHind2(string id) { return id == "ong" || id == "hiepsi" || id == "dokylan" || OutfitHind3(id); }
        static bool OutfitLace(string id) { return id == "vay" || id == "congchua" || id == "vaydautay" || id == "anhdao"; }
        static Color OutfitBase(string id, Color main)
        {
            if (id == "aosoc" || id == "thuythu" || id == "cuopbien" || id == "juve") return Gfx.C("FAF8F2");
            return main;
        }

        // ---------- Họa tiết trong vùng áo ----------
        static void OutfitDetail2(Graphics g, string id, RectangleF b, RectangleF hd, float hem, float headR, float tt, Color main)
        {
            float L = b.Left, R = b.Right, T = b.Top, W = b.Width, H = b.Height, Bt = b.Bottom;
            switch (id)
            {
                case "aogam":
                {
                    // áo gấm Tết: hoa văn tròn vàng, khuy tàu, viền vàng ở gấu
                    using (var ring = new Pen(Gold, 0.9f))
                    using (var dot = new SolidBrush(Gold))
                        for (int r = 0; r < 5; r++)
                            for (int c = 0; c < 9; c++)
                            {
                                float x = L + 1 + c * 6f + (r % 2) * 3f, y = T + 2.5f + r * 5.4f;
                                if ((r + c) % 2 == 0) { g.DrawEllipse(ring, x - 2.2f, y - 2.2f, 4.4f, 4.4f); g.FillEllipse(dot, x - 0.8f, y - 0.8f, 1.6f, 1.6f); }
                                else Poly(g, Gfx.Shade(Gold, 0.95f), Gfx.P(x, y - 1.4f), Gfx.P(x + 1.4f, y), Gfx.P(x, y + 1.4f), Gfx.P(x - 1.4f, y));
                            }
                    using (var band = Span(b, hem - 2.6f, hem + 4))
                    using (var gb = new SolidBrush(Gold)) g.FillPath(gb, band);
                    using (var ed = new Pen(Ink, 1.1f)) RingLine(g, ed, b, hem - 2.6f);
                    for (int i = 0; i < 2; i++)
                    {
                        float fx = headR + 4f, fy = T + H * (0.42f + i * 0.24f);
                        using (var lp = new Pen(Gold, 1.3f)) { g.DrawEllipse(lp, fx - 1.2f, fy - 1f, 3.4f, 2f); g.DrawEllipse(lp, fx + 2.2f, fy - 1f, 3.4f, 2f); }
                        Dot(g, Gold, fx + 2.2f, fy, 1.1f, 0.8f);
                    }
                    break;
                }
                case "congchua":
                {
                    // váy công chúa: các lớp voan, đai ngọc trai, lấp lánh
                    using (var tulle = new Pen(Color.FromArgb(170, 255, 255, 255), 1.3f))
                        for (int i = 0; i < 3; i++) RingLine(g, tulle, b, L + W * (0.62f + i * 0.11f));
                    float px = L + W * 0.5f;
                    for (float u = 0.08f; u < 0.95f; u += 0.1f)
                    {
                        float t0 = T - 3, h0 = H + 6;
                        var q = Bez(Gfx.P(px + 1.2f, t0), Gfx.P(px + 3.2f, t0 + h0 * 0.35f), Gfx.P(px + 2.6f, t0 + h0 * 0.7f), Gfx.P(px - 0.6f, t0 + h0), u);
                        Dot(g, Gfx.C("FFFDF7"), q.X, q.Y, 1.25f, 0.7f);
                    }
                    foreach (var q in new[] { new PointF(0.55f, 0.3f), new PointF(0.7f, 0.68f), new PointF(0.85f, 0.35f), new PointF(0.32f, 0.7f) })
                        Star(g, Color.White, L + W * q.X, T + H * q.Y, 1.9f, 0.6f, 0, 4);
                    break;
                }
                case "noel":
                {
                    // áo len Giáng sinh: dải trắng có cây thông, bông tuyết, gấu bo xanh
                    float a = L + W * 0.56f, z = a + 7f;
                    using (var band = Span(b, a, z))
                    using (var wb = new SolidBrush(Gfx.C("FFF7EC"))) g.FillPath(wb, band);
                    using (var ed = new Pen(Gfx.C("2E8B57"), 1.2f)) { RingLine(g, ed, b, a); RingLine(g, ed, b, z); }
                    for (int i = 0; i < 5; i++)
                    {
                        float y = T + 2.2f + i * H / 4.6f, x = a + 3.8f + (y - T) / H * 1.4f;
                        Poly(g, Gfx.C("2E8B57"), Gfx.P(x, y - 2.4f), Gfx.P(x + 2f, y + 1.6f), Gfx.P(x - 2f, y + 1.6f));
                    }
                    foreach (var q in new[] { new PointF(0.42f, 0.3f), new PointF(z - L + 4f, 0.3f), new PointF(z - L + 7f, 0.7f), new PointF(0.44f, 0.75f) })
                        Snowflake(g, q.X < 1 ? L + W * q.X : L + q.X, T + H * q.Y, 1.9f);
                    RibBand(g, b, hem, 3.8f, Gfx.C("2E8B57"));
                    break;
                }
                case "thuythu":
                {
                    // đồ thuỷ thủ: thân trắng, sọc xanh ở gấu
                    using (var sp = new Pen(main, 2.2f)) RingLine(g, sp, b, hem - 2.6f);
                    using (var sp = new Pen(main, 1f)) RingLine(g, sp, b, hem - 5.2f);
                    break;
                }
                case "tapde":
                {
                    // tạp dề trắng viền bèo, túi trái tim
                    float ax = L + W * 0.4f, ay = T + H * 0.34f, aw = W * 0.4f, ah = H * 0.8f;
                    using (var ap = Gfx.RR(ax, ay, aw, ah, 3f)) Outline(g, ap, Gfx.C("FFFDF7"), 1.3f);
                    for (float x = ax + 1.6f; x < ax + aw - 1; x += 3.2f) Dot(g, Gfx.C("FFFDF7"), x, ay + ah - 0.6f, 1.6f, 0.9f);
                    for (float y = ay + 2; y < ay + ah - 1; y += 3.2f) Dot(g, Gfx.C("FFFDF7"), ax + aw, y, 1.6f, 0.9f);
                    Heart(g, Gfx.C("F06A80"), ax + aw * 0.5f, ay + ah * 0.42f, 2.8f);
                    using (var st = new Pen(Gfx.C("F06A80"), 0.8f) { DashPattern = new[] { 1.4f, 1.2f } }) g.DrawLine(st, ax + 2.5f, ay + 2.2f, ax + aw - 2.5f, ay + 2.2f);
                    break;
                }
                case "ong":
                {
                    // đồ ong: sọc đen to vòng quanh thân
                    using (var sp = new Pen(Gfx.C("2A2626"), 3.4f))
                        for (float x = L + W * 0.3f; x < R + 4; x += 7f) RingLine(g, sp, b, x);
                    break;
                }
                case "thienthan":
                {
                    // thiên thần: viền vàng ở gấu, sao nhỏ
                    float tx = R - 3f;
                    using (var trim = Span(b, tx - 2.2f, tx + 6))
                    using (var gb = new SolidBrush(Gold)) g.FillPath(gb, trim);
                    using (var ed = new Pen(Gfx.Shade(Gold, 0.8f), 0.9f)) RingLine(g, ed, b, tx - 2.2f);
                    foreach (var q in new[] { new PointF(0.5f, 0.62f), new PointF(0.72f, 0.8f), new PointF(0.86f, 0.55f) })
                        Star(g, Gold, L + W * q.X, T + H * q.Y, 1.6f, 0.65f, 0);
                    break;
                }
                case "hawaii":
                {
                    // áo hoa Hawaii: dâm bụt to, lá xanh
                    Leaf(g, Gfx.C("3E9B5A"), L + W * 0.68f, T + H * 0.86f, 5f, -25);
                    Leaf(g, Gfx.C("3E9B5A"), L + W * 0.66f, T + H * 0.2f, 4.5f, 30);
                    Leaf(g, Gfx.C("3E9B5A"), L + W * 0.78f, T + H * 0.85f, 4f, -60);
                    Hibiscus(g, Gfx.C("F2557A"), L + W * 0.6f, T + H * 0.4f, 3.6f, tt);
                    Hibiscus(g, Gfx.C("FFB547"), L + W * 0.8f, T + H * 0.66f, 3f, tt + 1);
                    Hibiscus(g, Gfx.C("FFFFFF"), L + W * 0.5f, T + H * 0.8f, 2.4f, tt + 2);
                    break;
                }
                case "hiepsi":
                {
                    // giáp hiệp sĩ: các tấm giáp, đinh tán, áo khoác ngoài đỏ có chữ thập vàng
                    using (var seam = new Pen(Gfx.Shade(main, 0.7f), 1.2f))
                    using (var rv = new SolidBrush(Gfx.Shade(main, 0.6f)))
                        for (float x = L + W * 0.26f; x < R + 2; x += 6.5f)
                        {
                            RingLine(g, seam, b, x);
                            for (int i = 1; i < 4; i++) g.FillEllipse(rv, x + 1.6f + i * 0.3f, T + i * H / 4f, 1.2f, 1.2f);
                        }
                    using (var hl = new Pen(Color.FromArgb(150, 255, 255, 255), 1.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        g.DrawBezier(hl, headR + 6, T + 2.6f, headR + 10, T + 1.4f, R - 8, T + 1.4f, R - 3, T + 3f);
                    float tx = L + W * 0.38f, tw = W * 0.28f;
                    using (var tb = Gfx.RR(tx, T + H * 0.22f, tw, H * 0.95f, 2f)) Outline(g, tb, Gfx.C("C0392B"), 1.3f);
                    using (var gb = new SolidBrush(Gold))
                    {
                        float cx = tx + tw / 2, cy = T + H * 0.55f;
                        Poly(g, Gold, Gfx.P(cx - 3.4f, cy + 2.4f), Gfx.P(cx - 3.8f, cy - 2.6f), Gfx.P(cx - 1.6f, cy - 0.4f), Gfx.P(cx, cy - 3.6f),
                             Gfx.P(cx + 1.6f, cy - 0.4f), Gfx.P(cx + 3.8f, cy - 2.6f), Gfx.P(cx + 3.4f, cy + 2.4f));
                        g.FillEllipse(Brushes.White, cx - 0.7f, cy + 0.2f, 1.4f, 1.4f);
                    }
                    break;
                }
                case "bingo":
                {
                    // bí ngô: múi bí cong, mặt bí cười
                    using (var rib = new Pen(Gfx.Shade(main, 0.72f), 1.4f))
                        for (float x = L + W * 0.32f; x < R - 2; x += 6f) RingLine(g, rib, b, x);
                    var face = Gfx.C("5A2E0E");
                    float fx = L + W * 0.56f, fy = T + H * 0.52f;
                    using (var fb = new SolidBrush(face))
                    {
                        g.FillPolygon(fb, new[] { Gfx.P(fx - 4.4f, fy - 1f), Gfx.P(fx - 2.4f, fy - 4f), Gfx.P(fx - 0.6f, fy - 1f) });
                        g.FillPolygon(fb, new[] { Gfx.P(fx + 1f, fy - 1f), Gfx.P(fx + 3f, fy - 4f), Gfx.P(fx + 4.8f, fy - 1f) });
                        g.FillPolygon(fb, new[] { Gfx.P(fx - 5f, fy + 1.5f), Gfx.P(fx - 3f, fy + 3.2f), Gfx.P(fx - 1.6f, fy + 2f), Gfx.P(fx, fy + 3.6f),
                                                  Gfx.P(fx + 1.6f, fy + 2f), Gfx.P(fx + 3.2f, fy + 3.2f), Gfx.P(fx + 5.4f, fy + 1.5f), Gfx.P(fx + 3.4f, fy + 5.4f), Gfx.P(fx - 3.2f, fy + 5.4f) });
                    }
                    break;
                }
                case "dokylan":
                {
                    // kỳ lân: sao lấp lánh nhiều màu, đường đùi
                    Color[] cs = { Gfx.C("FF9EC0"), Gfx.C("FFD166"), Gfx.C("8FE3B0"), Gfx.C("8FC8FF") };
                    var pts = new[] { new PointF(0.4f, 0.6f), new PointF(0.58f, 0.38f), new PointF(0.7f, 0.72f), new PointF(0.86f, 0.5f), new PointF(0.48f, 0.85f) };
                    for (int i = 0; i < pts.Length; i++) Star(g, cs[i % cs.Length], L + W * pts[i].X, T + H * pts[i].Y, 2f, 0.85f, 0);
                    break;
                }
                case "vaydautay":
                {
                    // váy dâu tây: hạt vàng
                    using (var sb = new SolidBrush(Gfx.C("FFE07A")))
                        for (int r = 0; r < 6; r++)
                            for (int c = 0; c < 10; c++)
                            {
                                float x = L + c * 5f + (r % 2) * 2.5f, y = T + 2 + r * 4.6f;
                                g.FillEllipse(sb, x - 0.6f, y - 0.95f, 1.2f, 1.9f);
                            }
                    break;
                }
                case "jersey":
                {
                    // áo bóng đá: số 10, hai sọc trắng ở gấu
                    using (var w = new Pen(Color.White, 1.5f)) { RingLine(g, w, b, R - 3.6f); RingLine(g, w, b, R - 6f); }
                    string jn = ShirtNum("10");
                    float lx, nx, ns; KitLayout(headR, R, jn, R - 6.8f, out lx, out nx, out ns);
                    if (DrawShirtLogo(g, id, lx, T + H * 0.38f, 5.2f)) BigNumber(g, jn, nx, T + H * 0.5f, ns);
                    else BigNumber(g, jn, (headR + 6 + R - 6.8f) / 2, T + H * 0.5f, Math.Min(10f, (R - 6.8f - headR - 7) / (jn.Length >= 2 ? 1.12f : 0.66f)));
                    break;
                }
                default: OutfitDetail3(g, id, b, hd, hem, headR, tt, main); break;
            }
        }

        // ---------- Đồ nằm trên lưng, dưới đầu ----------
        static void OutfitTop2(Graphics g, string id, RectangleF b, float headR, float tt, Color main)
        {
            float L = b.Left, R = b.Right, T = b.Top, W = b.Width, H = b.Height;
            switch (id)
            {
                case "aogam":
                    Band(g, Gold, 4.2f);
                    using (var c = new Pen(main, 2.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawArc(c, NeckArc, -6, 70);
                    break;
                case "congchua":
                {
                    // tay áo bồng ở vai
                    float sx = headR + 3.6f, sy = T + H * 0.34f;
                    using (var p = new GraphicsPath()) { p.AddEllipse(sx - 4.4f, sy - 3.8f, 8.8f, 7.6f); Outline(g, p, Gfx.Tint(main, 0.35f), 1.5f); }
                    using (var gl = new Pen(Gfx.Shade(main, 0.85f), 0.9f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        for (int i = -1; i <= 1; i++) g.DrawLine(gl, sx + i * 2f, sy - 2.6f, sx + i * 1.4f, sy + 2.6f);
                    Band(g, Gfx.C("FFFDF7"), 2.2f);
                    float bx = L + W * 0.52f, by = T - 0.4f;
                    var bc = Gfx.Tint(main, 0.55f);
                    Poly(g, bc, Gfx.P(bx, by), Gfx.P(bx + 1.4f, by + 7f), Gfx.P(bx + 3.6f, by + 6.2f));
                    Poly(g, bc, Gfx.P(bx, by), Gfx.P(bx - 5.4f, by - 3.6f), Gfx.P(bx - 5f, by + 3f));
                    Poly(g, bc, Gfx.P(bx, by), Gfx.P(bx + 5.4f, by - 3.4f), Gfx.P(bx + 5.2f, by + 3.2f));
                    Dot(g, Gfx.C("FFFDF7"), bx, by, 1.6f, 1f);
                    break;
                }
                case "noel":
                    Band(g, Color.White, 4.4f);   // cổ lông trắng
                    using (var d = new SolidBrush(Gfx.C("E9E4DC"))) foreach (int a in new[] { 6, 26, 46 }) { var q = NeckAt(a); g.FillEllipse(d, q.X - 1f, q.Y - 1f, 2f, 2f); }
                    break;
                case "thuythu":
                {
                    // cổ thuỷ thủ vuông phủ lưng, hai sọc trắng, nơ đỏ phía trước
                    using (var p = new GraphicsPath())
                    {
                        p.AddPolygon(new[] { Gfx.P(headR - 2.5f, T + 1.2f), Gfx.P(headR + 17f, T - 1.8f), Gfx.P(headR + 18.5f, T + H * 0.44f), Gfx.P(headR + 1.5f, T + H * 0.56f) });
                        using (var f = new SolidBrush(main)) g.FillPath(f, p);
                        var st = g.Save();
                        g.SetClip(p, CombineMode.Intersect);
                        using (var w = new Pen(Color.White, 5.2f) { LineJoin = LineJoin.Round }) g.DrawPath(w, p);
                        using (var n = new Pen(main, 2.6f) { LineJoin = LineJoin.Round }) g.DrawPath(n, p);
                        g.Restore(st);
                        using (var ol = new Pen(Ink, 1.7f) { LineJoin = LineJoin.Round }) g.DrawPath(ol, p);
                    }
                    float bx = headR + 1.8f, by = T + H * 0.5f;
                    var red = Gfx.C("E5484D");
                    Poly(g, red, Gfx.P(bx, by), Gfx.P(bx - 1.5f, by + 6f), Gfx.P(bx + 1.6f, by + 5f));
                    Poly(g, red, Gfx.P(bx, by), Gfx.P(bx - 4.6f, by - 3f), Gfx.P(bx - 4.4f, by + 2.6f));
                    Poly(g, red, Gfx.P(bx, by), Gfx.P(bx + 4.6f, by - 2.6f), Gfx.P(bx + 4.4f, by + 3f));
                    Dot(g, Gfx.Shade(red, 0.82f), bx, by, 1.5f, 1f);
                    break;
                }
                case "tapde":
                {
                    // quai tạp dề qua vai + nơ buộc sau lưng
                    float ax = L + W * 0.4f, ay = T + H * 0.34f;
                    using (var o = new Pen(Ink, 4.2f) { StartCap = LineCap.Flat, EndCap = LineCap.Round }) g.DrawLine(o, ax + 2f, ay + 1f, headR - 1f, T);
                    using (var s = new Pen(Gfx.C("FFFDF7"), 2.2f) { StartCap = LineCap.Flat, EndCap = LineCap.Round }) g.DrawLine(s, ax + 2f, ay + 1f, headR - 1f, T);
                    float x = L + W * 0.66f, y = T - 0.2f;
                    var w = Gfx.C("FFFDF7");
                    Poly(g, w, Gfx.P(x, y), Gfx.P(x + 1f, y + 6f), Gfx.P(x + 3f, y + 5.4f));
                    Poly(g, w, Gfx.P(x, y), Gfx.P(x - 4.6f, y - 3f), Gfx.P(x - 4.2f, y + 2.6f));
                    Poly(g, w, Gfx.P(x, y), Gfx.P(x + 4.6f, y - 2.8f), Gfx.P(x + 4.4f, y + 2.8f));
                    Dot(g, Gfx.C("F06A80"), x, y, 1.4f, 0.9f);
                    Band(g, Gfx.C("FFFDF7"), 2.2f);
                    break;
                }
                case "ong":
                {
                    // hai cánh trong suốt trên lưng + ngòi đen ở mông
                    float rx = L + W * 0.52f;
                    Wing(g, Gfx.P(rx + 3f, T + 1.5f), Gfx.P(rx + 15f, T - 9f + (float)Math.Sin(tt * 9) * 0.6f), 0.8f);
                    Wing(g, Gfx.P(rx, T + 1f), Gfx.P(rx + 9f, T - 12.5f + (float)Math.Sin(tt * 9 + 1) * 0.6f), 1f);
                    Poly(g, Gfx.C("2A2626"), Gfx.P(R - 0.5f, T + H * 0.42f), Gfx.P(R + 4.6f, T + H * 0.55f), Gfx.P(R - 0.5f, T + H * 0.66f));
                    Band(g, Gfx.C("2A2626"), 3f);
                    break;
                }
                case "thienthan":
                    Band(g, Gold, 2.2f);
                    FeatherWing(g, Gfx.P(headR + 7f, T + 1.5f), tt);
                    break;
                case "hawaii":
                    Band(g, Gfx.Tint(main, 0.35f), 2.4f);
                    break;
                case "hiepsi":
                {
                    // giáp vai tròn có đinh tán
                    float sx = headR + 4.5f, sy = T + 2f;
                    using (var p = new GraphicsPath()) { p.AddEllipse(sx - 7f, sy - 5f, 14f, 10f); Outline(g, p, Gfx.Tint(main, 0.15f), 1.6f); }
                    using (var p = new Pen(Gfx.Shade(main, 0.7f), 1f)) g.DrawArc(p, sx - 5.4f, sy - 3.6f, 10.8f, 7.2f, 200, 140);
                    using (var rv = new SolidBrush(Gfx.Shade(main, 0.55f))) { g.FillEllipse(rv, sx - 4.5f, sy + 0.5f, 1.4f, 1.4f); g.FillEllipse(rv, sx + 3.2f, sy + 0.5f, 1.4f, 1.4f); }
                    using (var hl = new Pen(Color.FromArgb(170, 255, 255, 255), 1.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawArc(hl, sx - 4.6f, sy - 3.8f, 9.2f, 6f, 210, 70);
                    break;
                }
                case "bingo":
                {
                    // cuống bí, lá và tua cuốn trên lưng
                    float cx = L + W * 0.62f, top = T - 0.4f;
                    using (var vine = new Pen(Gfx.C("3E9B5A"), 1.1f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        g.DrawBezier(vine, cx + 1, top - 1, cx + 7, top - 6, cx + 9, top + 1, cx + 6, top - 2.5f);
                    Leaf(g, Gfx.C("5DBB63"), cx - 4.5f, top - 2.4f, 4.4f, -20);
                    using (var p = new GraphicsPath())
                    {
                        p.AddPolygon(new[] { Gfx.P(cx - 1.4f, top + 1.5f), Gfx.P(cx - 1f, top - 4f), Gfx.P(cx + 2.2f, top - 5.4f), Gfx.P(cx + 1.6f, top + 1.5f) });
                        Outline(g, p, Gfx.C("8A5A35"), 1.3f);
                    }
                    break;
                }
                case "dokylan":
                    Mane(g, b, headR);
                    break;
                case "vaydautay":
                    // cổ lá dâu xanh
                    for (int a = -6; a <= 66; a += 12)
                    {
                        var q = NeckAt(a);
                        float cx = NeckArc.X + NeckArc.Width / 2, cy = NeckArc.Y + NeckArc.Height / 2;
                        float dx = q.X - cx, dy = q.Y - cy, dl = (float)Math.Sqrt(dx * dx + dy * dy); dx /= dl; dy /= dl;
                        Poly(g, Gfx.C("5DBB63"), Gfx.P(q.X - dy * 2.2f, q.Y + dx * 2.2f), Gfx.P(q.X + dx * 5.4f, q.Y + dy * 5.4f), Gfx.P(q.X + dy * 2.2f, q.Y - dx * 2.2f));
                    }
                    break;
                case "jersey":
                    Band(g, Color.White, 2.6f);
                    break;
                default: OutfitTop3(g, id, b, headR, tt, main); break;
            }
        }

        // ---------- Hình trang trí dùng chung ----------
        static void Snowflake(Graphics g, float x, float y, float r)
        {
            using (var p = new Pen(Color.White, 0.9f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                for (int i = 0; i < 3; i++)
                {
                    double a = i * Math.PI / 3;
                    float dx = (float)Math.Cos(a) * r, dy = (float)Math.Sin(a) * r;
                    g.DrawLine(p, x - dx, y - dy, x + dx, y + dy);
                }
        }

        // Lá bầu dục có gân, xoay deg độ
        static void Leaf(Graphics g, Color c, float x, float y, float len, float deg)
        {
            var st = g.Save();
            g.TranslateTransform(x, y); g.RotateTransform(deg);
            using (var p = new GraphicsPath())
            {
                p.AddBezier(-len, 0, -len * 0.4f, -len * 0.55f, len * 0.4f, -len * 0.55f, len, 0);
                p.AddBezier(len, 0, len * 0.4f, len * 0.55f, -len * 0.4f, len * 0.55f, -len, 0);
                Outline(g, p, c, 1.1f);
            }
            using (var v = new Pen(Gfx.Shade(c, 0.7f), 0.8f)) g.DrawLine(v, -len * 0.7f, 0, len * 0.75f, 0);
            g.Restore(st);
        }

        // Hoa dâm bụt: năm cánh tròn, nhuỵ vàng
        static void Hibiscus(Graphics g, Color c, float x, float y, float r, float rot)
        {
            using (var p = new GraphicsPath())
            {
                for (int i = 0; i < 5; i++)
                {
                    double a = rot * 0.05 + i * Math.PI * 2 / 5;
                    float px = x + (float)Math.Cos(a) * r * 0.75f, py = y + (float)Math.Sin(a) * r * 0.75f;
                    p.AddEllipse(px - r * 0.62f, py - r * 0.62f, r * 1.24f, r * 1.24f);
                }
                using (var rg = new Region(p))
                using (var br = new SolidBrush(c)) g.FillRegion(br, rg);
            }
            using (var hl = new SolidBrush(Gfx.Shade(c, 0.78f))) g.FillEllipse(hl, x - r * 0.4f, y - r * 0.4f, r * 0.8f, r * 0.8f);
            Dot(g, Gfx.C("FFD43B"), x + r * 0.35f, y - r * 0.35f, r * 0.22f + 0.4f, 0.6f);
        }

        // Cánh ong trong suốt hình giọt nước, từ gốc tới chóp
        static void Wing(Graphics g, PointF root, PointF tip, float alpha)
        {
            using (var p = new GraphicsPath())
            {
                p.AddBezier(root, Gfx.P(root.X - 4, root.Y - 7), Gfx.P(tip.X - 6, tip.Y - 1), tip);
                p.AddBezier(tip, Gfx.P(tip.X + 4, tip.Y + 5), Gfx.P(root.X + 7, root.Y - 2), root);
                using (var f = new SolidBrush(Color.FromArgb((int)(190 * alpha), 0xDF, 0xF1, 0xFF))) g.FillPath(f, p);
                using (var o = new Pen(Ink, 1.4f) { LineJoin = LineJoin.Round }) g.DrawPath(o, p);
            }
            using (var v = new Pen(Color.FromArgb(150, 0x8F, 0xB8, 0xD8), 0.8f))
                g.DrawBezier(v, root, Gfx.P(root.X + 1, root.Y - 4), Gfx.P(tip.X - 3, tip.Y + 2), Gfx.P(tip.X - 1, tip.Y + 0.6f));
            using (var hl = new Pen(Color.FromArgb(230, 255, 255, 255), 1.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                g.DrawBezier(hl, Gfx.P(root.X - 1, root.Y - 4), Gfx.P(root.X - 1.5f, root.Y - 7), Gfx.P(tip.X - 6, tip.Y), Gfx.P(tip.X - 3.5f, tip.Y - 0.8f));
        }

        // Cánh thiên thần: mép trên cong, mép dưới gồm các lông vũ tròn, hai hàng lông bên trong
        static void FeatherWing(Graphics g, PointF root, float tt)
        {
            float flap = (float)Math.Sin(tt * 2.4f) * 1.2f;
            PointF tip = Gfx.P(root.X + 20, root.Y - 15 + flap);
            var white = Gfx.C("FFFFFF"); var shade = Gfx.C("D9E2F0");
            using (var p = new GraphicsPath())
            {
                p.AddBezier(root, Gfx.P(root.X + 1, root.Y - 9), Gfx.P(root.X + 10, root.Y - 16 + flap), tip);
                // mép dưới: 5 lông vũ tròn từ chóp về gốc
                PointF prev = tip;
                for (int i = 1; i <= 5; i++)
                {
                    float u = i / 5f;
                    var q = Gfx.P(tip.X + (root.X + 3 - tip.X) * u, tip.Y + (root.Y + 1 - tip.Y) * u + (float)Math.Sin(u * Math.PI) * 4f);
                    float mx = (prev.X + q.X) / 2, my = (prev.Y + q.Y) / 2;
                    p.AddBezier(prev, Gfx.P(prev.X + 1.6f, prev.Y + 3.4f), Gfx.P(mx + 1.6f, my + 4.2f), q);
                    prev = q;
                }
                p.AddLine(prev, root);
                p.CloseFigure();
                using (var f = new SolidBrush(white)) g.FillPath(f, p);
                var st = g.Save();
                g.SetClip(p, CombineMode.Intersect);
                using (var sh = new Pen(shade, 3f) { LineJoin = LineJoin.Round }) g.DrawPath(sh, p);
                using (var row = new Pen(shade, 1.1f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    for (int k = 1; k <= 2; k++)
                    {
                        float o = k * 3.6f;
                        g.DrawBezier(row, Gfx.P(root.X + 2, root.Y - 2 - o * 0.3f), Gfx.P(root.X + 6, root.Y - 6 - o), Gfx.P(tip.X - 8, tip.Y + 3 + o * 0.2f), Gfx.P(tip.X - 3 + k, tip.Y + 1.2f + o * 0.5f));
                    }
                g.Restore(st);
                using (var o = new Pen(Ink, 1.6f) { LineJoin = LineJoin.Round }) g.DrawPath(o, p);
            }
        }

        // Bờm cầu vồng dọc sống lưng (kỳ lân): các lọn tròn nhiều màu, vẽ từ sau ra trước
        static void Mane(Graphics g, RectangleF b, float headR)
        {
            Color[] cs = { Gfx.C("FF9EC0"), Gfx.C("FFD166"), Gfx.C("8FE3B0"), Gfx.C("8FC8FF"), Gfx.C("C3A6FF") };
            float cx = b.Left + b.Width / 2, cy = b.Top + b.Height / 2, rx = b.Width / 2 + 0.7f, ry = b.Height / 2 + 0.7f;
            var xs = new System.Collections.Generic.List<float>();
            for (float x = headR + 1.5f; x < b.Right - 3f; x += 3.4f) xs.Add(x);
            for (int i = xs.Count - 1; i >= 0; i--)
            {
                float x = xs[i], u = (x - cx) / rx; if (Math.Abs(u) > 0.95f) continue;
                float yt = cy - ry * (float)Math.Sqrt(1 - u * u);
                float r = 3.3f - i * 0.12f;
                Dot(g, cs[i % cs.Length], x + u * 1.5f, yt - 1.2f, r, 1.2f);
            }
        }

        // Số trên áo: chữ đậm trắng viền đen
        static void BigNumber(Graphics g, string s, float x, float y, float size) { BigNumber(g, s, x, y, size, Color.White); }
        static void BigNumber(Graphics g, string s, float x, float y, float size, Color fill)
        {
            if (size <= 0) return;
            try
            {
                using (var fam = new FontFamily("Segoe UI"))
                using (var path = new GraphicsPath())
                using (var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                {
                    path.AddString(s, fam, (int)FontStyle.Bold, size, new PointF(x, y), fmt);
                    using (var m = g.Transform)
                        if (m.Elements[0] * m.Elements[3] - m.Elements[1] * m.Elements[2] < 0)
                            using (var flip = new Matrix(-1, 0, 0, 1, 2 * x, 0)) path.Transform(flip);
                    using (var ol = new Pen(Ink, 1.6f) { LineJoin = LineJoin.Round }) g.DrawPath(ol, path);
                    using (var fb = new SolidBrush(fill)) g.FillPath(fb, path);
                }
            }
            catch (ArgumentException) { }
        }
    }
}
