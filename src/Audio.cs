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
        public static volatile string PackError; // lý do gói tiếng gõ không nạp được gần nhất (null = ổn), cho trang Kiểm tra âm thanh
        public static string Use(string id, string userPack)
        {
            if (string.IsNullOrEmpty(id)) { Profile = ""; PackError = null; return null; }
            string err = null;
            try
            {
                string path = id == "pack" ? userPack : BuiltinDir(id);
                if (string.IsNullOrEmpty(path)) err = L.T("Không thấy gói âm thanh.", "Sound pack not found.");
                else if (path != loadedPath || packAll.Count == 0) lock (packGate) err = LoadPack(path);
                if (err == null && packAll.Count == 0) err = L.T("Gói âm thanh không có tiếng nào đọc được.", "The sound pack has no readable sounds.");
            }
            catch (Exception ex) { err = ex.Message; }
            PackError = err;
            if (err != null)
            {
                Profile = "";
                ErrorLog.Write("Tiếng gõ (" + id + ")", new Exception(err));
                return err;
            }
            Profile = id;
            return null;
        }

        static string BuiltinDir(string id)
        {
            var asm = System.Reflection.Assembly.GetExecutingAssembly();
            string pre = "snd/" + id + "/";
            // Ghi ra %LOCALAPPDATA%; không ghi được (thư mục bị khoá, phần mềm diệt virus chặn…) thì ghi vào thư mục Temp
            try { return ExtractTo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MeoGoPhim", "sounds", id), asm, pre); }
            catch (Exception ex)
            {
                ErrorLog.Write("Giải nén tiếng gõ (" + id + ")", ex);
                return ExtractTo(Path.Combine(Path.GetTempPath(), "MeoGoPhim-sounds", id), asm, pre);
            }
        }

        static string ExtractTo(string dir, System.Reflection.Assembly asm, string pre)
        {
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
        public static int MeowVolume = 70; // âm lượng tiếng mèo, riêng với tiếng gõ
        static readonly Random rng = new Random();

        // Phát tiếng nhấn phím vk
        public static void Play(int vk) { Sound(vk, false); }
        // Phát tiếng nhả phím (nhỏ hơn, cao hơn), như phím thật bật lên
        public static void Release(int vk) { Sound(vk, true); }

        // Đang họp (micro đang được dùng): im lặng hết
        public static bool Muted;
        // Lý do loa không phát được gần nhất, null = ổn
        public static string SpeakerError { get { return Mixer.LastError; } }

        // Kiểm tra âm thanh (Cài đặt › Âm thanh): từng khâu từ gói tiếng tới loa, viết ra cho người dùng đọc/gửi lại
        public static List<string> Check(out bool ok)
        {
            var o = new List<string>(); ok = true;
            int n = Mixer.Devices;
            string sp = Mixer.Probe();
            if (sp != null) { ok = false; o.Add("✗ " + sp); }
            else o.Add("✓ " + L.T("Mở được loa", "Speakers open") + " (" + n + L.T(" thiết bị", " devices") + ")");
            if (Profile != "") o.Add("✓ " + L.T("Gói tiếng gõ: ", "Key sounds: ") + Name(Profile) + " · " + packAll.Count + L.T(" tiếng", " sounds"));
            else if (PackError != null) { ok = false; o.Add("✗ " + L.T("Gói tiếng gõ lỗi: ", "Key sound pack failed: ") + PackError); }
            string why;
            var m = MeowCheck(out why);
            if (m) o.Add("✓ " + L.T("Tiếng mèo: ", "Cat sound: ") + MeowName(meowId));
            else { ok = false; o.Add("✗ " + L.T("Tiếng mèo lỗi: ", "Cat sound failed: ") + why); }
            o.Add("· " + L.T("Bộ đọc MP3/FLAC (Rust): ", "MP3/FLAC decoder (Rust): ") + (RustCore.Available ? L.T("có", "yes") : L.T("không nạp được, dùng bộ của Windows", "not loaded, using Windows'")));
            return o;
        }

        // Tiếng mèo: 0 và 1 = tiếng meo đã chọn (phát y nguyên), 2 = tiếng rừ rừ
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
                    Mixer.Play(ToPcm(b, 0.55f), MeowGain * 0.9f, true);
                    return;
                }
                // Tiếng mèo thu thật: phát nguyên bản như file gốc, không đổi cao độ, tốc độ hay độ to.
                // Chỉ theo thanh âm lượng: 100% = to đúng như file.
                var smp = MeowSample();
                if (smp != null) Mixer.Play(smp, MeowGain / 1.3f, true);
            }
            catch { }
        }

        // ---------- Chọn tiếng mèo (Cài đặt › Âm thanh) ----------
        // Tiếng có sẵn nằm trong sounds\cat\ (WAV nhúng trong exe; Meo 1–3 lấy từ Pixabay, miễn phí). "file" = file của bạn.
        public static readonly string[] MeowIds = { "pixabay", "meow3", "meow4", "old", "file" };
        public const string DefaultMeow = "pixabay";
        static string MeowBuiltinFile(string id)
        {
            switch (id)
            {
                case "pixabay": return "meow2.wav";
                case "meow3": return "meow3.wav";
                case "meow4": return "meow4.wav";
                case "old": return "meow.wav";
            }
            return null;
        }
        public static string MeowName(string id)
        {
            switch (id)
            {
                case "pixabay": return L.T("Meo 1", "Meow 1");
                case "meow3": return L.T("Meo 2", "Meow 2");
                case "meow4": return L.T("Meo 3", "Meow 3");
                case "old": return L.T("Meo cũ", "Old meow");
                case "file": return L.T("File của bạn", "Your file");
            }
            return id;
        }
        static string meowId = DefaultMeow, meowFile = "", meowKey;
        static short[] meowPcm;

        // Đổi tiếng mèo. Trả về lời báo lỗi (file của bạn không đọc được), null nếu được.
        public static string UseMeow(string id, string file)
        {
            if (Array.IndexOf(MeowIds, id) < 0) id = DefaultMeow;
            if (id == "file")
            {
                if (string.IsNullOrEmpty(file) || !File.Exists(file)) return L.T("Không thấy file tiếng mèo.", "Cat sound file not found.");
                string err;
                var pcm = ReadAudioRaw(file, out err);   // đọc nguyên bản, không chuẩn hoá âm lượng
                if (pcm == null) return err;
                meowId = id; meowFile = file; meowKey = id + "|" + file; meowPcm = pcm;
                return null;
            }
            meowId = id;
            return null;
        }

        // Tiếng mèo đang chọn, đọc sẵn một lần. Đọc không được (file của bạn bị xoá / hỏng…) thì kêu tạm "Meo cũ"
        // thay vì im lặng, ghi lý do vào log.txt một lần, và KHÔNG nhớ lỗi: lần kêu sau thử đọc lại.
        static bool MeowCheck(out string why)
        {
            why = null;
            try
            {
                if (meowId == "file")
                {
                    if (!File.Exists(meowFile)) { why = L.T("không thấy file ", "file not found: ") + meowFile; return false; }
                    return ReadAudioRaw(meowFile, out why) != null;
                }
                if (EmbeddedWav(MeowBuiltinFile(meowId)) != null) return true;
                why = MeowBuiltinFile(meowId); return false;
            }
            catch (Exception ex) { why = ex.Message; return false; }
        }
        static string meowFailKey;
        internal static short[] MeowSample()
        {
            string key = meowId == "file" ? meowId + "|" + meowFile : meowId;
            if (key == meowKey && meowPcm != null) return meowPcm;
            short[] pcm = null; string why = null;
            try
            {
                if (meowId == "file")
                {
                    if (File.Exists(meowFile)) pcm = ReadAudioRaw(meowFile, out why);
                    else why = "Không thấy file " + meowFile;
                }
                else
                {
                    pcm = EmbeddedWav(MeowBuiltinFile(meowId));
                    if (pcm == null) why = "Không đọc được tiếng có sẵn " + MeowBuiltinFile(meowId);
                }
            }
            catch (Exception ex) { why = ex.Message; pcm = null; }
            if (pcm != null) { meowKey = key; meowPcm = pcm; return pcm; }
            if (meowFailKey != key)
            {
                meowFailKey = key;
                ErrorLog.Write("Tiếng mèo (" + meowId + ")", new Exception(why ?? "không rõ lý do"));
            }
            return EmbeddedWav("meow.wav"); // "Meo cũ" luôn có sẵn trong exe
        }

        // Tiếng mèo có sẵn: WAV nhúng trong exe (snd/cat/…), đọc thẳng từ bộ nhớ, không cần phần Rust,
        // Media Foundation hay giải nén ra ổ đĩa, nên máy nào cũng kêu được.
        static readonly Dictionary<string, short[]> embeddedWav = new Dictionary<string, short[]>();
        static short[] EmbeddedWav(string name)
        {
            if (name == null) return null;
            lock (embeddedWav)
            {
                short[] pcm;
                if (embeddedWav.TryGetValue(name, out pcm)) return pcm;
                using (var st = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("snd/cat/" + name))
                using (var ms = new MemoryStream())
                {
                    if (st == null) return null;
                    st.CopyTo(ms);
                    pcm = WavBytes(ms.ToArray());
                }
                if (pcm != null && pcm.Length > 0) embeddedWav[name] = pcm;
                return pcm;
            }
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
        static float MeowGain { get { return (float)Math.Pow(Math.Max(0, Math.Min(100, MeowVolume)) / 100.0, 2) * 1.3f; } }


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
            // Phần Rust (meogo_core.dll) đọc được MP3, OGG, WAV, FLAC, M4A. Không có thì dùng cách cũ ở dưới.
            {
                int rr;
                var rm = RustCore.Decode(path, out rr);
                if (rm != null && rm.Length > 0 && rr > 0)
                {
                    float pk = 0;
                    foreach (var x in rm) pk = Math.Max(pk, Math.Abs(x));
                    if (pk > 0.99f) for (int i = 0; i < rm.Length; i++) rm[i] *= 0.99f / pk; // chỉ để khỏi rè khi file bị quá đỉnh
                    return Resample(rm, rr, Rate);
                }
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

            const int Voices = 8, MaxSamples = Rate * 3; // mỗi tiếng tối đa 3 giây (kể cả khoảng lặng đánh thức loa)
            // Loa Bluetooth / HDMI / USB im một lúc là tự ngủ, khi phát lại nuốt mất ~0,5 giây đầu: với tiếng mèo (chưa tới 2 giây,
            // thường kêu sau một lúc im) là mất gần hết. Nên tiếng mèo phát sau lúc loa im quá 5 giây được đệm 0,35 giây lặng ở đầu.
            const int WakePad = Rate * 35 / 100, ColdMs = 5000;
            static int lastWrite = Environment.TickCount - ColdMs - 1;
            static IntPtr[] dev, hdr, buf;
            static bool[] prepared;
            static int next;
            static readonly int HdrSize = Marshal.SizeOf(typeof(WAVEHDR));
            static readonly object gate = new object();

            // Mở loa mặc định hiện tại (WAVE_MAPPER). Chưa mở được (máy vừa khởi động, loa Bluetooth chưa kết nối,
            // không có loa…) thì đóng hết phần đã mở và thử lại sau 2 giây, đừng kẹt im lặng mãi.
            static int retryAt; // Environment.TickCount
            public static volatile string LastError; // lý do không phát được gần nhất (null = ổn), mèo nói ra một lần
            static bool Init()
            {
                if (dev != null) return true;
                if (closed || (retryAt != 0 && Environment.TickCount - retryAt < 0)) return false;
                var f = new WAVEFORMATEX { wFormatTag = 1, nChannels = 1, nSamplesPerSec = Rate, nAvgBytesPerSec = Rate * 2, nBlockAlign = 2, wBitsPerSample = 16 };
                var d = new IntPtr[Voices];
                for (int i = 0; i < Voices; i++)
                {
                    int r = waveOutOpen(out d[i], -1, ref f, IntPtr.Zero, IntPtr.Zero, 0);
                    if (r != 0)
                    {
                        for (int k = 0; k < i; k++) waveOutClose(d[k]);
                        retryAt = Environment.TickCount + 2000;
                        ErrorLog.Write("Mở loa", new Exception("waveOutOpen = " + r));
                        LastError = L.T("Không mở được loa (mã " + r + "). Kiểm tra máy có loa/tai nghe đang bật và được chọn làm mặc định.",
                                        "Couldn't open the speakers (code " + r + "). Check that a speaker or headset is on and set as default.");
                        return false;
                    }
                }
                dev = d; retryAt = 0; LastError = null;
                hdr = new IntPtr[Voices]; buf = new IntPtr[Voices]; prepared = new bool[Voices];
                for (int i = 0; i < Voices; i++) { hdr[i] = Marshal.AllocHGlobal(HdrSize); buf[i] = Marshal.AllocHGlobal(MaxSamples * 2); }
                return true;
            }

            // Kiểm tra âm thanh: mở loa ngay (bỏ qua lượt chờ thử lại) và trả về lỗi, null nếu mở được
            public static string Probe()
            {
                lock (gate) { retryAt = 0; return Init() ? null : LastError; }
            }
            [DllImport("winmm.dll")] static extern int waveOutGetNumDevs();
            public static int Devices { get { try { return waveOutGetNumDevs(); } catch { return -1; } } }

            // Đóng thiết bị đang mở (giữ app chạy): lần phát sau mở lại đúng loa mặc định lúc đó
            static void Reopen()
            {
                if (dev == null) return;
                for (int v = 0; v < Voices; v++)
                {
                    waveOutReset(dev[v]);
                    if (prepared[v]) waveOutUnprepareHeader(dev[v], hdr[v], HdrSize);
                    waveOutClose(dev[v]);
                    Marshal.FreeHGlobal(hdr[v]); Marshal.FreeHGlobal(buf[v]);
                }
                dev = null;
            }

            // Play chỉ bỏ tiếng vào hàng đợi rồi trả về ngay: hàm này được gọi từ hook phím, mà Windows bắt cả máy
            // chờ hook trả lời. Việc gửi tiếng cho waveOut (có thể mất ~10 ms khi phải dừng một tiếng đang kêu)
            // làm ở luồng âm thanh riêng.
            struct Job { public short[] Pcm; public float Gain; public bool Wake; }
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

            // wake: tiếng mèo, đệm khoảng lặng nếu loa vừa im lâu (xem WakePad)
            public static void Play(short[] pcm, float gain, bool padWake = false)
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
                jobs.Enqueue(new Job { Pcm = pcm, Gain = gain, Wake = padWake });
                wake.Set();
            }

            // Im quá 30 giây thì nhả loa: lần kêu sau mở lại theo loa mặc định mới nhất (vừa cắm tai nghe, đổi loa,
            // tai nghe Bluetooth kết nối lại…), không kẹt ở thiết bị cũ đã rút ra.
            static void Loop()
            {
                while (true)
                {
                    if (!wake.WaitOne(30000)) { lock (gate) Reopen(); continue; }
                    if (closed) return;
                    Job j;
                    while (!closed && jobs.TryDequeue(out j))
                        try { Write(j.Pcm, j.Gain, j.Wake); } catch { }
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

            static void Write(short[] pcm, float gain, bool wake)
            {
                lock (gate)
                {
                    bool cold = dev == null || Environment.TickCount - lastWrite > ColdMs;
                    if (!Init()) return;
                    lastWrite = Environment.TickCount;
                    int pad = wake && cold ? WakePad : 0;
                    int v = PickVoice();
                    waveOutReset(dev[v]);
                    if (prepared[v]) { waveOutUnprepareHeader(dev[v], hdr[v], HdrSize); prepared[v] = false; }
                    int n = Math.Min(pcm.Length + pad, MaxSamples);
                    var tmp = new short[n]; // pad mẫu đầu để 0 (lặng)
                    for (int i = pad; i < n; i++) tmp[i] = (short)Math.Max(-32767, Math.Min(32767, pcm[i - pad] * gain));
                    Marshal.Copy(tmp, 0, buf[v], n);
                    var h = new WAVEHDR { lpData = buf[v], dwBufferLength = n * 2 };
                    Marshal.StructureToPtr(h, hdr[v], false);
                    // thiết bị hỏng giữa chừng (rút loa USB, driver khởi động lại): đóng để lần sau mở lại
                    int r = waveOutPrepareHeader(dev[v], hdr[v], HdrSize);
                    if (r == 0) { prepared[v] = true; r = waveOutWrite(dev[v], hdr[v], HdrSize); }
                    if (r != 0)
                    {
                        ErrorLog.Write("Phát tiếng", new Exception("waveOut = " + r));
                        LastError = L.T("Loa báo lỗi (mã " + r + "), đang mở lại.", "The speaker reported an error (code " + r + "), reopening.");
                        Reopen();
                    }
                }
            }
        }
    }
}
