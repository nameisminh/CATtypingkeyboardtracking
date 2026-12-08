// Cửa sổ Cài đặt: trang Mèo, Bàn phím & chuột, Tổng quan, Âm thanh.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace MeoGoPhim
{
    partial class SettingsForm
    {
        // ---------- Trang: Nhân vật ----------
        Panel BuildCharacter()
        {
            int y;
            var p = NewPage(L.T("Mèo", "Cat"),
                L.T("Chọn loại mèo, màu lông, phụ kiện và tên. Hoặc dùng ảnh nhân vật của riêng bạn (PNG nền trong suốt).",
                    "Pick a breed, fur colors, accessories and a name. Or use your own character image (a PNG with a transparent background)."), out y);

            // ----- Random phối đồ -----
            Section(p, ref y, L.T("Random phối đồ", "Random outfit"),
                L.T("Bấm để bốc thăm một bộ mới. Không ưng thì bấm tiếp, mọi thứ vẫn chỉnh tay được ở dưới.",
                    "Roll a new look. Don't like it? Roll again; everything can still be tweaked by hand below."));
            FieldCard(p, ref y, new string[0], new Control[0],
                new[] { L.T("Bốc thăm", "Roll") },
                new Control[] {
                    ChipHolder(UI.Card, new[] { L.T("🎲 Tất cả", "🎲 Everything"), L.T("Loại mèo", "Cat"), L.T("Phụ kiện", "Accessories"),
                        L.T("Bàn phím & chuột", "Keyboard & mouse"), L.T("Hiệu ứng", "Effects") },
                        delegate(int i) { cat.Randomize(i == 0 ? 15 : 1 << (i - 1)); }, delegate { return -1; }, LineW) });

            Section(p, ref y, L.T("Loại mèo", "Cat breed"),
                L.T("Dùng khi chưa chọn ảnh nhân vật. Mỗi loại có màu lông, hoạ tiết, dáng tai, màu mắt riêng. Đổi màu lông hoặc sọc bên dưới sẽ tự chuyển sang Tùy chỉnh.",
                    "Used when no character image is chosen. Each breed has its own fur, pattern, ears and eye color. Changing the fur or stripe color below switches to Custom."));
            var colIds = new List<string>();
            foreach (var c in CatColors.All) colIds.Add(c.Id);
            colIds.Add("custom");
            TileGrid(p, ref y, colIds.ToArray(),
                delegate(string k) { return k == "custom" ? new[] { L.T("Tùy chỉnh", "Custom"), L.T("Màu của bạn", "Your colors") } : new[] { CatColors.Find(k).DisplayName, "" }; },
                delegate(string k) { return MiniCat.Icon(k == "custom" ? CatColors.Custom(cat.Cfg.CFur, cat.Cfg.CStripe) : CatColors.Find(k), UI.D(54)); },
                UI.D(56), delegate { return cat.Cfg.CatCol; }, delegate(string k) { cat.SetCatColor(k); }, null, "cat");
            var fCol = FoldBegin(p, ref y, "cat.colors");
            FieldCard(p, ref y,
                new[] { L.T("Lông", "Fur"), L.T("Sọc & chóp đuôi", "Stripes & tail tip") },
                new Control[] {
                    MakeColor(UI.Card, delegate { return Hex(cat.CurrentCat.Fur); }, delegate(Color c) { cat.SetCatCustom(false, c); }),
                    MakeColor(UI.Card, delegate { return Hex(cat.CurrentCat.Stripe); }, delegate(Color c) { cat.SetCatCustom(true, c); }) },
                new string[0], new Control[0]);
            FoldEnd(p, ref y, fCol);

            // ----- Chi tiết mèo: tai, mắt, dáng; tô màu từng chỗ -----
            Section(p, ref y, L.T("Chi tiết mèo", "Cat details"),
                L.T("Chỉnh riêng tai, mắt và dáng, phủ lên giống mèo đang chọn. Đổi sang giống khác vẫn giữ các chi tiết này.",
                    "Fine-tune the ears, eyes and body shape on top of the chosen breed. They stay when you switch breeds."));
            Func<string, Func<string>> partHex = delegate(string part) { return delegate { return Hex(cat.PartColor(part)); }; };
            FieldCard(p, ref y,
                new[] { L.T("Lòng tai", "Inner ears"), L.T("Màu mắt", "Eye color"), L.T("Mắt bên kia", "Other eye") },
                new Control[] {
                    MakeColor(UI.Card, partHex("cat.ear"), delegate(Color c) { cat.SetPaint("cat.ear", c); }),
                    MakeColor(UI.Card, partHex("cat.eye"), delegate(Color c) { cat.SetPaint("cat.eye", c); }),
                    MakeColor(UI.Card, partHex("cat.eye2"), delegate(Color c) { cat.SetPaint("cat.eye2", c); }) },
                new[] { L.T("Kiểu mắt", "Eye type"), L.T("Dáng mèo", "Body shape"), L.T("Kiểu tai", "Ears"), L.T("Về như giống mèo", "Back to the breed") },
                new Control[] {
                    ChipHolder(UI.Card, CatColors.EyeStyleNames(), delegate(int i) { cat.SetCatDetail("eyestyle", i); }, delegate { return cat.CatDetail("eyestyle"); }, LineW, favKey: "eyestyle"),
                    ChipHolder(UI.Card, CatColors.ShapeNames(), delegate(int i) { cat.SetCatDetail("shape", i); }, delegate { return cat.CatDetail("shape"); }, LineW, favKey: "shape"),
                    ChipHolder(UI.Card, CatColors.EarNames(), delegate(int i) { cat.SetCatDetail("ears", i); }, delegate { return cat.CatDetail("ears"); }, LineW, favKey: "ears"),
                    ChipHolder(UI.Card, new[] { L.T("Màu tai & mắt", "Ear & eye colors"), L.T("Kiểu mắt, dáng, tai", "Eyes, shape, ears") },
                        delegate(int i)
                        {
                            if (i == 0) { foreach (var pp in new[] { "cat.ear", "cat.eye", "cat.eye2" }) cat.SetPaint(pp, Color.Empty); }
                            else { cat.SetCatDetail("eyestyle", 0); cat.SetCatDetail("shape", 0); cat.SetCatDetail("ears", 0); }
                        }, delegate { return -1; }, LineW) });
            var paintBtn = new Chip(L.T("Mở bảng tô màu…", "Open the paint tool…"), fBodyBold);
            paintBtn.Click += delegate { PaintForm.Open(cat, this); };
            Row(p, ref y, L.T("Tô màu từng chỗ", "Paint each part"),
                L.T("Bấm thẳng vào tai, mắt, lông, bàn phím, chuột, mũ… trên hình lớn để tô. Có hoàn tác, xem trước, lưu và mở file skin (.meoskin).",
                    "Click the ears, eyes, fur, keyboard, mouse, hat… on a big picture to paint them. With undo, live preview, and saving/opening skin files (.meoskin)."), paintBtn);

            Section(p, ref y, L.T("Phụ kiện", "Accessories"),
                L.T("Đeo thêm đồ cho mèo. Mỗi nhóm chọn một món, phối thoải mái. Vài món có ổ khoá là quà của thành tựu: chơi với mèo và dùng app thêm ngày là tự mở.",
                    "Dress up the cat. Pick one item per group and mix freely. Items with a lock are achievement rewards; they unlock as you play and use the app on more days."));
            string[][] accIds = { CatAcc.HeadIds, CatAcc.NeckIds, CatAcc.FaceIds, CatAcc.BodyIds };
            string[] accGroups = { L.T("Trên đầu", "Head"), L.T("Ở cổ", "Neck"), L.T("Kính", "Glasses"), L.T("Trang phục", "Outfit") };
            string[] accPeek = { "head", "neck", "face", "body" };
            for (int slot = 0; slot < 4; slot++)
            {
                int sl = slot;
                SubLabel(p, ref y, accGroups[sl]);
                TileGrid(p, ref y, accIds[sl],
                    delegate(string k) { return new[] { CatAcc.Name(k), "" }; },
                    delegate(string k)
                    {
                        var a = new CatAcc();
                        if (sl == 0) a.Head = k; else if (sl == 1) a.Neck = k; else if (sl == 2) a.Face = k; else a.Body = k;
                        var cur = cat.CurrentAcc;
                        a.HeadCol = cur.HeadCol; a.NeckCol = cur.NeckCol; a.FaceCol = cur.FaceCol; a.BodyCol = cur.BodyCol; a.Fx = cur.Fx;
                        return sl == 3 ? MiniCat.Outfit(cat.CurrentCat, UI.D(54), a) : MiniCat.Icon(cat.CurrentCat, UI.D(54), a, sl == 0);
                    },
                    UI.D(56),
                    delegate { return sl == 0 ? cat.Cfg.AccHead : sl == 1 ? cat.Cfg.AccNeck : sl == 2 ? cat.Cfg.AccFace : cat.Cfg.AccBody; },
                    delegate(string k) { cat.SetAccessory(sl, k); },
                    delegate(string k)
                    {
                        if (!CatAcc.IsLocked(k)) return null;
                        var a = CatForm.AchForReward(k);
                        return a != null ? a.How : L.T("Chưa mở khoá", "Locked");
                    }, accPeek[sl]);
            }

            // Màu riêng cho từng nhóm + hiệu ứng phụ kiện: gập lại
            var fAcc = FoldBegin(p, ref y, "cat.acc");
            Func<int, Func<string>> accHex = delegate(int sl)
            {
                return delegate
                {
                    var a = cat.CurrentAcc; var c = a.Col(sl);
                    return Hex(c.IsEmpty ? CatAcc.DefaultColor(a.Id(sl)) : c);
                };
            };
            FieldCard(p, ref y,
                new[] { L.T("Màu đồ trên đầu", "Head item color"), L.T("Màu đồ ở cổ", "Neck item color"), L.T("Màu kính", "Glasses color"), L.T("Màu trang phục", "Outfit color") },
                new Control[] {
                    MakeColor(UI.Card, accHex(0), delegate(Color c) { cat.SetAccessoryColor(0, c); }),
                    MakeColor(UI.Card, accHex(1), delegate(Color c) { cat.SetAccessoryColor(1, c); }),
                    MakeColor(UI.Card, accHex(2), delegate(Color c) { cat.SetAccessoryColor(2, c); }),
                    MakeColor(UI.Card, accHex(3), delegate(Color c) { cat.SetAccessoryColor(3, c); }) },
                new[] { L.T("Về màu gốc", "Reset color"), L.T("Hiệu ứng đồ", "Item effect") },
                new Control[] {
                    ChipHolder(UI.Card, new[] { L.T("Đồ trên đầu", "Head"), L.T("Đồ ở cổ", "Neck"), L.T("Kính", "Glasses"), L.T("Trang phục", "Outfit"), L.T("Tất cả", "All") },
                        delegate(int i) { if (i == 4) for (int s = 0; s < 4; s++) cat.SetAccessoryColor(s, Color.Empty); else cat.SetAccessoryColor(i, Color.Empty); },
                        delegate { return -1; }, LineW),
                    ChipHolder(UI.Card, AccFxNames(), delegate(int i) { cat.SetAccessoryFx(CatAcc.FxIds[i]); },
                        delegate { return Array.IndexOf(CatAcc.FxIds, cat.Cfg.AccFx); }, LineW, favKey: "accfx", ids: CatAcc.FxIds) });
            FoldEnd(p, ref y, fAcc);
            var num = MakeText(UI.D(70), delegate { return cat.Cfg.AccBodyNum; }, delegate(string s) { cat.SetShirtNumber(s); }, "10");
            num.MaxLength = 2;
            Row(p, ref y, L.T("Số áo bóng đá", "Football shirt number"),
                L.T("Số in trên áo bóng đá, áo Juventus, áo MU (0–99). Để trống thì dùng số mặc định của áo.",
                    "The number printed on the football, Juventus and Man United shirts (0–99). Leave empty for the shirt's own number."), num);
            var logoBtns = new Panel { BackColor = UI.Card };
            var lb = ChipRow(logoBtns, 0, 0, new[] { L.T("Chọn ảnh logo…", "Choose logo image…"), L.T("Bỏ ảnh", "Remove") },
                delegate(int i)
                {
                    string id = cat.Cfg.AccBody;
                    if (Array.IndexOf(MiniCat.LogoShirts, id) < 0)
                    {
                        MessageBox.Show(this, L.T("Hãy cho mèo mặc áo bóng đá, áo Juventus hoặc áo MU trước, rồi chọn logo cho áo đó.",
                            "Dress the cat in the football, Juventus or Man United shirt first, then pick a logo for it."), Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }
                    if (i == 1) { cat.SetShirtLogo(id, null); return; }
                    using (var d = new OpenFileDialog
                    {
                        Title = L.T("Chọn ảnh logo cho áo", "Choose a logo for the shirt"),
                        Filter = L.T("Ảnh", "Images") + " (*.png;*.jpg;*.gif;*.bmp)|*.png;*.jpg;*.jpeg;*.gif;*.bmp",
                        CheckFileExists = true
                    })
                    {
                        if (d.ShowDialog(this) != DialogResult.OK) return;
                        if (!cat.SetShirtLogo(id, d.FileName))
                            MessageBox.Show(this, L.T("Không mở được ảnh này. Hãy thử một file PNG khác.", "Couldn't open this image. Try another PNG file."),
                                Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }, null);
            logoBtns.Size = new Size(lb[1].Right + 1, lb[1].Height + 1);
            Row(p, ref y, L.T("Logo trên áo", "Logo on the shirt"),
                L.T("Chọn ảnh logo (nên là PNG nền trong suốt) cho áo bóng đá đang mặc; mỗi áo nhớ logo riêng. Ảnh chỉ nằm trên máy bạn. Bạn tự chịu trách nhiệm về bản quyền của ảnh.",
                    "Pick a logo image (a transparent PNG works best) for the football shirt being worn; each shirt keeps its own logo. The image stays on your PC. You are responsible for the image's copyright."), logoBtns);

            Section(p, ref y, L.T("Tên", "Name"));
            var name = new TextBox { Font = fBody, BackColor = UI.Field, ForeColor = UI.Text, BorderStyle = BorderStyle.FixedSingle, Width = UI.D(220), MaxLength = 24 };
            name.TextChanged += delegate { cat.SetPetName(name.Text); };
            syncers.Add(delegate { if (!name.Focused && name.Text != cat.Cfg.PetName) name.Text = cat.Cfg.PetName; });
            Row(p, ref y, L.T("Tên nhân vật", "Character name"),
                L.T("Hiện trên đầu khi bạn bấm vào nhân vật, và ở biểu tượng dưới khay.", "Shown above its head when you click it, and on the tray icon."), name);

            Section(p, ref y, L.T("Ảnh nhân vật riêng", "Own character image"),
                L.T("Nên dùng ảnh PNG nền trong suốt; phần dưới ảnh sẽ nằm sau bàn phím. Bạn tự chịu trách nhiệm về bản quyền của ảnh.",
                    "A PNG with a transparent background works best; the bottom of the image sits behind the keyboard. You are responsible for the image's copyright."));

            var mainBtns = new Panel { BackColor = UI.Card };
            var mb = ChipRow(mainBtns, 0, 0, new[] { L.T("Chọn ảnh…", "Choose image…"), L.T("Bỏ ảnh", "Remove") },
                delegate(int i) { if (i == 0) PickPng(0); else cat.SetPng(0, null); }, null);
            mainBtns.Size = new Size(mb[1].Right + 1, mb[1].Height + 1);
            Row(p, ref y, L.T("Ảnh nhân vật", "Character image"),
                L.T("Có ảnh thì dùng ảnh thay cho mèo trắng. Bỏ ảnh để quay lại mèo.", "When set, the image replaces the white cat. Remove it to bring the cat back."), mainBtns);

            var fPng = FoldBegin(p, ref y, "cat.png");
            var typingBtns = new Panel { BackColor = UI.Card };
            var tb = ChipRow(typingBtns, 0, 0, new[] { L.T("Chọn ảnh…", "Choose image…"), L.T("Bỏ ảnh", "Remove") },
                delegate(int i) { if (i == 0) PickPng(1); else cat.SetPng(1, null); }, null);
            typingBtns.Size = new Size(tb[1].Right + 1, tb[1].Height + 1);
            Row(p, ref y, L.T("Ảnh khi đang gõ (tuỳ chọn)", "Image while typing (optional)"),
                L.T("Đổi sang ảnh này khi bạn gõ phím, ví dụ tư thế đang gõ.", "Switches to this image while you type, e.g. a typing pose."), typingBtns);

            float[] scales = { 0.8f, 1f, 1.2f };
            Row(p, ref y, L.T("Cỡ ảnh", "Image size"), L.T("Phóng to hoặc thu nhỏ ảnh nhân vật.", "Make the character image bigger or smaller."),
                ChipHolder(UI.Card, new[] { L.T("Nhỏ", "Small"), L.T("Vừa", "Medium"), L.T("Lớn", "Large") },
                    delegate(int i) { cat.SetPngScale(scales[i]); },
                    delegate { for (int k = 0; k < scales.Length; k++) if (Math.Abs(cat.Cfg.PngScale - scales[k]) < 0.01f) return k; return -1; }));
            Row(p, ref y, L.T("Hiện tay gõ phím", "Show typing hands"),
                L.T("Hai bàn tay nhỏ gõ theo phím bạn bấm.", "Two little hands tap the keys you press."),
                MakeToggle(delegate { return cat.Cfg.PngHands; }, delegate(bool on) { cat.SetPngHands(on); }));
            Row(p, ref y, L.T("Màu tay", "Hand color"),
                L.T("Nhập mã màu (ví dụ #FFE2D0) hoặc bấm ô màu để chọn.", "Type a color code (e.g. #FFE2D0) or click the swatch to pick."),
                MakeColor(UI.Card, delegate { return cat.Cfg.HandCol; }, delegate(Color c) { cat.SetHandColor(c); }));
            FoldEnd(p, ref y, fPng);

            AddSpacer(p, y);
            return p;
        }

        // Kích thước cửa sổ nhân vật: ô nhập % (30 – 300) + các mức có sẵn
        void SizeRow(Panel p, ref int y)
        {
            var holder = new Panel { BackColor = UI.Card };
            var num = new NumericUpDown
            {
                Minimum = (decimal)(Settings.MinScale * 100), Maximum = (decimal)(Settings.MaxScale * 100), Increment = 5, Width = UI.D(72), Font = fBody,
                BackColor = UI.Field, ForeColor = UI.Text, BorderStyle = BorderStyle.FixedSingle, TextAlign = HorizontalAlignment.Center
            };
            holder.Controls.Add(num);
            var unit = AddLabel(holder, "%", fBody, UI.Sub, num.Width + UI.D(8), 0);
            unit.Top = (num.Height - unit.Height) / 2;
            holder.Size = new Size(unit.Right + UI.D(2), num.Height);
            bool syncing = false;
            num.ValueChanged += delegate { if (!syncing) cat.SetScale((float)num.Value / 100f); };
            syncers.Add(delegate
            {
                decimal v = Math.Max(num.Minimum, Math.Min(num.Maximum, (decimal)Math.Round(cat.Cfg.Scale * 100)));
                if (num.Value != v) { syncing = true; num.Value = v; syncing = false; }
            });
            float[] winScales = { 0.5f, 0.75f, 1f, 1.25f, 1.5f, 2f, 3f };
            var chips = ChipHolder(UI.Card, new[] { "50%", "75%", "100%", "125%", "150%", "200%", "300%" },
                delegate(int i) { cat.SetScale(winScales[i]); },
                delegate
                {
                    for (int k = 0; k < winScales.Length; k++) if (Math.Abs(cat.Cfg.Scale - winScales[k]) < 0.01f) return k;
                    return -1;
                });
            Row(p, ref y, L.T("Kích thước nhân vật", "Character size"),
                L.T("Nhập số % (30 – 300) hoặc chọn mức có sẵn. Mẹo: giữ Ctrl và lăn chuột ngay trên nhân vật để phóng to / thu nhỏ.",
                    "Type a percentage (30 – 300) or pick a preset. Tip: hold Ctrl and scroll over the character to zoom."),
                holder, chips, chips.Height + UI.D(16));
        }

        // Nút chọn gói âm thanh + tên gói đang dùng
        Panel PackRow(Chip btn)
        {
            var holder = new Panel { BackColor = UI.Card };
            btn.Location = new Point(0, 0);
            btn.Click += delegate { PickPack(); };
            holder.Controls.Add(btn);
            var name = AddLabel(holder, "", fSmall, UI.Sub, btn.Right + UI.D(12), 0, LineW - btn.Width - UI.D(14));
            name.Top = (btn.Height - name.Height) / 2;
            syncers.Add(delegate { name.Text = KeySound.PackName != "" ? KeySound.PackName : L.T("(chưa có)", "(none)"); });
            holder.Size = new Size(LineW, btn.Height + 1);
            return holder;
        }

        void PickPack()
        {
            using (var d = new OpenFileDialog
            {
                Title = L.T("Chọn config.json của gói Mechvibes, hoặc một file âm thanh", "Pick a Mechvibes pack's config.json, or a sound file"),
                Filter = L.T("Gói âm thanh", "Sound pack") + " (config.json, wav, ogg, mp3…)|config.json;*.wav;*.ogg;*.mp3;*.m4a;*.flac",
                CheckFileExists = true
            })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                string path = d.FileName.EndsWith("config.json", StringComparison.OrdinalIgnoreCase) ? System.IO.Path.GetDirectoryName(d.FileName) : d.FileName;
                string err = cat.SetKeyPack(path);
                if (err != null) MessageBox.Show(this, err, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // Chọn một file âm thanh làm tiếng mèo (phát nguyên bản, không chỉnh gì)
        void PickMeow()
        {
            using (var d = new OpenFileDialog
            {
                Title = L.T("Chọn file tiếng mèo", "Choose a cat sound file"),
                Filter = L.T("Âm thanh", "Audio") + " (wav, mp3, ogg, m4a, flac)|*.wav;*.mp3;*.ogg;*.m4a;*.flac",
                CheckFileExists = true
            })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                string err = cat.SetMeowFile(d.FileName);
                if (err != null) MessageBox.Show(this, err, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        void PickPng(int slot)
        {
            using (var d = new OpenFileDialog
            {
                Title = slot == 0 ? L.T("Chọn ảnh nhân vật", "Choose a character image") : L.T("Chọn ảnh khi đang gõ", "Choose the typing image"),
                Filter = L.T("Ảnh", "Images") + " (*.png;*.jpg;*.gif;*.bmp)|*.png;*.jpg;*.jpeg;*.gif;*.bmp",
                CheckFileExists = true
            })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                if (!cat.SetPng(slot, d.FileName))
                    MessageBox.Show(this, L.T("Không mở được ảnh này. Hãy thử một file PNG khác.", "Couldn't open this image. Try another PNG file."),
                        Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // ---------- Trang: Bàn phím & chuột ----------
        Panel BuildKeyboard()
        {
            int y;
            var p = NewPage(L.T("Bàn phím & chuột", "Keyboard & mouse"),
                L.T(KbStyle.All.Length + " mẫu bàn phím, " + Desk.MouseShapeCount + " kiểu chuột, hoặc tự phối màu, chất liệu và phím chuyển màu.",
                    KbStyle.All.Length + " keyboard styles, " + Desk.MouseShapeCount + " mouse shapes, or mix your own colors, materials and gradient keycaps."), out y);

            var layoutNames = new string[KeyLayout.Ids.Length];
            for (int i = 0; i < layoutNames.Length; i++) layoutNames[i] = KeyLayout.Name(KeyLayout.Ids[i]);
            var layoutChips = ChipHolder(UI.Card, layoutNames, delegate(int i) { cat.SetLayout(KeyLayout.Ids[i]); },
                delegate { return Array.IndexOf(KeyLayout.Ids, cat.LayoutId); }, favKey: "layout", ids: KeyLayout.Ids);
            Row(p, ref y, L.T("Bố cục bàn phím", "Keyboard layout"),
                L.T("60% gọn · 65% thêm mũi tên · 98 và 108 phím có hàng F và bàn số · 108 + núm có màn hình nhỏ hiện giờ và núm xoay · Mac hàng F thấp.",
                    "60% compact · 65% adds arrows · 98 and 108 keys add F-row and numpad · 108 + knob adds a clock screen and a knob · Mac has a low F-row."),
                null, layoutChips, layoutChips.Height + UI.D(16));

            Section(p, ref y, L.T("Mẫu có sẵn", "Presets"));
            var ids = new List<string>();
            foreach (var k in KbStyle.All) ids.Add(k.Id);
            ids.Add("custom");
            TileGrid(p, ref y, ids.ToArray(),
                delegate(string k)
                {
                    if (k == "custom") return new[] { L.T("Tùy chỉnh", "Custom"), L.T("Màu của bạn", "Your colors") };
                    string a, b; Split(KbStyle.Find(k).DisplayName, out a, out b); return new[] { a, b };
                },
                delegate(string k)
                {
                    var s = k == "custom" ? KbStyle.Custom(cat.Cfg) : KbStyle.Find(k);
                    return Desk.Preview(s, UI.D(118), UI.D(40));
                },
                UI.D(40),
                delegate { string id = cat.Cfg.KbStyleId; return id == "custom" || KbStyle.Find(id) != null ? id : KbStyle.All[0].Id; },
                delegate(string k) { cat.SetKbStyle(k); }, null, "kb");

            Section(p, ref y, L.T("Tự phối bàn phím & chuột", "Mix your own"),
                L.T("Đổi bất kỳ mục nào ở đây sẽ tự chuyển sang mẫu Tùy chỉnh.", "Changing anything here switches to the Custom style."));
            var cfg = cat.Cfg;
            Func<bool> isCustom = delegate { return cfg.KbStyleId == "custom"; };
            var fMix = FoldBegin(p, ref y, "kb.mix");
            FieldCard(p, ref y,
                new[] { L.T("Thân bàn phím", "Keyboard body"), L.T("Phím", "Keycaps"), L.T("Phím điểm nhấn", "Accent keys"), L.T("Đèn khi bấm", "Press light") },
                new Control[] {
                    MakeColor(UI.Card, delegate { return cfg.KBody; }, delegate(Color c) { cat.SetCustomColor("k_body", c); }),
                    MakeColor(UI.Card, delegate { return cfg.KCap; }, delegate(Color c) { cat.SetCustomColor("k_cap", c); }),
                    MakeColor(UI.Card, delegate { return cfg.KAccent; }, delegate(Color c) { cat.SetCustomColor("k_accent", c); }),
                    MakeColor(UI.Card, delegate { return cfg.KPress; }, delegate(Color c) { cat.SetCustomColor("k_press", c); }) },
                new[] { L.T("Đèn nền", "Underglow"), L.T("Chất liệu", "Material"), L.T("Phím chuyển màu", "Gradient keys") },
                new Control[] {
                    ChipHolder(UI.Card, new[] { L.T("Không", "None"), L.T("RGB cầu vồng", "RGB rainbow"), L.T("Neon 2 màu", "Two-tone neon") },
                        delegate(int i) { cat.SetCustomInt("k_glow", i); }, delegate { return isCustom() ? cfg.KGlow : -1; }),
                    ChipHolder(UI.Card, new[] { L.T("Trơn", "Plain"), L.T("Gỗ", "Wood"), L.T("Trong suốt", "Clear"), L.T("Nhôm", "Aluminum"), L.T("Sợi carbon", "Carbon"), L.T("Cẩm thạch", "Marble") },
                        delegate(int i) { cat.SetCustomInt("k_texture", i); }, delegate { return isCustom() ? cfg.KTexture : -1; }, LineW),
                    ChipHolder(UI.Card, new[] { L.T("Không", "Off"), L.T("Phím → điểm nhấn", "Keys → accent") },
                        delegate(int i) { cat.SetCustomInt("k_fade", i); }, delegate { return isCustom() ? (cfg.KFade ? 1 : 0) : -1; }, LineW) });
            FoldEnd(p, ref y, fMix);

            // ----- Ảnh phủ lên mặt phím -----
            Section(p, ref y, L.T("Ảnh trên bàn phím", "Keyboard image"),
                L.T("Một ảnh phủ kín mọi mặt phím (ảnh của bạn, hình nền, ảnh tự vẽ). Dùng chung với mẫu bàn phím đang chọn.",
                    "One image spread across every keycap (your photo, a wallpaper, your own drawing). Works with any keyboard style."));
            var artBtns = new Panel { BackColor = UI.Card };
            var ab = ChipRow(artBtns, 0, 0, new[] { L.T("Mở công cụ ảnh…", "Open the image tool…"), L.T("Bỏ ảnh", "Remove") },
                delegate(int i) { if (i == 0) KbArtForm.Open(cat, this); else cat.SetKbArt("", cfg.KArtZoom, cfg.KArtX, cfg.KArtY, cfg.KArtAlpha, cfg.KArtBody); }, null);
            artBtns.Size = new Size(ab[1].Right + 1, ab[1].Height + 1);
            Row(p, ref y, L.T("Ảnh phủ phím", "Keycap image"),
                L.T("Chọn ảnh, kéo để dời, lăn chuột để phóng to, chỉnh độ đậm. Có khung mẫu PNG để tự vẽ ảnh khớp từng phím.",
                    "Choose an image, drag to move, scroll to zoom, set the opacity. A PNG template helps you draw an image that fits every key."), artBtns);

            // ----- Góc nghiêng -----
            Section(p, ref y, L.T("Góc đặt", "Angle"),
                L.T("Xoay nghiêng cả bàn phím sang trái hoặc phải (mèo nằm theo).", "Tilt the whole keyboard left or right (the cat tilts with it)."));
            int[] tilts = { -20, -10, -5, 0, 5, 10, 20 };
            FieldCard(p, ref y, new string[0], new Control[0],
                new[] { L.T("Nghiêng", "Tilt") },
                new Control[] {
                    ChipHolder(UI.Card, new[] { L.T("Trái 20°", "Left 20°"), L.T("Trái 10°", "Left 10°"), L.T("Trái 5°", "Left 5°"), L.T("Thẳng", "Level"), L.T("Phải 5°", "Right 5°"), L.T("Phải 10°", "Right 10°"), L.T("Phải 20°", "Right 20°") },
                        delegate(int i) { cat.SetKbTilt(tilts[i]); }, delegate { return Array.IndexOf(tilts, cfg.KbTilt); }, LineW, favKey: "tilt") });
            // ----- Chuột -----
            Section(p, ref y, L.T("Chuột", "Mouse"),
                L.T("Chuột riêng, dùng với mọi mẫu bàn phím. Chọn \"Theo mẫu\" để dùng chuột của mẫu đang chọn.",
                    "Your own mouse, used with any keyboard style. Pick \"From style\" to use the style's mouse."));
            var fMouse = FoldBegin(p, ref y, "kb.mouse");
            // kiểu chuột: ô có hình, rê chuột lên là xem thử
            var shapeKeys = new string[Desk.MouseShapeCount + 1];
            for (int i = 0; i < shapeKeys.Length; i++) shapeKeys[i] = (i - 1).ToString();
            TileGrid(p, ref y, shapeKeys,
                delegate(string k) { int s = int.Parse(k); return new[] { s < 0 ? L.T("Theo mẫu", "From style") : Desk.MouseShapeName(s), "" }; },
                delegate(string k)
                {
                    int s = int.Parse(k);
                    var st = cat.CurrentKb;
                    return Desk.MousePreview(st, s < 0 ? (KbStyle.Find(cfg.KbStyleId) ?? st).MouseShape : s, UI.D(56));
                },
                UI.D(56), delegate { return cfg.MShape.ToString(); }, delegate(string k) { cat.SetMouseInt("shape", int.Parse(k)); }, null, "mouse");
            FieldCard(p, ref y,
                new[] { L.T("Màu chuột", "Mouse color") },
                new Control[] { MakeColor(UI.Card, delegate { return Hex(cat.CurrentKb.MouseCol); }, delegate(Color c) { cat.SetMouseColor(c); }) },
                new[] { L.T("Đèn chuột", "Mouse light"), L.T("Dây", "Cable"), L.T("Màu", "Color") },
                new Control[] {
                    ChipHolder(UI.Card, new[] { L.T("Không", "None"), L.T("RGB cầu vồng", "RGB rainbow"), L.T("Màu đèn phím", "Key light color") },
                        delegate(int i) { cat.SetMouseInt("light", i); }, delegate { return cfg.MLight; }, LineW),
                    ChipHolder(UI.Card, new[] { L.T("Có dây", "Wired"), L.T("Không dây", "Wireless") },
                        delegate(int i) { cat.SetMouseInt("wire", i == 0 ? 1 : 0); }, delegate { return cfg.MWire ? 0 : 1; }, LineW),
                    ChipHolder(UI.Card, new[] { L.T("Theo mẫu", "From style") },
                        delegate(int i) { cat.SetMouseColor(Color.Empty); }, delegate { return cfg.MCol == "" ? 0 : -1; }, LineW) });
            FoldEnd(p, ref y, fMouse);
            AddSpacer(p, y);
            return p;
        }

        static string[] AccFxNames()
        {
            var n = new string[CatAcc.FxIds.Length];
            for (int i = 0; i < n.Length; i++) n[i] = CatAcc.FxName(CatAcc.FxIds[i]);
            return n;
        }

        // Ô nhập chữ (đồng bộ với cài đặt, không ghi đè khi đang gõ)
        TextBox MakeText(int w, Func<string> get, Action<string> set, string hint = null)
        {
            var tb = new TextBox { Font = fBody, BackColor = UI.Field, ForeColor = UI.Text, BorderStyle = BorderStyle.FixedSingle, Width = w, MaxLength = 40 };
            bool syncing = false;
            tb.TextChanged += delegate { if (!syncing) set(tb.Text); };
            syncers.Add(delegate { if (!tb.Focused && tb.Text != get()) { syncing = true; tb.Text = get(); syncing = false; } });
            if (hint != null) tb.HandleCreated += delegate { try { SendMessageStr(tb.Handle, 0x1501, (IntPtr)1, hint); } catch { } };
            return tb;
        }

        // ---------- Trang: Tổng quan ----------
        // Mở Cài đặt là thấy ngay: mèo 3D to, số liệu hôm nay, vài công tắc hay dùng nhất và lối tắt tới từng trang.
        Panel BuildOverview()
        {
            int y;
            var cfg = cat.Cfg;
            var p = NewPage(L.T("Tổng quan", "Overview"),
                L.T("Kéo khung để xoay mèo 3D. Những công tắc hay dùng nhất nằm ngay dưới đây.", "Drag the view to turn the cat in 3D. The most-used switches are right below."), out y);

            var big = new LivePreview(cat.DrawPreview) { Bounds = new Rectangle(X0, y, PageW, UI.D(250)) };
            p.Controls.Add(big);
            y += big.Height + UI.D(14);

            // số liệu hôm nay
            int gap = UI.D(12), cw = (PageW - 2 * gap) / 3, ch = UI.D(76);
            var sToday = StatCard(p, X0, y, cw, ch, L.T("Phím hôm nay", "Keys today"));
            var sWpm = StatCard(p, X0 + cw + gap, y, cw, ch, L.T("Nhanh nhất hôm nay", "Today's top speed"));
            var sAch = StatCard(p, X0 + 2 * (cw + gap), y, cw, ch, L.T("Thành tựu", "Achievements"));
            Action live = delegate
            {
                var d = cat.DailyCounts(); int n; d.TryGetValue(UI.Key(DateTime.Today), out n);
                sToday.Text = L.N(n) + (cfg.Goal > 0 ? " / " + L.N(cfg.Goal) : "");
                int w = cat.WpmBestOn(UI.Key(DateTime.Today)); sWpm.Text = w > 0 ? w + " WPM" : "–";
                int got = 0; foreach (var a in CatForm.Achs) if (cat.HasAch(a.Id)) got++;
                sAch.Text = got + " / " + CatForm.Achs.Length;
            };
            syncers.Add(live); statsLive.Add(live);
            y += ch + UI.D(20);

            Section(p, ref y, L.T("Kiểu có sẵn", "Presets"));
            var presets = ChipHolder(UI.Bg, new[] { L.T("🌙  Yên tĩnh", "🌙  Calm"), L.T("🙂  Vừa phải", "🙂  Balanced"), L.T("🎉  Sôi động", "🎉  Lively") },
                delegate(int i) { ApplyPreset(i); }, CurrentPreset, PageW);
            presets.Location = new Point(X0, y); p.Controls.Add(presets);
            helpTip.SetToolTip(presets, L.T("Yên tĩnh: không tiếng, không hiệu ứng. Vừa phải: tiếng nhẹ, lấp lánh, tên phím. Sôi động: pháo giấy, đèn sóng, combo kêu ting.",
                "Calm: no sound or effects. Balanced: soft sounds, sparkles, key names. Lively: confetti, wave lights, combo dings."));
            y += presets.Height + UI.D(20);

            Section(p, ref y, L.T("Bật nhanh", "Quick switches"));
            string[] names = { L.T("Tiếng gõ phím", "Key sounds"), L.T("Mèo kêu meo", "Cat meows"), L.T("Hiệu ứng khi gõ", "Typing effects"),
                L.T("Hiện tên phím", "Key names"), L.T("Hiện combo", "Combo"), L.T("Nhắc nghỉ mắt", "Eye breaks"),
                L.T("Tốc độ gõ (WPM)", "Typing speed"), L.T("Im lặng khi họp", "Quiet in meetings") };
            string[] glyph = { "", "", "", "", "", "", "", "" };
            Func<bool>[] gets = {
                delegate { return cfg.Sound; }, delegate { return cfg.Meow; }, delegate { return cfg.FxSpark; }, delegate { return cfg.Labels; },
                delegate { return cfg.Combo; }, delegate { return cfg.BreakOn; }, delegate { return cfg.WpmOn; }, delegate { return cfg.MeetOn; } };
            Action<bool>[] sets = {
                delegate(bool on) { cat.SetSound(on); }, delegate(bool on) { cat.SetMeow(on); }, delegate(bool on) { cat.SetFx(false, on); },
                delegate(bool on) { cat.SetLabels(on); }, delegate(bool on) { cat.SetCombo(false, on); }, delegate(bool on) { cat.SetBreak(on, 0); },
                delegate(bool on) { cat.SetWpm(on); }, delegate(bool on) { cat.SetMeet(on); } };
            ToggleGrid(p, ref y, names, glyph, null, gets, sets);

            Section(p, ref y, L.T("Khởi động", "Startup"));
            ToggleGrid(p, ref y,
                new[] { L.T("Khởi động cùng Windows", "Start with Windows"), L.T("Khởi động với quyền Admin", "Start as Admin") },
                new[] { "\uE7E8", "\uEA18" },
                new[] { L.T("Tự mở mèo khi bạn đăng nhập Windows.", "Opens the cat automatically when you sign in to Windows."),
                        L.T("Mở mèo với quyền Admin lúc đăng nhập (qua Task Scheduler, không hỏi lại mỗi lần mở máy), để mèo nghe được phím cả trong game chạy quyền Admin. Lần đầu bật, Windows hỏi quyền một lần.",
                            "Opens the cat as Admin when you sign in (through Task Scheduler, no prompt at every boot), so it hears keys even in games running as Admin. Windows asks once when you turn it on.") },
                new Func<bool>[] { delegate { return cat.StartupOn; }, delegate { return cat.AdminStartupOn; } },
                new Action<bool>[] { delegate(bool on) { cat.SetStartup(on); }, delegate(bool on) { cat.SetAdminStartup(on); } });
            Section(p, ref y, L.T("Muốn chỉnh gì?", "What do you want to change?"));
            string[] go = { L.T("Đổi mèo, phụ kiện", "Cat & accessories"), L.T("Bàn phím & chuột", "Keyboard & mouse"), L.T("Chữ combo & lời khen", "Combo text"),
                L.T("Bấm chuột trái vào mèo", "Left-click action"), L.T("Thành tựu", "Achievements"), L.T("Hiển thị: kích thước, tên phím…", "Display: size, key names…") };
            int[] to = { PageCharacter, PageKeyboard, PageWindow, PagePlay, PageStats, PageWindow };
            var goChips = ChipHolder(UI.Bg, go, delegate(int i) { ShowPage(to[i]); }, null, PageW);
            goChips.Location = new Point(X0, y); p.Controls.Add(goChips);
            y += goChips.Height + UI.D(12);
            AddSpacer(p, y);
            return p;
        }

        // Combo: chữ hiện, lời khen từng mốc, màu, cỡ (trong trang Hiển thị)
        void ComboTextCards(Panel p, ref int y)
        {
            var cfg = cat.Cfg;
            var fmt = MakeText(UI.D(150), delegate { return cfg.ComboFmt; }, delegate(string s) { cat.SetComboFmt(s); }, "Combo ×{n}");
            var colorChips = ChipHolder(UI.Card, new[] { L.T("Tự đổi theo mốc", "Changes by level"), L.T("Màu riêng", "Own color") },
                delegate(int i) { cat.SetComboColor(i == 0 ? Color.Empty : Gfx.C(cfg.ComboCol.Length == 6 ? cfg.ComboCol : "FFD84A")); },
                delegate { return cfg.ComboCol.Length == 6 ? 1 : 0; }, LineW);
            int[] sizes = { 80, 100, 125, 150 };
            var sizeChips = ChipHolder(UI.Card, new[] { "80%", "100%", "125%", "150%" }, delegate(int i) { cat.SetComboScale(sizes[i]); },
                delegate { return Array.IndexOf(sizes, cfg.ComboScale); }, LineW);
            FieldCard(p, ref y,
                new[] { L.T("Chữ hiện", "Counter text"), L.T("Màu riêng", "Own color") },
                new Control[] { fmt, MakeColor(UI.Card, delegate { return cfg.ComboCol.Length == 6 ? cfg.ComboCol : "FFD84A"; }, delegate(Color c) { cat.SetComboColor(c); }) },
                new[] { L.T("Màu chữ", "Text color"), L.T("Cỡ chữ", "Text size") },
                new Control[] { colorChips, sizeChips });
            helpTip.SetToolTip(fmt, L.T("{n} là số phím. Ví dụ: \"🔥 {n} phím liền!\". Để trống = \"Combo ×{n}\".", "{n} is the key count. E.g. \"🔥 {n} in a row!\". Empty = \"Combo ×{n}\"."));

            Row(p, ref y, L.T("Hiện lời khen ở mỗi mốc", "Show praise at milestones"),
                L.T("\"Tuyệt vời!\", \"Siêu đỉnh!\"… hiện ra khi đạt mốc. Sửa từng câu bên dưới; để trống là dùng câu mặc định.",
                    "\"Great!\", \"Awesome!\"… pop up at each milestone. Edit each line below; leave empty for the default."),
                MakeToggle(delegate { return cfg.ComboMsgOn; }, delegate(bool on) { cat.SetComboMsgOn(on); }));
            var defs = CatForm.DefaultComboMsgs();
            var marks = CatForm.ComboMarksPublic;
            var labels = new string[defs.Length]; var boxes = new Control[defs.Length];
            for (int i = 0; i < defs.Length; i++)
            {
                int k = i;
                labels[i] = i < marks.Length ? L.T("Mốc ", "At ") + L.N(marks[i]) : L.T("Mỗi 500 sau 1.000", "Every 500 after 1,000");
                boxes[i] = MakeText(UI.D(128), delegate
                    {
                        var mine = (cfg.ComboMsgs ?? "").Split('|');
                        return k < mine.Length ? mine[k] : "";
                    }, delegate(string s) { cat.SetComboMsg(k, s); }, defs[i]);
            }
            FieldCard(p, ref y, labels, boxes, new string[0], new Control[0]);
            var reset = new Chip(L.T("Về chữ mặc định", "Reset texts"), fBody);
            reset.Click += delegate { cat.ResetComboTexts(); Sync(); };
            Row(p, ref y, L.T("Khôi phục", "Reset"), L.T("Xoá hết chữ tự đặt của combo và lời khen.", "Clear your custom combo and praise texts."), reset);
        }

        // ---------- Trang: Âm thanh ----------
        Panel BuildSound()
        {
            int y;
            var cfg = cat.Cfg;
            var p = NewPage(L.T("Âm thanh", "Sound"),
                L.T("Tiếng gõ phím, tiếng mèo và tiếng \"ting\" khi đạt mốc. Đang họp thì mèo tự im lặng.",
                    "Key sounds, cat sounds and the milestone \"ding\". The cat goes quiet by itself during meetings."), out y);

            Section(p, ref y, L.T("Tiếng gõ phím", "Key sounds"),
                L.T("7 gói tiếng thu từ bàn phím thật, hoặc gói của bạn: tải gói ở mechvibes.com (giải nén ra), bấm \"Chọn gói âm thanh…\" rồi chọn file config.json. Đọc được .wav, .ogg, .mp3.",
                    "7 sound packs recorded from real keyboards, or your own: download one from mechvibes.com (unzip it), click \"Choose a sound pack…\" and pick its config.json. Reads .wav, .ogg and .mp3."));
            Row(p, ref y, L.T("Bật âm thanh", "Sound on"),
                L.T("Công tắc chung cho mọi âm thanh của app. Thêm được vào menu chuột phải (Cài đặt › Chung).", "Master switch for all of the app's sounds. Can be added to the right-click menu (Settings › General)."),
                MakeToggle(delegate { return cfg.Sound; }, delegate(bool on) { cat.SetSound(on); }));
            var vol = new Slider { Font = fBody };
            vol.Changed += delegate { cat.SetVolume(vol.Value, false); };
            vol.Committed += delegate { cat.SetVolume(vol.Value, true); };
            syncers.Add(delegate { vol.Value = cfg.Volume; vol.Enabled = cfg.Sound; });
            Row(p, ref y, L.T("Âm lượng tiếng gõ", "Key sound volume"),
                L.T("Kéo từ 0 đến 100. Thả tay ra sẽ nghe thử. Tiếng mèo có thanh âm lượng riêng bên dưới.", "Drag from 0 to 100. Release to hear a sample. Cat sounds have their own volume below."), vol);
            var sndNames = new string[KeySound.Ids.Length];
            for (int i = 0; i < sndNames.Length; i++) sndNames[i] = KeySound.Name(KeySound.Ids[i]);
            var packBtn = new Chip(L.T("Chọn gói âm thanh…", "Choose a sound pack…"), fBody);
            // Không gập: người mới phải thấy ngay chỗ chọn tiếng gõ
            FieldCard(p, ref y, new string[0], new Control[0],
                new[] { L.T("Kiểu tiếng", "Sound"), L.T("Gói của bạn", "Your pack") },
                new Control[] {
                    ChipHolder(UI.Card, sndNames, delegate(int i)
                        {
                            if (KeySound.Ids[i] == "pack" && cfg.KeyPack == "") { PickPack(); return; }
                            cat.SetKeySound(KeySound.Ids[i]);
                        },
                        delegate { return Array.IndexOf(KeySound.Ids, cfg.Sound ? cfg.KeySnd : ""); }, LineW, favKey: "keysnd", ids: KeySound.Ids),
                    PackRow(packBtn) });

            Section(p, ref y, L.T("Tiếng mèo & tiếng ting", "Cat sounds & dings"));
            Row(p, ref y, L.T("Mèo kêu meo", "Cat meows"),
                L.T("Meo khi được nhấc lên, ăn xong, nhắc bạn nghỉ mắt. Thỉnh thoảng thôi, không ồn.",
                    "Meows when lifted, after eating or when reminding you to rest. Only now and then, never noisy."),
                MakeToggle(delegate { return cfg.Meow; }, delegate(bool on) { cat.SetMeow(on); }));
            var meowVol = new Slider { Font = fBody };
            meowVol.Changed += delegate { cat.SetMeowVolume(meowVol.Value, false); };
            meowVol.Committed += delegate { cat.SetMeowVolume(meowVol.Value, true); };
            syncers.Add(delegate { meowVol.Value = cfg.MeowVol; meowVol.Enabled = cfg.Sound && cfg.Meow; });
            Row(p, ref y, L.T("Âm lượng tiếng mèo", "Cat sound volume"),
                L.T("Riêng với tiếng gõ phím. Thả tay ra là mèo kêu thử.", "Separate from key sounds. Release to hear the cat."), meowVol);
            var meowNames = new string[KeySound.MeowIds.Length];
            for (int i = 0; i < meowNames.Length; i++) meowNames[i] = KeySound.MeowName(KeySound.MeowIds[i]);
            var meowBtn = new Chip(L.T("Chọn file tiếng mèo…", "Choose a cat sound…"), fBody);
            meowBtn.Click += delegate { PickMeow(); };
            var meowHolder = new Panel { BackColor = UI.Card };
            meowHolder.Controls.Add(meowBtn);
            var meowFileLbl = AddLabel(meowHolder, "", fSmall, UI.Sub, meowBtn.Right + UI.D(12), 0, LineW - meowBtn.Width - UI.D(14));
            meowFileLbl.Top = (meowBtn.Height - meowFileLbl.Height) / 2;
            syncers.Add(delegate { meowFileLbl.Text = cfg.MeowFile != "" ? System.IO.Path.GetFileName(cfg.MeowFile) : L.T("(chưa có)", "(none)"); });
            meowHolder.Size = new Size(LineW, meowBtn.Height + 1);
            FieldCard(p, ref y, new string[0], new Control[0],
                new[] { L.T("Tiếng mèo", "Cat sound"), L.T("File của bạn", "Your file") },
                new Control[] {
                    ChipHolder(UI.Card, meowNames, delegate(int i)
                        {
                            if (KeySound.MeowIds[i] == "file" && cfg.MeowFile == "") { PickMeow(); return; }
                            cat.SetMeowSound(KeySound.MeowIds[i]);
                        },
                        delegate { return Array.IndexOf(KeySound.MeowIds, cfg.MeowSnd); }, LineW, favKey: "meow", ids: KeySound.MeowIds),
                    meowHolder });
            Row(p, ref y, L.T("Tiếng \"ting\" khi đạt mốc combo", "\"Ding\" at combo milestones"),
                L.T("Kêu ting ở mốc 10, 25, 50, 100… phím gõ liền.", "Dings at 10, 25, 50, 100… keys in a row."),
                MakeToggle(delegate { return cfg.ComboSnd; }, delegate(bool on) { cat.SetCombo(true, on); }));

            Section(p, ref y, L.T("Không nghe thấy tiếng?", "Can't hear anything?"));
            var chk = new Chip(L.T("Kiểm tra ngay", "Check now"), fBody);
            chk.Click += delegate
            {
                bool ok;
                string rep = cat.SoundReport(out ok);
                try { Clipboard.SetText(rep); } catch { }
                MessageBox.Show(this, rep + Environment.NewLine + Environment.NewLine +
                    (ok ? L.T("Mọi khâu đều ổn và mèo vừa gõ thử + kêu thử. Vẫn không nghe: kiểm tra Volume mixer của Windows (Mèo Gõ Phím có bị tắt tiếng không) và loa đang chọn.",
                              "Everything looks fine and the cat just played a test. Still silent: check Windows' Volume mixer (is Typing Cat muted?) and which speaker is selected.")
                        : L.T("Dòng có dấu ✗ là chỗ làm mất tiếng.", "Lines marked ✗ are what's making it silent.")) +
                    Environment.NewLine + L.T("(Đã chép kết quả, dán gửi cho tác giả nếu cần.)", "(Result copied, paste it to the author if needed.)"),
                    L.T("Kiểm tra âm thanh", "Sound check"), MessageBoxButtons.OK, ok ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
            };
            Row(p, ref y, L.T("Kiểm tra âm thanh", "Sound check"),
                L.T("Xem từng khâu (loa, gói tiếng, tiếng mèo, chế độ họp, âm lượng) rồi gõ thử và kêu thử.", "Checks each step (speakers, sound pack, cat sound, meeting mode, volume), then plays a test."), chk);

            Section(p, ref y, L.T("Khi đang họp", "During meetings"));
            Row(p, ref y, L.T("Tự im lặng khi họp", "Quiet during meetings"),
                L.T("Khi một app họp hoặc gọi (Zoom, Teams, Meet trên trình duyệt, Zalo, Discord…) đang dùng micro, mèo tắt tiếng gõ phím, đeo tai nghe và nằm yên. Phần mềm tai nghe hay lọc tiếng giữ micro suốt thì không tính. App chỉ xem Windows báo app nào đang dùng micro, không nghe micro.",
                    "While a meeting or call app (Zoom, Teams, Meet in a browser, Zalo, Discord…) is using the microphone, the cat mutes key sounds, puts on headphones and keeps still. Headset or noise-filter software that holds the mic all the time doesn't count. The app only checks which app Windows reports as using the mic; it never listens."),
                MakeToggle(delegate { return cfg.MeetOn; }, delegate(bool on) { cat.SetMeet(on); }));
            // Chọn app nào được tính là đang họp: app nào cứ giữ micro suốt (trình duyệt, Discord…) thì bỏ chọn
            var meetHolder = new Panel { BackColor = UI.Card };
            int mx = 0, my = 0, mw = PageW - UI.D(40);
            foreach (var name in CatForm.MeetAppNames)
            {
                string nm = name;
                var c = new Chip(nm, fBody);
                if (mx > 0 && mx + c.Width > mw) { mx = 0; my += c.Height + UI.D(8); }
                c.Location = new Point(mx, my);
                mx += c.Width + UI.D(8);
                c.Click += delegate { cat.SetMeetApp(nm, !cat.MeetAppOn(nm)); };
                syncers.Add(delegate { c.Selected = cat.MeetAppOn(nm); c.Enabled = cfg.MeetOn; });
                meetHolder.Controls.Add(c);
                my = Math.Max(my, 0);
            }
            int chipsH = 0;
            foreach (Control c in meetHolder.Controls) chipsH = Math.Max(chipsH, c.Bottom);
            var meetNow = AddLabel(meetHolder, "", fSmall, UI.Sub, 0, chipsH + UI.D(12), mw);
            syncers.Add(delegate
            {
                string now = cat.MeetNow;
                meetNow.ForeColor = now != "" ? Gfx.C("FFB86B") : UI.Sub;
                meetNow.Text = !cfg.MeetOn ? L.T("Đang tắt: mèo không tự im khi họp.", "Off: the cat never goes quiet by itself.")
                    : now != "" ? L.T("Đang im vì " + now + " đang dùng micro. Không phải đang họp thì bấm " + now + " ở trên để bỏ chọn.",
                                      "Quiet now because " + now + " is using the mic. Not in a meeting? Click " + now + " above to untick it.")
                    : L.T("Hiện không có app nào trong danh sách đang dùng micro.", "No app in the list is using the mic right now.");
            });
            meetHolder.Size = new Size(mw, meetNow.Top + meetNow.Height + UI.D(16) + 1);
            Row(p, ref y, L.T("App được tính là đang họp", "Apps that count as a meeting"),
                L.T("Sáng màu = app đó dùng micro thì mèo im. Bấm để bật / tắt từng app. App cứ giữ micro suốt (trình duyệt có trang web dùng micro, Discord treo kênh thoại…) mà làm mèo im mãi thì bỏ chọn app đó.",
                    "Highlighted = the cat goes quiet when that app uses the mic. Click to turn each app on or off. If an app holds the mic all the time (a browser tab with mic access, Discord idling in a voice channel…) and keeps the cat quiet, untick it."),
                null, meetHolder, meetHolder.Height + UI.D(16));
            AddSpacer(p, y);
            return p;
        }
    }
}
