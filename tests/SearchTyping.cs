// Gõ nhanh vào ô tìm (Cài đặt và bảng chọn): mỗi phím không được làm khựng giao diện, ngừng gõ thì ra kết quả.
// Gõ 25 phím/giây bằng cách nối chữ vào ô (không gõ phím thật), đo thời gian xử lý từng phím.
// Đạt: phím chậm nhất dưới 30 ms, và kết quả đúng sau khi ngừng gõ.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows.Forms;

static class SearchTyping
{
    static List<double> TypeInto(TextBox box, string text)
    {
        var times = new List<double>();
        box.Text = "";
        Kit.Pump(300);
        foreach (char ch in text)
        {
            var sw = Stopwatch.StartNew();
            box.AppendText(ch.ToString());
            Application.DoEvents();
            times.Add(sw.Elapsed.TotalMilliseconds);
            Kit.Pump(40);   // ~25 phím/giây
        }
        return times;
    }

    static void Report(string name, List<double> t)
    {
        double max = 0, sum = 0; foreach (var x in t) { sum += x; if (x > max) max = x; }
        Kit.Info(string.Format("{0}: {1} phím · trung bình {2:F1} ms · chậm nhất {3:F1} ms", name, t.Count, sum / t.Count, max));
        Kit.Check(max < 30, name + ": phím chậm nhất dưới 30 ms (" + max.ToString("F1") + " ms)");
    }

    [STAThread]
    static int Main(string[] args)
    {
        Kit.Init(args);
        var cat = Kit.NewCat();
        cat.GetType().GetMethod("SetLanguage").Invoke(cat, new object[] { "vi" }); Kit.Pump(300);   // câu tìm là tiếng Việt
        var sf = Kit.OpenSettings(cat, 1);

        // ---- 1. Ô tìm cài đặt ----
        var box = (TextBox)Kit.Get(sf, "searchBox");
        Report("ô tìm cài đặt", TypeInto(box, "am thanh ban phim"));
        Kit.Pump(400);
        var results = (Panel)Kit.Get(sf, "results");
        Kit.Check(results.Visible, "ngừng gõ: hiện trang kết quả");
        Kit.Info("tiêu đề kết quả: " + ((Label)Kit.Get(sf, "resHead")).Text + " · thẻ hiện: " + Kit.Visible(results, "CardPanel").Count);
        Kit.Check(Kit.Visible(results, "CardPanel").Count > 0, "có kết quả cho \"am thanh ban phim\"");
        TypeInto(box, "zzzzqq"); Kit.Pump(400);
        Kit.Check(Kit.Visible(results, "CardPanel").Count == 0, "chữ không có: không còn thẻ kết quả nào");
        // Tuỳ chọn khung hình/giây nằm ở trang Chung
        TypeInto(box, "khung hinh moi giay"); Kit.Pump(400);
        var first = Kit.Visible(results, "CardPanel");
        string where = first.Count > 0 ? (string)first[0].Controls[1].Text : "";
        Kit.Check(where.StartsWith("Chung"), "tìm \"khung hinh moi giay\": ra trang Chung (" + where + ")");
        box.Text = ""; Kit.Pump(200);
        Kit.Check(!results.Visible, "xoá chữ: về trang đang xem");

        // ---- 2. Ô tìm trong bảng chọn mèo ----
        Kit.Invoke(Kit.TileBar(sf)); Kit.Pump(800);
        var pop = Kit.Popup();
        Kit.Check(pop != null, "mở bảng chọn mèo");
        if (pop != null)
        {
            var search = (TextBox)Kit.Get(pop, "Search");
            Report("ô tìm bảng chọn", TypeInto(search, "meo cam soc"));
            Kit.Pump(300);
            search.Text = "zzzzqq"; Kit.Pump(300);
            Kit.Check(Kit.Visible(pop, "PickTile").Count == 0, "bảng chọn: chữ không có thì không còn ô nào");
            pop.Close(); Kit.Pump(450);
        }
        return Kit.Done(sf, cat);
    }
}
