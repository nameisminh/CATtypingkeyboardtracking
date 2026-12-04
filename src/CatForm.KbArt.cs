// Cửa sổ mèo: ảnh phủ lên mặt phím (công cụ "Ảnh trên bàn phím"). File ảnh được chép vào thư mục kbart trong dữ liệu.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;

namespace MeoGoPhim
{
    partial class CatForm
    {
        public static string KbArtDir { get { return Path.Combine(Settings.Dir, "kbart"); } }
        Bitmap kbArt; string kbArtName;

        // Ảnh đang dùng (đã thu nhỏ để vẽ nhanh); null = không có ảnh
        public Bitmap KbArtImage
        {
            get
            {
                if (cfg.KArt == "") return null;
                if (kbArt == null || kbArtName != cfg.KArt)
                {
                    if (kbArt != null) kbArt.Dispose();
                    kbArt = LoadArt(Path.Combine(KbArtDir, cfg.KArt));
                    kbArtName = cfg.KArt;
                }
                return kbArt;
            }
        }

        KbStyle WithArt(KbStyle k)
        {
            var art = KbArtImage;
            if (art == null) return k;
            k = k.Clone();
            k.Art = art;
            k.ArtZoom = cfg.KArtZoom / 100f; k.ArtX = cfg.KArtX / 1000f; k.ArtY = cfg.KArtY / 1000f;
            k.ArtAlpha = cfg.KArtAlpha; k.ArtBody = cfg.KArtBody;
            return k;
        }

        // Đọc ảnh, thu nhỏ cạnh dài nhất về 1600 điểm ảnh; null nếu không đọc được
        public static Bitmap LoadArt(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
            try
            {
                using (var fs = File.OpenRead(path))
                using (var src = Image.FromStream(fs))
                {
                    float s = Math.Min(1f, 1600f / Math.Max(src.Width, src.Height));
                    int w = Math.Max(1, (int)(src.Width * s)), h = Math.Max(1, (int)(src.Height * s));
                    var bmp = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                    using (var g = Graphics.FromImage(bmp))
                    {
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        g.DrawImage(src, 0, 0, w, h);
                    }
                    return bmp;
                }
            }
            catch { return null; }
        }

        // Chép ảnh vào thư mục dữ liệu; trả về tên file, null nếu không phải ảnh
        public static string ImportArt(string path)
        {
            using (var test = LoadArt(path)) if (test == null) return null;
            try
            {
                Directory.CreateDirectory(KbArtDir);
                string fn = Path.GetFileName(path), dst = Path.Combine(KbArtDir, fn);
                if (!string.Equals(Path.GetFullPath(path), Path.GetFullPath(dst), StringComparison.OrdinalIgnoreCase))
                {
                    if (File.Exists(dst)) fn = Path.GetFileNameWithoutExtension(fn) + "-" + DateTime.Now.ToString("HHmmss") + Path.GetExtension(fn);
                    File.Copy(path, Path.Combine(KbArtDir, fn), true);
                }
                return fn;
            }
            catch { return null; }
        }

        // file: tên file trong thư mục kbart ("" = bỏ ảnh)
        public void SetKbArt(string file, int zoom, int x, int y, int alpha, bool body)
        {
            cfg.KArt = file ?? "";
            cfg.KArtZoom = Math.Max(50, Math.Min(400, zoom));
            cfg.KArtX = Math.Max(-1000, Math.Min(1000, x)); cfg.KArtY = Math.Max(-1000, Math.Min(1000, y));
            cfg.KArtAlpha = Math.Max(10, Math.Min(100, alpha));
            cfg.KArtBody = body;
            LookChanged();
            if (cfg.KArt != "") Demo();
        }
    }
}
