// Ngoại hình mèo: nhân vật từ ảnh PNG, màu lông và giống mèo, phụ kiện, đồ dịp lễ, vẽ mèo nhỏ (MiniCat).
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
        // Chi tiết người dùng tự chỉnh (Cài đặt › Mèo › Chi tiết, cửa sổ Tô màu). Empty / 0 = theo giống
        public Color EarIn = Color.Empty, Eye2 = Color.Empty;   // lòng tai; màu mắt phải (mắt hai màu)
        public int EyeStyle, Shape;                              // kiểu mắt, dáng mèo (xem các hàm tên bên dưới)
        public CatColors Clone() { return (CatColors)MemberwiseClone(); }
        public static float HeadScale(int shape) { return shape == 1 ? 1.04f : shape == 2 ? 0.95f : shape == 3 ? 1.22f : shape == 4 ? 1.1f : 1f; }
        public void SetFaceInk(Color c) { faceCol = c; eyeInkCol = c; }
        // kiểu tai: 0 theo giống, 1 nhọn, 2 cụp, 3 nhỏ tròn, 4 to, 5 chóp lông
        public void SetEars(int e) { if (e <= 0) return; Fold = e == 2; SmallEars = e == 3; BigEars = e == 4; Lynx = e == 5; }
        public static string[] EyeStyleNames() { return new[] { L.T("Theo giống", "By breed"), L.T("Hạt nút", "Button"), L.T("To long lanh", "Big & sparkly"), L.T("Hạnh nhân", "Almond"), L.T("Tròn có tròng", "Round iris") }; }
        public static string[] ShapeNames() { return new[] { L.T("Chuẩn", "Standard"), L.T("Mũm mĩm", "Chubby"), L.T("Thon gọn", "Slim"), L.T("Chibi đầu to", "Chibi"), L.T("Mèo con", "Kitten") }; }
        public static string[] EarNames() { return new[] { L.T("Theo giống", "By breed"), L.T("Nhọn", "Pointy"), L.T("Cụp", "Folded"), L.T("Nhỏ tròn", "Small round"), L.T("To", "Big"), L.T("Chóp lông", "Tufted") }; }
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
            // ----- giống mèo khắp thế giới -----
            P("birman",  "Birman",         "Birman",          "F7EFE2", "6B5244", PatPoint, "6B5244", eye: "5EB8F0", fluffy: true, face: "2A2626"),
            P("himalaya","Himalaya",       "Himalayan",       "FBF4EA", "5A4034", PatPoint, "5A4034", eye: "5EB8F0", fluffy: true, face: "2A2626").With(small: true),
            P("balinese","Balinese",       "Balinese",        "FBF6EE", "4E372C", PatPoint, "4E372C", eye: "5EB8F0", fluffy: true, face: "2A2626").With(big: true),
            P("tonkin",  "Tonkinese",      "Tonkinese",       "D9C2A6", "6E5240", PatPoint, "6E5240", eye: "4FC8C0", face: "2A2626"),
            P("snowshoe","Snowshoe",       "Snowshoe",        "F5EDE2", "5A4638", PatPoint, "5A4638", eye: "5EB8F0", face: "2A2626"),
            P("exotic",  "Exotic mặt tịt", "Exotic Shorthair","F2D7B0", "D9B98A", PatSolid, eye: "F0A04B").With(small: true),
            P("norway",  "Rừng Na Uy",     "Norwegian Forest","C9B9A6", "5E5246", PatTabby, "FFFFFF", fluffy: true, eye: "9BD35A").With(lynx: true),
            P("siberia", "Siberia",        "Siberian",        "D2B48C", "7A5A3A", PatTabby, fluffy: true, eye: "C9C24A").With(lynx: true),
            P("toyger",  "Toyger vằn hổ",  "Toyger",          "F2A65A", "5A3218", PatTabby, eye: "C9C24A"),
            P("mau",     "Ai Cập Mau",     "Egyptian Mau",    "D6D8D2", "3E3E3A", PatSpots, "3E3E3A", eye: "9BD35A"),
            P("ocicat",  "Ocicat",         "Ocicat",          "E3C9A0", "5A3A20", PatSpots, "5A3A20", eye: "C9A24A"),
            P("savannah","Savannah",       "Savannah",        "E8C27A", "3A2A1A", PatSpots, "3A2A1A", eye: "C9C24A").With(big: true),
            P("angora",  "Angora Thổ Nhĩ Kỳ","Turkish Angora","FFFFFF", "E2E2E8", PatSolid, fluffy: true, eye: "6FB7FF"),
            P("van",     "Van Thổ Nhĩ Kỳ", "Turkish Van",     "FFFFFF", "D9822B", PatPoint, "D9822B", eye: "F0A04B", face: "2A2626"),
            P("bombay",  "Bombay",         "Bombay",          "1E1A1D", "0E0C0F", PatSolid, eye: "D98C2B", face: "F3E9E2"),
            P("chartreux","Chartreux",     "Chartreux",       "8E9AAA", "6A7585", PatSolid, eye: "F08C2B"),
            P("korat",   "Korat Thái",     "Korat",           "A3AEBD", "7F8A9A", PatSolid, eye: "7CCB6B"),
            P("nebelung","Nebelung",       "Nebelung",        "9AA7BA", "77849A", PatSolid, fluffy: true, eye: "7CCB6B"),
            P("burmese", "Miến Điện",      "Burmese",         "6E4B36", "4E3424", PatSolid, eye: "F0C24B", face: "F3E9E2"),
            P("oriental","Phương Đông",    "Oriental",        "8A5A3C", "6A4028", PatSolid, eye: "8FD14F", face: "F3E9E2").With(big: true),
            P("somali",  "Somali",         "Somali",          "C98B53", "8A5530", PatSolid, fluffy: true, eye: "C9C24A").With(big: true),
            P("devon",   "Devon Rex",      "Devon Rex",       "D9CFC2", "A89A88", PatSolid, eye: "F0C24B").With(big: true),
            P("singapura","Singapura",     "Singapura",       "D9B48A", "8A6440", PatSolid, eye: "B8C85A").With(big: true),
            P("japanbob","Cộc đuôi Nhật",  "Japanese Bobtail","FFFFFF", "A8A8AE", PatCalico, "E5873A", "2F2A2D", eye: "F0C24B"),
            P("trangxanh","Trắng mắt xanh","White, blue eyes","FFFFFF", "D6D6DC", PatSolid, eye: "6FB7FF"),
            P("bacha",   "Bạc hà",         "Mint",            "C8F0E2", "6CC5A6"),
            P("oaihuong","Oải hương",      "Lavender",        "E2D5FF", "9C82E0"),
        };
        public static CatColors Find(string id) { foreach (var c in All) if (c.Id == id) return c; return null; }
        public static CatColors Custom(string fur, string stripe) { return P("custom", "Tùy chỉnh", "Custom", fur, stripe); }
    }

    // Phụ kiện đeo cho mèo: đồ đội đầu, đồ đeo cổ, kính, trang phục (ô 0 → 3)
    class CatAcc
    {
        public string Head = "", Neck = "", Face = "", Body = "";
        public string Num = "";   // số áo bóng đá ("" = số mặc định)
        public Color HeadCol = Color.Empty, NeckCol = Color.Empty, FaceCol = Color.Empty, BodyCol = Color.Empty; // Empty = màu gốc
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
        public string Id(int slot) { return slot == 0 ? Head : slot == 1 ? Neck : slot == 2 ? Face : Body; }
        public Color Col(int slot) { return slot == 0 ? HeadCol : slot == 1 ? NeckCol : slot == 2 ? FaceCol : BodyCol; }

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
                case "taitho": return Gfx.C("FFFFFF");
                case "caoboi": return Gfx.C("B9773E");
                case "chongchong": return Gfx.C("E5484D");
                case "dautay": return Gfx.C("F0476A");
                case "mattim": return Gfx.C("F0476A");
                case "vongkeo": return Gfx.C("FF9EC0");
                case "kinhmeo": return Gfx.C("D94A7A");
                case "kinhphicong": return Gfx.C("D9A520");
                case "kinhvuong": return Gfx.C("2A2626");
                case "kinhsao": return Gfx.C("FFC83D");
                case "kinhpixel": return Gfx.C("1E1A1E");
                case "aothun": return Gfx.C("6EC6E8");
                case "aosoc": return Gfx.C("2F4A8A");
                case "hoodie": return Gfx.C("F59CBB");
                case "aolen": return Gfx.C("D9534F");
                case "aophao": return Gfx.C("F5A142");
                case "vay": return Gfx.C("B996F2");
                case "aomua": return Gfx.C("FFD43B");
                case "dongu": return Gfx.C("A9D2F7");
                case "yem": return Gfx.C("4F7CC3");
                case "sieunhan": return Gfx.C("3D6BE0");
                case "bomber": return Gfx.C("6E8B5A");
                case "yukata": return Gfx.C("33508F");
                case "khunglong": return Gfx.C("7CC576");
                case "phapsu": return Gfx.C("5B3FA0");
                case "vutru": return Gfx.C("F2F4F7");
                case "aodai": return Gfx.C("D93A3F");
                case "aogam": return Gfx.C("C8283C");
                case "congchua": return Gfx.C("F7A8C8");
                case "noel": return Gfx.C("D63A3A");
                case "thuythu": return Gfx.C("24407A");
                case "tapde": return Gfx.C("7FB6E8");
                case "ong": return Gfx.C("FFCB2E");
                case "thienthan": return Gfx.C("FFFFFF");
                case "hawaii": return Gfx.C("2BB3C0");
                case "hiepsi": return Gfx.C("B8C2CC");
                case "bingo": return Gfx.C("F28C28");
                case "dokylan": return Gfx.C("F4EEFF");
                case "vaydautay": return Gfx.C("E8384F");
                case "jersey": return Gfx.C("2E6FD8");
                case "hoangtu": return Gfx.C("2B3A67");
                case "ninja": return Gfx.C("2C2F3A");
                case "cuopbien": return Gfx.C("7A4A2A");
                case "aobep": return Gfx.C("FFFFFF");
                case "bacsi": return Gfx.C("F7FBFF");
                case "gautruc": return Gfx.C("FFFFFF");
                case "tienca": return Gfx.C("3FBFB0");
                case "aocauvong": return Gfx.C("8C6DD8");
                case "vest": return Gfx.C("26262E");
                case "anhdao": return Gfx.C("FFD6E3");
                case "juve": return Gfx.C("1E1E22");
                case "mu": return Gfx.C("D7191F");
                default: return Gfx.C("FFFFFF");
            }
        }
        // Món chưa mở khoá (phần thưởng thành tựu): CatForm gán hàm kiểm tra
        public static Func<string, bool> IsLocked = delegate { return false; };
        public CatAcc Copy() { return (CatAcc)MemberwiseClone(); }
        public static readonly string[] HeadIds = { "", "no", "hoa", "ngoisao", "vonghoa", "vuongmien", "haoquang", "kylan", "mulen", "luoitrai", "mutiec", "phuthuy", "daubep", "tainghe", "nonla", "nguyetque", "taitho", "caoboi", "chongchong", "dautay" };
        public static readonly string[] NeckIds = { "", "chuong", "bandana", "nobuom", "cavat", "khan", "ngoctrai", "huychuong", "buaca", "mattim", "vongkeo" };
        public static readonly string[] FaceIds = { "", "kinhtron", "kinhram", "kinhtim", "kinh3d", "kinhmot", "matna", "kinhmeo", "kinhphicong", "kinhvuong", "kinhsao", "kinhpixel" };
        // 6 món cuối là quà theo mốc ngày dùng app (khoá tới khi đạt thành tựu dayN)
        public static readonly string[] BodyIds = { "", "aothun", "aosoc", "hoodie", "aolen", "aophao", "vay", "aomua", "dongu", "yem", "sieunhan",
            "aogam", "congchua", "noel", "thuythu", "tapde", "ong", "thienthan", "hawaii", "hiepsi", "bingo", "dokylan", "vaydautay", "jersey",
            "hoangtu", "ninja", "cuopbien", "aobep", "bacsi", "gautruc", "tienca", "aocauvong", "vest", "anhdao", "juve", "mu",
            "bomber", "yukata", "khunglong", "phapsu", "vutru", "aodai" };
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
                case "taitho": return L.T("Tai thỏ", "Bunny ears");
                case "caoboi": return L.T("Mũ cao bồi", "Cowboy hat");
                case "chongchong": return L.T("Mũ chong chóng", "Propeller cap");
                case "dautay": return L.T("Mũ dâu tây", "Strawberry hat");
                case "mattim": return L.T("Dây chuyền tim", "Heart locket");
                case "vongkeo": return L.T("Vòng kẹo", "Candy necklace");
                case "kinhmeo": return L.T("Kính mắt mèo", "Cat-eye glasses");
                case "kinhphicong": return L.T("Kính phi công", "Aviators");
                case "kinhvuong": return L.T("Kính gọng vuông", "Square frames");
                case "kinhsao": return L.T("Kính ngôi sao", "Star glasses");
                case "kinhpixel": return L.T("Kính pixel", "Pixel shades");
                case "aothun": return L.T("Áo thun", "T-shirt");
                case "aosoc": return L.T("Áo sọc thuỷ thủ", "Sailor stripes");
                case "hoodie": return L.T("Áo hoodie", "Hoodie");
                case "aolen": return L.T("Áo len cổ lọ", "Turtleneck sweater");
                case "aophao": return L.T("Áo phao", "Puffer jacket");
                case "vay": return L.T("Váy chấm bi", "Polka-dot dress");
                case "aomua": return L.T("Áo mưa", "Raincoat");
                case "dongu": return L.T("Đồ ngủ", "Pajamas");
                case "yem": return L.T("Quần yếm", "Overalls");
                case "sieunhan": return L.T("Siêu mèo có áo choàng", "Super cat with cape");
                case "bomber": return L.T("Áo bomber", "Bomber jacket");
                case "yukata": return L.T("Yukata", "Yukata");
                case "khunglong": return L.T("Đồ khủng long", "Dino suit");
                case "phapsu": return L.T("Áo choàng pháp sư", "Wizard robe");
                case "vutru": return L.T("Đồ phi hành gia", "Astronaut suit");
                case "aodai": return L.T("Áo dài", "Áo dài");
                case "aogam": return L.T("Áo gấm Tết", "Lunar New Year brocade");
                case "congchua": return L.T("Váy công chúa", "Princess gown");
                case "noel": return L.T("Áo len Giáng sinh", "Christmas sweater");
                case "thuythu": return L.T("Đồ thuỷ thủ", "Sailor suit");
                case "tapde": return L.T("Váy tạp dề", "Apron dress");
                case "ong": return L.T("Đồ chú ong", "Bee costume");
                case "thienthan": return L.T("Thiên thần", "Angel");
                case "hawaii": return L.T("Áo hoa Hawaii", "Aloha shirt");
                case "hiepsi": return L.T("Giáp hiệp sĩ", "Knight armor");
                case "bingo": return L.T("Đồ bí ngô", "Pumpkin costume");
                case "dokylan": return L.T("Đồ kỳ lân", "Unicorn onesie");
                case "vaydautay": return L.T("Váy dâu tây", "Strawberry dress");
                case "jersey": return L.T("Áo bóng đá", "Football jersey");
                case "hoangtu": return L.T("Áo hoàng tử", "Prince jacket");
                case "ninja": return L.T("Đồ ninja", "Ninja outfit");
                case "cuopbien": return L.T("Đồ cướp biển", "Pirate outfit");
                case "aobep": return L.T("Áo đầu bếp", "Chef coat");
                case "bacsi": return L.T("Áo bác sĩ", "Doctor coat");
                case "gautruc": return L.T("Đồ gấu trúc", "Panda onesie");
                case "tienca": return L.T("Đồ tiên cá", "Mermaid outfit");
                case "aocauvong": return L.T("Áo len cầu vồng", "Rainbow sweater");
                case "vest": return L.T("Bộ vest", "Tuxedo");
                case "anhdao": return L.T("Váy hoa anh đào", "Cherry blossom dress");
                case "juve": return L.T("Áo Juventus", "Juventus kit");
                case "mu": return L.T("Áo MU", "Man United kit");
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

    static partial class MiniCat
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
        public const float BackPawX = -9f;   // chân trước phía sau (gõ phím bên kia)
        // Trạng thái vẽ tạm cho lần vẽ mèo kế tiếp (cửa sổ mèo đặt trước khi vẽ, vẽ xong trả về mặc định)
        public static float CoverK = 1f;     // đuôi vòng lên che mắt: 0 → 1
        public static float EyeSparkle;      // mắt to, sáng long lanh (đang rê chuột): 0 → 1
        public static bool TapBack;          // chân trước phía sau là chân gõ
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
            using (var outer = new Pen(Ink, tw + 2 * Line) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            using (var inner = new Pen(lk.TailFur, tw) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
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
            float headK = 1f;   // cỡ đầu theo dáng mèo (thân đổi theo khung, đáy thân vẫn ở y = 2)
            switch (lk.Shape)
            {
                case 1: body = new RectangleF(-14, -28 - breath, 51, 30 + breath); hind = new RectangleF(23, -10, 15, 10); headK = 1.04f; break; // mũm mĩm
                case 2: body = new RectangleF(-10, -23 - breath, 44, 25 + breath); hind = new RectangleF(23, -8, 12, 8); headK = 0.95f; break;  // thon gọn
                case 3: body = new RectangleF(-10, -21 - breath, 38, 23 + breath); hind = new RectangleF(19, -8, 12, 8); headK = 1.22f; break;  // chibi
                case 4: body = new RectangleF(-11, -22 - breath, 40, 24 + breath); hind = new RectangleF(20, -8, 12, 8); headK = 1.1f; break;   // mèo con
            }
            // đầu phóng to / thu nhỏ quanh cằm, để vẫn dính liền vào thân
            Matrix headM = null;
            if (headK != 1f) { headM = new Matrix(); headM.Translate(-16, -5); headM.Scale(headK, headK); headM.Translate(16, 5); }
            string outfit = acc != null ? acc.Body : "";
            Region wear = null;                             // vùng áo che
            if (outfit != "") AccGlow(g, acc, 3, tt);       // quầng sáng của áo nằm sau cả con mèo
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
            PointF[] earLs = (PointF[])earL.Clone(), earRs = (PointF[])earR.Clone();
            if (headM != null) { headM.TransformPoints(earLs); headM.TransformPoints(earRs); }
            var parts = new List<PointF[]> { earLs, earRs };
            // lông dài: viền đầu (hai bên má, cằm) và lưng gợn thành từng múi bông như đám mây
            var headPath = lk.Fluffy ? Fluff(head, 18, 2.6f, 0.15f) : EllipsePath(head);
            if (headM != null) headPath.Transform(headM);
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
                if (lk.Lynx && !(acc != null && (acc.Head == "mulen" || acc.Head == "daubep" || acc.Head == "dautay" || acc.Head == "chongchong"))) // mũ len trùm kín tai thì giấu chùm lông
                    foreach (var ear in parts.GetRange(0, 2))
                    {
                        // chùm lông nhọn trên chóp tai (lông xù)
                        var tip = ear[1];
                        g.FillPolygon(ink, new[] { Gfx.P(tip.X - 2.4f, tip.Y + 3), Gfx.P(tip.X + (tip.X < -16 ? -1.5f : 1.5f), tip.Y - 6), Gfx.P(tip.X + 2.4f, tip.Y + 3) });
                    }
                g.FillPath(fur, bodyPath); g.FillEllipse(fur, hind);
                BodyPattern(g, lk, body, hind);
                if (outfit != "") { Use(acc, 3, tt); shirtNum = acc.Num; wear = DrawOutfit(g, outfit, body, hind, headK, tt, lk.Fluffy); } // áo mặc trên lông, dưới đầu
                if (acc != null) { AccGlow(g, acc, 1, tt); Use(acc, 1, tt); DrawNeckAcc(g, acc.Neck, false); } // vòng cổ nằm sau đầu, chỉ lộ ra ở chỗ cổ
                // đầu nằm trước thân: viền đầu vẽ đè lên thân, rồi tai liền vào đầu
                g.DrawPath(ol, headPath);
                g.FillPath(fur, headPath);
                using (var round = new Pen(lk.Fur, 1f) { LineJoin = LineJoin.Round })
                    foreach (var pt in parts) { g.FillPolygon(fur, pt); g.DrawPolygon(round, pt); }
                var hst = g.Save();
                if (headM != null) g.MultiplyTransform(headM);
                HeadPattern(g, lk, head, earL, earR);
                // lòng tai: hồng (mèo lông tối) hoặc lông trắng (mèo lông xù), hoặc màu người dùng chọn
                if (!lk.Fold && (lk.EarIn != Color.Empty || lk.Dark || lk.Lynx || lk.BigEars))
                    using (var inner = new SolidBrush(lk.EarIn != Color.Empty ? lk.EarIn : lk.Lynx && lk.Patch != Color.Empty ? Gfx.A(lk.Patch, 230) : Gfx.A(Blush, 170)))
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
                g.Restore(hst);
                // đường đùi sau
                var tst = g.Save();
                if (wear != null) g.ExcludeClip(wear);            // áo che đùi thì không vẽ đường đùi lên áo
                using (var thin = new Pen(lk.Dark ? Gfx.Tint(lk.Fur, 0.3f) : Ink, 2f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    g.DrawArc(thin, 15, -18, 16, 18, 190, 110);
                g.Restore(tst);
            }

            var hst2 = g.Save();
            if (headM != null) g.MultiplyTransform(headM);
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
            g.Restore(hst2);
            if (headM != null) headM.Dispose();

            // hai chân trước: buông trên mép phím, chạy thì nhấp nhô so le, gõ thì nhấn xuống
            float sw = walking ? (float)Math.Sin(walk * Math.PI * 2) * 2.5f : 0;
            float tapA = TapBack ? 0 : tap, tapB = TapBack ? tap : 0;
            var pawA = new RectangleF(-33 + sw, -6 + tapA * 3, 13, 9);
            var pawB = new RectangleF(-18 - sw, -5 + tapB * 3, 13, 9);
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
                    // nối tròn: chân ngắn nên đường cong có chỗ gập; nối nhọn (mặc định) kéo chỗ gập thành gai dài tới 50 px
                    using (var legOut = new Pen(Ink, lw + 2 * Line) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                    using (var leg = new Pen(lk.PawFur, lw) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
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
                    g.FillEllipse(fur, pawB); g.DrawEllipse(ol, pawB); // chân kia vẫn nằm trên phím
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
                for (int s = 0; s < 4; s++) AccSparkle(g, acc, s, tt);
            }
            if (wear != null) wear.Dispose();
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
            // CoverK < 1: đuôi đang vòng từ sau lưng lên (nửa đầu), rồi duỗi ngang che mắt (nửa sau)
            float k1 = Gfx.Clamp(CoverK * 2, 0, 1), k2 = Gfx.Clamp(CoverK * 2 - 1, 0, 1);
            k1 = k1 * k1 * (3 - 2 * k1); k2 = k2 * k2 * (3 - 2 * k2);
            Func<PointF, PointF, float, PointF> mix = delegate(PointF a, PointF b, float k) { return Gfx.P(a.X + (b.X - a.X) * k, a.Y + (b.Y - a.Y) * k); };
            PointF a0 = mix(Gfx.P(30, -9), Gfx.P(30, -14), k1), a1 = mix(Gfx.P(44, -8), Gfx.P(38, -46), k1),
                   a2 = mix(Gfx.P(48, -24), Gfx.P(6, -40), k1), a3 = mix(Gfx.P(40, -32), Gfx.P(-6, -22.5f + sway), k1);
            PointF b1 = mix(a3, Gfx.P(-14, -17.5f), k2), b2 = mix(a3, Gfx.P(-30, -17 + sway), k2), b3 = mix(a3, Gfx.P(-41, -20 + sway), k2);
            using (var path = new GraphicsPath())
            {
                path.AddBezier(a0, a1, a2, a3);
                if (k2 > 0.01f) path.AddBezier(a3, b1, b2, b3);
                using (var outer = new Pen(Ink, tw + 2 * Line) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                using (var inner = new Pen(lk.TailFur, tw) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                {
                    g.DrawPath(outer, path);
                    g.DrawPath(inner, path);
                    if (lk.Pattern == CatColors.PatTabby)
                        using (var ring = new Pen(lk.Stripe, tw) { DashPattern = new[] { 0.55f, 0.75f } }) g.DrawPath(ring, path);
                }
            }
            using (var tip = new SolidBrush(lk.Stripe)) g.FillEllipse(tip, b3.X - tw / 2, b3.Y - tw / 2, tw, tw);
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

        // Chỗ đặt hiệu ứng cho từng món: 0 mũ (đỉnh đầu), 1 cổ (chỗ treo), 2 kính (hai mắt), 3 áo (giữa lưng)
        static PointF AccAnchor(int slot) { return slot == 0 ? Gfx.P(-16, -40) : slot == 1 ? NeckAt(38) : slot == 2 ? Gfx.P(-17, -19) : Gfx.P(16, -14); }
        static readonly float[] AccRadius = { 17, 10, 14, 24 };
        static readonly PointF[][] SparkAt = {
            new[] { Gfx.P(-13, -5), Gfx.P(12, -7), Gfx.P(0, -13), Gfx.P(-6, 3) },
            new[] { Gfx.P(7, -3), Gfx.P(-5, 6), Gfx.P(9, 9), Gfx.P(1, -7) },
            new[] { Gfx.P(-12, -4), Gfx.P(12, -4), Gfx.P(0, 6), Gfx.P(-4, -7) },
            new[] { Gfx.P(-2, -10), Gfx.P(14, -7), Gfx.P(6, 4), Gfx.P(19, 2) },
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
                    case "mattim": Band(g, Gfx.C("E8B83A"), 1.3f); break;
                    case "vongkeo":
                    {
                        // hạt kẹo nhiều màu, xen kẽ tròn và dẹt
                        Color[] cs = { M("FF9EC0"), Gfx.C("FFE066"), Gfx.C("8FD0FF"), Gfx.C("B8E986"), Gfx.C("E3D4FF") };
                        int k = 0;
                        for (int a = -6; a <= 66; a += 6, k++)
                        {
                            var q = NeckAt(a);
                            if (k % 2 == 0) Dot(g, cs[k / 2 % cs.Length], q.X, q.Y, 2.1f, 1f);
                            else using (var path = Gfx.RR(q.X - 1.6f, q.Y - 1.1f, 3.2f, 2.2f, 1f)) Outline(g, path, cs[(k + 3) % cs.Length], 0.9f);
                        }
                        break;
                    }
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
                case "mattim":
                {
                    // mặt dây hình tim, viền vàng, có móc treo
                    Dot(g, Gfx.C("E8B83A"), x + 0.6f, y + 0.8f, 1.1f, 0.9f);
                    using (var path = new GraphicsPath())
                    {
                        float hx = x + 0.6f, hy = y + 5.4f, r = 3.9f;
                        path.AddBezier(hx, hy + r, hx - r * 1.6f, hy, hx - r * 1.1f, hy - r * 1.2f, hx, hy - r * 0.4f);
                        path.AddBezier(hx, hy - r * 0.4f, hx + r * 1.1f, hy - r * 1.2f, hx + r * 1.6f, hy, hx, hy + r);
                        Outline(g, path, M("F0476A"), 1.2f);
                        using (var w = new SolidBrush(Color.FromArgb(210, 255, 255, 255))) g.FillEllipse(w, hx - r * 0.7f, hy - r * 0.5f, r * 0.45f, r * 0.45f);
                    }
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
                case "kinhmeo":
                {
                    // kính mắt mèo: khoé ngoài vểnh lên, đính hạt lấp lánh ở hai chóp
                    var col = M("D94A7A");
                    for (int i = 0; i < 2; i++)
                    {
                        float x = xs[i], o = i == 0 ? -1 : 1;   // o: phía ngoài
                        var tip = Gfx.P(x + o * 6.6f, -24.6f);
                        using (var path = new GraphicsPath())
                        {
                            path.AddBezier(Gfx.P(x - o * 4.6f, -21.4f), Gfx.P(x - o * 1f, -22.8f), Gfx.P(x + o * 3.2f, -23.2f), tip);
                            path.AddBezier(tip, Gfx.P(x + o * 6.2f, -20.5f), Gfx.P(x + o * 5.6f, -17.4f), Gfx.P(x + o * 4.4f, -15.8f));
                            path.AddBezier(Gfx.P(x + o * 4.4f, -15.8f), Gfx.P(x + o * 2.6f, -13.4f), Gfx.P(x - o * 2.8f, -13.4f), Gfx.P(x - o * 4.6f, -16f));
                            path.AddBezier(Gfx.P(x - o * 4.6f, -16f), Gfx.P(x - o * 5.6f, -18f), Gfx.P(x - o * 5.4f, -20.4f), Gfx.P(x - o * 4.6f, -21.4f));
                            path.CloseFigure();
                            using (var lens = new SolidBrush(Gfx.A(Gfx.Tint(col, 0.7f), 90))) g.FillPath(lens, path);
                            using (var ol = new Pen(Ink, 3.4f) { LineJoin = LineJoin.Round }) g.DrawPath(ol, path);
                            using (var fr = new Pen(col, 1.8f) { LineJoin = LineJoin.Round }) g.DrawPath(fr, path);
                        }
                        Star(g, Color.White, tip.X - o * 0.6f, tip.Y + 1f, 1.6f, 0.6f, 0, 4);
                        using (var sh = new Pen(Color.FromArgb(200, 255, 255, 255), 0.9f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                            g.DrawLine(sh, x - 2.6f, -20.4f, x - 1f, -18.4f);
                    }
                    using (var p = new Pen(Ink, 1.5f)) g.DrawArc(p, -21, -20.4f, 10, 4, 200, 140);
                    break;
                }
                case "kinhphicong":
                {
                    // kính phi công: tròng giọt nước màu khói, gọng kim loại mảnh, cầu kính đôi
                    var col = M("D9A520");
                    foreach (float x in xs)
                        using (var path = new GraphicsPath())
                        {
                            path.AddBezier(Gfx.P(x - 5.6f, -22.4f), Gfx.P(x - 2f, -23.4f), Gfx.P(x + 2f, -23.4f), Gfx.P(x + 5.6f, -22.4f));
                            path.AddBezier(Gfx.P(x + 5.6f, -22.4f), Gfx.P(x + 6.4f, -16.4f), Gfx.P(x + 2.8f, -12.6f), Gfx.P(x - 0.2f, -12.8f));
                            path.AddBezier(Gfx.P(x - 0.2f, -12.8f), Gfx.P(x - 3.8f, -13f), Gfx.P(x - 6.2f, -16.8f), Gfx.P(x - 5.6f, -22.4f));
                            path.CloseFigure();
                            using (var b = new LinearGradientBrush(new RectangleF(x - 6, -23.5f, 12, 11), Color.FromArgb(235, 52, 62, 70), Color.FromArgb(215, 120, 150, 150), 90f))
                                g.FillPath(b, path);
                            using (var ol = new Pen(Ink, 2.6f) { LineJoin = LineJoin.Round }) g.DrawPath(ol, path);
                            using (var fr = new Pen(col, 1.2f) { LineJoin = LineJoin.Round }) g.DrawPath(fr, path);
                            using (var hl = new Pen(Color.FromArgb(190, 255, 255, 255), 1f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                                g.DrawLine(hl, x - 3.4f, -21, x + 0.6f, -16.2f);
                        }
                    using (var o = new Pen(Ink, 2.4f)) using (var p = new Pen(col, 1f))
                        foreach (float yy in new[] { -22.2f, -20f }) { g.DrawLine(o, -19.9f, yy, -14.1f, yy); g.DrawLine(p, -19.9f, yy, -14.1f, yy); }
                    using (var p = new Pen(col, 1.1f)) { g.DrawLine(p, -31.1f, -21.6f, -35.4f, -22.4f); g.DrawLine(p, -2.9f, -21.6f, 3.4f, -22.4f); }
                    break;
                }
                case "kinhvuong":
                {
                    // kính gọng vuông dày, cầu kính quấn băng dính trắng
                    var col = M("2A2626");
                    using (var ol = new Pen(Ink, 3.8f) { LineJoin = LineJoin.Round })
                    using (var fr = new Pen(col, 2.4f) { LineJoin = LineJoin.Round })
                    using (var lens = new SolidBrush(Color.FromArgb(55, 190, 225, 255)))
                        foreach (float x in xs)
                            using (var path = Gfx.RR(x - 5.4f, -22.6f, 10.8f, 8.6f, 2f))
                            {
                                g.FillPath(lens, path); g.DrawPath(ol, path); g.DrawPath(fr, path);
                                using (var sh = new Pen(Color.FromArgb(200, 255, 255, 255), 0.9f)) g.DrawLine(sh, x - 3.2f, -20.8f, x - 1.2f, -20.8f);
                            }
                    using (var o = new Pen(Ink, 3.6f)) using (var p = new Pen(col, 2.2f)) { g.DrawLine(o, -20, -19.6f, -14, -19.6f); g.DrawLine(p, -20, -19.6f, -14, -19.6f); }
                    using (var tape = Gfx.RR(-18.4f, -21.4f, 2.8f, 3.6f, 0.6f)) Outline(g, tape, Color.White, 0.8f);
                    break;
                }
                case "kinhsao":
                {
                    // kính ngôi sao (tiệc tùng): tròng hình sao, viền dày
                    var col = M("FFC83D");
                    foreach (float x in xs)
                    {
                        var pts = new PointF[10];
                        for (int i = 0; i < 10; i++)
                        {
                            float rr = i % 2 == 0 ? 7.2f : 3.5f;
                            double a = -Math.PI / 2 + i * Math.PI / 5;
                            pts[i] = new PointF(x + (float)Math.Cos(a) * rr, -18.2f + (float)Math.Sin(a) * rr);
                        }
                        using (var lens = new SolidBrush(Gfx.A(Gfx.Tint(col, 0.6f), 110))) g.FillPolygon(lens, pts);
                        using (var ol = new Pen(Ink, 3.2f) { LineJoin = LineJoin.Round }) g.DrawPolygon(ol, pts);
                        using (var fr = new Pen(col, 1.8f) { LineJoin = LineJoin.Round }) g.DrawPolygon(fr, pts);
                    }
                    using (var p = new Pen(Ink, 1.5f)) g.DrawLine(p, -20.5f, -19.6f, -13.5f, -19.6f);
                    break;
                }
                case "kinhpixel":
                {
                    // kính râm pixel: ghép từ các ô vuông, có hai ô sáng
                    var col = M("1E1A1E");
                    float u = 1.45f, y0 = -22.6f;
                    using (var b = new SolidBrush(col))
                    {
                        g.FillRectangle(b, -33.5f, y0, 33.5f + 4.5f, u);   // thanh ngang trên cùng
                        foreach (float x in xs)
                            for (int r = 1; r <= 3; r++)
                            {
                                float w = r == 3 ? 4 * u : 7 * u, xl = x - 3.5f * u + (r == 3 ? 3 * u : 0);
                                g.FillRectangle(b, xl, y0 + r * u, w, u + 0.05f);
                            }
                    }
                    using (var w = new SolidBrush(Color.White))
                        foreach (float x in xs)
                        {
                            g.FillRectangle(w, x - 2.5f * u, y0 + u, u, u);
                            g.FillRectangle(w, x - 1.5f * u, y0 + 2 * u, u, u);
                        }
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
                    Laurel(g, lk, earL, earR);
                    break;
                case "taitho":
                {
                    // bờm tai thỏ: hai tai dài dựng giữa hai tai mèo, khẽ ngọ nguậy
                    var col = M("FFFFFF");
                    float wig = (float)Math.Sin(tt * 2.2) * 4f;
                    for (int i = 0; i < 2; i++)
                    {
                        var st = g.Save();
                        g.TranslateTransform(i == 0 ? -21.5f : -10.5f, -33.5f);
                        g.RotateTransform((i == 0 ? -14f : 12f) + (i == 0 ? wig : -wig * 0.6f));
                        using (var ear = new GraphicsPath()) { ear.AddEllipse(-3.6f, -20, 7.2f, 21); Outline(g, ear, col); }
                        using (var inner = new SolidBrush(Gfx.C("FFB8CC"))) g.FillEllipse(inner, -1.7f, -17, 3.4f, 14.5f);
                        g.Restore(st);
                    }
                    using (var o = new Pen(Ink, 4.6f)) using (var c = new Pen(Gfx.C("FF9EC0"), 2.2f))
                    {
                        var r = new RectangleF(-36, -38.5f, 40, 22);
                        g.DrawArc(o, r, 200, 140); g.DrawArc(c, r, 200, 140);
                    }
                    break;
                }
                case "caoboi":
                {
                    // mũ cao bồi: vành rộng cong vểnh hai bên, chóp lõm giữa, dải mũ có ngôi sao
                    var col = M("B9773E"); var band = M2("B9773E", "6E4424", 0.6f);
                    using (var crown = new GraphicsPath())
                    {
                        crown.AddBezier(-30, -33.5f, -31, -40, -30, -46, -26, -48);
                        crown.AddBezier(-26, -48, -21, -49.5f, -18.5f, -46, -16, -45.6f);
                        crown.AddBezier(-16, -45.6f, -13.5f, -46, -11, -49.5f, -6, -48);
                        crown.AddBezier(-6, -48, -2, -46, -1, -40, -2, -33.5f);
                        crown.CloseFigure();
                        Outline(g, crown, col);
                    }
                    using (var b = new SolidBrush(band)) g.FillRectangle(b, -30, -37.6f, 28, 3.4f);
                    using (var p = new Pen(Ink, 1.1f)) g.DrawRectangle(p, -30, -37.6f, 28, 3.4f);
                    Star(g, Gfx.C("FFD84A"), -16, -35.9f, 2.2f, 0.9f, 0);
                    using (var brim = new GraphicsPath())
                    {
                        brim.AddBezier(-47, -40, -42, -31.5f, -30, -31, -16, -31);
                        brim.AddBezier(-16, -31, -2, -31, 10, -31.5f, 15, -40);
                        brim.AddBezier(15, -40, 9, -35.2f, -2, -34.8f, -16, -34.8f);
                        brim.AddBezier(-16, -34.8f, -30, -34.8f, -41, -35.2f, -47, -40);
                        brim.CloseFigure();
                        Outline(g, brim, Gfx.Shade(col, 0.88f));
                    }
                    break;
                }
                case "chongchong":
                {
                    // mũ chong chóng: chỏm nhiều múi màu, cánh quạt quay tít
                    var dome = new GraphicsPath(); dome.AddArc(-33, -45, 34, 26, 180, 180); dome.CloseFigure();
                    using (dome)
                    {
                        using (var b = new SolidBrush(M("E5484D"))) g.FillPath(b, dome);
                        var st = g.Save();
                        g.SetClip(dome, CombineMode.Intersect);
                        Color[] wedge = { Gfx.C("FFD84A"), Gfx.C("4A90E2"), Gfx.C("6DBE6A") };
                        for (int i = 0; i < 3; i++)
                            using (var b = new SolidBrush(wedge[i])) g.FillPie(b, -33, -45, 34, 26, 180 + 36 + i * 54, 18);
                        g.Restore(st);
                        using (var p = new Pen(Ink, 1.8f) { LineJoin = LineJoin.Round }) g.DrawPath(p, dome);
                    }
                    using (var o = new Pen(Ink, 2.4f)) using (var p = new Pen(Gfx.C("8E949E"), 1f)) { g.DrawLine(o, -16, -45, -16, -50); g.DrawLine(p, -16, -45, -16, -50); }
                    float spin = (float)Math.Cos(tt * 14);
                    float bl = 9.5f * Math.Abs(spin) + 1.2f;
                    using (var bladeA = new GraphicsPath()) { bladeA.AddEllipse(-16 - bl, -52.6f, bl, 3.6f); Outline(g, bladeA, Gfx.C("4A90E2"), 1.1f); }
                    using (var bladeB = new GraphicsPath()) { bladeB.AddEllipse(-16, -52.6f, bl, 3.6f); Outline(g, bladeB, Gfx.C("FFD84A"), 1.1f); }
                    Dot(g, M("E5484D"), -16, -50.8f, 1.4f, 1f);
                    break;
                }
                case "dautay":
                {
                    // mũ dâu tây: chỏm đỏ lấm tấm hạt, đài lá xanh và cuống trên đỉnh
                    var col = M("F0476A");
                    using (var dome = new GraphicsPath())
                    {
                        dome.AddArc(-33.5f, -47, 35, 30, 180, 180); dome.CloseFigure();
                        Outline(g, dome, col);
                        var st = g.Save();
                        g.SetClip(dome, CombineMode.Intersect);
                        using (var seed = new SolidBrush(Gfx.C("FFE89A")))
                            for (int r = 0; r < 3; r++)
                                for (int c = 0; c < 6; c++)
                                {
                                    float sx = -31 + c * 5.4f + (r % 2) * 2.7f, sy = -38.5f + r * 2.2f - (r == 0 ? 0 : 0);
                                    g.FillEllipse(seed, sx, sy - (2 - r) * 1.2f, 1.2f, 1.7f);
                                }
                        g.Restore(st);
                    }
                    var leaf = new[] { Gfx.P(-25, -44.6f), Gfx.P(-21, -47.6f), Gfx.P(-19, -51), Gfx.P(-16, -48), Gfx.P(-13, -51), Gfx.P(-11, -47.6f), Gfx.P(-7, -44.6f), Gfx.P(-12, -45.6f), Gfx.P(-16, -44.4f), Gfx.P(-20, -45.6f) };
                    Poly(g, Gfx.C("6DBE6A"), leaf);
                    using (var o = new Pen(Ink, 2.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) using (var p = new Pen(Gfx.C("4E9A4B"), 1.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    { g.DrawLine(o, -16, -49, -14.5f, -53); g.DrawLine(p, -16, -49, -14.5f, -53); }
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

        // Vòng nguyệt quế đội trên đỉnh đầu, nhìn hơi từ trên xuống: một vòng elip quanh đầu.
        // Nửa sau nằm sau đầu và sau tai (lá nhỏ, tối hơn), nửa trước vắt ngang trán; hai cành mọc từ sau gáy,
        // lá nhọn mọc từng cặp, ngọn hai cành gặp nhau giữa trán, đính hai quả vàng.
        static void Laurel(Graphics g, CatColors lk, PointF[] earL, PointF[] earR)
        {
            var col = M("6DBE6A");
            Color dark = Gfx.Shade(col, 0.62f), back = Gfx.Shade(col, 0.8f), light = Gfx.Tint(col, 0.22f);
            const float cx = -16, cy = -33.5f, rx = 21.5f, ry = 6.2f;
            Func<double, PointF> at = delegate(double deg) { double a = deg * Math.PI / 180; return Gfx.P(cx + (float)Math.Cos(a) * rx, cy + (float)Math.Sin(a) * ry); };
            // hướng đi của cành tại góc deg (cành trái đi giảm góc, cành phải đi tăng góc), độ
            Func<double, int, float> dir = delegate(double deg, int side)
            {
                double a = deg * Math.PI / 180, tx = -Math.Sin(a) * rx * side, ty = Math.Cos(a) * ry * side;
                return (float)(Math.Atan2(ty, tx) * 180 / Math.PI);
            };
            for (int pass = 0; pass < 2; pass++)   // 0: nửa sau, 1: nửa trước
            {
                var st = g.Save();
                if (pass == 0)
                    using (var head = new GraphicsPath()) { head.AddEllipse(-36, -34, 40, 32); g.SetClip(head, CombineMode.Exclude); }
                // cành
                for (int side = -1; side <= 1; side += 2)
                {
                    var pts = new List<PointF>();
                    for (double d = 0; d <= 1.001; d += 0.125)
                    {
                        double deg = pass == 0 ? (side < 0 ? 262 - d * 82 : 278 + d * 82) : (side < 0 ? 180 - d * 84 : 360 + d * 84);
                        pts.Add(at(deg));
                    }
                    using (var o = new Pen(Ink, 2.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawCurve(o, pts.ToArray());
                    using (var p = new Pen(dark, 1.1f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawCurve(p, pts.ToArray());
                }
                // lá
                for (int side = -1; side <= 1; side += 2)
                    for (int i = 0; i < 5; i++)
                    {
                        double deg = pass == 0 ? (side < 0 ? 258 - i * 18 : 282 + i * 18) : (side < 0 ? 176 - i * 19 : 364 + i * 19);
                        var p = at(deg);
                        float d = dir(deg, side);
                        float len = pass == 0 ? 5.2f : 6.6f, wid = pass == 0 ? 1.9f : 2.5f;
                        Color c = pass == 0 ? back : (i % 2 == 0 ? col : light);
                        LaurelLeaf(g, p, d - 42, len, wid, c);
                        LaurelLeaf(g, p, d + 42, len, wid, pass == 0 ? back : (i % 2 == 0 ? light : col));
                    }
                g.Restore(st);
                if (pass == 0) EarsOver(g, lk, earL, earR);   // nửa sau nằm sau tai
            }
            // ngọn lá giữa trán + hai quả vàng
            var front = at(90);
            LaurelLeaf(g, Gfx.P(front.X - 0.8f, front.Y + 0.2f), 200, 6.2f, 2.4f, light);
            LaurelLeaf(g, Gfx.P(front.X + 0.8f, front.Y + 0.2f), -20, 6.2f, 2.4f, col);
            Dot(g, Gfx.C("FFC83D"), front.X - 1.6f, front.Y + 1.2f, 1.5f, 0.9f);
            Dot(g, Gfx.C("FFC83D"), front.X + 1.6f, front.Y + 1.2f, 1.5f, 0.9f);
        }
        // lá nhọn hai đầu (hình thoi cong), gân giữa
        static void LaurelLeaf(Graphics g, PointF at, float deg, float len, float wid, Color col)
        {
            var st = g.Save();
            g.TranslateTransform(at.X, at.Y);
            g.RotateTransform(deg);
            using (var path = new GraphicsPath())
            {
                path.AddBezier(0, 0, len * 0.3f, -wid, len * 0.7f, -wid, len, 0);
                path.AddBezier(len, 0, len * 0.7f, wid, len * 0.3f, wid, 0, 0);
                path.CloseFigure();
                Outline(g, path, col, 1f);
            }
            using (var v = new Pen(Gfx.A(Gfx.Shade(col, 0.6f), 200), 0.5f)) g.DrawLine(v, len * 0.18f, 0, len * 0.78f, 0);
            g.Restore(st);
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
        static int curEye;   // mắt đang vẽ (0 trước, 1 sau), cho mắt hai màu
        static readonly Color DefaultIris = Gfx.C("8FC8F0");
        static void Pupil(Graphics g, CatColors lk, Brush ink, float x, float y, float w, float h)
        {
            Color eye = curEye == 1 && lk.Eye2 != Color.Empty ? lk.Eye2 : lk.Eye;
            int st = lk.EyeStyle;
            if (st == 1 || (st == 0 && eye == Color.Empty)) { g.FillEllipse(ink, x, y, w, h); return; }   // hạt nút đen
            if (eye == Color.Empty) eye = DefaultIris;
            // st 0 (giống có màu mắt): tròng loang, con ngươi dọc; 2 to long lanh; 3 hạnh nhân, khe dọc; 4 tròn, con ngươi tròn
            float k = st == 2 ? 1.6f : st == 3 ? 1.35f : 1.3f, cx = x + w / 2, cy = y + h / 2;
            w *= k; h *= k;
            if (st == 3) { w *= 1.12f; h *= 0.82f; }
            x = cx - w / 2; y = cy - h / 2;
            using (var path = new GraphicsPath())
            {
                if (st == 3)
                {
                    // hạnh nhân: hai đường cong nhọn ở hai khoé
                    path.AddBezier(x, cy, x + w * 0.25f, y - h * 0.2f, x + w * 0.75f, y - h * 0.2f, x + w, cy);
                    path.AddBezier(x + w, cy, x + w * 0.75f, y + h * 1.2f, x + w * 0.25f, y + h * 1.2f, x, cy);
                    path.CloseFigure();
                }
                else path.AddEllipse(x, y, w, h);
                using (var b = new LinearGradientBrush(new RectangleF(x, y - 0.5f, w, h + 1), Gfx.Shade(eye, 0.78f), Gfx.Tint(eye, 0.35f), 90f))
                    g.FillPath(b, path);
                var cs = g.Save();
                g.SetClip(path, CombineMode.Intersect);
                using (var p = new SolidBrush(Ink))
                {
                    if (st == 3) g.FillEllipse(p, cx - w * 0.07f, y - h * 0.05f, w * 0.14f, h * 1.1f);
                    else if (st == 2) g.FillEllipse(p, cx - w * 0.27f, cy - h * 0.22f, w * 0.54f, h * 0.6f);
                    else if (st == 4) g.FillEllipse(p, cx - w * 0.22f, cy - h * 0.22f, w * 0.44f, h * 0.44f);
                    else g.FillEllipse(p, cx - w * 0.17f, y + h * 0.12f, w * 0.34f, h * 0.76f);
                }
                g.Restore(cs);
                using (var o = new Pen(Ink, 0.9f)) g.DrawPath(o, path);
            }
            using (var hl = new SolidBrush(Color.White))
            {
                if (st == 2)
                {
                    g.FillEllipse(hl, x + w * 0.14f, y + h * 0.12f, w * 0.38f, w * 0.38f);
                    g.FillEllipse(hl, x + w * 0.6f, y + h * 0.62f, w * 0.16f, w * 0.16f);
                }
                else g.FillEllipse(hl, x + w * 0.18f, y + h * (st == 3 ? 0.2f : 0.14f), w * 0.26f, w * 0.26f);
            }
        }

        static readonly Color Gold =Gfx.C("FFC83D"), LoveRed = Gfx.C("F0476A"), TearBlue = Gfx.C("8FD0FF"), Vein = Gfx.C("E8414F");

        // Mắt, lông mày, má, miệng theo biểu cảm (toạ độ cục bộ, mặt quay sang trái)
        // đốm sáng phụ ở góc dưới con ngươi, chỉ hiện khi mắt đang long lanh
        static void Sparkle(Graphics g, float x, float y, float s)
        {
            if (EyeSparkle < 0.05f) return;
            using (var b = new SolidBrush(Color.FromArgb((int)(235 * EyeSparkle), 255, 255, 255)))
                g.FillEllipse(b, x + 0.55f * s, y + 0.5f * s, 1.05f * s, 1.05f * s);
        }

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
                    curEye = i;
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
                        {
                            float s = 1 + 0.35f * EyeSparkle;
                            Pupil(g, lk, eink, x - 2.9f * s + ex * 0.5f, -18.2f - 3f * s, 5.8f * s, 6f * s);
                            g.FillEllipse(white, x - 1.6f * s + ex * 0.5f, -18.2f - 2.2f * s, 2.1f * s, 2.1f * s);
                            Sparkle(g, x + ex * 0.5f, -18.2f, s);
                            break;
                        }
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
                        {
                            // rê chuột: mắt to tròn, đốm sáng lớn hơn và thêm đốm nhỏ, lấp lánh
                            float s = 1 + 0.45f * EyeSparkle, hl = 1.7f * (1 + 0.7f * EyeSparkle);
                            Pupil(g, lk, eink, x - 2.4f * s + ex, -18f - 2.4f * s + ey, 4.8f * s, 4.8f * s);
                            g.FillEllipse(white, x - 1.2f * s - 0.2f * EyeSparkle + ex, -18f - 1.6f * s - 0.3f * EyeSparkle + ey, hl, hl);
                            Sparkle(g, x + ex, -18f + ey, s);
                            break;
                        }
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
}
