// Cửa sổ mèo: tô màu từng bộ phận phủ lên skin đang chọn (SkinPaint), chi tiết mèo (kiểu mắt, dáng, kiểu tai),
// xuất / nhập file skin (.meoskin).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;

namespace MeoGoPhim
{
    partial class CatForm
    {
        Dictionary<string, Color> paint = new Dictionary<string, Color>();

        // Mọi màu đã tô (gồm cả màu đồ đeo), để cửa sổ Tô màu chụp lại cho nút Hoàn tác
        public Dictionary<string, Color> PaintMap()
        {
            var d = new Dictionary<string, Color>(paint);
            string[] acc = { cfg.AccHeadCol, cfg.AccNeckCol, cfg.AccFaceCol, cfg.AccBodyCol };
            for (int i = 0; i < acc.Length; i++) if (acc[i].Length == 6) d[SkinPaint.AccParts[i]] = Gfx.C(acc[i]);
            return d;
        }

        // Tô một bộ phận; Color.Empty = trả về màu của skin gốc
        public void SetPaint(string part, Color c)
        {
            int ai = Array.IndexOf(SkinPaint.AccParts, part);
            if (ai >= 0) { SetAccessoryColor(ai, c); return; }
            if (c.IsEmpty) paint.Remove(part); else paint[part] = Color.FromArgb(255, c);
            cfg.Paint = SkinPaint.Format(paint);
            LookChanged();
        }

        // Đặt lại toàn bộ (hoàn tác, nhập file, xoá hết)
        public void SetPaintAll(Dictionary<string, Color> d)
        {
            var nd = new Dictionary<string, Color>();
            string[] acc = { "", "", "", "" };
            foreach (var kv in d)
            {
                int ai = Array.IndexOf(SkinPaint.AccParts, kv.Key);
                if (ai >= 0) acc[ai] = kv.Value.IsEmpty ? "" : Hex(kv.Value); else if (!kv.Value.IsEmpty) nd[kv.Key] = kv.Value;
            }
            cfg.AccHeadCol = acc[0]; cfg.AccNeckCol = acc[1]; cfg.AccFaceCol = acc[2]; cfg.AccBodyCol = acc[3];
            cfg.Paint = SkinPaint.Format(nd);
            LookChanged();
        }

        // Màu đang hiện của một bộ phận (sau khi tô)
        public Color PartColor(string part)
        {
            var lk = catLook; var k = kb;
            int vk;
            if (SkinPaint.IsKey(part, out vk))
            {
                Color own;
                if (k.KeyCols != null && k.KeyCols.TryGetValue(vk, out own)) return own;
                KeyCap cap = null;
                foreach (var c in layout.Keys) if (c.Vk == vk) { cap = c; break; }
                return cap == null || cap.Accent == 0 ? k.Cap : cap.Accent == 1 ? k.Accent1 : k.Accent2;
            }
            switch (part)
            {
                case "cat.fur": return lk.Fur;
                case "cat.stripe": return lk.Stripe;
                case "cat.patch": return lk.Patch;
                case "cat.patch2": return lk.Patch2;
                case "cat.ear": return lk.EarIn != Color.Empty ? lk.EarIn : lk.Lynx && lk.Patch != Color.Empty ? lk.Patch : MiniCat.Blush;
                case "cat.eye": return lk.Eye != Color.Empty ? lk.Eye : MiniCat.Ink;
                case "cat.eye2": return lk.Eye2 != Color.Empty ? lk.Eye2 : lk.Eye != Color.Empty ? lk.Eye : MiniCat.Ink;
                case "cat.face": return lk.Face;
                case "acc.head": case "acc.neck": case "acc.face": case "acc.body":
                {
                    int s = Array.IndexOf(SkinPaint.AccParts, part); var c = catAcc.Col(s);
                    return c.IsEmpty ? CatAcc.DefaultColor(catAcc.Id(s)) : c;
                }
                case "kb.body": return k.Body;
                case "kb.plate": return k.Plate;
                case "kb.keys": return k.Cap;
                case "kb.shade": return k.CapShade;
                case "kb.accent": return k.Accent1;
                case "kb.accent2": return k.Accent2;
                case "kb.press": return k.Press;
                case "kb.label": return k.LabelBg;
                case "kb.mouse": return k.MouseCol;
            }
            return Color.Empty;
        }
        public bool IsPainted(string part)
        {
            int ai = Array.IndexOf(SkinPaint.AccParts, part);
            if (ai >= 0) return (ai == 0 ? cfg.AccHeadCol : ai == 1 ? cfg.AccNeckCol : ai == 2 ? cfg.AccFaceCol : cfg.AccBodyCol).Length == 6;
            return paint.ContainsKey(part);
        }

        // what: eyestyle, shape, ears
        public void SetCatDetail(string what, int v)
        {
            if (what == "eyestyle") cfg.CEyeStyle = Math.Max(0, Math.Min(4, v));
            else if (what == "shape") cfg.CShape = Math.Max(0, Math.Min(4, v));
            else if (what == "ears") cfg.CEars = Math.Max(0, Math.Min(5, v));
            else return;
            LookChanged();
            SpawnHeart();
        }
        public int CatDetail(string what) { return what == "eyestyle" ? cfg.CEyeStyle : what == "shape" ? cfg.CShape : what == "ears" ? cfg.CEars : 0; }

        // Đổi giống mèo / mẫu bàn phím: bỏ màu đã tô lên phần đó (giữ lòng tai, mắt)
        void ClearPaint(Func<string, bool> which)
        {
            var drop = new List<string>();
            foreach (var k in paint.Keys) if (which(k)) drop.Add(k);
            if (drop.Count == 0) return;
            foreach (var k in drop) paint.Remove(k);
            cfg.Paint = SkinPaint.Format(paint);
        }
        void ClearCatPaint() { ClearPaint(delegate(string k) { return k.StartsWith("cat.", StringComparison.Ordinal) && !SkinPaint.IsDetail(k); }); }
        void ClearKbPaint() { ClearPaint(delegate(string k) { return k.StartsWith("kb.", StringComparison.Ordinal); }); }
        void ClearPaintPart(string part) { ClearPaint(delegate(string k) { return k == part; }); }

        // ---------- File skin ----------
        // Văn bản thường, mỗi dòng khoá=giá trị: giống mèo + bàn phím gốc, màu tự phối, chi tiết, màu đã tô.
        public string ExportSkin()
        {
            var sb = new StringBuilder();
            sb.AppendLine("# Meo Go Phim skin 1");
            sb.AppendLine("catcol=" + cfg.CatCol);
            sb.AppendLine("mc_fur=" + cfg.CFur);
            sb.AppendLine("mc_stripe=" + cfg.CStripe);
            sb.AppendLine("kbstyle=" + cfg.KbStyleId);
            sb.AppendLine("k_body=" + cfg.KBody);
            sb.AppendLine("k_cap=" + cfg.KCap);
            sb.AppendLine("k_accent=" + cfg.KAccent);
            sb.AppendLine("k_press=" + cfg.KPress);
            sb.AppendLine("k_mouse=" + cfg.KMouse);
            sb.AppendLine("k_glow=" + cfg.KGlow);
            sb.AppendLine("k_texture=" + cfg.KTexture);
            sb.AppendLine("k_fade=" + (cfg.KFade ? 1 : 0));
            sb.AppendLine("c_eyestyle=" + cfg.CEyeStyle);
            sb.AppendLine("c_shape=" + cfg.CShape);
            sb.AppendLine("c_ears=" + cfg.CEars);
            sb.AppendLine("acc_headcol=" + cfg.AccHeadCol);
            sb.AppendLine("acc_neckcol=" + cfg.AccNeckCol);
            sb.AppendLine("acc_facecol=" + cfg.AccFaceCol);
            sb.AppendLine("acc_bodycol=" + cfg.AccBodyCol);
            sb.AppendLine("paint=" + cfg.Paint);
            return sb.ToString();
        }

        // false: không phải file skin
        public bool ImportSkin(string text)
        {
            if (text == null || !text.StartsWith("# Meo Go Phim skin", StringComparison.Ordinal)) return false;
            Func<string, bool> hex = delegate(string v) { if (v.Length != 6) return false; foreach (char ch in v) if (Uri.IsHexDigit(ch) == false) return false; return true; };
            foreach (var raw in text.Split('\n'))
            {
                string line = raw.Trim();
                int i = line.IndexOf('=');
                if (line.StartsWith("#") || i <= 0) continue;
                string k = line.Substring(0, i), v = line.Substring(i + 1).Trim();
                int n; int.TryParse(v, out n);
                switch (k)
                {
                    case "catcol": if (v == "custom" || CatColors.Find(v) != null) cfg.CatCol = v; break;
                    case "mc_fur": if (hex(v)) cfg.CFur = v; break;
                    case "mc_stripe": if (hex(v)) cfg.CStripe = v; break;
                    case "kbstyle": if (v == "custom" || KbStyle.Find(v) != null) cfg.KbStyleId = v; break;
                    case "k_body": if (hex(v)) cfg.KBody = v; break;
                    case "k_cap": if (hex(v)) cfg.KCap = v; break;
                    case "k_accent": if (hex(v)) cfg.KAccent = v; break;
                    case "k_press": if (hex(v)) cfg.KPress = v; break;
                    case "k_mouse": if (hex(v)) cfg.KMouse = v; break;
                    case "k_glow": cfg.KGlow = Math.Max(0, Math.Min(2, n)); break;
                    case "k_texture": cfg.KTexture = Math.Max(0, Math.Min(5, n)); break;
                    case "k_fade": cfg.KFade = n != 0; break;
                    case "c_eyestyle": cfg.CEyeStyle = Math.Max(0, Math.Min(4, n)); break;
                    case "c_shape": cfg.CShape = Math.Max(0, Math.Min(4, n)); break;
                    case "c_ears": cfg.CEars = Math.Max(0, Math.Min(5, n)); break;
                    case "acc_headcol": cfg.AccHeadCol = hex(v) ? v : ""; break;
                    case "acc_neckcol": cfg.AccNeckCol = hex(v) ? v : ""; break;
                    case "acc_facecol": cfg.AccFaceCol = hex(v) ? v : ""; break;
                    case "acc_bodycol": cfg.AccBodyCol = hex(v) ? v : ""; break;
                    case "paint": cfg.Paint = SkinPaint.Format(SkinPaint.Parse(v)); break;
                }
            }
            LookChanged();
            SpawnHeart();
            return true;
        }
    }
}
