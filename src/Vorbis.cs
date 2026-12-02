// Bộ giải mã Ogg Vorbis viết tay (theo đặc tả Vorbis I), để đọc gói âm thanh Mechvibes dạng .ogg
// mà không cần Windows cài thêm bộ giải mã. Chỉ cần giải mã cả file một lần lúc nạp gói, nên ưu tiên dễ đọc hơn tốc độ.
// Các bước: tách gói (packet) từ trang Ogg → đọc 3 header (thông tin, chú thích, thiết lập: codebook, floor,
// residue, mapping, mode) → mỗi gói audio: floor (đường bao phổ) × residue (chi tiết phổ), ghép kênh, IMDCT, cửa sổ, chồng mép.
using System;
using System.Collections.Generic;
using System.IO;

namespace MeoGoPhim
{
    static class Vorbis
    {
        // Giải mã file .ogg → âm mono (float -1..1) và tần số lấy mẫu. Lỗi / không phải Vorbis → null.
        public static float[] Decode(string path, out int rate, int maxSeconds = 180)
        {
            rate = 0;
            try
            {
                var packets = OggPackets(File.ReadAllBytes(path));
                if (packets.Count < 3) return null;
                var d = new Decoder();
                if (!d.ReadIdent(packets[0]) || !d.ReadSetup(packets[2])) return null;
                rate = d.Rate;
                var outp = new List<float>(d.Rate * 4);
                long limit = (long)d.Rate * maxSeconds;
                for (int i = 3; i < packets.Count && outp.Count < limit; i++) d.DecodePacket(packets[i], outp);
                return outp.ToArray();
            }
            catch { return null; }
        }

        // ---------- Lớp Ogg: ghép các đoạn (segment) của luồng đầu tiên thành từng gói ----------
        static List<byte[]> OggPackets(byte[] f)
        {
            var list = new List<byte[]>();
            var cur = new MemoryStream();
            int pos = 0, serial = 0; bool haveSerial = false;
            while (pos + 27 <= f.Length)
            {
                if (f[pos] != 'O' || f[pos + 1] != 'g' || f[pos + 2] != 'g' || f[pos + 3] != 'S') { pos++; continue; } // tìm lại chỗ đồng bộ
                int sn = BitConverter.ToInt32(f, pos + 14);
                int nseg = f[pos + 26];
                if (pos + 27 + nseg > f.Length) break;
                int dataPos = pos + 27 + nseg, total = 0;
                for (int i = 0; i < nseg; i++) total += f[pos + 27 + i];
                if (dataPos + total > f.Length) break;
                if (!haveSerial) { serial = sn; haveSerial = true; }
                if (sn == serial)
                {
                    int p = dataPos;
                    for (int i = 0; i < nseg; i++)
                    {
                        int lace = f[pos + 27 + i];
                        cur.Write(f, p, lace); p += lace;
                        if (lace < 255) { list.Add(cur.ToArray()); cur.SetLength(0); }
                    }
                }
                pos = dataPos + total;
            }
            return list;
        }

        // ---------- Đọc bit (bit thấp trước, như đặc tả Vorbis) ----------
        class Bits
        {
            readonly byte[] d; int pos; int bit;
            public bool Eop;
            public Bits(byte[] data) { d = data; }
            public int Read(int n)
            {
                int v = 0;
                for (int i = 0; i < n; i++)
                {
                    if (pos >= d.Length) { Eop = true; return 0; }
                    if (((d[pos] >> bit) & 1) != 0) v |= 1 << i;
                    if (++bit == 8) { bit = 0; pos++; }
                }
                return v;
            }
            public uint ReadU32() { uint lo = (uint)Read(16); uint hi = (uint)Read(16); return lo | hi << 16; }
            public bool Flag() { return Read(1) != 0; }
        }

        static int ILog(int x) { int n = 0; while (x > 0) { n++; x >>= 1; } return n; }

        static float Float32(uint x)
        {
            double mant = x & 0x1fffff; int exp = (int)((x & 0x7fe00000) >> 21);
            if ((x & 0x80000000) != 0) mant = -mant;
            return (float)(mant * Math.Pow(2, exp - 788));
        }

        // ---------- Codebook: mã Huffman + bảng vector (VQ) ----------
        class Codebook
        {
            public int Dims, Entries;
            int[] tree;            // mỗi nút 2 ô: >= 0 là nút con, < 0 là lá (~entry), int.MinValue là trống
            int single = -1;       // codebook chỉ có một mục
            public float[] Vq;     // Entries * Dims, null nếu không có bảng

            public void Read(Bits b)
            {
                if (b.Read(24) != 0x564342) throw new InvalidDataException("codebook sync");
                Dims = b.Read(16); Entries = b.Read(24);
                var len = new int[Entries];
                if (!b.Flag())
                {
                    bool sparse = b.Flag();
                    for (int i = 0; i < Entries; i++) len[i] = !sparse || b.Flag() ? b.Read(5) + 1 : 0;
                }
                else
                {
                    int cur = 0, l = b.Read(5) + 1;
                    while (cur < Entries)
                    {
                        int num = b.Read(ILog(Entries - cur));
                        for (int i = 0; i < num && cur < Entries; i++) len[cur++] = l;
                        l++;
                    }
                }
                BuildTree(len);

                int lookup = b.Read(4);
                if (lookup == 1 || lookup == 2)
                {
                    float min = Float32(b.ReadU32()), delta = Float32(b.ReadU32());
                    int vbits = b.Read(4) + 1; bool seq = b.Flag();
                    int nvals = lookup == 1 ? Lookup1(Entries, Dims) : Entries * Dims;
                    var mult = new int[nvals];
                    for (int i = 0; i < nvals; i++) mult[i] = b.Read(vbits);
                    Vq = new float[Entries * Dims];
                    for (int e = 0; e < Entries; e++)
                    {
                        float last = 0; int div = 1;
                        for (int k = 0; k < Dims; k++)
                        {
                            int off = lookup == 1 ? (e / div) % nvals : e * Dims + k;
                            float v = mult[off] * delta + min + last;
                            if (seq) last = v;
                            Vq[e * Dims + k] = v;
                            if (lookup == 1) div *= nvals;
                        }
                    }
                }
                else if (lookup != 0) throw new InvalidDataException("lookup type");
            }

            static int Lookup1(int entries, int dims)
            {
                int r = (int)Math.Floor(Math.Pow(entries, 1.0 / dims));
                while (Math.Pow(r + 1, dims) <= entries) r++;
                while (r > 0 && Math.Pow(r, dims) > entries) r--;
                return r;
            }

            // Gán mã theo đặc tả: mỗi mục lấy mã "trống" nhỏ nhất ở đúng độ dài của nó
            void BuildTree(int[] len)
            {
                var nodes = new List<int> { int.MinValue, int.MinValue };
                var avail = new uint[33];
                int used = 0, first = -1;
                for (int i = 0; i < len.Length; i++) if (len[i] > 0) { used++; if (first < 0) first = i; }
                if (used == 0) { tree = nodes.ToArray(); return; }
                if (used == 1) { single = first; tree = nodes.ToArray(); return; }
                Insert(nodes, 0, len[first], first);
                for (int i = 1; i <= len[first]; i++) avail[i] = 1u << (32 - i);
                for (int e = first + 1; e < len.Length; e++)
                {
                    int z = len[e];
                    if (z == 0) continue;
                    while (z > 0 && avail[z] == 0) z--;
                    if (z == 0) throw new InvalidDataException("codebook overspecified");
                    uint res = avail[z]; avail[z] = 0;
                    Insert(nodes, res, len[e], e);
                    for (int y = len[e]; y > z; y--) avail[y] = res + (1u << (32 - y));
                }
                tree = nodes.ToArray();
            }

            static void Insert(List<int> nodes, uint code, int l, int entry)
            {
                int node = 0;
                for (int k = 0; k < l; k++)
                {
                    int bit = (int)((code >> (31 - k)) & 1);
                    int slot = node * 2 + bit;
                    if (k == l - 1) { nodes[slot] = ~entry; return; }
                    if (nodes[slot] == int.MinValue || nodes[slot] < 0)
                    {
                        nodes[slot] = nodes.Count / 2;
                        nodes.Add(int.MinValue); nodes.Add(int.MinValue);
                    }
                    node = nodes[slot];
                }
            }

            // Đọc một mục; -1 nếu hết gói / mã sai
            public int Scalar(Bits b)
            {
                if (single >= 0) { b.Read(1); return b.Eop ? -1 : single; }
                int node = 0;
                while (true)
                {
                    int bit = b.Read(1);
                    if (b.Eop) return -1;
                    int next = tree[node * 2 + bit];
                    if (next == int.MinValue) return -1;
                    if (next < 0) return ~next;
                    node = next;
                }
            }
        }

        // ---------- Floor kiểu 1: đường gấp khúc trong thang dB ----------
        class Floor1
        {
            public int[] PartClass, ClassDim, ClassSub, ClassMaster;
            public int[][] SubBooks;
            public int Mult, Values;
            public int[] X, Low, High, Order;

            public void Read(Bits b)
            {
                int parts = b.Read(5);
                PartClass = new int[parts];
                int maxClass = -1;
                for (int i = 0; i < parts; i++) { PartClass[i] = b.Read(4); maxClass = Math.Max(maxClass, PartClass[i]); }
                int nc = maxClass + 1;
                ClassDim = new int[nc]; ClassSub = new int[nc]; ClassMaster = new int[nc]; SubBooks = new int[nc][];
                for (int c = 0; c < nc; c++)
                {
                    ClassDim[c] = b.Read(3) + 1;
                    ClassSub[c] = b.Read(2);
                    if (ClassSub[c] > 0) ClassMaster[c] = b.Read(8);
                    SubBooks[c] = new int[1 << ClassSub[c]];
                    for (int j = 0; j < SubBooks[c].Length; j++) SubBooks[c][j] = b.Read(8) - 1;
                }
                Mult = b.Read(2) + 1;
                int rb = b.Read(4);
                var xs = new List<int> { 0, 1 << rb };
                foreach (int pc in PartClass) for (int j = 0; j < ClassDim[pc]; j++) xs.Add(b.Read(rb));
                X = xs.ToArray(); Values = X.Length;
                Low = new int[Values]; High = new int[Values];
                for (int i = 2; i < Values; i++)
                {
                    int lo = 0, hi = 1, lx = -1, hx = int.MaxValue;
                    for (int j = 0; j < i; j++)
                    {
                        if (X[j] < X[i] && X[j] > lx) { lx = X[j]; lo = j; }
                        if (X[j] > X[i] && X[j] < hx) { hx = X[j]; hi = j; }
                    }
                    Low[i] = lo; High[i] = hi;
                }
                Order = new int[Values];
                for (int i = 0; i < Values; i++) Order[i] = i;
                Array.Sort(Order, delegate(int a, int c) { return X[a] != X[c] ? X[a].CompareTo(X[c]) : a.CompareTo(c); });
            }

            static readonly int[] Ranges = { 256, 128, 86, 64 };

            // Đọc floor của một kênh; trả về null nếu kênh im lặng
            public int[] DecodeY(Bits b, Codebook[] books)
            {
                if (!b.Flag()) return null;
                int range = Ranges[Mult - 1], rbits = ILog(range - 1);
                var y = new int[Values];
                y[0] = b.Read(rbits); y[1] = b.Read(rbits);
                int off = 2;
                foreach (int c in PartClass)
                {
                    int cdim = ClassDim[c], cbits = ClassSub[c], csub = (1 << cbits) - 1, cval = 0;
                    if (cbits > 0) { cval = books[ClassMaster[c]].Scalar(b); if (cval < 0) return null; }
                    for (int j = 0; j < cdim; j++)
                    {
                        int book = SubBooks[c][cval & csub];
                        cval >>= cbits;
                        if (book >= 0) { int v = books[book].Scalar(b); if (v < 0) return null; y[off + j] = v; }
                        else y[off + j] = 0;
                    }
                    off += cdim;
                }
                return b.Eop ? null : y;
            }

            // Dựng đường cong floor (n/2 điểm, đã đổi ra biên độ)
            public void Curve(int[] y, float[] outv, int half)
            {
                int range = Ranges[Mult - 1];
                var fy = new int[Values]; var step = new bool[Values];
                fy[0] = y[0]; fy[1] = y[1]; step[0] = step[1] = true;
                for (int i = 2; i < Values; i++)
                {
                    int lo = Low[i], hi = High[i];
                    int pred = RenderPoint(X[lo], fy[lo], X[hi], fy[hi], X[i]);
                    int val = y[i], highroom = range - pred, lowroom = pred;
                    int room = highroom < lowroom ? highroom * 2 : lowroom * 2;
                    if (val != 0)
                    {
                        step[lo] = step[hi] = step[i] = true;
                        if (val >= room) fy[i] = highroom > lowroom ? val - lowroom + pred : pred - val + highroom - 1;
                        else fy[i] = (val & 1) != 0 ? pred - (val + 1) / 2 : pred + val / 2;
                    }
                    else { step[i] = false; fy[i] = pred; }
                }
                int lx = 0, ly = fy[Order[0]] * Mult, hx = 0, hy = ly;
                for (int k = 1; k < Values; k++)
                {
                    int i = Order[k];
                    if (!step[i]) continue;
                    hy = fy[i] * Mult; hx = X[i];
                    Line(lx, ly, hx, hy, outv, half);
                    lx = hx; ly = hy;
                }
                if (hx < half) Line(hx, hy, half, hy, outv, half);
            }

            static int RenderPoint(int x0, int y0, int x1, int y1, int x)
            {
                int dy = y1 - y0, adx = x1 - x0, ady = Math.Abs(dy);
                int off = adx == 0 ? 0 : ady * (x - x0) / adx;
                return dy < 0 ? y0 - off : y0 + off;
            }

            static void Line(int x0, int y0, int x1, int y1, float[] v, int n)
            {
                int dy = y1 - y0, adx = x1 - x0;
                if (adx <= 0) return;
                int ady = Math.Abs(dy), bas = dy / adx, sy = dy < 0 ? bas - 1 : bas + 1, err = 0, y = y0;
                ady -= Math.Abs(bas) * adx;
                if (x0 < n) v[x0] = DB(y);
                for (int x = x0 + 1; x < x1 && x < n; x++)
                {
                    err += ady;
                    if (err >= adx) { err -= adx; y += sy; } else y += bas;
                    v[x] = DB(y);
                }
            }

            static float[] dbTable;
            static float DB(int y)
            {
                if (dbTable == null)
                {
                    var t = new float[256];
                    for (int i = 0; i < 256; i++) t[i] = (float)(1e-7 * Math.Pow(1.0649863, i + 1));
                    dbTable = t;
                }
                return dbTable[Math.Max(0, Math.Min(255, y))];
            }
        }

        // ---------- Residue: chi tiết phổ, mã hoá theo từng đoạn ----------
        class Residue
        {
            public int Type, Begin, End, PartSize, Classes, ClassBook;
            public int[,] Books;

            public void Read(Bits b, int type)
            {
                Type = type;
                Begin = b.Read(24); End = b.Read(24); PartSize = b.Read(24) + 1; Classes = b.Read(6) + 1; ClassBook = b.Read(8);
                var cascade = new int[Classes];
                for (int i = 0; i < Classes; i++)
                {
                    int lowb = b.Read(3), high = b.Flag() ? b.Read(5) : 0;
                    cascade[i] = high * 8 + lowb;
                }
                Books = new int[Classes, 8];
                for (int i = 0; i < Classes; i++)
                    for (int j = 0; j < 8; j++) Books[i, j] = (cascade[i] & (1 << j)) != 0 ? b.Read(8) : -1;
            }

            // vecs: mỗi kênh một mảng n/2; skip[j] = kênh không cần giải mã
            public void Decode(Bits b, Codebook[] books, float[][] vecs, bool[] skip, int half)
            {
                int ch = vecs.Length;
                if (Type == 2)
                {
                    bool any = false;
                    for (int j = 0; j < ch; j++) if (!skip[j]) any = true;
                    if (!any) return;
                    var big = new float[half * ch];
                    DecodeVectors(b, books, new[] { big }, new[] { false }, half * ch);
                    for (int i = 0; i < half; i++)
                        for (int j = 0; j < ch; j++) vecs[j][i] = big[i * ch + j];
                    return;
                }
                DecodeVectors(b, books, vecs, skip, half);
            }

            void DecodeVectors(Bits b, Codebook[] books, float[][] vecs, bool[] skip, int size)
            {
                int ch = vecs.Length;
                int lb = Math.Min(Begin, size), le = Math.Min(End, size);
                int toRead = le - lb;
                if (toRead <= 0) return;
                int parts = toRead / PartSize;
                var cb = books[ClassBook];
                int cpw = cb.Dims;
                var cls = new int[ch, parts + cpw];
                for (int pass = 0; pass < 8; pass++)
                {
                    int pc = 0;
                    while (pc < parts)
                    {
                        if (pass == 0)
                            for (int j = 0; j < ch; j++)
                            {
                                if (skip[j]) continue;
                                int temp = cb.Scalar(b);
                                if (temp < 0) return;
                                for (int i = cpw - 1; i >= 0; i--) { cls[j, i + pc] = temp % Classes; temp /= Classes; }
                            }
                        for (int i = 0; i < cpw && pc < parts; i++, pc++)
                            for (int j = 0; j < ch; j++)
                            {
                                if (skip[j]) continue;
                                int book = Books[cls[j, pc], pass];
                                if (book < 0) continue;
                                if (!Partition(b, books[book], vecs[j], lb + pc * PartSize)) return;
                            }
                    }
                }
            }

            bool Partition(Bits b, Codebook book, float[] v, int off)
            {
                if (book.Vq == null) return false;
                int d = book.Dims;
                if (Type == 0)
                {
                    int step = PartSize / d;
                    for (int i = 0; i < step; i++)
                    {
                        int e = book.Scalar(b); if (e < 0) return false;
                        for (int k = 0; k < d; k++) { int idx = off + i + k * step; if (idx < v.Length) v[idx] += book.Vq[e * d + k]; }
                    }
                }
                else
                {
                    int i = 0;
                    while (i < PartSize)
                    {
                        int e = book.Scalar(b); if (e < 0) return false;
                        for (int k = 0; k < d && i < PartSize; k++, i++) { int idx = off + i; if (idx < v.Length) v[idx] += book.Vq[e * d + k]; }
                    }
                }
                return true;
            }
        }

        class Mapping
        {
            public int[] Mag, Ang, Mux, SubFloor, SubResidue;
        }

        // ---------- Bộ giải mã ----------
        class Decoder
        {
            public int Channels, Rate;
            int bs0, bs1;
            Codebook[] books;
            Floor1[] floors;
            Residue[] residues;
            Mapping[] maps;
            bool[] modeBlock; int[] modeMap;
            float[][] prev; int prevN;   // nửa sau (đã nhân cửa sổ) của gói trước, để chồng mép

            public bool ReadIdent(byte[] p)
            {
                if (p.Length < 30 || p[0] != 1 || p[1] != 'v' || p[2] != 'o' || p[3] != 'r') return false;
                Channels = p[11];
                Rate = BitConverter.ToInt32(p, 12);
                bs0 = 1 << (p[28] & 15); bs1 = 1 << (p[28] >> 4);
                return Channels > 0 && Rate > 0 && bs0 >= 64 && bs1 >= bs0;
            }

            public bool ReadSetup(byte[] p)
            {
                if (p.Length < 7 || p[0] != 5) return false;
                var tail = new byte[p.Length - 7];
                Array.Copy(p, 7, tail, 0, tail.Length);
                var b = new Bits(tail);

                books = new Codebook[b.Read(8) + 1];
                for (int i = 0; i < books.Length; i++) { books[i] = new Codebook(); books[i].Read(b); }

                int tdt = b.Read(6) + 1;
                for (int i = 0; i < tdt; i++) if (b.Read(16) != 0) return false;

                floors = new Floor1[b.Read(6) + 1];
                for (int i = 0; i < floors.Length; i++)
                {
                    if (b.Read(16) != 1) return false; // floor kiểu 0 đã lỗi thời, không hỗ trợ
                    floors[i] = new Floor1(); floors[i].Read(b);
                }

                residues = new Residue[b.Read(6) + 1];
                for (int i = 0; i < residues.Length; i++)
                {
                    int t = b.Read(16); if (t > 2) return false;
                    residues[i] = new Residue(); residues[i].Read(b, t);
                }

                maps = new Mapping[b.Read(6) + 1];
                for (int i = 0; i < maps.Length; i++)
                {
                    if (b.Read(16) != 0) return false;
                    var m = new Mapping();
                    int subs = b.Flag() ? b.Read(4) + 1 : 1;
                    int steps = b.Flag() ? b.Read(8) + 1 : 0;
                    m.Mag = new int[steps]; m.Ang = new int[steps];
                    int cb = ILog(Channels - 1);
                    for (int s = 0; s < steps; s++) { m.Mag[s] = b.Read(cb); m.Ang[s] = b.Read(cb); }
                    if (b.Read(2) != 0) return false;
                    m.Mux = new int[Channels];
                    if (subs > 1) for (int c = 0; c < Channels; c++) m.Mux[c] = b.Read(4);
                    m.SubFloor = new int[subs]; m.SubResidue = new int[subs];
                    for (int s = 0; s < subs; s++) { b.Read(8); m.SubFloor[s] = b.Read(8); m.SubResidue[s] = b.Read(8); }
                    maps[i] = m;
                }

                int modes = b.Read(6) + 1;
                modeBlock = new bool[modes]; modeMap = new int[modes];
                for (int i = 0; i < modes; i++)
                {
                    modeBlock[i] = b.Flag(); b.Read(16); b.Read(16); modeMap[i] = b.Read(8);
                }
                return !b.Eop;
            }

            public void DecodePacket(byte[] p, List<float> outp)
            {
                var b = new Bits(p);
                if (b.Read(1) != 0) return;   // không phải gói audio
                int mode = b.Read(ILog(modeBlock.Length - 1));
                if (mode >= modeBlock.Length) return;
                bool blk = modeBlock[mode];
                int n = blk ? bs1 : bs0, half = n / 2;
                bool prevLong = false, nextLong = false;
                if (blk) { prevLong = b.Flag(); nextLong = b.Flag(); }
                if (b.Eop) return;
                var map = maps[modeMap[mode]];

                // 1) floor từng kênh
                var floorY = new int[Channels][];
                for (int c = 0; c < Channels; c++)
                    floorY[c] = floors[map.SubFloor[map.Mux[c]]].DecodeY(b, books);
                // kênh ghép đôi: một bên có tiếng thì cả hai đều phải giải residue
                var noRes = new bool[Channels];
                for (int c = 0; c < Channels; c++) noRes[c] = floorY[c] == null;
                for (int s = 0; s < map.Mag.Length; s++)
                    if (!noRes[map.Mag[s]] || !noRes[map.Ang[s]]) noRes[map.Mag[s]] = noRes[map.Ang[s]] = false;

                // 2) residue theo từng submap
                var res = new float[Channels][];
                for (int c = 0; c < Channels; c++) res[c] = new float[half];
                for (int s = 0; s < map.SubFloor.Length; s++)
                {
                    var idx = new List<int>();
                    for (int c = 0; c < Channels; c++) if (map.Mux[c] == s) idx.Add(c);
                    var vecs = new float[idx.Count][]; var skip = new bool[idx.Count];
                    for (int k = 0; k < idx.Count; k++) { vecs[k] = res[idx[k]]; skip[k] = noRes[idx[k]]; }
                    residues[map.SubResidue[s]].Decode(b, books, vecs, skip, half);
                }

                // 3) bỏ ghép kênh (magnitude / angle)
                for (int s = map.Mag.Length - 1; s >= 0; s--)
                {
                    float[] mg = res[map.Mag[s]], an = res[map.Ang[s]];
                    for (int i = 0; i < half; i++)
                    {
                        float m = mg[i], a = an[i], nm, na;
                        if (m > 0) { if (a > 0) { nm = m; na = m - a; } else { na = m; nm = m + a; } }
                        else { if (a > 0) { nm = m; na = m + a; } else { na = m; nm = m - a; } }
                        mg[i] = nm; an[i] = na;
                    }
                }

                // 4) floor × residue → IMDCT → cửa sổ
                var cur = new float[Channels][];
                var fl = new float[half];
                for (int c = 0; c < Channels; c++)
                {
                    var y = new float[n];
                    if (floorY[c] != null)
                    {
                        Array.Clear(fl, 0, half);
                        floors[map.SubFloor[map.Mux[c]]].Curve(floorY[c], fl, half);
                        var spec = res[c];
                        for (int i = 0; i < half; i++) spec[i] *= fl[i];
                        Imdct(spec, y, n);
                    }
                    Window(y, n, blk, prevLong, nextLong);
                    cur[c] = y;
                }

                // 5) chồng mép với gói trước: ra mẫu từ tâm gói trước tới tâm gói này
                if (prev != null)
                {
                    int center = prevN / 4 + n / 4, curStart = center - n / 2;
                    for (int t = 0; t < center; t++)
                    {
                        float sum = 0;
                        for (int c = 0; c < Channels; c++)
                        {
                            float v = 0;
                            int pi = t + prevN / 2;
                            if (pi < prevN) v += prev[c][pi];
                            int ci = t - curStart;
                            if (ci >= 0 && ci < n) v += cur[c][ci];
                            sum += v;
                        }
                        outp.Add(sum / Channels);
                    }
                }
                prev = cur; prevN = n;
            }

            void Window(float[] y, int n, bool blk, bool prevLong, bool nextLong)
            {
                int ls, le, ln, rs, re, rn;
                if (blk && !prevLong) { ls = n / 4 - bs0 / 4; le = n / 4 + bs0 / 4; ln = bs0 / 2; }
                else { ls = 0; le = n / 2; ln = n / 2; }
                if (blk && !nextLong) { rs = n * 3 / 4 - bs0 / 4; re = n * 3 / 4 + bs0 / 4; rn = bs0 / 2; }
                else { rs = n / 2; re = n; rn = n / 2; }
                for (int i = 0; i < n; i++)
                {
                    double w;
                    if (i < ls) w = 0;
                    else if (i < le) w = Slope((i - ls + 0.5) / ln);
                    else if (i < rs) w = 1;
                    else if (i < re) w = Slope((i - rs + 0.5) / rn + 1);
                    else w = 0;
                    y[i] = (float)(y[i] * w);
                }
            }

            static double Slope(double x)
            {
                double s = Math.Sin(x * Math.PI / 2);
                return Math.Sin(Math.PI / 2 * s * s);
            }
        }

        // ---------- IMDCT qua FFT phức cỡ N ----------
        // y[n] = Σ_k X[k]·cos(2π/N·(n + 1/2 + N/4)·(k + 1/2)),  k < N/2
        //      = Re( e^{iπ(n+n0)/N} · Σ_k (X[k]·e^{i2π·n0·k/N}) · e^{i2π·n·k/N} ),  n0 = 1/2 + N/4
        static readonly Dictionary<int, double[][]> tw = new Dictionary<int, double[][]>();

        internal static void Imdct(float[] X, float[] y, int N)
        {
            double[][] t;
            if (!tw.TryGetValue(N, out t))
            {
                double n0 = 0.5 + N / 4.0;
                var pre = new double[N]; var post = new double[2 * N]; var fft = new double[N];
                for (int k = 0; k < N / 2; k++) { double a = 2 * Math.PI * n0 * k / N; pre[2 * k] = Math.Cos(a); pre[2 * k + 1] = Math.Sin(a); }
                for (int n = 0; n < N; n++) { double a = Math.PI * (n + n0) / N; post[2 * n] = Math.Cos(a); post[2 * n + 1] = Math.Sin(a); }
                for (int k = 0; k < N / 2; k++) { double a = 2 * Math.PI * k / N; fft[2 * k] = Math.Cos(a); fft[2 * k + 1] = Math.Sin(a); }
                t = new[] { pre, post, fft };
                tw[N] = t;
            }
            var re = new double[N]; var im = new double[N];
            for (int k = 0; k < N / 2; k++) { re[k] = X[k] * t[0][2 * k]; im[k] = X[k] * t[0][2 * k + 1]; }
            Fft(re, im, N, t[2]);
            for (int n = 0; n < N; n++) y[n] = (float)(re[n] * t[1][2 * n] - im[n] * t[1][2 * n + 1]);
        }

        // FFT cơ số 2 tại chỗ, chiều dương (e^{+i}), không chia N
        static void Fft(double[] re, double[] im, int N, double[] w)
        {
            for (int i = 1, j = 0; i < N; i++)
            {
                int bit = N >> 1;
                for (; (j & bit) != 0; bit >>= 1) j ^= bit;
                j ^= bit;
                if (i < j) { double a = re[i]; re[i] = re[j]; re[j] = a; a = im[i]; im[i] = im[j]; im[j] = a; }
            }
            for (int len = 2; len <= N; len <<= 1)
            {
                int hl = len / 2, stride = N / len;
                for (int i = 0; i < N; i += len)
                    for (int k = 0; k < hl; k++)
                    {
                        double wr = w[2 * k * stride], wi = w[2 * k * stride + 1];
                        int a = i + k, c = a + hl;
                        double xr = re[c] * wr - im[c] * wi, xi = re[c] * wi + im[c] * wr;
                        re[c] = re[a] - xr; im[c] = im[a] - xi;
                        re[a] += xr; im[a] += xi;
                    }
            }
        }
    }
}
