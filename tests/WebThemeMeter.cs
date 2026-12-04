// Giao diện "Trang web" (màu giống trang web: đen thuần, nhấn xanh lá, chữ đen trên nút đang chọn) và
// đồng hồ fps / CPU ở góc mèo. Chụp Cài đặt và cửa sổ mèo vào thư mục tạm để xem.
using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

static class WebThemeMeter
{
    static Color UIc(string n) { return (Color)Kit.T("UI").GetField(n, Kit.B).GetValue(null); }
    static void Shot(Form f, string name) { string fn = Path.Combine(Path.GetTempPath(), name); using (var bmp = new Bitmap(f.Width, f.Height)) using (var g = Graphics.FromImage(bmp)) { g.CopyFromScreen(f.Location, Point.Empty, f.Size); bmp.Save(fn); } Kit.Info("ảnh: " + fn); }

    [STAThread]
    static int Main(string[] args)
    {
        Kit.Init(args);
        var cat = Kit.NewCat();
        var cfg = Kit.Cfg(cat);
        // ---- Giao diện trang web ----
        cat.GetType().GetMethod("SetUiTheme", Kit.B).Invoke(cat, new object[] { "web" });
        Kit.Check((string)Kit.Get(cfg, "UiTheme") == "web", "lưu theme=web");
        Kit.Check(UIc("Bg").ToArgb() == Color.Black.ToArgb(), "nền đen thuần");
        Kit.Check(UIc("Accent").ToArgb() == ColorTranslator.FromHtml("#8BF0A8").ToArgb(), "màu nhấn xanh lá phosphor");
        Kit.Check(UIc("OnAccent").GetBrightness() < 0.2f, "chữ trên nút đang chọn màu tối (đọc được trên nền xanh lá)");
        var sf = Kit.OpenSettings(cat, 8);
        Kit.Pump(600);
        Kit.Check(sf.BackColor.ToArgb() == Color.Black.ToArgb(), "cửa sổ Cài đặt nền đen");
        Shot(sf, "meogophim-theme-web.png");
        // nạp lại thiết lập từ file: vẫn là web
        var load = Kit.T("Settings").GetMethod("Load", Kit.B);
        Kit.Check((string)Kit.Get(load.Invoke(null, null), "UiTheme") == "web", "đọc lại thiết lập: vẫn web");
        cat.GetType().GetMethod("SetUiTheme", Kit.B).Invoke(cat, new object[] { "dark" });
        Kit.Check(UIc("OnAccent").ToArgb() == Color.White.ToArgb() && UIc("Bg").ToArgb() != Color.Black.ToArgb(), "về Tối: màu cũ");
        sf.Close(); Kit.Pump(200);

        // ---- Đồng hồ fps / CPU ----
        cat.GetType().GetMethod("SetShowMeter", Kit.B).Invoke(cat, new object[] { true });
        Kit.Check((bool)Kit.Get(cfg, "ShowMeter"), "bật đồng hồ fps");
        var sw = System.Diagnostics.Stopwatch.StartNew();
        if (!cat.Visible) cat.Show();
        while (sw.ElapsedMilliseconds < 2500) Kit.Pump(50);
        string txt = (string)Kit.Get(cat, "MeterText");
        Kit.Info("đồng hồ: " + txt);
        Kit.Check(txt.Contains("fps") && txt.Contains("CPU"), "có số fps và CPU");
        Kit.Check(!txt.StartsWith("0 fps"), "fps lớn hơn 0");
        var frame = (Bitmap)Kit.Get(cat, "frame");
        Color px = frame.GetPixel(6, 6);
        Kit.Check(px.A > 100, "góc trên bên trái cửa sổ mèo có đồng hồ (alpha " + px.A + ")");
        cat.Activate(); Kit.Pump(200);
        Shot(cat, "meogophim-meter.png");
        cat.GetType().GetMethod("SetShowMeter", Kit.B).Invoke(cat, new object[] { false });
        Kit.Pump(200);
        Kit.Check(((Bitmap)Kit.Get(cat, "frame")).GetPixel(6, 6).A < 20, "tắt: góc trống lại");
        return Kit.Done(cat);
    }
}
