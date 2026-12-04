// Tiện ích vẽ, màu menu sáng/tối, và các lớp trạng thái hoạt ảnh nhỏ (phím, tay, chữ bay, tim).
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
    // ================= Tiện ích vẽ =================
    static class Gfx
    {
        public static Color C(string hex, int a = 255)
        {
            int v = Convert.ToInt32(hex.TrimStart('#'), 16);
            return Color.FromArgb(a, (v >> 16) & 255, (v >> 8) & 255, v & 255);
        }
        public static GraphicsPath RR(float x, float y, float w, float h, float r)
        {
            var p = new GraphicsPath();
            float d = Math.Min(r * 2, Math.Min(w, h));
            p.AddArc(x, y, d, d, 180, 90);
            p.AddArc(x + w - d, y, d, d, 270, 90);
            p.AddArc(x + w - d, y + h - d, d, d, 0, 90);
            p.AddArc(x, y + h - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
        public static float Clamp(float v, float lo, float hi) { return v < lo ? lo : (v > hi ? hi : v); }
        public static Color Lerp(Color a, Color b, float k)
        {
            k = Clamp(k, 0, 1);
            return Color.FromArgb((int)(a.A + (b.A - a.A) * k), (int)(a.R + (b.R - a.R) * k), (int)(a.G + (b.G - a.G) * k), (int)(a.B + (b.B - a.B) * k));
        }
        public static Color Shade(Color c, float k) { return Color.FromArgb(c.A, (int)Clamp(c.R * k, 0, 255), (int)Clamp(c.G * k, 0, 255), (int)Clamp(c.B * k, 0, 255)); }
        public static Color Tint(Color c, float k) { return Lerp(c, Color.FromArgb(c.A, 255, 255, 255), k); }
        public static Color A(Color c, int a) { return Color.FromArgb(Math.Max(0, Math.Min(255, a)), c.R, c.G, c.B); }
        public static float Lum(Color c) { return (0.299f * c.R + 0.587f * c.G + 0.114f * c.B) / 255f; }
        public static Color Hsv(float h, float s, float v)
        {
            h = (h % 1f + 1f) % 1f * 6f;
            int i = (int)h; float f = h - i;
            float p = v * (1 - s), q = v * (1 - s * f), t = v * (1 - s * (1 - f));
            float r, g, b;
            switch (i)
            {
                case 0: r = v; g = t; b = p; break;
                case 1: r = q; g = v; b = p; break;
                case 2: r = p; g = v; b = t; break;
                case 3: r = p; g = q; b = v; break;
                case 4: r = t; g = p; b = v; break;
                default: r = v; g = p; b = q; break;
            }
            return Color.FromArgb(255, (int)(r * 255), (int)(g * 255), (int)(b * 255));
        }
        public static PointF P(float x, float y) { return new PointF(x, y); }
    }

    // ================= Menu: bảng màu sáng / tối =================
    static class MenuPalette
    {
        public static Color Bg, Hover, Border, Text, TextDim, Arrow, Icon, Field;
        public static readonly Color Check = Color.FromArgb(255, 0x3D, 0x74, 0xE8), CheckHi = Color.FromArgb(255, 0x56, 0x87, 0xF0);
        public static bool Light;
        static MenuPalette() { Apply(false); }
        public static void Apply(bool light)
        {
            Light = light;
            if (light)
            {
                Bg = Color.FromArgb(255, 252, 252, 253); Hover = Color.FromArgb(255, 236, 236, 241); Border = Color.FromArgb(255, 224, 224, 229);
                Text = Color.FromArgb(255, 29, 29, 31); TextDim = Color.FromArgb(255, 110, 110, 115); Arrow = Color.FromArgb(255, 66, 66, 69);
                Icon = Color.FromArgb(255, 66, 66, 69); Field = Color.FromArgb(255, 245, 245, 247);
            }
            else if (UI.Web)
            {
                // giao diện "Trang web": menu đen, viền mảnh
                Bg = Color.FromArgb(255, 12, 12, 12); Hover = Color.FromArgb(255, 30, 30, 30); Border = Color.FromArgb(255, 35, 35, 35);
                Text = Color.FromArgb(255, 245, 245, 245); TextDim = Color.FromArgb(255, 143, 143, 143); Arrow = Color.FromArgb(255, 217, 217, 217);
                Icon = Color.FromArgb(255, 139, 240, 168); Field = Color.FromArgb(255, 22, 22, 22);
            }
            else
            {
                Bg = Color.FromArgb(255, 28, 28, 30); Hover = Color.FromArgb(255, 44, 44, 48); Border = Color.FromArgb(255, 50, 50, 55);
                Text = Color.FromArgb(255, 245, 245, 247); TextDim = Color.FromArgb(255, 161, 161, 166); Arrow = Color.FromArgb(255, 209, 209, 214);
                Icon = Color.FromArgb(255, 220, 220, 225); Field = Color.FromArgb(255, 37, 37, 40);
            }
        }
    }

    class DarkColors : ProfessionalColorTable
    {
        static Color Bg { get { return MenuPalette.Bg; } }
        static Color Hover { get { return MenuPalette.Hover; } }
        static Color Border { get { return MenuPalette.Border; } }
        public override Color ToolStripDropDownBackground { get { return Bg; } }
        public override Color ImageMarginGradientBegin { get { return Bg; } }
        public override Color ImageMarginGradientMiddle { get { return Bg; } }
        public override Color ImageMarginGradientEnd { get { return Bg; } }
        public override Color MenuBorder { get { return Border; } }
        public override Color MenuItemBorder { get { return Hover; } }
        public override Color MenuItemSelected { get { return Hover; } }
        public override Color MenuItemSelectedGradientBegin { get { return Hover; } }
        public override Color MenuItemSelectedGradientEnd { get { return Hover; } }
        public override Color MenuItemPressedGradientBegin { get { return Hover; } }
        public override Color MenuItemPressedGradientEnd { get { return Hover; } }
        public override Color SeparatorDark { get { return Border; } }
        public override Color SeparatorLight { get { return Bg; } }
        // mục đang bật: nền tím sau biểu tượng (giao diện sáng dùng tím nhạt để biểu tượng tối vẫn rõ)
        public override Color CheckBackground { get { return MenuPalette.Light ? Color.FromArgb(255, 220, 230, 251) : MenuPalette.Check; } }
        public override Color CheckSelectedBackground { get { return MenuPalette.Light ? Color.FromArgb(255, 201, 215, 247) : MenuPalette.CheckHi; } }
        public override Color CheckPressedBackground { get { return MenuPalette.Light ? Color.FromArgb(255, 201, 215, 247) : MenuPalette.CheckHi; } }
        public override Color ButtonSelectedBorder { get { return Hover; } }
    }
    class DarkRenderer : ToolStripProfessionalRenderer
    {
        public DarkRenderer() : base(new DarkColors()) { RoundedEdges = true; }
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled ? MenuPalette.Text : MenuPalette.TextDim;
            base.OnRenderItemText(e);
        }
        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = MenuPalette.Arrow;
            base.OnRenderArrow(e);
        }
        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = e.ImageRectangle;
            var box = new RectangleF(r.X - 2, r.Y - 2, r.Width + 4, r.Height + 4);
            using (var b = new SolidBrush(MenuPalette.Light ? Color.FromArgb(255, 220, 230, 251) : MenuPalette.Check)) // mục đang bật: nền tím (sáng: tím nhạt)
            using (var p = Gfx.RR(box.X, box.Y, box.Width, box.Height, 4)) g.FillPath(b, p);
            if (e.Item.Image == null)
                using (var pen = new Pen(MenuPalette.Light ? MenuPalette.Check : Color.White, Math.Max(1.6f, r.Width / 8f)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                    g.DrawLines(pen, new[] { Gfx.P(r.X + r.Width * 0.22f, r.Y + r.Height * 0.52f), Gfx.P(r.X + r.Width * 0.42f, r.Y + r.Height * 0.72f), Gfx.P(r.X + r.Width * 0.78f, r.Y + r.Height * 0.3f) });
        }
    }

    // ================= Trạng thái hoạt ảnh =================
    class KeyCap
    {
        public float X, Y, W, H = 8f, Glow;
        public int Accent; // 0 thường, 1 Accent1, 2 Accent2
        public int Vk;     // mã phím đầu tiên của ô (âm nếu ô không có mã): tô màu từng phím theo mã này
        public GraphicsPath Shade, Top;
        public float CX { get { return X + W / 2f; } }
        public float CY { get { return Y + H / 2f; } }
    }
    class Paw { public float X, Y, RestX, RestY, TX, TY, Press, MinX, MaxX; }
    class Popup { public string Text; public float X, Y, Age, RX, RY, W; public bool Placed, Word; } // RX, RY, W: vị trí đang chạy và bề rộng (kiểu xếp hàng)
    class Heart { public float X, Y, Age, Drift; }
}
