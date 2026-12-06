// Cửa sổ Cài đặt: trang Hiệu ứng, Chơi với mèo, Hiển thị, Chung, Thống kê.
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
        // ---------- Trang: Hiệu ứng ----------
        Panel BuildEffects()
        {
            int y;
            var p = NewPage(L.T("Hiệu ứng", "Effects"),
                L.T("Hạt lấp lánh khi gõ, đèn bàn phím và bụi khi mèo chạy. Tên phím, combo và nét mặt của mèo nằm ở trang Hiển thị.", "Sparkles as you type, keyboard lights and dust when the cat runs. Key names, combo and the cat's faces are on the Display page."), out y);
            var cfg = cat.Cfg;

            // ----- Khi gõ phím -----
            Section(p, ref y, L.T("Hạt bắn lên khi gõ", "Typing particles"),
                L.T("Thứ bắn lên từ phím vừa bấm. Bấm chọn là thấy thử ngay.", "What pops out of each key you press. Each click shows a preview."));
            Row(p, ref y, L.T("Bật hiệu ứng khi gõ", "Typing effects on"),
                L.T("Có cả khi dùng ảnh nhân vật.", "Also works with a character image."),
                MakeToggle(delegate { return cfg.FxSpark; }, delegate(bool on) { cat.SetFx(false, on); }));
            var tfNames = new string[CatForm.TypeFxIds.Length];
            for (int i = 0; i < tfNames.Length; i++) tfNames[i] = CatForm.TypeFxName(CatForm.TypeFxIds[i]);
            var fSpark = FoldBegin(p, ref y, "fx.spark");
            FieldCard(p, ref y,
                new[] { L.T("Màu riêng", "Own color") },
                new Control[] { MakeColor(UI.Card, delegate { return cfg.TypeFxCol == "" ? "FFD84A" : cfg.TypeFxCol; }, delegate(Color c) { cat.SetTypeFxColor(c); }) },
                new[] { L.T("Kiểu", "Kind"), L.T("Màu", "Color"), L.T("Số lượng", "Amount"), L.T("Cỡ", "Size") },
                new Control[] {
                    ChipHolder(UI.Card, tfNames, delegate(int i) { cat.SetTypeFx(CatForm.TypeFxIds[i]); },
                        delegate { return Array.IndexOf(CatForm.TypeFxIds, cfg.TypeFx); }, LineW, favKey: "typefx", ids: CatForm.TypeFxIds),
                    ChipHolder(UI.Card, new[] { L.T("Nhiều màu", "Rainbow"), L.T("Màu riêng", "Own color") },
                        delegate(int i) { cat.SetTypeFxColor(i == 0 ? Color.Empty : Gfx.C(cfg.TypeFxCol == "" ? "FFD84A" : cfg.TypeFxCol)); },
                        delegate { return cfg.TypeFxCol == "" ? 0 : 1; }, LineW),
                    ChipHolder(UI.Card, new[] { L.T("Ít", "Few"), L.T("Vừa", "Some"), L.T("Nhiều", "Lots") },
                        delegate(int i) { cat.SetTypeFxInt(false, i); }, delegate { return cfg.TypeFxAmt; }, LineW),
                    ChipHolder(UI.Card, new[] { L.T("Nhỏ", "Small"), L.T("Vừa", "Medium"), L.T("To", "Large") },
                        delegate(int i) { cat.SetTypeFxInt(true, i); }, delegate { return cfg.TypeFxSize; }, LineW) });
            FoldEnd(p, ref y, fSpark);

            // ----- Đèn bàn phím -----
            Section(p, ref y, L.T("Đèn bàn phím", "Keyboard lights"),
                L.T("Hiệu ứng đèn chạy trên phím. Màu \"Theo bàn phím\" dùng màu đèn bấm (hoặc cầu vồng với bàn phím RGB).",
                    "Light effects on the keys. \"From keyboard\" uses the press light color (or rainbow on RGB keyboards)."));
            var kbFxNames = new string[Desk.FxIds.Length];
            for (int i = 0; i < kbFxNames.Length; i++) kbFxNames[i] = Desk.FxName(Desk.FxIds[i]);
            // Hiệu ứng trước, rồi màu; ô chọn màu riêng nằm cạnh nút "Màu riêng" và chỉ hiện khi đang chọn nút đó
            FieldCard(p, ref y,
                new string[0], new Control[0],
                new[] { L.T("Hiệu ứng", "Effect"), L.T("Màu", "Color") },
                new Control[] {
                    ChipHolder(UI.Card, kbFxNames, delegate(int i) { cat.SetKbFx(Desk.FxIds[i]); },
                        delegate { return Array.IndexOf(Desk.FxIds, cfg.KbFx); }, LineW, favKey: "kbfx", ids: Desk.FxIds),
                    WithOwnColor(ChipHolder(UI.Card, new[] { L.T("Theo bàn phím", "From keyboard"), L.T("Cầu vồng", "Rainbow"), L.T("Màu riêng", "Own color") },
                        delegate(int i) { cat.SetKbFxColor(i == 0 ? Color.Empty : i == 1 ? Color.Transparent : Gfx.C(cfg.KbFxCol.Length == 6 ? cfg.KbFxCol : Hex(cat.CurrentKb.Press))); },
                        delegate { return cfg.KbFxCol == "" ? 0 : cfg.KbFxCol == "rainbow" ? 1 : 2; }, LineW),
                        MakeColor(UI.Card, delegate { return cfg.KbFxCol.Length == 6 ? cfg.KbFxCol : Hex(cat.CurrentKb.Press); }, delegate(Color c) { cat.SetKbFxColor(c); }),
                        delegate { return cfg.KbFxCol.Length == 6; }) });

            Section(p, ref y, L.T("Mèo chạy", "Running cat"));
            Row(p, ref y, L.T("Bụi khi mèo chạy", "Dust when the cat runs"),
                L.T("Mấy cụm bụi nhỏ bay sau chân khi mèo chạy tới phím bạn bấm.", "Little dust puffs behind its feet as it runs to the key you pressed."),
                MakeToggle(delegate { return cfg.FxDust; }, delegate(bool on) { cat.SetFx(true, on); }));
            AddSpacer(p, y);
            return p;
        }

        // Tên phím bay lên khi gõ (trang Hiển thị)
        void KeyNameSection(Panel p, ref int y)
        {
            var cfg = cat.Cfg;
            // ----- Tên phím -----
            Section(p, ref y, L.T("Tên phím", "Key names"));
            Row(p, ref y, L.T("Hiện tên phím khi gõ", "Show key names while typing"),
                L.T("Tên phím vừa bấm bay lên phía trên bàn phím. Ô mật khẩu thì không bao giờ hiện.", "The key you just pressed floats up above the keyboard. Never shown in password boxes."),
                MakeToggle(delegate { return cfg.Labels; }, delegate(bool on) { cat.SetLabels(on); }));
            var fLabels = FoldBegin(p, ref y, "fx.labels");
            Row(p, ref y, L.T("Hiện theo", "Show as"),
                L.T("Từng chữ: mỗi phím một nhãn. Cả từ: gõ liền các chữ thì gộp thành một nhãn (vd MEOW), dấu cách / dấu câu kết thúc từ. Cả câu: giữ luôn dấu cách và dấu câu, hiện vài từ gần nhất (vd mèo gõ phím). Backspace xoá chữ cuối; dấu tiếng Việt (Unikey, EVKey) gộp đúng.",
                    "Letters: one label per key. Word: letters typed in a row merge into one label (e.g. MEOW); space and punctuation end it. Sentence: keeps spaces and punctuation, showing the last few words. Backspace removes the last letter."),
                ChipHolder(UI.Card, new[] { L.T("Từng chữ", "Letters"), L.T("Cả từ", "Word"), L.T("Cả câu", "Sentence") },
                    delegate(int i) { cat.SetLabelMode(Settings.LabelModeIds[i]); }, delegate { return Array.IndexOf(Settings.LabelModeIds, cfg.LabelMode); }));
            // kiểu nhãn từ / câu
            SubLabel(p, ref y, L.T("Nhãn từ & câu", "Word & sentence label"));
            int[] wSizes = { 80, 100, 125, 150 };
            var caseChips = ChipHolder(UI.Card, new[] { L.T("CHỮ HOA", "UPPERCASE"), L.T("chữ thường", "lowercase"), L.T("Như khi gõ", "As typed") },
                delegate(int i) { cat.SetWordCase(Settings.WordCaseIds[i]); }, delegate { return Array.IndexOf(Settings.WordCaseIds, cfg.WordCase); }, LineW);
            var posChips = ChipHolder(UI.Card, new[] { L.T("Trên phím vừa gõ", "Above the last key"), L.T("Giữa bàn phím", "Keyboard center"), L.T("Trên đầu mèo", "Above the cat") },
                delegate(int i) { cat.SetWordPos(Settings.WordPosIds[i]); }, delegate { return Array.IndexOf(Settings.WordPosIds, cfg.WordPos); }, LineW);
            var wSizeChips = ChipHolder(UI.Card, new[] { "80%", "100%", "125%", "150%" }, delegate(int i) { cat.SetWordScale(wSizes[i]); },
                delegate { return Array.IndexOf(wSizes, cfg.WordScale); }, LineW);
            var wColChips = ChipHolder(UI.Card, new[] { L.T("Trắng như phím", "White keycap"), L.T("Màu riêng", "Own color") },
                delegate(int i) { cat.SetWordColor(i == 0 ? Color.Empty : Gfx.C(cfg.WordCol.Length == 6 ? cfg.WordCol : "FFD84A")); },
                delegate { return cfg.WordCol.Length == 6 ? 1 : 0; }, LineW);
            FieldCard(p, ref y,
                new[] { L.T("Màu riêng", "Own color") },
                new Control[] { MakeColor(UI.Card, delegate { return cfg.WordCol.Length == 6 ? cfg.WordCol : "FFD84A"; }, delegate(Color c) { cat.SetWordColor(c); }) },
                new[] { L.T("Chữ", "Letters"), L.T("Vị trí", "Position"), L.T("Cỡ chữ", "Text size"), L.T("Màu nhãn", "Label color") },
                new Control[] { caseChips, posChips, wSizeChips, wColChips });
            Row(p, ref y, L.T("Kiểu tên phím", "Key name style"),
                L.T("Chạy ngang: các phím vừa gõ xếp thành hàng phía trên bàn phím, phím mới vào là cả hàng trượt sang trái. Bay lên: mỗi tên phím bay lên rồi mờ đi.",
                    "Running row: the keys you type line up above the keyboard and slide left as new ones arrive. Float up: each key name rises and fades."),
                ChipHolder(UI.Card, new[] { L.T("Chạy ngang", "Running row"), L.T("Bay lên", "Float up") },
                    delegate(int i) { cat.SetLabelStyle(i == 0); }, delegate { return cfg.LabelStyle == "up" ? 1 : 0; }));
            var holder = new Panel { BackColor = UI.Card };
            var num = new NumericUpDown
            {
                DecimalPlaces = 1, Increment = 0.1M, Minimum = 0.3M, Maximum = 10M, Width = UI.D(72), Font = fBody,
                BackColor = UI.Field, ForeColor = UI.Text, BorderStyle = BorderStyle.FixedSingle, TextAlign = HorizontalAlignment.Center
            };
            holder.Controls.Add(num);
            var unit = AddLabel(holder, L.T("giây", "sec"), fBody, UI.Sub, num.Width + UI.D(8), 0);
            unit.Top = (num.Height - unit.Height) / 2;
            holder.Size = new Size(unit.Right + UI.D(2), num.Height);
            bool syncing = false;
            num.ValueChanged += delegate { if (!syncing) cat.SetLabelSeconds((float)num.Value); };
            syncers.Add(delegate
            {
                decimal v = Math.Max(num.Minimum, Math.Min(num.Maximum, (decimal)Math.Round(cfg.LabelSec, 1)));
                if (num.Value != v) { syncing = true; num.Value = v; syncing = false; }
            });
            float[] presets = { 0.5f, 0.8f, 1f, 1.5f, 2f, 3f, 5f };
            var labels = new string[presets.Length];
            for (int i = 0; i < presets.Length; i++) labels[i] = presets[i].ToString("0.#", L.Culture) + " s";
            var presetPanel = ChipHolder(UI.Card, labels, delegate(int i) { cat.SetLabelSeconds(presets[i]); },
                delegate
                {
                    for (int k = 0; k < presets.Length; k++) if (Math.Abs(cfg.LabelSec - presets[k]) < 0.01f) return k;
                    return -1;
                }, 0, "labelsec");   // "1,5 s" / "1.5 s" đổi theo ngôn ngữ: yêu thích theo thứ tự, không theo chữ
            Row(p, ref y, L.T("Thời gian hiện tên phím", "Key name display time"),
                L.T("Mỗi tên phím ở lại bao lâu trước khi mờ đi (0,3 – 10 giây).", "How long each key name stays before it fades (0.3 – 10 seconds)."),
                holder, presetPanel, presetPanel.Height + UI.D(16));
            FoldEnd(p, ref y, fLabels);
        }

        // Combo: số phím gõ liền, vị trí, chữ & lời khen (trang Hiển thị)
        void ComboSection(Panel p, ref int y)
        {
            var cfg = cat.Cfg;
            // ----- Combo -----
            Section(p, ref y, L.T("Combo", "Combo"),
                L.T("Đếm số phím gõ liên tục (nghỉ quá 1,3 giây là về 0). Mốc 10, 25, 50, 100… thì bàn phím loé sáng và mèo phấn khích. Tiếng \"ting\" chỉnh ở trang Âm thanh.",
                    "Counts keys typed in a row (a pause over 1.3 s resets it). At 10, 25, 50, 100… the keyboard flashes and the cat gets excited. The \"ding\" is on the Sound page."));
            Row(p, ref y, L.T("Hiện combo", "Show combo"),
                L.T("Chữ \"Combo ×N\" kèm thanh thời gian giữ combo. Thêm được vào menu chuột phải (Cài đặt › Chung).", "\"Combo ×N\" with a bar showing time left. Can be added to the right-click menu (Settings › General)."),
                MakeToggle(delegate { return cfg.Combo; }, delegate(bool on) { cat.SetCombo(false, on); }));
            var posNames = new string[CatForm.ComboPosIds.Length];
            for (int i = 0; i < posNames.Length; i++) posNames[i] = CatForm.ComboPosName(CatForm.ComboPosIds[i]);
            var fCombo = FoldBegin(p, ref y, "fx.combo");
            FieldCard(p, ref y, new string[0], new Control[0],
                new[] { L.T("Vị trí", "Position") },
                new Control[] { ChipHolder(UI.Card, posNames, delegate(int i) { cat.SetComboPos(CatForm.ComboPosIds[i]); },
                    delegate { return Array.IndexOf(CatForm.ComboPosIds, cfg.ComboPos); }, LineW, favKey: "combopos", ids: CatForm.ComboPosIds) });

            // chữ combo & lời khen: cùng nhóm Combo
            SubLabel(p, ref y, L.T("Chữ combo & lời khen", "Combo text & praise"));
            ComboTextCards(p, ref y);
            FoldEnd(p, ref y, fCombo);
        }

        // Nét mặt của mèo theo việc bạn làm (trang Hiển thị)
        void ExprSection(Panel p, ref int y)
        {
            var cfg = cat.Cfg;
            Section(p, ref y, L.T("Biểu cảm của mèo", "Cat expressions"),
                L.T("Mèo đổi nét mặt theo việc bạn làm. Bấm một thẻ để chọn nét mặt khác, Ngẫu nhiên, hoặc Không đổi mặt. Chọn xong mèo làm thử ngay.",
                    "The cat changes its face based on what you do. Click a card to pick another face, Random, or No change. The cat shows it right away."));
            Row(p, ref y, L.T("Mèo đổi nét mặt", "Expressions on"),
                L.T("Tắt: mèo giữ mặt bình thường khi bạn gõ phím, bấm chuột (vẫn chớp mắt, ngủ, buồn ngủ).", "Off: the cat keeps a normal face while you type and click (it still blinks and sleeps)."),
                MakeToggle(delegate { return cfg.ExprOn; }, delegate(bool on) { cat.SetExprOn(on); }));
            var fExpr = FoldBegin(p, ref y, "fx.expr");
            ExprCards(p, ref y);
            FoldEnd(p, ref y, fExpr);
        }

        // ---------- Trang: Chơi với mèo ----------
        Panel BuildPlay()
        {
            int y;
            var cfg = cat.Cfg;
            var p = NewPage(L.T("Chơi với mèo", "Play with the cat"),
                L.T("Mèo phản ứng với chuột, thích cuộn len, được thưởng cá khi bạn gõ và nhắc bạn nghỉ mắt. Gõ phím là mèo ưu tiên làm việc cùng bạn.",
                    "The cat reacts to your mouse, loves yarn, earns fish as you type and reminds you to rest your eyes. When you type, work comes first."), out y);

            Section(p, ref y, L.T("Khi bạn dùng chuột", "When you use the mouse"));
            var msNames = new string[CatForm.MouseStyleIds.Length];
            for (int i = 0; i < msNames.Length; i++) msNames[i] = CatForm.MouseStyleName(CatForm.MouseStyleIds[i]);
            var msPanel = ChipHolder(UI.Card, msNames, delegate(int i) { cat.SetMouseStyle(CatForm.MouseStyleIds[i]); },
                delegate { return Array.IndexOf(CatForm.MouseStyleIds, cfg.MouseStyle); }, PageW - UI.D(40), favKey: "mousestyle", ids: CatForm.MouseStyleIds);
            Row(p, ref y, L.T("Mèo làm gì với con chuột", "What the cat does with the mouse"),
                L.T("Thò chân: mèo ra mép bàn phím, đặt một chân lên chuột và đổi nét mặt khi bạn bấm, bấm đúp, chuột phải hay cuộn. Vươn đuôi: quay lưng lại, quấn đuôi lên chuột. Không làm gì: mèo chỉ đưa mắt nhìn theo.",
                    "Paw: the cat moves to the keyboard's edge, rests a paw on the mouse and reacts when you click, double-click, right-click or scroll. Tail: it turns around and curls its tail onto the mouse. Nothing: it just follows the pointer with its eyes."),
                null, msPanel, msPanel.Height + UI.D(16));

            Row(p, ref y, L.T("Hiện con chuột", "Show the mouse"),
                L.T("Tắt thì cạnh bàn phím không có con chuột, mèo chỉ đưa mắt nhìn theo con trỏ.", "Off: no mouse next to the keyboard; the cat just follows the pointer with its eyes."),
                MakeToggle(delegate { return cfg.MouseOn; }, delegate(bool on) { cat.SetMouseOn(on); }));
            var sideNames = new[] { L.T("Bên trái", "Left"), L.T("Bên phải", "Right") };
            var sidePanel = ChipHolder(UI.Card, sideNames, delegate(int i) { cat.SetMouseRight(i == 1); },
                delegate { return cfg.MouseRight ? 1 : 0; }, PageW - UI.D(40));
            Row(p, ref y, L.T("Con chuột nằm bên nào", "Mouse side"),
                L.T("Đặt chuột bên trái hay bên phải bàn phím, cho giống bàn làm việc của bạn. Mèo thò chân sang đúng phía đó.",
                    "Put the mouse on the left or right of the keyboard, like your own desk. The cat reaches over to that side."),
                null, sidePanel, sidePanel.Height + UI.D(16));

            var fMouseAct = FoldBegin(p, ref y, "play.click");
            var lcNames = new string[CatForm.LeftClickIds.Length];
            for (int i = 0; i < lcNames.Length; i++) lcNames[i] = CatForm.LeftClickName(CatForm.LeftClickIds[i]);
            var lcPanel = ChipHolder(UI.Card, lcNames, delegate(int i) { cat.SetLeftClick(CatForm.LeftClickIds[i]); },
                delegate { return Array.IndexOf(CatForm.LeftClickIds, cfg.LeftClick); }, PageW - UI.D(40), favKey: "leftclick", ids: CatForm.LeftClickIds);
            Row(p, ref y, L.T("Bấm chuột trái vào mèo", "Left-click on the cat"),
                L.T("Chọn việc mèo làm khi bạn bấm chuột trái vào nó. Kéo giữ vẫn là nhấc mèo; chuột phải vẫn mở menu.",
                    "Pick what happens when you left-click the cat. Press-and-drag still lifts it; right-click still opens the menu."),
                null, lcPanel, lcPanel.Height + UI.D(16));
            FoldEnd(p, ref y, fMouseAct);

            Section(p, ref y, L.T("Đồ chơi & đồ ăn", "Toys & treats"));
            var yarnBtn = new Chip(L.T("Cất cuộn len", "Put yarn away"), fBody);
            yarnBtn.Width = Math.Max(yarnBtn.Width, new Chip(L.T("Thả cuộn len", "Give yarn"), fBody).Width);
            yarnBtn.Click += delegate { cat.ToggleYarn(); Sync(); };
            syncers.Add(delegate { yarnBtn.Text = cat.YarnOn ? L.T("Cất cuộn len", "Put yarn away") : L.T("Thả cuộn len", "Give yarn"); yarnBtn.Selected = cat.YarnOn; yarnBtn.Invalidate(); });
            Row(p, ref y, L.T("Cuộn len", "Ball of yarn"),
                L.T("Thả một cuộn len lên bàn phím, bấm vào cuộn len để hất nó đi. Lúc bạn không gõ, mèo chạy theo vờn; gõ phím là mèo bỏ ngay.",
                    "Drop a ball of yarn on the keyboard and click it to flick it. While you're not typing the cat chases it; type and it stops right away."),
                yarnBtn);
            var feedBtn = new Chip(L.T("Cho ăn", "Feed"), fBody);
            feedBtn.Click += delegate { cat.Feed(); Sync(); };
            Func<string> feedText = delegate
            {
                int n = cat.Treats;
                return L.T("Cứ 500 phím bạn gõ là được một con cá. Mèo ăn xong sẽ ngủ một giấc ngắn. ", "Every 500 keys you type earn a fish. After eating, the cat takes a short nap. ") +
                    (n > 0 ? L.T("Đang có " + n + " con cá.", "You have " + n + " fish.") : L.T("Gõ thêm " + L.N(cat.KeysToNextTreat) + " phím để có cá.", L.N(cat.KeysToNextTreat) + " more keys for the next fish."));
            };
            forceDesc = true;
            var feedRow = Row(p, ref y, L.T("Cho mèo ăn", "Feed the cat"), feedText(), feedBtn);
            forceDesc = false;
            var feedDesc = (Label)null;
            foreach (Control c in feedRow.Controls) { var l = c as Label; if (l != null && l.Font == fSmall) feedDesc = l; }
            Action feedSync = delegate
            {
                if (feedDesc == null) return;
                feedDesc.Text = feedText();
                feedBtn.Selected = cat.Treats > 0;
            };
            syncers.Add(feedSync); statsLive.Add(feedSync);
            InfoRow(p, ref y, L.T("Vuốt, nhấc, đung đưa", "Pet, lift, swing"),
                L.T("Bấm vào mèo để vuốt (bấm dồn dập là mèo dỗi). Rê chuột qua lại trên mèo vài lần là mèo lim dim thư giãn. Bấm giữ rồi kéo để nhấc mèo lên, đung đưa và thả xuống chỗ khác.",
                    "Click the cat to pet it (too many clicks and it sulks). Sweep the pointer back and forth over it and it relaxes with half-closed eyes. Press and drag to lift it, swing it and drop it elsewhere."));

            Section(p, ref y, L.T("Nhắc nghỉ mắt", "Eye breaks"));
            int[] mins = { 30, 45, 50, 60, 90 };
            var minNames = new string[mins.Length];
            for (int i = 0; i < mins.Length; i++) minNames[i] = mins[i] + L.T(" phút", " min");
            var minPanel = ChipHolder(UI.Card, minNames, delegate(int i) { cat.SetBreak(true, mins[i]); },
                delegate { return cfg.BreakOn ? Array.IndexOf(mins, cfg.BreakMin) : -1; }, PageW - UI.D(40), favKey: "breakmin");
            Row(p, ref y, L.T("Mèo nhắc bạn nghỉ mắt", "The cat reminds you to rest"),
                L.T("Làm liền một mạch đủ lâu thì mèo ngáp và nhắc bạn nhìn ra xa 20 giây. Nghỉ quá 3 phút là tự tính lại từ đầu.",
                    "After working this long without a pause, the cat yawns and tells you to look away for 20 seconds. A 3-minute pause resets the timer."),
                MakeToggle(delegate { return cfg.BreakOn; }, delegate(bool on) { cat.SetBreak(on, 0); }), minPanel, minPanel.Height + UI.D(16));

            var fBreak = FoldBegin(p, ref y, "play.break");
            Row(p, ref y, L.T("Lời nhắc của mèo", "Reminder text"),
                L.T("Câu mèo nói khi nhắc nghỉ. Để trống là dùng câu mặc định.", "What the cat says when reminding you. Leave empty for the default."),
                MakeText(UI.D(240), delegate { return cfg.BreakMsg; }, delegate(string s) { cat.SetBreakMsg(s); }, L.T("Nghỉ mắt 20 giây nhé · nhìn ra xa", "Rest your eyes for 20 s · look far away")));
            FoldEnd(p, ref y, fBreak);

            Section(p, ref y, L.T("Dịp lễ", "Holidays"));
            Row(p, ref y, L.T("Đồ theo dịp lễ", "Holiday outfits"),
                L.T("Dịp Tết, Giáng sinh, năm mới, Valentine, Halloween: mèo tự diện đồ (chỉ vào ô phụ kiện đang trống) và chúc mừng bạn.",
                    "For Lunar New Year, Christmas, New Year, Valentine's and Halloween the cat dresses up (only in empty accessory slots) and greets you."),
                MakeToggle(delegate { return cfg.Seasonal; }, delegate(bool on) { cat.SetSeasonal(on); }));
            AddSpacer(p, y);
            return p;
        }

        // ---------- Trang: Hiển thị (mọi thứ về cách mèo hiện trên màn hình) ----------
        Panel BuildWindow()
        {
            int y;
            var p = NewPage(L.T("Hiển thị", "Display"),
                L.T("Mọi thứ về cách mèo hiện trên màn hình: to cỡ nào, đậm hay mờ, nằm ở đâu, những gì hiện quanh mèo (tên phím, combo, tốc độ gõ, nét mặt) và có cho bấm vào hay không.",
                    "Everything about how the cat shows on screen: how big and how see-through, where it sits, what shows around it (key names, combo, typing speed, faces) and whether it can be clicked."), out y);

            Section(p, ref y, L.T("Kích thước & độ đậm", "Size & opacity"));
            SizeRow(p, ref y);
            float[] ops = { 1f, 0.85f, 0.7f, 0.5f, 0.3f };
            Row(p, ref y, L.T("Độ đậm", "Opacity"),
                L.T("Làm nhân vật mờ đi để không che màn hình.", "Fade the character so it doesn't cover your screen."),
                ChipHolder(UI.Card, new[] { "100%", "85%", "70%", "50%", "30%" }, delegate(int i) { cat.SetOpacity(ops[i]); },
                    delegate { for (int k = 0; k < ops.Length; k++) if (Math.Abs(cat.Cfg.Opacity - ops[k]) < 0.01f) return k; return -1; }));

            Section(p, ref y, L.T("Mèo trên màn hình", "Cat on screen"));
            Row(p, ref y, L.T("Hiện mèo trên màn hình", "Show the cat on screen"),
                L.T("Tắt để giấu đi; app vẫn đếm phím. Bật lại ở đây hoặc ở biểu tượng dưới khay.", "Turn off to hide it; keys are still counted. Turn it back on here or from the tray icon."),
                MakeToggle(delegate { return cat.Visible; }, delegate(bool on) { cat.SetCatVisible(on); }));
            Row(p, ref y, L.T("Luôn nằm trên cùng", "Always on top"),
                L.T("Nhân vật nằm trên mọi cửa sổ khác.", "Keep the character above all other windows."),
                MakeToggle(delegate { return cat.Cfg.TopMost; }, delegate(bool on) { cat.SetTopMost(on); }));
            var screens = cat.ScreenNames();
            if (screens.Length > 1)
                Row(p, ref y, L.T("Màn hình", "Display"),
                    L.T("Nhân vật ghim vào màn hình này và tự về đúng chỗ khi bạn cắm / rút màn hình.",
                        "The character stays pinned to this display and returns there when displays are plugged in or out."),
                    ChipHolder(UI.Card, screens, delegate(int i) { cat.MoveToScreen(i); }, delegate { return cat.ScreenIndex(); }));

            // những gì hiện quanh mèo khi bạn gõ
            KeyNameSection(p, ref y);
            ComboSection(p, ref y);
            Section(p, ref y, L.T("Tốc độ gõ", "Typing speed"));
            Row(p, ref y, L.T("Hiện tốc độ gõ (WPM)", "Show typing speed (WPM)"),
                L.T("Số từ mỗi phút hiện cạnh mèo khi bạn gõ. Kỷ lục từng ngày xem ở trang Thống kê.", "Words per minute next to the cat while you type. Daily bests are on the Stats page."),
                MakeToggle(delegate { return cat.Cfg.WpmOn; }, delegate(bool on) { cat.SetWpm(on); }));
            Row(p, ref y, L.T("Luôn hiện tốc độ gõ", "Always show typing speed"),
                L.T("Tắt: chỉ hiện lúc đang gõ. Bật: hiện suốt, nghỉ gõ thì số tụt dần về 0.", "Off: only while typing. On: always shown, dropping to 0 when you stop."),
                MakeToggle(delegate { return cat.Cfg.WpmAlways; }, delegate(bool on) { cat.SetWpmAlways(on); }));
            {
                var wc = cat.Cfg;
                int[] wpmSizes = { 80, 100, 125, 150 };
                var wpmPos = ChipHolder(UI.Card, new[] { L.T("Phải trên bàn phím", "Keyboard right"), L.T("Trái trên bàn phím", "Keyboard left"),
                        L.T("Giữa bàn phím", "Keyboard center"), L.T("Trên đầu mèo", "Above the cat"), L.T("Góc trên cửa sổ", "Window corner") },
                    delegate(int i) { cat.SetWpmPos(Settings.WpmPosIds[i]); }, delegate { return Array.IndexOf(Settings.WpmPosIds, wc.WpmPos); }, LineW);
                var wpmFmt = ChipHolder(UI.Card, new[] { "72 WPM", L.T("72 từ/phút", "72 words/min"), L.T("Chỉ số: 72", "Number: 72"), L.T("72 WPM · kỷ lục", "72 WPM · best") },
                    delegate(int i) { cat.SetWpmFmt(Settings.WpmFmtIds[i]); }, delegate { return Array.IndexOf(Settings.WpmFmtIds, wc.WpmFmt); }, LineW);
                var wpmSize = ChipHolder(UI.Card, new[] { "80%", "100%", "125%", "150%" }, delegate(int i) { cat.SetWpmScale(wpmSizes[i]); },
                    delegate { return Array.IndexOf(wpmSizes, wc.WpmScale); }, LineW);
                var wpmCol = ChipHolder(UI.Card, new[] { L.T("Tự đổi theo tốc độ", "Changes with speed"), L.T("Màu riêng", "Own color") },
                    delegate(int i) { cat.SetWpmColor(i == 0 ? Color.Empty : Gfx.C(wc.WpmCol.Length == 6 ? wc.WpmCol : "9AE6B4")); },
                    delegate { return wc.WpmCol.Length == 6 ? 1 : 0; }, LineW);
                FieldCard(p, ref y,
                    new[] { L.T("Màu riêng", "Own color") },
                    new Control[] { MakeColor(UI.Card, delegate { return wc.WpmCol.Length == 6 ? wc.WpmCol : "9AE6B4"; }, delegate(Color c) { cat.SetWpmColor(c); }) },
                    new[] { L.T("Vị trí", "Position"), L.T("Kiểu chữ", "Text"), L.T("Cỡ chữ", "Text size"), L.T("Màu chữ", "Text color") },
                    new Control[] { wpmPos, wpmFmt, wpmSize, wpmCol });
            }
            ExprSection(p, ref y);

            Section(p, ref y, L.T("Khoá chuột", "Click-through"));
            Row(p, ref y, L.T("Khoá mèo (chuột bấm xuyên qua)", "Lock the cat (clicks pass through)"),
                L.T("Không kéo hay bấm được vào nhân vật nữa; chuột bấm xuống cửa sổ bên dưới. Mở khoá ở đây hoặc chuột phải biểu tượng dưới khay.",
                    "You can't drag or click the character; clicks go to the window below. Unlock here or by right-clicking the tray icon."),
                MakeToggle(delegate { return cat.Cfg.ClickThrough; }, delegate(bool on) { cat.SetClickThrough(on); }));
            Row(p, ref y, L.T("Tự khoá khi chơi game / xem phim toàn màn hình", "Auto-lock over full-screen games / videos"),
                L.T("Khi một cửa sổ toàn màn hình đang mở trên cùng màn hình với mèo, chuột tự bấm xuyên qua mèo để không mở nhầm menu hay kéo nhầm.",
                    "While a full-screen window is open on the cat's display, clicks pass through the cat so you can't open its menu or drag it by mistake."),
                MakeToggle(delegate { return cat.Cfg.AutoLock; }, delegate(bool on) { cat.SetAutoLock(on); }));

            Section(p, ref y, L.T("Pin", "Battery"));
            Row(p, ref y, L.T("Tiết kiệm pin", "Battery saver"),
                L.T("Khi laptop chạy pin: vẽ 30 khung hình/giây thay vì 60, bớt hạt lấp lánh và bụi. Cắm sạc là chạy mượt lại.",
                    "On battery: draws 30 frames per second instead of 60, with fewer sparkles and no dust. Plug in and it's smooth again."),
                MakeToggle(delegate { return cat.Cfg.BatterySaver; }, delegate(bool on) { cat.SetBatterySaver(on); }));
            AddSpacer(p, y);
            return p;
        }

        // ---------- Trang: Chung ----------
        Panel BuildGeneral()
        {
            int y;
            var p = NewPage(L.T("Chung", "General"),
                L.T("Ngôn ngữ, giao diện, khởi động cùng Windows, cập nhật và quyền riêng tư.", "Language, theme, startup, updates and privacy."), out y);

            Section(p, ref y, L.T("Ngôn ngữ & giao diện", "Language & theme"));
            Row(p, ref y, L.T("Ngôn ngữ · Language", "Language · Ngôn ngữ"),
                L.T("Ngôn ngữ của menu, thông báo và cửa sổ này.", "Language of the menu, notifications and this window."),
                ChipHolder(UI.Card, new[] { "Tiếng Việt", "English" }, delegate(int i) { cat.SetLanguage(i == 0 ? "vi" : "en"); }, delegate { return L.En ? 1 : 0; }));
            string[] themes = { "dark", "light", "auto", "web" };
            Row(p, ref y, L.T("Giao diện", "Theme"),
                L.T("Áp dụng cho cửa sổ này và menu chuột phải. \"Theo Windows\" tự đổi khi bạn đổi chế độ màu của Windows.",
                    "Applies to this window and the right-click menu. \"Follow Windows\" switches when you change Windows' color mode."),
                ChipHolder(UI.Card, new[] { L.T("Tối", "Dark"), L.T("Sáng", "Light"), L.T("Theo Windows", "Follow Windows"), L.T("Trang web", "Website") },
                    delegate(int i) { cat.SetUiTheme(themes[i]); }, delegate { return Array.IndexOf(themes, cat.UiTheme); }));

            Section(p, ref y, L.T("Độ mượt", "Smoothness"));
            var fpsNames = new string[CatForm.FpsChoices.Length];
            for (int i = 0; i < fpsNames.Length; i++)
                fpsNames[i] = CatForm.FpsChoices[i] > 0 ? CatForm.FpsChoices[i].ToString()
                    : L.T("Theo màn hình", "Match display") + " (" + cat.MonitorHz() + ")";
            Row(p, ref y, L.T("Khung hình mỗi giây", "Frames per second"),
                L.T("Mặc định 60. Chọn 120/144 hoặc theo màn hình cho màn tần số quét cao: mèo, bàn phím và các khung xem trước trong Cài đặt / Tô màu chuyển động mượt hơn, tốn CPU hơn một chút lúc đang gõ. Lúc rảnh vẫn chỉ vẽ 15 khung/giây; chạy pin có tiết kiệm pin thì 30.",
                    "Default 60. Pick 120/144 or match display on a high refresh rate screen: the cat, keyboard and the previews in Settings / Paint move more smoothly, using a bit more CPU while typing. When idle it still draws 15 frames per second; on battery with battery saver, 30."),
                ChipHolder(UI.Card, fpsNames, delegate(int i) { cat.SetFps(CatForm.FpsChoices[i]); },
                    delegate { return Array.IndexOf(CatForm.FpsChoices, cat.Cfg.Fps); }));
            Row(p, ref y, L.T("Hiện fps & CPU", "Show fps & CPU"),
                L.T("Trên cửa sổ mèo: số khung vẽ mỗi giây, nhịp đồng hồ (Hz) và phần trăm CPU app đang dùng (trên tổng mọi nhân). Lúc rảnh mèo chỉ vẽ 15 khung/giây nên số fps thấp là bình thường.",
                    "On the cat window: frames drawn per second, clock rate (Hz) and how much CPU the app uses (of all cores). When idle the cat only draws 15 frames per second, so a low fps there is normal."),
                MakeToggle(delegate { return cat.Cfg.ShowMeter; }, delegate(bool on) { cat.SetShowMeter(on); }));
            Row(p, ref y, L.T("Chỗ đặt fps & CPU", "fps & CPU position"),
                L.T("Góc trên bên trái cửa sổ mèo, ngay trên mép bàn phím, hoặc tự kéo: bấm giữ đồng hồ trên cửa sổ mèo rồi kéo tới chỗ bạn muốn (kéo xong tự chuyển sang \"Tự kéo\").",
                    "Top-left of the cat window, just above the keyboard, or your own spot: press and drag the meter on the cat window to move it (dragging switches to \"Custom\")."),
                ChipHolder(UI.Card, new[] { L.T("Góc mèo", "Corner"), L.T("Trên bàn phím", "Above keyboard"), L.T("Tự kéo", "Custom") },
                    delegate(int i) { cat.SetMeterPos(Settings.MeterPosIds[i]); },
                    delegate { return Array.IndexOf(Settings.MeterPosIds, cat.Cfg.MeterPos); }));

            Section(p, ref y, L.T("Phím tắt", "Shortcut"));
            var hideKeyNames = (string[])CatForm.HideKeyNames.Clone();
            hideKeyNames[0] = L.T("Tắt", "Off");
            // 5 nút không vừa bên phải tiêu đề: xếp xuống dưới
            var hkPanel = ChipHolder(UI.Card, hideKeyNames, delegate(int i) { cat.SetHideKey(CatForm.HideKeyIds[i]); },
                delegate { return Array.IndexOf(CatForm.HideKeyIds, cat.Cfg.HideKey); }, PageW - UI.D(40));
            Row(p, ref y, L.T("Ẩn / hiện mèo", "Hide / show cat"),
                L.T("Bấm tổ hợp này ở bất kỳ đâu (kể cả trong game) để ẩn mèo, bấm lần nữa để hiện lại. Mèo ẩn vẫn đếm phím. Nếu app khác đã giữ tổ hợp đó thì phím tắt không chạy, hãy chọn tổ hợp khác.",
                    "Press this combo anywhere (even in a game) to hide the cat, press it again to bring it back. A hidden cat still counts keys. If another app already holds the combo the shortcut won't work; pick another one."),
                null, hkPanel, hkPanel.Height + UI.D(16));

            // ----- Phông chữ: cả app, hoặc riêng từng chỗ trên mèo -----
            Section(p, ref y, L.T("Phông chữ", "Fonts"),
                L.T("Chọn phông có trong máy, hoặc bấm \"Nạp file…\" để dùng file .ttf / .otf của bạn. Tên phông trong danh sách được viết bằng chính phông đó.",
                    "Pick a font installed on this PC, or press \"Load file…\" to use your own .ttf / .otf file. Each name in the list is written in its own font."));
            var fontSpecs = AppFonts.All();
            FontRow(p, ref y, "ui", L.T("Cả app", "Whole app"), L.T("Cửa sổ Cài đặt và menu chuột phải. Các chỗ bên dưới để \"Theo phông app\" cũng đổi theo.",
                "The Settings window and the right-click menu. The places below set to \"Same as app\" follow it too."), fontSpecs);
            FontRow(p, ref y, "key", L.T("Tên phím", "Key names"), L.T("Chữ trong ô tên phím hiện khi bạn gõ.", "The text in the key-name caps shown as you type."), fontSpecs);
            FontRow(p, ref y, "combo", L.T("Combo, lời khen, WPM", "Combo, praise, WPM"), L.T("Chữ \"Combo ×N\", câu khen ở các mốc và số từ/phút.",
                "The \"Combo ×N\" counter, the praise at each milestone and the words-per-minute counter."), fontSpecs);
            FontRow(p, ref y, "bubble", L.T("Bong bóng chữ", "Speech bubbles"), L.T("Chữ trong bong bóng trên đầu mèo (tên mèo, lời nhắc).",
                "The text in bubbles above the cat (its name, reminders)."), fontSpecs);

            Row(p, ref y, L.T("Hiện giải thích", "Show explanations"),
                L.T("Tắt: Cài đặt gọn, chỉ có tiêu đề; trỏ vào ⓘ để đọc giải thích. Bật: hiện đủ chữ dưới mỗi mục.",
                    "Off: a tidy Settings with titles only; hover ⓘ to read more. On: full text under every item."),
                MakeToggle(delegate { return cat.Cfg.ShowHelp; }, delegate(bool on) { if (on != cat.Cfg.ShowHelp) { cat.SetShowHelp(on); BeginInvoke((Action)BuildAll); } }));

            // Chọn nút và xếp thứ tự cho menu chuột phải trên mèo
            Section(p, ref y, L.T("Menu chuột phải", "Right-click menu"),
                L.T("Chọn nút nào hiện khi chuột phải vào mèo và xếp thứ tự: kéo thả hoặc bấm ↑ ↓. \"Cài đặt…\" luôn ở đầu, \"Tuỳ chỉnh menu này…\" luôn ở cuối. Kích thước và âm lượng bấm vào mới hiện thanh kéo.",
                    "Pick which buttons show when you right-click the cat and put them in order: drag them or use ↑ ↓. \"Settings…\" is always first and \"Customize this menu…\" always last. Size and volume open a slider when clicked."));
            menuSection = lastSection;
            var orderList = new MenuOrderList(CatForm.MenuOptIds, CatForm.MenuOptName, cat.MenuOptGlyph,
                cat.MenuShown, cat.SetMenuShown, fBody, fSmallBold, PageW) { Location = new Point(X0, y) };
            p.Controls.Add(orderList);
            syncers.Add(delegate { orderList.Invalidate(); });
            foreach (var id in CatForm.MenuOptIds) AddLabel(p, CatForm.MenuOptName(id), fSmall, UI.Sub, 0, 0).Visible = false; // cho ô tìm kiếm
            y += orderList.Height + UI.D(22);

            Section(p, ref y, L.T("Khởi động & quyền", "Startup & permissions"));
            Row(p, ref y, L.T("Khởi động cùng Windows", "Start with Windows"),
                L.T("Tự mở app khi bạn đăng nhập Windows.", "Open the app automatically when you sign in."),
                MakeToggle(delegate { return cat.StartupOn; }, delegate(bool on) { cat.SetStartup(on); }));
            string state = cat.Elevated ? L.T("Hiện đang chạy với quyền Admin.", "Currently running as Admin.")
                                        : L.T("Hiện đang chạy quyền thường.", "Currently running without Admin rights.");
            Row(p, ref y, L.T("Chạy với quyền Admin", "Run as Admin"),
                L.T("Cần khi chơi game chạy quyền Admin, nếu không app không nghe được phím trong game. ", "Needed for games that run as Admin, otherwise the app can't hear keys in them. ") + state,
                MakeToggle(delegate { return cat.AdminOn; }, delegate(bool on) { cat.SetAdmin(on); }));

            Section(p, ref y, L.T("Cập nhật & cài đặt", "Updates & install"));
            var checkNow = new Chip(L.T("Kiểm tra ngay", "Check now"), fBody);
            checkNow.Click += delegate { if (cat.PendingUpdate != null) cat.AskInstall(); else cat.CheckUpdate(true); };
            Row(p, ref y, L.T("Tự kiểm tra bản mới", "Check for updates"),
                L.T("Thỉnh thoảng hỏi GitHub xem có bản mới không, có thì báo để bạn cập nhật bằng một cú bấm. Chỉ hỏi số phiên bản, không gửi gì của bạn.",
                    "Asks GitHub now and then whether a new version is out, and lets you update in one click. Only the version number is fetched; nothing of yours is sent."),
                MakeToggle(delegate { return cat.UpdateCheckOn; }, delegate(bool on) { cat.SetUpdateCheck(on); }));
            Row(p, ref y, L.T("Cập nhật", "Update"),
                L.T("Đang dùng v", "You have v") + Assembly.GetExecutingAssembly().GetName().Version.ToString(3) + ".", checkNow);
            var fUpd = FoldBegin(p, ref y, "gen.update");
            bool inst = Installer.IsInstalled;
            var instChip = new Chip(inst ? L.T("Gỡ cài đặt…", "Uninstall…") : L.T("Cài vào máy", "Install"), fBody);
            instChip.Click += delegate
            {
                try { Process.Start(new ProcessStartInfo(Application.ExecutablePath, inst ? "--uninstall" : "--install") { UseShellExecute = true }); } catch { }
            };
            Row(p, ref y, inst ? L.T("Đã cài vào máy", "Installed") : L.T("Cài vào máy", "Install on this PC"),
                inst ? L.T("Có trong Start Menu và Settings › Apps. Bấm để gỡ khỏi máy.", "Listed in the Start Menu and Settings › Apps. Click to remove it.")
                     : L.T("Đang chạy bản portable. Cài vào máy để có lối tắt trong Start Menu và gỡ được trong Settings › Apps.",
                           "You're running the portable copy. Install it to get a Start Menu shortcut and uninstall from Settings › Apps."),
                instChip);
            var notesChip = new Chip(L.T("Xem", "View"), fBody);
            notesChip.Click += delegate { cat.ShowNotesHistory(); };
            Row(p, ref y, L.T("Ghi chú cập nhật", "Release notes"),
                L.T("Xem từng phiên bản đã thêm gì, từ v1.5.0 tới giờ.", "See what each version added, from v1.5.0 until now."), notesChip);
            var again = new Chip(L.T("Mở lại", "Open"), fBody);
            again.Click += delegate { cat.OpenWelcome(); };
            Row(p, ref y, L.T("Màn hình chào mừng", "Welcome screen"),
                L.T("Các bước chỉnh nhanh lúc mới cài: chọn mèo, bàn phím, kiểu chơi.", "The quick setup shown after install: cat, keyboard, play style."), again);
            FoldEnd(p, ref y, fUpd);

            Section(p, ref y, L.T("Thông báo", "Notifications"),
                L.T("Chọn những thông báo mèo được hiện ở góc màn hình. Báo lỗi khi bạn vừa bấm gì đó thì vẫn luôn hiện.",
                    "Choose which notifications the cat may show in the corner of the screen. Errors about something you just did always show."));
            Row(p, ref y, L.T("Hiện thông báo", "Show notifications"),
                L.T("Tắt: mèo không hiện thông báo nào ở góc màn hình.", "Off: the cat shows no notifications in the corner of the screen."),
                MakeToggle(delegate { return cat.Cfg.Notify; }, delegate(bool on) { cat.SetNotify(on); }));
            var fNote = FoldBegin(p, ref y, "gen.notify");
            {
                var ids = CatForm.NotifyIds;
                var nNames = new string[ids.Length]; var nTips = new string[ids.Length];
                var nGets = new Func<bool>[ids.Length]; var nSets = new Action<bool>[ids.Length];
                string[] nGlyph = { "\uE896", "\uE734", "\uE7B3", "\uE735", "\uEB51", "\uEA18", "\uE82F" };
                for (int i = 0; i < ids.Length; i++)
                {
                    string id = ids[i];
                    nNames[i] = CatForm.NotifyName(id); nTips[i] = CatForm.NotifyTip(id);
                    nGets[i] = delegate { return cat.Cfg.Notify && cat.NotifyTypeOn(id); };
                    nSets[i] = delegate(bool on) { cat.SetNotifyType(id, on); };
                }
                ToggleGrid(p, ref y, nNames, nGlyph, nTips, nGets, nSets);
            }
            var testChip = new Chip(L.T("Xem thử", "Try it"), fBody);
            testChip.Click += delegate { cat.TestNotify(); };
            Row(p, ref y, L.T("Thông báo thử", "Test notification"),
                L.T("Hiện một thông báo mẫu để xem nó trông thế nào.", "Shows a sample notification so you can see how it looks."), testChip);
            FoldEnd(p, ref y, fNote);

            // ----- Nâng cao: nhật ký lỗi, sao lưu, nơi lưu dữ liệu (ít khi cần nên gập sẵn) -----
            Section(p, ref y, L.T("Nâng cao", "Advanced"),
                L.T("Nhật ký lỗi (lưu trên máy, không gửi đi đâu), sao lưu cài đặt ra file và thư mục dữ liệu " + Settings.DataFolder + ".",
                    "Error log (kept on this PC, never sent anywhere), settings backup and the " + Settings.DataFolder + " data folder."));
            var fAdv = FoldBegin(p, ref y, "gen.advanced");
            {
                DateTime lastErr;
                int nErr = ErrorLog.Count(out lastErr);
                string errDesc = nErr == 0 ? L.T("Chưa có lỗi nào được ghi lại.", "No errors logged.")
                    : L.T(nErr + " lỗi, gần nhất lúc " + lastErr.ToString("HH:mm dd/MM/yyyy") + ". Chỉ có loại lỗi và phiên bản app/Windows, không có phím bạn gõ.",
                          nErr + " error(s), the latest at " + lastErr.ToString("HH:mm, MMM d yyyy") + ". Only the error and app/Windows versions, never the keys you type.");
                var copyChip = new Chip(L.T("Sao chép", "Copy"), fBody);
                copyChip.Click += delegate
                {
                    try { Clipboard.SetText(ErrorLog.Report()); copyChip.Text = L.T("Đã chép ✓", "Copied ✓"); copyChip.Invalidate(); } catch { }
                };
                var openChip = new Chip(L.T("Mở file", "Open file"), fBody);
                openChip.Click += delegate
                {
                    try
                    {
                        if (System.IO.File.Exists(ErrorLog.FilePath)) Process.Start("notepad.exe", "\"" + ErrorLog.FilePath + "\"");
                        else MessageBox.Show(this, L.T("Chưa có lỗi nào được ghi lại.", "No errors logged."), Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    catch { }
                };
                var chips = new Panel { BackColor = UI.Card, Size = new Size(copyChip.Width + openChip.Width + UI.D(8), copyChip.Height) };
                openChip.Location = new Point(0, 0); copyChip.Location = new Point(openChip.Width + UI.D(8), 0);
                chips.Controls.Add(openChip); chips.Controls.Add(copyChip);
                // số lỗi ngay trên tiêu đề, khỏi phải bật "Hiện giải thích" mới thấy
                string errTitle = nErr == 0 ? L.T("Nhật ký lỗi · không có lỗi", "Error log · no errors") : L.T("Nhật ký lỗi · " + nErr + " lỗi", "Error log · " + nErr + (nErr == 1 ? " error" : " errors"));
                Row(p, ref y, errTitle, errDesc, chips);
            }

            var expChip = new Chip(L.T("Xuất ra file…", "Export to file…"), fBody);
            expChip.Click += delegate { ExportSettings(); };
            Row(p, ref y, L.T("Xuất cài đặt", "Export settings"),
                L.T("Lưu mèo, bàn phím, màu, hiệu ứng, âm thanh… ra một file .txt. Không kèm số phím, thành tựu.", "Saves cat, keyboard, colors, effects, sounds… to a .txt file. Key counts and achievements stay out."), expChip);
            var impChip = new Chip(L.T("Nhập từ file…", "Import from file…"), fBody);
            impChip.Click += delegate { ImportSettings(); };
            Row(p, ref y, L.T("Nhập cài đặt", "Import settings"),
                L.T("Đọc file đã xuất, áp dụng rồi mở lại app. Số phím, thành tựu và vị trí mèo của máy này giữ nguyên.", "Reads an exported file, applies it and restarts the app. This PC's key counts, achievements and cat position stay."), impChip);
            var dirChip = new Chip(L.T("Mở thư mục", "Open folder"), fBody);
            dirChip.Click += delegate { try { System.IO.Directory.CreateDirectory(Settings.Dir); Process.Start("explorer.exe", "\"" + Settings.Dir + "\""); } catch { } };
            forceDesc = true;
            Row(p, ref y, L.T("Nơi lưu dữ liệu", "Data folder"), Settings.Dir, dirChip);
            forceDesc = false;
            FoldEnd(p, ref y, fAdv);

            Section(p, ref y, L.T("Quyền riêng tư & giới thiệu", "Privacy & about"));
            var openDir = new Chip(L.T("Mở thư mục dữ liệu", "Open data folder"), fBody);
            openDir.Click += delegate
            {
                try { System.IO.Directory.CreateDirectory(Settings.Dir); Process.Start("explorer.exe", "\"" + Settings.Dir + "\""); } catch { }
            };
            Row(p, ref y, L.T("Quyền riêng tư", "Privacy"),
                L.T("App không ghi lại, không lưu và không gửi đi phím nào bạn gõ. App chỉ lưu tổng số lần bấm mỗi ngày, trên máy bạn.",
                    "The app never records, stores or sends the keys you type. It only keeps a daily total of key presses, on your PC."),
                openDir);
            var gh = new Chip("GitHub", fBody);
            gh.Click += delegate { try { Process.Start(CatForm.RepoUrl); } catch { } };
            Row(p, ref y, L.T("Giới thiệu", "About"),
                L.T("Mèo Gõ Phím v" + Assembly.GetExecutingAssembly().GetName().Version.ToString(3) + ", do " + CatForm.Author + " làm. Mã nguồn mở (giấy phép MIT) trên GitHub; dùng lại thì nhớ ghi nguồn nhé.",
                    "Typing Cat v" + Assembly.GetExecutingAssembly().GetName().Version.ToString(3) + ", made by " + CatForm.Author + ". Open source (MIT license) on GitHub; please credit the author if you reuse it."),
                gh);
            AddSpacer(p, y);
            return p;
        }

        // ---------- Trang: Thống kê ----------
        Panel BuildStats()
        {
            int y;
            var p = NewPage(L.T("Thống kê & thành tựu", "Stats & achievements"),
                L.T("Số phím mỗi ngày, tốc độ gõ, mục tiêu và thành tựu. Chỉ lưu con số, không lưu nội dung gõ.", "Keys per day, typing speed, goals and achievements. Only numbers are kept, never what you type."), out y);

            int gap = UI.D(12), cw = (PageW - 3 * gap) / 4, ch = UI.D(84);
            stToday = StatCard(p, X0, y, cw, ch, L.T("Hôm nay", "Today"));
            stTotal = StatCard(p, X0 + (cw + gap), y, cw, ch, L.T("Tổng cộng", "All time"));
            stAvg = StatCard(p, X0 + 2 * (cw + gap), y, cw, ch, L.T("Trung bình / ngày", "Daily average"));
            stBest = StatCard(p, X0 + 3 * (cw + gap), y, cw, ch, L.T("Kỷ lục", "Best day"));
            stBestCap = (Label)stBest.Tag;
            y += ch + UI.D(18);

            ChipRow(p, X0, y, new[] { L.T("7 ngày", "7 days"), L.T("30 ngày", "30 days"), L.T("90 ngày", "90 days") },
                delegate(int i) { range = i == 0 ? 7 : (i == 1 ? 30 : 90); Sync(); },
                delegate { return range == 7 ? 0 : (range == 30 ? 1 : 2); });
            y += UI.D(32) + UI.D(12);

            chart = new DayChart { Bounds = new Rectangle(X0, y, PageW, UI.D(170)), AxisFont = fSmall, TipFont = fBodyBold };
            p.Controls.Add(chart);
            y += chart.Height + UI.D(20);

            var goalNames = new string[CatForm.GoalPresets.Length];
            for (int i = 0; i < goalNames.Length; i++) goalNames[i] = CatForm.GoalPresets[i] == 0 ? L.T("Tắt", "Off") : L.N(CatForm.GoalPresets[i]);
            var goalPanel = ChipHolder(UI.Card, goalNames, delegate(int i) { cat.SetGoal(CatForm.GoalPresets[i]); },
                delegate { return Array.IndexOf(CatForm.GoalPresets, cat.Cfg.Goal); }, PageW - UI.D(40), favKey: "goal");
            // tự đặt số phím bất kỳ (0 = tắt), ngoài các mức có sẵn
            var goalBox = new Panel { BackColor = UI.Card };
            var goalNum = new NumericUpDown
            {
                Minimum = 0, Maximum = 1000000, Increment = 100, ThousandsSeparator = true, Width = UI.D(104), Font = fBody,
                BackColor = UI.Field, ForeColor = UI.Text, BorderStyle = BorderStyle.FixedSingle, TextAlign = HorizontalAlignment.Center
            };
            goalBox.Controls.Add(goalNum);
            var goalUnit = AddLabel(goalBox, L.T("phím", "keys"), fBody, UI.Sub, goalNum.Width + UI.D(8), 0);
            goalUnit.Top = (goalNum.Height - goalUnit.Height) / 2;
            goalBox.Size = new Size(goalUnit.Right + UI.D(2), goalNum.Height);
            bool goalSyncing = false;
            goalNum.ValueChanged += delegate { if (!goalSyncing) cat.SetGoal((int)goalNum.Value); };
            syncers.Add(delegate
            {
                decimal v = Math.Min(goalNum.Maximum, Math.Max(0, cat.Cfg.Goal));
                if (goalNum.Value != v) { goalSyncing = true; goalNum.Value = v; goalSyncing = false; }
            });
            Row(p, ref y, L.T("Mục tiêu mỗi ngày", "Daily goal"),
                L.T("Gõ đủ số phím này trong ngày thì mèo ăn mừng. Chọn mức có sẵn hoặc tự gõ số bất kỳ (0 = tắt). Tiến độ hiện ở dòng đầu menu chuột phải.",
                    "Type this many keys in a day and the cat celebrates. Pick a preset or type any number (0 = off). Progress shows at the top of the right-click menu."),
                goalBox, goalPanel, goalPanel.Height + UI.D(16));
            Func<string> wpmText = delegate
            {
                int today = cat.WpmBestOn(UI.Key(DateTime.Today));
                return L.T("Hiện số từ/phút cạnh bàn phím khi bạn gõ liền tay (5 phím chữ = 1 từ).\n", "Shows words per minute next to the keyboard while you type (5 letters = 1 word).\n") +
                    L.T("Hôm nay nhanh nhất: " + (today > 0 ? today + " WPM" : "–") + "  ·  Kỷ lục: " + (cat.Cfg.WpmBest > 0 ? cat.Cfg.WpmBest + " WPM" : "–"),
                        "Today's best: " + (today > 0 ? today + " WPM" : "–") + "  ·  All-time best: " + (cat.Cfg.WpmBest > 0 ? cat.Cfg.WpmBest + " WPM" : "–"));
            };
            forceDesc = true;
            var wpmRow = Row(p, ref y, L.T("Tốc độ gõ (WPM)", "Typing speed (WPM)"), wpmText(),
                MakeToggle(delegate { return cat.Cfg.WpmOn; }, delegate(bool on) { cat.SetWpm(on); }));
            forceDesc = false;
            Label wpmDesc = null;
            foreach (Control c in wpmRow.Controls) { var l = c as Label; if (l != null && l.Font == fSmall) wpmDesc = l; }
            Action wpmSync = delegate { if (wpmDesc != null) wpmDesc.Text = wpmText(); };
            syncers.Add(wpmSync); statsLive.Add(wpmSync);

            // ----- Thành tựu -----
            Section(p, ref y, L.T("Thành tựu", "Achievements"),
                L.T("Mở dần khi bạn gõ phím, chơi với mèo và dùng app thêm ngày. Đã đạt là giữ mãi. Vài thành tựu tặng phụ kiện hoặc trang phục mới cho mèo. Lỡ một ngày thì tự dùng một lần bảo vệ chuỗi; mỗi thành tựu mới hồi lại một lần. Mốc ngày tính theo tổng số ngày nên đứt chuỗi cũng không mất quà.",
                    "They unlock bit by bit as you type, play with the cat and use the app on more days. They're yours forever. Some give the cat a new accessory or outfit. A missed day uses a streak save, and every new achievement gives one back. Day goals count total days, so a broken streak never loses a reward."));
            // chuỗi ngày: tổng số ngày (cộng dồn), chuỗi hiện tại / cao nhất, số lần bảo vệ chuỗi
            Func<string> streakText = delegate
            {
                var c = cat.Cfg;
                return L.T("Chuỗi " + c.Streak + " ngày · cao nhất " + c.BestStreak + " · tổng " + c.DaysUsed + " ngày · bảo vệ chuỗi còn " + c.Freezes + "/" + DayStreak.MaxFreeze,
                           "Streak " + c.Streak + " · best " + c.BestStreak + " · " + c.DaysUsed + " days in total · streak saves " + c.Freezes + "/" + DayStreak.MaxFreeze);
            };
            forceDesc = true;
            var streakRow = Row(p, ref y, L.T("Chuỗi ngày dùng app", "Daily streak"), streakText(), null);
            forceDesc = false;
            Label streakDesc = null;
            foreach (Control c in streakRow.Controls) { var l = c as Label; if (l != null && l.Font == fSmall) streakDesc = l; }
            Action streakSync = delegate { if (streakDesc != null && streakDesc.Text != streakText()) streakDesc.Text = streakText(); };
            syncers.Add(streakSync); statsLive.Add(streakSync);
            int agap = UI.D(12), aw = (PageW - agap) / 2, ah = UI.D(96);
            var achTiles = new List<AchTile>();
            for (int i = 0; i < CatForm.Achs.Length; i++)
            {
                var t = new AchTile(fBodyBold, fSmall, aw, ah) { Location = new Point(X0 + (i % 2) * (aw + agap), y + (i / 2) * (ah + agap)) };
                p.Controls.Add(t); achTiles.Add(t);
            }
            y += ((CatForm.Achs.Length + 1) / 2) * (ah + agap) + UI.D(8);
            Action achSync = delegate
            {
                for (int i = 0; i < achTiles.Count; i++)
                {
                    var a = CatForm.Achs[i]; var t = achTiles[i];
                    long have = cat.AchProgress(a.Id);
                    bool done = cat.HasAch(a.Id);
                    string prog = done ? L.T("Đã đạt", "Done") : L.N(Math.Min(have, a.Need)) + " / " + L.N(a.Need);
                    string rew = a.Reward.Length > 0 ? (done ? L.T("Quà: ", "Reward: ") + CatAcc.Name(a.Reward) + L.T(" · đã mở khoá", " · unlocked")
                                                             : L.T("Quà: ", "Reward: ") + CatAcc.Name(a.Reward)) : "";
                    float k = done ? 1 : Math.Min(1f, have / (float)a.Need);
                    if (t.Title != a.Name || t.Prog != prog || t.Done != done || t.Reward != rew || Math.Abs(t.K - k) > 0.001f)
                    {
                        t.Title = a.Name; t.How = a.How; t.Prog = prog; t.Done = done; t.Reward = rew; t.K = k;
                        t.Invalidate();
                    }
                }
            };
            syncers.Add(achSync); statsLive.Add(achSync);

            // ----- Lưu & chia sẻ -----
            Section(p, ref y, L.T("Lưu & chia sẻ", "Save & share"));
            var week = new Chip(L.T("Lưu ảnh…", "Save image…"), fBody);
            week.Click += delegate { cat.ExportWeekCard(this); };
            Row(p, ref y, L.T("Thẻ tổng kết tuần", "Weekly summary card"),
                L.T("Ảnh PNG 7 ngày qua: tổng phím, ngày nhiều nhất, tốc độ nhanh nhất, kèm hình mèo của bạn. Chỉ có con số, không có nội dung gõ.",
                    "A PNG of the last 7 days: total keys, best day and top speed, with your cat. Numbers only, never what you typed."), week);
            var csv = new Chip(L.T("Xuất CSV…", "Export CSV…"), fBody);
            csv.Click += delegate { cat.ExportCsv(this); };
            Row(p, ref y, L.T("Xuất thống kê", "Export statistics"),
                L.T("Lưu số phím từng ngày ra file CSV, mở bằng Excel hoặc Google Sheets.", "Save your daily key counts to a CSV file for Excel or Google Sheets."), csv);

            Section(p, ref y, L.T("Chi tiết từng ngày", "Day by day"));
            list = new ListView
            {
                Bounds = new Rectangle(X0, y, PageW, UI.D(320)),
                View = View.Details, FullRowSelect = true, HeaderStyle = ColumnHeaderStyle.Nonclickable, BorderStyle = BorderStyle.None,
                BackColor = UI.Card, ForeColor = UI.Text, Font = fBody, OwnerDraw = true, MultiSelect = false,
                SmallImageList = new ImageList { ImageSize = new Size(1, UI.D(30)) }
            };
            int lw = list.Width - SystemInformation.VerticalScrollBarWidth - 2;
            list.Columns.Add(L.T("Ngày", "Date"), (int)(lw * 0.44f));
            list.Columns.Add(L.T("Số phím", "Keys"), (int)(lw * 0.2f), HorizontalAlignment.Right);
            list.Columns.Add("", lw - (int)(lw * 0.44f) - (int)(lw * 0.2f));
            typeof(Control).GetProperty("DoubleBuffered", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(list, true, null);
            list.HandleCreated += delegate
            {
                try
                {
                    SetWindowTheme(list.Handle, ScrollTheme, null);                                          // thanh cuộn theo giao diện
                    SetWindowTheme(SendMessage(list.Handle, 0x101F /*LVM_GETHEADER*/, IntPtr.Zero, IntPtr.Zero), UI.Light ? "ItemsView" : "DarkMode_ItemsView", null);
                }
                catch { }
            };
            list.DrawColumnHeader += delegate(object s, DrawListViewColumnHeaderEventArgs e)
            {
                using (var b = new SolidBrush(UI.Side)) e.Graphics.FillRectangle(b, e.Bounds);
                var r = new Rectangle(e.Bounds.X + UI.D(12), e.Bounds.Y, e.Bounds.Width - UI.D(24), e.Bounds.Height);
                TextRenderer.DrawText(e.Graphics, e.Header.Text, fSmallBold, r, UI.Sub, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix |
                    (e.ColumnIndex == 1 ? TextFormatFlags.Right : TextFormatFlags.Left));
            };
            list.DrawItem += delegate { };
            list.DrawSubItem += delegate(object s, DrawListViewSubItemEventArgs e)
            {
                var g = e.Graphics;
                bool today = e.Item.Name == UI.Key(DateTime.Today);
                Color bg = e.Item.Selected ? UI.CardHi : (e.ItemIndex % 2 == 0 ? UI.Card : UI.CardAlt);
                using (var b = new SolidBrush(bg)) g.FillRectangle(b, e.Bounds);
                if (e.ColumnIndex == 2)
                {
                    int v = (int)e.Item.Tag;
                    float k = listMax > 0 ? v / (float)listMax : 0;
                    float w = (e.Bounds.Width - UI.D(28)) * k;
                    if (w >= 1)
                    {
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        float h = UI.D(8), y0 = e.Bounds.Y + (e.Bounds.Height - h) / 2;
                        using (var b = new SolidBrush(today ? UI.Accent : UI.Bar)) using (var path = Gfx.RR(e.Bounds.X + UI.D(14), y0, Math.Max(h, w), h, h / 2)) g.FillPath(b, path);
                    }
                    return;
                }
                var r = new Rectangle(e.Bounds.X + UI.D(12), e.Bounds.Y, e.Bounds.Width - UI.D(24), e.Bounds.Height);
                TextRenderer.DrawText(g, e.SubItem.Text, today ? fBodyBold : fBody, r, today ? UI.Text : (e.ColumnIndex == 0 ? UI.Text : UI.Sub),
                    TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix |
                    (e.ColumnIndex == 1 ? TextFormatFlags.Right : TextFormatFlags.Left));
            };
            p.Controls.Add(list);
            AddSpacer(p, y + list.Height);
            return p;
        }

        // Thẻ số liệu; nhãn phụ cất trong Tag của nhãn số
        Label StatCard(Panel p, int x, int y, int w, int h, string caption)
        {
            var card = new CardPanel { Bounds = new Rectangle(x, y, w, h) };
            p.Controls.Add(card);
            var val = AddLabel(card, "0", fBig, UI.Text, UI.D(16), UI.D(12));
            val.AutoSize = false;
            val.AutoEllipsis = true;
            val.Size = new Size(w - UI.D(24), UI.D(36));
            var cap = AddLabel(card, caption, fSmall, UI.Sub, UI.D(18), UI.D(52));
            cap.AutoSize = false;
            cap.AutoEllipsis = true;
            cap.Size = new Size(w - UI.D(24), UI.D(20));
            val.Tag = cap;
            return val;
        }

        // Khoảng trống cuối trang để thanh cuộn chừa lề dưới
        void AddSpacer(Panel p, int y) { p.Controls.Add(new Panel { Bounds = new Rectangle(X0, y, 1, UI.D(24)), BackColor = p.BackColor }); }

        // ---------- Số liệu thống kê ----------
        void RefreshStats(bool full)
        {
            if (stToday == null || stToday.IsDisposed) return;
            var counts = cat.DailyCounts();
            DateTime today = DateTime.Today;
            string tk = UI.Key(today);
            int todayN; counts.TryGetValue(tk, out todayN);
            string key = tk + "|" + todayN + "|" + range + "|" + counts.Count;
            if (!full && key == statsKey) return;
            statsKey = key;

            long total = 0; int days = 0, best = 0; string bestKey = "";
            foreach (var kv in counts)
            {
                if (kv.Value <= 0) continue;
                total += kv.Value; days++;
                if (kv.Value > best || (kv.Value == best && string.CompareOrdinal(kv.Key, bestKey) > 0)) { best = kv.Value; bestKey = kv.Key; }
            }
            stToday.Text = L.N(todayN);
            stTotal.Text = L.N(total);
            stAvg.Text = L.N(days > 0 ? (long)Math.Round(total / (double)days) : 0);
            stBest.Text = L.N(best);
            DateTime bd;
            stBestCap.Text = L.T("Kỷ lục", "Best day") +
                (DateTime.TryParseExact(bestKey, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out bd) ? " · " + UI.Short(bd) : "");

            var pts = new List<KeyValuePair<DateTime, int>>();
            for (int i = range - 1; i >= 0; i--)
            {
                var d = today.AddDays(-i);
                int v; counts.TryGetValue(UI.Key(d), out v);
                pts.Add(new KeyValuePair<DateTime, int>(d, v));
            }
            chart.SetData(pts);

            // danh sách: mọi ngày có số liệu, mới nhất ở trên, luôn có dòng hôm nay
            var keys = new List<string>();
            foreach (var kv in counts) if (kv.Value > 0) keys.Add(kv.Key);
            if (!keys.Contains(tk)) keys.Add(tk);
            keys.Sort(StringComparer.Ordinal);
            keys.Reverse();
            int max = 1;
            foreach (var k in keys) { int v; counts.TryGetValue(k, out v); max = Math.Max(max, v); }

            if (!full && keys.Count == listCount && list.Items.Count > 0 && list.Items[0].Name == tk && max == listMax)
            {
                // chỉ số của hôm nay thay đổi: sửa đúng dòng đầu
                list.Items[0].SubItems[1].Text = L.N(todayN);
                list.Items[0].Tag = todayN;
                list.Invalidate(list.Items[0].Bounds);
                return;
            }
            listMax = max;
            listCount = keys.Count;
            list.BeginUpdate();
            list.Items.Clear();
            foreach (var k in keys)
            {
                DateTime d;
                if (!DateTime.TryParseExact(k, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d)) continue;
                int v; counts.TryGetValue(k, out v);
                string name = UI.Long(d) + (k == tk ? "  ·  " + L.T("hôm nay", "today") : "");
                var it = new ListViewItem(name) { Name = k, Tag = v };
                it.SubItems.Add(L.N(v));
                it.SubItems.Add("");
                list.Items.Add(it);
            }
            list.EndUpdate();
        }
    }
}
