using System;

namespace ByteIsland.Services;

/// <summary>Satu waktu sholat atau waktu matahari, dalam jam setempat.</summary>
public sealed record PrayerTime(string Key, DateTime At);

/// <summary>
/// Menghitung waktu sholat dan waktu matahari terbit/terbenam dari koordinat kota, tanpa internet.
/// Memakai cara hitung Kemenag RI: Subuh 20°, Isya 18°, Asar mazhab Syafi'i, dan ihtiyat 2 menit.
/// </summary>
public static class PrayerTimes
{
    public static readonly string[] Keys = { "fajr", "sunrise", "dhuhr", "asr", "maghrib", "isha" };

    /// <summary>Nama waktu salat pada tanggal tertentu: Zuhur di hari Jumat disebut Jumat.</summary>
    public static string NameOn(string key, DateTime date) =>
        key == "dhuhr" && date.DayOfWeek == DayOfWeek.Friday ? L.T("Jumat", "Jumu'ah") : Name(key);

    public static string Name(string key) => key switch
    {
        "fajr" => L.T("Subuh", "Fajr"),
        "sunrise" => L.T("Terbit", "Sunrise"),
        "dhuhr" => L.T("Zuhur", "Dhuhr"),
        "asr" => L.T("Asar", "Asr"),
        "maghrib" => L.T("Magrib", "Maghrib"),
        "isha" => L.T("Isya", "Isha"),
        _ => key,
    };

    /// <summary>Waktu-waktu pada tanggal itu, urut dari Subuh sampai Isya.</summary>
    public static PrayerTime[] For(DateTime date, double lat, double lon, double? tzHours = null)
    {
        date = date.Date;
        double tz = tzHours ?? TimeZoneInfo.Local.GetUtcOffset(date).TotalHours;
        double jd = Julian(date.Year, date.Month, date.Day) - lon / (15.0 * 24.0);

        double Mid(double t)
        {
            var (_, eqt) = Sun(jd + t);
            return FixHour(12 - eqt);
        }
        double Angle(double angle, double t, bool ccw)
        {
            var (decl, _) = Sun(jd + t);
            double noon = Mid(t);
            double x = (-Sin(angle) - Sin(decl) * Sin(lat)) / (Cos(decl) * Cos(lat));
            double tt = ArcCos(Math.Clamp(x, -1, 1)) / 15.0;
            return noon + (ccw ? -tt : tt);
        }
        double Asr(double t)
        {
            var (decl, _) = Sun(jd + t);
            double a = -ArcCot(1 + Tan(Math.Abs(lat - decl)));
            return Angle(a, t, false);
        }

        // Tebakan awal dalam bagian hari, lalu satu putaran perbaikan seperti cara hitung yang umum dipakai.
        double[] g = { 5, 6, 12, 13, 18, 18 };
        for (int i = 0; i < g.Length; i++) g[i] /= 24.0;
        double fajr = Angle(20, g[0], true);
        double rise = Angle(0.833, g[1], true);
        double dhuhr = Mid(g[2]);
        double asr = Asr(g[3]);
        double set = Angle(0.833, g[4], false);
        double isha = Angle(18, g[5], false);
        double[] h = { fajr, rise, dhuhr, asr, set, isha };
        // Ihtiyat Kemenag: 2 menit lebih lambat, kecuali terbit yang 2 menit lebih awal.
        double[] ihtiyat = { 2, -2, 2, 2, 2, 2 };
        var res = new PrayerTime[6];
        for (int i = 0; i < 6; i++)
        {
            double local = h[i] + tz - lon / 15.0 + ihtiyat[i] / 60.0;
            if (double.IsNaN(local)) local = 0;
            local = (local % 24 + 24) % 24;
            var at = date.AddMinutes(Math.Round(local * 60));
            res[i] = new PrayerTime(Keys[i], at);
        }
        return res;
    }

    /// <summary>Waktu sholat berikutnya (tanpa terbit), bisa jatuh besok pagi.</summary>
    public static PrayerTime? Next(DateTime now, double lat, double lon)
    {
        foreach (var p in For(now, lat, lon))
            if (p.Key != "sunrise" && p.At > now) return p;
        foreach (var p in For(now.AddDays(1), lat, lon))
            if (p.Key != "sunrise") return p;
        return null;
    }

    private static (double Decl, double EqT) Sun(double jd)
    {
        double d = jd - 2451545.0;
        double g = FixAngle(357.529 + 0.98560028 * d);
        double q = FixAngle(280.459 + 0.98564736 * d);
        double l = FixAngle(q + 1.915 * Sin(g) + 0.020 * Sin(2 * g));
        double e = 23.439 - 0.00000036 * d;
        double ra = ArcTan2(Cos(e) * Sin(l), Cos(l)) / 15.0;
        double eqt = q / 15.0 - FixHour(ra);
        double decl = ArcSin(Sin(e) * Sin(l));
        return (decl, eqt);
    }

    private static double Julian(int y, int m, int d)
    {
        if (m <= 2) { y -= 1; m += 12; }
        double a = Math.Floor(y / 100.0);
        double b = 2 - a + Math.Floor(a / 4.0);
        return Math.Floor(365.25 * (y + 4716)) + Math.Floor(30.6001 * (m + 1)) + d + b - 1524.5;
    }

    private static double Rad(double d) => d * Math.PI / 180.0;
    private static double Deg(double r) => r * 180.0 / Math.PI;
    private static double Sin(double d) => Math.Sin(Rad(d));
    private static double Cos(double d) => Math.Cos(Rad(d));
    private static double Tan(double d) => Math.Tan(Rad(d));
    private static double ArcSin(double x) => Deg(Math.Asin(x));
    private static double ArcCos(double x) => Deg(Math.Acos(x));
    private static double ArcTan2(double y, double x) => Deg(Math.Atan2(y, x));
    private static double ArcCot(double x) => Deg(Math.Atan(1 / x));
    private static double FixAngle(double a) => a - 360.0 * Math.Floor(a / 360.0);
    private static double FixHour(double a) => a - 24.0 * Math.Floor(a / 24.0);
}
