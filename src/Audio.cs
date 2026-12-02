// Tiếng gõ phím: tự tổng hợp theo cách một phím cơ thật phát ra tiếng (switch, keycap, vỏ phím, lò xo),
// hoặc nạp gói âm thanh kiểu Mechvibes (WAV, OGG, MP3...). Có cả tiếng nhả phím như phím thật.
// Phát qua waveOut với vài "giọng" để các tiếng bấm nhanh chồng lên nhau, không cắt nhau.
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace MeoGoPhim
{
    static class KeySound
    {
        const int Rate = 44100;

        // ---------- Kiểu tiếng ----------
        public static readonly string[] Ids = { "", "blue", "brown", "red", "cream", "rubber", "typewriter", "bubble", "laptop", "pack" };
        public static string Name(string id)
        {
            switch (id)
            {
                case "blue": return L.T("Switch xanh (lạch cạch)", "Blue switch (clicky)");
                case "brown": return L.T("Switch nâu (khấc nhẹ)", "Brown switch (tactile)");
                case "red": return L.T("Switch đỏ (êm, trơn)", "Red switch (linear)");
                case "cream": return L.T("Thock trầm", "Deep thock");
                case "rubber": return L.T("Đệm cao su (êm đầm)", "Rubber dome (muted)");
                case "typewriter": return L.T("Máy đánh chữ", "Typewriter");
                case "bubble": return L.T("Bong bóng", "Bubble pop");
                case "laptop": return L.T("Laptop", "Laptop");
                case "pack": return L.T("Gói của bạn", "Your pack");
                default: return L.T("Tắt", "Off");
            }
        }

        public static string Profile = "";
        public static int Volume = 70;
        static readonly Random rng = new Random();

        // Phát tiếng nhấn phím vk
        public static void Play(int vk) { Sound(vk, false); }
        // Phát tiếng nhả phím (nhỏ hơn, cao hơn), như phím thật bật lên
        public static void Release(int vk) { Sound(vk, true); }

        static void Sound(int vk, bool up)
        {
            if (Profile == "") return;
            try
            {
                short[] pcm;
                if (Profile == "pack") pcm = up ? PackUpSound(vk) : PackSound(vk);
                else pcm = Synth(Profile, vk, up);
                if (pcm != null) Mixer.Play(pcm, Gain * (up && Profile == "pack" ? 0.6f : 1f));
            }
            catch { }
        }

        // Nghe thử: gõ chữ "hello" + Space (nhấn rồi nhả từng phím)
        static System.Windows.Forms.Timer demo;
        public static void Demo()
        {
            if (Profile == "") return;
            int[] seq = { 0x48, 0x45, 0x4C, 0x4C, 0x4F, 0x20 };
            int step = 0;
            if (demo != null) demo.Dispose();
            demo = new System.Windows.Forms.Timer { Interval = 55 };
            demo.Tick += delegate
            {
                int i = step / 2;
                if (i >= seq.Length) { demo.Stop(); return; }
                if (step % 2 == 0) Play(seq[i]); else Release(seq[i]);
                step++;
            };
            Play(seq[0]); step = 1;
            demo.Start();
        }

        // Tiếng "ting" khi đạt mốc combo; level càng cao càng nhiều nốt
        public static void Ding(int level)
        {
            try
            {
                float[] notes = { 1318.5f, 1568f, 1975.5f, 2637f };
                int n = Math.Min(notes.Length, 2 + level);
                int len = (int)(Rate * (0.08 * n + 0.35));
                var buf = new float[len];
                for (int k = 0; k < n; k++)
                {
                    int start = (int)(Rate * 0.075 * k);
                    for (int i = start; i < len; i++)
                    {
                        double t = (i - start) / (double)Rate;
                        buf[i] += (float)(Math.Sin(2 * Math.PI * notes[k] * t) * Math.Exp(-t * 9) * 0.35
                                        + Math.Sin(2 * Math.PI * notes[k] * 2 * t) * Math.Exp(-t * 14) * 0.08);
                    }
                }
                Mixer.Play(ToPcm(buf, 0.7f), Gain);
            }
            catch { }
        }

        static float Gain { get { return (float)Math.Pow(Math.Max(0, Math.Min(100, Volume)) / 100.0, 2) * 1.3f; } }

        // ================= Tổng hợp tiếng phím cơ =================
        // Một lần bấm phím cơ gồm: thân switch trượt (sột nhẹ), click/khấc (nếu có), keycap đập xuống đáy
        // làm keycap + plate + vỏ cộng hưởng (vài tần số riêng tắt dần), và tiếng "cộc" trầm của vỏ.
        // Mỗi cộng hưởng = một xung nhiễu rất ngắn đi qua bộ lọc dải hẹp → nghe như nhựa thật, không "bíp" như sóng sin.
        // Mỗi phím có độ lệch tần số riêng (như phím ở chỗ khác nhau trên bàn phím), mỗi lần bấm lại lệch thêm chút.

        // Bộ lọc 2 cực (RBJ cookbook)
        class Biquad
        {
            double b0, b1, b2, a1, a2, x1, x2, y1, y2;
            Biquad(double b0, double b1, double b2, double a0, double a1, double a2)
            { this.b0 = b0 / a0; this.b1 = b1 / a0; this.b2 = b2 / a0; this.a1 = a1 / a0; this.a2 = a2 / a0; }
            public static Biquad Band(double f, double q)
            {
                double w = 2 * Math.PI * Math.Min(f, Rate * 0.45) / Rate, al = Math.Sin(w) / (2 * q);
                return new Biquad(al, 0, -al, 1 + al, -2 * Math.Cos(w), 1 - al);
            }
            public static Biquad Low(double f, double q = 0.707)
            {
                double w = 2 * Math.PI * Math.Min(f, Rate * 0.45) / Rate, al = Math.Sin(w) / (2 * q), c = Math.Cos(w);
                return new Biquad((1 - c) / 2, 1 - c, (1 - c) / 2, 1 + al, -2 * c, 1 - al);
            }
            public static Biquad High(double f, double q = 0.707)
            {
                double w = 2 * Math.PI * Math.Min(f, Rate * 0.45) / Rate, al = Math.Sin(w) / (2 * q), c = Math.Cos(w);
                return new Biquad((1 + c) / 2, -(1 + c), (1 + c) / 2, 1 + al, -2 * c, 1 - al);
            }
            public double Run(double x)
            {
                double y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
                x2 = x1; x1 = x; y2 = y1; y1 = y;
                return y;
            }
        }

        // Cộng hưởng: xung nhiễu ngắn đập vào một "vật" có tần số f, tắt dần trong khoảng decay giây
        static void Mode(float[] b, Random r, float at, double f, double decay, double amp)
        {
            double q = Math.Max(2, Math.PI * f * decay);
            var bp = Biquad.Band(f, q);
            int s = (int)(at * Rate), hit = (int)(Rate * 0.0007);
            double norm = amp * Math.Sqrt(q) * 0.55;
            int end = Math.Min(b.Length, s + (int)(Rate * decay * 7));
            for (int i = s; i < end; i++)
            {
                double x = i - s < hit ? (r.NextDouble() * 2 - 1) * (1 - (i - s) / (double)hit) : 0;
                b[i] += (float)(bp.Run(x) * norm);
            }
        }

        // Tiếng tách / sột: nhiễu trong một dải tần, tắt rất nhanh
        static void Noise(float[] b, Random r, float at, double dur, double lo, double hi, double amp)
        {
            var h = Biquad.High(lo); var l = Biquad.Low(hi);
            int s = (int)(at * Rate), end = Math.Min(b.Length, s + (int)(Rate * dur * 6));
            for (int i = s; i < end; i++)
            {
                double t = (i - s) / (double)Rate;
                double env = Math.Min(1, t / 0.00015) * Math.Exp(-t / dur);
                b[i] += (float)(l.Run(h.Run(r.NextDouble() * 2 - 1)) * env * amp);
            }
        }

        // Tiếng "cộc" của vỏ phím: nhiễu trầm tắt nhanh
        static void Thump(float[] b, Random r, float at, double f, double dur, double amp)
        {
            var l1 = Biquad.Low(f, 0.9); var l2 = Biquad.Low(f * 1.4);
            int s = (int)(at * Rate), end = Math.Min(b.Length, s + (int)(Rate * dur * 6));
            for (int i = s; i < end; i++)
            {
                double t = (i - s) / (double)Rate;
                b[i] += (float)(l2.Run(l1.Run(r.NextDouble() * 2 - 1)) * Math.Exp(-t / dur) * amp * 3.2);
            }
        }

        static float[] Buf(double sec) { return new float[(int)(Rate * sec)]; }

        static short[] Synth(string p, int vk, bool up)
        {
            // phím lớn có thanh cân bằng: Space, Enter, Backspace, Shift
            bool big = vk == 0x20 || vk == 0x0D || vk == 0x08 || vk == 0x10 || vk == 0xA0 || vk == 0xA1;
            bool space = vk == 0x20;
            // độ lệch riêng của từng phím (cố định) + chút ngẫu nhiên mỗi lần bấm
            int hsh = (int)(((uint)vk * 2654435761u) >> 8);
            double fk = (1 + ((hsh & 0xFF) / 255.0 - 0.5) * 0.12) * (1 + (rng.NextDouble() - 0.5) * 0.03);
            if (big) fk *= space ? 0.68 : 0.8;
            double ak = 0.9 + rng.NextDouble() * 0.2;
            var r = new Random(rng.Next());
            float[] b;

            if (up)
            {
                // nhả phím: stem bật lên chạm đỉnh vỏ switch, tiếng cao và nhỏ hơn
                if (p == "bubble") return null;
                b = Buf(0.07);
                double u = fk * 1.35;
                switch (p)
                {
                    case "blue":
                        Noise(b, r, 0, 0.0004, 3500, 11000, 0.35 * ak);
                        Mode(b, r, 0.0005f, 2600 * u, 0.006, 0.28 * ak);
                        Mode(b, r, 0.0005f, 4300 * u, 0.004, 0.16 * ak);
                        break;
                    case "cream":
                    case "rubber":
                        Mode(b, r, 0, 900 * u, 0.008, 0.16 * ak);
                        Thump(b, r, 0, 260, 0.004, 0.08 * ak);
                        break;
                    case "typewriter":
                        Mode(b, r, 0, 1400 * u, 0.02, 0.15 * ak);
                        break;
                    default:
                        Noise(b, r, 0, 0.0003, 2500, 9000, 0.18 * ak);
                        Mode(b, r, 0.0003f, 2000 * u, 0.006, 0.22 * ak);
                        Mode(b, r, 0.0003f, 3300 * u, 0.004, 0.12 * ak);
                        break;
                }
                if (big) { Noise(b, r, 0.004f, 0.0006, 2500, 8000, 0.12 * ak); }
                return ToPcm(b, 0.32f);
            }

            float bot; // lúc keycap chạm đáy
            switch (p)
            {
                case "blue": // click jacket: hai tiếng tách sắc, rồi keycap đập đáy
                    b = Buf(0.16);
                    Noise(b, r, 0, 0.002, 1500, 7000, 0.08 * ak);
                    Noise(b, r, 0.004f, 0.00035, 3000, 12000, 1.0 * ak);
                    Mode(b, r, 0.004f, 4800 * fk, 0.005, 0.32 * ak);
                    Mode(b, r, 0.004f, 6900 * fk, 0.003, 0.2 * ak);
                    Noise(b, r, 0.0115f, 0.0003, 3000, 12000, 0.55 * ak);
                    bot = 0.019f;
                    Mode(b, r, bot, 1850 * fk, 0.011, 0.75 * ak);
                    Mode(b, r, bot, 2750 * fk, 0.008, 0.45 * ak);
                    Mode(b, r, bot, 1250 * fk, 0.014, 0.35 * ak);
                    Thump(b, r, bot, 230, 0.007, 0.45 * ak);
                    break;
                case "brown": // khấc nhẹ (gần như không nghe), đáy hơi sáng
                    b = Buf(0.15);
                    Noise(b, r, 0, 0.0012, 1200, 6000, 0.14 * ak);
                    bot = 0.013f;
                    Noise(b, r, bot, 0.0003, 2500, 10000, 0.35 * ak);
                    Mode(b, r, bot, 1600 * fk, 0.013, 0.8 * ak);
                    Mode(b, r, bot, 2450 * fk, 0.009, 0.5 * ak);
                    Mode(b, r, bot, 1080 * fk, 0.017, 0.38 * ak);
                    Thump(b, r, bot, 210, 0.008, 0.55 * ak);
                    break;
                case "red": // trơn, đáy "clack" vừa
                    b = Buf(0.15);
                    Noise(b, r, 0, 0.003, 800, 4000, 0.05 * ak);
                    bot = 0.008f;
                    Noise(b, r, bot, 0.00028, 2500, 10000, 0.3 * ak);
                    Mode(b, r, bot, 1500 * fk, 0.014, 0.85 * ak);
                    Mode(b, r, bot, 2300 * fk, 0.01, 0.5 * ak);
                    Mode(b, r, bot, 950 * fk, 0.02, 0.4 * ak);
                    Thump(b, r, bot, 200, 0.009, 0.55 * ak);
                    break;
                case "cream": // keycap dày, vỏ đặc: tiếng "thock" trầm, ít cao tần
                    b = Buf(0.18);
                    bot = 0.006f;
                    Noise(b, r, bot, 0.0003, 1200, 5000, 0.18 * ak);
                    Mode(b, r, bot, 640 * fk, 0.02, 0.9 * ak);
                    Mode(b, r, bot, 1000 * fk, 0.014, 0.6 * ak);
                    Mode(b, r, bot, 1480 * fk, 0.009, 0.35 * ak);
                    Mode(b, r, bot, 360 * fk, 0.026, 0.45 * ak);
                    Thump(b, r, bot, 170, 0.012, 0.85 * ak);
                    break;
                case "rubber": // đệm cao su: êm, đục, nảy mềm
                    b = Buf(0.16);
                    Noise(b, r, 0, 0.004, 400, 1800, 0.08 * ak);
                    bot = 0.011f;
                    Mode(b, r, bot, 560 * fk, 0.022, 0.75 * ak);
                    Mode(b, r, bot, 880 * fk, 0.015, 0.45 * ak);
                    Thump(b, r, bot, 150, 0.014, 0.95 * ak);
                    Noise(b, r, bot, 0.0006, 900, 3000, 0.1 * ak);
                    break;
                case "typewriter": // cần chữ đập vào trục: tiếng tách kim loại to, vang dài
                    b = Buf(vk == 0x0D ? 0.8 : 0.22);
                    Noise(b, r, 0, 0.002, 600, 4000, 0.12 * ak);
                    bot = 0.012f;
                    Noise(b, r, bot, 0.0006, 2000, 12000, 1.0 * ak);
                    Mode(b, r, bot, 1750 * fk, 0.045, 0.45 * ak);
                    Mode(b, r, bot, 2650 * fk, 0.032, 0.35 * ak);
                    Mode(b, r, bot, 3900 * fk, 0.022, 0.25 * ak);
                    Mode(b, r, bot, 820 * fk, 0.05, 0.3 * ak);
                    Thump(b, r, bot, 180, 0.012, 0.6 * ak);
                    if (vk == 0x0D) { Mode(b, r, 0.08f, 2093, 0.35, 0.6); Mode(b, r, 0.08f, 4186, 0.2, 0.18); } // chuông xuống dòng
                    break;
                case "bubble":
                    b = Buf(0.12);
                    for (int i = 0; i < b.Length; i++)
                    {
                        double t = i / (double)Rate;
                        double f = (900 - 450 * Math.Min(1, t / 0.04)) * fk;
                        b[i] += (float)(Math.Sin(2 * Math.PI * f * t) * Math.Exp(-t * 55) * Math.Min(1, t / 0.001) * 0.6 * ak);
                    }
                    return ToPcm(b, 0.8f);
                default: // laptop: phím cắt kéo, hành trình ngắn, tiếng nhỏ khô
                    b = Buf(0.09);
                    bot = 0.003f;
                    Noise(b, r, bot, 0.0003, 2500, 9000, 0.3 * ak);
                    Mode(b, r, bot, 2500 * fk, 0.005, 0.5 * ak);
                    Mode(b, r, bot, 3700 * fk, 0.0035, 0.3 * ak);
                    Thump(b, r, bot, 300, 0.004, 0.25 * ak);
                    return ToPcm(b, 0.5f);
            }
            if (big)
            {
                // thanh cân bằng: thêm tiếng dây kim loại lạch xạch và tiếng vang dài hơn
                Noise(b, r, bot + 0.0035f, 0.0007, 2500, 9000, 0.3 * ak);
                Mode(b, r, bot + 0.0035f, 4100 * fk, 0.006, 0.18 * ak);
                Mode(b, r, bot, 520 * fk, 0.02, 0.35 * ak);
            }
            return ToPcm(b, big ? 0.95f : 0.8f);
        }

        // float → PCM 16-bit, chuẩn hoá đỉnh về mức peak (0..1)
        static short[] ToPcm(float[] b, float peak)
        {
            float mx = 1e-6f;
            for (int i = 0; i < b.Length; i++) mx = Math.Max(mx, Math.Abs(b[i]));
            float k = peak * 30000f / mx;
            // vuốt đuôi 3 ms cho khỏi kêu "tạch" khi cắt
            int fade = Math.Min(b.Length, (int)(Rate * 0.003));
            var o = new short[b.Length];
            for (int i = 0; i < b.Length; i++)
            {
                float v = b[i] * k;
                int left = b.Length - i;
                if (left < fade) v *= left / (float)fade;
                o[i] = (short)Math.Max(-32000, Math.Min(32000, v));
            }
            return o;
        }

        // ================= Gói âm thanh kiểu Mechvibes =================
        // Thư mục có config.json. Bản cũ: "key_define_type": "single" = một file cắt theo [bắt đầu, độ dài] ms;
        // "multi" = mỗi phím một file). Hoặc một thư mục chỉ có file âm thanh (phát ngẫu nhiên).
        // Đọc được WAV và OGG (bộ giải mã viết sẵn trong app, xem Vorbis.cs); MP3 / M4A / FLAC... nhờ Media Foundation của Windows.
        static readonly Dictionary<int, short[]> packKeys = new Dictionary<int, short[]>();
        static readonly Dictionary<int, short[]> packUp = new Dictionary<int, short[]>();
        static readonly List<short[]> packAll = new List<short[]>();
        static readonly List<short[]> packAllUp = new List<short[]>();
        // gói Mechvibes đời mới (config v2): phím gọi theo tên ("KeyA", "Space", "ShiftLeft"...)
        static readonly Dictionary<string, short[]> packNames = new Dictionary<string, short[]>();
        static readonly Dictionary<string, short[]> packNamesUp = new Dictionary<string, short[]>();
        public static string PackName = "";
        static readonly string[] AudioExt = { ".wav", ".ogg", ".mp3", ".m4a", ".flac", ".aac", ".wma", ".opus" };

        static int ScanCode(int vk)
        {
            int sc = (int)Native.MapVirtualKey((uint)vk, 4); // MAPVK_VK_TO_VSC_EX: phím mở rộng có tiền tố E0
            if ((sc & 0xFF00) == 0xE000 || (sc & 0xFF00) == 0xE100) sc = 0xE000 | (sc & 0xFF);
            return sc;
        }

        static short[] PackSound(int vk)
        {
            if (packAll.Count == 0) return null;
            short[] s;
            string nm = KeyCodeName(vk);
            if (nm != null && packNames.TryGetValue(nm, out s)) return s;
            if (packKeys.TryGetValue(ScanCode(vk), out s)) return s;
            return packAll[rng.Next(packAll.Count)];
        }

        static short[] PackUpSound(int vk)
        {
            if (packAllUp.Count == 0) return null;   // gói không có tiếng nhả phím thì im
            short[] s;
            string nm = KeyCodeName(vk);
            if (nm != null && packNamesUp.TryGetValue(nm, out s)) return s;
            if (packUp.TryGetValue(ScanCode(vk), out s)) return s;
            return packAllUp[rng.Next(packAllUp.Count)];
        }

        // Tên phím kiểu trình duyệt (KeyboardEvent.code) mà config v2 của Mechvibes dùng
        static string KeyCodeName(int vk)
        {
            if (vk >= 0x41 && vk <= 0x5A) return "Key" + (char)vk;
            if (vk >= 0x30 && vk <= 0x39) return "Digit" + (char)vk;
            if (vk >= 0x60 && vk <= 0x69) return "Numpad" + (vk - 0x60);
            if (vk >= 0x70 && vk <= 0x87) return "F" + (vk - 0x6F);
            switch (vk)
            {
                case 0x08: return "Backspace"; case 0x09: return "Tab"; case 0x0D: return "Enter";
                case 0x10: case 0xA0: return "ShiftLeft"; case 0xA1: return "ShiftRight";
                case 0x11: case 0xA2: return "ControlLeft"; case 0xA3: return "ControlRight";
                case 0x12: case 0xA4: return "AltLeft"; case 0xA5: return "AltRight";
                case 0x13: return "Pause"; case 0x14: return "CapsLock"; case 0x1B: return "Escape"; case 0x20: return "Space";
                case 0x21: return "PageUp"; case 0x22: return "PageDown"; case 0x23: return "End"; case 0x24: return "Home";
                case 0x25: return "ArrowLeft"; case 0x26: return "ArrowUp"; case 0x27: return "ArrowRight"; case 0x28: return "ArrowDown";
                case 0x2C: return "PrintScreen"; case 0x2D: return "Insert"; case 0x2E: return "Delete";
                case 0x5B: return "MetaLeft"; case 0x5C: return "MetaRight"; case 0x5D: return "ContextMenu";
                case 0x6A: return "NumpadMultiply"; case 0x6B: return "NumpadAdd"; case 0x6D: return "NumpadSubtract";
                case 0x6E: return "NumpadDecimal"; case 0x6F: return "NumpadDivide"; case 0x90: return "NumLock"; case 0x91: return "ScrollLock";
                case 0xBA: return "Semicolon"; case 0xBB: return "Equal"; case 0xBC: return "Comma"; case 0xBD: return "Minus";
                case 0xBE: return "Period"; case 0xBF: return "Slash"; case 0xC0: return "Backquote";
                case 0xDB: return "BracketLeft"; case 0xDC: return "Backslash"; case 0xDD: return "BracketRight"; case 0xDE: return "Quote";
            }
            return null;
        }

        // Config v2: { "audio_file", "definition_method": "single"|"multi",
        //   "definitions": { "KeyA": { "timing": [[nhấn_bắt_đầu, nhấn_kết_thúc], [nhả_bắt_đầu, nhả_kết_thúc]], "audio_file"? } } }  (ms)
        static string LoadV2(Dictionary<string, object> root, Dictionary<string, object> defs, string dir)
        {
            object v;
            string mainFile = root.TryGetValue("audio_file", out v) ? Convert.ToString(v) : "";
            var files = new Dictionary<string, short[]>(StringComparer.OrdinalIgnoreCase);
            var seen = new Dictionary<string, short[]>();
            string err = null;
            foreach (var kv in defs)
            {
                var def = kv.Value as Dictionary<string, object>;
                if (def == null) continue;
                string file = def.TryGetValue("audio_file", out v) && v != null ? Convert.ToString(v) : mainFile;
                if (string.IsNullOrEmpty(file)) continue;
                short[] whole;
                if (!files.TryGetValue(file, out whole))
                {
                    string fp = Path.Combine(dir, file);
                    whole = File.Exists(fp) ? ReadAudio(fp, out err) : null;
                    if (!File.Exists(fp)) err = L.T("Không thấy file âm thanh: " + file, "Sound file not found: " + file);
                    files[file] = whole;
                }
                if (whole == null) continue;
                var timing = def.TryGetValue("timing", out v) ? v as object[] : null;
                if (timing == null || timing.Length == 0)
                {
                    // gói multi không ghi thời điểm: phát cả file
                    if (!seen.ContainsKey(file + "|all")) { seen[file + "|all"] = whole; packAll.Add(whole); }
                    packNames[kv.Key] = whole;
                    continue;
                }
                for (int k = 0; k < Math.Min(2, timing.Length); k++)
                {
                    var pair = timing[k] as object[];
                    if (pair == null || pair.Length < 2) continue;
                    double a = Convert.ToDouble(pair[0]), b = Convert.ToDouble(pair[1]);
                    string id = file + "|" + a + "|" + b;
                    short[] cut;
                    if (!seen.TryGetValue(id, out cut))
                    {
                        cut = Cut(whole, a, b - a);
                        seen[id] = cut;
                        if (cut != null) (k == 0 ? packAll : packAllUp).Add(cut);
                    }
                    if (cut != null) (k == 0 ? packNames : packNamesUp)[kv.Key] = cut;
                }
            }
            return packAll.Count == 0 ? err ?? L.T("Gói không có tiếng nào dùng được.", "The pack has no usable sounds.") : null;
        }

        // Cắt một đoạn [bắt đầu, độ dài] (ms), vuốt đuôi 5 ms cho khỏi kêu tạch
        static short[] Cut(short[] whole, double startMs, double lenMs)
        {
            int st = (int)(startMs / 1000.0 * Rate), len = (int)(lenMs / 1000.0 * Rate);
            st = Math.Max(0, Math.Min(whole.Length, st)); len = Math.Max(0, Math.Min(whole.Length - st, len));
            if (len <= 0) return null;
            var cut = new short[len];
            Array.Copy(whole, st, cut, 0, len);
            int fade = Math.Min(len, Rate / 200);
            for (int i = 0; i < fade; i++) cut[len - 1 - i] = (short)(cut[len - 1 - i] * i / fade);
            return cut;
        }

        // Trả về null nếu nạp được, ngược lại là lời báo lỗi
        public static string LoadPack(string path)
        {
            packKeys.Clear(); packUp.Clear(); packAll.Clear(); packAllUp.Clear(); packNames.Clear(); packNamesUp.Clear(); PackName = "";
            if (string.IsNullOrEmpty(path)) return L.T("Chưa chọn gói.", "No pack chosen.");
            if (!Directory.Exists(path) && !File.Exists(path)) return L.T("Không thấy gói: " + path, "Pack not found: " + path);
            try
            {
                string dir = Directory.Exists(path) ? path : Path.GetDirectoryName(path);
                string cfgPath = Path.Combine(dir, "config.json");
                if (File.Exists(cfgPath))
                {
                    var js = new System.Web.Script.Serialization.JavaScriptSerializer { MaxJsonLength = 1 << 24 };
                    var root = js.DeserializeObject(File.ReadAllText(cfgPath)) as Dictionary<string, object>;
                    if (root == null) return L.T("config.json không đọc được.", "Couldn't read config.json.");
                    object v;
                    PackName = root.TryGetValue("name", out v) ? Convert.ToString(v) : Path.GetFileName(dir);
                    var defs2 = root.TryGetValue("definitions", out v) ? v as Dictionary<string, object> : null;
                    if (defs2 != null) return LoadV2(root, defs2, dir);   // Mechvibes đời mới
                    string type = root.TryGetValue("key_define_type", out v) ? Convert.ToString(v) : "single";
                    var defs = root.TryGetValue("defines", out v) ? v as Dictionary<string, object> : null;
                    if (defs == null) return L.T("config.json thiếu mục \"defines\".", "config.json has no \"defines\".");
                    string err = null;
                    if (type == "multi")
                    {
                        var loaded = new Dictionary<string, short[]>(StringComparer.OrdinalIgnoreCase);
                        foreach (var kv in defs)
                        {
                            string file = Convert.ToString(kv.Value);
                            if (string.IsNullOrEmpty(file)) continue;
                            short[] pcm;
                            if (!loaded.TryGetValue(file, out pcm))
                            {
                                string fp = Path.Combine(dir, file);
                                if (!File.Exists(fp)) continue;
                                pcm = ReadAudio(fp, out err);
                                loaded[file] = pcm;
                                if (pcm != null) packAll.Add(pcm);
                            }
                            int code;
                            if (pcm != null && int.TryParse(kv.Key, out code)) packKeys[code] = pcm;
                        }
                    }
                    else
                    {
                        string file = root.TryGetValue("sound", out v) ? Convert.ToString(v) : "";
                        string fp = Path.Combine(dir, file);
                        if (!File.Exists(fp)) return L.T("Không thấy file âm thanh: " + file, "Sound file not found: " + file);
                        var whole = ReadAudio(fp, out err);
                        if (whole == null) return err;
                        Slice(whole, defs, packKeys, packAll);
                        // một số gói có thêm tiếng nhả phím ("sound_up" + "defines_up")
                        string fu = root.TryGetValue("sound_up", out v) ? Convert.ToString(v) : "";
                        var du = root.TryGetValue("defines_up", out v) ? v as Dictionary<string, object> : null;
                        if (fu != "" && du != null && File.Exists(Path.Combine(dir, fu)))
                        {
                            string e2;
                            var wu = ReadAudio(Path.Combine(dir, fu), out e2);
                            if (wu != null) Slice(wu, du, packUp, packAllUp);
                        }
                    }
                    if (packAll.Count == 0) return err ?? L.T("Gói không có tiếng nào dùng được.", "The pack has no usable sounds.");
                }
                else
                {
                    // không có config.json: lấy mọi file âm thanh (hoặc đúng file được chọn)
                    PackName = File.Exists(path) ? Path.GetFileNameWithoutExtension(path) : Path.GetFileName(dir);
                    var files = new List<string>();
                    if (File.Exists(path)) files.Add(path);
                    else foreach (var f in Directory.GetFiles(dir)) if (Array.IndexOf(AudioExt, Path.GetExtension(f).ToLowerInvariant()) >= 0) files.Add(f);
                    string err = null;
                    foreach (var f in files) { var pcm = ReadAudio(f, out err); if (pcm != null) packAll.Add(pcm); }
                    if (packAll.Count == 0) return err ?? L.T("Không tìm thấy file âm thanh nào.", "No sound files found.");
                }
                return null;
            }
            catch (Exception ex) { return L.T("Không nạp được gói: ", "Couldn't load the pack: ") + ex.Message; }
        }

        // Cắt file dài thành từng tiếng theo [bắt đầu, độ dài] (ms)
        static void Slice(short[] whole, Dictionary<string, object> defs, Dictionary<int, short[]> map, List<short[]> all)
        {
            var seen = new Dictionary<long, short[]>();
            foreach (var kv in defs)
            {
                var arr = kv.Value as object[];
                int code;
                if (arr == null || arr.Length < 2 || !int.TryParse(kv.Key, out code)) continue;
                double a = Convert.ToDouble(arr[0]), d = Convert.ToDouble(arr[1]);
                long key = (long)(a * 16) << 24 ^ (long)(d * 16);
                short[] cut;
                if (!seen.TryGetValue(key, out cut))
                {
                    cut = Cut(whole, a, d);
                    if (cut == null) continue;
                    seen[key] = cut;
                    all.Add(cut);
                }
                map[code] = cut;
            }
        }

        // Đọc file rồi chuẩn hoá đỉnh về ~85% để gói nào cũng to ngang nhau
        static short[] ReadAudio(string path, out string err)
        {
            var pcm = ReadAudioRaw(path, out err);
            if (pcm == null) return null;
            int pk = 1;
            foreach (var x in pcm) pk = Math.Max(pk, Math.Abs((int)x));
            float k = 27800f / pk;
            if (k > 1.02f || k < 0.98f) for (int i = 0; i < pcm.Length; i++) pcm[i] = (short)Math.Max(-32767, Math.Min(32767, pcm[i] * k));
            return pcm;
        }

        static short[] ReadAudioRaw(string path, out string err)
        {
            err = null;
            if (path.EndsWith(".wav", StringComparison.OrdinalIgnoreCase))
            {
                var w = ReadWav(path);
                if (w != null) return w;
            }
            if (path.EndsWith(".ogg", StringComparison.OrdinalIgnoreCase))
            {
                // .ogg: dùng bộ giải mã Vorbis viết sẵn trong app, không cần Windows cài thêm gì
                int vr;
                var mono = Vorbis.Decode(path, out vr);
                if (mono != null && mono.Length > 0)
                {
                    float pk = 0;
                    foreach (var x in mono) pk = Math.Max(pk, Math.Abs(x));
                    if (pk > 0.99f) for (int i = 0; i < mono.Length; i++) mono[i] *= 0.99f / pk;
                    return Resample(mono, vr, Rate);
                }
            }
            var m = MediaDecoder.Read(path, Rate);
            if (m != null) return m;
            string ext = Path.GetExtension(path).ToLowerInvariant();
            err = ext == ".ogg"
                ? L.T("File " + Path.GetFileName(path) + " không phải Ogg Vorbis hợp lệ (có thể là Opus hoặc bị hỏng).", Path.GetFileName(path) + " isn't a valid Ogg Vorbis file (it may be Opus or damaged).")
                : L.T("Không đọc được file " + Path.GetFileName(path) + ".", "Couldn't read " + Path.GetFileName(path) + ".");
            return null;
        }

        // Đọc WAV (PCM 8/16/24/32-bit hoặc float 32-bit)
        static short[] ReadWav(string path)
        {
            try
            {
                using (var br = new BinaryReader(File.OpenRead(path)))
                {
                    if (Encoding.ASCII.GetString(br.ReadBytes(4)) != "RIFF") return null;
                    br.ReadInt32();
                    if (Encoding.ASCII.GetString(br.ReadBytes(4)) != "WAVE") return null;
                    int fmt = 1, ch = 1, rate = Rate, bits = 16; byte[] data = null;
                    while (br.BaseStream.Position + 8 <= br.BaseStream.Length)
                    {
                        string id = Encoding.ASCII.GetString(br.ReadBytes(4));
                        int size = br.ReadInt32();
                        if (id == "fmt ")
                        {
                            fmt = br.ReadInt16(); ch = br.ReadInt16(); rate = br.ReadInt32(); br.ReadInt32(); br.ReadInt16(); bits = br.ReadInt16();
                            if (size > 16) br.ReadBytes(size - 16);
                            if (fmt == -2) fmt = bits == 32 ? 3 : 1; // WAVE_FORMAT_EXTENSIBLE: đoán theo số bit
                        }
                        else if (id == "data") { data = br.ReadBytes(size); }
                        else br.ReadBytes(size);
                        if (size % 2 == 1 && br.BaseStream.Position < br.BaseStream.Length) br.ReadByte();
                    }
                    if (data == null || ch <= 0 || (fmt != 1 && fmt != 3)) return null;
                    int bps = bits / 8, frames = data.Length / (bps * ch);
                    var mono = new float[frames];
                    for (int f = 0; f < frames; f++)
                    {
                        double sum = 0;
                        for (int c = 0; c < ch; c++)
                        {
                            int o = (f * ch + c) * bps;
                            double v;
                            if (fmt == 3 && bits == 32) v = BitConverter.ToSingle(data, o);
                            else if (bits == 8) v = (data[o] - 128) / 128.0;
                            else if (bits == 16) v = BitConverter.ToInt16(data, o) / 32768.0;
                            else if (bits == 24) v = ((data[o] << 8 | data[o + 1] << 16 | data[o + 2] << 24) >> 8) / 8388608.0;
                            else v = BitConverter.ToInt32(data, o) / 2147483648.0;
                            sum += v;
                        }
                        mono[f] = (float)(sum / ch);
                    }
                    return Resample(mono, rate, Rate);
                }
            }
            catch { return null; }
        }

        // Đổi tần số lấy mẫu (nội suy tuyến tính) → PCM 16-bit
        internal static short[] Resample(float[] mono, int from, int to)
        {
            int frames = mono.Length;
            if (frames == 0) return null;
            int n = (int)((long)frames * to / Math.Max(1, from));
            var o16 = new short[n];
            for (int i = 0; i < n; i++)
            {
                double src = i * (double)from / to;
                int a = (int)src; double k = src - a;
                float va = mono[Math.Min(a, frames - 1)], vb = mono[Math.Min(a + 1, frames - 1)];
                o16[i] = (short)Math.Max(-32767, Math.Min(32767, (va + (vb - va) * k) * 32767));
            }
            return o16;
        }

        // ---------- Giải mã OGG / MP3 / M4A... bằng Media Foundation (có sẵn trong Windows) ----------
        static class MediaDecoder
        {
            [DllImport("mfplat.dll")] static extern int MFStartup(int version, int flags);
            [DllImport("mfplat.dll")] static extern int MFCreateMediaType(out IMFMediaType t);
            [DllImport("mfreadwrite.dll", CharSet = CharSet.Unicode)] static extern int MFCreateSourceReaderFromURL(string url, IntPtr attr, out IMFSourceReader r);

            static readonly Guid MajorType = new Guid("48eba18e-f8c9-4687-bf11-0a74c9f96a8f");
            static readonly Guid SubType = new Guid("f7e34c9a-42e8-4714-b74b-cb29d72c35e5");
            static readonly Guid AudioMajor = new Guid("73647561-0000-0010-8000-00AA00389B71");
            static readonly Guid Pcm = new Guid("00000001-0000-0010-8000-00AA00389B71");
            static readonly Guid Channels = new Guid("37e48bf5-645e-4c5b-89de-ada9e29b696a");
            static readonly Guid SampleRate = new Guid("5faeeae7-0290-4c31-9e8a-c534f68d9dba");
            static readonly Guid Bits = new Guid("f2deb57f-40fa-4764-aa33-ed4f2d1ff669");
            const int AllStreams = -2, FirstAudio = -3;
            static bool started;

            public static short[] Read(string path, int outRate)
            {
                IMFSourceReader rd = null; IMFMediaType want = null, cur = null;
                try
                {
                    if (!started) { if (MFStartup(0x20070, 1) < 0) return null; started = true; }
                    if (MFCreateSourceReaderFromURL(Path.GetFullPath(path), IntPtr.Zero, out rd) < 0 || rd == null) return null;
                    rd.SetStreamSelection(AllStreams, 0);
                    rd.SetStreamSelection(FirstAudio, 1);
                    if (MFCreateMediaType(out want) < 0) return null;
                    Guid g1 = MajorType, g2 = AudioMajor, g3 = SubType, g4 = Pcm, gb = Bits;
                    want.SetGUID(ref g1, ref g2);
                    want.SetGUID(ref g3, ref g4);
                    want.SetUINT32(ref gb, 16);
                    if (rd.SetCurrentMediaType(FirstAudio, IntPtr.Zero, want) < 0) return null;
                    if (rd.GetCurrentMediaType(FirstAudio, out cur) < 0 || cur == null) return null;
                    int ch, rate, bits;
                    Guid gc = Channels, gr = SampleRate;
                    if (cur.GetUINT32(ref gc, out ch) < 0 || cur.GetUINT32(ref gr, out rate) < 0) return null;
                    if (cur.GetUINT32(ref gb, out bits) < 0) bits = 16;
                    if (bits != 16 || ch <= 0 || rate <= 0) return null;

                    var ms = new MemoryStream();
                    long maxBytes = (long)rate * ch * 2 * 180; // tối đa 3 phút
                    while (ms.Length < maxBytes)
                    {
                        int idx, flags; long ts; IMFSample s;
                        if (rd.ReadSample(FirstAudio, 0, out idx, out flags, out ts, out s) < 0) break;
                        if (s != null)
                        {
                            IMFMediaBuffer mb;
                            if (s.ConvertToContiguousBuffer(out mb) >= 0 && mb != null)
                            {
                                IntPtr p; int max, len;
                                if (mb.Lock(out p, out max, out len) >= 0)
                                {
                                    var tmp = new byte[len];
                                    Marshal.Copy(p, tmp, 0, len);
                                    ms.Write(tmp, 0, len);
                                    mb.Unlock();
                                }
                                Marshal.ReleaseComObject(mb);
                            }
                            Marshal.ReleaseComObject(s);
                        }
                        if ((flags & 2) != 0) break; // hết file
                    }
                    var data = ms.ToArray();
                    int frames = data.Length / (2 * ch);
                    var mono = new float[frames];
                    for (int f = 0; f < frames; f++)
                    {
                        int sum = 0;
                        for (int c = 0; c < ch; c++) sum += BitConverter.ToInt16(data, (f * ch + c) * 2);
                        mono[f] = sum / (32768f * ch);
                    }
                    return Resample(mono, rate, outRate);
                }
                catch { return null; }
                finally
                {
                    if (cur != null) Marshal.ReleaseComObject(cur);
                    if (want != null) Marshal.ReleaseComObject(want);
                    if (rd != null) Marshal.ReleaseComObject(rd);
                }
            }

            // Chỉ khai báo các hàm cần dùng; các ô "_n" giữ đúng thứ tự bảng hàm của giao diện COM
            [ComImport, Guid("44ae0fa8-ea31-4109-8d2e-4cae4997c555"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
            interface IMFMediaType
            {
                void _0(); void _1(); void _2(); void _3();
                [PreserveSig] int GetUINT32([In] ref Guid key, out int value);
                void _5(); void _6(); void _7(); void _8(); void _9(); void _10(); void _11(); void _12(); void _13(); void _14(); void _15(); void _16(); void _17();
                [PreserveSig] int SetUINT32([In] ref Guid key, int value);
                void _19(); void _20();
                [PreserveSig] int SetGUID([In] ref Guid key, [In] ref Guid value);
            }

            [ComImport, Guid("70ae66f2-c809-4e4f-8915-bdcb406b7993"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
            interface IMFSourceReader
            {
                [PreserveSig] int GetStreamSelection(int idx, out int sel);
                [PreserveSig] int SetStreamSelection(int idx, int sel);
                [PreserveSig] int GetNativeMediaType(int idx, int typeIdx, out IMFMediaType t);
                [PreserveSig] int GetCurrentMediaType(int idx, out IMFMediaType t);
                [PreserveSig] int SetCurrentMediaType(int idx, IntPtr reserved, IMFMediaType t);
                [PreserveSig] int SetCurrentPosition(IntPtr fmt, IntPtr pos);
                [PreserveSig] int ReadSample(int idx, int ctl, out int actualIdx, out int flags, out long ts, out IMFSample sample);
            }

            [ComImport, Guid("c40a00f2-b93a-4d80-ae8c-5a1c634f58e4"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
            interface IMFSample
            {
                void _0(); void _1(); void _2(); void _3(); void _4(); void _5(); void _6(); void _7(); void _8(); void _9();
                void _10(); void _11(); void _12(); void _13(); void _14(); void _15(); void _16(); void _17(); void _18(); void _19();
                void _20(); void _21(); void _22(); void _23(); void _24(); void _25(); void _26(); void _27(); void _28(); void _29();
                void GetSampleFlags(); void SetSampleFlags(); void GetSampleTime(); void SetSampleTime();
                void GetSampleDuration(); void SetSampleDuration(); void GetBufferCount(); void GetBufferByIndex();
                [PreserveSig] int ConvertToContiguousBuffer(out IMFMediaBuffer buf);
            }

            [ComImport, Guid("045FA593-8799-42b8-BC8D-8968C6453507"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
            interface IMFMediaBuffer
            {
                [PreserveSig] int Lock(out IntPtr buf, out int max, out int cur);
                [PreserveSig] int Unlock();
            }
        }

        // ================= Phát âm thanh: vài giọng waveOut, mỗi tiếng bấm dùng giọng kế tiếp =================
        static class Mixer
        {
            [StructLayout(LayoutKind.Sequential)]
            struct WAVEFORMATEX { public short wFormatTag, nChannels; public int nSamplesPerSec, nAvgBytesPerSec; public short nBlockAlign, wBitsPerSample, cbSize; }
            [StructLayout(LayoutKind.Sequential)]
            struct WAVEHDR { public IntPtr lpData; public int dwBufferLength, dwBytesRecorded; public IntPtr dwUser; public int dwFlags, dwLoops; public IntPtr lpNext, reserved; }
            [DllImport("winmm.dll")] static extern int waveOutOpen(out IntPtr hwo, int uDeviceID, ref WAVEFORMATEX fmt, IntPtr cb, IntPtr inst, int flags);
            [DllImport("winmm.dll")] static extern int waveOutPrepareHeader(IntPtr hwo, IntPtr pwh, int cb);
            [DllImport("winmm.dll")] static extern int waveOutUnprepareHeader(IntPtr hwo, IntPtr pwh, int cb);
            [DllImport("winmm.dll")] static extern int waveOutWrite(IntPtr hwo, IntPtr pwh, int cb);
            [DllImport("winmm.dll")] static extern int waveOutReset(IntPtr hwo);

            const int Voices = 8, MaxSamples = Rate * 2; // mỗi tiếng tối đa 2 giây
            static IntPtr[] dev, hdr, buf;
            static bool[] prepared;
            static int next;
            static readonly int HdrSize = Marshal.SizeOf(typeof(WAVEHDR));
            static readonly object gate = new object();

            static bool Init()
            {
                if (dev != null) return true;
                var f = new WAVEFORMATEX { wFormatTag = 1, nChannels = 1, nSamplesPerSec = Rate, nAvgBytesPerSec = Rate * 2, nBlockAlign = 2, wBitsPerSample = 16 };
                var d = new IntPtr[Voices];
                for (int i = 0; i < Voices; i++)
                    if (waveOutOpen(out d[i], -1, ref f, IntPtr.Zero, IntPtr.Zero, 0) != 0) return false;
                dev = d;
                hdr = new IntPtr[Voices]; buf = new IntPtr[Voices]; prepared = new bool[Voices];
                for (int i = 0; i < Voices; i++) { hdr[i] = Marshal.AllocHGlobal(HdrSize); buf[i] = Marshal.AllocHGlobal(MaxSamples * 2); }
                return true;
            }

            public static void Play(short[] pcm, float gain)
            {
                if (pcm == null || pcm.Length == 0 || gain <= 0) return;
                lock (gate)
                {
                    if (!Init()) return;
                    int v = next; next = (next + 1) % Voices;
                    waveOutReset(dev[v]);
                    if (prepared[v]) { waveOutUnprepareHeader(dev[v], hdr[v], HdrSize); prepared[v] = false; }
                    int n = Math.Min(pcm.Length, MaxSamples);
                    var tmp = new short[n];
                    for (int i = 0; i < n; i++) tmp[i] = (short)Math.Max(-32767, Math.Min(32767, pcm[i] * gain));
                    Marshal.Copy(tmp, 0, buf[v], n);
                    var h = new WAVEHDR { lpData = buf[v], dwBufferLength = n * 2 };
                    Marshal.StructureToPtr(h, hdr[v], false);
                    if (waveOutPrepareHeader(dev[v], hdr[v], HdrSize) != 0) return;
                    prepared[v] = true;
                    waveOutWrite(dev[v], hdr[v], HdrSize);
                }
            }
        }
    }
}
