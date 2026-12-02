// Tiếng gõ phím: tự tổng hợp bằng code (nhiều kiểu switch) hoặc nạp gói âm thanh kiểu Mechvibes (file WAV).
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
        const int Rate = 22050;

        // ---------- Kiểu tiếng ----------
        public static readonly string[] Ids = { "", "blue", "brown", "red", "cream", "typewriter", "bubble", "laptop", "pack" };
        public static string Name(string id)
        {
            switch (id)
            {
                case "blue": return L.T("Switch xanh (lạch cạch)", "Blue switch (clicky)");
                case "brown": return L.T("Switch nâu (khấc nhẹ)", "Brown switch (tactile)");
                case "red": return L.T("Switch đỏ (êm)", "Red switch (linear)");
                case "cream": return L.T("Thock trầm", "Deep thock");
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
        static readonly Dictionary<string, short[][]> cache = new Dictionary<string, short[][]>();

        // Phát tiếng cho phím vk
        public static void Play(int vk)
        {
            if (Profile == "") return;
            try
            {
                short[] pcm = null;
                if (Profile == "pack") pcm = PackSound(vk);
                else
                {
                    int kind = vk == 0x20 ? 1 : vk == 0x0D ? 2 : vk == 0x08 || vk == 0x2E ? 3 : 0;
                    string key = Profile + ":" + kind;
                    short[][] set;
                    if (!cache.TryGetValue(key, out set))
                    {
                        set = new short[4][];
                        for (int i = 0; i < 4; i++) set[i] = Synth(Profile, kind, 0.95f + i * 0.035f, i);
                        cache[key] = set;
                    }
                    pcm = set[rng.Next(set.Length)];
                }
                if (pcm != null) Mixer.Play(pcm, Gain);
            }
            catch { }
        }

        // Tiếng "ting" khi đạt mốc combo; level càng cao càng nhiều nốt
        public static void Ding(int level)
        {
            if (Profile == "" && level < 0) return;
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
                Mixer.Play(ToPcm(buf), Gain);
            }
            catch { }
        }

        static float Gain { get { return (float)Math.Pow(Math.Max(0, Math.Min(100, Volume)) / 100.0, 2) * 1.2f; } }

        // ---------- Tổng hợp tiếng switch ----------
        // kind: 0 phím thường, 1 Space, 2 Enter, 3 Backspace. pitch: lệch cao độ nhẹ cho đỡ đều đều.
        static short[] Synth(string p, int kind, float pitch, int seed)
        {
            var r = new Random(seed * 31 + kind * 7 + p.Length);
            float pk = pitch * (kind == 1 ? 0.72f : kind == 2 ? 0.85f : kind == 3 ? 0.93f : 1f);
            float loud = kind == 1 || kind == 2 ? 1.15f : 1f;
            float len = kind == 1 ? 0.16f : 0.12f;
            if (p == "typewriter" && kind == 2) len = 0.75f;
            var b = new float[(int)(Rate * len)];
            switch (p)
            {
                case "blue":
                    Click(b, r, 0, 0.004f, 0.9f, 0.85f);
                    Click(b, r, 0.012f, 0.003f, 0.7f, 0.9f);
                    Tone(b, 0.0f, 3200 * pk, 0.015f, 0.18f);
                    Tone(b, 0.024f, 430 * pk, 0.03f, 0.38f * loud);
                    Thud(b, r, 0.024f, 0.012f, 0.35f * loud);
                    break;
                case "brown":
                    Click(b, r, 0, 0.003f, 0.4f, 0.6f);
                    Tone(b, 0.012f, 340 * pk, 0.035f, 0.5f * loud);
                    Thud(b, r, 0.012f, 0.014f, 0.4f * loud);
                    Click(b, r, 0.07f, 0.002f, 0.12f, 0.5f);
                    break;
                case "red":
                    Tone(b, 0, 290 * pk, 0.04f, 0.55f * loud);
                    Thud(b, r, 0, 0.016f, 0.45f * loud);
                    Click(b, r, 0.065f, 0.002f, 0.12f, 0.4f);
                    break;
                case "cream":
                    Tone(b, 0, 170 * pk, 0.06f, 0.7f * loud);
                    Tone(b, 0, 340 * pk, 0.03f, 0.25f * loud);
                    Thud(b, r, 0, 0.02f, 0.4f * loud);
                    break;
                case "typewriter":
                    Click(b, r, 0, 0.006f, 1f, 0.95f);
                    Tone(b, 0.001f, 1800 * pk, 0.04f, 0.18f);
                    Tone(b, 0.001f, 2650 * pk, 0.03f, 0.14f);
                    Thud(b, r, 0.004f, 0.01f, 0.4f);
                    if (kind == 2) { Tone(b, 0.05f, 2093, 0.6f, 0.45f); Tone(b, 0.05f, 4186, 0.3f, 0.12f); } // chuông xuống dòng
                    break;
                case "bubble":
                    for (int i = 0; i < b.Length; i++)
                    {
                        double t = i / (double)Rate;
                        double f = (900 - 450 * Math.Min(1, t / 0.04)) * pk;
                        b[i] += (float)(Math.Sin(2 * Math.PI * f * t) * Math.Exp(-t * 55) * 0.6 * loud);
                    }
                    break;
                default: // laptop
                    Click(b, r, 0, 0.002f, 0.4f, 0.8f);
                    Tone(b, 0, 900 * pk, 0.008f, 0.2f);
                    Thud(b, r, 0.003f, 0.006f, 0.2f);
                    break;
            }
            return ToPcm(b);
        }

        // tiếng tách: nhiễu trắng tắt nhanh, bright: 0..1 lọc thông cao
        static void Click(float[] b, Random r, float at, float dur, float amp, float bright)
        {
            int s = (int)(at * Rate); double prev = 0;
            for (int i = s; i < b.Length; i++)
            {
                double t = (i - s) / (double)Rate;
                if (t > dur * 6) break;
                double n = r.NextDouble() * 2 - 1;
                double hp = n - prev * (1 - bright); prev = n;
                b[i] += (float)(hp * Math.Exp(-t / dur) * amp);
            }
        }
        // tiếng cộc: nhiễu lọc thông thấp
        static void Thud(float[] b, Random r, float at, float dur, float amp)
        {
            int s = (int)(at * Rate); double lp = 0;
            for (int i = s; i < b.Length; i++)
            {
                double t = (i - s) / (double)Rate;
                if (t > dur * 6) break;
                lp += (r.NextDouble() * 2 - 1 - lp) * 0.18;
                b[i] += (float)(lp * Math.Exp(-t / dur) * amp * 2.2);
            }
        }
        static void Tone(float[] b, float at, float f, float decay, float amp)
        {
            int s = (int)(at * Rate);
            for (int i = s; i < b.Length; i++)
            {
                double t = (i - s) / (double)Rate;
                b[i] += (float)(Math.Sin(2 * Math.PI * f * t) * Math.Exp(-t / decay) * amp * Math.Min(1, t / 0.0008));
            }
        }
        static short[] ToPcm(float[] b)
        {
            var o = new short[b.Length];
            for (int i = 0; i < b.Length; i++) o[i] = (short)Math.Max(-32000, Math.Min(32000, b[i] * 22000));
            return o;
        }

        // ---------- Gói âm thanh kiểu Mechvibes ----------
        // Thư mục có config.json ("key_define_type": "single" = một file cắt theo [bắt đầu, độ dài] ms;
        // "multi" = mỗi phím một file). Hoặc một thư mục chỉ có các file .wav (phát ngẫu nhiên). Chỉ đọc được WAV.
        static short[] packSingle;
        static readonly Dictionary<int, short[]> packKeys = new Dictionary<int, short[]>();
        static readonly List<short[]> packAll = new List<short[]>();
        public static string PackName = "";

        static short[] PackSound(int vk)
        {
            if (packAll.Count == 0) return null;
            int sc = (int)Native.MapVirtualKey((uint)vk, 4); // MAPVK_VK_TO_VSC_EX: phím mở rộng có tiền tố E0
            if ((sc & 0xFF00) == 0xE000 || (sc & 0xFF00) == 0xE100) sc = 0xE000 | (sc & 0xFF);
            short[] s;
            if (packKeys.TryGetValue(sc, out s)) return s;
            return packAll[rng.Next(packAll.Count)];
        }

        // Trả về null nếu nạp được, ngược lại là lời báo lỗi
        public static string LoadPack(string path)
        {
            packKeys.Clear(); packAll.Clear(); packSingle = null; PackName = "";
            if (string.IsNullOrEmpty(path)) return L.T("Chưa chọn gói.", "No pack chosen.");
            try
            {
                string dir = Directory.Exists(path) ? path : Path.GetDirectoryName(path);
                string cfgPath = Path.Combine(dir, "config.json");
                if (File.Exists(cfgPath))
                {
                    var js = new System.Web.Script.Serialization.JavaScriptSerializer();
                    var root = js.DeserializeObject(File.ReadAllText(cfgPath)) as Dictionary<string, object>;
                    if (root == null) return L.T("config.json không đọc được.", "Couldn't read config.json.");
                    object v;
                    PackName = root.TryGetValue("name", out v) ? Convert.ToString(v) : Path.GetFileName(dir);
                    string type = root.TryGetValue("key_define_type", out v) ? Convert.ToString(v) : "single";
                    var defs = root.TryGetValue("defines", out v) ? v as Dictionary<string, object> : null;
                    if (defs == null) return L.T("config.json thiếu mục \"defines\".", "config.json has no \"defines\".");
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
                                if (!fp.EndsWith(".wav", StringComparison.OrdinalIgnoreCase))
                                    return L.T("Gói này dùng file " + Path.GetExtension(fp) + ". App chỉ đọc được file .wav.", "This pack uses " + Path.GetExtension(fp) + " files. Only .wav is supported.");
                                pcm = ReadWav(fp);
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
                        if (!fp.EndsWith(".wav", StringComparison.OrdinalIgnoreCase))
                            return L.T("Gói này dùng file " + Path.GetExtension(fp) + ". App chỉ đọc được file .wav (có thể đổi sang .wav bằng Audacity rồi sửa tên trong config.json).",
                                "This pack uses a " + Path.GetExtension(fp) + " file. Only .wav is supported (convert it with Audacity and update config.json).");
                        packSingle = ReadWav(fp);
                        if (packSingle == null) return L.T("File WAV không đọc được.", "Couldn't read the WAV file.");
                        foreach (var kv in defs)
                        {
                            var arr = kv.Value as object[];
                            int code;
                            if (arr == null || arr.Length < 2 || !int.TryParse(kv.Key, out code)) continue;
                            int st = (int)(Convert.ToDouble(arr[0]) / 1000.0 * Rate), len = (int)(Convert.ToDouble(arr[1]) / 1000.0 * Rate);
                            st = Math.Max(0, Math.Min(packSingle.Length, st)); len = Math.Max(0, Math.Min(packSingle.Length - st, len));
                            if (len <= 0) continue;
                            var cut = new short[len];
                            Array.Copy(packSingle, st, cut, 0, len);
                            packKeys[code] = cut;
                            packAll.Add(cut);
                        }
                    }
                }
                else
                {
                    // không có config.json: lấy mọi file .wav (hoặc đúng file .wav được chọn)
                    PackName = Path.GetFileName(dir);
                    var files = File.Exists(path) ? new[] { path } : Directory.GetFiles(dir, "*.wav");
                    foreach (var f in files) { var pcm = ReadWav(f); if (pcm != null) packAll.Add(pcm); }
                }
                if (packAll.Count == 0) return L.T("Không tìm thấy tiếng nào dùng được (cần file .wav).", "No usable sounds found (needs .wav files).");
                return null;
            }
            catch (Exception ex) { return L.T("Không nạp được gói: ", "Couldn't load the pack: ") + ex.Message; }
        }

        // Đọc WAV (PCM 8/16/24/32-bit hoặc float 32-bit), trộn về mono, đổi tần số về 22050 Hz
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
                    if (data == null || ch <= 0) return null;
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
                    int n = (int)((long)frames * Rate / Math.Max(1, rate));
                    var o16 = new short[n];
                    for (int i = 0; i < n; i++)
                    {
                        double src = i * (double)rate / Rate;
                        int a = (int)src; double k = src - a;
                        float va = mono[Math.Min(a, frames - 1)], vb = mono[Math.Min(a + 1, frames - 1)];
                        o16[i] = (short)Math.Max(-32767, Math.Min(32767, (va + (vb - va) * k) * 32767));
                    }
                    return o16;
                }
            }
            catch { return null; }
        }

        // ---------- Phát âm thanh: vài giọng waveOut, mỗi tiếng bấm dùng giọng kế tiếp ----------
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

            const int Voices = 6, MaxSamples = Rate * 2; // mỗi tiếng tối đa 2 giây
            static IntPtr[] dev, hdr, buf;
            static bool[] prepared;
            static int next;
            static readonly int HdrSize = Marshal.SizeOf(typeof(WAVEHDR));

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
                if (pcm == null || pcm.Length == 0 || gain <= 0 || !Init()) return;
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
