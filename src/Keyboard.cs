// Bàn phím + chuột: 22 mẫu kiểu (KbStyle, chỉ mô tả phong cách và màu sắc, không dùng logo hay tên thương hiệu),
// bố cục phím (KeyLayout) và vẽ bàn phím, chuột (Desk).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;

namespace MeoGoPhim
{
    // ================= Mẫu bàn phím + chuột =================
    class KbStyle
    {
        public string Id, Name, NameEn;
        public Color Body, Plate, Cap, CapShade, Accent1, Accent2, Press, MouseCol, LabelBg, LabelFg;
        public Dictionary<int, Color> KeyCols;   // màu tô riêng từng phím (theo KeyCap.Vk), null = không có
        public int Glow;        // 0 không, 1 RGB cầu vồng, 2 neon 2 màu
        public int Texture;     // 0 trơn, 1 gỗ, 2 trong suốt, 3 nhôm xước, 4 sợi carbon, 5 cẩm thạch
        public bool CapFade;    // phím chuyển màu dần từ trái (màu phím) sang phải (màu điểm nhấn 2)
        public int MouseShape;  // 0 cổ điển, 1 công thái học, 2 esports nhỏ gọn
        public bool LowProfile; // phím mỏng
        public int MouseLight;  // đèn chuột: 0 không, 1 RGB, 2 màu đèn phím
        public bool Wireless;   // chuột không dây (không vẽ dây)
        // Ảnh phủ lên mặt phím (công cụ "Ảnh trên bàn phím"): ảnh trải vừa kín bàn phím rồi phóng to / dời theo người dùng
        public Bitmap Art;
        public float ArtZoom = 1f, ArtX, ArtY;   // ArtX, ArtY: dời theo tỉ lệ bề rộng / cao bàn phím
        public int ArtAlpha = 100;              // độ đậm 10–100 %
        public bool ArtBody;                    // phủ cả thân bàn phím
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
            // ----- bộ mới: bàn phím kèm chuột hợp tông -----
            P("bubbletea", "Trà sữa trân châu · Nâu & đen",    "Bubble Tea · Brown & tapioca",     "D8B48C", "FFF4E4", "3A2A22", "E9CFAE", "FFCF9A", "F6E6D0", 0, 0, 10),
            P("pastelrbw", "Kẹo cầu vồng · Pastel",            "Candy Rainbow · Pastel",           "F6F0FF", "FFFFFF", "FFB3C7", "A8E6FF", "FFD6F0", "FFF0F7", 0, 0, 3).Fade(),
            P("vaporwave", "Vaporwave · Hồng & xanh ngọc",     "Vaporwave · Pink & teal",          "2B1E4A", "F7D6F0", "FF71CE", "01CDFE", "B967FF", "F7D6F0", 2, 0, 9),
            P("blackgold", "Đen nhám · Vàng kim",              "Matte Black · Gold",               "121214", "1E1E22", "D4AF37", "2A2A30", "FFD86B", "1A1A1E", 0, 3, 9),
            P("arctic",    "Bắc cực · Trắng băng & xanh",      "Arctic · Ice white & blue",        "E9F2F8", "FFFFFF", "6FB6E8", "D6E8F5", "9EE7FF", "F4FAFE", 1, 2, 8),
            P("lavamatcha","Kem dâu matcha · Hồng & xanh",     "Strawberry Matcha · Pink & green", "F4C7CF", "F3F7E9", "8DB36B", "F7A8B8", "C6F08A", "EFF6E2", 0, 0, 10),
            P("terminal",  "Hacker · Đen & xanh lá",           "Terminal · Black & green",         "0B0F0B", "121812", "2BFF6A", "1C2A1C", "2BFF6A", "0F150F", 2, 0, 2),
            P("caramel",   "Gỗ sồi · Caramel",                 "Oak Wood · Caramel",               "B07A45", "FBF1E2", "6B4428", "E2C29A", "FFD28A", "C08A55", 0, 1, 10),
            P("glacier",   "Sông băng · Trong suốt tím",       "Glacier · Clear violet",           "E4DDFB", "F7F4FF", "A58BFF", "D5CBFA", "C3B1FF", "EEE9FF", 1, 2, 4),
            P("tropical",  "Nhiệt đới · Xoài & lá cọ",         "Tropical · Mango & palm",          "2E8A6E", "FFF6E0", "FFB347", "8ED1A8", "FFD166", "F7EFD8", 0, 0, 9),
            P("midnight",  "Nửa đêm · Xanh đen & bạc",         "Midnight · Ink blue & silver",     "141B2D", "1F2840", "C8D2E0", "2E3A58", "8FB8FF", "1A2236", 0, 3, 8),
            P("bunny",     "Thỏ trắng · Hồng phấn",            "Bunny · White & blush",            "FFFFFF", "FFFFFF", "FFB3C6", "FFE3EC", "FFC2D4", "FFF5F8", 0, 0, 3),
            P("dragon",    "Rồng lửa · Đỏ & vàng",             "Fire Dragon · Red & gold",         "3A0E0E", "561616", "FFB627", "C92A2A", "FF7A1A", "4A1212", 2, 0, 2).Fade(),
            P("seasalt",   "Muối biển · Xám xanh",             "Sea Salt · Blue grey",             "8FA3B0", "EEF3F5", "45657A", "C5D3DB", "A8D8F0", "DCE6EB", 0, 0, 8),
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
            // chuột bên phải: bàn phím rộng thì dồn sang trái nhường chỗ (đối xứng với khi chuột bên trái)
            KX = Desk.MouseHidden ? 150f - KW / 2f   // tắt chuột: bàn phím nằm giữa
                : Desk.MouseRight ? Math.Min(244f - KW, 150f - KW / 2f) : Math.Max(56f, 150f - KW / 2f);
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
            c.Vk = vks.Length > 0 ? vks[0] : -1 - Keys.Count;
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
        // MouseRight: chuột đặt bên phải bàn phím (người thuận tay phải). Hình chuột vẽ quanh x = 38 rồi dịch sang.
        public static bool MouseRight, MouseHidden; // MouseHidden: tắt con chuột (không vẽ)
        public static float MouseX { get { return MouseRight ? 262f : 38f; } }
        public const float MouseY = 268f;
        // chỗ mèo úp chân lên chuột: phần đầu chuột (nút bấm), không với xuống giữa thân, cho tay ngắn gọn
        public const float MousePawY = MouseY - 12f;
        // Màu sáng riêng cho từng nút chuột
        public static readonly Color ClickLCol = Gfx.C("5AB4FF"), ClickMCol = Gfx.C("FFD54F"), ClickRCol = Gfx.C("FF7A8A");

        // Hiệu ứng đèn bàn phím: "" không, luu (đèn lưu), gon (gợn sóng), nay (phím nảy), song (sóng màu), tho (nhịp thở), mua (mưa đèn),
        // doimau (cả bàn phím đổi màu dần), quet (vệt đèn quét qua lại), chuthap (bấm phím sáng cả hàng và cột), lua (lửa cháy từ dưới lên)
        public static string Fx = "";
        public class Ripple { public float X, Y, Age; }
        public static readonly List<Ripple> Ripples = new List<Ripple>();
        public static readonly string[] FxIds = { "", "luu", "gon", "nay", "song", "tho", "mua", "doimau", "quet", "chuthap", "lua" };
        // Hiệu ứng cần vẽ lại liên tục (không đứng yên được)
        public static bool FxAnimated { get { return Fx == "song" || Fx == "tho" || Fx == "mua" || Fx == "doimau" || Fx == "quet" || Fx == "lua"; } }
        // Hiệu ứng sáng theo phím vừa bấm (dùng Ripples)
        public static bool FxReactive { get { return Fx == "gon" || Fx == "nay" || Fx == "chuthap"; } }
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
                case "doimau": return L.T("Đổi màu", "Spectrum");
                case "quet": return L.T("Đèn quét", "Scanner");
                case "chuthap": return L.T("Chữ thập", "Cross");
                case "lua": return L.T("Lửa", "Fire");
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
                case "doimau": return 0.45f;
                case "quet":
                {
                    float pos = KX + (0.5f + 0.5f * (float)Math.Sin(tt * 1.7f)) * KW;
                    return Math.Max(0, 1 - Math.Abs(c.CX - pos) / 16f) * 0.9f;
                }
                case "chuthap":
                {
                    float L0 = 0;
                    foreach (var r in Ripples)
                    {
                        float fade = 1 - r.Age / 0.9f, reach = r.Age * 260;
                        if (fade <= 0) continue;
                        bool row = Math.Abs(c.CY - r.Y) < 3 && Math.Abs(c.CX - r.X) < reach;
                        bool col = Math.Abs(c.CX - r.X) < c.W * 0.6f && Math.Abs(c.CY - r.Y) < reach * 0.5f;
                        if (row || col) L0 = Math.Max(L0, fade);
                    }
                    return L0;
                }
                case "lua":
                {
                    float rowK = Gfx.Clamp((c.CY - KY) / Math.Max(1, KH), 0, 1); // 0 hàng trên, 1 hàng dưới
                    double ph = Math.Abs(Math.Sin(idx * 78.233) * 12543.17) % 1.0;
                    float n = 0.5f + 0.5f * (float)Math.Sin(tt * 7 + ph * 30) * (float)Math.Sin(tt * 3.1 + ph * 11);
                    return 0.12f + 0.62f * rowK * (0.55f + 0.45f * n);
                }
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
            if (Fx == "doimau") return Gfx.Hsv(tt * 0.08f, 0.7f, 1f);
            if (Fx == "lua")
            {
                float rowK = Gfx.Clamp((c.CY - KY) / Math.Max(1, KH), 0, 1);
                return Gfx.Lerp(Gfx.C("FFD54F"), Gfx.C("FF3D00"), Gfx.Clamp(rowK * 0.8f + 0.2f * (float)Math.Sin(tt * 5 + c.CX * 0.3f), 0, 1));
            }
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
            g.TranslateTransform(mx + MouseX - 38f, my);
            if (!MouseHidden) PaintMouse(g, kb, clickL, clickR, clickM, tt);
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
            Color own = Color.Empty; bool isOwn = kb.KeyCols != null && kb.KeyCols.TryGetValue(c.Vk, out own);
            if (isOwn) top = own;   // phím tô riêng
            press = kb.Press;
            if (kb.Rgb)
            {
                Color hue = Gfx.Hsv((c.CX - KX) / KW * 0.8f + tt * 0.15f, 0.7f, 1f);
                if (c.Accent == 0 && !isOwn) top = Gfx.Lerp(top, hue, 0.22f);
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

            if (kb.Art != null && kb.ArtBody)
                using (var ab = ArtBrush(kb))
                using (var path = Gfx.RR(KX + 0.5f, KY + 0.5f, KW - 1, KH - 1, 8)) g.FillPath(ab, path);
            if (!noCaps) PaintCaps(g, kb, keys, tt, rest ? 0 : 1);
        }

        // ---------- Ảnh phủ bàn phím ----------
        static Bitmap artSrc, artPre;
        static int artPreAlpha = -1;
        // Bút tô bằng ảnh, trải "phủ kín" khung bàn phím (giữ tỉ lệ), rồi phóng to quanh tâm và dời theo ArtX / ArtY
        public static TextureBrush ArtBrush(KbStyle kb)
        {
            if (artSrc != kb.Art || artPreAlpha != kb.ArtAlpha || artPre == null)
            {
                if (artPre != null && artPre != artSrc) artPre.Dispose();
                artSrc = kb.Art; artPreAlpha = kb.ArtAlpha;
                if (kb.ArtAlpha >= 100) artPre = kb.Art;
                else
                {
                    artPre = new Bitmap(kb.Art.Width, kb.Art.Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                    using (var g = Graphics.FromImage(artPre))
                    using (var ia = new System.Drawing.Imaging.ImageAttributes())
                    {
                        var cm = new System.Drawing.Imaging.ColorMatrix { Matrix33 = Math.Max(0.05f, kb.ArtAlpha / 100f) };
                        ia.SetColorMatrix(cm);
                        g.DrawImage(kb.Art, new Rectangle(0, 0, kb.Art.Width, kb.Art.Height), 0, 0, kb.Art.Width, kb.Art.Height, GraphicsUnit.Pixel, ia);
                    }
                }
            }
            var b = new TextureBrush(artPre, WrapMode.Clamp);
            float s = Math.Max(KW / artPre.Width, KH / artPre.Height) * Math.Max(0.2f, kb.ArtZoom);
            float w = artPre.Width * s, h = artPre.Height * s;
            b.TranslateTransform(KX + (KW - w) / 2 + kb.ArtX * KW, KY + (KH - h) / 2 + kb.ArtY * KH);
            b.ScaleTransform(s, s);
            return b;
        }

        // mode 0: mọi phím ở trạng thái nghỉ (để lưu sẵn), 1: vẽ đủ, 2: chỉ vẽ các phím đang sáng (phủ lên ảnh lưu sẵn)
        static void PaintCaps(Graphics g, KbStyle kb, List<KeyCap> keys, float tt, int mode)
        {
            bool darkCaps = Gfx.Lum(kb.Cap) < 0.4f;
            using (var art = kb.Art != null ? ArtBrush(kb) : null)
            using (var hi = new Pen(Color.FromArgb(darkCaps ? 35 : 120, 255, 255, 255), 0.8f))
            using (var neon = new Pen(Gfx.A(kb.Accent2, 80), 0.6f))
                for (int ki = 0; ki < keys.Count; ki++)
                {
                    var c = keys[ki];
                    float glow = mode == 0 ? 0 : c.Glow;
                    if (mode == 2 && glow <= 0) continue;
                    Color press;
                    Color top = CapColor(kb, c, tt, out press);
                    Color shade = c.Accent != 0 || (kb.KeyCols != null && kb.KeyCols.ContainsKey(c.Vk)) ? Gfx.Shade(top, 0.72f) : kb.CapShade;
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
                        if (art != null) g.FillPath(art, c.Top);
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
                if (kb.KeyCols != null) foreach (var kc in kb.KeyCols) { h = h * 31 + kc.Key * 7919; h = h * 31 + kc.Value.ToArgb(); }
                if (kb.Art != null)
                {
                    h = h * 31 + kb.Art.GetHashCode(); h = h * 31 + kb.ArtAlpha + (kb.ArtBody ? 1000 : 0);
                    h = h * 31 + (int)(kb.ArtZoom * 1000); h = h * 31 + (int)(kb.ArtX * 10000); h = h * 31 + (int)(kb.ArtY * 10000);
                }
                h = h * 31 + (int)g.SmoothingMode * 13 + (int)g.PixelOffsetMode;
                h = h * 31 + (lay.HasExtras ? DateTime.Now.Hour * 60 + DateTime.Now.Minute : 0);
                return h;
            }
        }

        static bool PaintKeyboardCached(Graphics g, KbStyle kb, KeyLayout lay, float tt)
        {
            if (!CacheKeyboard || kb.Rgb) return false;
            if (Fx != "" && !(FxReactive && Ripples.Count == 0)) return false;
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
            using (var f = AppFonts.MonoFont(fs, FontStyle.Bold, GraphicsUnit.Pixel))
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
        public const int MouseShapeCount = 11;
        public static string MouseShapeName(int i)
        {
            switch (i)
            {
                case 1: return L.T("Công thái học", "Ergonomic");
                case 2: return L.T("Esports", "Esports");
                case 3: return L.T("Tai mèo", "Cat ears");
                case 4: return L.T("Tròn", "Round");
                case 5: return L.T("Tối giản", "Minimal");
                case 6: return L.T("Mỏng du lịch", "Slim travel");
                case 7: return L.T("Tổ ong siêu nhẹ", "Honeycomb");
                case 8: return L.T("Gaming cánh rộng", "Winged gaming");
                case 9: return L.T("Góc cạnh", "Angular");
                case 10: return L.T("Hạt đậu", "Bean");
                default: return L.T("Cổ điển", "Classic");
            }
        }

        public static GraphicsPath MousePath(int shape)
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
                case 4: // tròn: bầu dục ngắn, đuôi hơi rộng hơn đầu (như các chuột tròn nhỏ hai màu)
                    using (var rr = Gfx.RR(27.2f, 254, 21.6f, 29, 10.2f)) p.AddPath(rr, false);
                    break;
                case 5: // tối giản: viên thuốc dài, cạnh thẳng, đầu đuôi tròn đều (kiểu chuột cảm ứng nhôm)
                    using (var rr = Gfx.RR(29.2f, 251, 17.6f, 34, 8.8f)) p.AddPath(rr, false);
                    break;
                case 8: // gaming: mũi nút nhọn hai bên, eo phải thon, ốp ngón cái phình ra ở bên trái đuôi
                    p.AddClosedCurve(new[] { Gfx.P(38, 252), Gfx.P(34, 251.6f), Gfx.P(31, 254), Gfx.P(30.2f, 260), Gfx.P(29.6f, 266),
                        Gfx.P(26.8f, 271), Gfx.P(26.6f, 278), Gfx.P(30, 283.6f), Gfx.P(37, 285.4f), Gfx.P(43.5f, 284), Gfx.P(46.8f, 279),
                        Gfx.P(47.2f, 271), Gfx.P(45.8f, 264), Gfx.P(46.6f, 257), Gfx.P(45, 252.6f), Gfx.P(42, 251.6f) }, 0.4f);
                    break;
                case 9: // góc cạnh: như tấm khiên, cạnh vát
                    p.AddClosedCurve(new[] { Gfx.P(38, 251), Gfx.P(30.5f, 254.5f), Gfx.P(28.5f, 263), Gfx.P(30, 271), Gfx.P(29, 278),
                        Gfx.P(33, 283), Gfx.P(38, 285), Gfx.P(43, 283), Gfx.P(47, 278), Gfx.P(46, 271), Gfx.P(47.5f, 263), Gfx.P(45.5f, 254.5f) }, 0.12f);
                    break;
                case 10: // hạt đậu: lệch một bên, eo cong
                    p.AddClosedCurve(new[] { Gfx.P(36.5f, 252), Gfx.P(30, 255), Gfx.P(28, 263.5f), Gfx.P(31, 271.5f), Gfx.P(29.5f, 278.5f),
                        Gfx.P(34, 284), Gfx.P(41, 284.5f), Gfx.P(47, 278.5f), Gfx.P(48.5f, 266.5f), Gfx.P(45.5f, 256) }, 0.5f);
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
                // my: mép dưới hai nút. Tròn: nút chiếm nửa trên để con lăn nằm gọn trong nút
                float cx = r.X + r.Width / 2, my = r.Y + r.Height * (shape == 4 ? 0.5f : 0.43f);

                // dây chuột: hai lớp (tối + vệt sáng) cho tròn trịa
                // dây ra từ đầu chuột (phía nút bấm) đi lên, như chuột thật cắm vào máy phía sau
                float bx = cx, by = r.Top + 2;
                if (!kb.Wireless)
                {
                    using (var p = new Pen(Gfx.C("55555E"), 2f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        g.DrawBezier(p, bx, by, bx - 1, by - 8, bx + 6, by - 10, bx + 4, by - 20);
                    using (var p = new Pen(Color.FromArgb(90, 255, 255, 255), 0.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        g.DrawBezier(p, bx - 0.4f, by - 1, bx - 1.4f, by - 8, bx + 5.6f, by - 10.4f, bx + 3.6f, by - 19.5f);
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
                Color seam = kb.Neon || kb.Rgb ? Gfx.A(kb.Accent2, 210) : Gfx.A(rim, 200);
                if (shape == 4)
                {
                    // tròn (kiểu chuột tròn hai màu): miếng ốp màu nhấn hình viên thuốc phủ nửa trên làm hai nút, khe giữa chỉ trong miếng ốp
                    float cw = r.Width - 5.6f;
                    using (var cap = Gfx.RR(r.X + 2.8f, r.Y + 1.6f, cw, r.Height * 0.52f, cw / 2))
                    {
                        RectangleF cb = cap.GetBounds();
                        Color capCol = Gfx.Tint(kb.Accent1, dark ? 0.05f : 0.35f);
                        using (var b = new LinearGradientBrush(new RectangleF(cb.X, cb.Y - 1, cb.Width, cb.Height + 2), Gfx.Tint(capCol, 0.25f), Gfx.Shade(capCol, 0.88f), 90f)) g.FillPath(b, cap);
                        var cs = g.Save();
                        g.SetClip(cap, CombineMode.Intersect);
                        if (clickL > 0) using (var b = new SolidBrush(Gfx.A(ClickLCol, (int)(255 * clickL)))) g.FillRectangle(b, cb.X, cb.Y, cx - cb.X, cb.Height);
                        if (clickR > 0) using (var b = new SolidBrush(Gfx.A(ClickRCol, (int)(255 * clickR)))) g.FillRectangle(b, cx, cb.Y, cb.Right - cx, cb.Height);
                        using (var b = new SolidBrush(Color.FromArgb(70, 255, 255, 255))) g.FillEllipse(b, cb.X + 1.2f, cb.Y + 0.8f, cb.Width * 0.4f, cb.Height * 0.5f);
                        g.Restore(cs);
                        using (var p = new Pen(Gfx.A(Gfx.Shade(capCol, 0.55f), 200), 0.6f)) { g.DrawPath(p, cap); g.DrawLine(p, cx, cb.Y, cx, cb.Bottom); }
                        // nút nhỏ tròn ngay dưới miếng ốp
                        using (var b = new SolidBrush(Gfx.Tint(kb.Accent2, 0.2f))) g.FillEllipse(b, cx - 1.4f, cb.Bottom + 1.4f, 2.8f, 2.8f);
                        using (var p = new Pen(Gfx.A(rim, 160), 0.4f)) g.DrawEllipse(p, cx - 1.4f, cb.Bottom + 1.4f, 2.8f, 2.8f);
                        my = cb.Bottom;
                    }
                }
                else if (shape == 5)
                {
                    // tối giản (kiểu chuột cảm ứng nhôm): mặt liền một khối, không khe; viền vát sáng bao quanh, logo mờ ở đuôi
                    if (clickL > 0) using (var b = new SolidBrush(Gfx.A(ClickLCol, (int)(140 * clickL)))) g.FillRectangle(b, r.X, r.Y, cx - r.X, my - r.Y);
                    if (clickR > 0) using (var b = new SolidBrush(Gfx.A(ClickRCol, (int)(140 * clickR)))) g.FillRectangle(b, cx, r.Y, r.Right - cx, my - r.Y);
                    using (var inner = Gfx.RR(r.X + 1.1f, r.Y + 1.1f, r.Width - 2.2f, r.Height - 2.2f, (r.Width - 2.2f) / 2))
                    using (var p = new Pen(Color.FromArgb(dark ? 45 : 150, 255, 255, 255), 0.6f)) g.DrawPath(p, inner);
                    using (var b = new SolidBrush(Gfx.A(rim, dark ? 110 : 70))) g.FillEllipse(b, cx - 1.3f, r.Y + r.Height * 0.72f, 2.6f, 2.6f);
                }
                else if (shape == 8)
                {
                    // gaming (kiểu G502 / Basilisk): hai nút có mép dưới gãy hình chữ V, ốp hông tách rời, dải đèn chạy theo mép nút
                    var vL = new[] { Gfx.P(r.X + 0.5f, my - 2.5f), Gfx.P(cx - 2.6f, my + 1.6f), Gfx.P(cx, my + 0.4f) };
                    var vR = new[] { Gfx.P(r.Right - 0.5f, my - 2.5f), Gfx.P(cx + 2.6f, my + 1.6f), Gfx.P(cx, my + 0.4f) };
                    using (var bt = new GraphicsPath())
                    {
                        bt.AddLines(new[] { Gfx.P(r.X - 1, r.Y - 1), Gfx.P(r.Right + 1, r.Y - 1), vR[0], vR[1], vR[2], vL[1], vL[0] });
                        bt.CloseFigure();
                        var cs = g.Save();
                        g.SetClip(bt, CombineMode.Intersect);
                        if (clickL > 0) using (var b = new SolidBrush(Gfx.A(ClickLCol, (int)(255 * clickL)))) g.FillRectangle(b, r.X, r.Y, cx - r.X, my + 2 - r.Y);
                        if (clickR > 0) using (var b = new SolidBrush(Gfx.A(ClickRCol, (int)(255 * clickR)))) g.FillRectangle(b, cx, r.Y, r.Right - cx, my + 2 - r.Y);
                        g.Restore(cs);
                    }
                    // ốp hông bên ngón cái: tối hơn, có chấm nhám
                    var thumb = new[] { Gfx.P(r.X - 1, my + 1), Gfx.P(r.X + 4.2f, my + 2.4f), Gfx.P(r.X + 5.2f, r.Bottom - 6), Gfx.P(r.X + 8, r.Bottom + 1), Gfx.P(r.X - 1, r.Bottom + 1) };
                    using (var b = new SolidBrush(Gfx.A(Gfx.Shade(col, dark ? 0.55f : 0.8f), 230))) g.FillPolygon(b, thumb);
                    using (var b = new SolidBrush(Gfx.A(Gfx.Shade(col, dark ? 0.35f : 0.6f), 170)))
                        for (int k = 0; k < 12; k++)
                        {
                            float dx = r.X + 1.4f + (k % 3) * 1.2f, dy = my + 5 + (k / 3) * 2.4f + (k % 3) * 0.5f;
                            if (path.IsVisible(dx, dy)) g.FillEllipse(b, dx - 0.3f, dy - 0.3f, 0.6f, 0.6f);
                        }
                    using (var p = new Pen(Gfx.A(rim, 190), 0.6f) { LineJoin = LineJoin.Round })
                    {
                        g.DrawLines(p, vL); g.DrawLines(p, vR);
                        g.DrawLine(p, cx, r.Y, cx, my + 0.4f);
                        g.DrawLine(p, thumb[1], thumb[2]); g.DrawLine(p, thumb[2], thumb[3]);
                    }
                    // dải đèn chạy dọc dưới mép nút
                    Color lc = kb.MouseLight > 0 ? ml : kb.Press;
                    using (var p = new Pen(Gfx.A(lc, 225), 0.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                    {
                        g.DrawLines(p, new[] { Gfx.P(r.X + 5.5f, my + 1), Gfx.P(cx - 2.6f, my + 3.6f) });
                        g.DrawLines(p, new[] { Gfx.P(r.Right - 2.5f, my + 0.2f), Gfx.P(cx + 2.6f, my + 3.6f) });
                    }
                }
                else
                {
                if (clickL > 0) using (var b = new SolidBrush(Gfx.A(ClickLCol, (int)(255 * clickL)))) g.FillRectangle(b, r.X, r.Y, cx - r.X, my - r.Y);
                if (clickR > 0) using (var b = new SolidBrush(Gfx.A(ClickRCol, (int)(255 * clickR)))) g.FillRectangle(b, cx, r.Y, r.Right - cx, my - r.Y);
                // khe nút: rãnh tối + gờ sáng; mép nút cong nhẹ
                using (var p = new Pen(seam, 0.9f))
                using (var lp = new Pen(Color.FromArgb(dark ? 40 : 110, 255, 255, 255), 0.5f))
                {
                    g.DrawLine(p, cx, r.Y, cx, my);
                    g.DrawLine(lp, cx + 0.7f, r.Y + 1, cx + 0.7f, my - 0.5f);
                    g.DrawBezier(p, r.X, my + 1.2f, cx - r.Width * 0.2f, my - 0.6f, cx + r.Width * 0.2f, my - 0.6f, r.Right, my + 1.2f);
                    g.DrawBezier(lp, r.X, my + 1.9f, cx - r.Width * 0.2f, my + 0.1f, cx + r.Width * 0.2f, my + 0.1f, r.Right, my + 1.9f);
                }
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
                if (shape == 0 || shape == 1 || shape == 2 || shape == 7 || shape == 8 || shape == 9)
                    using (var b = new SolidBrush(Gfx.Shade(col, dark ? 1.6f : 0.72f)))
                        for (int i = 0; i < 2; i++)
                            using (var sb = Gfx.RR(r.X + 0.6f, my + 1.5f + i * 4.2f, 1.6f, 3.4f, 0.8f)) g.FillPath(b, sb);
                // con lăn: rãnh tối, bánh xe có khía
                Color wheel = kb.Rgb ? Gfx.Hsv(0.55f, 0.7f, 1f) : (kb.Neon ? kb.Accent1 : Gfx.C(dark ? "4A4A52" : "5A5A63"));
                if (clickM > 0) wheel = Gfx.Lerp(wheel, ClickMCol, clickM);
                if (clickM > 0) using (var b = new SolidBrush(Gfx.A(ClickMCol, (int)(110 * clickM)))) g.FillEllipse(b, cx - 5, r.Y + 2.5f, 10, 10);
                if (shape != 5) // tối giản: không con lăn (cả mặt là cảm ứng); bấm nút giữa chỉ loé vùng đầu chuột (ở trên)
                {
                    float wy = r.Y + (shape == 4 ? 3.8f : 4f);
                    using (var b = new SolidBrush(Gfx.Shade(col, 0.45f))) using (var slot = Gfx.RR(cx - 2.3f, wy - 0.6f, 4.6f, 7.4f, 2.2f)) g.FillPath(b, slot);
                    using (var wp = Gfx.RR(cx - 1.6f, wy, 3.2f, 6.2f, 1.6f))
                    using (var b = new LinearGradientBrush(new RectangleF(cx - 1.6f, wy, 3.2f, 6.2f), Gfx.Tint(wheel, 0.35f), Gfx.Shade(wheel, 0.7f), 0f))
                        g.FillPath(b, wp);
                    float roll = (tt * 6) % 1.2f;
                    using (var rib = new Pen(Color.FromArgb(110, 0, 0, 0), 0.35f))
                        for (float ry = wy + 0.6f + roll; ry < wy + 5.8f; ry += 1.2f) g.DrawLine(rib, cx - 1.3f, ry, cx + 1.3f, ry);
                }
                if (shape == 8) // gaming: hai nút nhỏ sau con lăn + hai nút DPI cạnh nút trái
                    using (var b = new SolidBrush(Gfx.Shade(col, dark ? 1.5f : 0.62f)))
                    {
                        using (var d = Gfx.RR(cx - 1.3f, r.Y + 11.4f, 2.6f, 1.5f, 0.7f)) g.FillPath(b, d);
                        using (var d = Gfx.RR(cx - 1.3f, r.Y + 13.4f, 2.6f, 1.5f, 0.7f)) g.FillPath(b, d);
                        using (var d = Gfx.RR(r.X + 5.6f, r.Y + 7f, 1.4f, 2.4f, 0.7f)) g.FillPath(b, d);
                        using (var d = Gfx.RR(r.X + 5.6f, r.Y + 10f, 1.4f, 2.4f, 0.7f)) g.FillPath(b, d);
                    }
                if (shape == 3) // lòng tai hồng
                    using (var b = new SolidBrush(Gfx.A(Gfx.C("FF9EC0"), 200)))
                    {
                        g.FillPolygon(b, new[] { Gfx.P(31.2f, 254.5f), Gfx.P(31.5f, 250), Gfx.P(34.2f, 253) });
                        g.FillPolygon(b, new[] { Gfx.P(44.8f, 254.5f), Gfx.P(44.5f, 250), Gfx.P(41.8f, 253) });
                    }
                if (shape == 6) // mỏng du lịch: dải nhôm giữa thân
                    using (var p = new Pen(Color.FromArgb(dark ? 60 : 90, 255, 255, 255), 0.8f)) g.DrawLine(p, cx, my + 3, cx, r.Bottom - 5);
                if (kb.MouseLight > 0 && shape != 5) // logo sáng ở lòng bàn tay (tối giản: logo mờ, không đèn)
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
