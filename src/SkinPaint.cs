// Lớp "tô màu" phủ lên skin đang chọn: mỗi bộ phận (lông, lòng tai, mắt, thân bàn phím, mặt phím, chuột…) một màu riêng.
// Lưu trong cfg.Paint dạng "cat.fur=FFFFFF;kb.keys=FFD1DC;kb.k.65=FF8FB1". Bộ phận không có trong danh sách thì giữ màu của skin gốc.
// "kb.k.<mã phím>": một phím tô riêng (đè lên màu mặt phím / phím điểm nhấn).
// Màu đồ đeo (acc.head/neck/face) không nằm ở đây mà dùng thẳng màu phụ kiện có sẵn (cfg.AccHeadCol…).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;

namespace MeoGoPhim
{
    static class SkinPaint
    {
        public const string Ext = ".meoskin";
        public static readonly string[] CatParts = { "cat.fur", "cat.stripe", "cat.patch", "cat.patch2", "cat.ear", "cat.eye", "cat.eye2", "cat.face" };
        public static readonly string[] AccParts = { "acc.head", "acc.neck", "acc.face", "acc.body" };
        public static readonly string[] KbParts = { "kb.body", "kb.plate", "kb.keys", "kb.shade", "kb.accent", "kb.accent2", "kb.press", "kb.label", "kb.mouse" };
        // Bộ phận "chi tiết" (không đổi khi đổi giống mèo)
        public static bool IsDetail(string id) { return id == "cat.ear" || id == "cat.eye" || id == "cat.eye2"; }

        // Một phím tô riêng: "kb.k.<mã phím>", ví dụ "kb.k.65" là phím A
        public const string KeyPrefix = "kb.k.";
        public static string KeyPart(int vk) { return KeyPrefix + vk; }
        public static bool IsKey(string id, out int vk)
        {
            vk = 0;
            return id != null && id.StartsWith(KeyPrefix, StringComparison.Ordinal) && int.TryParse(id.Substring(KeyPrefix.Length), out vk);
        }

        public static string Name(string id)
        {
            int vk;
            if (IsKey(id, out vk)) return L.T("Phím ", "Key ") + (vk > 0 ? CatForm.KeyName(vk) : "#" + (-vk));
            switch (id)
            {
                case "cat.fur": return L.T("Lông", "Fur");
                case "cat.stripe": return L.T("Sọc & chóp đuôi", "Stripes & tail tip");
                case "cat.patch": return L.T("Đốm / yếm", "Patches / bib");
                case "cat.patch2": return L.T("Đốm phụ", "Second patches");
                case "cat.ear": return L.T("Lòng tai", "Inner ears");
                case "cat.eye": return L.T("Mắt", "Eyes");
                case "cat.eye2": return L.T("Mắt bên kia (hai màu)", "Other eye (odd eyes)");
                case "cat.face": return L.T("Nét mặt", "Face lines");
                case "acc.head": return L.T("Đồ trên đầu", "Head item");
                case "acc.neck": return L.T("Đồ ở cổ", "Neck item");
                case "acc.face": return L.T("Kính", "Glasses");
                case "acc.body": return L.T("Trang phục", "Outfit");
                case "kb.body": return L.T("Thân bàn phím", "Keyboard body");
                case "kb.plate": return L.T("Mặt đáy bàn phím", "Keyboard plate");
                case "kb.keys": return L.T("Mặt phím", "Keycaps");
                case "kb.shade": return L.T("Thành phím", "Keycap sides");
                case "kb.accent": return L.T("Phím điểm nhấn", "Accent keys");
                case "kb.accent2": return L.T("Phím điểm nhấn 2", "Accent keys 2");
                case "kb.press": return L.T("Đèn khi bấm", "Press light");
                case "kb.label": return L.T("Ô tên phím", "Key-name caps");
                case "kb.mouse": return L.T("Chuột", "Mouse");
            }
            return id;
        }

        public static Dictionary<string, Color> Parse(string s)
        {
            var d = new Dictionary<string, Color>();
            if (string.IsNullOrEmpty(s)) return d;
            foreach (var item in s.Split(';'))
            {
                int i = item.IndexOf('=');
                if (i <= 0) continue;
                string k = item.Substring(0, i).Trim(), v = item.Substring(i + 1).Trim().TrimStart('#');
                int vk;
                if (v.Length != 6 || Array.IndexOf(CatParts, k) < 0 && Array.IndexOf(KbParts, k) < 0 && !IsKey(k, out vk)) continue;
                try { d[k] = Gfx.C(v); } catch { }
            }
            return d;
        }

        public static string Format(Dictionary<string, Color> d)
        {
            var sb = new StringBuilder();
            foreach (var kv in d)
            {
                if (kv.Key.StartsWith("acc.", StringComparison.Ordinal)) continue;
                if (sb.Length > 0) sb.Append(';');
                sb.Append(kv.Key).Append('=').Append(Hex(kv.Value));
            }
            return sb.ToString();
        }
        public static string Hex(Color c) { return c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2"); }

        // Chép mèo rồi đè màu đã tô + kiểu mắt, dáng, kiểu tai. detailsOnly: chỉ lòng tai / mắt (xem thử giống mèo khác)
        public static CatColors ApplyCat(CatColors lk, Dictionary<string, Color> d, int eyeStyle, int shape, int ears, bool detailsOnly)
        {
            bool any = eyeStyle != 0 || shape != 0 || ears != 0;
            foreach (var k in d.Keys) if (k.StartsWith("cat.", StringComparison.Ordinal) && (!detailsOnly || IsDetail(k))) { any = true; break; }
            if (!any) return lk;
            lk = lk.Clone();
            Color c;
            if (!detailsOnly)
            {
                if (d.TryGetValue("cat.fur", out c)) lk.Fur = c;
                if (d.TryGetValue("cat.stripe", out c)) lk.Stripe = c;
                if (d.TryGetValue("cat.patch", out c)) lk.Patch = c;
                if (d.TryGetValue("cat.patch2", out c)) lk.Patch2 = c;
                if (d.TryGetValue("cat.face", out c)) lk.SetFaceInk(c);
            }
            if (d.TryGetValue("cat.ear", out c)) lk.EarIn = c;
            if (d.TryGetValue("cat.eye", out c)) lk.Eye = c;
            if (d.TryGetValue("cat.eye2", out c)) { lk.Eye2 = c; if (lk.Eye == Color.Empty) lk.Eye = Gfx.C("8FC8F0"); }
            lk.EyeStyle = eyeStyle; lk.Shape = shape;
            lk.SetEars(ears);
            return lk;
        }

        public static KbStyle ApplyKb(KbStyle k, Dictionary<string, Color> d)
        {
            bool any = false;
            foreach (var key in d.Keys) if (key.StartsWith("kb.", StringComparison.Ordinal)) { any = true; break; }
            if (!any) return k;
            k = k.Clone();
            Color c;
            if (d.TryGetValue("kb.body", out c)) k.Body = c;
            if (d.TryGetValue("kb.plate", out c)) k.Plate = c;
            if (d.TryGetValue("kb.keys", out c))
            {
                k.Cap = c;
                if (!d.ContainsKey("kb.shade")) k.CapShade = Gfx.Shade(c, Gfx.Lum(c) < 0.3f ? 0.5f : 0.8f);
            }
            if (d.TryGetValue("kb.shade", out c)) k.CapShade = c;
            if (d.TryGetValue("kb.accent", out c)) k.Accent1 = c;
            if (d.TryGetValue("kb.accent2", out c)) k.Accent2 = c;
            if (d.TryGetValue("kb.press", out c)) k.Press = c;
            if (d.TryGetValue("kb.label", out c)) { k.LabelBg = c; k.LabelFg = Gfx.Lum(c) > 0.55f ? Gfx.C("2A2626") : Color.White; }
            if (d.TryGetValue("kb.mouse", out c)) k.MouseCol = c;
            k.KeyCols = null;
            foreach (var kv in d)
            {
                int vk;
                if (!IsKey(kv.Key, out vk)) continue;
                if (k.KeyCols == null) k.KeyCols = new Dictionary<int, Color>();
                k.KeyCols[vk] = kv.Value;
            }
            return k;
        }
    }
}
