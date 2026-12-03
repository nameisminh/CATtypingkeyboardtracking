// Tiếng gõ phím: các gói âm thanh kiểu Mechvibes thu từ bàn phím thật (có sẵn trong exe),
// hoặc gói của bạn (WAV, OGG, MP3...). Có cả tiếng nhả phím nếu gói có.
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
        // Các gói có sẵn là gói Mechvibes thu từ bàn phím thật, nhúng trong exe (thư mục sounds\ của mã nguồn).
        public static readonly string[] Ids = { "", "f65", "x68", "knob", "velvet", "creamy", "c75", "sk75", "pack" };
        public static string Name(string id)
        {
            switch (id)
            {
                case "f65": return "AULA F65";
                case "x68": return "Attack Shark X68 HE";
                case "knob": return "Knob Keyboard";
                case "velvet": return "Velvet Moss";
                case "creamy": return "Custom Creamy";
                case "c75": return "YUNZII C75";
                case "sk75": return "Womier SK75 TMR";
                case "pack": return L.T("Gói của bạn", "Your pack");
                default: return L.T("Tắt", "Off");
            }
        }
        public static bool Valid(string id) { return Array.IndexOf(Ids, id) >= 0; }
        public const string DefaultId = "f65";

        // Chọn kiểu tiếng: gói có sẵn (giải nén từ exe ra %LOCALAPPDATA%) hoặc gói của bạn.
        // Trả về lời báo lỗi, null nếu được. Gói đang nạp rồi thì không nạp lại.
        static string loadedPath;
        public static string Use(string id, string userPack)
        {
            if (string.IsNullOrEmpty(id)) { Profile = ""; return null; }
            string path = id == "pack" ? userPack : BuiltinDir(id);
            if (string.IsNullOrEmpty(path)) { Profile = ""; return L.T("Không thấy gói âm thanh.", "Sound pack not found."); }
            if (path != loadedPath || packAll.Count == 0)
            {
                string err;
                lock (packGate) err = LoadPack(path);
                if (err != null) { Profile = ""; return err; }
            }
            Profile = id;
            return null;
        }

        static string BuiltinDir(string id)
        {
            var asm = System.Reflection.Assembly.GetExecutingAssembly();
            string pre = "snd/" + id + "/";
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MeoGoPhim", "sounds", id);
            bool any = false;
            foreach (var res in asm.GetManifestResourceNames())
            {
                if (!res.StartsWith(pre, StringComparison.Ordinal)) continue;
                any = true;
                string fp = Path.Combine(dir, res.Substring(pre.Length));
                using (var s = asm.GetManifestResourceStream(res))
                {
                    if (File.Exists(fp) && new FileInfo(fp).Length == s.Length) continue;
                    Directory.CreateDirectory(dir);
                    using (var f = File.Create(fp)) s.CopyTo(f);
                }
            }
            return any ? dir : null;
        }

        public static string Profile = "";
        public static int Volume = 70;
        static readonly Random rng = new Random();

        // Phát tiếng nhấn phím vk
        public static void Play(int vk) { Sound(vk, false); }
        // Phát tiếng nhả phím (nhỏ hơn, cao hơn), như phím thật bật lên
        public static void Release(int vk) { Sound(vk, true); }

        // Đang họp (micro đang được dùng): im lặng hết
        public static bool Muted;

        // Tiếng mèo tự tổng hợp (không cần file): 0 "meo~", 1 "mrrp?" ngắn và cao, 2 tiếng rừ rừ
        public static void Meow(int kind)
        {
            if (Muted) return;
            try
            {
                var r = new Random();
                if (kind == 2)
                {
                    // rừ rừ: tiếng ù trầm ~26 nhịp/giây, to nhỏ theo hơi thở
                    int n = (int)(Rate * 1.3);
                    var b = new float[n];
                    float lp = 0;
                    for (int i = 0; i < n; i++)
                    {
                        double t = i / (double)Rate;
                        double pulse = Math.Pow(Math.Max(0, Math.Sin(Math.PI * 26 * t)), 6);
                        double breath = 0.55 + 0.45 * Math.Sin(Math.PI * t / 1.3);
                        lp += ((float)(r.NextDouble() * 2 - 1) - lp) * 0.05f;           // tiếng ồn đã lọc trầm
                        b[i] = (float)((lp * 3 + Math.Sin(2 * Math.PI * 52 * t) * 0.4) * pulse * breath);
                    }
                    Mixer.Play(ToPcm(b, 0.55f), Gain * 0.9f);
                    return;
                }
                // Tiếng mèo thu thật (sounds\cat\meow.wav, nhúng trong exe). Mỗi lần cao thấp hơi khác cho khỏi nghe như lặp lại;
                // "mrrp?" ngắn = cùng tiếng đó phát nhanh và cao hơn như mèo con. Không đọc được file thì dùng tiếng tổng hợp.
                var smp = MeowSample();
                if (smp != null)
                {
                    double k = kind == 1 ? 1.18 + r.NextDouble() * 0.1 : 0.94 + r.NextDouble() * 0.12;
                    Mixer.Play(Repitch(smp, k), Gain * 0.45f);
                    return;
                }
                Mixer.Play(ToPcm(SynthMeow(kind, r), 0.5f), Gain * 0.8f);
            }
            catch { }
        }

        static short[] meowPcm;
        static bool meowTried;
        internal static short[] MeowSample()
        {
            if (meowTried) return meowPcm;
            meowTried = true;
            try
            {
                using (var s = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("snd/cat/meow.wav"))
                using (var ms = new MemoryStream())
                {
                    if (s == null) return null;
                    s.CopyTo(ms);
                    meowPcm = WavBytes(ms.ToArray());
                }
            }
            catch { meowPcm = null; }
            return meowPcm;
        }

        // WAV PCM 16-bit trong bộ nhớ → mono 44.1 kHz
        static short[] WavBytes(byte[] b)
        {
            int ch = 1, rate = Rate, bits = 16, p = 12;
            while (p + 8 <= b.Length)
            {
                string id = Encoding.ASCII.GetString(b, p, 4);
                int len = BitConverter.ToInt32(b, p + 4);
                if (id == "fmt ") { ch = BitConverter.ToInt16(b, p + 10); rate = BitConverter.ToInt32(b, p + 12); bits = BitConverter.ToInt16(b, p + 22); }
                else if (id == "data")
                {
                    if (bits != 16 || ch < 1) return null;
                    len = Math.Min(len, b.Length - p - 8);
                    int frames = len / (2 * ch);
                    var mono = new float[frames];
                    for (int i = 0; i < frames; i++)
                    {
                        float sum = 0;
                        for (int c = 0; c < ch; c++) sum += BitConverter.ToInt16(b, p + 8 + (i * ch + c) * 2);
                        mono[i] = sum / ch / 32768f;
                    }
                    if (rate == Rate) { var o = new short[frames]; for (int i = 0; i < frames; i++) o[i] = (short)Math.Max(-32767, Math.Min(32767, mono[i] * 32768f)); return o; }
                    return Resample(mono, rate, Rate);
                }
                p += 8 + len + (len & 1);
            }
            return null;
        }

        // Đổi cao độ bằng cách phát nhanh / chậm (k > 1: cao và ngắn hơn)
        static short[] Repitch(short[] s, double k)
        {
            if (Math.Abs(k - 1) < 0.001) return s;
            int n = (int)(s.Length / k);
            var o = new short[n];
            for (int i = 0; i < n; i++)
            {
                double x = i * k; int a = (int)x; double f = x - a;
                int v0 = s[Math.Min(a, s.Length - 1)], v1 = s[Math.Min(a + 1, s.Length - 1)];
                o[i] = (short)(v0 + (v1 - v0) * f);
            }
            return o;
        }

        // ---------- Tổng hợp tiếng mèo ----------
        // Mô hình nguồn-lọc như giọng nói: dây thanh (chuỗi bồi âm, cao độ lên rồi xuống, rung nhẹ, hơi run)
        // đi qua khoang miệng (3 cộng hưởng formant trượt theo khẩu hình m → i → a → o → u), cộng hơi thở (tiếng ồn lọc qua formant).
        // kind 0: "meo~" đầy đủ; 1: "mrrp?" ngắn, rung lưỡi rồi lên giọng như hỏi.
        // Khung khẩu hình: vị trí (0..1), F1, F2, F3 (Hz), độ "ngậm miệng" (âm m, tiếng mũi trầm)
        static readonly double[,] MeowShape = {
            { 0.00,  380, 1800, 3300, 1.0 },
            { 0.10,  520, 2500, 3600, 0.5 },
            { 0.22,  700, 2700, 3700, 0.0 },
            { 0.45, 1150, 2000, 3500, 0.0 },
            { 0.72,  850, 1400, 3200, 0.0 },
            { 1.00,  520,  950, 3000, 0.3 } };
        static readonly double[,] ChirpShape = {
            { 0.00,  420, 1700, 3200, 0.8 },
            { 0.45,  600, 1900, 3300, 0.3 },
            { 1.00,  900, 2400, 3500, 0.0 } };
        // cao độ (tỉ lệ so với cao độ gốc) theo vị trí
        static readonly double[,] MeowPitch = { { 0, 0.78 }, { 0.18, 0.95 }, { 0.40, 1.08 }, { 0.58, 1.02 }, { 0.85, 0.80 }, { 1, 0.70 } };
        static readonly double[,] ChirpPitch = { { 0, 0.85 }, { 0.5, 0.92 }, { 0.8, 1.15 }, { 1, 1.30 } };

        static double Smooth(double x) { x = Math.Max(0, Math.Min(1, x)); return x * x * (3 - 2 * x); }
        static double Curve(double[,] k, int col, double u)
        {
            int n = k.GetLength(0);
            if (u <= k[0, 0]) return k[0, col];
            for (int i = 1; i < n; i++)
                if (u <= k[i, 0])
                {
                    double s = Smooth((u - k[i - 1, 0]) / (k[i, 0] - k[i - 1, 0]));
                    return k[i - 1, col] + (k[i, col] - k[i - 1, col]) * s;
                }
            return k[n - 1, col];
        }

        // bộ lọc dải thông (biquad, đỉnh 0 dB) đổi tần số theo từng mẫu, dùng cho hơi thở
        struct Band
        {
            double x1, x2, y1, y2;
            public double Run(double x, double f, double q)
            {
                double w = 2 * Math.PI * Math.Min(f, Rate * 0.45) / Rate, al = Math.Sin(w) / (2 * q), cw = Math.Cos(w), a0 = 1 + al;
                double y = (al * x - al * x2 + 2 * cw * y1 - (1 - al) * y2) / a0;
                x2 = x1; x1 = x; y2 = y1; y1 = y;
                return y;
            }
        }

        internal static float[] SynthMeow(int kind, Random r)
        {
            bool chirp = kind == 1;
            var shape = chirp ? ChirpShape : MeowShape;
            var pitch = chirp ? ChirpPitch : MeowPitch;
            double dur = chirp ? 0.24 + r.NextDouble() * 0.06 : 0.52 + r.NextDouble() * 0.22;
            double basePitch = (chirp ? 640 : 700) * (0.88 + r.NextDouble() * 0.28);   // mỗi lần một giọng hơi khác
            double formScale = 0.94 + r.NextDouble() * 0.12;                           // khoang miệng to nhỏ khác nhau chút
            double vibRate = 5 + r.NextDouble() * 2, vibDepth = chirp ? 0.006 : 0.012;
            int len = (int)(Rate * dur);
            var buf = new float[len];
            double ph = 0, jitter = 0, shimmer = 0;
            var n2 = new Band(); var n3 = new Band(); var n1 = new Band();
            double[] gains = new double[48];
            int hCount = 0;
            for (int i = 0; i < len; i++)
            {
                double u = i / (double)len, t = i / (double)Rate;
                // run nhẹ cao độ và độ to (giọng thật không bao giờ đều tăm tắp)
                jitter += ((r.NextDouble() * 2 - 1) * 0.02 - jitter) * 0.002;
                shimmer += ((r.NextDouble() * 2 - 1) * 0.15 - shimmer) * 0.003;
                double f0 = basePitch * Curve(pitch, 1, u) * (1 + vibDepth * Math.Sin(2 * Math.PI * vibRate * t) + jitter);
                ph += 2 * Math.PI * f0 / Rate;
                if (ph > 2 * Math.PI * 1000) ph -= 2 * Math.PI * 1000;

                double F1 = Curve(shape, 1, u) * formScale, F2 = Curve(shape, 2, u) * formScale, F3 = Curve(shape, 3, u) * formScale;
                double nasal = Curve(shape, 4, u);
                // hệ số từng bồi âm qua khoang miệng: tính lại mỗi 32 mẫu cho nhẹ
                if ((i & 31) == 0)
                {
                    hCount = Math.Min(gains.Length, (int)(9000 / f0));
                    for (int h = 1; h <= hCount; h++)
                    {
                        double f = f0 * h;
                        double res = 1.0 / (1 + Math.Pow((f - F1) / 150, 2))
                                   + 0.75 / (1 + Math.Pow((f - F2) / 210, 2))
                                   + 0.35 / (1 + Math.Pow((f - F3) / 300, 2)) + 0.025;
                        // ngậm miệng (âm m): chỉ còn tiếng ù trầm qua mũi
                        double mouth = 1 - nasal * 0.85 * Smooth((f - 500) / 900);
                        gains[h - 1] = res * mouth / Math.Pow(h, 1.1);
                    }
                }
                double s = 0;
                for (int h = 1; h <= hCount; h++) s += gains[h - 1] * Math.Sin(ph * h);

                // hơi thở: tiếng ồn qua cộng hưởng F1-F3, rõ hơn ở đầu và cuối tiếng
                double wn = r.NextDouble() * 2 - 1;
                double breath = n1.Run(wn, F1, 3) * 0.5 + n2.Run(wn, F2, 5) + n3.Run(wn, F3, 6) * 0.6;
                double breathAmt = 0.06 + 0.16 * Smooth((u - 0.7) / 0.3) + 0.08 * (1 - Smooth(u / 0.15));

                double env;
                if (chirp)
                {
                    // "rrr": rung lưỡi ~26 lần/giây ở nửa đầu, rồi mở ra thành "p?" lên giọng
                    double rr = 0.35 + 0.65 * Math.Pow(0.5 + 0.5 * Math.Sin(2 * Math.PI * 26 * t), 2);
                    double trill = rr + (1 - rr) * Smooth((u - 0.42) / 0.18);   // nhả dần, không cắt đột ngột (khỏi kêu "tách")
                    env = Smooth(t / 0.025) * trill * (1 - Smooth((u - 0.8) / 0.2));
                }
                else
                    env = Smooth(t / 0.05) * (0.45 + 0.55 * Smooth(u / 0.2)) * (1 - Smooth((u - 0.55) / 0.45) * 0.92) * (1 - Smooth((u - 0.9) / 0.1));
                env *= 1 + shimmer;
                buf[i] = (float)((s + breath * breathAmt) * env);
            }
            return buf;
        }

        // Tiếng gõ phát ngay trên luồng hook phím. Đang nạp gói âm thanh (luồng giao diện) thì bỏ qua tiếng này,
        // không chờ: hook mà chờ thì cả máy gõ bị khựng.
        static readonly object packGate = new object();
        static void Sound(int vk, bool up)
        {
            if (Profile == "" || Muted) return;
            if (!System.Threading.Monitor.TryEnter(packGate)) return;
            try
            {
                short[] pcm = up ? PackUpSound(vk) : PackSound(vk);
                if (pcm != null) Mixer.Play(pcm, Gain * (up && Profile == "pack" ? 0.6f : 1f));
            }
            catch { }
            finally { System.Threading.Monitor.Exit(packGate); }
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
        // Gọi lúc thoát app (sau khi đã gỡ hook phím)
        public static void Shutdown() { try { Mixer.Close(); } catch { } }

        public static void Ding(int level)
        {
            if (Muted) return;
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
        public static string LoadPackSafe(string path) { lock (packGate) return LoadPack(path); }
        public static string LoadPack(string path)
        {
            string err = LoadCore(path);
            loadedPath = err == null ? path : null;
            return err;
        }

        static string LoadCore(string path)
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
                if (closed) return false;
                var f = new WAVEFORMATEX { wFormatTag = 1, nChannels = 1, nSamplesPerSec = Rate, nAvgBytesPerSec = Rate * 2, nBlockAlign = 2, wBitsPerSample = 16 };
                var d = new IntPtr[Voices];
                for (int i = 0; i < Voices; i++)
                    if (waveOutOpen(out d[i], -1, ref f, IntPtr.Zero, IntPtr.Zero, 0) != 0) return false;
                dev = d;
                hdr = new IntPtr[Voices]; buf = new IntPtr[Voices]; prepared = new bool[Voices];
                for (int i = 0; i < Voices; i++) { hdr[i] = Marshal.AllocHGlobal(HdrSize); buf[i] = Marshal.AllocHGlobal(MaxSamples * 2); }
                return true;
            }

            // Play chỉ bỏ tiếng vào hàng đợi rồi trả về ngay: hàm này được gọi từ hook phím, mà Windows bắt cả máy
            // chờ hook trả lời. Việc gửi tiếng cho waveOut (có thể mất ~10 ms khi phải dừng một tiếng đang kêu)
            // làm ở luồng âm thanh riêng.
            struct Job { public short[] Pcm; public float Gain; }
            static readonly System.Collections.Concurrent.ConcurrentQueue<Job> jobs = new System.Collections.Concurrent.ConcurrentQueue<Job>();
            static readonly System.Threading.AutoResetEvent wake = new System.Threading.AutoResetEvent(false);
            static volatile System.Threading.Thread worker;
            static readonly int FlagsOffset = (int)Marshal.OffsetOf(typeof(WAVEHDR), "dwFlags");

            [DllImport("winmm.dll")] static extern int waveOutClose(IntPtr hwo);
            static volatile bool closed;

            // Lúc thoát app: dừng và đóng thiết bị âm thanh. Để Windows tự dọn thì tiến trình có lúc nán lại ~2 giây.
            public static void Close()
            {
                closed = true;
                var w = worker;
                if (w != null) { wake.Set(); w.Join(500); } // cho luồng âm thanh tự kết thúc
                lock (gate)
                {
                    if (dev == null) return;
                    for (int v = 0; v < Voices; v++)
                    {
                        waveOutReset(dev[v]);
                        if (prepared[v]) { waveOutUnprepareHeader(dev[v], hdr[v], HdrSize); prepared[v] = false; }
                        waveOutClose(dev[v]);
                    }
                    dev = null;
                }
            }

            public static void Play(short[] pcm, float gain)
            {
                if (pcm == null || pcm.Length == 0 || gain <= 0 || closed) return;
                if (worker == null)
                    lock (gate)
                        if (worker == null)
                        {
                            var w = new System.Threading.Thread(Loop) { IsBackground = true, Name = "MeoGoPhim audio", Priority = System.Threading.ThreadPriority.AboveNormal };
                            w.Start();
                            worker = w;
                        }
                // gõ dồn nhanh hơn tốc độ phát: bỏ tiếng cũ nhất, đừng để tiếng phát trễ so với phím
                Job old;
                while (jobs.Count >= Voices && jobs.TryDequeue(out old)) { }
                jobs.Enqueue(new Job { Pcm = pcm, Gain = gain });
                wake.Set();
            }

            static void Loop()
            {
                while (true)
                {
                    wake.WaitOne();
                    if (closed) return;
                    Job j;
                    while (!closed && jobs.TryDequeue(out j))
                        try { Write(j.Pcm, j.Gain); } catch { }
                }
            }

            // Giọng rảnh (đã phát xong) thì dùng luôn; hết giọng rảnh mới phải dừng giọng cũ nhất
            static int PickVoice()
            {
                for (int k = 0; k < Voices; k++)
                {
                    int v = (next + k) % Voices;
                    if (!prepared[v] || (Marshal.ReadInt32(hdr[v], FlagsOffset) & 1 /*WHDR_DONE*/) != 0) { next = (v + 1) % Voices; return v; }
                }
                int o = next; next = (next + 1) % Voices;
                return o;
            }

            static void Write(short[] pcm, float gain)
            {
                lock (gate)
                {
                    if (!Init()) return;
                    int v = PickVoice();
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
