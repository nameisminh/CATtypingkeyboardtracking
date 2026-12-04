// Bảng chọn loại mèo, bấm chuột thật: chia trang, bấm số trang, lăn chuột, chọn một ô, rê chuột ra ngoài,
// tìm kiếm, nút Xong. Ô của trang 2 phải có ảnh khi sang trang (ảnh chỉ vẽ cho trang đang xem).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

static class PickerPaging
{
    static int Page(Form p) { return (int)Kit.Get(p, "Page"); }
    static int Pages(Form p) { return (int)Kit.Get(p, "Pages"); }

    [STAThread]
    static int Main(string[] args)
    {
        Kit.Init(args);
        var cat = Kit.NewCat();
        var sf = Kit.OpenSettings(cat, 1);
        Kit.Click(Kit.TileBar(sf)); Kit.Pump(800);
        var pop = Kit.Popup();
        Kit.Check(pop != null, "bấm thanh chọn mèo thì mở bảng");
        if (pop == null) return Kit.Done(sf, cat);

        var vis = Kit.Visible(pop, "PickTile");
        Kit.Check(Pages(pop) > 1, "có nhiều trang (" + Pages(pop) + ")");
        Kit.Check(vis.TrueForAll(delegate(Control t) { return t.Bottom <= t.Parent.ClientSize.Height && t.Right <= t.Parent.ClientSize.Width; }),
            "mọi ô của trang nằm gọn trong bảng (" + vis.Count + " ô)");

        var two = Kit.ChipText(pop, "2");
        if (two != null) Kit.Click(two);
        Kit.Check(Page(pop) == 1, "bấm số 2 thì sang trang 2");
        Kit.Pump(300);
        Kit.Check(Kit.Visible(pop, "PickTile").TrueForAll(delegate(Control t) { return Kit.Get(t, "img") != null; }),
            "sang trang 2 thì các ô trang 2 có ảnh");

        var c = pop.PointToScreen(new Point(pop.ClientSize.Width / 2, pop.ClientSize.Height / 2));
        Kit.MoveTo(c.X, c.Y);
        Kit.Wheel(-120); Kit.Check(Page(pop) == 2, "lăn xuống: trang 3");
        Kit.Wheel(120); Kit.Check(Page(pop) == 1, "lăn lên: về trang 2");

        vis = Kit.Visible(pop, "PickTile");
        var pick = vis[vis.Count - 1];
        string key = (string)Kit.Get(pick, "Key");
        Kit.Click(pick);
        Kit.Check(Kit.Popup() != null, "chọn một ô thì bảng vẫn mở");
        Kit.Check((bool)Kit.Get(pick, "Selected"), "ô vừa bấm được đánh dấu (" + key + ")");

        Kit.MoveTo(sf.Left + 20, sf.Top + 200); Kit.Pump(400);
        Kit.Check(Kit.Popup() != null, "rê chuột ra ngoài bảng thì bảng không tự đóng");

        var search = (TextBox)Kit.Get(pop, "Search");
        search.Text = "zzzzqq"; Kit.Pump(200);
        Kit.Check(Kit.Visible(pop, "PickTile").Count == 0, "tìm chữ không có: không còn ô nào");
        search.Text = ""; Kit.Pump(200);
        Kit.Check(Kit.Visible(pop, "PickTile").Count == vis.Count || Kit.Visible(pop, "PickTile").Count > 0, "xoá ô tìm: các ô hiện lại");

        var done = Kit.ChipText(pop, "Xong") ?? Kit.ChipText(pop, "Done");
        Kit.Click(done); Kit.Pump(300);
        Kit.Check(Kit.Popup() == null, "bấm Xong thì đóng bảng");
        Kit.Check(sf.Enabled, "đóng bảng xong thì cửa sổ Cài đặt dùng lại được");
        return Kit.Done(sf, cat);
    }
}
