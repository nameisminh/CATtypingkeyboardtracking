// Yêu thích trong bảng chọn có ảnh: bấm ☆ ở góc ô, lọc "★ Yêu thích", mở lại thì mục yêu thích lên đầu,
// chuột phải bật/tắt yêu thích mà không đổi lựa chọn đang dùng.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

static class PickerFavorites
{
    static string Key(Control t) { return (string)Kit.Get(t, "Key"); }
    static bool Fav(Control t) { return (bool)Kit.Get(t, "Fav"); }
    static string SelectedKey(Form pop)
    {
        foreach (var t in Kit.All(pop, "PickTile")) if ((bool)Kit.Get(t, "Selected")) return Key(t);
        return null;
    }
    static Control FavChip(Form pop)
    {
        foreach (var c in Kit.All(pop, "Chip")) if (c.Text.Contains("Yêu thích") || c.Text.Contains("Favorites")) return c;
        return null;
    }

    [STAThread]
    static int Main(string[] args)
    {
        Kit.Init(args);
        var cat = Kit.NewCat();
        var cfg = Kit.Cfg(cat);
        Kit.Set(cfg, "Favs", "");
        var sf = Kit.OpenSettings(cat, 1);
        var bar = Kit.TileBar(sf);

        Kit.Click(bar); Kit.Pump(800);
        var pop = Kit.Popup();
        string sel0 = SelectedKey(pop);
        var two = Kit.ChipText(pop, "2"); if (two != null) Kit.Click(two);
        var target = Kit.Visible(pop, "PickTile")[6];
        string tk = Key(target);
        Kit.ClickAt(target, new Point(18, 18));   // ngôi sao ở góc trên trái
        Kit.Check(Fav(target), "bấm ☆ thì ô thành yêu thích (" + tk + ")");
        Kit.Check(SelectedKey(pop) == sel0, "bấm ☆ không đổi lựa chọn đang dùng");
        Kit.Check(((string)Kit.Get(cfg, "Favs")).Contains(tk), "yêu thích được lưu vào thiết lập");

        Kit.Click(FavChip(pop));
        var only = Kit.Visible(pop, "PickTile");
        Kit.Check(only.Count == 1 && Key(only[0]) == tk, "lọc ★ Yêu thích: chỉ còn ô vừa thêm");
        Kit.Click(FavChip(pop));
        Kit.Click(Kit.ChipText(pop, "Xong") ?? Kit.ChipText(pop, "Done")); Kit.Pump(400);

        Kit.Click(bar); Kit.Pump(800);
        pop = Kit.Popup();
        var one = Kit.ChipText(pop, "1"); if (one != null) Kit.Click(one);
        var first = Kit.Visible(pop, "PickTile")[0];
        Kit.Check(Key(first) == tk && Fav(first), "mở lại: mục yêu thích đứng đầu trang 1");

        string before = SelectedKey(pop);
        Kit.ClickAt(first, new Point(first.Width / 2, first.Height / 2), true);
        Kit.Check(SelectedKey(pop) == before, "chuột phải không đổi lựa chọn đang dùng");
        Kit.Check(!Fav(first), "chuột phải bỏ yêu thích");
        Kit.Click(FavChip(pop));
        Kit.Check(Kit.Visible(pop, "PickTile").Count == 0, "bỏ hết yêu thích: lọc ★ không còn ô nào");
        return Kit.Done(sf, cat);
    }
}
