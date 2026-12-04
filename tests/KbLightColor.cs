// Cài đặt › Hiệu ứng › Đèn bàn phím: hàng "Hiệu ứng" đứng trước hàng "Màu";
// ô chọn màu riêng nằm cạnh nút "Màu riêng" và chỉ hiện khi đang chọn màu riêng.
using System;
using System.Drawing;
using System.Windows.Forms;

static class KbLightColor
{
    static System.Collections.Generic.List<Control> Labels(Control r) { var o = new System.Collections.Generic.List<Control>(); foreach (Control c in r.Controls) { if (c is Label) o.Add(c); o.AddRange(Labels(c)); } return o; }

    [STAThread]
    static int Main(string[] args)
    {
        Kit.Init(args);
        var cat = Kit.NewCat();
        var cfg = Kit.Cfg(cat);
        var set = cat.GetType().GetMethod("SetKbFxColor", Kit.B);
        set.Invoke(cat, new object[] { Color.Empty });   // Theo bàn phím
        var sf = Kit.OpenSettings(cat, 5);
        Kit.Pump(400);
        // tìm thẻ chứa nhãn "Màu" có nút "Theo bàn phím"
        Control card = null; Control eff = null, col = null;
        foreach (Control l in Labels(sf))
        {
            if (l.Text == "Hiệu ứng" || l.Text == "Effect") { foreach (Control s in l.Parent.Controls) if (s is Label && (s.Text == "Màu" || s.Text == "Color")) { card = l.Parent; eff = l; col = s; } }
        }
        Kit.Check(card != null, "tìm thấy thẻ Đèn bàn phím");
        if (card == null) return Kit.Done(sf, cat);
        Kit.Check(eff.Top < col.Top, "hàng Hiệu ứng ở trên hàng Màu");
        bool ownLabel = false; foreach (Control s in card.Controls) if (s is Label && (s.Text == "Màu riêng" || s.Text == "Own color")) ownLabel = true;
        Kit.Check(!ownLabel, "không còn hàng \"Màu riêng\" riêng ở đầu thẻ");
        var fields = Kit.All(card, "ColorField");
        Kit.Check(fields.Count == 1, "có một ô chọn màu trong thẻ (" + fields.Count + ")");
        if (fields.Count == 1)
        {
            var f = fields[0];
            Kit.Check(!f.Visible, "Theo bàn phím: ô chọn màu ẩn");
            set.Invoke(cat, new object[] { Color.FromArgb(255, 0x33, 0x99, 0xFF) }); sf.GetType().GetMethod("Sync", Kit.B).Invoke(sf, null); Kit.Pump(150);
            Kit.Check(f.Visible, "Màu riêng: ô chọn màu hiện (" + Kit.Get(cfg, "KbFxCol") + ")");
            Kit.Check(f.Top + f.Parent.Top >= col.Top - 4, "ô chọn màu nằm trên hàng Màu");
            Kit.Check(f.Parent.Right <= card.Width - 8, "ô chọn màu không tràn ra ngoài thẻ (" + f.Parent.Right + " / " + card.Width + ")");
            set.Invoke(cat, new object[] { Color.Transparent }); sf.GetType().GetMethod("Sync", Kit.B).Invoke(sf, null); Kit.Pump(150);
            Kit.Check(!f.Visible, "Cầu vồng: ô chọn màu ẩn (" + Kit.Get(cfg, "KbFxCol") + ")");
        }
        return Kit.Done(sf, cat);
    }
}
