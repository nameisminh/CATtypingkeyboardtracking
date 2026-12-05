// Trang phục của mèo (ô phụ kiện thứ tư, CatAcc.Body): áo thun, áo sọc, hoodie, áo len, áo phao, váy, áo mưa, đồ ngủ, quần yếm, siêu mèo.
// Vẽ trong toạ độ cục bộ của mèo (mặt quay sang trái, đáy thân ở y = 2), ngay sau lông thân và trước đầu,
// nên đầu, chân trước và đồ đeo cổ luôn nằm trên áo. Mọi kích thước tính theo khung thân nên hợp mọi dáng mèo.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace MeoGoPhim
{
    static partial class MiniCat
    {
        // Món che cả đùi sau (thân dưới) chứ không chỉ phần ngực, lưng
        static bool OutfitHind(string id) { return OutfitHind2(id) || id == "yem" || id == "dongu" || id == "khunglong" || id == "vutru" || id == "aodai"; }

        // Vòng vải quanh thân (gấu áo, sọc, đường may) tại x: nhìn nghiêng gần như thẳng đứng, hơi cong về phía đuôi
        static void Ring(GraphicsPath p, RectangleF b, float x, bool down)
        {
            float t = b.Top - 3, bt = b.Bottom + 3, h = bt - t;
            PointF a = Gfx.P(x + 1.2f, t), c1 = Gfx.P(x + 3.2f, t + h * 0.35f), c2 = Gfx.P(x + 2.6f, t + h * 0.7f), d = Gfx.P(x - 0.6f, bt);
            if (down) p.AddBezier(a, c1, c2, d); else p.AddBezier(d, c2, c1, a);
        }
        static void RingLine(Graphics g, Pen pen, RectangleF b, float x)
        {
            using (var p = new GraphicsPath()) { Ring(p, b, x, true); g.DrawPath(pen, p); }
        }
        // Vùng từ x0 tới gấu áo x1 (x0 < x1). x0 = NaN: từ đầu mèo; x1 = NaN: tới hết đuôi
        static GraphicsPath Span(RectangleF b, float x0, float x1)
        {
            float t = b.Top - 3, bt = b.Bottom + 3;
            var p = new GraphicsPath();
            if (float.IsNaN(x0)) { p.AddLine(b.Left - 30, bt, b.Left - 30, t); }
            else Ring(p, b, x0, false);
            if (float.IsNaN(x1)) { p.AddLine(b.Right + 30, t, b.Right + 30, bt); }
            else Ring(p, b, x1, true);
            p.CloseFigure();
            return p;
        }

        // Vẽ trang phục; trả về vùng áo che (để không vẽ đường đùi đè lên áo)
        static Region DrawOutfit(Graphics g, string id, RectangleF b, RectangleF hd, float headK, float tt, bool fluffy)
        {
            float L = b.Left, R = b.Right, T = b.Top, W = b.Width, H = b.Height;
            float hem = L + W * 0.76f;                      // gấu áo: chừa mông và đuôi
            float headR = -16 + 20 * headK;                  // mép sau của đầu
            Color main = tone.IsEmpty ? CatAcc.DefaultColor(id) : tone;
            Color dark = Gfx.Shade(main, 0.8f), light = Gfx.Tint(main, 0.4f);
            float infl = fluffy ? 1.6f : 0.7f;
            var gRect = new RectangleF(L - infl, T - infl, W + 2 * infl, H + 2 * infl);
            var hRect = new RectangleF(hd.X - 0.6f, hd.Y - 0.6f, hd.Width + 1.2f, hd.Height + 1.2f);
            bool hind = OutfitHind(id);
            float x0 = float.NaN, x1 = hem;
            if (id == "vay") x1 = R - 5f;
            if (id == "yukata" || id == "phapsu") x1 = R - 3f;   // áo dài tới mông
            OutfitSpan2(id, b, ref x1);
            if (hind) x1 = float.NaN;
            if (id == "yem") x0 = L + W * 0.44f;

            var wear = new Region(); wear.MakeEmpty();
            using (var gp = new GraphicsPath())
            using (var span = Span(b, x0, x1))
            {
                gp.AddEllipse(gRect);
                var st = g.Save();
                g.SetClip(span, CombineMode.Intersect);
                // thân áo: viền đen rồi tô màu (thân + đùi sau liền một khối như lông mèo)
                using (var ol = new Pen(Ink, 2.4f) { LineJoin = LineJoin.Round })
                using (var fill = new SolidBrush(OutfitBase(id, main)))
                {
                    g.DrawPath(ol, gp);
                    if (hind) g.DrawEllipse(ol, hRect);
                    g.FillPath(fill, gp);
                    if (hind) g.FillEllipse(fill, hRect);
                }
                wear.Union(gp);
                if (hind) wear.Union(hRect);
                wear.Intersect(span);
                g.SetClip(wear, CombineMode.Intersect);
                OutfitDetail(g, id, b, hd, hem, x0, headR, tt, main, dark, light);
                OutfitDetail2(g, id, b, hd, hem, headR, tt, main);
                g.Restore(st);

                // gấu áo / mép quần
                using (var seam = new Pen(Ink, 1.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    var st2 = g.Save();
                    g.SetClip(gp, CombineMode.Intersect);
                    if (!float.IsNaN(x1) && !OutfitLace(id)) RingLine(g, seam, b, x1);
                    if (!float.IsNaN(x0)) RingLine(g, seam, b, x0);
                    g.Restore(st2);
                }
                if (OutfitLace(id)) Lace(g, b, x1, gRect);
            }
            OutfitTop(g, id, b, headR, tt, main, dark, light);
            OutfitTop2(g, id, b, headR, tt, main);
            return wear;
        }

        // Hoa văn, túi, đường may… nằm trong vùng áo (đã cắt theo vùng áo)
        static void OutfitDetail(Graphics g, string id, RectangleF b, RectangleF hd, float hem, float x0, float headR, float tt,
            Color main, Color dark, Color light)
        {
            float L = b.Left, R = b.Right, T = b.Top, W = b.Width, H = b.Height, Bt = b.Bottom;
            switch (id)
            {
                case "aothun":
                {
                    // tim in trên hông + đường may đôi ở gấu
                    Heart(g, Color.FromArgb(245, 255, 255, 255), L + W * 0.55f, T + H * 0.52f, 3.4f);
                    using (var st = new Pen(Gfx.A(Gfx.Shade(main, 0.7f), 200), 0.9f) { DashPattern = new[] { 1.6f, 1.4f } }) RingLine(g, st, b, hem - 2.2f);
                    break;
                }
                case "aosoc":
                {
                    // sọc thuỷ thủ chạy vòng quanh thân
                    using (var sp = new Pen(main, 2.3f))
                        for (float x = hem - 4.2f; x > L - 4; x -= 4.8f) RingLine(g, sp, b, x);
                    break;
                }
                case "hoodie":
                {
                    RibBand(g, b, hem, 3.6f, dark);
                    // túi kangaroo trên hông, miệng túi xéo
                    float px = L + W * 0.42f, py = T + H * 0.48f, pw = W * 0.24f, ph = H * 0.4f;
                    using (var path = Gfx.RR(px, py, pw, ph, 2.2f)) Outline(g, path, Gfx.Shade(main, 0.93f), 1.2f);
                    using (var open = new Pen(Ink, 1.1f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        g.DrawBezier(open, px + 3.2f, py + 0.6f, px + 2.2f, py + ph * 0.35f, px + 1.4f, py + ph * 0.55f, px + 0.4f, py + ph * 0.7f);
                    break;
                }
                case "aolen":
                {
                    // dải hoa văn len (nền kem, hình thoi + chấm) giữa thân, gấu bo len
                    float a = L + W * 0.5f, z = a + 6.5f;
                    using (var band = Span(b, a, z))
                    using (var cream = new SolidBrush(Gfx.C("FFF4DE")))
                    {
                        g.FillPath(cream, band);
                        using (var ed = new Pen(Gfx.Shade(main, 0.75f), 1f)) { RingLine(g, ed, b, a); RingLine(g, ed, b, z); }
                    }
                    for (int i = 0; i < 6; i++)
                    {
                        float y = T + 1.5f + i * H / 5.2f, x = a + 3.4f + (y - T) / H * 1.6f;
                        if (i % 2 == 0) Poly(g, main, Gfx.P(x, y - 2f), Gfx.P(x + 1.8f, y), Gfx.P(x, y + 2f), Gfx.P(x - 1.8f, y));
                        else using (var d = new SolidBrush(Gfx.C("6FA86A"))) g.FillEllipse(d, x - 1f, y - 1f, 2f, 2f);
                    }
                    // chấm tuyết nhỏ rải trên thân áo
                    using (var w = new SolidBrush(Gfx.A(Gfx.C("FFF4DE"), 230)))
                        foreach (var q in new[] { Gfx.P(z + 3.5f, T + H * 0.3f), Gfx.P(z + 6.5f, T + H * 0.62f), Gfx.P(a - 4f, T + H * 0.7f), Gfx.P(z + 4f, T + H * 0.86f) })
                            g.FillEllipse(w, q.X - 0.9f, q.Y - 0.9f, 1.8f, 1.8f);
                    RibBand(g, b, hem, 3.8f, dark);
                    break;
                }
                case "aophao":
                {
                    // áo phao: các múi bông phồng, đường may chần, vệt sáng trên mỗi múi
                    using (var seam = new Pen(Gfx.Shade(main, 0.68f), 1.4f))
                    using (var hl = new Pen(Color.FromArgb(150, 255, 255, 255), 1.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        for (float x = hem; x > L - 6; x -= 6f)
                        {
                            if (x < hem) RingLine(g, seam, b, x);
                            float m = x - 3.2f;
                            g.DrawBezier(hl, m + 0.4f, T + 2.6f, m + 1.4f, T + 5f, m + 1.5f, T + 7f, m + 1.1f, T + 9f);
                        }
                    break;
                }
                case "vay":
                {
                    // chấm bi trắng, đai lưng hồng có nơ
                    using (var w = new SolidBrush(Color.FromArgb(235, 255, 255, 255)))
                        for (int r = 0; r < 6; r++)
                            for (int c = 0; c < 10; c++)
                            {
                                float x = L - 2 + c * 5.2f + (r % 2) * 2.6f, y = T + 2 + r * 4.6f;
                                g.FillEllipse(w, x - 1.25f, y - 1.25f, 2.5f, 2.5f);
                            }
                    float sx = L + W * 0.4f;
                    using (var o = new Pen(Ink, 4.8f)) RingLine(g, o, b, sx);
                    using (var s = new Pen(Gfx.C("FF8FB1"), 2.8f)) RingLine(g, s, b, sx);
                    break;
                }
                case "aomua":
                {
                    // áo mưa bóng loáng: vệt sáng trên lưng, hai khuy gỗ, gấu hơi loe
                    using (var hl = new Pen(Color.FromArgb(170, 255, 255, 255), 1.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    {
                        g.DrawBezier(hl, headR + 5f, T + 3f, headR + 9f, T + 1.6f, hem - 9f, T + 1.6f, hem - 4f, T + 3.4f);
                        g.FillEllipse(Brushes.White, hem - 3f, T + 4.2f, 1.6f, 1.6f);
                    }
                    for (int i = 0; i < 2; i++)
                    {
                        float tx = headR + 3.2f + i * 1.4f, ty = T + H * (0.45f + i * 0.26f);
                        using (var cord = new Pen(Gfx.Shade(main, 0.55f), 1f)) g.DrawLine(cord, tx - 2.8f, ty, tx + 2.8f, ty);
                        using (var path = Gfx.RR(tx - 0.9f, ty - 2.2f, 1.8f, 4.4f, 0.9f)) Outline(g, path, Gfx.C("8A5A35"), 0.9f);
                    }
                    break;
                }
                case "dongu":
                {
                    // đồ ngủ: sao vàng và trăng khuyết nhỏ, viền ống quần trắng
                    int k = 0;
                    for (int r = 0; r < 5; r++)
                        for (int c = 0; c < 11; c++, k++)
                        {
                            float x = L - 1 + c * 5.6f + (r % 2) * 2.8f, y = T + 2.5f + r * 5.4f;
                            if (k % 3 == 0) Star(g, Gfx.C("FFE07A"), x, y, 2f, 0.9f, 0);
                            else if (k % 3 == 1)
                                using (var w = new SolidBrush(Color.FromArgb(230, 255, 255, 255))) g.FillEllipse(w, x - 0.9f, y - 0.9f, 1.8f, 1.8f);
                        }
                    using (var seam = new Pen(Gfx.Shade(main, 0.78f), 1.3f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        g.DrawArc(seam, 15, -18, 16, 18, 200, 90);
                    break;
                }
                case "yem":
                {
                    // quần yếm: túi sau có chỉ vàng, chỉ may dọc mép, đường đùi
                    var gold = Gfx.C("F2C94C");
                    using (var st = new Pen(gold, 0.9f) { DashPattern = new[] { 1.5f, 1.3f } })
                    {
                        RingLine(g, st, b, x0 + 1.8f);
                        float px = x0 + 5f, py = T + H * 0.42f;
                        using (var path = Gfx.RR(px, py, 7.5f, 6.5f, 1.6f))
                        {
                            Outline(g, path, Gfx.Shade(main, 0.9f), 1.1f);
                            using (var st2 = new Pen(gold, 0.8f) { DashPattern = new[] { 1.3f, 1.2f } }) g.DrawPath(st2, path);
                        }
                    }
                    using (var seam = new Pen(Gfx.Shade(main, 0.6f), 1.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        g.DrawArc(seam, 15, -18, 16, 18, 190, 110);
                    break;
                }
                case "bomber":
                {
                    // áo bomber: gấu bo len đậm, vệt bóng trên lưng, huy hiệu tròn trên hông
                    RibBand(g, b, hem, 3.8f, Gfx.Shade(main, 0.6f));
                    using (var hl = new Pen(Color.FromArgb(90, 255, 255, 255), 1.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        g.DrawBezier(hl, headR + 5f, T + 3.2f, headR + 9f, T + 1.8f, hem - 10f, T + 1.8f, hem - 6f, T + 3.4f);
                    float bx = L + W * 0.5f, by = T + H * 0.56f;
                    Dot(g, Gfx.C("FFB547"), bx, by, 3.6f, 1.2f);
                    Star(g, Color.White, bx, by + 0.2f, 2.3f, 1f, 0);
                    break;
                }
                case "yukata":
                {
                    // yukata chàm: hoa trắng năm cánh, đai obi hồng có dây vàng
                    int k = 0;
                    for (int r = 0; r < 5; r++)
                        for (int c = 0; c < 10; c++, k++)
                        {
                            float x = L - 1 + c * 6f + (r % 2) * 3f, y = T + 2.5f + r * 5.6f;
                            if (k % 2 == 0) Flower(g, Color.White, Gfx.C("FFD43B"), x, y, 1.5f);
                            else using (var w = new SolidBrush(Color.FromArgb(200, 255, 255, 255))) g.FillEllipse(w, x - 0.6f, y - 0.6f, 1.2f, 1.2f);
                        }
                    float ox = L + W * 0.45f;
                    using (var obi = Span(b, ox, ox + 5.5f))
                    using (var pk = new SolidBrush(Gfx.C("F2A0B6"))) g.FillPath(pk, obi);
                    using (var ed = new Pen(Ink, 1.4f)) { RingLine(g, ed, b, ox); RingLine(g, ed, b, ox + 5.5f); }
                    using (var cord = new Pen(Gfx.C("FFD43B"), 1.2f)) RingLine(g, cord, b, ox + 2.75f);
                    break;
                }
                case "khunglong":
                {
                    // đồ khủng long: bụng sáng màu, đốm đậm, đường đùi
                    using (var belly = new SolidBrush(Gfx.Tint(main, 0.5f))) g.FillEllipse(belly, L - 2, T + H * 0.64f, W + 4, H * 0.8f);
                    using (var sp = new SolidBrush(Gfx.Shade(main, 0.78f)))
                        foreach (var q in new[] { new PointF(0.42f, 0.3f), new PointF(0.58f, 0.46f), new PointF(0.72f, 0.26f), new PointF(0.86f, 0.42f), new PointF(0.5f, 0.12f) })
                        {
                            float r = q.Y > 0.4f ? 1.6f : 2.2f;
                            g.FillEllipse(sp, L + W * q.X - r, T + H * q.Y - r, 2 * r, 2 * r);
                        }
                    using (var seam = new Pen(Gfx.Shade(main, 0.82f), 1.3f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        g.DrawArc(seam, 15, -18, 16, 18, 200, 90);
                    break;
                }
                case "phapsu":
                {
                    // áo choàng pháp sư: sao vàng, trăng khuyết, viền vàng ở gấu
                    var gold = Gfx.C("F2C94C");
                    foreach (var q in new[] { new PointF(0.4f, 0.3f), new PointF(0.62f, 0.62f), new PointF(0.8f, 0.28f), new PointF(0.5f, 0.82f), new PointF(0.9f, 0.7f) })
                        Star(g, gold, L + W * q.X, T + H * q.Y, 2f, 0.85f, 0.3f);
                    float mx = L + W * 0.62f, my = T + H * 0.3f;
                    using (var moon = new GraphicsPath())
                    {
                        moon.AddEllipse(mx - 2.8f, my - 2.8f, 5.6f, 5.6f);
                        using (var cut = new GraphicsPath())
                        {
                            cut.AddEllipse(mx - 1.4f, my - 3.6f, 5.6f, 5.6f);
                            using (var rg = new Region(moon)) { rg.Exclude(cut); using (var gb = new SolidBrush(gold)) g.FillRegion(gb, rg); }
                        }
                    }
                    float tx = R - 3f;
                    using (var trim = Span(b, tx - 2.8f, tx + 6))
                    using (var gb = new SolidBrush(gold)) g.FillPath(gb, trim);
                    using (var ed = new Pen(Ink, 1.2f)) RingLine(g, ed, b, tx - 2.8f);
                    break;
                }
                case "vutru":
                {
                    // đồ phi hành gia: đường nối xám, huy hiệu xanh, đường đùi
                    using (var seam = new Pen(Gfx.C("B8BFCA"), 1.3f)) { RingLine(g, seam, b, L + W * 0.36f); RingLine(g, seam, b, L + W * 0.78f); }
                    using (var band = Span(b, L + W * 0.8f, L + W * 0.8f + 2.6f))
                    using (var ob = new SolidBrush(Gfx.C("F5893D"))) g.FillPath(ob, band);
                    float px = L + W * 0.5f, py = T + H * 0.64f;
                    Dot(g, Gfx.C("3D6BE0"), px, py, 3.5f, 1.2f);
                    Star(g, Color.White, px, py + 0.2f, 2.2f, 0.9f, 0);
                    using (var s2 = new Pen(Gfx.C("B8BFCA"), 1.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        g.DrawArc(s2, 15, -18, 16, 18, 190, 110);
                    break;
                }
                case "aodai":
                {
                    // áo dài: thân đỏ có hoa mai vàng; chân sau mặc quần trắng (tà áo phủ lên ở OutfitTop)
                    using (var w = new SolidBrush(Gfx.C("FBF7F0"))) g.FillEllipse(w, hd);
                    using (var ol = new Pen(Ink, 1.6f)) g.DrawArc(ol, hd, 150, 200);
                    using (var crease = new Pen(Gfx.C("D9D2C5"), 1.1f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        g.DrawArc(crease, hd.X + 2, hd.Y + 1.5f, hd.Width - 4, hd.Height * 1.2f, 200, 100);   // nếp ống quần
                    var gold = Gfx.C("F2C94C");
                    Flower(g, gold, Gfx.C("E5484D"), L + W * 0.36f, T + H * 0.58f, 1.9f);
                    Flower(g, gold, Gfx.C("E5484D"), L + W * 0.47f, T + H * 0.3f, 1.4f);
                    using (var gd = new SolidBrush(gold))
                        foreach (var q in new[] { new PointF(0.3f, 0.32f), new PointF(0.44f, 0.78f), new PointF(0.52f, 0.52f) })
                            g.FillEllipse(gd, L + W * q.X - 0.7f, T + H * q.Y - 0.7f, 1.4f, 1.4f);
                    break;
                }
                case "sieunhan":
                {
                    // đai lưng vàng + huy hiệu hình khiên có ngôi sao đỏ
                    using (var o = new Pen(Ink, 4.6f)) RingLine(g, o, b, hem - 2f);
                    using (var y = new Pen(Gfx.C("FFD43B"), 2.6f)) RingLine(g, y, b, hem - 2f);
                    float ex = L + W * 0.52f, ey = T + H * 0.68f;
                    Poly(g, Gfx.C("FFD43B"), Gfx.P(ex - 4.2f, ey - 3.4f), Gfx.P(ex + 4.2f, ey - 3.4f), Gfx.P(ex + 5.2f, ey - 1.2f), Gfx.P(ex, ey + 4.6f), Gfx.P(ex - 5.2f, ey - 1.2f));
                    Star(g, Gfx.C("E5484D"), ex, ey - 0.6f, 2.5f, 1.05f, 0);
                    break;
                }
            }
        }

        // Gấu bo len: dải đậm hơn rộng w ngay trước gấu, có gân ngang
        static void RibBand(Graphics g, RectangleF b, float hem, float w, Color col)
        {
            using (var band = Span(b, hem - w, hem + 4))
            using (var br = new SolidBrush(col)) g.FillPath(br, band);
            using (var rib = new Pen(Gfx.Shade(col, 0.78f), 0.9f))
                for (float y = b.Top + 1.2f; y < b.Bottom; y += 2.2f)
                {
                    float u = (y - b.Top + 3) / (b.Height + 6), dx = Bez(Gfx.P(1.2f, 0), Gfx.P(3.2f, 0), Gfx.P(2.6f, 0), Gfx.P(-0.6f, 0), u).X;
                    g.DrawLine(rib, hem - w + 0.6f + dx, y, hem + dx - 0.4f, y);
                }
            using (var ed = new Pen(Gfx.Shade(col, 0.7f), 1f)) RingLine(g, ed, b, hem - w);
        }

        // Ren trắng gợn sóng ở gấu váy
        static void Lace(Graphics g, RectangleF b, float x, RectangleF gRect)
        {
            var st = g.Save();
            using (var clip = new GraphicsPath())
            {
                clip.AddEllipse(gRect.X - 1.2f, gRect.Y - 1.2f, gRect.Width + 2.4f, gRect.Height + 2.4f);
                g.SetClip(clip, CombineMode.Intersect);
                float t = b.Top - 3, bt = b.Bottom + 3, h = bt - t;
                PointF a = Gfx.P(x + 1.2f, t), c1 = Gfx.P(x + 3.2f, t + h * 0.35f), c2 = Gfx.P(x + 2.6f, t + h * 0.7f), d = Gfx.P(x - 0.6f, bt);
                for (float u = 0.05f; u < 1f; u += 0.085f)
                {
                    var q = Bez(a, c1, c2, d, u);
                    Dot(g, Gfx.C("FFFFFF"), q.X + 1.2f, q.Y, 2f, 1.1f);
                }
            }
            g.Restore(st);
            using (var seam = new Pen(Ink, 1.6f)) { var st2 = g.Save(); using (var c = new GraphicsPath()) { c.AddEllipse(gRect); g.SetClip(c, CombineMode.Intersect); RingLine(g, seam, b, x - 0.4f); } g.Restore(st2); }
        }

        // Phần nằm trên thân áo nhưng dưới đầu: cổ áo, quai yếm, áo choàng, nơ váy
        static void OutfitTop(Graphics g, string id, RectangleF b, float headR, float tt, Color main, Color dark, Color light)
        {
            float L = b.Left, R = b.Right, T = b.Top, W = b.Width, H = b.Height;
            // mũ trùm dồn sau gáy (hoodie, áo mưa)
            if (id == "hoodie" || id == "aomua")
            {
                // mũ dồn thành một cục mềm trên lưng, ló ra sau đầu; lòng mũ tối hướng lên trên
                float hx = headR + 4.6f, hy = T + 1.6f, rx = 7.4f, ry = 5.6f;
                var hoodCol = id == "aomua" ? main : Gfx.Shade(main, 0.92f);
                using (var hood = new GraphicsPath())
                {
                    hood.AddEllipse(hx - rx, hy - ry, 2 * rx, 2 * ry);
                    Outline(g, hood, hoodCol, 2f);
                }
                using (var inner = new GraphicsPath())
                {
                    inner.AddEllipse(hx - rx + 1.6f, hy - ry + 1.3f, rx * 1.35f, ry * 0.95f);
                    Outline(g, inner, Gfx.Shade(main, 0.6f), 1.2f);
                }
                using (var rim = new Pen(Gfx.Tint(hoodCol, 0.25f), 1.3f)) g.DrawArc(rim, hx - rx + 1.6f, hy - ry + 1.3f, rx * 1.35f, ry * 0.95f, 20, 120);
            }

            switch (id)
            {
                case "aothun": Band(g, dark, 2.2f); break;
                case "aosoc": Band(g, main, 2.2f); break;
                case "aolen":
                    Band(g, main, 7.5f);   // cổ lọ cuộn dày
                    using (var rib = new Pen(Gfx.A(Gfx.Shade(main, 0.72f), 200), 0.9f) { DashPattern = new[] { 1f, 1.6f } })
                        g.DrawArc(rib, NeckArc, -8, 74);
                    break;
                case "aophao": Band(g, dark, 5.5f); break;
                case "bomber": Band(g, Gfx.Shade(main, 0.6f), 4.2f); break;
                case "phapsu": Band(g, Gfx.C("F2C94C"), 3.2f); break;
                case "aodai":
                    AodaiFlap(g, b, tt, main);
                    // cổ đứng đỏ viền vàng
                    Band(g, Gfx.C("F2C94C"), 4.2f);
                    using (var c = new Pen(main, 2.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawArc(c, NeckArc, -6, 70);
                    break;
                case "yukata":
                {
                    Band(g, Color.White, 3f);   // cổ áo trắng
                    // nơ obi to sau lưng
                    float x = L + W * 0.45f + 3.2f, y = T - 0.4f;
                    var pk = Gfx.C("F2A0B6");
                    using (var l1 = new GraphicsPath()) { l1.AddEllipse(x - 7.4f, y - 3.4f, 7.2f, 5.6f); Outline(g, l1, pk, 1.4f); }
                    using (var l2 = new GraphicsPath()) { l2.AddEllipse(x + 0.2f, y - 3.6f, 7.2f, 5.6f); Outline(g, l2, pk, 1.4f); }
                    using (var kn = Gfx.RR(x - 1.9f, y - 2.4f, 3.8f, 4.6f, 1.2f)) Outline(g, kn, Gfx.Shade(pk, 0.85f), 1.2f);
                    break;
                }
                case "khunglong":
                {
                    // gai vàng dọc sống lưng
                    float cx = L + W / 2, rx = W / 2 + 0.7f, ry = H / 2 + 0.7f, cy = T + H / 2;
                    int n = 0;
                    for (float x = headR + 4.5f; x < R - 3f; x += 6f, n++)
                    {
                        float u = (x - cx) / rx; if (Math.Abs(u) > 0.95f) continue;
                        float yt = cy - ry * (float)Math.Sqrt(1 - u * u);
                        float nx = u * 1.2f, hgt = n % 2 == 0 ? 6f : 4.6f;   // nghiêng theo đường cong lưng, gai to nhỏ xen kẽ
                        Poly(g, Gfx.C("FFC94A"), Gfx.P(x - 3f, yt + 1.6f), Gfx.P(x + nx * hgt * 0.6f + 0.3f, yt - hgt), Gfx.P(x + 3f, yt + 1.6f));
                    }
                    break;
                }
                case "vutru":
                {
                    // ba lô dưỡng khí trên lưng, ống thở vòng ra trước
                    float cx = L + W * 0.6f;
                    using (var hose = new Pen(Ink, 3.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    using (var hose2 = new Pen(Gfx.C("C9CED6"), 1.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    {
                        g.DrawBezier(hose, cx - 6f, T + 1.5f, cx - 10f, T + 5f, headR + 6f, T + 7f, headR + 1f, T + 5f);
                        g.DrawBezier(hose2, cx - 6f, T + 1.5f, cx - 10f, T + 5f, headR + 6f, T + 7f, headR + 1f, T + 5f);
                    }
                    using (var pack = Gfx.RR(cx - 7.5f, T - 4.2f, 15, 7.6f, 2.4f)) Outline(g, pack, Gfx.C("D5DAE2"), 1.8f);
                    using (var r = new SolidBrush(Gfx.C("F0476A"))) g.FillEllipse(r, cx + 2.4f, T - 2.4f, 2f, 2f);
                    using (var gr = new SolidBrush(Gfx.C("47B881"))) g.FillEllipse(gr, cx + 5f, T - 2.4f, 2f, 2f);
                    using (var ln = new Pen(Gfx.C("9AA3B0"), 1f)) g.DrawLine(ln, cx - 5.5f, T - 1.4f, cx + 0.5f, T - 1.4f);
                    break;
                }
                case "dongu": Band(g, Color.White, 2.4f); break;
                case "vay":
                {
                    // nơ hồng trên đai lưng
                    float x = L + W * 0.4f + 1.4f, y = T - 0.6f;
                    var pink = Gfx.C("FF8FB1");
                    Poly(g, pink, Gfx.P(x, y), Gfx.P(x - 5f, y - 3.6f), Gfx.P(x - 4.6f, y + 3f));
                    Poly(g, pink, Gfx.P(x, y), Gfx.P(x + 5f, y - 3.2f), Gfx.P(x + 4.8f, y + 3.2f));
                    Dot(g, Gfx.C("F06A96"), x, y, 1.8f, 1.1f);
                    break;
                }
                case "yem":
                {
                    // quai đeo vắt qua vai, khuy vàng
                    float x0 = L + W * 0.44f;
                    PointF a = Gfx.P(x0 + 2.6f, T + H * 0.36f), z = Gfx.P(headR - 2f, T - 0.5f);
                    using (var o = new Pen(Ink, 6f) { StartCap = LineCap.Flat, EndCap = LineCap.Round }) g.DrawLine(o, a, z);
                    using (var s = new Pen(main, 3.6f) { StartCap = LineCap.Flat, EndCap = LineCap.Round }) g.DrawLine(s, a, z);
                    Dot(g, Gfx.C("F2C94C"), a.X - 0.3f, a.Y - 0.6f, 1.9f, 1f);
                    break;
                }
                case "sieunhan":
                {
                    // áo choàng: cổ dựng sau gáy, vắt qua lưng rồi xoè rộng buông qua mông; gấu lượn sóng, lộ lót đậm
                    float fl = (float)Math.Sin(tt * 3) * 1.1f, fl2 = (float)Math.Sin(tt * 3 + 1.1f) * 0.9f;
                    var red = Gfx.C("E5484D"); var lining = Gfx.C("A9262E");
                    PointF A = Gfx.P(headR - 2f, T + 1.5f), B = Gfx.P(headR + 2f, T + H * 0.44f);
                    PointF C = Gfx.P(R + 5 + fl, T + H * 0.04f + fl2), D = Gfx.P(R + 3 + fl, T + H * 0.3f + fl2 * 0.8f), E = Gfx.P(R + 7.5f + fl, T + H * 0.52f + fl2 * 0.6f),
                           F = Gfx.P(R + 3 + fl * 0.6f, T + H * 0.72f + fl2 * 0.4f), G = Gfx.P(R + 5.5f + fl * 0.4f, T + H * 0.95f);   // ngắn vừa đủ để đuôi mèo vẫn ló ra bên cạnh
                    using (var p = new GraphicsPath())
                    {
                        p.AddBezier(A, Gfx.P(headR + 9, T - 4.2f), Gfx.P(R - 4, T - 5f + fl2 * 0.4f), C);
                        p.AddBezier(C, Gfx.P(C.X + 1, C.Y + 3), Gfx.P(D.X + 1, D.Y - 3), D);
                        p.AddBezier(D, Gfx.P(D.X + 2.5f, D.Y + 1), Gfx.P(E.X, E.Y - 3), E);
                        p.AddBezier(E, Gfx.P(E.X - 1, E.Y + 3), Gfx.P(F.X + 2, F.Y - 2), F);
                        p.AddBezier(F, Gfx.P(F.X + 2.5f, F.Y + 1), Gfx.P(G.X, G.Y - 3), G);
                        // gấu dưới: hai gợn sóng rồi chạy về vai
                        p.AddBezier(G, Gfx.P(R + 2, T + H * 0.9f), Gfx.P(R - 1, T + H * 0.55f), Gfx.P(R - 5, T + H * 0.62f));
                        p.AddBezier(Gfx.P(R - 5, T + H * 0.62f), Gfx.P(R - 9, T + H * 0.68f), Gfx.P(R - 11, T + H * 0.44f), Gfx.P(R - 15, T + H * 0.5f));
                        p.AddBezier(Gfx.P(R - 15, T + H * 0.5f), Gfx.P(R - 19, T + H * 0.56f), Gfx.P(headR + 9, T + H * 0.38f), B);
                        p.CloseFigure();
                        using (var f = new SolidBrush(red)) g.FillPath(f, p);
                        var st = g.Save();
                        g.SetClip(p, CombineMode.Intersect);
                        using (var ln = new Pen(lining, 3.6f) { LineJoin = LineJoin.Round }) g.DrawLines(ln, new[] { C, D, E, F, G });   // mép lót ở đuôi áo
                        using (var fold = new Pen(Gfx.Shade(red, 0.74f), 1.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        {
                            g.DrawBezier(fold, headR + 6, T + 1.5f, headR + 14, T + 1f, R - 6, T + H * 0.2f, D.X - 1.5f, D.Y);
                            g.DrawBezier(fold, headR + 9, T + 3f, headR + 16, T + H * 0.35f, R - 2, T + H * 0.5f, F.X - 1.5f, F.Y);
                        }
                        using (var shine = new Pen(Color.FromArgb(120, 255, 255, 255), 1.3f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                            g.DrawBezier(shine, headR + 6, T - 1.6f, headR + 12, T - 3.4f, R - 10, T - 3.8f, R - 2, T - 2.6f);
                        g.Restore(st);
                        using (var ol = new Pen(Ink, 1.8f) { LineJoin = LineJoin.Round }) g.DrawPath(ol, p);
                    }
                    // cổ áo choàng dựng sau gáy
                    Poly(g, red, Gfx.P(headR - 3.5f, T + 2.5f), Gfx.P(headR + 0.5f, T - 6.5f), Gfx.P(headR + 4.5f, T + 1.5f));
                    using (var ln = new Pen(lining, 1f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawLine(ln, headR + 0.6f, T - 4.5f, headR + 1f, T + 0.5f);
                    break;
                }
            }
        }

        // Hoa nhỏ năm cánh
        static void Flower(Graphics g, Color petal, Color heart, float x, float y, float r)
        {
            using (var pb = new SolidBrush(petal))
                for (int i = 0; i < 5; i++)
                {
                    double a = -Math.PI / 2 + i * Math.PI * 2 / 5;
                    float px = x + (float)Math.Cos(a) * r, py = y + (float)Math.Sin(a) * r;
                    g.FillEllipse(pb, px - r * 0.62f, py - r * 0.62f, r * 1.24f, r * 1.24f);
                }
            using (var hb = new SolidBrush(heart)) g.FillEllipse(hb, x - r * 0.45f, y - r * 0.45f, r * 0.9f, r * 0.9f);
        }

        // Tà sau của áo dài: xẻ từ eo, phủ lưng và mông rồi buông xuống bàn phím, viền vàng, hoa mai
        static void AodaiFlap(Graphics g, RectangleF b, float tt, Color main)
        {
            float L = b.Left, R = b.Right, T = b.Top, W = b.Width, H = b.Height, Bt = b.Bottom, sw = (float)Math.Sin(tt * 2.2f) * 0.8f;
            float xw = L + W * 0.5f;                                   // eo, chỗ xẻ tà
            PointF A = Gfx.P(xw, T - 0.6f), P1 = Gfx.P(R + 6 + sw * 0.5f, T + H * 0.5f), P2 = Gfx.P(R + 11 + sw, Bt + 1f), P3 = Gfx.P(R + 2.5f, Bt + 1f);
            var gold = Gfx.C("F2C94C");
            using (var p = new GraphicsPath())
            {
                p.AddBezier(A, Gfx.P(xw + 9, T - 2.2f), Gfx.P(R + 2, T + H * 0.08f), P1);
                p.AddBezier(P1, Gfx.P(R + 8 + sw, T + H * 0.72f), Gfx.P(R + 9 + sw, Bt - 1), P2);
                p.AddLine(P2, P3);
                p.AddBezier(P3, Gfx.P(R - 2, Bt - H * 0.5f), Gfx.P(xw + 5, T + H * 0.36f), A);   // mép xẻ tà: lộ ống quần trắng bên dưới
                p.CloseFigure();
                using (var f = new SolidBrush(main)) g.FillPath(f, p);
                var st = g.Save();
                g.SetClip(p, CombineMode.Intersect);
                using (var trim = new Pen(gold, 3.4f) { LineJoin = LineJoin.Round }) g.DrawPath(trim, p);   // viền vàng bên trong mép
                using (var fold = new Pen(Gfx.Shade(main, 0.78f), 1.1f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    g.DrawBezier(fold, xw + 8, T + H * 0.2f, R - 4, T + H * 0.3f, R + 2 + sw, T + H * 0.65f, R + 5 + sw, Bt);
                Flower(g, gold, Gfx.C("E5484D"), xw + W * 0.3f, T + H * 0.3f, 2f);
                Flower(g, gold, Gfx.C("E5484D"), R + 3.5f, T + H * 0.78f, 1.5f);
                using (var gd = new SolidBrush(gold)) { g.FillEllipse(gd, xw + W * 0.2f, T + H * 0.2f, 1.4f, 1.4f); g.FillEllipse(gd, R - 3, T + H * 0.55f, 1.3f, 1.3f); }
                g.Restore(st);
                using (var ol = new Pen(Ink, 1.8f) { LineJoin = LineJoin.Round }) g.DrawPath(ol, p);
            }
        }

        // Ảnh ô chọn trang phục: cả con mèo (đuôi, thân, đầu), khung chữ nhật nằm ngang
        public static Bitmap Outfit(CatColors lk, int h, CatAcc acc)
        {
            var v = new RectangleF(-42, -47, 94, 54);
            int w = (int)(h * v.Width / v.Height);
            var bmp = new Bitmap(w, h);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                float s = h / v.Height;
                g.ScaleTransform(s, s);
                g.TranslateTransform(-v.X, -v.Y);
                DrawTail(g, lk, 0, 0, -1, 0, 0, 0, 0);
                DrawBody(g, lk, 0, 0, -1, FaceNormal, false, 0, 0, false, 0, 0, 0, 0, acc);
            }
            return bmp;
        }
    }
}
