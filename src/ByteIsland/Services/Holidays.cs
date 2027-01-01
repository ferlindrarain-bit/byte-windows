using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ByteIsland.Services;

/// <summary>
/// Hari libur nasional Indonesia yang bisa dihitung di komputer, tanpa internet.
/// Tanggal tetap (Tahun Baru, Hari Buruh, Pancasila, Kemerdekaan, Natal) pasti.
/// Hari raya Islam memakai kalender Umm al-Qura, Imlek memakai kalender Tionghoa, dan
/// Paskah dihitung dengan rumus gereja, jadi bisa berbeda satu hari dari keputusan pemerintah.
/// Nyepi dan Waisak tidak bisa dihitung dengan pasti, jadi tidak dimasukkan.
/// </summary>
public static class Holidays
{
    public sealed record Day(DateTime Date, string Name, bool Estimated);

    private static readonly Dictionary<int, List<Day>> _cache = new();

    public static IReadOnlyList<Day> For(int year)
    {
        lock (_cache)
        {
            if (_cache.TryGetValue(year, out var c)) return c;
            var list = new List<Day>
            {
                new(new DateTime(year, 1, 1), L.T("Tahun Baru", "New Year's Day"), false),
                new(new DateTime(year, 5, 1), L.T("Hari Buruh", "Labour Day"), false),
                new(new DateTime(year, 6, 1), L.T("Hari Lahir Pancasila", "Pancasila Day"), false),
                new(new DateTime(year, 8, 17), L.T("Hari Kemerdekaan", "Independence Day"), false),
                new(new DateTime(year, 12, 25), L.T("Hari Natal", "Christmas Day"), false),
            };
            // Paskah (rumus Meeus): Jumat Agung dan Kenaikan Isa Almasih.
            var easter = Easter(year);
            list.Add(new(easter.AddDays(-2), L.T("Jumat Agung", "Good Friday"), false));
            list.Add(new(easter.AddDays(39), L.T("Kenaikan Isa Almasih", "Ascension Day"), false));
            // Imlek.
            try
            {
                var cn = new ChineseLunisolarCalendar();
                var d = cn.ToDateTime(year, 1, 1, 0, 0, 0, 0);
                if (d.Year == year) list.Add(new(d, L.T("Tahun Baru Imlek", "Lunar New Year"), true));
            }
            catch { }
            // Hari raya Islam yang jatuh di tahun ini.
            try
            {
                var h = new UmAlQuraCalendar();
                int hy = h.GetYear(new DateTime(year, 1, 1));
                foreach (int y in new[] { hy, hy + 1 })
                {
                    void Add(int month, int day, string id, string en)
                    {
                        try
                        {
                            var d = h.ToDateTime(y, month, day, 0, 0, 0, 0);
                            if (d.Year == year) list.Add(new(d, L.T(id, en), true));
                        }
                        catch { }
                    }
                    Add(7, 27, "Isra Mikraj", "Isra Mi'raj");
                    Add(10, 1, "Idulfitri", "Eid al-Fitr");
                    Add(10, 2, "Idulfitri (hari kedua)", "Eid al-Fitr (day 2)");
                    Add(12, 10, "Iduladha", "Eid al-Adha");
                    Add(1, 1, "Tahun Baru Islam", "Islamic New Year");
                    Add(3, 12, "Maulid Nabi", "Prophet's Birthday");
                }
            }
            catch { }
            list = list.OrderBy(x => x.Date).ToList();
            _cache[year] = list;
            return list;
        }
    }

    public static Day? On(DateTime date) => For(date.Year).FirstOrDefault(x => x.Date == date.Date);

    /// <summary>Hari libur berikutnya mulai hari ini.</summary>
    public static Day? Next(DateTime from)
    {
        var d = For(from.Year).FirstOrDefault(x => x.Date >= from.Date);
        return d ?? For(from.Year + 1).FirstOrDefault();
    }

    /// <summary>Awal Ramadan berikutnya (1 Ramadan), menurut Umm al-Qura.</summary>
    public static DateTime? NextRamadan(DateTime from)
    {
        try
        {
            var h = new UmAlQuraCalendar();
            int hy = h.GetYear(from);
            for (int y = hy; y <= hy + 1; y++)
            {
                var d = h.ToDateTime(y, 9, 1, 0, 0, 0, 0);
                if (d.Date >= from.Date) return d.Date;
            }
        }
        catch { }
        return null;
    }

    public static DateTime Easter(int y)
    {
        int a = y % 19, b = y / 100, c = y % 100, d = b / 4, e = b % 4, f = (b + 8) / 25, g = (b - f + 1) / 3;
        int h = (19 * a + b - d - g + 15) % 30, i = c / 4, k = c % 4, l = (32 + 2 * e + 2 * i - h - k) % 7;
        int m = (a + 11 * h + 22 * l) / 451, month = (h + l - 7 * m + 114) / 31, day = (h + l - 7 * m + 114) % 31 + 1;
        return new DateTime(y, month, day);
    }

    /// <summary>Minggu ke berapa dalam tahun (ISO 8601).</summary>
    public static int Week(DateTime d) => ISOWeek.GetWeekOfYear(d);

    /// <summary>Fase bulan 0..1 (0 = bulan baru, 0,5 = purnama), hitungan sederhana.</summary>
    public static double MoonPhase(DateTime d)
    {
        var known = new DateTime(2000, 1, 6, 18, 14, 0, DateTimeKind.Utc);
        double days = (d.ToUniversalTime() - known).TotalDays;
        double p = days / 29.530588853 % 1;
        return p < 0 ? p + 1 : p;
    }

    public static string MoonName(double p) => p switch
    {
        < 0.03 or >= 0.97 => L.T("Bulan baru", "New moon"),
        < 0.22 => L.T("Sabit awal", "Waxing crescent"),
        < 0.28 => L.T("Kuartal awal", "First quarter"),
        < 0.47 => L.T("Cembung awal", "Waxing gibbous"),
        < 0.53 => L.T("Purnama", "Full moon"),
        < 0.72 => L.T("Cembung akhir", "Waning gibbous"),
        < 0.78 => L.T("Kuartal akhir", "Last quarter"),
        _ => L.T("Sabit akhir", "Waning crescent"),
    };
}
