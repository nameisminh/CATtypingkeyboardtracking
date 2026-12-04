// Yêu thích trong danh sách chữ không mất khi đổi tiếng Việt ↔ English (lưu theo mã cố định, không theo tên hiển thị),
// và yêu thích lưu kiểu cũ (theo tên, bản v3.5.0) được tự chuyển sang mã khi mở danh sách.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

static class FavLanguage
{
    static Control BarWith(Form sf, string text)
    {
        foreach (var b in Kit.All(sf, "DropBar"))
            if (b.Height < 50 && ((string)Kit.Get(b, "AllText")).Contains(text)) return b;
        return null;
    }
    static List<Control> Rows(Form pop) { return Kit.Visible(pop, "DropRow"); }
    static Control Row(Form pop, string text)
    {
        foreach (var r in Kit.All(pop, "DropRow")) if (r.Text == text) return r;
        return null;
    }
    static void SetLang(Form cat, string lang) { cat.GetType().GetMethod("SetLanguage").Invoke(cat, new object[] { lang }); Kit.Pump(300); }
    static void Close(Form pop) { pop.Close(); Kit.Pump(450); }

    [STAThread]
    static int Main(string[] args)
    {
        Kit.Init(args);
        var cat = Kit.NewCat();
        var cfg = Kit.Cfg(cat);
        SetLang(cat, "vi");

        // ---- 1. Phông chữ: thêm yêu thích bằng tiếng Việt, đổi sang English, vẫn còn ----
        Kit.Set(cfg, "Favs", "");
        var sf = Kit.OpenSettings(cat, 8);
        var bar = BarWith(sf, "Segoe");
        Kit.Check(bar != null, "tìm thấy danh sách phông (trang Chung)");
        if (bar == null) return Kit.Done(sf, cat);
        Kit.Invoke(bar); Kit.Pump(600);
        var pop = Kit.Popup();
        var rows = Rows(pop);
        var target = rows.Count > 2 ? rows[2] : rows[rows.Count - 1];
        string font = target.Text;
        Kit.ClickAt(target, new Point(20, target.Height / 2));   // ngôi sao ở đầu dòng
        Kit.Check((bool)Kit.Get(target, "Fav"), "thêm phông \"" + font + "\" vào yêu thích (tiếng Việt)");
        Kit.Info("Favs = " + Kit.Get(cfg, "Favs"));
        Close(pop); sf.Close(); Kit.Pump(200);

        SetLang(cat, "en");
        sf = Kit.OpenSettings(cat, 8);
        bar = BarWith(sf, "Segoe");
        Kit.Invoke(bar); Kit.Pump(600);
        pop = Kit.Popup();
        var again = Row(pop, font);
        Kit.Check(again != null && (bool)Kit.Get(again, "Fav"), "đổi sang English: phông \"" + font + "\" vẫn là yêu thích");
        Kit.Check(Rows(pop).Count > 0 && Rows(pop)[0].Text == font, "và vẫn đứng đầu danh sách");
        Close(pop); sf.Close(); Kit.Pump(200);

        // ---- 2. Yêu thích kiểu cũ (theo tên tiếng Việt) trong danh sách tiếng gõ phím được chuyển sang mã ----
        SetLang(cat, "vi");
        Kit.Set(cfg, "Favs", "l:Tắt,AULA F65/Attack Shark X68 HE");
        sf = Kit.OpenSettings(cat, 4);
        bar = BarWith(sf, "AULA F65");
        Kit.Check(bar != null, "tìm thấy danh sách tiếng gõ phím (trang Âm thanh)");
        if (bar != null)
        {
            Kit.Invoke(bar); Kit.Pump(600);
            pop = Kit.Popup();
            string favs = (string)Kit.Get(cfg, "Favs");
            Kit.Check(favs == "k:keysnd/x68", "yêu thích kiểu cũ chuyển sang mã cố định (Favs = \"" + favs + "\")");
            var x68 = Row(pop, "Attack Shark X68 HE");
            Kit.Check(x68 != null && (bool)Kit.Get(x68, "Fav"), "X68 vẫn hiện là yêu thích");
            Close(pop); sf.Close(); Kit.Pump(200);
            SetLang(cat, "en");
            sf = Kit.OpenSettings(cat, 4);
            Kit.Invoke(BarWith(sf, "AULA F65")); Kit.Pump(600);
            pop = Kit.Popup();
            x68 = Row(pop, "Attack Shark X68 HE");
            Kit.Check(x68 != null && (bool)Kit.Get(x68, "Fav"), "sang English X68 vẫn là yêu thích");
        }
        SetLang(cat, "vi");
        return Kit.Done(sf, cat);
    }
}
