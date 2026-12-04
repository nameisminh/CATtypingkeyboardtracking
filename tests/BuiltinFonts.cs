// Phông có sẵn trong app (giống trang web): Be Vietnam Pro cho chữ, Bricolage Grotesque cho tiêu đề / combo,
// JetBrains Mono cho tên phím. Nạp được từ exe, chữ của control Windows (GDI) cũng dùng được, chọn phông khác thì phông đó thắng.
// Chụp cửa sổ Cài đặt vào thư mục tạm của bài thử để xem bằng mắt (đường dẫn in ra).
using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

static class BuiltinFonts
{
    static string Name(object f) { return f == null ? "(null)" : ((Font)f).Name; }

    [STAThread]
    static int Main(string[] args)
    {
        Kit.Init(args);
        var cat = Kit.NewCat();
        var cfg = Kit.Cfg(cat);
        var af = Kit.T("AppFonts"); var ui = Kit.T("UI");
        var pfc = (System.Drawing.Text.PrivateFontCollection)af.GetField("builtin", Kit.B).GetValue(null);
        if (pfc != null) { var names = new System.Collections.Generic.List<string>(); foreach (var ff in pfc.Families) names.Add(ff.Name); Kit.Info("phông nhúng: " + string.Join(", ", names.ToArray())); }
        Func<string, string> fam = delegate(string p) { var f = (FontFamily)af.GetProperty(p, Kit.B).GetValue(null, null); return f == null ? "(null)" : f.Name; };
        Kit.Check(fam("Text") == "Be Vietnam Pro", "nạp Be Vietnam Pro (" + fam("Text") + ")");
        Kit.Check(fam("TextSemi").StartsWith("Be Vietnam Pro Semi"), "nạp Be Vietnam Pro SemiBold (" + fam("TextSemi") + ")");
        Kit.Check(fam("Title").StartsWith("Bricolage Grotesque"), "nạp Bricolage Grotesque (" + fam("Title") + ")");
        Kit.Check(fam("Mono") == "JetBrains Mono", "nạp JetBrains Mono (" + fam("Mono") + ")");

        Func<string, Font> uif = delegate(string m) { return (Font)ui.GetMethod(m, Kit.B).Invoke(null, new object[] { 12f }); };
        Kit.Check(uif("Body").Name == "Be Vietnam Pro", "chữ thường của app: " + uif("Body").Name);
        Kit.Check(uif("Semi").Name.StartsWith("Be Vietnam Pro Semi"), "chữ đậm vừa: " + uif("Semi").Name);
        Kit.Check(uif("Display").Name.StartsWith("Bricolage"), "tiêu đề: " + uif("Display").Name);
        Kit.Check(Name(Kit.Get(cat, "labelFont")) == "JetBrains Mono", "tên phím trên mèo: " + Name(Kit.Get(cat, "labelFont")));
        Kit.Check(Name(Kit.Get(cat, "bubbleFont")) == "Be Vietnam Pro", "bong bóng lời mèo: " + Name(Kit.Get(cat, "bubbleFont")));
        Kit.Check(Name(Kit.Get(cat, "wpmFont")).StartsWith("Bricolage"), "combo / WPM: " + Name(Kit.Get(cat, "wpmFont")));

        // GDI (TextRenderer, chữ của nút / nhãn Windows) dùng được phông nhúng: đo chữ khác với Segoe UI
        string s = "Mèo Gõ Phím · Thường Hỗn Hợp ữ ẫ ộ";
        using (var segoe = new Font("Segoe UI", 12f))
        {
            int wb = TextRenderer.MeasureText(s, uif("Body")).Width, ws = TextRenderer.MeasureText(s, segoe).Width;
            Kit.Info("bề rộng chữ (GDI): Be Vietnam Pro " + wb + " px · Segoe UI " + ws + " px");
            Kit.Check(Math.Abs(wb - ws) > 3, "chữ của control Windows dùng Be Vietnam Pro (bề rộng khác Segoe UI)");
        }

        // Chọn phông khác trong Cài đặt thì phông đó thắng; bỏ chọn thì về phông có sẵn
        var setFont = cat.GetType().GetMethod("SetFont", Kit.B);
        if (setFont != null)
        {
            setFont.Invoke(cat, new object[] { "ui", "Comic Sans MS" });
            Kit.Check(uif("Body").Name == "Comic Sans MS", "chọn Comic Sans MS cho cả app: " + uif("Body").Name);
            setFont.Invoke(cat, new object[] { "ui", "" });
            Kit.Check(uif("Body").Name == "Be Vietnam Pro", "bỏ chọn: về Be Vietnam Pro (" + uif("Body").Name + ")");
        }
        else Kit.Info("không thấy CatForm.SetFont: bỏ qua bài chọn phông");

        // Chụp cửa sổ Cài đặt (trang Chung) để xem
        var sf = Kit.OpenSettings(cat, 8);
        Kit.Pump(600);
        string shot = Path.Combine(Path.GetTempPath(), "meogophim-fonts-settings.png");
        using (var bmp = new Bitmap(sf.Width, sf.Height))
        using (var g = Graphics.FromImage(bmp)) { g.CopyFromScreen(sf.Location, Point.Empty, sf.Size); bmp.Save(shot); }
        Kit.Info("ảnh chụp Cài đặt: " + shot);
        return Kit.Done(sf, cat);
    }
}
