using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace ByteIsland.Services;

public enum WeatherKind { Clear, PartCloud, Cloud, Fog, Drizzle, Rain, Snow, Storm }

/// <summary>Cuaca saat ini di kota yang dipilih.</summary>
public sealed record WeatherNow(double Temp, double Max, double Min, WeatherKind Kind, bool IsDay, DateTime At, int RainChance = 0);

/// <summary>Satu kota hasil pencarian.</summary>
public sealed record WeatherPlace(string Name, double Lat, double Lon);

/// <summary>
/// Mengambil cuaca dari Open-Meteo (gratis, tanpa akun). Yang dikirim hanya nama kota saat mencari,
/// dan koordinat kota itu saat mengambil cuaca. Tidak ada data lain tentang pemakai.
/// </summary>
public static class WeatherService
{
    private const string GeoApi = "https://geocoding-api.open-meteo.com/v1/search";
    private const string ForecastApi = "https://api.open-meteo.com/v1/forecast";

    private static HttpClient Http()
    {
        var h = new HttpClient { Timeout = TimeSpan.FromSeconds(12) };
        h.DefaultRequestHeaders.UserAgent.ParseAdd("Byte-weather");
        return h;
    }

    /// <summary>Cari kota. Mengembalikan daftar kosong kalau tidak ketemu, null kalau gagal tersambung.</summary>
    public static async Task<List<WeatherPlace>?> SearchAsync(string query, bool english)
    {
        query = query.Trim();
        if (query.Length < 2) return new List<WeatherPlace>();
        try
        {
            using var http = Http();
            var url = $"{GeoApi}?name={Uri.EscapeDataString(query)}&count=5&language={(english ? "en" : "id")}&format=json";
            using var resp = await http.GetAsync(url);
            if (!resp.IsSuccessStatusCode) return null;
            return ParsePlaces(await resp.Content.ReadAsStringAsync());
        }
        catch { return null; }
    }

    public static List<WeatherPlace> ParsePlaces(string json)
    {
        var list = new List<WeatherPlace>();
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("results", out var res) || res.ValueKind != JsonValueKind.Array) return list;
        foreach (var r in res.EnumerateArray())
        {
            if (!r.TryGetProperty("latitude", out var la) || !r.TryGetProperty("longitude", out var lo)) continue;
            string name = Str(r, "name");
            if (name.Length == 0) continue;
            string admin = Str(r, "admin1"), country = Str(r, "country");
            var parts = new List<string> { name };
            if (admin.Length > 0 && admin != name) parts.Add(admin);
            if (country.Length > 0) parts.Add(country);
            list.Add(new WeatherPlace(string.Join(", ", parts), la.GetDouble(), lo.GetDouble()));
        }
        return list;
    }

    private static string Str(JsonElement e, string key) =>
        e.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String ? (v.GetString() ?? "").Trim() : "";

    /// <summary>Ambil cuaca saat ini. Null kalau gagal.</summary>
    public static async Task<WeatherNow?> CurrentAsync(double lat, double lon, bool fahrenheit)
    {
        try
        {
            using var http = Http();
            var ci = CultureInfo.InvariantCulture;
            var url = $"{ForecastApi}?latitude={lat.ToString("0.####", ci)}&longitude={lon.ToString("0.####", ci)}" +
                      "&current=temperature_2m,weather_code,is_day&daily=temperature_2m_max,temperature_2m_min" +
                      "&hourly=precipitation_probability&forecast_hours=3" +
                      $"&forecast_days=1&timezone=auto&temperature_unit={(fahrenheit ? "fahrenheit" : "celsius")}";
            using var resp = await http.GetAsync(url);
            if (!resp.IsSuccessStatusCode) return null;
            return ParseCurrent(await resp.Content.ReadAsStringAsync());
        }
        catch { return null; }
    }

    public static WeatherNow? ParseCurrent(string json)
    {
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("current", out var cur)) return null;
        if (!cur.TryGetProperty("temperature_2m", out var t) || t.ValueKind != JsonValueKind.Number) return null;
        int code = cur.TryGetProperty("weather_code", out var c) && c.ValueKind == JsonValueKind.Number ? c.GetInt32() : 0;
        bool day = !cur.TryGetProperty("is_day", out var d) || d.ValueKind != JsonValueKind.Number || d.GetInt32() == 1;
        double temp = t.GetDouble(), max = temp, min = temp;
        if (doc.RootElement.TryGetProperty("daily", out var daily))
        {
            if (daily.TryGetProperty("temperature_2m_max", out var mx) && mx.ValueKind == JsonValueKind.Array && mx.GetArrayLength() > 0 && mx[0].ValueKind == JsonValueKind.Number) max = mx[0].GetDouble();
            if (daily.TryGetProperty("temperature_2m_min", out var mn) && mn.ValueKind == JsonValueKind.Array && mn.GetArrayLength() > 0 && mn[0].ValueKind == JsonValueKind.Number) min = mn[0].GetDouble();
        }
        // Kemungkinan hujan terbesar dalam dua jam ke depan.
        int rain = 0;
        if (doc.RootElement.TryGetProperty("hourly", out var hourly) && hourly.TryGetProperty("precipitation_probability", out var pp)
            && pp.ValueKind == JsonValueKind.Array)
        {
            int i = 0;
            foreach (var v in pp.EnumerateArray())
            {
                if (i++ >= 3) break;
                if (v.ValueKind == JsonValueKind.Number) rain = Math.Max(rain, (int)Math.Round(v.GetDouble()));
            }
        }
        return new WeatherNow(temp, max, min, KindOf(code), day, DateTime.Now, Math.Clamp(rain, 0, 100));
    }

    /// <summary>Kode cuaca WMO ke jenis cuaca.</summary>
    public static WeatherKind KindOf(int code) => code switch
    {
        0 => WeatherKind.Clear,
        1 or 2 => WeatherKind.PartCloud,
        3 => WeatherKind.Cloud,
        45 or 48 => WeatherKind.Fog,
        >= 51 and <= 57 => WeatherKind.Drizzle,
        >= 61 and <= 67 or >= 80 and <= 82 => WeatherKind.Rain,
        >= 71 and <= 77 or 85 or 86 => WeatherKind.Snow,
        >= 95 and <= 99 => WeatherKind.Storm,
        _ => WeatherKind.Cloud,
    };

    public static string Label(WeatherKind k, bool day) => k switch
    {
        WeatherKind.Clear => day ? L.T("Cerah", "Sunny") : L.T("Cerah", "Clear"),
        WeatherKind.PartCloud => L.T("Cerah berawan", "Partly cloudy"),
        WeatherKind.Cloud => L.T("Berawan", "Cloudy"),
        WeatherKind.Fog => L.T("Berkabut", "Foggy"),
        WeatherKind.Drizzle => L.T("Gerimis", "Drizzle"),
        WeatherKind.Rain => L.T("Hujan", "Rain"),
        WeatherKind.Snow => L.T("Salju", "Snow"),
        WeatherKind.Storm => L.T("Badai petir", "Thunderstorm"),
        _ => "",
    };
}
