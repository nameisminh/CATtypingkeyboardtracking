// Ngoại hình: nhân vật từ ảnh PNG của người dùng,
// và 22 mẫu bàn phím + chuột (chỉ mô tả phong cách và màu sắc, không dùng logo hay tên thương hiệu).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;

namespace MeoGoPhim
{
    // ================= Nhân vật từ ảnh PNG của người dùng =================
    static class CharArt
    {
        // Ảnh PNG thu nhỏ vừa khung vuông (icon khay, ô chọn)
        public static Bitmap Thumb(Image img, int size)
        {
            var bmp = new Bitmap(size, size);
            using (var g = Graphics.FromImage(bmp))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                float s = Math.Min(size / (float)img.Width, size / (float)img.Height);
                float w = img.Width * s, h = img.Height * s;
                g.DrawImage(img, (size - w) / 2, (size - h) / 2, w, h);
            }
            return bmp;
        }

        // Đọc ảnh vào bộ nhớ (không khoá file), thu nhỏ nếu quá lớn để vẽ nhanh
        public static Bitmap LoadImage(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
            try
            {
                using (var fs = File.OpenRead(path))
                using (var src = Image.FromStream(fs))
                {
                    float s = Math.Min(1f, 640f / Math.Max(src.Width, src.Height));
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
    }

    // ================= Mèo trắng nhỏ nằm trên bàn phím (khi chưa chọn ảnh PNG) =================
    // Vẽ vector, viền đen dày, mặt ":3", má hồng, 3 sọc xám trên đầu. Toạ độ gốc: mặt quay sang trái,
    // (0, 0) là điểm giữa bụng chạm bàn phím; facing = +1 thì lật sang phải.
    // Màu của mèo: mẫu có sẵn + tuỳ chỉnh (lông, sọc)
    class CatColors
    {
        // Hoạ tiết lông
        public const int PatStripes = 0, PatSolid = 1, PatTabby = 2, PatCalico = 3, PatTuxedo = 4, PatPoint = 5, PatCow = 6, PatSpots = 7, PatTortie = 8;

        public string Id, Name, NameEn;
        public Color Fur, Stripe;
        public int Pattern;              // PatStripes: 3 sọc trên đầu (mặc định)
        public Color Patch, Patch2;      // màu đốm / yếm / mặt nạ
        public Color Eye = Color.Empty;  // màu tròng mắt (Empty = mắt đen tròn)
        public bool Fold, Fluffy;        // tai cụp, lông dài
        public bool SmallEars, Lynx;     // tai nhỏ tròn (Ba Tư), chùm lông nhọn trên chóp tai (lông xù)
        public bool BigEars, Wrinkles;   // tai to (Sphynx, Abyssinian), nếp nhăn trán (mèo không lông)
        Color faceCol = Color.Empty, eyeInkCol = Color.Empty;
        public string DisplayName { get { return L.En ? NameEn : Name; } }
        public bool Dark { get { return Gfx.Lum(Fur) < 0.35f; } }
        static readonly Color Light = Gfx.C("F4E9B8"), InkC = Gfx.C("2A2626");
        // nét miệng, ria: mèo lông tối thì dùng màu sáng cho dễ thấy
        public Color Face { get { return faceCol != Color.Empty ? faceCol : Dark ? Light : InkC; } }
        // nét mắt, lông mày (có thể khác miệng: vd mèo tuxedo mắt nằm trên lông đen, miệng trên yếm trắng)
        public Color EyeInk { get { return eyeInkCol != Color.Empty ? eyeInkCol : Face; } }
        public bool HeadStripes { get { return Pattern == PatStripes || Pattern == PatTabby; } }
        public Color TailFur { get { return Pattern == PatPoint ? Patch : Fur; } }
        public Color PawFur { get { return Pattern == PatTuxedo || (Pattern == PatTabby && Patch != Color.Empty) ? Patch :Pattern == PatPoint ? Gfx.Lerp(Fur, Patch, 0.75f) : Fur; } }

        static CatColors P(string id, string vi, string en, string fur, string stripe, int pat = PatStripes, string patch = null, string patch2 = null,
            string eye = null, bool fold = false, bool fluffy = false, string face = null, string eyeInk = null)
        {
            return new CatColors { Id = id, Name = vi, NameEn = en, Fur = Gfx.C(fur), Stripe = Gfx.C(stripe), Pattern = pat,
                Patch = patch != null ? Gfx.C(patch) : Color.Empty, Patch2 = patch2 != null ? Gfx.C(patch2) : Color.Empty,
                Eye = eye != null ? Gfx.C(eye) : Color.Empty, Fold = fold, Fluffy = fluffy,
                faceCol = face != null ? Gfx.C(face) : Color.Empty, eyeInkCol = eyeInk != null ? Gfx.C(eyeInk) : Color.Empty };
        }

        CatColors With(bool small = false, bool lynx = false, bool big = false, bool wrinkles = false) { SmallEars = small; Lynx = lynx; BigEars = big; Wrinkles = wrinkles; return this; }

        public static readonly CatColors[] All = {
            P("trang",   "Trắng",          "White",           "FFFFFF", "A8A8AE"),
            P("xam",     "Xám",            "Grey",            "C3C8D2", "7E8594"),
            P("cam",     "Cam",            "Orange",          "FFC690", "E58E3F"),
            P("kem",     "Kem",            "Cream",           "F6E6CC", "CFAE80"),
            P("den",     "Mun mắt vàng",   "Black, gold eyes","2E292D", "17141A", PatSolid, eye: "FFCF3A", face: "F3E9E2"),
            P("hong",    "Hồng",           "Pink",            "FFDCE6", "F29BB5"),
            P("muop",    "Mướp",           "Tabby",           "BFB3A2", "5F554A", PatTabby),
            P("cammuop", "Cam mướp",       "Ginger tabby",    "FFC690", "DD7529", PatTabby),
            P("tamthe",  "Tam thể",        "Calico",          "FFFFFF", "A8A8AE", PatCalico, "F2A04E", "3B3539"),
            P("tuxedo",  "Tuxedo",         "Tuxedo",          "2E292D", "17141A", PatTuxedo, "FFFFFF", eye: "9BD35A", face: "2A2626", eyeInk: "F3E9E2"),
            P("xiem",    "Xiêm",           "Siamese",         "F8F0E3", "4E372C", PatPoint, "4E372C", eye: "5EB8F0", face: "F3E9E2"),
            P("bosua",   "Bò sữa",         "Cow cat",         "FFFFFF", "2F2A2D", PatCow, "2F2A2D"),
            P("nga",     "Xanh Nga",       "Russian Blue",    "97A3B6", "6F7A8C", PatSolid, eye: "7CCB6B"),
            P("taicup",  "Tai cụp",        "Scottish Fold",   "D3D7DF", "8A91A0", fold: true),
            P("batu",    "Ba Tư lông dài", "Persian",         "FFFBF5", "E3D3BE", PatSolid, fluffy: true, eye: "F0A04B").With(small: true),
            P("mainecoon","Lông xù nâu",   "Maine Coon",      "B98E62", "6A4A30", PatTabby, "FFF6EA", fluffy: true, eye: "B8C85A").With(lynx: true),
            P("bengal",  "Báo Bengal",     "Bengal",          "EDBB6E", "6B4423", PatSpots, "7A4A26", eye: "9BD35A"),
            P("muopbac", "Mướp bạc",       "Silver tabby",    "D9DCE0", "4A4E55", PatTabby, "FFFFFF", eye: "7CCB6B"),
            P("doimoi",  "Đồi mồi",        "Tortoiseshell",   "3B2E2A", "211A18", PatTortie, "D9822B", "8A5A2B", eye: "FFC23A", face: "F3E9E2"),
            P("camtrang","Cam trắng",      "Orange & white",  "FFB46B", "DD7529", PatTuxedo, "FFFFFF", face: "2A2626"),
            P("xamtrang","Xám trắng",      "Grey & white",    "8E949E", "5F6570", PatTuxedo, "FFFFFF", eye: "F0C24B", face: "2A2626"),
            P("anhlong", "Anh lông ngắn",  "British Shorthair","8E99A8", "6F7A8C", PatSolid, eye: "F0A04B").With(small: true),
            P("ragdoll", "Ragdoll",        "Ragdoll",         "FBF6EE", "8C7A6B", PatPoint, "8C7A6B", eye: "5EB8F0", fluffy: true, face: "2A2626"),
            P("socola",  "Sô-cô-la",       "Havana brown",    "6B4232", "4A2C20", PatSolid, eye: "8FD14F", face: "F3E9E2"),
            P("abyss",   "Abyssinian",     "Abyssinian",      "C98B53", "8A5530", PatSolid, eye: "C9C24A").With(big: true),
            P("sphynx",  "Không lông",     "Sphynx",          "F2D0C4", "D9A99A", PatSolid, eye: "9BD35A").With(big: true, wrinkles: true),
            P("trangxanh","Trắng mắt xanh","White, blue eyes","FFFFFF", "D6D6DC", PatSolid, eye: "6FB7FF"),
            P("bacha",   "Bạc hà",         "Mint",            "C8F0E2", "6CC5A6"),
            P("oaihuong","Oải hương",      "Lavender",        "E2D5FF", "9C82E0"),
        };
        public static CatColors Find(string id) { foreach (var c in All) if (c.Id == id) return c; return null; }
        public static CatColors Custom(string fur, string stripe) { return P("custom", "Tùy chỉnh", "Custom", fur, stripe); }
    }

    // Phụ kiện đeo cho mèo: đồ đội đầu, đồ đeo cổ, kính
    class CatAcc
    {
        public string Head = "", Neck = "", Face = "";
        public Color HeadCol = Color.Empty, NeckCol = Color.Empty, FaceCol = Color.Empty; // Empty = màu gốc
        public string Fx = "";   // hiệu ứng phụ kiện: laplanh, cauvong, phatsang, nhun
        public static readonly string[] FxIds = { "", "laplanh", "cauvong", "phatsang", "nhun" };
        public static string FxName(string id)
        {
            switch (id)
            {
                case "laplanh": return L.T("Lấp lánh", "Sparkle");
                case "cauvong": return L.T("Cầu vồng", "Rainbow");
                case "phatsang": return L.T("Phát sáng", "Glow");
                case "nhun": return L.T("Nhún", "Bounce");
                default: return L.T("Không", "None");
            }
        }
        public string Id(int slot) { return slot == 0 ? Head : slot == 1 ? Neck : Face; }
        public Color Col(int slot) { return slot == 0 ? HeadCol : slot == 1 ? NeckCol : FaceCol; }

        // Màu chính gốc của từng món (để hiện trong ô chọn màu khi chưa đổi)
        public static Color DefaultColor(string id)
        {
            switch (id)
            {
                case "no": return Gfx.C("FF7FA8");
                case "hoa": return Gfx.C("FFD1DC");
                case "vuongmien": case "ngoisao": return Gfx.C("FFC83D");
                case "mulen": return Gfx.C("6C8EF5");
                case "mutiec": return Gfx.C("FF8FB1");
                case "tainghe": return Gfx.C("8C9BFF");
                case "phuthuy": return Gfx.C("6A4BAE");
                case "daubep": return Gfx.C("FFFFFF");
                case "vonghoa": return Gfx.C("FFD1DC");
                case "luoitrai": case "chuong": case "nobuom": case "huychuong": return Gfx.C("E5484D");
                case "kylan": return Gfx.C("FFE89A");
                case "haoquang": return Gfx.C("FFD84A");
                case "bandana": return Gfx.C("4A90E2");
                case "cavat": return Gfx.C("3F5BD6");
                case "khan": return Gfx.C("5BB3A9");
                case "ngoctrai": return Gfx.C("FBF7F0");
                case "kinhtron": return Gfx.C("4A3426");
                case "kinhram": return Gfx.C("1E1A1E");
                case "kinhtim": return Gfx.C("F0476A");
                case "kinh3d": return Gfx.C("FAFAFA");
                case "kinhmot": return Gfx.C("D9A520");
                case "nonla": return Gfx.C("E9D29A");
                case "nguyetque": return Gfx.C("6DBE6A");
                case "buaca": return Gfx.C("FF9F43");
                case "matna": return Gfx.C("E5484D");
                default: return Gfx.C("FFFFFF");
            }
        }
        // Món chưa mở khoá (phần thưởng thành tựu): CatForm gán hàm kiểm tra
        public static Func<string, bool> IsLocked = delegate { return false; };
        public static readonly string[] HeadIds = { "", "no", "hoa", "ngoisao", "vonghoa", "vuongmien", "haoquang", "kylan", "mulen", "luoitrai", "mutiec", "phuthuy", "daubep", "tainghe", "nonla", "nguyetque" };
        public static readonly string[] NeckIds = { "", "chuong", "bandana", "nobuom", "cavat", "khan", "ngoctrai", "huychuong", "buaca" };
        public static readonly string[] FaceIds = { "", "kinhtron", "kinhram", "kinhtim", "kinh3d", "kinhmot", "matna" };
        public static string Name(string id)
        {
            switch (id)
            {
                case "no": return L.T("Nơ hồng", "Pink bow");
                case "hoa": return L.T("Hoa", "Flower");
                case "vuongmien": return L.T("Vương miện", "Crown");
                case "mulen": return L.T("Mũ len", "Beanie");
                case "mutiec": return L.T("Mũ tiệc", "Party hat");
                case "tainghe": return L.T("Tai nghe", "Headphones");
                case "chuong": return L.T("Vòng chuông", "Bell collar");
                case "bandana": return L.T("Khăn bandana", "Bandana");
                case "nobuom": return L.T("Nơ bướm", "Bow tie");
                case "khan": return L.T("Khăn quàng", "Scarf");
                case "kinhtron": return L.T("Kính tròn", "Round glasses");
                case "kinhram": return L.T("Kính râm", "Sunglasses");
                case "kinhtim": return L.T("Kính trái tim", "Heart glasses");
                case "kinh3d": return L.T("Kính 3D", "3D glasses");
                case "kinhmot": return L.T("Kính một mắt", "Monocle");
                case "ngoctrai": return L.T("Vòng ngọc trai", "Pearl necklace");
                case "cavat": return L.T("Cà vạt", "Necktie");
                case "huychuong": return L.T("Huy chương", "Medal");
                case "nonla": return L.T("Nón lá", "Conical hat");
                case "nguyetque": return L.T("Vòng nguyệt quế", "Laurel wreath");
                case "buaca": return L.T("Bùa cá", "Fish charm");
                case "matna": return L.T("Mặt nạ siêu mèo", "Hero mask");
                case "phuthuy": return L.T("Mũ phù thuỷ", "Witch hat");
                case "ngoisao": return L.T("Kẹp ngôi sao", "Star clips");
                case "daubep": return L.T("Mũ đầu bếp", "Chef hat");
                case "vonghoa": return L.T("Vòng hoa", "Flower crown");
                case "luoitrai": return L.T("Mũ lưỡi trai", "Cap");
                case "kylan": return L.T("Sừng kỳ lân", "Unicorn horn");
                case "haoquang": return L.T("Hào quang", "Halo");
                default: return L.T("Không", "None");
            }
        }
    }

    // Đồ theo dịp lễ: chỉ đeo vào ô phụ kiện người dùng để trống, không lưu vào thiết lập
    static class Season
    {
        // Mùng 1 Tết Nguyên đán (âm lịch) các năm tới
        static readonly DateTime[] Tet = {
            new DateTime(2027, 2, 6), new DateTime(2028, 1, 26), new DateTime(2029, 2, 13), new DateTime(2030, 2, 3), new DateTime(2031, 1, 23),
            new DateTime(2032, 2, 11), new DateTime(2033, 1, 31), new DateTime(2034, 2, 19), new DateTime(2035, 2, 8), new DateTime(2036, 1, 28) };

        // "" = không có dịp nào
        public static string Id(DateTime d)
        {
            d = d.Date;
            foreach (var t in Tet) if (d >= t.AddDays(-3) && d <= t.AddDays(5)) return "tet";
            if (d.Month == 12 && d.Day >= 20 && d.Day <= 26) return "noel";
            if ((d.Month == 12 && d.Day == 31) || (d.Month == 1 && d.Day == 1)) return "namomoi";
            if (d.Month == 2 && d.Day == 14) return "valentine";
            if (d.Month == 10 && d.Day >= 29) return "halloween";
            return "";
        }

        public static string Greeting(string id)
        {
            switch (id)
            {
                case "tet": return L.T("Chúc mừng năm mới! Mèo diện đồ Tết rồi nè 🧧", "Happy Lunar New Year! The cat dressed up for Tết 🧧");
                case "noel": return L.T("Giáng sinh vui vẻ! 🎄", "Merry Christmas! 🎄");
                case "namomoi": return L.T("Chúc mừng năm mới! 🎉", "Happy New Year! 🎉");
                case "valentine": return L.T("Valentine vui vẻ! 💕", "Happy Valentine's Day! 💕");
                case "halloween": return L.T("Halloween vui vẻ! 🎃", "Happy Halloween! 🎃");
                default: return "";
            }
        }

        public static void Dress(CatAcc a, string id)
        {
            switch (id)
            {
                case "tet": Put(a, 0, "vonghoa", "FFD24A"); Put(a, 1, "nobuom", "E5484D"); break;      // vòng hoa mai + nơ đỏ
                case "noel": Put(a, 0, "mulen", "E5484D"); Put(a, 1, "khan", "2E8B57"); break;        // mũ len đỏ + khăn xanh
                case "namomoi": Put(a, 0, "mutiec", ""); break;
                case "valentine": Put(a, 2, "kinhtim", ""); break;
                case "halloween": Put(a, 0, "phuthuy", ""); Put(a, 1, "bandana", "F28C28"); break;
            }
        }

        static void Put(CatAcc a, int slot, string item, string hex)
        {
            Color c = hex.Length == 6 ? Gfx.C(hex) : Color.Empty;
            if (slot == 0 && a.Head == "") { a.Head = item; a.HeadCol = c; }
            else if (slot == 1 && a.Neck == "") { a.Neck = item; a.NeckCol = c; }
            else if (slot == 2 && a.Face == "") { a.Face = item; a.FaceCol = c; }
        }
    }

    static class MiniCat
    {
        // Biểu cảm khuôn mặt
        public const int FaceNormal = 0, FaceBlink = 1, FaceHappy = 2, FaceAngry = 3, FaceJudge = 4, FaceSleepy = 5, FaceSleep = 6, FaceExcited = 7,
            FaceSurprised = 8, FaceNervous = 9, FaceLove = 10, FaceDizzy = 11, FaceSmug = 12, FaceWink = 13, FaceCurious = 14, FaceSad = 15,
            FaceLaugh = 16, FaceCry = 17, FaceShy = 18, FaceCool = 19, FaceYawn = 20, FaceFocus = 21, FaceRelax = 22;
        public const int FaceCount = 23;
        public static readonly Color Ink = Gfx.C("2A2626"), Blush = Gfx.C("FFB0C0");
        public const float Line = 3f; // độ dày viền

        // Điểm (cục bộ) → điểm trên màn hình
        public static PointF World(float cx, float cy, int facing, float lx, float ly) { return new PointF(cx - facing * lx, cy + ly); }

        // Gốc đuôi, vị trí đầu (cho tim, Zzz), bàn chân trước (để đặt đúng lên phím)
        public const float FrontPawX = -24f;
        public static PointF Head(float cx, float cy, int facing) { return World(cx, cy, facing, -16, -36); }

        // tailK 0 → 1: đuôi cong sau lưng → vươn dài tới (tx, ty)
        public static void DrawTail(Graphics g, CatColors lk, float cx, float cy, int facing, float tailK, float tx, float ty, float tt)
        {
            float wag = (float)Math.Sin(tt * 2.2) * 3 * (1 - tailK);
            PointF a = World(cx, cy, facing, 30, -9);
            PointF[] idle = { a, World(cx, cy, facing, 44, -8), World(cx, cy, facing, 48 + wag, -24), World(cx, cy, facing, 40 + wag, -32) };
            float rear = -facing; // phía đuôi trên màn hình
            PointF[] far = { a, new PointF(a.X + rear * 22, a.Y - 30), new PointF(tx, ty - 36), new PointF(tx, ty) };
            float k = tailK * tailK * (3 - 2 * tailK);
            var p = new PointF[4];
            for (int i = 0; i < 4; i++) p[i] = new PointF(idle[i].X + (far[i].X - idle[i].X) * k, idle[i].Y + (far[i].Y - idle[i].Y) * k);
            float tw = lk.Fluffy ? 8f : 5.2f; // lông dài: đuôi bông to
            using (var outer = new Pen(Ink, tw + 2 * Line) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            using (var inner = new Pen(lk.TailFur, tw) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                SafeBezier(g, outer, p[0], p[1], p[2], p[3]);
                SafeBezier(g, inner, p[0], p[1], p[2], p[3]);
                if (lk.Pattern == CatColors.PatTabby)
                    using (var ring = new Pen(lk.Stripe, tw) { DashPattern = new[] { 0.55f, 0.75f } }) // khoang đuôi mướp
                        SafeBezier(g, ring, p[0], p[1], p[2], p[3]);
            }
            // chóp đuôi
            using (var tip = new SolidBrush(lk.Stripe)) g.FillEllipse(tip, p[3].X - tw / 2, p[3].Y - tw / 2, tw, tw);
        }

        // walk: pha bước chân (đang chạy), tap: chân trước vừa gõ phím (0 → 1), cover: hai chân che mắt (ô mật khẩu)
        public static void DrawBody(Graphics g, CatColors lk, float cx, float cy, int facing, int face, bool walking, float walk, float tap,
            bool cover, float breath, float lookX, float lookY, float tt = 0, CatAcc acc = null, float reach = 0, float reachX = 0, float reachY = 0, float reachPress = 0)
        {
            var st = g.Save();
            g.TranslateTransform(cx, cy);
            g.ScaleTransform(-facing, 1);

            // tai: cụp xuống khi buồn / sợ / giận, dựng lên khi tò mò, ngạc nhiên
            float earDrop = face == FaceSad || face == FaceNervous || face == FaceCry ? 4f : face == FaceAngry ? 3f : face == FaceShy ? 2f
                          : face == FaceSurprised || face == FaceCurious ? -2f : face == FaceRelax ? 1.5f : 0f;
            var body = new RectangleF(-12, -25 - breath, 46, 27 + breath);
            var head = new RectangleF(-36, -34, 40, 32);
            var hind = new RectangleF(23, -9, 13, 9);
            PointF[] earL = { Gfx.P(-33, -22), Gfx.P(-30 - earDrop * 0.9f, -42 + earDrop), Gfx.P(-18, -31) };
            PointF[] earR = { Gfx.P(-13, -32), Gfx.P(-3 + earDrop * 0.9f, -42 + earDrop), Gfx.P(1, -22) };
            if (lk.Fold)
            {
                // tai cụp: tai nhỏ gập về phía trước
                earL = new[] { Gfx.P(-33, -25), Gfx.P(-35, -34 + earDrop * 0.4f), Gfx.P(-23, -32) };
                earR = new[] { Gfx.P(-9, -32), Gfx.P(3, -34 + earDrop * 0.4f), Gfx.P(1, -25) };
            }
            if (lk.SmallEars && !lk.Fold)
            {
                // tai nhỏ, tròn, nằm thấp (mèo Ba Tư)
                earL = new[] { Gfx.P(-34, -21), Gfx.P(-33.5f - earDrop * 0.6f, -36.5f + earDrop * 0.6f), Gfx.P(-22, -31) };
                earR = new[] { Gfx.P(-10, -31), Gfx.P(1.5f + earDrop * 0.6f, -36.5f + earDrop * 0.6f), Gfx.P(2, -21) };
            }
            if (lk.BigEars && !lk.Fold)
            {
                // tai to, cao, mở rộng (Sphynx, Abyssinian)
                earL = new[] { Gfx.P(-35, -20), Gfx.P(-34 - earDrop, -48 + earDrop), Gfx.P(-17, -31) };
                earR = new[] { Gfx.P(-14, -32), Gfx.P(1 + earDrop, -48 + earDrop), Gfx.P(3, -20) };
            }
            var parts = new List<PointF[]> { earL, earR };
            // lông dài: viền đầu (hai bên má, cằm) và lưng gợn thành từng múi bông như đám mây
            var headPath = lk.Fluffy ? Fluff(head, 18, 2.6f, 0.15f) : EllipsePath(head);
            var bodyPath = lk.Fluffy ? Fluff(body, 20, 2.4f, -1f) : EllipsePath(body);
            using (headPath)
            using (bodyPath)
            using (var ol = new Pen(Ink, 2 * Line) { LineJoin = LineJoin.Round })
            using (var ink = new SolidBrush(Ink))
            using (var fur = new SolidBrush(lk.Fur))
            {
                // viền chung: tô bóng đen rộng hơn cho mọi phần, rồi tô trắng đè lên
                g.DrawPath(ol, bodyPath); g.FillPath(ink, bodyPath);
                g.DrawPath(ol, headPath); g.FillPath(ink, headPath);
                g.DrawEllipse(ol, hind); g.FillEllipse(ink, hind);
                foreach (var pt in parts) { g.DrawPolygon(ol, pt); g.FillPolygon(ink, pt); }
                if (lk.Lynx && !(acc != null && (acc.Head == "mulen" || acc.Head == "daubep"))) // mũ len trùm kín tai thì giấu chùm lông
                    foreach (var ear in parts.GetRange(0, 2))
                    {
                        // chùm lông nhọn trên chóp tai (lông xù)
                        var tip = ear[1];
                        g.FillPolygon(ink, new[] { Gfx.P(tip.X - 2.4f, tip.Y + 3), Gfx.P(tip.X + (tip.X < -16 ? -1.5f : 1.5f), tip.Y - 6), Gfx.P(tip.X + 2.4f, tip.Y + 3) });
                    }
                g.FillPath(fur, bodyPath); g.FillEllipse(fur, hind);
                BodyPattern(g, lk, body, hind);
                if (acc != null) { AccGlow(g, acc, 1, tt); Use(acc, 1, tt); DrawNeckAcc(g, acc.Neck, false); } // vòng cổ nằm sau đầu, chỉ lộ ra ở chỗ cổ
                // đầu nằm trước thân: viền đầu vẽ đè lên thân, rồi tai liền vào đầu
                g.DrawPath(ol, headPath);
                g.FillPath(fur, headPath);
                using (var round = new Pen(lk.Fur, 1f) { LineJoin = LineJoin.Round })
                    foreach (var pt in parts) { g.FillPolygon(fur, pt); g.DrawPolygon(round, pt); }
                HeadPattern(g, lk, head, earL, earR);
                // lòng tai: hồng (mèo lông tối) hoặc lông trắng (mèo lông xù)
                if (!lk.Fold && (lk.Dark || lk.Lynx || lk.BigEars))
                    using (var inner = new SolidBrush(lk.Lynx ? Gfx.A(lk.Patch, 230) : Gfx.A(Blush, 170)))
                        foreach (var ear in new[] { earL, earR })
                        {
                            float mx = (ear[0].X + ear[1].X + ear[2].X) / 3, my = (ear[0].Y + ear[1].Y + ear[2].Y) / 3 + 1.5f;
                            var tri = new PointF[3];
                            for (int i = 0; i < 3; i++) tri[i] = Gfx.P(mx + (ear[i].X - mx) * 0.5f, my + (ear[i].Y - my) * 0.5f);
                            g.FillPolygon(inner, tri);
                        }
                if (lk.Fold)
                    using (var fl = new Pen(Gfx.A(Ink, 150), 1.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    {
                        g.DrawLine(fl, -33, -28.5f, -26, -31); // nếp gập tai
                        g.DrawLine(fl, -6, -31, 1, -28.5f);
                    }
                // đường đùi sau
                using (var thin = new Pen(lk.Dark ? Gfx.Tint(lk.Fur, 0.3f) : Ink, 2f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    g.DrawArc(thin, 15, -18, 16, 18, 190, 110);
            }

            // ba sọc trên đầu
            if (lk.HeadStripes)
                using (var sp = new Pen(lk.Stripe, 2.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    g.DrawLine(sp, -22, -32, -22.5f, -27);
                    g.DrawLine(sp, -17, -33.3f, -17, -28);
                    g.DrawLine(sp, -12, -32, -11.5f, -27);
                }
            if (lk.Wrinkles)
                using (var wp = new Pen(Gfx.A(lk.Stripe, 200), 1.3f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    // nếp nhăn trán của mèo không lông
                    g.DrawArc(wp, -25, -31.5f, 16, 6, 200, 140);
                    g.DrawArc(wp, -23, -29, 12, 5, 200, 140);
                }
            DrawFace(g, lk, face, facing, lookX, lookY, tt);
            if (acc != null)
            {
                AccGlow(g, acc, 2, tt); AccGlow(g, acc, 0, tt);
                Use(acc, 2, tt); DrawFaceAcc(g, acc.Face, tt);
                Use(acc, 0, tt);
                var hs = g.Save();
                if (acc.Fx == "nhun") g.TranslateTransform(0, -(float)Math.Abs(Math.Sin(tt * 4)) * 2f); // mũ nhún nhảy
                DrawHeadAcc(g, acc.Head, tt, lk, earL, earR);
                g.Restore(hs);
            }

            // ô mật khẩu: vòng đuôi lên che kín hai mắt
            if (cover) CoverTail(g, lk, tt);

            // hai chân trước: buông trên mép phím, chạy thì nhấp nhô so le, gõ thì nhấn xuống
            float sw = walking ? (float)Math.Sin(walk * Math.PI * 2) * 2.5f : 0;
            var pawA = new RectangleF(-33 + sw, -6 + tap * 3, 13, 9);
            var pawB = new RectangleF(-18 - sw, -5, 13, 9);
            using (var ol = new Pen(Ink, Line))
            using (var fur = new SolidBrush(lk.PawFur))
            {
                if (reach > 0.01f)
                {
                    float k = reach * reach * (3 - 2 * reach);
                    float lx = -(reachX - cx) * facing, ly = reachY - cy;            // đích, đổi sang toạ độ cục bộ
                    // Chân trước mảnh, mọc từ sau chân kia, đi ngang dưới cằm rồi vòng xuống úp lên chuột:
                    // cùng dáng cong với nét đuôi khi "vươn đuôi", nên nhìn đồng bộ với phần còn lại của mèo.
                    var rest = Gfx.P(pawA.X + pawA.Width / 2, pawA.Y + pawA.Height / 2);
                    var root = Gfx.P(-14, 2);                                          // khuất sau chân kia
                    var end = Gfx.P(rest.X + (lx - rest.X) * k, rest.Y + (ly - rest.Y) * k + 1.2f * reachPress * k); // bấm chuột: nhún xuống
                    var c1 = Gfx.P(root.X - 4 * k, root.Y - 1 * k);                    // đi ngang dưới cằm, không vồng qua mặt
                    var c2 = Gfx.P(end.X + 1.5f * k, end.Y - 6 * k);                   // rồi cong xuống, úp lên chuột
                    float lw = 6.5f, pw0 = 11.5f, ph0 = 9;                             // chân ngắn thì to tròn hơn cho cân
                    // bóng mờ trên chuột, dưới bàn chân
                    if (k > 0.6f)
                        using (var sh = new SolidBrush(Color.FromArgb((int)(55 * (k - 0.6f) / 0.4f), 0x2A, 0x26, 0x26)))
                            g.FillEllipse(sh, end.X - 6f, end.Y + 3f, 12, 4f);
                    float pw = pw0 + 1.6f * reachPress, ph = ph0 - 1.6f * reachPress;   // bàn chân, bấm thì bẹt ra
                    var pad = new RectangleF(end.X - pw / 2, end.Y - ph / 2, pw, ph);
                    // viền đen cho cả chân + bàn chân trước, rồi tô lông đè lên: liền một khối, không có đường nối
                    using (var legOut = new Pen(Ink, lw + 2 * Line) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    using (var leg = new Pen(lk.PawFur, lw) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    using (var padOut = new Pen(Ink, 2 * Line))
                    {
                        SafeBezier(g, legOut, root, c1, c2, end);
                        g.DrawEllipse(padOut, pad);
                        SafeBezier(g, leg, root, c1, c2, end);
                        g.FillEllipse(fur, pad);
                    }
                    // mèo mướp / có sọc: hai vằn ngang trên chân, khớp với sọc trên đầu
                    if (lk.HeadStripes && k > 0.4f)
                        using (var sp = new Pen(Gfx.A(lk.Stripe, (int)(255 * Math.Min(1f, (k - 0.4f) * 3))), 2.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                            foreach (float u in new[] { 0.35f, 0.6f })
                            {
                                PointF a = Bez(root, c1, c2, end, u), b = Bez(root, c1, c2, end, u + 0.02f);
                                float dx = b.X - a.X, dy = b.Y - a.Y, dl = (float)Math.Sqrt(dx * dx + dy * dy) + 0.001f;
                                float nx = -dy / dl * (lw / 2 - 0.6f), ny = dx / dl * (lw / 2 - 0.6f);
                                g.DrawLine(sp, a.X + nx, a.Y + ny, a.X - nx * 0.2f, a.Y - ny * 0.2f);
                            }
                    // bấm chuột: lộ ba đệm thịt hồng ở mép bàn chân
                    if (reachPress > 0.05f && k > 0.6f)
                        using (var bean = new SolidBrush(Gfx.A(Blush, (int)(230 * reachPress))))
                            for (int i = -1; i <= 1; i++)
                                g.FillEllipse(bean, end.X + i * 3.1f - 1.3f, end.Y + ph / 2 - 3.4f - (i == 0 ? 0.6f : 0), 2.6f, 2.2f);
                    g.FillEllipse(fur, pawB); g.DrawEllipse(ol, pawB);                 // chân kia vẫn nằm trên phím
                    using (var toe = new Pen(Gfx.A(Ink, 150), 1.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        for (int i = -1; i <= 1; i += 2) g.DrawLine(toe, end.X + i * 2.2f, end.Y + ph / 2 - 0.5f, end.X + i * 2.2f, end.Y + ph / 2 - 2.7f);
                }
                else
                    foreach (var p in new[] { pawB, pawA })
                    {
                        g.FillEllipse(fur, p);
                        g.DrawEllipse(ol, p);
                    }
            }
            if (acc != null)
            {
                Use(acc, 1, tt);
                var ns = g.Save();
                if (acc.Fx == "nhun")
                {
                    // mặt dây đung đưa quanh chỗ treo
                    var h = NeckAt(38);
                    g.TranslateTransform(h.X, h.Y); g.RotateTransform((float)Math.Sin(tt * 4) * 9f); g.TranslateTransform(-h.X, -h.Y);
                }
                DrawNeckAcc(g, acc.Neck, true); // mặt dây (chuông, nơ…) ở chỗ cổ, giữa đầu và thân
                g.Restore(ns);
                tone = Color.Empty;
                for (int s = 0; s < 3; s++) AccSparkle(g, acc, s, tt);
            }
            g.Restore(st);

            if (!cover) DrawMark(g, face, cx, cy, facing, tt);
        }

        // GDI+ ném "Out of memory" khi đường cong suy biến (các điểm gần trùng nhau, hoặc toạ độ NaN/vô cực),
        // nhất là với bút to đầu tròn. Đường quá ngắn thì vẽ một chấm tròn thay thế; lỗi còn sót thì bỏ qua nét này.
        static void SafeBezier(Graphics g, Pen pen, PointF a, PointF b, PointF c, PointF d)
        {
            foreach (var p in new[] { a, b, c, d })
                if (float.IsNaN(p.X) || float.IsNaN(p.Y) || float.IsInfinity(p.X) || float.IsInfinity(p.Y)) return;
            float len = Dist(a, b) + Dist(b, c) + Dist(c, d);
            try
            {
                if (len < 0.5f)
                {
                    using (var br = new SolidBrush(pen.Color))
                        g.FillEllipse(br, a.X - pen.Width / 2, a.Y - pen.Width / 2, pen.Width, pen.Width);
                    return;
                }
                g.DrawBezier(pen, a, b, c, d);
            }
            catch (OutOfMemoryException) { }
            catch (System.Runtime.InteropServices.ExternalException) { }
        }
        static float Dist(PointF a, PointF b) { float dx = a.X - b.X, dy = a.Y - b.Y; return (float)Math.Sqrt(dx * dx + dy * dy); }

        // Điểm trên đường cong Bézier bậc ba tại u (0 → 1)
        static PointF Bez(PointF p0, PointF p1, PointF p2, PointF p3, float u)
        {
            float v = 1 - u, a = v * v * v, b = 3 * v * v * u, c = 3 * v * u * u, d = u * u * u;
            return new PointF(a * p0.X + b * p1.X + c * p2.X + d * p3.X, a * p0.Y + b * p1.Y + c * p2.Y + d * p3.Y);
        }

        static GraphicsPath EllipsePath(RectangleF r) { var p = new GraphicsPath(); p.AddEllipse(r); return p; }

        // Đuôi vòng từ lưng qua đỉnh đầu rồi vắt ngang che hai mắt (toạ độ cục bộ)
        static void CoverTail(Graphics g, CatColors lk, float tt)
        {
            float sway = (float)Math.Sin(tt * 2) * 0.6f;
            float tw = lk.Fluffy ? 8.5f : 6.5f;
            using (var path = new GraphicsPath())
            {
                path.AddBezier(Gfx.P(30, -14), Gfx.P(38, -46), Gfx.P(6, -40), Gfx.P(-6, -22.5f + sway));
                path.AddBezier(Gfx.P(-6, -22.5f + sway), Gfx.P(-14, -17.5f), Gfx.P(-30, -17 + sway), Gfx.P(-41, -20 + sway));
                using (var outer = new Pen(Ink, tw + 2 * Line) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                using (var inner = new Pen(lk.TailFur, tw) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                {
                    g.DrawPath(outer, path);
                    g.DrawPath(inner, path);
                    if (lk.Pattern == CatColors.PatTabby)
                        using (var ring = new Pen(lk.Stripe, tw) { DashPattern = new[] { 0.55f, 0.75f } }) g.DrawPath(ring, path);
                }
            }
            using (var tip = new SolidBrush(lk.Stripe)) g.FillEllipse(tip, -41 - tw / 2, -20 + sway - tw / 2, tw, tw);
        }

        // Hình elip có mép gợn múi tròn (lông xù). side > 0: gợn ở nửa dưới (má, cằm), side < 0: gợn ở nửa trên (lưng)
        static GraphicsPath Fluff(RectangleF r, int bumps, float depth, float side)
        {
            float cx = r.X + r.Width / 2, cy = r.Y + r.Height / 2, rx = r.Width / 2, ry = r.Height / 2;
            const int N = 180;
            var pts = new PointF[N];
            for (int i = 0; i < N; i++)
            {
                double a = i * Math.PI * 2 / N;
                double s = Math.Sin(a);
                // trọng số: chỉ gợn ở phía cần xù, mép trên đầu (chỗ tai) và đáy thân (chạm bàn phím) giữ trơn
                double w = side > 0 ? Gfx.Clamp((float)(s + side) / 0.6f, 0, 1) : Gfx.Clamp((float)(-s - 0.05) / 0.5f, 0, 1);
                double bump = depth * w * Math.Sqrt(Math.Abs(Math.Sin(bumps * a / 2)));
                pts[i] = new PointF(cx + (float)((rx + bump) * Math.Cos(a)), cy + (float)((ry + bump) * s));
            }
            var p = new GraphicsPath();
            p.AddPolygon(pts);
            return p;
        }
        // ---------- Phụ kiện (toạ độ cục bộ: mặt quay sang trái, đầu tâm (-16, -18)) ----------
        // Màu đang dùng cho món đang vẽ (Empty = màu gốc). M: màu chính, M2: màu phụ (đậm hơn màu chính).
        static Color tone = Color.Empty;
        static Color M(string hex) { return tone.IsEmpty ? Gfx.C(hex) : tone; }
        static Color M2(string baseHex, string hex, float f) { return tone.IsEmpty ? Gfx.C(hex) : Gfx.Shade(tone, f); }
        static void Use(CatAcc acc, int slot, float tt)
        {
            if (acc.Fx == "cauvong")
            {
                float h = (tt * 0.12f + slot * 0.33f) % 1f; if (h < 0) h += 1;
                tone = Gfx.Hsv(h, 0.55f, 1f);
            }
            else tone = acc.Col(slot);
        }

        // Chỗ đặt hiệu ứng cho từng món: 0 mũ (đỉnh đầu), 1 cổ (chỗ treo), 2 kính (hai mắt)
        static PointF AccAnchor(int slot) { return slot == 0 ? Gfx.P(-16, -40) : slot == 1 ? NeckAt(38) : Gfx.P(-17, -19); }
        static readonly float[] AccRadius = { 17, 10, 14 };
        static readonly PointF[][] SparkAt = {
            new[] { Gfx.P(-13, -5), Gfx.P(12, -7), Gfx.P(0, -13), Gfx.P(-6, 3) },
            new[] { Gfx.P(7, -3), Gfx.P(-5, 6), Gfx.P(9, 9), Gfx.P(1, -7) },
            new[] { Gfx.P(-12, -4), Gfx.P(12, -4), Gfx.P(0, 6), Gfx.P(-4, -7) },
        };

        static Color AccMain(CatAcc acc, int slot)
        {
            var c = acc.Col(slot);
            return c.IsEmpty ? CatAcc.DefaultColor(acc.Id(slot)) : c;
        }

        // Phát sáng: quầng sáng mềm, nhịp thở chậm, vẽ sau lưng món đồ
        static void AccGlow(Graphics g, CatAcc acc, int slot, float tt)
        {
            if (acc.Fx != "phatsang" || acc.Id(slot) == "") return;
            var c = Gfx.Lerp(AccMain(acc, slot), Gfx.C("FFF3B0"), 0.35f);
            float pulse = 0.7f + 0.3f * (float)Math.Sin(tt * 3 + slot * 2);
            var a = AccAnchor(slot); float r = AccRadius[slot] * (1.25f + 0.15f * pulse);
            using (var path = new GraphicsPath())
            {
                path.AddEllipse(a.X - r, a.Y - r * 0.85f, 2 * r, 1.7f * r);
                using (var b = new PathGradientBrush(path)
                {
                    CenterColor = Gfx.A(c, (int)((slot == 2 ? 140 : 220) * pulse)),
                    SurroundColors = new[] { Gfx.A(c, 0) },
                })
                    g.FillPath(b, path);
            }
        }

        // Lấp lánh: vài ngôi sao 4 cánh lần lượt loé lên quanh món đồ
        static void AccSparkle(Graphics g, CatAcc acc, int slot, float tt)
        {
            if (acc.Fx != "laplanh" || acc.Id(slot) == "") return;
            var a = AccAnchor(slot);
            var pts = SparkAt[slot];
            for (int i = 0; i < pts.Length; i++)
            {
                float k = (float)Math.Sin(tt * 2.6f + i * 1.7f + slot * 1.1f);
                if (tt == 0) k = i % 2 == 0 ? 0.9f : 0.5f; // ảnh tĩnh (ô chọn): vẫn thấy sao
                if (k <= 0.05f) continue;
                float x = a.X + pts[i].X, y = a.Y + pts[i].Y, r = 2f + 2.6f * k;
                Star(g, Gfx.A(Gfx.C("FFB800"), (int)(120 + 135 * k)), x, y, r, r * 0.3f, 0, 4);
                Star(g, Gfx.A(Color.White, (int)(255 * k)), x, y, r * 0.55f, r * 0.18f, 0, 4);
            }
        }
        static void Outline(Graphics g, GraphicsPath path, Color fill, float w = 1.6f)
        {
            using (var b = new SolidBrush(fill)) g.FillPath(b, path);
            using (var p = new Pen(Ink, w) { LineJoin = LineJoin.Round }) g.DrawPath(p, path);
        }
        static void Poly(Graphics g, Color fill, params PointF[] pts)
        {
            using (var path = new GraphicsPath()) { path.AddPolygon(pts); Outline(g, path, fill); }
        }
        static void Dot(Graphics g, Color fill, float x, float y, float r, float w = 1.3f)
        {
            using (var path = new GraphicsPath()) { path.AddEllipse(x - r, y - r, 2 * r, 2 * r); Outline(g, path, fill, w); }
        }

        // Đồ đeo cổ. Mèo nằm nghiêng nên cổ là chỗ giữa đầu và thân (phía sau đầu, bên phải trong toạ độ cục bộ).
        // front = false: vòng cổ vẽ TRƯỚC đầu, đầu che bớt, chỉ lộ một khúc ở chỗ cổ.
        // front = true: mặt dây (chuông, nơ, khăn…) vẽ sau cùng, treo đúng chỗ vòng lộ ra.
        static readonly RectangleF NeckArc = new RectangleF(-40, -39.5f, 49, 42); // to hơn đầu một chút để vòng thò ra ngoài viền đầu
        static PointF NeckAt(float deg)
        {
            double r = deg * Math.PI / 180;
            return Gfx.P(NeckArc.X + NeckArc.Width / 2 + (float)Math.Cos(r) * NeckArc.Width / 2,
                         NeckArc.Y + NeckArc.Height / 2 + (float)Math.Sin(r) * NeckArc.Height / 2);
        }

        static void DrawNeckAcc(Graphics g, string id, bool front)
        {
            if (id == "") return;
            var hang = NeckAt(38); // chỗ treo mặt dây
            if (!front)
            {
                switch (id)
                {
                    case "chuong": Band(g, M("E5484D"), 3.4f); break;
                    case "bandana": Band(g, M2("4A90E2", "3F7FD6", 0.85f), 3.4f); break;
                    case "nobuom": Band(g, Gfx.C("FAFAFA"), 3f); break;
                    case "cavat": Band(g, Gfx.C("FAFAFA"), 3f); break;
                    case "khan": Band(g, M("5BB3A9"), 6.5f); break;
                    case "huychuong": Band(g, M2("E5484D", "3F7FD6", 0.75f), 2.6f); break;
                case "buaca": Band(g, Gfx.C("E5484D"), 1.8f); break;
                    case "ngoctrai":
                        for (int a = -6; a <= 66; a += 7)
                        {
                            var q = NeckAt(a);
                            Dot(g, M("FBF7F0"), q.X, q.Y, 2f, 1f);
                        }
                        break;
                }
                return;
            }
            float x = hang.X, y = hang.Y;
            switch (id)
            {
                case "chuong":
                    Dot(g, Gfx.C("FFC83D"), x + 0.6f, y + 2.6f, 3.8f, 1.5f);
                    using (var p = new Pen(Ink, 1.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    {
                        g.DrawLine(p, x - 3, y + 2.4f, x + 4.2f, y + 2.4f);
                        g.DrawLine(p, x + 0.6f, y + 3.8f, x + 0.6f, y + 5.8f);
                    }
                    using (var hl = new SolidBrush(Color.FromArgb(230, 255, 255, 255))) g.FillEllipse(hl, x - 1.8f, y - 0.4f, 1.9f, 1.6f);
                    break;
                case "bandana":
                {
                    // khăn tam giác buông xuống từ vòng cổ
                    var a = NeckAt(20); var b = NeckAt(56);
                    using (var path = new GraphicsPath())
                    {
                        path.AddPolygon(new[] { a, b, Gfx.P(x + 5, y + 7.5f) });
                        Outline(g, path, M("4A90E2"));
                    }
                    using (var w = new SolidBrush(Color.White))
                        foreach (var d in new[] { Gfx.P(x + 1.5f, y - 1), Gfx.P(x + 4.2f, y + 3.2f), Gfx.P(x + 0.8f, y + 3.6f), Gfx.P(x + 4.8f, y - 2.6f) })
                            g.FillEllipse(w, d.X - 0.9f, d.Y - 0.9f, 1.8f, 1.8f);
                    break;
                }
                case "nobuom":
                    Poly(g, M("E5484D"), hang, Gfx.P(x - 5.5f, y - 5), Gfx.P(x - 6, y + 3.5f));
                    Poly(g, M("E5484D"), hang, Gfx.P(x + 5.5f, y - 3.5f), Gfx.P(x + 5, y + 5));
                    Dot(g, M2("E5484D", "C23338", 0.8f), x, y, 2f, 1.2f);
                    break;
                case "cavat":
                    Poly(g, M("3F5BD6"), Gfx.P(x - 2.2f, y - 1.6f), Gfx.P(x + 2.2f, y - 1.6f), Gfx.P(x + 1.6f, y + 1.4f), Gfx.P(x - 1.2f, y + 1.4f));
                    Poly(g, M("3F5BD6"), Gfx.P(x - 1.2f, y + 1.4f), Gfx.P(x + 1.6f, y + 1.4f), Gfx.P(x + 4.4f, y + 8), Gfx.P(x + 1.8f, y + 11.2f), Gfx.P(x - 1.2f, y + 8.6f));
                    using (var s = new Pen(Gfx.C("FFC83D"), 1.1f)) { g.DrawLine(s, x - 0.6f, y + 4.4f, x + 2.8f, y + 3.4f); g.DrawLine(s, x - 0.6f, y + 7.6f, x + 3.8f, y + 6.6f); }
                    break;
                case "khan":
                    // đuôi khăn buông xuống, sọc trắng
                    using (var path = new GraphicsPath())
                    {
                        path.AddPolygon(new[] { Gfx.P(x - 3, y - 2), Gfx.P(x + 3.5f, y - 3), Gfx.P(x + 6.5f, y + 9), Gfx.P(x, y + 10) });
                        Outline(g, path, M("5BB3A9"));
                    }
                    using (var s = new Pen(Gfx.C("F5F0E6"), 1.6f))
                    {
                        g.DrawLine(s, x - 1.6f, y + 2.5f, x + 4.6f, y + 1.5f);
                        g.DrawLine(s, x - 0.8f, y + 6.2f, x + 5.6f, y + 5.2f);
                    }
                    break;
                case "buaca":
                {
                    // chú cá nhỏ treo dưới cổ: thân bầu dục, đuôi tam giác, mắt chấm
                    var col = M("FF9F43");
                    using (var path = new GraphicsPath())
                    {
                        path.AddEllipse(x - 4.2f, y + 2.2f, 8.4f, 5.4f);
                        Outline(g, path, col);
                    }
                    Poly(g, col, Gfx.P(x + 3.4f, y + 4.9f), Gfx.P(x + 7.4f, y + 2.2f), Gfx.P(x + 7.4f, y + 7.6f));
                    using (var e = new SolidBrush(Ink)) g.FillEllipse(e, x - 2.6f, y + 3.8f, 1.5f, 1.5f);
                    using (var s = new Pen(Gfx.A(Gfx.Shade(col, 0.7f), 220), 0.9f)) g.DrawArc(s, x - 1.2f, y + 2.6f, 3.4f, 4.6f, 300, 120);
                    break;
                }
                case "huychuong":
                    Poly(g, M("E5484D"), Gfx.P(x - 3, y - 1), Gfx.P(x, y - 1.5f), Gfx.P(x + 2.5f, y + 4), Gfx.P(x, y + 4.6f));
                    Dot(g, Gfx.C("FFC83D"), x + 1.6f, y + 7.4f, 4.2f, 1.5f);
                    Star(g, Gfx.C("FFE89A"), x + 1.6f, y + 7.5f, 2.6f, 1.1f, 0);
                    break;
            }
        }

        // Vòng cổ: cung bao quanh phía sau-dưới đầu, viền đen
        static void Band(Graphics g, Color col, float w)
        {
            using (var o = new Pen(Ink, w + 2.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            using (var c = new Pen(col, w) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                g.DrawArc(o, NeckArc, -8, 74);
                g.DrawArc(c, NeckArc, -8, 74);
            }
        }

        static void DrawFaceAcc(Graphics g, string id, float tt)
        {
            float[] xs = { -25.5f, -8.5f };
            switch (id)
            {
                case "kinhtron":
                    using (var lens = new SolidBrush(Color.FromArgb(70, 190, 225, 255)))
                    using (var p = new Pen(M("4A3426"), 1.7f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    using (var sh = new Pen(Color.FromArgb(210, 255, 255, 255), 1f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    {
                        foreach (float x in xs)
                        {
                            g.FillEllipse(lens, x - 4.9f, -22.9f, 9.8f, 9.8f);
                            g.DrawEllipse(p, x - 4.9f, -22.9f, 9.8f, 9.8f);
                            g.DrawArc(sh, x - 3.4f, -21.4f, 6.8f, 6.8f, 200, 50); // ánh sáng trên mắt kính
                        }
                        g.DrawArc(p, -21, -20.6f, 10, 4, 200, 140);            // cầu kính
                        g.DrawLine(p, -30.4f, -19.5f, -35.4f, -20.6f);         // gọng hai bên
                        g.DrawLine(p, -3.6f, -19.5f, 3.4f, -20.6f);
                    }
                    break;
                case "kinhram":
                    using (var b = new SolidBrush(M("1E1A1E")))
                    using (var p = new Pen(M("1E1A1E"), 1.6f))
                    using (var hl = new Pen(Color.FromArgb(200, 255, 255, 255), 1.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    {
                        foreach (float x in xs)
                        {
                            using (var path = Gfx.RR(x - 6.2f, -22.5f, 12.4f, 8.6f, 4f)) g.FillPath(b, path);
                            g.DrawLine(hl, x - 3.8f, -20.4f, x - 1.6f, -20.4f);
                        }
                        g.DrawLine(p, -19.5f, -20.5f, -14.5f, -20.5f);
                    }
                    break;
                case "kinhtim":
                    foreach (float x in xs)
                        using (var path = new GraphicsPath())
                        {
                            float r = 5.4f, y = -18.6f;
                            path.AddBezier(x, y + r, x - r * 1.6f, y, x - r * 1.1f, y - r * 1.2f, x, y - r * 0.4f);
                            path.AddBezier(x, y - r * 0.4f, x + r * 1.1f, y - r * 1.2f, x + r * 1.6f, y, x, y + r);
                            using (var f = new SolidBrush(Gfx.A(Gfx.Tint(M("F0476A"), 0.35f), 130))) g.FillPath(f, path);
                            using (var p = new Pen(M("F0476A"), 1.6f) { LineJoin = LineJoin.Round }) g.DrawPath(p, path);
                        }
                    using (var p = new Pen(M("F0476A"), 1.4f)) g.DrawLine(p, -19.8f, -21f, -14.2f, -21f);
                    break;
                case "kinh3d":
                {
                    Color[] tint = { Color.FromArgb(150, 255, 70, 80), Color.FromArgb(150, 60, 150, 255) };
                    using (var frame = Gfx.RR(-32, -23.5f, 30, 10, 2.5f))
                    {
                        using (var w = new SolidBrush(M("FAFAFA"))) g.FillPath(w, frame);
                        using (var p = new Pen(Ink, 1.4f)) g.DrawPath(p, frame);
                    }
                    for (int i = 0; i < 2; i++)
                        using (var b = new SolidBrush(tint[i])) using (var lens = Gfx.RR(xs[i] - 4.8f, -22, 9.6f, 7, 1.8f)) g.FillPath(b, lens);
                    break;
                }
                case "matna":
                {
                    // mặt nạ siêu anh hùng: dải vải ngang mắt, khoét hai lỗ cho mắt nhìn ra, hai đuôi buộc phía sau
                    var col = M("E5484D");
                    using (var path = new GraphicsPath { FillMode = FillMode.Alternate })
                    {
                        path.AddPath(Gfx.RR(-34, -24.5f, 36, 10.5f, 5f), false);
                        foreach (float x in xs) path.AddEllipse(x - 3.9f, -22.4f, 7.8f, 6.6f);
                        using (var b = new SolidBrush(col)) g.FillPath(b, path);
                        using (var p = new Pen(Ink, 1.3f) { LineJoin = LineJoin.Round }) g.DrawPath(p, path);
                    }
                    using (var tail = new Pen(col, 2.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    {
                        g.DrawLine(tail, 2, -20, 7.5f, -24 + (float)Math.Sin(tt * 5) * 1.2f);
                        g.DrawLine(tail, 2, -18.5f, 8, -17 + (float)Math.Sin(tt * 5 + 1) * 1.2f);
                    }
                    using (var hl = new Pen(Color.FromArgb(150, 255, 255, 255), 1f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawLine(hl, -31, -22.4f, -27, -23.4f);
                    break;
                }
                case "kinhmot":
                {
                    // kính một mắt kiểu quý ông, có dây xích
                    float x = xs[1];
                    using (var lens = new SolidBrush(Color.FromArgb(70, 190, 225, 255))) g.FillEllipse(lens, x - 5.2f, -23.2f, 10.4f, 10.4f);
                    using (var p = new Pen(M("D9A520"), 1.8f)) g.DrawEllipse(p, x - 5.2f, -23.2f, 10.4f, 10.4f);
                    using (var ch = new Pen(M("D9A520"), 0.9f) { DashPattern = new[] { 1.4f, 1f } })
                        g.DrawBezier(ch, x + 4.4f, -15.5f, x + 6, -9, x + 4, -6, x + 8, -3);
                    break;
                }
            }
        }

        static void DrawHeadAcc(Graphics g, string id, float tt, CatColors lk, PointF[] earL, PointF[] earR)
        {
            switch (id)
            {
                case "no":
                {
                    var k = Gfx.P(-5.5f, -33.5f);
                    Poly(g, M("FF7FA8"), k, Gfx.P(k.X - 6.5f, k.Y - 5.5f), Gfx.P(k.X - 6.5f, k.Y + 4.5f));
                    Poly(g, M("FF7FA8"), k, Gfx.P(k.X + 6.5f, k.Y - 5.5f), Gfx.P(k.X + 6.5f, k.Y + 4.5f));
                    Dot(g, M2("FF7FA8", "F2558A", 0.85f), k.X, k.Y, 2.2f);
                    break;
                }
                case "hoa":
                    Flower(g, Gfx.P(-28.5f, -34), 3.2f, M("FFD1DC"));
                    break;
                case "vuongmien":
                    Poly(g, M("FFC83D"), Gfx.P(-24, -32.5f), Gfx.P(-25, -40), Gfx.P(-20.5f, -36.5f), Gfx.P(-16, -43.5f),
                        Gfx.P(-11.5f, -36.5f), Gfx.P(-7, -40), Gfx.P(-8, -32.5f));
                    Dot(g, Gfx.C("E5484D"), -16, -35.8f, 1.5f, 1f);
                    Dot(g, Gfx.C("6EC6FF"), -21.3f, -34.6f, 1.1f, 0.9f);
                    Dot(g, Gfx.C("6EC6FF"), -10.7f, -34.6f, 1.1f, 0.9f);
                    break;
                case "mulen":
                {
                    // mũ len kéo sụp tới trán, trùm kín tai thật, có hai tai mèo đan nhô lên
                    var knit = M("6C8EF5");
                    var shapes = new List<GraphicsPath>();
                    var dome = new GraphicsPath(); dome.AddArc(-37, -49, 42, 46, 180, 180); dome.CloseFigure(); shapes.Add(dome);
                    foreach (var ear in new[] { earL, earR })
                    {
                        float mx = (ear[0].X + ear[1].X + ear[2].X) / 3, my = (ear[0].Y + ear[1].Y + ear[2].Y) / 3;
                        var tri = new PointF[3];
                        for (int i = 0; i < 3; i++) tri[i] = Gfx.P(mx + (ear[i].X - mx) * 1.15f, my + (ear[i].Y - my) * 1.15f - 4.5f);
                        var ep = new GraphicsPath(); ep.AddPolygon(tri); shapes.Add(ep);
                    }
                    using (var ol = new Pen(Ink, 3.2f) { LineJoin = LineJoin.Round })
                        foreach (var sp in shapes) g.DrawPath(ol, sp);
                    using (var reg = new Region(shapes[0]))
                    {
                        for (int i = 1; i < shapes.Count; i++) reg.Union(shapes[i]);
                        using (var b = new SolidBrush(knit)) g.FillRegion(b, reg);
                        var st = g.Save();
                        g.SetClip(reg, CombineMode.Intersect);
                        using (var rib = new Pen(Gfx.A(M2("6C8EF5", "4E6FD8", 0.78f), 210), 1.1f))
                            for (float x = -38; x <= 6; x += 3.6f) g.DrawLine(rib, x, -54, x + 0.6f, -27);
                        g.Restore(st);
                    }
                    foreach (var sp in shapes) sp.Dispose();
                    // vành gập: ôm ngang trán, ngay trên mắt
                    using (var band = Gfx.RR(-38, -31, 44, 7.5f, 3.7f)) Outline(g, band, Gfx.C("F2F2F2"));
                    using (var rib = new Pen(Gfx.C("C9CED8"), 1f))
                        for (float x = -35; x <= 3; x += 3) g.DrawLine(rib, x, -29.6f, x, -25);
                    Dot(g, Color.White, -16, -49, 3.8f);
                    break;
                }
                case "mutiec":
                {
                    var a = Gfx.P(-23, -33); var b2 = Gfx.P(-9.5f, -33.5f); var tip = Gfx.P(-13, -51);
                    using (var path = new GraphicsPath())
                    {
                        path.AddPolygon(new[] { a, tip, b2 });
                        using (var f = new SolidBrush(M("FF8FB1"))) g.FillPath(f, path);
                        var st = g.Save();
                        g.SetClip(path, CombineMode.Intersect);
                        using (var s = new Pen(Gfx.C("FFE066"), 2.2f))
                            for (int i = 0; i < 4; i++) g.DrawLine(s, -26, -36 - i * 4.5f, -6, -40 - i * 4.5f);
                        g.Restore(st);
                        using (var p = new Pen(Ink, 1.6f) { LineJoin = LineJoin.Round }) g.DrawPath(p, path);
                    }
                    Dot(g, Gfx.C("6EC6FF"), tip.X, tip.Y, 2.6f);
                    break;
                }
                case "tainghe":
                {
                    // vòng đeo vắt qua đỉnh đầu, nằm SAU hai tai; hai chụp tai nhỏ áp vào hai bên đầu
                    var col = M("8C9BFF");
                    // tâm (-16, -22); đỉnh thấp hơn chóp tai một chút, nhưng tai cụp / tai nhỏ thì vòng ôm sát đỉnh đầu
                    float top = Math.Max(-41f, Math.Min(earL[1].Y, earR[1].Y) - 2f);
                    var r = new RectangleF(-38, top, 44, 2 * (-22 - top));
                    using (var o = new Pen(Ink, 5.6f))
                    using (var c = new Pen(col, 2.8f))
                    {
                        g.DrawArc(o, r, 180, 180);
                        g.DrawArc(c, r, 180, 180);
                    }
                    EarsOver(g, lk, earL, earR);
                    foreach (float cx in new[] { -38f, 6f })
                    {
                        using (var cup = Gfx.RR(cx - 4.2f, -29.5f, 8.4f, 13, 4.2f)) Outline(g, cup, col);
                        using (var pad = Gfx.RR(cx - 1.8f, -27, 3.6f, 8, 1.8f))
                        using (var b = new SolidBrush(M2("8C9BFF", "6876E8", 0.78f))) g.FillPath(b, pad);
                    }
                    break;
                }
                case "phuthuy":
                {
                    using (var brim = new GraphicsPath()) { brim.AddEllipse(-38, -38.5f, 44, 8); Outline(g, brim, M2("6A4BAE", "5B3E96", 0.85f)); }
                    using (var cone = new GraphicsPath())
                    {
                        cone.AddBezier(-28, -35, -24, -44, -19, -52, -8, -57);   // chóp hơi gập
                        cone.AddBezier(-8, -57, -12, -50, -9, -42, -4, -35);
                        cone.CloseFigure();
                        Outline(g, cone, M("6A4BAE"));
                    }
                    using (var band = new SolidBrush(Gfx.C("FFC83D"))) g.FillRectangle(band, -26.5f, -38.5f, 21, 3.4f);
                    using (var p = new Pen(Ink, 1.2f)) g.DrawRectangle(p, -26.5f, -38.5f, 21, 3.4f);
                    Star(g, Gfx.C("FFE066"), -15, -46, 2.8f, 1.2f, 0.2f);
                    break;
                }
                case "nonla":
                {
                    // nón lá: chóp nhọn, vành rộng hơn đầu, vài nan tre, quai đỏ
                    var col = M("E9D29A");
                    using (var path = new GraphicsPath())
                    {
                        path.AddPolygon(new[] { Gfx.P(-43, -30.5f), Gfx.P(-16, -50), Gfx.P(11, -30.5f) });
                        Outline(g, path, col);
                        var st = g.Save();
                        g.SetClip(path, CombineMode.Intersect);
                        using (var rib = new Pen(Gfx.A(Gfx.Shade(col, 0.72f), 220), 1.1f))
                            for (int i = 1; i <= 3; i++) { float yy = -50 + i * 5f; g.DrawLine(rib, -45, yy, 13, yy); }
                        g.Restore(st);
                    }
                    using (var strap = new Pen(Gfx.C("E5484D"), 1.3f)) g.DrawArc(strap, -36, -33, 40, 26, 20, 140);
                    break;
                }
                case "nguyetque":
                {
                    // vòng nguyệt quế: hai cành lá ôm đỉnh đầu
                    var col = M("6DBE6A");
                    for (int side = -1; side <= 1; side += 2)
                        for (int i = 0; i < 5; i++)
                        {
                            double a = (270 + side * (14 + i * 15)) * Math.PI / 180;
                            float lx = -16 + (float)Math.Cos(a) * 21, ly = -24 + (float)Math.Sin(a) * 15.5f;
                            var st = g.Save();
                            g.TranslateTransform(lx, ly);
                            g.RotateTransform((float)(a * 180 / Math.PI) + 90 + side * 35);
                            using (var leaf = new GraphicsPath()) { leaf.AddEllipse(-2.2f, -4.6f, 4.4f, 9.2f); Outline(g, leaf, i % 2 == 0 ? col : Gfx.Tint(col, 0.2f)); }
                            g.Restore(st);
                        }
                    Dot(g, Gfx.C("FFC83D"), -16, -38.8f, 1.8f, 1f);
                    break;
                }
                case "ngoisao":
                    Star(g, M("FFC83D"), -5.5f, -33.5f, 5.6f, 2.4f, 0.25f);
                    Star(g, Gfx.C("FF9EC0"), -11.5f, -36.5f, 2.6f, 1.1f, 0.6f);
                    break;
                case "daubep":
                {
                    // mũ đầu bếp: vành ôm quanh đầu, phần bông phồng trùm kín hai tai
                    using (var path = new GraphicsPath())
                    {
                        path.AddEllipse(-37, -49, 17, 17);
                        path.AddEllipse(-28, -55, 20, 20);
                        path.AddEllipse(-14, -53, 17, 17);
                        path.AddEllipse(-6, -47, 13, 13);
                        path.AddRectangle(new RectangleF(-33, -41, 32, 11));
                        path.FillMode = FillMode.Winding;
                        using (var reg = new Region(path))
                        {
                            using (var p = new Pen(Ink, 3.2f) { LineJoin = LineJoin.Round }) g.DrawPath(p, path);
                            using (var w = new SolidBrush(M("FFFFFF"))) g.FillRegion(w, reg);
                        }
                    }
                    using (var p = new Pen(Gfx.A(Gfx.Shade(M("FFFFFF"), 0.8f), 200), 1f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        foreach (float x in new[] { -25f, -16f, -7f }) g.DrawLine(p, x, -43, x + 0.5f, -34);
                    using (var band = Gfx.RR(-35, -33, 37, 7.5f, 2.2f)) Outline(g, band, M("FFFFFF"));
                    break;
                }
                case "vonghoa":
                {
                    // vòng hoa nhỏ quanh đỉnh đầu
                    Color[] cols = { M("FFD1DC"), Gfx.C("FFF2A8"), Gfx.C("C9E4FF"), M("FFD1DC"), Gfx.C("E3D4FF") };
                    for (int i = 0; i < 5; i++)
                    {
                        double a = (205 + i * 32.5) * Math.PI / 180;
                        var c = Gfx.P(-16 + (float)Math.Cos(a) * 19.5f, -18 + (float)Math.Sin(a) * 16.5f);
                        if (i < 4)
                        {
                            double a2 = (205 + (i + 0.5) * 32.5) * Math.PI / 180;
                            var lf = Gfx.P(-16 + (float)Math.Cos(a2) * 20.5f, -18 + (float)Math.Sin(a2) * 17.5f);
                            using (var path = new GraphicsPath()) { path.AddEllipse(lf.X - 2.2f, lf.Y - 1.4f, 4.4f, 2.8f); Outline(g, path, Gfx.C("7CC46A"), 1f); }
                        }
                        Flower(g, c, 2.4f, cols[i]);
                    }
                    break;
                }
                case "luoitrai":
                {
                    // mũ lưỡi trai đội sụp, lưỡi chìa về phía mặt, chóp tai nhô lên khỏi mũ
                    var main = M("E5484D"); var dark = M2("E5484D", "C9353A", 0.85f);
                    using (var brim = new GraphicsPath()) { brim.AddEllipse(-48, -29.5f, 26, 6.5f); Outline(g, brim, dark); }
                    using (var dome = new GraphicsPath())
                    {
                        dome.AddArc(-35, -41, 38, 28, 180, 180);
                        dome.CloseFigure();
                        Outline(g, dome, main);
                    }
                    using (var p = new Pen(dark, 1.1f)) g.DrawLine(p, -16, -40.5f, -16, -27.5f);
                    Dot(g, dark, -16, -41, 1.7f, 1f);
                    break;
                }
                case "kylan":
                {
                    // sừng kỳ lân xoắn, ánh cầu vồng
                    var pts = new[] { Gfx.P(-20, -33), Gfx.P(-16, -53), Gfx.P(-12, -33) };
                    using (var path = new GraphicsPath())
                    {
                        path.AddPolygon(pts);
                        using (var b = new LinearGradientBrush(new RectangleF(-20, -53, 8, 21), Gfx.Tint(M("FFE89A"), 0.6f), M("FFE89A"), 90f)) g.FillPath(b, path);
                        using (var s = new Pen(Gfx.C("E7A6D8"), 1.1f))
                            for (int i = 0; i < 4; i++) { float y = -36 - i * 4.4f, hw = 3.7f - i * 0.85f; g.DrawLine(s, -16 - hw, y, -16 + hw, y - 2); }
                        using (var p = new Pen(Ink, 1.5f) { LineJoin = LineJoin.Round }) g.DrawPath(p, path);
                    }
                    break;
                }
                case "haoquang":
                {
                    float bob = (float)Math.Sin(tt * 2.5) * 1.2f;
                    var r = new RectangleF(-27, -53 + bob, 22, 7);
                    using (var o = new Pen(Ink, 4.6f)) g.DrawEllipse(o, r);
                    using (var c = new Pen(M("FFD84A"), 2.4f)) g.DrawEllipse(c, r);
                    using (var glow = new Pen(Gfx.A(M("FFD84A"), 70), 6f)) g.DrawEllipse(glow, r.X - 1, r.Y - 1, r.Width + 2, r.Height + 2);
                    break;
                }
            }
        }

        static void Flower(Graphics g, PointF c, float r, Color petal)
        {
            for (int i = 0; i < 5; i++)
            {
                double a = -Math.PI / 2 + i * Math.PI * 2 / 5;
                Dot(g, petal, c.X + (float)Math.Cos(a) * r, c.Y + (float)Math.Sin(a) * r, r * 0.84f, 1.1f);
            }
            Dot(g, Gfx.C("FFC83D"), c.X, c.Y, r * 0.62f, 1f);
        }

        // Vẽ lại hai tai (phần nằm ngoài đầu) đè lên phụ kiện, để phụ kiện trông như nằm sau tai
        static void EarsOver(Graphics g, CatColors lk, PointF[] earL, PointF[] earR)
        {
            var st = g.Save();
            using (var headPath = new GraphicsPath())
            {
                headPath.AddEllipse(-36, -34, 40, 32);
                g.SetClip(headPath, CombineMode.Exclude);
            }
            using (var ol = new Pen(Ink, 2 * Line) { LineJoin = LineJoin.Round })
            using (var fur = new SolidBrush(lk.Pattern == CatColors.PatPoint ? lk.Patch : lk.Fur))
                foreach (var ear in new[] { earL, earR }) { g.DrawPolygon(ol, ear); g.FillPolygon(fur, ear); }
            g.Restore(st);
        }

        // Vẽ lại phần trên của tai đè lên mũ (tai thò qua lỗ mũ)
        static void EarsThrough(Graphics g, CatColors lk, PointF[] earL, PointF[] earR, float cutY)
        {
            var st = g.Save();
            g.SetClip(new RectangleF(-60, -80, 120, 80 + cutY), CombineMode.Intersect);
            using (var ol = new Pen(Ink, 2 * Line) { LineJoin = LineJoin.Round })
            using (var fur = new SolidBrush(lk.Fur))
                foreach (var ear in new[] { earL, earR })
                {
                    g.DrawPolygon(ol, ear);
                    g.FillPolygon(fur, ear);
                    if (lk.Pattern == CatColors.PatPoint) using (var pb = new SolidBrush(lk.Patch)) g.FillPolygon(pb, ear);
                }
            g.Restore(st);
            // mép lỗ mũ
            using (var p = new Pen(Ink, 1.4f))
                foreach (var ear in new[] { earL, earR })
                {
                    float x0 = Math.Min(ear[0].X, ear[2].X), x1 = Math.Max(ear[0].X, ear[2].X);
                    float xa = Math.Max(x0, Math.Min(ear[1].X, x1) - 6), xb = Math.Min(x1, Math.Max(ear[1].X, x0) + 6);
                    g.DrawLine(p, xa, cutY, xb, cutY);
                }
        }

        // Hoạ tiết trên thân + chân sau (cắt gọn trong hình)
        static void BodyPattern(Graphics g, CatColors lk, RectangleF body, RectangleF hind)
        {
            if (lk.Pattern == CatColors.PatStripes || lk.Pattern == CatColors.PatSolid) return;
            var st = g.Save();
            using (var clip = new GraphicsPath())
            {
                clip.AddEllipse(body); clip.AddEllipse(hind);
                g.SetClip(clip, CombineMode.Intersect);
            }
            switch (lk.Pattern)
            {
                case CatColors.PatTabby:
                    using (var sp = new Pen(lk.Stripe, 3.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    {
                        foreach (float x in new[] { 3f, 11f, 19f, 27f }) g.DrawLine(sp, x, body.Top - 2, x + 2.5f, body.Top + 9);
                        g.DrawLine(sp, 29, -10, 31, -4);
                    }
                    break;
                case CatColors.PatCalico:
                    using (var a = new SolidBrush(lk.Patch)) g.FillEllipse(a, 5, -29, 16, 14);
                    using (var b = new SolidBrush(lk.Patch2)) { g.FillEllipse(b, 19, -23, 14, 12); g.FillEllipse(b, 26, -11, 8, 6); }
                    break;
                case CatColors.PatTuxedo:
                    using (var w = new SolidBrush(lk.Patch)) g.FillEllipse(w, -18, -13, 24, 17); // bụng trắng
                    break;
                case CatColors.PatPoint:
                    using (var b = new SolidBrush(Gfx.Lerp(lk.Fur, lk.Patch, 0.55f))) g.FillEllipse(b, hind);
                    break;
                case CatColors.PatCow:
                    using (var b = new SolidBrush(lk.Patch)) { g.FillEllipse(b, 3, -28, 14, 10); g.FillEllipse(b, 19, -15, 10, 8); g.FillEllipse(b, 25, -26, 8, 6); }
                    break;
                case CatColors.PatSpots:
                    // đốm hoa (rosette): vòng sẫm, lõi nâu nhạt
                    using (var ring = new Pen(lk.Stripe, 1.6f))
                    using (var core = new SolidBrush(Gfx.Lerp(lk.Fur, lk.Patch, 0.55f)))
                        foreach (var d in new[] { Gfx.P(2, -20), Gfx.P(10, -26), Gfx.P(12, -14), Gfx.P(20, -21), Gfx.P(27, -27), Gfx.P(28, -13), Gfx.P(-6, -14), Gfx.P(30, -5) })
                        {
                            g.FillEllipse(core, d.X - 2.6f, d.Y - 2.1f, 5.2f, 4.2f);
                            g.DrawEllipse(ring, d.X - 2.6f, d.Y - 2.1f, 5.2f, 4.2f);
                        }
                    break;
                case CatColors.PatTortie:
                    // đồi mồi: loang lổ cam và nâu trên nền sẫm
                    using (var a = new SolidBrush(lk.Patch))
                    using (var b = new SolidBrush(lk.Patch2))
                    {
                        g.FillEllipse(a, 0, -27, 12, 9); g.FillEllipse(b, 10, -20, 11, 8); g.FillEllipse(a, 20, -27, 10, 8);
                        g.FillEllipse(b, 25, -16, 9, 7); g.FillEllipse(a, 4, -13, 9, 7); g.FillEllipse(a, 26, -8, 8, 6);
                    }
                    break;
            }
            g.Restore(st);
        }

        // Hoạ tiết trên đầu + tai
        static void HeadPattern(Graphics g, CatColors lk, RectangleF head, PointF[] earL, PointF[] earR)
        {
            if (lk.Pattern == CatColors.PatStripes || lk.Pattern == CatColors.PatSolid) return;
            if (lk.Pattern == CatColors.PatTabby && lk.Patch == Color.Empty) return;
            var st = g.Save();
            using (var clip = new GraphicsPath())
            {
                clip.AddEllipse(head); clip.AddPolygon(earL); clip.AddPolygon(earR);
                clip.FillMode = FillMode.Winding;
                g.SetClip(clip, CombineMode.Intersect);
            }
            switch (lk.Pattern)
            {
                case CatColors.PatCalico:
                    using (var a = new SolidBrush(lk.Patch)) g.FillEllipse(a, -42, -47, 19, 19);
                    using (var b = new SolidBrush(lk.Patch2)) g.FillEllipse(b, -10, -47, 17, 17);
                    break;
                case CatColors.PatTuxedo:
                    using (var w = new SolidBrush(lk.Patch))
                    {
                        // mõm trắng hình chữ V ngược, đỉnh nhọn lên giữa hai mắt
                        g.FillClosedCurve(w, new[] { Gfx.P(-33, -3), Gfx.P(-25, -12.5f), Gfx.P(-17, -20), Gfx.P(-9, -12.5f), Gfx.P(-1, -3), Gfx.P(-17, 2) }, FillMode.Alternate, 0.35f);
                    }
                    break;
                case CatColors.PatPoint:
                    // mặt nạ sẫm loang dần ra (mèo Xiêm), tai sẫm
                    using (var path = new GraphicsPath())
                    {
                        path.AddEllipse(-31, -25, 30, 24);
                        using (var pb = new PathGradientBrush(path) { CenterColor = lk.Patch, SurroundColors = new[] { Gfx.A(lk.Patch, 0) },
                            CenterPoint = Gfx.P(-16, -12.5f), FocusScales = new PointF(0.72f, 0.66f) })
                            g.FillPath(pb, path);
                    }
                    using (var b = new SolidBrush(lk.Patch)) { g.FillPolygon(b, earL); g.FillPolygon(b, earR); }
                    break;
                case CatColors.PatTabby:
                    using (var w = new SolidBrush(lk.Patch)) g.FillEllipse(w, -27, -14.5f, 22, 15); // cằm, mõm trắng
                    break;
                case CatColors.PatCow:
                    using (var b = new SolidBrush(lk.Patch)) { g.FillEllipse(b, -10, -45, 16, 15); g.FillEllipse(b, -38, -31, 9, 8); }
                    break;
                case CatColors.PatSpots:
                    using (var b = new SolidBrush(lk.Stripe))
                        foreach (var d in new[] { Gfx.P(-22, -30), Gfx.P(-16, -32), Gfx.P(-10, -30), Gfx.P(-4, -24), Gfx.P(-33, -16) })
                            g.FillEllipse(b, d.X - 1.5f, d.Y - 1.3f, 3f, 2.6f);
                    break;
                case CatColors.PatTortie:
                    using (var a = new SolidBrush(lk.Patch)) { g.FillEllipse(a, -40, -46, 17, 17); g.FillEllipse(a, -8, -30, 10, 9); }
                    using (var b = new SolidBrush(lk.Patch2)) g.FillEllipse(b, -12, -46, 16, 15);
                    break;
            }
            g.Restore(st);
        }

        // Con ngươi: đen tròn, hoặc tròng màu + con ngươi đen nếu mèo có màu mắt riêng
        static void Pupil(Graphics g, CatColors lk, Brush ink, float x, float y, float w, float h)
        {
            if (lk.Eye == Color.Empty) { g.FillEllipse(ink, x, y, w, h); return; }
            // mắt màu to hơn một chút, tròng loang sáng dần xuống dưới, con ngươi dọc
            float k = 1.3f, cx = x + w / 2, cy = y + h / 2;
            w *= k; h *= k; x = cx - w / 2; y = cy - h / 2;
            using (var path = new GraphicsPath())
            {
                path.AddEllipse(x, y, w, h);
                using (var b = new LinearGradientBrush(new RectangleF(x, y - 0.5f, w, h + 1), Gfx.Shade(lk.Eye, 0.78f), Gfx.Tint(lk.Eye, 0.35f), 90f))
                    g.FillPath(b, path);
            }
            using (var p = new SolidBrush(Ink)) g.FillEllipse(p, cx - w * 0.17f, y + h * 0.12f, w * 0.34f, h * 0.76f);
            using (var o = new Pen(Ink, 0.9f)) g.DrawEllipse(o, x, y, w, h);
            using (var hl = new SolidBrush(Color.White)) g.FillEllipse(hl, x + w * 0.18f, y + h * 0.14f, w * 0.3f, w * 0.3f);
        }

        static readonly Color Gold =Gfx.C("FFC83D"), LoveRed = Gfx.C("F0476A"), TearBlue = Gfx.C("8FD0FF"), Vein = Gfx.C("E8414F");

        // Mắt, lông mày, má, miệng theo biểu cảm (toạ độ cục bộ, mặt quay sang trái)
        static void DrawFace(Graphics g, CatColors lk, int face, int facing, float lookX, float lookY, float tt)
        {
            // má hồng: thẹn / vui thì đỏ hơn, buồn / sợ thì nhạt
            int blushA = face == FaceLove || face == FaceShy || face == FaceRelax ? 255 : face == FaceHappy || face == FaceExcited || face == FaceWink || face == FaceLaugh ? 240
                       : face == FaceSad || face == FaceNervous || face == FaceDizzy || face == FaceCry ? 120 : 210;
            float bs = face == FaceLove ? 1.35f : face == FaceShy ? 1.5f : 1f;
            using (var b = new SolidBrush(Gfx.A(face == FaceLove || face == FaceShy ? Gfx.C("FF8DA8") : Blush, blushA)))
            {
                g.FillEllipse(b, -30.25f - 3.75f * bs, -12.9f - 2.1f * bs, 7.5f * bs, 4.2f * bs);
                g.FillEllipse(b, -1.75f - 3.75f * bs, -12.9f - 2.1f * bs, 7.5f * bs, 4.2f * bs);
            }
            if (face == FaceShy) // vạch đỏ mặt ///
                using (var sp = new Pen(Gfx.C("F2557A"), 0.9f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    foreach (float bx in new[] { -30.25f, -1.75f })
                        for (int k = -1; k <= 1; k++) g.DrawLine(sp, bx + k * 1.9f - 0.8f, -11.4f, bx + k * 1.9f + 0.8f, -14.2f);

            using (var pen = new Pen(lk.Face, 1.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            using (var ink = new SolidBrush(lk.Face))
            using (var white = new SolidBrush(Color.White))
            using (var epen = new Pen(lk.EyeInk, 1.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            using (var eink = new SolidBrush(lk.EyeInk))
            {
                float ex = Gfx.Clamp(-facing * lookX * 0.35f, -1.4f, 1.4f), ey = Gfx.Clamp(lookY * 0.3f, -1f, 1.2f);
                float[] xs = { -25.5f, -8.5f };
                for (int i = 0; i < 2; i++)
                {
                    float x = xs[i];
                    switch (face)
                    {
                        case FaceBlink:
                        case FaceSleep:
                            g.DrawArc(epen, x - 3, -21, 6, 5, 20, 140); break;
                        case FaceHappy:
                            g.DrawArc(epen, x - 3, -19, 6, 5, 200, 140); break;
                        case FaceWink:
                            if (i == 1) g.DrawArc(epen, x - 3, -19, 6, 5, 200, 140);
                            else { Pupil(g, lk, eink, x - 2.4f, -20.4f, 4.8f, 4.8f); g.FillEllipse(white, x - 1.2f, -19.6f, 1.7f, 1.7f); }
                            break;
                        case FaceAngry:
                        {
                            float d = i == 0 ? 1 : -1; // > <
                            g.DrawLines(epen, new[] { Gfx.P(x - 2.5f * d, -20.5f), Gfx.P(x + 2f * d, -18), Gfx.P(x - 2.5f * d, -15.5f) });
                            break;
                        }
                        case FaceJudge:
                            Pupil(g, lk, eink, x - 2.4f + ex, -20.4f + ey, 4.8f, 4.8f);
                            g.DrawLine(epen, x - 3.2f, -19.5f, x + 3.2f, -19.5f); // mí sụp
                            break;
                        case FaceSleepy:
                        case FaceSmug:
                        {
                            // mí nặng trĩu: nửa dưới con ngươi; tự mãn thì liếc sang bên
                            float px = face == FaceSmug ? -1.2f : 0f;
                            float sag = face == FaceSleepy ? (float)Math.Sin(tt * 1.3) * 0.5f + 0.5f : 0f;
                            g.FillPie(eink, x - 2.6f + px, -20.4f + sag, 5.2f, 5.2f, 0, 180);
                            g.DrawLine(epen, x - 3.4f, -17.8f + sag + (i == 0 ? 0.4f : -0.4f) * (face == FaceSleepy ? 1 : 0), x + 3.4f, -17.8f + sag);
                            break;
                        }
                        case FaceExcited:
                            Star(g, Gold, x, -18f, 3.9f, 1.7f, tt * 2 + i);
                            break;
                        case FaceSurprised:
                            Pupil(g, lk, eink, x - 3.2f, -21.4f, 6.4f, 6.8f);
                            g.FillEllipse(white, x - 1.8f, -20.4f, 2.4f, 2.4f);
                            g.FillEllipse(white, x + 0.6f, -17.2f, 1.2f, 1.2f);
                            break;
                        case FaceCurious:
                            Pupil(g, lk, eink, x - 2.9f + ex * 0.5f, -21.2f, 5.8f, 6f);
                            g.FillEllipse(white, x - 1.6f + ex * 0.5f, -20.4f, 2.1f, 2.1f);
                            break;
                        case FaceNervous:
                        {
                            // mắt tròn trắng, con ngươi nhỏ run run
                            float jit = (float)Math.Sin(tt * 40 + i) * 0.5f;
                            using (var thin = new Pen(lk.EyeInk, 1.3f)) g.DrawEllipse(thin, x - 3f, -21f, 6f, 6f);
                            Pupil(g, lk, eink, x - 1.1f + jit, -19.1f, 2.2f, 2.2f);
                            break;
                        }
                        case FaceLove:
                        {
                            float beat = 1f + (float)Math.Abs(Math.Sin(tt * 5)) * 0.18f;
                            Heart(g, LoveRed, x, -18f, 3.4f * beat);
                            break;
                        }
                        case FaceDizzy:
                        {
                            float rot = tt * 400 % 360;
                            g.DrawArc(epen, x - 3, -21, 6, 6, rot, 280);
                            g.DrawArc(epen, x - 1.4f, -19.4f, 2.8f, 2.8f, rot + 180, 260);
                            break;
                        }
                        case FaceLaugh:
                            // cười híp mắt, nước mắt vui ở khoé
                            using (var tp = new Pen(lk.EyeInk, 2.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawArc(tp, x - 3.2f, -19.6f, 6.4f, 4.2f, 200, 140);
                            using (var tb = new SolidBrush(TearBlue)) g.FillEllipse(tb, x + (i == 0 ? -4.6f : 2.4f), -18.2f, 2.2f, 2.8f);
                            break;
                        case FaceCry:
                            // nhắm tịt mắt khóc
                            using (var tp = new Pen(lk.EyeInk, 2f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawArc(tp, x - 3.2f, -21f, 6.4f, 4.4f, 20, 140);
                            break;
                        case FaceShy:
                            // liếc xuống, ngượng
                            Pupil(g, lk, eink, x - 2.2f + 0.6f, -19.4f, 4.4f, 4.4f);
                            g.FillEllipse(white, x - 0.8f, -18.8f, 1.5f, 1.5f);
                            break;
                        case FaceCool:
                        {
                            // kính đen
                            using (var path = new GraphicsPath())
                            {
                                path.AddPolygon(new[] { Gfx.P(x - 4.6f, -21.8f), Gfx.P(x + 4.6f, -21.8f), Gfx.P(x + 3.6f, -16.4f), Gfx.P(x - 3.4f, -16.2f) });
                                using (var b = new SolidBrush(Gfx.C("1E1A1E"))) g.FillPath(b, path);
                                using (var hl = new Pen(Color.FromArgb(200, 255, 255, 255), 0.9f)) g.DrawLine(hl, x - 2.6f, -20.6f, x - 0.8f, -18.2f);
                            }
                            if (i == 1) using (var br = new Pen(Gfx.C("1E1A1E"), 1.4f)) { g.DrawLine(br, -21f, -21f, -13f, -21f); g.DrawLine(br, -4f, -21.4f, 3f, -23f); }
                            break;
                        }
                        case FaceYawn:
                            // nhắm chặt mắt, một giọt nước mắt
                            g.DrawLines(epen, new[] { Gfx.P(x - 3f, -18.2f), Gfx.P(x, -19f), Gfx.P(x + 3f, -18.2f) });
                            if (i == 1) using (var tb = new SolidBrush(TearBlue)) g.FillEllipse(tb, x + 2.4f, -17.4f, 2f, 2.6f);
                            break;
                        case FaceFocus:
                            // mí phẳng, nhìn chăm chăm, ánh mắt quyết tâm
                            g.FillPie(eink, x - 2.8f, -21f, 5.6f, 5.6f, 0, 180);
                            g.DrawLine(epen, x - 3.4f, -18.2f, x + 3.4f, -18.2f);
                            g.FillEllipse(white, x + 0.4f, -17.6f, 1.4f, 1.4f);
                            break;
                        case FaceRelax:
                            // lim dim mãn nguyện: mí cong mềm, hơi trễ xuống
                            g.DrawArc(epen, x - 3.2f, -20.2f, 6.4f, 4.6f, 15, 150);
                            break;
                        case FaceSad:
                            Pupil(g, lk, eink, x - 2.7f, -20.4f, 5.4f, 5.6f);
                            g.FillEllipse(white, x - 1.5f, -19.6f, 2.2f, 2.2f);
                            g.FillEllipse(white, x + 0.4f, -16.9f, 1.1f, 1.1f);
                            break;
                        default:
                            Pupil(g, lk, eink, x - 2.4f + ex, -20.4f + ey, 4.8f, 4.8f);
                            g.FillEllipse(white, x - 1.2f + ex, -19.6f + ey, 1.7f, 1.7f);
                            break;
                    }
                }

                // lông mày: giận chau xuống giữa, buồn / sợ nhướn lên giữa
                using (var brow = new Pen(lk.EyeInk, 1.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    if (face == FaceAngry) { g.DrawLine(brow, -29.5f, -26f, -22.5f, -23.5f); g.DrawLine(brow, -11.5f, -23.5f, -4.5f, -26f); }
                    else if (face == FaceSad || face == FaceNervous || face == FaceCry) { g.DrawLine(brow, -29f, -23.5f, -23f, -25.8f); g.DrawLine(brow, -11f, -25.8f, -5f, -23.5f); }
                    else if (face == FaceFocus) { g.DrawLine(brow, -29.5f, -25.4f, -22.5f, -23.8f); g.DrawLine(brow, -11.5f, -23.8f, -4.5f, -25.4f); }
                    else if (face == FaceSmug) g.DrawArc(brow, -11.5f, -27f, 6f, 4f, 200, 140);
                }

                // khóc: hai dòng nước mắt chảy ròng
                if (face == FaceCry)
                {
                    float fl = (float)(tt * 2.2 % 1.0);
                    using (var st2 = new Pen(Gfx.A(TearBlue, 220), 2.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    using (var tb = new SolidBrush(TearBlue))
                        foreach (float tx in new[] { -27.5f, -10.5f })
                        {
                            g.DrawLine(st2, tx, -17f, tx - 0.4f, -9.5f);
                            g.FillEllipse(tb, tx - 1.8f, -10f + fl * 4, 3.2f, 3.8f);
                        }
                }

                // nước mắt
                if (face == FaceSad)
                {
                    float fall = (float)(tt * 0.9 % 1.0);
                    using (var tb = new SolidBrush(Gfx.A(TearBlue, (int)(255 * (1 - fall * 0.6f)))))
                    {
                        g.FillEllipse(tb, -28.6f, -15.8f + fall * 6, 3.2f, 4.2f);
                        g.FillEllipse(tb, -11.6f, -15.8f + ((fall + 0.5f) % 1f) * 6, 3.2f, 4.2f);
                    }
                }

                // miệng
                switch (face)
                {
                    case FaceHappy:
                    case FaceExcited:
                    case FaceLove:
                        // há miệng cười, lưỡi hồng
                        g.FillPie(ink, -20.4f, -18.2f, 7.2f, 7.2f, 0, 180);
                        using (var tg = new SolidBrush(Gfx.C("FF8FA3"))) g.FillEllipse(tg, -18.6f, -13.5f, 3.6f, 2.4f);
                        break;
                    case FaceSurprised:
                        g.FillEllipse(ink, -18.6f, -15.8f, 3.6f, 4.4f);
                        break;
                    case FaceLaugh:
                        // há to cười sảng khoái
                        g.FillPie(ink, -21.4f, -19.4f, 9.2f, 9.2f, 0, 180);
                        using (var tg = new SolidBrush(Gfx.C("FF8FA3"))) g.FillEllipse(tg, -19.2f, -12.9f, 4.8f, 2.8f);
                        break;
                    case FaceCry:
                        // mếu máo
                        g.FillPie(ink, -20.4f, -14.8f, 7.2f, 6.6f, 180, 180);
                        break;
                    case FaceShy:
                        g.DrawLines(pen, new[] { Gfx.P(-19.6f, -13.6f), Gfx.P(-18.2f, -14.6f), Gfx.P(-16.8f, -13.6f), Gfx.P(-15.4f, -14.6f) });
                        break;
                    case FaceCool:
                        g.DrawArc(pen, -21, -16, 4.2f, 4f, 10, 160);
                        g.DrawLine(pen, -16.8f, -14.3f, -12.4f, -16.2f);
                        break;
                    case FaceYawn:
                    {
                        float op = 0.8f + 0.2f * (float)Math.Sin(tt * 3);
                        g.FillEllipse(ink, -20.6f, -17.6f, 6.8f, 7.6f * op);
                        using (var tg = new SolidBrush(Gfx.C("FF8FA3"))) g.FillEllipse(tg, -19.2f, -12.6f + 7.6f * (op - 1), 4f, 2.4f);
                        break;
                    }
                    case FaceFocus:
                        g.DrawLine(pen, -19.4f, -13.8f, -14.6f, -13.8f);
                        break;
                    case FaceCurious:
                        g.DrawEllipse(pen, -18.1f, -15.2f, 2.6f, 2.8f);
                        break;
                    case FaceJudge:
                        g.DrawLine(pen, -19.8f, -13.6f, -14.2f, -13.6f);
                        break;
                    case FaceNervous:
                    case FaceDizzy:
                        g.DrawLines(pen, new[] { Gfx.P(-21f, -13.2f), Gfx.P(-19.3f, -14.6f), Gfx.P(-17.6f, -13.2f), Gfx.P(-15.9f, -14.6f), Gfx.P(-14.2f, -13.2f), Gfx.P(-12.6f, -14.6f) });
                        break;
                    case FaceSad:
                    case FaceAngry:
                        g.DrawArc(pen, -20f, -14.4f, 6.4f, 4.4f, 200, 140);
                        break;
                    case FaceSmug:
                        g.DrawArc(pen, -21, -16, 4.2f, 4f, 10, 160);
                        g.DrawLine(pen, -16.8f, -14.3f, -12.8f, -15.8f);
                        break;
                    case FaceWink:
                        g.DrawArc(pen, -21, -16, 4.2f, 4f, 10, 160);
                        g.DrawArc(pen, -16.8f, -16, 4.2f, 4f, 10, 160);
                        using (var tg = new SolidBrush(Gfx.C("FF8FA3"))) g.FillEllipse(tg, -18.3f, -13.4f, 3f, 3.4f);
                        using (var thin = new Pen(lk.Face, 1f)) g.DrawArc(thin, -18.3f, -13.4f, 3f, 3.4f, 0, 180);
                        break;
                    case FaceSleep:
                    case FaceSleepy:
                        g.DrawArc(pen, -19.4f, -15.4f, 3.2f, 3f, 10, 160);
                        g.DrawArc(pen, -16.2f, -15.4f, 3.2f, 3f, 10, 160);
                        break;
                    default:
                        g.DrawArc(pen, -21, -16, 4.2f, 4f, 10, 160);
                        g.DrawArc(pen, -16.8f, -16, 4.2f, 4f, 10, 160);
                        break;
                }

                // ria
                g.DrawLine(pen, -37, -20, -45, -22);
                g.DrawLine(pen, -37, -15.5f, -45, -15);
                g.DrawLine(pen, 4, -21, 11, -24);
                g.DrawLine(pen, 4.5f, -16.5f, 11.5f, -17.5f);
            }
        }

        // Ký hiệu nổi trên đầu (toạ độ màn hình, không lật chữ): ! ? ♪ gân giận, giọt mồ hôi, sao quay vòng
        static void DrawMark(Graphics g, int face, float cx, float cy, int facing, float tt)
        {
            float bob = (float)Math.Sin(tt * 6) * 1.2f;
            switch (face)
            {
                case FaceSurprised: Glyph(g, "!", World(cx, cy, facing, -36, -46), Gold, 17, bob); break;
                case FaceCurious: Glyph(g, "?", World(cx, cy, facing, -38, -44), Color.White, 15, bob); break;
                case FaceExcited: Glyph(g, "♪", World(cx, cy, facing, -40, -42), Gfx.C("7FD6FF"), 15, -Math.Abs(bob) * 2); break;
                case FaceAngry:
                {
                    var p = World(cx, cy, facing, -6, -36);
                    using (var pen = new Pen(Vein, 2.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        for (int k = 0; k < 4; k++)
                        {
                            float a = k * 90 + 45;
                            double r = a * Math.PI / 180;
                            float qx = p.X + (float)Math.Cos(r) * 4.2f, qy = p.Y + (float)Math.Sin(r) * 4.2f;
                            g.DrawArc(pen, qx - 3, qy - 3, 6, 6, a + 90, 90);
                        }
                    break;
                }
                case FaceNervous:
                {
                    // giọt mồ hôi chảy bên đầu
                    var p = World(cx, cy, facing, 1, -30);
                    float slide = (float)(tt * 1.2 % 1.0) * 5;
                    using (var path = new GraphicsPath())
                    {
                        float x = p.X, y = p.Y + slide;
                        path.AddBezier(x, y - 5, x + 1.5f, y - 2, x + 3.5f, y, x + 3.5f, y + 1.5f);
                        path.AddArc(x - 3.5f, y - 2, 7, 7, 0, 180);
                        path.AddBezier(x - 3.5f, y + 1.5f, x - 3.5f, y, x - 1.5f, y - 2, x, y - 5);
                        using (var b = new SolidBrush(TearBlue)) g.FillPath(b, path);
                        using (var pen = new Pen(Gfx.Shade(TearBlue, 0.6f), 1.1f)) g.DrawPath(pen, path);
                    }
                    break;
                }
                case FaceDizzy:
                {
                    // ba ngôi sao quay quanh đầu
                    var h = Head(cx, cy, facing);
                    for (int k = 0; k < 3; k++)
                    {
                        double a = tt * 4 + k * Math.PI * 2 / 3;
                        float sx = h.X + (float)Math.Cos(a) * 20, sy = h.Y - 14 + (float)Math.Sin(a) * 5;
                        Star(g, Gold, sx, sy, 3.6f, 1.6f, (float)a);
                    }
                    break;
                }
                case FaceLaugh: Glyph(g, "HA", World(cx, cy, facing, -42, -40), Gold, 11, -Math.Abs(bob) * 2); break;
                case FaceRelax:
                {
                    // rừ rừ: hai làn sóng hồng nhỏ nhấp nhô cạnh má
                    var p = World(cx, cy, facing, -42, -26);
                    float ph = (float)Math.Sin(tt * 5) * 1.2f;
                    using (var pen = new Pen(Gfx.C("FF9EC0"), 1.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        for (int k = 0; k < 2; k++)
                        {
                            float y = p.Y + k * 5 + (k == 0 ? ph : -ph) * 0.5f, x = p.X + k * 1.5f * facing - 4;
                            g.DrawBezier(pen, x, y, x + 2, y - 2.4f, x + 4, y + 2.4f, x + 6, y);
                            g.DrawBezier(pen, x + 6, y, x + 8, y - 2.4f, x + 10, y + 2.4f, x + 12, y);
                        }
                    break;
                }
                case FaceYawn: Glyph(g, "~", World(cx, cy, facing, -38, -30), Color.White, 13, bob); break;
                case FaceCool:
                {
                    var p = World(cx, cy, facing, -32, -24);
                    float tw = 0.6f + 0.4f * (float)Math.Abs(Math.Sin(tt * 4));
                    Star(g, Color.White, p.X, p.Y, 4f * tw, 0.9f * tw, 0.2f, 4);
                    break;
                }
                case FaceFocus:
                {
                    // ngọn lửa nhỏ: đang cháy hết mình
                    var p = World(cx, cy, facing, 0, -38);
                    float fl = 1f + (float)Math.Sin(tt * 12) * 0.08f;
                    using (var path = new GraphicsPath())
                    {
                        float x = p.X, y = p.Y, h = 11 * fl;
                        path.AddBezier(x, y - h, x + 2, y - h * 0.6f, x + 5, y - h * 0.4f, x + 4.5f, y - 2);
                        path.AddArc(x - 4.5f, y - 6.5f, 9, 9, 0, 180);
                        path.AddBezier(x - 4.5f, y - 2, x - 5, y - h * 0.5f, x - 1, y - h * 0.55f, x, y - h);
                        using (var b = new SolidBrush(Gfx.C("FF8A3D"))) g.FillPath(b, path);
                        using (var pen = new Pen(Ink, 1.3f)) g.DrawPath(pen, path);
                    }
                    using (var b = new SolidBrush(Gfx.C("FFD84A"))) g.FillEllipse(b, p.X - 2, p.Y - 5, 4, 4.5f);
                    break;
                }
                case FaceSmug:
                {
                    var p = World(cx, cy, facing, -40, -40);
                    float tw = 0.75f + 0.25f * (float)Math.Abs(Math.Sin(tt * 5));
                    Star(g, Gold, p.X, p.Y, 5f * tw, 1.3f * tw, 0.3f, 4);
                    break;
                }
            }
        }

        static void Glyph(Graphics g, string s, PointF at, Color fill, float size, float dy)
        {
            using (var path = new GraphicsPath())
            using (var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                path.AddString(s, new FontFamily("Segoe UI"), (int)FontStyle.Bold, size, new PointF(at.X, at.Y + dy), fmt);
                using (var ol = new Pen(Ink, 3f) { LineJoin = LineJoin.Round }) g.DrawPath(ol, path);
                using (var b = new SolidBrush(fill)) g.FillPath(b, path);
            }
        }

        static void Star(Graphics g, Color col, float x, float y, float r, float r2, float rot, int n = 5)
        {
            var pts = new PointF[n * 2];
            for (int i = 0; i < n * 2; i++)
            {
                float rr = i % 2 == 0 ? r : r2;
                double a = rot - Math.PI / 2 + i * Math.PI / n;
                pts[i] = new PointF(x + (float)Math.Cos(a) * rr, y + (float)Math.Sin(a) * rr);
            }
            using (var b = new SolidBrush(col)) g.FillPolygon(b, pts);
            using (var p = new Pen(Gfx.Shade(col, 0.55f), 0.9f) { LineJoin = LineJoin.Round }) g.DrawPolygon(p, pts);
        }

        static void Heart(Graphics g, Color col, float x, float y, float r)
        {
            using (var path = new GraphicsPath())
            {
                path.AddBezier(x, y + r, x - r * 1.6f, y, x - r * 1.1f, y - r * 1.2f, x, y - r * 0.4f);
                path.AddBezier(x, y - r * 0.4f, x + r * 1.1f, y - r * 1.2f, x + r * 1.6f, y, x, y + r);
                using (var b = new SolidBrush(col)) g.FillPath(b, path);
                using (var w = new SolidBrush(Color.FromArgb(200, 255, 255, 255))) g.FillEllipse(w, x - r * 0.75f, y - r * 0.55f, r * 0.45f, r * 0.45f);
            }
        }

        // Icon: đầu mèo (icon khay, cửa sổ Cài đặt)
        // roomy: khung rộng hơn để mũ cao (hào quang, mũ phù thuỷ, mũ đầu bếp…) không bị cắt
        public static Bitmap Icon(CatColors lk, int size, CatAcc acc = null, bool roomy = false, int face = FaceNormal)
        {
            var bmp = new Bitmap(size, size);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                var v = roomy || (acc != null && acc.Head != "") ? new RectangleF(-50, -61, 66, 66) : new RectangleF(-46, -48, 54, 54);
                float s = size / v.Width;
                g.ScaleTransform(s, s);
                g.TranslateTransform(-v.X, -v.Y); // đầu ở toạ độ cục bộ khoảng (-19, -19)
                g.SetClip(v);
                DrawBody(g, lk, 0, 0, -1, face, false, 0, 0, false, 0, 0, 0, 0, acc);
            }
            return bmp;
        }
    }

    // ================= Mẫu bàn phím + chuột =================
    class KbStyle
    {
        public string Id, Name, NameEn;
        public Color Body, Plate, Cap, CapShade, Accent1, Accent2, Press, MouseCol, LabelBg, LabelFg;
        public int Glow;        // 0 không, 1 RGB cầu vồng, 2 neon 2 màu
        public int Texture;     // 0 trơn, 1 gỗ, 2 trong suốt, 3 nhôm xước, 4 sợi carbon, 5 cẩm thạch
        public bool CapFade;    // phím chuyển màu dần từ trái (màu phím) sang phải (màu điểm nhấn 2)
        public int MouseShape;  // 0 cổ điển, 1 công thái học, 2 esports nhỏ gọn
        public bool LowProfile; // phím mỏng
        public int MouseLight;  // đèn chuột: 0 không, 1 RGB, 2 màu đèn phím
        public bool Wireless;   // chuột không dây (không vẽ dây)
        public KbStyle Clone() { return (KbStyle)MemberwiseClone(); }
        public bool Rgb { get { return Glow == 1; } }
        public bool Neon { get { return Glow == 2; } }
        public string DisplayName { get { return L.En ? NameEn : Name; } }
        KbStyle Fade() { CapFade = true; return this; }

        static Color C(string h) { return Gfx.C(h); }

        public static KbStyle Make(string id, string vi, string en, Color body, Color cap, Color a1, Color a2, Color press, Color mouse,
            int glow, int tex, int mshape, bool low)
        {
            var k = new KbStyle { Id = id, Name = vi, NameEn = en, Body = body, Cap = cap, Accent1 = a1, Accent2 = a2, Press = press, MouseCol = mouse,
                Glow = glow, Texture = tex, MouseShape = mshape, LowProfile = low };
            k.Plate = tex == 1 ? Gfx.Shade(body, 0.86f) : tex == 4 ? Gfx.Shade(body, 0.75f) : Gfx.Tint(body, 0.14f);
            k.CapShade = Gfx.Shade(cap, Gfx.Lum(cap) < 0.3f ? 0.5f : 0.8f);
            k.LabelBg = Gfx.Lum(body) < 0.35f ? Gfx.Shade(body, 0.8f) : Gfx.Shade(body, 0.5f);
            if (Gfx.Lum(k.LabelBg) > 0.55f) k.LabelBg = Gfx.C("2A2A33");
            k.LabelFg = glow > 0 ? press : Color.White;
            return k;
        }

        static KbStyle P(string id, string vi, string en, string body, string cap, string a1, string a2, string press, string mouse,
            int glow = 0, int tex = 0, int mshape = 0, bool low = false)
        {
            return Make(id, vi, en, C(body), C(cap), C(a1), C(a2), C(press), C(mouse), glow, tex, mshape, low);
        }

        public static readonly KbStyle[] All = {
            P("inkwhite",  "Trắng viền đen · Phím cam",       "Ink & White · Orange accents",    "1C1C20", "FAFAF7", "F2A33A", "F2A33A", "FFC266", "F4F4F2"),
            P("bluenavy",  "Trắng xanh navy · Vỏ bạc",        "White & Navy · Silver case",      "DDE1E7", "FBFCFE", "1F2A48", "CFE2F6", "7CF0C8", "F4F6F9", 0, 3),
            P("white",     "Trắng tối giản · Phím trắng sữa",  "Minimal White · Milky keycaps",    "ECECEA", "FFFFFF", "D9DDE3", "C9CED6", "8EC5FF", "FAFAFA"),
            P("office",    "Đen văn phòng · Phím mỏng",        "Office Black · Slim keys",         "222327", "2E3036", "3A3D45", "3A3D45", "5AA9FF", "2A2C31", 0, 0, 1, true),
            P("retro",     "Retro cổ điển · Kem & cam",        "Retro Classic · Beige & orange",   "CFC6B4", "EDE6D6", "E8743B", "8C8577", "FFB347", "E6DFCF"),
            P("rgb",       "Gaming RGB · Đen cầu vồng",        "Gaming RGB · Black rainbow",       "141519", "22252C", "2C3039", "2C3039", "00E5FF", "1C1E23", 1, 0, 2),
            P("milkpink",  "Hồng sữa · Pastel",                "Milk Pink · Pastel",               "F4C6D3", "FFF3F6", "F59AB5", "FFD3DF", "FF7FA8", "FFE9EF"),
            P("matcha",    "Matcha · Xanh trà & kem",          "Matcha · Green tea & cream",       "8FAE7A", "F2EEDC", "6E8F5A", "C9D9A8", "B8E07A", "EAE6D2"),
            P("navy",      "Navy & vàng · Thanh lịch",         "Navy & Gold · Classy",             "1D2A44", "2B3B5C", "E3B54B", "E3B54B", "FFD36B", "25355A"),
            P("lavender",  "Oải hương · Tím nhạt",             "Lavender · Soft purple",           "A897E0", "F4F0FF", "8A74D6", "D3C8F7", "B79CFF", "EFEAFF"),
            P("walnut",    "Gỗ óc chó · Phím kem",             "Walnut Wood · Cream keycaps",      "6B4428", "F1E7D4", "3F6E52", "C97B4A", "FFC46B", "7A4E2E", 0, 1),
            P("alu",       "Nhôm bạc · Xám kim loại",          "Silver Aluminum · Metal grey",     "A9AEB6", "E9EBEE", "6F7782", "C3C8CF", "7FB2FF", "C9CDD3", 0, 3, 1),
            P("clear",     "Trong suốt · Băng giá RGB",        "Clear Ice · Frosted RGB",          "D9ECF5", "F4FBFF", "BFE3F2", "BFE3F2", "7DF9FF", "E3F4FB", 1, 2),
            P("neon",      "Cyberpunk · Hồng & xanh neon",     "Cyberpunk · Neon pink & cyan",     "0E0E16", "20203A", "FF4FD8", "4DF3FF", "4DF3FF", "20203A", 2, 0, 2),
            P("milktea",   "Trà sữa · Nâu caramel",            "Milk Tea · Caramel cream",         "C9A27E", "F6EBDD", "8B5E3C", "E2C9A8", "FFCF8A", "EFE2D0"),
            P("pinkblack", "Hồng & đen · Tương phản",          "Pink & Black · Contrast",          "1E1A1D", "F4D2D8", "2A2428", "E58FA0", "FF8FB0", "2A2428"),
            P("ocean",     "Đại dương · Ngọc & san hô",        "Ocean · Teal & coral",             "1F6F78", "E8F6F5", "FF7F66", "7CC6C2", "FF9E80", "D8F0EE", 0, 0, 1),
            P("mintchoc",  "Bạc hà sô-cô-la",                  "Mint Chocolate",                   "4A3226", "B9EBD9", "5C3D2E", "8FD9BF", "A8FFE0", "B9EBD9"),
            P("sakura",    "Hoa anh đào · Hồng trắng",         "Sakura · Blossom pink",            "FFE4EC", "FFFFFF", "F7A8C0", "FBD0DD", "FF9EC0", "FFF0F5", 0, 0, 2),
            P("slim",      "Mỏng nhẹ · Xám than",              "Low Profile · Charcoal",           "3A3B40", "4A4C53", "5D6069", "5D6069", "9AD0FF", "3F4146", 0, 3, 0, true),
            P("sunset",    "Hoàng hôn · Cam & tím",            "Sunset · Orange & violet",         "3B2350", "FFD8B0", "FF7A59", "B26BD6", "FFB36B", "FFC9A0", 2),
            P("samurai",   "Samurai · Đỏ & đen",               "Samurai · Red & black",            "18181B", "2A2A2F", "D7263D", "D7263D", "FF4D5E", "222226", 0, 3, 2),
            P("oreo",      "Oreo · Đen & trắng",               "Oreo · Black & white",             "1A1A1D", "F5F5F3", "2B2B30", "2B2B30", "FFFFFF", "F5F5F3", 0, 0, 4),
            P("mint",      "Bạc hà · Xanh mint",               "Mint · Fresh green",               "BDEBDD", "F7FFFC", "5CC9A7", "A6E6D2", "7DFFD4", "E9FBF5", 0, 0, 3),
            P("peach",     "Đào · Cam đào & kem",              "Peach · Peach & cream",            "FFC9B0", "FFF5EF", "FF8A65", "FFD8C7", "FFB199", "FFE9DF", 0, 0, 4),
            P("skyblue",   "Trời xanh · Phím chuyển màu",      "Sky · Gradient keycaps",           "9CCBF0", "FFFFFF", "3F8FE0", "8EC3F2", "7CC4FF", "EEF6FD").Fade(),
            P("forest",    "Rừng thông · Rêu & gỗ",            "Forest · Moss & wood",             "2F4A3A", "E6DFC8", "C98A4B", "7FA07A", "B5E08A", "3A5646", 0, 0, 1),
            P("lemon",     "Chanh vàng · Vàng & đen",          "Lemon · Yellow & black",           "F7E27A", "FFFDF0", "2C2C2C", "FFF2A8", "FFE14D", "FFF8D0", 0, 0, 6),
            P("galaxy",    "Thiên hà · Tím than lấp lánh",     "Galaxy · Starry violet",           "1B1535", "2C2450", "8E6BFF", "4DC9FF", "B794FF", "241D45", 2, 0, 2).Fade(),
            P("carbon",    "Sợi carbon · Đen & đỏ",            "Carbon fiber · Black & red",       "1A1A1C", "2A2A2E", "E5484D", "3A3A40", "FF5A5F", "202024", 0, 4, 7),
            P("marble",    "Cẩm thạch · Trắng & vàng kim",     "Marble · White & gold",            "EDEBE6", "FFFFFF", "C9A44C", "E7E3DA", "FFD87A", "F7F5F0", 0, 5, 1),
            P("ombre",     "Chuyển màu · Hồng sang tím",       "Ombre · Pink to violet",           "2A2238", "FFC1D9", "FF7FB0", "B79CFF", "FF9ED0", "2A2238").Fade(),
            P("aurora",    "Cực quang · Lục & tím neon",       "Aurora · Neon green & violet",     "0F1A1F", "1E2C33", "3DFFB0", "9D6BFF", "3DFFB0", "1A252B", 2, 0, 7),
            P("coffee",    "Cà phê sữa · Nâu & kem",           "Coffee · Brown & cream",           "4B3328", "E9DCCB", "A26B45", "CDB69A", "FFC98A", "5A3E30", 0, 1, 5),
            P("strawberry","Dâu sữa · Đỏ dâu & kem",           "Strawberry Milk · Red & cream",    "F26D7D", "FFF1EC", "D94657", "FFD0D6", "FF8FA0", "FFE6EA", 0, 0, 3),
            P("handheld",  "Máy game cổ · Xám & tím",          "Retro Handheld · Grey & purple",   "BDBDB5", "D9D9D2", "8A2D5C", "5A5A62", "9BBC0F", "CFCFC8", 0, 0, 5),
            P("denim",     "Vải jean · Xanh bò & cam",         "Denim · Blue & tan",               "3B5B85", "E8EEF5", "D99A4E", "9FB6D3", "FFC56B", "4A6A95", 0, 0, 1),
            P("rosegold",  "Vàng hồng · Kim loại",             "Rose Gold · Metallic",             "E8B9A6", "FFF6F2", "C98B7A", "F2D3C8", "FFC7B5", "F3D5CB", 0, 3, 6),
        };

        public static KbStyle Find(string id)
        {
            foreach (var k in All) if (k.Id == id) return k;
            return null;
        }

        public static KbStyle Custom(Settings s)
        {
            Color acc = Gfx.C(s.KAccent);
            var k = Make("custom", "Tùy chỉnh · Màu của bạn", "Custom · Your colors", Gfx.C(s.KBody), Gfx.C(s.KCap), acc,
                Gfx.Lerp(acc, Gfx.C(s.KCap), 0.45f), Gfx.C(s.KPress), Gfx.C(s.KMouse), s.KGlow, s.KTexture, s.KMouseShape, false);
            k.CapFade = s.KFade;
            if (k.CapFade) k.Accent2 = acc; // chuyển dần từ màu phím sang màu điểm nhấn
            return k;
        }
    }

    // ================= Bố cục phím =================
    // 60% (gọn), 65% (thêm cột mũi tên), 98 (1800: có hàng F + bàn số), 108 (đầy đủ), Mac (hàng F thấp, mũi tên chữ T ngược)
    class KeyLayout
    {
        public static readonly string[] Ids = { "40", "60", "65", "75", "89", "98", "108", "f108", "mac" };
        public static string Name(string id)
        {
            switch (id)
            {
                case "40": return "40%";
                case "65": return "65%";
                case "75": return "75%";
                case "89": return L.T("89 (TKL)", "89 (TKL)");
                case "98": return L.T("98 phím", "98 keys");
                case "108": return L.T("108 phím", "108 keys");
                case "f108": return L.T("108 + núm", "108 + knob");
                case "mac": return "Mac";
                default: return "60%";
            }
        }
        public static bool Valid(string id) { return Array.IndexOf(Ids, id) >= 0; }

        public readonly string Id;
        public float KX, KY = 228f, KW, KH, U, Pitch;
        public readonly List<KeyCap> Keys = new List<KeyCap>();
        public readonly Dictionary<int, KeyCap> Map = new Dictionary<int, KeyCap>();
        // Phụ kiện trên thân (bố cục "f108"): màn hình nhỏ, núm xoay, 3 đèn báo cạnh Esc
        public bool HasExtras;
        public RectangleF Screen;
        public PointF Knob, Leds;
        public float KnobR;
        float cursor, y, rowPitch, keyH;
        bool started;

        // Tính kích thước 1 đơn vị phím để cả bàn phím vừa khung (rộng tối đa 232)
        void Begin(float units, float rows)
        {
            U = Math.Min(13f, (232f - 11f) / units);
            Pitch = U * 0.8f;
            KW = units * U + 11f;
            KH = rows * Pitch + 6f;
            KX = Math.Max(56f, 150f - KW / 2f);
            y = KY + 4f;
        }
        void Row(float hScale = 1f)
        {
            if (started) y += rowPitch;
            started = true;
            rowPitch = Pitch * hScale;
            keyH = Pitch * 0.77f * hScale;
            cursor = 0;
        }
        void Gap(float units) { cursor += units; }
        KeyCap Make(float units, float top, float h, int[] vks)
        {
            var c = new KeyCap();
            float r = 2.2f * U / 13f;
            c.X = KX + 5.5f + cursor * U + 0.75f;
            c.Y = top;
            c.W = units * U - 1.5f;
            c.H = h;
            c.Shade = Gfx.RR(c.X, c.Y + h * 0.19f, c.W, c.H, r);
            c.Top = Gfx.RR(c.X, c.Y, c.W, c.H - h * 0.15f, r);
            Keys.Add(c);
            foreach (int v in vks) if (!Map.ContainsKey(v)) Map[v] = c;
            return c;
        }
        KeyCap Add(float units, params int[] vks) { var c = Make(units, y, keyH, vks); cursor += units; return c; }
        // phím cao 2 hàng (dấu + và Enter của bàn số); hàng dưới cần Gap đúng chỗ này
        KeyCap AddTall(float units, params int[] vks) { var c = Make(units, y, rowPitch + keyH, vks); cursor += units; return c; }
        // hai phím nửa chiều cao chồng lên nhau (mũi tên lên/xuống kiểu Mac)
        void AddStack(float units, int top, int bottom)
        {
            float h = keyH / 2f - 0.5f;
            Make(units, y, h, new[] { top });
            Make(units, y + h + 1f, h, new[] { bottom });
            cursor += units;
        }
        static KeyCap Acc(KeyCap c, int a) { c.Accent = a; return c; }

        void Digits() { for (int i = 0; i < 10; i++) Add(1, i < 9 ? 0x31 + i : 0x30); }
        void Fn(int from, int count) { for (int i = 0; i < count; i++) Add(1, 0x70 + from + i); }
        // các hàng chính 15 đơn vị (dùng chung cho 65/98/108/Mac)
        void MainNumberRow(float back) { Add(1, 0xC0); Digits(); Add(1, 0xBD); Add(1, 0xBB); Acc(Add(back, 0x08), 2); }
        void MainTopRow(float slash) { Add(1.5f, 0x09); foreach (char ch in "QWERTYUIOP") Add(1, ch); Add(1, 0xDB); Add(1, 0xDD); Add(slash, 0xDC); }
        void MainHomeRow(float enter) { Add(1.75f, 0x14); foreach (char ch in "ASDFGHJKL") Add(1, ch); Add(1, 0xBA); Add(1, 0xDE); Acc(Add(enter, 0x0D), 1); }
        void MainShiftRow(float rshift) { Add(2.25f, 0xA0, 0x10); foreach (char ch in "ZXCVBNM") Add(1, ch); Add(1, 0xBC); Add(1, 0xBE); Add(1, 0xBF); Add(rshift, 0xA1); }

        public KeyLayout() : this("60") { }

        public KeyLayout(string id)
        {
            Id = Valid(id) ? id : "60";
            switch (Id)
            {
                case "40": Build40(); break;
                case "65": Build65(); break;
                case "75": Build75(); break;
                case "89": Build89(); break;
                case "98": Build98(); break;
                case "108": Build108(); break;
                case "f108": BuildF108(); break;
                case "mac": BuildMac(); break;
                default: Build60(); break;
            }
        }

        void Build60()
        {
            Begin(13, 5);
            Row();
            Acc(Add(1, 0x1B, 0xC0), 1);
            for (int i = 0; i < 10; i++) Add(1, i < 9 ? 0x31 + i : 0x30, 0x70 + i, 0x60 + (i < 9 ? i + 1 : 0));
            Add(1, 0xBD, 0xBB, 0x7A, 0x7B, 0x6D, 0x6B);
            Acc(Add(1, 0x08, 0x2E), 2);
            Row();
            Add(1.5f, 0x09);
            foreach (char ch in "QWERTYUIOP") Add(1, ch);
            Add(1.5f, 0xDB, 0xDD, 0xDC);
            Row();
            Add(1.75f, 0x14);
            foreach (char ch in "ASDFGHJKL") Add(1, ch);
            Add(1, 0xBA, 0xDE);
            Acc(Add(1.25f, 0x0D), 1);
            Row();
            Add(2, 0xA0, 0x10);
            foreach (char ch in "ZXCVBNM") Add(1, ch);
            Add(1.5f, 0xBC, 0xBE, 0xBF, 0x6E, 0x6F, 0x6A);
            Add(2.5f, 0xA1);
            Row();
            Add(1.5f, 0xA2, 0x11);
            Add(1, 0x5B, 0x5C);
            Add(1.25f, 0xA4, 0x12);
            Add(5.5f, 0x20);
            Add(1.25f, 0xA5);
            Add(1.25f, 0xA3, 0x5D);
            Acc(Add(1.25f, 0x25, 0x26, 0x27, 0x28, 0x2D, 0x24, 0x23, 0x21, 0x22), 2);
        }

        void Build65()
        {
            Begin(16, 5);
            Row(); Acc(Add(1, 0x1B, 0xC0), 1); Digits(); Add(1, 0xBD); Add(1, 0xBB); Acc(Add(2, 0x08), 2); Add(1, 0x2E, 0x2D);
            Row(); MainTopRow(1.5f); Add(1, 0x21, 0x24);
            Row(); MainHomeRow(2.25f); Add(1, 0x22, 0x23);
            Row(); Add(2.25f, 0xA0, 0x10); foreach (char ch in "ZXCVBNM") Add(1, ch); Add(1, 0xBC); Add(1, 0xBE); Add(1, 0xBF); Add(1.75f, 0xA1); Acc(Add(1, 0x26), 2); Add(1, 0x2C);
            Row(); Add(1.25f, 0xA2, 0x11); Add(1.25f, 0x5B, 0x5C); Add(1.25f, 0xA4, 0x12); Add(6.25f, 0x20); Add(1, 0xA5); Add(1, 0x5D); Add(1, 0xA3);
            Acc(Add(1, 0x25), 2); Acc(Add(1, 0x28), 2); Acc(Add(1, 0x27), 2);
        }

        // 40%: 4 hàng, không hàng số; số và F1-F10 sáng trên Q-P, dấu câu dồn vào phím ; và Backspace, 4 mũi tên ở góc dưới phải
        void Build40()
        {
            Begin(12.75f, 4);
            Row(); Acc(Add(1.25f, 0x1B, 0xC0), 1);
            string top = "QWERTYUIOP";
            for (int i = 0; i < 10; i++) Add(1, top[i], i < 9 ? 0x31 + i : 0x30, 0x70 + i, 0x60 + (i < 9 ? i + 1 : 0));
            Acc(Add(1.5f, 0x08, 0x2E, 0xBD, 0xBB, 0x7A, 0x7B, 0x2D, 0x6D, 0x6B), 2);
            Row(); Add(1.5f, 0x09, 0x14); foreach (char ch in "ASDFGHJKL") Add(1, ch); Add(1, 0xBA, 0xDE, 0xDB, 0xDD, 0xDC); Acc(Add(1.25f, 0x0D), 1);
            Row(); Add(1.75f, 0xA0, 0x10); foreach (char ch in "ZXCVBNM") Add(1, ch); Add(1, 0xBC); Add(1, 0xBE); Add(1, 0xBF, 0x6F, 0x6A, 0x6E); Add(1, 0xA1);
            Row(); Add(1.25f, 0xA2, 0x11, 0xA3); Add(1.25f, 0x5B, 0x5C, 0x5D); Add(1.25f, 0xA4, 0x12, 0xA5); Add(5, 0x20);
            Acc(Add(1, 0x25, 0x24), 2); Acc(Add(1, 0x28, 0x22), 2); Acc(Add(1, 0x26, 0x21), 2); Acc(Add(1, 0x27, 0x23), 2);
        }

        // 75%: hàng F sát hàng số, cột Home/PgUp/PgDn/End bên phải, mũi tên chữ T ngược (84 phím)
        void Build75()
        {
            Begin(16, 6);
            Row(); Acc(Add(1, 0x1B), 1); Fn(0, 12); Add(1, 0x2C); Add(1, 0x2D); Add(1, 0x2E);
            Row(); MainNumberRow(2); Add(1, 0x24);
            Row(); MainTopRow(1.5f); Add(1, 0x21);
            Row(); MainHomeRow(2.25f); Add(1, 0x22);
            Row(); MainShiftRow(1.75f); Acc(Add(1, 0x26), 2); Add(1, 0x23);
            Row(); Add(1.25f, 0xA2, 0x11); Add(1.25f, 0x5B, 0x5C); Add(1.25f, 0xA4, 0x12); Add(6.25f, 0x20); Add(1, 0xA5); Add(1, 0xFF, 0x5D); Add(1, 0xA3);
            Acc(Add(1, 0x25), 2); Acc(Add(1, 0x28), 2); Acc(Add(1, 0x27), 2);
        }

        // TKL (bỏ bàn số): hàng F tách nhóm, cụm Insert/Home/PgUp/Delete/End/PgDn, mũi tên tách riêng
        void Build89()
        {
            Begin(18.25f, 6);
            Row(); Acc(Add(1, 0x1B), 1); Gap(1); Fn(0, 4); Gap(0.5f); Fn(4, 4); Gap(0.5f); Fn(8, 4); Gap(0.25f); Add(1, 0x2C); Add(1, 0x91); Add(1, 0x13);
            Row(); MainNumberRow(2); Gap(0.25f); Add(1, 0x2D); Add(1, 0x24); Add(1, 0x21);
            Row(); MainTopRow(1.5f); Gap(0.25f); Add(1, 0x2E); Add(1, 0x23); Add(1, 0x22);
            Row(); MainHomeRow(2.25f);
            Row(); MainShiftRow(2.75f); Gap(1.25f); Acc(Add(1, 0x26), 2);
            Row(); Add(1.25f, 0xA2, 0x11); Add(1.25f, 0x5B); Add(1.25f, 0xA4, 0x12); Add(6.25f, 0x20); Add(1.25f, 0xA5); Add(1.25f, 0xFF, 0x5C); Add(1.25f, 0x5D); Add(1.25f, 0xA3);
            Gap(0.25f); Acc(Add(1, 0x25), 2); Acc(Add(1, 0x28), 2); Acc(Add(1, 0x27), 2);
        }

        void Build98()
        {
            Begin(19, 6);
            Row(); Acc(Add(1, 0x1B), 1); Gap(0.5f); Fn(0, 4); Gap(0.25f); Fn(4, 4); Gap(0.25f); Fn(8, 4); Gap(0.5f); Add(1, 0x2D); Add(1, 0x2E); Add(1, 0x21); Add(1, 0x22);
            Row(); MainNumberRow(2); Add(1, 0x90); Add(1, 0x6F); Add(1, 0x6A); Add(1, 0x6D);
            Row(); MainTopRow(1.5f); Add(1, 0x67, 0x24); Add(1, 0x68); Add(1, 0x69); Add(1, 0x6B);
            Row(); MainHomeRow(2.25f); Add(1, 0x64); Add(1, 0x65); Add(1, 0x66); Gap(1);
            Row(); Add(2.25f, 0xA0, 0x10); foreach (char ch in "ZXCVBNM") Add(1, ch); Add(1, 0xBC); Add(1, 0xBE); Add(1, 0xBF); Add(1.75f, 0xA1);
            Acc(Add(1, 0x26), 2); Add(1, 0x61, 0x23); Add(1, 0x62); Add(1, 0x63); Gap(1);
            Row(); Add(1.25f, 0xA2, 0x11); Add(1.25f, 0x5B, 0x5C); Add(1.25f, 0xA4, 0x12); Add(6.25f, 0x20); Add(1, 0xA5); Add(1, 0xA3, 0x5D);
            Acc(Add(1, 0x25), 2); Acc(Add(1, 0x28), 2); Acc(Add(1, 0x27), 2); Add(2, 0x60); Add(1, 0x6E); Gap(1);
        }

        void Build108()
        {
            Begin(22.5f, 6);
            Row(); Acc(Add(1, 0x1B), 1); Gap(1); Fn(0, 4); Gap(0.5f); Fn(4, 4); Gap(0.5f); Fn(8, 4); Gap(0.25f); Add(1, 0x2C); Add(1, 0x91); Add(1, 0x13);
            Row(); MainNumberRow(2); Gap(0.25f); Add(1, 0x2D); Add(1, 0x24); Add(1, 0x21); Gap(0.25f); Add(1, 0x90); Add(1, 0x6F); Add(1, 0x6A); Add(1, 0x6D);
            Row(); MainTopRow(1.5f); Gap(0.25f); Add(1, 0x2E); Add(1, 0x23); Add(1, 0x22); Gap(0.25f); Add(1, 0x67); Add(1, 0x68); Add(1, 0x69); Add(1, 0x6B);
            Row(); MainHomeRow(2.25f); Gap(3.5f); Add(1, 0x64); Add(1, 0x65); Add(1, 0x66);
            Row(); MainShiftRow(2.75f); Gap(1.25f); Acc(Add(1, 0x26), 2); Gap(1.25f); Add(1, 0x61); Add(1, 0x62); Add(1, 0x63);
            Row(); Add(1.25f, 0xA2, 0x11); Add(1.25f, 0x5B); Add(1.25f, 0xA4, 0x12); Add(6.25f, 0x20); Add(1.25f, 0xA5); Add(1.25f, 0x5C); Add(1.25f, 0x5D); Add(1.25f, 0xA3);
            Gap(0.25f); Acc(Add(1, 0x25), 2); Acc(Add(1, 0x28), 2); Acc(Add(1, 0x27), 2); Gap(0.25f); Add(2, 0x60); Add(1, 0x6E);
        }

        // 108 phím có màn hình nhỏ + núm xoay góc trên phải, dấu + và Enter bàn số cao 2 hàng.
        // Màu phím: 0 phím chữ, 2 phím chức năng (Accent2), 1 phím điểm nhấn: Esc, Space, Enter, mũi tên (Accent1)
        void BuildF108()
        {
            Begin(22.5f, 6);
            HasExtras = true;
            Row(); Acc(Add(1, 0x1B), 1);
            Leds = new PointF(KX + 5.5f + cursor * U + U * 0.5f, y + keyH / 2f); Gap(1);
            Fn(0, 4); Gap(0.5f); Fn(4, 4); Gap(0.5f); Fn(8, 4); Gap(0.25f);
            Acc(Add(1, 0x2C), 2); Acc(Add(1, 0x91), 2); Acc(Add(1, 0x13), 2); Gap(0.25f);
            Screen = new RectangleF(KX + 5.5f + cursor * U + 0.75f, y - 0.5f, U * 2.3f, keyH + 1f);
            KnobR = keyH * 0.62f;
            Knob = new PointF(KX + 5.5f + 21.85f * U, y + keyH / 2f);
            Row(); Add(1, 0xC0); Digits(); Add(1, 0xBD); Add(1, 0xBB); Acc(Add(2, 0x08), 2); Gap(0.25f);
            Acc(Add(1, 0x2D), 2); Acc(Add(1, 0x24), 2); Acc(Add(1, 0x21), 2); Gap(0.25f);
            Acc(Add(1, 0x90), 2); Acc(Add(1, 0x6F), 2); Acc(Add(1, 0x6A), 2); Acc(Add(1, 0x6D), 2);
            Row(); Acc(Add(1.5f, 0x09), 2); foreach (char ch in "QWERTYUIOP") Add(1, ch); Add(1, 0xDB); Add(1, 0xDD); Add(1.5f, 0xDC); Gap(0.25f);
            Acc(Add(1, 0x2E), 2); Acc(Add(1, 0x23), 2); Acc(Add(1, 0x22), 2); Gap(0.25f);
            Add(1, 0x67); Add(1, 0x68); Add(1, 0x69); Acc(AddTall(1, 0x6B), 2);
            Row(); Acc(Add(1.75f, 0x14), 2); foreach (char ch in "ASDFGHJKL") Add(1, ch); Add(1, 0xBA); Add(1, 0xDE); Acc(Add(2.25f, 0x0D), 1); Gap(3.5f);
            Add(1, 0x64); Add(1, 0x65); Add(1, 0x66);
            Row(); Acc(Add(2.25f, 0xA0, 0x10), 2); foreach (char ch in "ZXCVBNM") Add(1, ch); Add(1, 0xBC); Add(1, 0xBE); Add(1, 0xBF); Acc(Add(2.75f, 0xA1), 2);
            Gap(1.25f); Acc(Add(1, 0x26), 1); Gap(1.25f); Add(1, 0x61); Add(1, 0x62); Add(1, 0x63); Acc(AddTall(1), 1);
            Row(); Acc(Add(1.25f, 0xA2, 0x11), 2); Acc(Add(1.25f, 0x5B), 2); Acc(Add(1.25f, 0xA4, 0x12), 2); Acc(Add(6.25f, 0x20), 1);
            Acc(Add(1.25f, 0xA5), 2); Acc(Add(1.25f, 0xFF), 2); Acc(Add(1.25f, 0x5D, 0x5C), 2); Acc(Add(1.25f, 0xA3), 2);
            Gap(0.25f); Acc(Add(1, 0x25), 1); Acc(Add(1, 0x28), 1); Acc(Add(1, 0x27), 1); Gap(0.25f); Add(2, 0x60); Add(1, 0x6E);
        }

        void BuildMac()
        {
            Begin(15, 5.6f);
            Row(0.6f); Acc(Add(1.5f, 0x1B), 1); Fn(0, 12); Add(1.5f, 0x2E);
            Row(); MainNumberRow(1.5f);
            Row(); MainTopRow(1.5f);
            Row(); MainHomeRow(2.25f);
            Row(); MainShiftRow(2.75f);
            Row(); Add(1, 0xFF); Add(1, 0xA2, 0x11); Add(1, 0xA4, 0x12); Add(1.25f, 0x5B); Add(5.5f, 0x20); Add(1.25f, 0x5C); Add(1, 0xA5, 0xA3, 0x5D);
            Acc(Add(1, 0x25), 2); AddStack(1, 0x26, 0x28); Acc(Add(1, 0x27), 2);
        }
    }

    // ================= Vẽ bàn phím + chuột =================
    static class Desk
    {
        // Kích thước thân bàn phím theo bố cục đang vẽ (đặt bởi Use)
        public static float KX = 60f, KY = 228f, KW = 180f, KH = 58f;
        static readonly KeyLayout previewLayout = new KeyLayout();
        public static void Use(KeyLayout lay) { KX = lay.KX; KY = lay.KY; KW = lay.KW; KH = lay.KH; }

        // Vị trí giữa con chuột trên bàn khi chưa dịch chuyển (mx, my: độ lệch theo con trỏ thật)
        public const float MouseX = 38f, MouseY = 268f;
        // Màu sáng riêng cho từng nút chuột
        public static readonly Color ClickLCol = Gfx.C("5AB4FF"), ClickMCol = Gfx.C("FFD54F"), ClickRCol = Gfx.C("FF7A8A");

        // Hiệu ứng đèn bàn phím: "" không, luu (đèn lưu), gon (gợn sóng), nay (phím nảy), song (sóng màu), tho (nhịp thở), mua (mưa đèn)
        public static string Fx = "";
        public class Ripple { public float X, Y, Age; }
        public static readonly List<Ripple> Ripples = new List<Ripple>();
        public static readonly string[] FxIds = { "", "luu", "gon", "nay", "song", "tho", "mua" };
        public static string FxName(string id)
        {
            switch (id)
            {
                case "luu": return L.T("Đèn lưu", "Afterglow");
                case "gon": return L.T("Gợn sóng", "Ripple");
                case "nay": return L.T("Phím nảy", "Bounce");
                case "song": return L.T("Sóng màu", "Color wave");
                case "tho": return L.T("Nhịp thở", "Breathing");
                case "mua": return L.T("Mưa đèn", "Twinkle");
                default: return L.T("Không", "None");
            }
        }

        // Độ sáng thêm (0–1) và độ lún (px) của một phím theo hiệu ứng đang bật
        static float KeyFx(KeyCap c, int idx, float tt, out float sink)
        {
            sink = 0;
            switch (Fx)
            {
                case "gon":
                case "nay":
                {
                    float L0 = 0;
                    foreach (var r in Ripples)
                    {
                        float dx = c.CX - r.X, dy = (c.CY - r.Y) * 1.6f;
                        float d = (float)Math.Sqrt(dx * dx + dy * dy), rad = r.Age * 150;
                        float ring = Math.Max(0, 1 - Math.Abs(d - rad) / 10f) * (1 - r.Age / 0.9f);
                        L0 = Math.Max(L0, ring);
                    }
                    if (Fx == "nay") { sink = L0 * 1.8f; return L0 * 0.35f; }
                    return L0;
                }
                case "song": return 0.3f + 0.3f * (float)Math.Sin(tt * 3 - (c.CX - KX) * 0.06f);
                case "tho": return 0.28f + 0.28f * (float)Math.Sin(tt * 1.8f);
                case "mua":
                {
                    double ph = Math.Abs(Math.Sin(idx * 12.9898) * 43758.5453) % 1.0;
                    float k = (float)Math.Sin(tt * 1.6 + ph * 40);
                    return k > 0.92f ? (k - 0.92f) / 0.08f : 0;
                }
            }
            return 0;
        }

        // Màu hiệu ứng: FxRainbow = cầu vồng, FxCustom = màu riêng, còn lại theo bàn phím
        public static Color FxCustom = Color.Empty;
        public static bool FxRainbow;
        static Color FxCol(KbStyle kb, KeyCap c, float tt)
        {
            if (FxRainbow) return Gfx.Hsv((c.CX - KX) / KW * 0.8f + tt * 0.15f, 0.7f, 1f);
            if (!FxCustom.IsEmpty) return FxCustom;
            if (kb.Rgb || Fx == "song") return Gfx.Hsv((c.CX - KX) / KW * 0.8f + tt * 0.15f, 0.7f, 1f);
            if (kb.Neon) return Gfx.Lerp(kb.Accent1, kb.Accent2, (c.CX - KX) / KW);
            return kb.Press;
        }

        public static void Paint(Graphics g, KbStyle kb, KeyLayout lay, float tt, float clickL, float clickR, float clickM = 0, float mx = 0, float my = 0)
        {
            Use(lay);
            PaintUnderglow(g, kb, tt);
            if (!PaintKeyboardCached(g, kb, lay, tt))
            {
                PaintKeyboard(g, kb, lay.Keys, tt);
                if (lay.HasExtras) PaintExtras(g, kb, lay, tt);
            }
            var st = g.Save();
            g.TranslateTransform(mx, my);
            PaintMouse(g, kb, clickL, clickR, clickM, tt);
            g.Restore(st);
        }

        static void PaintUnderglow(Graphics g, KbStyle kb, float tt)
        {
            if (kb.Glow == 0) return;
            const int n = 16;
            for (int i = 0; i < n; i++)
            {
                float f = i / (float)(n - 1);
                float x = KX + 4 + f * (KW - 8);
                Color c = kb.Glow == 1 ? Gfx.Hsv(f * 0.8f + tt * 0.15f, 0.75f, 1f) : Gfx.Lerp(kb.Accent1, kb.Accent2, f);
                for (int k = 0; k < 3; k++)
                {
                    float rw = 30 - k * 8, rh = 18 - k * 5;
                    using (var b = new SolidBrush(Color.FromArgb(18 + k * 14, c))) g.FillEllipse(b, x - rw / 2, KY + KH - rh / 2 + 1, rw, rh);
                }
            }
        }

        static Color CapColor(KbStyle kb, KeyCap c, float tt, out Color press)
        {
            Color top = c.Accent == 1 ? kb.Accent1 : c.Accent == 2 ? kb.Accent2 : kb.Cap;
            if (kb.CapFade && c.Accent != 1) top = Gfx.Lerp(kb.Cap, kb.Accent2, Gfx.Clamp((c.CX - KX) / KW, 0, 1));
            press = kb.Press;
            if (kb.Rgb)
            {
                Color hue = Gfx.Hsv((c.CX - KX) / KW * 0.8f + tt * 0.15f, 0.7f, 1f);
                if (c.Accent == 0) top = Gfx.Lerp(top, hue, 0.22f);
                press = hue;
            }
            return top;
        }

        static void PaintKeyboard(Graphics g, KbStyle kb, List<KeyCap> keys, float tt, bool rest = false, bool noCaps = false)
        {
            var body = new RectangleF(KX, KY, KW, KH);
            int bodyA = kb.Texture == 2 ? 150 : 255;
            // bóng đổ mềm dưới bàn phím
            for (int i = 3; i >= 1; i--)
                using (var b = new SolidBrush(Color.FromArgb(16, 0, 0, 0)))
                using (var sp = Gfx.RR(KX - i * 0.8f, KY + 2 + i * 0.8f, KW + i * 1.6f, KH, 8 + i)) g.FillPath(b, sp);
            using (var path = Gfx.RR(KX, KY, KW, KH, 8))
            {
                using (var b = new LinearGradientBrush(body, Gfx.A(Gfx.Tint(kb.Body, 0.12f), bodyA), Gfx.A(Gfx.Shade(kb.Body, 0.8f), bodyA), 90f)) g.FillPath(b, path);
                if (kb.Texture == 1 || kb.Texture >= 3)
                {
                    var st = g.Save();
                    g.SetClip(path);
                    if (kb.Texture == 1) // vân gỗ
                        using (var p = new Pen(Gfx.A(Gfx.Shade(kb.Body, 0.68f), 150), 0.9f))
                            for (int i = 0; i < 10; i++)
                            {
                                float y = KY + 2 + i * 6f;
                                g.DrawBezier(p, KX, y, KX + KW * 0.3f, y + 3.5f, KX + KW * 0.65f, y - 3, KX + KW, y + 1.5f);
                            }
                    else if (kb.Texture == 4) // sợi carbon: ô đan chéo nhỏ
                        using (var lt = new SolidBrush(Color.FromArgb(26, 255, 255, 255)))
                            for (float yy = KY; yy < KY + KH; yy += 2.4f)
                                for (float xx = KX + ((int)((yy - KY) / 2.4f) % 2) * 2.4f; xx < KX + KW; xx += 4.8f)
                                    g.FillRectangle(lt, xx, yy, 2.4f, 1.2f);
                    else if (kb.Texture == 5) // cẩm thạch: vân xám mảnh uốn lượn
                    {
                        using (var p = new Pen(Gfx.A(Gfx.Shade(kb.Body, 0.62f), 120), 0.7f))
                        using (var p2 = new Pen(Gfx.A(Gfx.C("C9A44C"), 90), 0.5f))
                        {
                            g.DrawBezier(p, KX, KY + KH * 0.2f, KX + KW * 0.25f, KY + KH * 0.55f, KX + KW * 0.45f, KY - 4, KX + KW * 0.7f, KY + KH * 0.6f);
                            g.DrawBezier(p, KX + KW * 0.3f, KY + KH, KX + KW * 0.5f, KY + KH * 0.4f, KX + KW * 0.8f, KY + KH * 1.1f, KX + KW, KY + KH * 0.3f);
                            g.DrawBezier(p2, KX + KW * 0.1f, KY + KH, KX + KW * 0.2f, KY + KH * 0.5f, KX + KW * 0.35f, KY + KH * 0.9f, KX + KW * 0.5f, KY);
                        }
                    }
                    else // nhôm xước
                        using (var lt = new Pen(Color.FromArgb(30, 255, 255, 255), 0.6f))
                        using (var dk = new Pen(Color.FromArgb(18, 0, 0, 0), 0.6f))
                            for (int i = 0; KY + i * 1.3f < KY + KH; i++)
                                g.DrawLine(i % 2 == 0 ? lt : dk, KX, KY + i * 1.3f, KX + KW, KY + i * 1.3f);
                    g.Restore(st);
                }
            }
            using (var b = new SolidBrush(Gfx.A(kb.Texture == 2 ? Gfx.Tint(kb.Plate, 0.4f) : kb.Plate, kb.Texture == 2 ? 120 : 255)))
            using (var path = Gfx.RR(KX + 2.5f, KY + 2, KW - 5, KH - 6, 6)) g.FillPath(b, path);
            using (var p = new Pen(Color.FromArgb(kb.Texture == 2 ? 120 : 50, 255, 255, 255), 1f))
            using (var path = Gfx.RR(KX + 0.5f, KY + 0.5f, KW - 1, KH - 1, 8)) g.DrawPath(p, path);

            if (!noCaps) PaintCaps(g, kb, keys, tt, rest ? 0 : 1);
        }

        // mode 0: mọi phím ở trạng thái nghỉ (để lưu sẵn), 1: vẽ đủ, 2: chỉ vẽ các phím đang sáng (phủ lên ảnh lưu sẵn)
        static void PaintCaps(Graphics g, KbStyle kb, List<KeyCap> keys, float tt, int mode)
        {
            bool darkCaps = Gfx.Lum(kb.Cap) < 0.4f;
            using (var hi = new Pen(Color.FromArgb(darkCaps ? 35 : 120, 255, 255, 255), 0.8f))
            using (var neon = new Pen(Gfx.A(kb.Accent2, 80), 0.6f))
                for (int ki = 0; ki < keys.Count; ki++)
                {
                    var c = keys[ki];
                    float glow = mode == 0 ? 0 : c.Glow;
                    if (mode == 2 && glow <= 0) continue;
                    Color press;
                    Color top = CapColor(kb, c, tt, out press);
                    Color shade = c.Accent != 0 ? Gfx.Shade(top, 0.72f) : kb.CapShade;
                    float sink = 0, fxL = Fx == "" || mode == 0 ? 0 : KeyFx(c, ki, tt, out sink);
                    if (fxL > 0.01f)
                    {
                        Color fc = FxCol(kb, c, tt);
                        using (var b = new SolidBrush(Color.FromArgb((int)(80 * Math.Min(1f, fxL)), fc)))
                            g.FillEllipse(b, c.X - 4, c.Y - 4, c.W + 8, c.H + 8);
                        top = Gfx.Lerp(top, fc, Math.Min(1f, fxL) * 0.75f);
                    }
                    var kst = sink > 0.05f ? g.Save() : null;
                    if (kst != null) g.TranslateTransform(0, sink);
                    if (glow > 0)
                        using (var b = new SolidBrush(Color.FromArgb((int)(110 * glow), press)))
                            g.FillEllipse(b, c.X - 5, c.Y - 5, c.W + 10, c.H + 10);
                    if (!kb.LowProfile) using (var b = new SolidBrush(shade)) g.FillPath(b, c.Shade);
                    if (glow <= 0)
                    {
                        using (var b = new SolidBrush(top)) g.FillPath(b, c.Top);
                        if (kb.LowProfile) using (var p = new Pen(Gfx.A(shade, 200), 0.6f)) g.DrawPath(p, c.Top);
                        else g.DrawLine(hi, c.X + 1.8f, c.Y + 0.9f, c.X + c.W - 1.8f, c.Y + 0.9f);
                        if (kb.Neon) g.DrawPath(neon, c.Top);
                    }
                    else
                    {
                        using (var b = new SolidBrush(Gfx.Lerp(top, press, glow)))
                        using (var path = Gfx.RR(c.X, c.Y + glow * (kb.LowProfile ? 0.6f : 1.3f), c.W, c.H - 1.2f, 2.2f)) g.FillPath(b, path);
                    }
                    if (kst != null) g.Restore(kst);
                }
        }

        // ---------- Ảnh bàn phím lưu sẵn ----------
        // Thân + phím ở trạng thái nghỉ gần như không đổi giữa các khung hình, nên vẽ một lần ra ảnh theo đúng điểm ảnh màn hình,
        // các khung sau chỉ dán ảnh đó rồi vẽ đè những phím đang sáng. Vẽ lại khi đổi kiểu, cỡ, góc nghiêng hoặc sang phút mới (đồng hồ).
        public static bool CacheKeyboard = true;
        static Bitmap kbCache;
        static float[] kbCacheM;
        static int kbCacheSig, kbCacheX, kbCacheY;
        static KeyLayout kbCacheLay;
        static KbStyle kbCacheKb;

        static int StyleSig(KbStyle kb, KeyLayout lay, Graphics g)
        {
            unchecked
            {
                int h = 17;
                h = h * 31 + kb.Body.ToArgb(); h = h * 31 + kb.Plate.ToArgb(); h = h * 31 + kb.Cap.ToArgb(); h = h * 31 + kb.CapShade.ToArgb();
                h = h * 31 + kb.Accent1.ToArgb(); h = h * 31 + kb.Accent2.ToArgb(); h = h * 31 + kb.Press.ToArgb();
                h = h * 31 + kb.Glow; h = h * 31 + kb.Texture * 7 + (kb.CapFade ? 1 : 0) + (kb.LowProfile ? 2 : 0);
                h = h * 31 + (int)g.SmoothingMode * 13 + (int)g.PixelOffsetMode;
                h = h * 31 + (lay.HasExtras ? DateTime.Now.Hour * 60 + DateTime.Now.Minute : 0);
                return h;
            }
        }

        static bool PaintKeyboardCached(Graphics g, KbStyle kb, KeyLayout lay, float tt)
        {
            if (!CacheKeyboard || kb.Rgb) return false;
            if (Fx != "" && !((Fx == "gon" || Fx == "nay") && Ripples.Count == 0)) return false;
            float[] m;
            using (var tm = g.Transform) m = tm.Elements;
            var pts = new[] { new PointF(KX - 8, KY - 8), new PointF(KX + KW + 8, KY - 8), new PointF(KX - 8, KY + KH + 8), new PointF(KX + KW + 8, KY + KH + 8) };
            using (var tm = g.Transform) tm.TransformPoints(pts);
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            foreach (var p in pts) { x0 = Math.Min(x0, p.X); y0 = Math.Min(y0, p.Y); x1 = Math.Max(x1, p.X); y1 = Math.Max(y1, p.Y); }
            int bx = (int)Math.Floor(x0), by = (int)Math.Floor(y0), bw = (int)Math.Ceiling(x1) - bx, bh = (int)Math.Ceiling(y1) - by;
            if (bw <= 0 || bh <= 0 || bw > 6000 || bh > 4000) return false;
            int sig = StyleSig(kb, lay, g);
            bool same = kbCache != null && kbCacheKb == kb && kbCacheLay == lay && kbCacheSig == sig && kbCacheX == bx && kbCacheY == by
                && kbCache.Width == bw && kbCache.Height == bh && kbCacheM != null;
            if (same) for (int i = 0; i < 6; i++) if (Math.Abs(kbCacheM[i] - m[i]) > 1e-4f) { same = false; break; }
            if (!same)
            {
                if (kbCache == null || kbCache.Width != bw || kbCache.Height != bh)
                {
                    if (kbCache != null) kbCache.Dispose();
                    if (kbBase != null) kbBase.Dispose();
                    kbCache = new Bitmap(bw, bh, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                    kbBase = new Bitmap(bw, bh, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                }
                for (int pass = 0; pass < 2; pass++)
                    using (var cg = Graphics.FromImage(pass == 0 ? kbCache : kbBase))
                    {
                        cg.Clear(Color.Transparent);
                        cg.SmoothingMode = g.SmoothingMode; cg.PixelOffsetMode = g.PixelOffsetMode;
                        cg.TextRenderingHint = g.TextRenderingHint; cg.InterpolationMode = g.InterpolationMode;
                        using (var cm = new Matrix(m[0], m[1], m[2], m[3], m[4] - bx, m[5] - by)) cg.Transform = cm;
                        PaintKeyboard(cg, kb, lay.Keys, tt, true, pass == 1);
                        if (lay.HasExtras && pass == 0) PaintExtras(cg, kb, lay, tt);
                    }
                kbCacheKb = kb; kbCacheLay = lay; kbCacheSig = sig; kbCacheX = bx; kbCacheY = by; kbCacheM = m;
            }
            // Phím đang sáng: vùng quanh các phím đó không dán ảnh lưu sẵn mà dán ảnh thân (không phím) rồi vẽ lại mọi phím chạm vùng đó
            // như bình thường, nên kết quả giống hệt vẽ cả bàn phím (phím lún xuống, quầng sáng tràn sang phím bên cạnh).
            List<RectangleF> lit = null;
            foreach (var c in lay.Keys)
                if (c.Glow > 0)
                {
                    if (lit == null) lit = new List<RectangleF>();
                    lit.Add(new RectangleF(c.X - 7, c.Y - 7, c.W + 14, c.H + 14));
                }
            var dst = new Rectangle(bx, by, bw, bh);
            Region litRgn = null;
            if (lit != null) { litRgn = new Region(lit[0]); for (int i = 1; i < lit.Count; i++) litRgn.Union(lit[i]); }
            try
            {
                var st = g.Save();
                if (litRgn != null) g.SetClip(litRgn, CombineMode.Exclude);
                Blit(g, kbCache, dst);
                g.Restore(st);
                if (litRgn == null) return true;

                var keys = new List<KeyCap>();
                foreach (var c in lay.Keys)
                {
                    var kr = new RectangleF(c.X - 6, c.Y - 6, c.W + 12, c.H + 12);
                    foreach (var r in lit) if (kr.IntersectsWith(r)) { keys.Add(c); break; }
                }
                st = g.Save();
                g.SetClip(litRgn, CombineMode.Intersect);
                Blit(g, kbBase, dst);
                PaintCaps(g, kb, keys, tt, 1);
                if (lay.HasExtras) PaintExtras(g, kb, lay, tt);
                g.Restore(st);
                return true;
            }
            finally { if (litRgn != null) litRgn.Dispose(); }
        }

        // dán ảnh đúng từng điểm ảnh màn hình (bỏ phép biến đổi đang dùng)
        static void Blit(Graphics g, Bitmap bmp, Rectangle dst)
        {
            var st = g.Save();
            g.ResetTransform();
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(bmp, dst, 0, 0, dst.Width, dst.Height, GraphicsUnit.Pixel);
            g.Restore(st);
        }
        static Bitmap kbBase;

        // Màn hình nhỏ hiện giờ thật, núm xoay bạc, 3 đèn báo
        static void PaintExtras(Graphics g, KbStyle kb, KeyLayout lay, float tt)
        {
            // 3 đèn báo cạnh Esc
            for (int i = -1; i <= 1; i++)
                using (var b = new SolidBrush(Gfx.A(Gfx.C("6FB7FF"), 220)))
                    g.FillEllipse(b, lay.Leds.X - 1f, lay.Leds.Y + i * lay.Pitch * 0.22f - 1f, 2f, 2f);

            // màn hình
            var r = lay.Screen;
            using (var p = Gfx.RR(r.X - 0.8f, r.Y - 0.8f, r.Width + 1.6f, r.Height + 1.6f, 1.6f))
            using (var b = new SolidBrush(Gfx.C("C9CDD4"))) g.FillPath(b, p);
            using (var p = Gfx.RR(r.X, r.Y, r.Width, r.Height, 1.2f))
            using (var b = new SolidBrush(Gfx.C("0E1220"))) g.FillPath(b, p);
            float fs = Math.Max(3f, r.Height * 0.42f);
            using (var f = new Font("Segoe UI", fs, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var b = new SolidBrush(Gfx.C("E8F1FF")))
            {
                var fmt = StringFormat.GenericTypographic;
                string time = DateTime.Now.ToString("HH:mm");
                SizeF ts = g.MeasureString(time, f, 100, fmt);
                g.DrawString(time, f, b, r.X + (r.Width - ts.Width) / 2, r.Y + r.Height * 0.12f, fmt);
            }
            // dải trạng thái màu dưới giờ
            float bw = r.Width * 0.18f, by = r.Bottom - r.Height * 0.26f;
            string[] cols = { "FFD34D", "6FE38A", "6FB7FF", "FF7FA8" };
            for (int i = 0; i < 4; i++)
                using (var b = new SolidBrush(Gfx.C(cols[i])))
                    g.FillRectangle(b, r.X + r.Width * 0.12f + i * (bw + r.Width * 0.02f), by, bw, r.Height * 0.12f);

            // núm xoay: viền tối, mặt bạc chuyển sắc, vạch chỉ, đốm sáng
            var c = lay.Knob; float rr = lay.KnobR;
            using (var b = new SolidBrush(Color.FromArgb(70, 0, 0, 0))) g.FillEllipse(b, c.X - rr - 0.5f, c.Y - rr + 1f, rr * 2 + 1f, rr * 2 + 1f);
            using (var b = new LinearGradientBrush(new RectangleF(c.X - rr, c.Y - rr, rr * 2, rr * 2), Gfx.C("FBFCFE"), Gfx.C("9AA1AC"), 60f))
                g.FillEllipse(b, c.X - rr, c.Y - rr, rr * 2, rr * 2);
            using (var p = new Pen(Gfx.C("7E8591"), 0.7f)) g.DrawEllipse(p, c.X - rr, c.Y - rr, rr * 2, rr * 2);
            using (var p = new Pen(Color.FromArgb(120, 255, 255, 255), 0.8f)) g.DrawEllipse(p, c.X - rr * 0.68f, c.Y - rr * 0.68f, rr * 1.36f, rr * 1.36f);
            using (var p = new Pen(Gfx.C("5E6570"), 0.9f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                g.DrawLine(p, c.X, c.Y - rr * 0.78f, c.X, c.Y - rr * 0.4f);
        }

        // Kiểu chuột (chỉ số = MouseShape)
        public const int MouseShapeCount = 8;
        public static string MouseShapeName(int i)
        {
            switch (i)
            {
                case 1: return L.T("Công thái học", "Ergonomic");
                case 2: return L.T("Esports", "Esports");
                case 3: return L.T("Tai mèo", "Cat ears");
                case 4: return L.T("Tròn", "Round");
                case 5: return L.T("Bi xoay", "Trackball");
                case 6: return L.T("Mỏng du lịch", "Slim travel");
                case 7: return L.T("Tổ ong siêu nhẹ", "Honeycomb");
                default: return L.T("Cổ điển", "Classic");
            }
        }

        static GraphicsPath MousePath(int shape)
        {
            var p = new GraphicsPath();
            switch (shape)
            {
                // chuột nằm bên trái bàn phím (tay trái cầm chuột), đầu chuột (nút bấm) quay lên trên
                case 1: // công thái học: lưng phình về một bên, có chỗ tựa ngón cái
                    p.AddClosedCurve(new[] { Gfx.P(38, 252), Gfx.P(29, 256), Gfx.P(26, 267), Gfx.P(29, 279), Gfx.P(38, 284),
                        Gfx.P(48, 282), Gfx.P(53, 276), Gfx.P(50, 265), Gfx.P(46, 256) }, 0.5f);
                    break;
                case 2: // esports: thon, đối xứng, eo nhẹ
                case 7: // tổ ong: cùng dáng esports
                    p.AddClosedCurve(new[] { Gfx.P(38, 252), Gfx.P(31.5f, 254.5f), Gfx.P(29.5f, 262), Gfx.P(30.5f, 270), Gfx.P(29.8f, 277),
                        Gfx.P(33, 282.5f), Gfx.P(38, 284), Gfx.P(43, 282.5f), Gfx.P(46.2f, 277), Gfx.P(45.5f, 270), Gfx.P(46.5f, 262), Gfx.P(44.5f, 254.5f) }, 0.5f);
                    break;
                case 3: // tai mèo
                    p.AddClosedCurve(new[] { Gfx.P(28.5f, 270), Gfx.P(28.5f, 260), Gfx.P(30, 255.5f), Gfx.P(30.5f, 247.5f), Gfx.P(35.5f, 252.5f),
                        Gfx.P(38, 252), Gfx.P(40.5f, 252.5f), Gfx.P(45.5f, 247.5f), Gfx.P(46, 255.5f), Gfx.P(47.5f, 260), Gfx.P(47.5f, 270),
                        Gfx.P(44, 279), Gfx.P(38, 282), Gfx.P(32, 279) }, 0.25f);
                    break;
                case 4: p.AddEllipse(26.5f, 256, 23, 24); break; // tròn dẹt
                case 5: // bi xoay: thân rộng, đuôi bầu
                    p.AddClosedCurve(new[] { Gfx.P(38, 252), Gfx.P(30, 255), Gfx.P(26.5f, 265), Gfx.P(27, 276), Gfx.P(32, 283),
                        Gfx.P(38, 285), Gfx.P(44, 283), Gfx.P(49, 276), Gfx.P(49.5f, 265), Gfx.P(46, 255) }, 0.5f);
                    break;
                case 6: // mỏng du lịch: thuôn dài như viên thuốc
                    using (var rr = Gfx.RR(30.5f, 251, 15, 33, 7.5f)) p.AddPath(rr, false);
                    break;
                default: // cổ điển: hình quả trứng, đầu hơi hẹp
                    p.AddClosedCurve(new[] { Gfx.P(38, 253), Gfx.P(31, 256), Gfx.P(28, 265), Gfx.P(28.5f, 275), Gfx.P(32.5f, 281.5f),
                        Gfx.P(38, 283.5f), Gfx.P(43.5f, 281.5f), Gfx.P(47.5f, 275), Gfx.P(48, 265), Gfx.P(45, 256) }, 0.5f);
                    break;
            }
            return p;
        }

        static void PaintMouse(Graphics g, KbStyle kb, float clickL, float clickR, float clickM, float tt = 0)
        {
            int shape = kb.MouseShape;
            using (var path = MousePath(shape))
            {
                RectangleF r = path.GetBounds();
                Color col = kb.MouseCol;
                bool dark = Gfx.Lum(col) < 0.3f;
                Color shadeCol = Gfx.Shade(col, dark ? 0.5f : 0.78f), rim = Gfx.Shade(col, dark ? 0.4f : 0.6f);
                float cx = r.X + r.Width / 2, my = r.Y + r.Height * (shape == 4 ? 0.4f : 0.43f);

                // dây chuột: hai lớp (tối + vệt sáng) cho tròn trịa
                float bx = cx, by = r.Bottom - 2;
                if (!kb.Wireless)
                {
                    using (var p = new Pen(Gfx.C("55555E"), 2f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        g.DrawBezier(p, bx, by, bx + 1, by + 8, bx - 6, by + 10, bx - 4, by + 20);
                    using (var p = new Pen(Color.FromArgb(90, 255, 255, 255), 0.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        g.DrawBezier(p, bx - 0.4f, by + 1, bx + 0.6f, by + 8, bx - 6.4f, by + 9.6f, bx - 4.4f, by + 19.5f);
                }
                Color ml = kb.MouseLight == 1 ? Gfx.Hsv(tt * 0.2f, 0.75f, 1f) : kb.Press;
                if (kb.MouseLight > 0) // quầng đèn dưới chuột
                    for (int k = 0; k < 3; k++)
                        using (var b = new SolidBrush(Color.FromArgb(28 + k * 16, ml)))
                            g.FillEllipse(b, r.X - 6 + k * 2.5f, r.Bottom - 7 + k * 1.2f, r.Width + 12 - k * 5, 12 - k * 2.4f);
                // bóng đổ mềm
                for (int k = 0; k < 3; k++)
                    using (var b = new SolidBrush(Color.FromArgb(16 + k * 10, 0, 0, 0)))
                        g.FillEllipse(b, r.X - 2 + k, r.Bottom - 4 + k * 0.5f, r.Width + 4 - 2 * k, 7 - k);
                // viền dưới (độ dày thân chuột)
                using (var sh = (GraphicsPath)path.Clone())
                using (var m = new Matrix())
                {
                    m.Translate(0, 1.6f);
                    sh.Transform(m);
                    using (var b = new SolidBrush(shadeCol)) g.FillPath(b, sh);
                }
                // mặt trên: sáng ở đầu, đậm dần về đuôi
                using (var b = new LinearGradientBrush(new RectangleF(r.X, r.Y - 1, r.Width, r.Height + 2), Gfx.Tint(col, dark ? 0.18f : 0.3f), Gfx.Shade(col, dark ? 0.85f : 0.93f), 90f))
                    g.FillPath(b, path);

                var st = g.Save();
                g.SetClip(path);
                // vệt bóng sáng cong bên trái + bóng tối mép phải: nhìn ra mặt cong
                using (var hl = new GraphicsPath())
                {
                    hl.AddEllipse(r.X + r.Width * 0.08f, r.Y + r.Height * 0.12f, r.Width * 0.42f, r.Height * 0.62f);
                    using (var b = new PathGradientBrush(hl) { CenterColor = Color.FromArgb(dark ? 60 : 120, 255, 255, 255), SurroundColors = new[] { Color.FromArgb(0, 255, 255, 255) } })
                        g.FillPath(b, hl);
                }
                using (var sd = new GraphicsPath())
                {
                    sd.AddEllipse(r.Right - r.Width * 0.3f, r.Y + r.Height * 0.2f, r.Width * 0.5f, r.Height * 0.9f);
                    using (var b = new PathGradientBrush(sd) { CenterColor = Color.FromArgb(dark ? 50 : 34, 0, 0, 0), SurroundColors = new[] { Color.FromArgb(0, 0, 0, 0) } })
                        g.FillPath(b, sd);
                }
                if (clickL > 0) using (var b = new SolidBrush(Gfx.A(ClickLCol, (int)(255 * clickL)))) g.FillRectangle(b, r.X, r.Y, cx - r.X, my - r.Y);
                if (clickR > 0) using (var b = new SolidBrush(Gfx.A(ClickRCol, (int)(255 * clickR)))) g.FillRectangle(b, cx, r.Y, r.Right - cx, my - r.Y);
                // khe nút: rãnh tối + gờ sáng; mép nút cong nhẹ
                Color seam = kb.Neon || kb.Rgb ? Gfx.A(kb.Accent2, 210) : Gfx.A(rim, 200);
                using (var p = new Pen(seam, 0.9f))
                using (var lp = new Pen(Color.FromArgb(dark ? 40 : 110, 255, 255, 255), 0.5f))
                {
                    g.DrawLine(p, cx, r.Y, cx, my);
                    g.DrawLine(lp, cx + 0.7f, r.Y + 1, cx + 0.7f, my - 0.5f);
                    g.DrawBezier(p, r.X, my + 1.2f, cx - r.Width * 0.2f, my - 0.6f, cx + r.Width * 0.2f, my - 0.6f, r.Right, my + 1.2f);
                    g.DrawBezier(lp, r.X, my + 1.9f, cx - r.Width * 0.2f, my + 0.1f, cx + r.Width * 0.2f, my + 0.1f, r.Right, my + 1.9f);
                }
                // tổ ong: lỗ lục giác ở lưng chuột
                if (shape == 7)
                    using (var hole = new SolidBrush(Gfx.Shade(col, dark ? 0.35f : 0.55f)))
                        for (int row = 0; row < 4; row++)
                            for (int c2 = -2; c2 <= 2; c2++)
                            {
                                float hx = cx + c2 * 3.4f + (row % 2) * 1.7f, hy = my + 4.5f + row * 3f;
                                if (!path.IsVisible(hx, hy)) continue;
                                var hex = new PointF[6];
                                for (int i = 0; i < 6; i++) { double a = Math.PI / 3 * i + Math.PI / 6; hex[i] = Gfx.P(hx + 1.25f * (float)Math.Cos(a), hy + 1.25f * (float)Math.Sin(a)); }
                                g.FillPolygon(hole, hex);
                            }
                g.Restore(st);

                // nút bên hông (bên ngón cái)
                if (shape == 0 || shape == 1 || shape == 2 || shape == 7)
                    using (var b = new SolidBrush(Gfx.Shade(col, dark ? 1.6f : 0.72f)))
                        for (int i = 0; i < 2; i++)
                            using (var sb = Gfx.RR(r.X + 0.6f, my + 1.5f + i * 4.2f, 1.6f, 3.4f, 0.8f)) g.FillPath(b, sb);
                // con lăn: rãnh tối, bánh xe có khía
                Color wheel = kb.Rgb ? Gfx.Hsv(0.55f, 0.7f, 1f) : (kb.Neon ? kb.Accent1 : Gfx.C(dark ? "4A4A52" : "5A5A63"));
                if (clickM > 0) wheel = Gfx.Lerp(wheel, ClickMCol, clickM);
                if (clickM > 0) using (var b = new SolidBrush(Gfx.A(ClickMCol, (int)(110 * clickM)))) g.FillEllipse(b, cx - 5, r.Y + 2.5f, 10, 10);
                float wy = r.Y + (shape == 4 ? 5.5f : 4f);
                using (var b = new SolidBrush(Gfx.Shade(col, 0.45f))) using (var slot = Gfx.RR(cx - 2.3f, wy - 0.6f, 4.6f, 7.4f, 2.2f)) g.FillPath(b, slot);
                using (var wp = Gfx.RR(cx - 1.6f, wy, 3.2f, 6.2f, 1.6f))
                using (var b = new LinearGradientBrush(new RectangleF(cx - 1.6f, wy, 3.2f, 6.2f), Gfx.Tint(wheel, 0.35f), Gfx.Shade(wheel, 0.7f), 0f))
                    g.FillPath(b, wp);
                float roll = (tt * 6) % 1.2f;
                using (var rib = new Pen(Color.FromArgb(110, 0, 0, 0), 0.35f))
                    for (float ry = wy + 0.6f + roll; ry < wy + 5.8f; ry += 1.2f) g.DrawLine(rib, cx - 1.3f, ry, cx + 1.3f, ry);
                if (shape == 3) // lòng tai hồng
                    using (var b = new SolidBrush(Gfx.A(Gfx.C("FF9EC0"), 200)))
                    {
                        g.FillPolygon(b, new[] { Gfx.P(31.2f, 254.5f), Gfx.P(31.5f, 250), Gfx.P(34.2f, 253) });
                        g.FillPolygon(b, new[] { Gfx.P(44.8f, 254.5f), Gfx.P(44.5f, 250), Gfx.P(41.8f, 253) });
                    }
                if (shape == 5) // viên bi: tròn bóng, màu điểm nhấn
                {
                    float br = 4.6f, bcx = cx + 1.5f, bcy = r.Y + r.Height * 0.68f;
                    using (var b = new SolidBrush(Gfx.Shade(col, 0.45f))) g.FillEllipse(b, bcx - br - 0.8f, bcy - br - 0.8f, 2 * br + 1.6f, 2 * br + 1.6f);
                    using (var bp = new GraphicsPath())
                    {
                        bp.AddEllipse(bcx - br, bcy - br, 2 * br, 2 * br);
                        using (var b = new PathGradientBrush(bp) { CenterPoint = Gfx.P(bcx - br * 0.35f, bcy - br * 0.4f), CenterColor = Gfx.Tint(kb.Accent1, 0.55f), SurroundColors = new[] { Gfx.Shade(kb.Accent1, 0.6f) } })
                            g.FillPath(b, bp);
                    }
                    using (var b = new SolidBrush(Color.FromArgb(220, 255, 255, 255))) g.FillEllipse(b, bcx - br * 0.55f, bcy - br * 0.6f, br * 0.5f, br * 0.4f);
                }
                if (shape == 6) // mỏng du lịch: dải nhôm giữa thân
                    using (var p = new Pen(Color.FromArgb(dark ? 60 : 90, 255, 255, 255), 0.8f)) g.DrawLine(p, cx, my + 3, cx, r.Bottom - 5);
                if (kb.MouseLight > 0) // logo sáng ở lòng bàn tay
                    using (var b = new SolidBrush(Gfx.A(ml, 230))) g.FillEllipse(b, cx - 2, r.Y + r.Height * 0.66f, 4, 4);
                if (shape == 2 || shape == 7) // dải đèn bên hông
                    using (var p = new Pen(Gfx.A(kb.Press, 210), 1.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        g.DrawArc(p, r.X + 1.2f, r.Y + 6, r.Width - 2.4f, r.Height - 10, 150, 60);
                // viền mảnh quanh thân cho nét gọn
                using (var p = new Pen(Gfx.A(rim, dark ? 160 : 120), 0.6f) { LineJoin = LineJoin.Round }) g.DrawPath(p, path);
            }
        }
        // Ảnh một con chuột phóng to (xem trước các kiểu chuột)
        public static Bitmap MousePreview(KbStyle kb, int shape, int size)
        {
            var k = kb.Clone(); k.MouseShape = shape;
            var bmp = new Bitmap(size, size);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                var src = new RectangleF(20, 244, 36, 50);
                float sc = Math.Min(size / src.Width, size / src.Height);
                g.TranslateTransform((size - src.Width * sc) / 2, (size - src.Height * sc) / 2);
                g.ScaleTransform(sc, sc); g.TranslateTransform(-src.X, -src.Y);
                PaintMouse(g, k, 0, 0, 0, 0);
            }
            return bmp;
        }
        // Ảnh bàn phím + chuột thu nhỏ cho ô chọn mẫu
        public static Bitmap Preview(KbStyle kb, int w, int h)
        {
            var bmp = new Bitmap(w, h);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                var src = new RectangleF(22, 218, 224, 74);
                float s = Math.Min(w / src.Width, h / src.Height);
                g.TranslateTransform((w - src.Width * s) / 2, (h - src.Height * s) / 2);
                g.ScaleTransform(s, s);
                g.TranslateTransform(-src.X, -src.Y);
                Paint(g, kb, previewLayout, 0.6f, 0, 0);
            }
            return bmp;
        }
    }
}
