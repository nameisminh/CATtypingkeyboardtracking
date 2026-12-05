// Ngày dùng app: tổng số ngày (cộng dồn, không bao giờ mất) và chuỗi ngày liên tục.
// Có sẵn 5 lần bảo vệ chuỗi: lỡ vài ngày thì tự dùng để giữ chuỗi; mỗi thành tựu mới mở hồi lại 1 lần (tối đa 5).
// Hết lượt bảo vệ mà vẫn lỡ thì chuỗi đếm lại từ đầu, chuỗi cao nhất vẫn giữ. Phần thưởng tính theo tổng số ngày nên không mất.
using System;
using System.Collections.Generic;
using System.Globalization;

namespace MeoGoPhim
{
    static class DayStreak
    {
        public const int MaxFreeze = 5;
        public const int Same = -1, Kept = 0, Broken = -2;   // kết quả Mark; > 0: số lần bảo vệ vừa dùng

        static bool Parse(string s, out DateTime d)
        {
            return DateTime.TryParseExact(s ?? "", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d);
        }

        // Ghi nhận hôm nay là một ngày dùng app
        public static int Mark(Settings s, DateTime day)
        {
            day = day.Date;
            string key = day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            if (s.LastDay == key) return Same;
            DateTime last;
            int res = Kept;
            if (!Parse(s.LastDay, out last)) s.Streak = 1;
            else
            {
                if (day < last) return Same;                       // đồng hồ máy bị chỉnh lùi: bỏ qua
                int gap = (int)(day - last).TotalDays - 1;          // số ngày bị lỡ
                if (gap <= 0) s.Streak++;
                else if (gap <= s.Freezes) { s.Freezes -= gap; s.Streak++; res = gap; }
                else { s.Streak = 1; res = Broken; }
            }
            s.DaysUsed++;
            if (s.Streak > s.BestStreak) s.BestStreak = s.Streak;
            s.LastDay = key;
            return res;
        }

        // Lần đầu có tính năng này (người đã cài từ trước): gom mọi ngày có dấu vết dùng app —
        // ngày có gõ phím (history.txt), ngày có tốc độ gõ (WpmHist), ngày có dòng trong log.txt — rồi tính tổng ngày và chuỗi.
        public static void Backfill(Settings s, Dictionary<string, int> history, DateTime today)
        {
            if (s.LastDay.Length > 0) return;
            var set = new HashSet<DateTime>();
            DateTime d;
            foreach (var kv in history) if (kv.Value > 0 && Parse(kv.Key, out d)) set.Add(d);
            foreach (var part in (s.WpmHist ?? "").Split(';'))
            {
                int i = part.IndexOf(':');
                if (i > 0 && Parse(part.Substring(0, i).Trim(), out d)) set.Add(d);
            }
            try
            {
                if (System.IO.File.Exists(ErrorLog.FilePath))
                    foreach (var line in System.IO.File.ReadAllLines(ErrorLog.FilePath))
                        if (line.StartsWith("=== ") && line.Length >= 14 && Parse(line.Substring(4, 10), out d)) set.Add(d);
            }
            catch { }
            var days = new List<DateTime>();
            foreach (var x in set) if (x < today.Date) days.Add(x);
            if (days.Count == 0) return;
            days.Sort();
            int run = 0, best = 0;
            for (int i = 0; i < days.Count; i++)
            {
                run = i > 0 && (days[i] - days[i - 1]).TotalDays == 1 ? run + 1 : 1;
                if (run > best) best = run;
            }
            s.DaysUsed = days.Count;
            s.Streak = run;
            s.BestStreak = Math.Max(s.BestStreak, best);
            s.LastDay = days[days.Count - 1].ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        // Thành tựu mới: hồi lại một lần bảo vệ
        public static void Refill(Settings s) { if (s.Freezes < MaxFreeze) s.Freezes++; }
    }
}
