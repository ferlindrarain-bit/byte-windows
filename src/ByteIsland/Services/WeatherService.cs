using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace ByteIsland.Services;

public enum WeatherKind { Clear, PartCloud, Cloud, Fog, Drizzle, Rain, Snow, Storm }

/// <summary>Cuaca saat ini di kota yang dipilih.</summary>
public sealed record WeatherNow(double Temp, double Max, double Min, WeatherKind Kind, bool IsDay, DateTime At, int RainChance = 0,
                                IReadOnlyList<HourForecast>? Hours = null)
{
    /// <summary>Suhu yang terasa, kelembapan (%), angin (km/j atau mph), dan indeks UV. NaN atau -1 kalau tidak ada.</summary>
    public double Feels { get; init; } = double.NaN;
    public int Humidity { get; init; } = -1;
    public double Wind { get; init; } = double.NaN;
    public double Uv { get; init; } = double.NaN;
    public double UvMax { get; init; } = double.NaN;
    /// <summary>Tiga hari ke depan (besok dan seterusnya). Kosong kalau tidak ada.</summary>
    public IReadOnlyList<DayForecast> Days { get; init; } = Array.Empty<DayForecast>();
    /// <summary>Indeks kualitas udara (US AQI), -1 kalau tidak ada.</summary>
    public int Aqi { get; init; } = -1;
}

/// <summary>Perkiraan satu hari: suhu tertinggi, terendah, dan cuacanya.</summary>
public sealed record DayForecast(DateTime Date, double Max, double Min, WeatherKind Kind, int Rain);

/// <summary>Perkiraan cuaca untuk satu jam ke depan (jam setempat kota itu).</summary>
public sealed record HourForecast(DateTime Time, double Temp, WeatherKind Kind, bool IsDay);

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
        h.DefaultRequestHeaders.UserAgent.ParseAdd("ByteIsland-weather");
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
                      "&current=temperature_2m,weather_code,is_day,apparent_temperature,relative_humidity_2m,wind_speed_10m,uv_index&daily=temperature_2m_max,temperature_2m_min,uv_index_max,weather_code,precipitation_probability_max" +
                      "&hourly=precipitation_probability,temperature_2m,weather_code,is_day&forecast_hours=7" +
                      $"&forecast_days=4&timezone=auto&temperature_unit={(fahrenheit ? "fahrenheit" : "celsius")}&wind_speed_unit={(fahrenheit ? "mph" : "kmh")}";
            using var resp = await http.GetAsync(url);
            if (!resp.IsSuccessStatusCode) return null;
            var text = await resp.Content.ReadAsStringAsync();
            var w = ParseCurrent(text);
            if (w != null) SaveCache(CacheKey(lat, lon, fahrenheit), text);
            return w;
        }
        catch { return null; }
    }

    // ---------------- Cuaca terakhir disimpan, supaya langsung tampil saat Byte dibuka ----------------
    private sealed class CacheFile { public string Key { get; set; } = ""; public DateTime At { get; set; } public string Json { get; set; } = ""; }
    private static string CachePath => System.IO.Path.Combine(ByteIsland.Settings.Folder, "weather-cache.json");
    private static string CacheKey(double lat, double lon, bool f) => string.Create(CultureInfo.InvariantCulture, $"{lat:0.###},{lon:0.###},{f}");

    private static void SaveCache(string key, string json)
    {
        try
        {
            System.IO.Directory.CreateDirectory(ByteIsland.Settings.Folder);
            System.IO.File.WriteAllText(CachePath, JsonSerializer.Serialize(new CacheFile { Key = key, At = DateTime.Now, Json = json }));
        }
        catch { }
    }

    /// <summary>Cuaca yang tersimpan untuk kota ini, kalau umurnya kurang dari 3 jam.</summary>
    public static WeatherNow? Cached(double lat, double lon, bool fahrenheit)
    {
        try
        {
            if (!System.IO.File.Exists(CachePath)) return null;
            var c = JsonSerializer.Deserialize<CacheFile>(System.IO.File.ReadAllText(CachePath));
            if (c == null || c.Key != CacheKey(lat, lon, fahrenheit) || (DateTime.Now - c.At).TotalHours > 3) return null;
            return ParseCurrent(c.Json) is { } w ? w with { At = c.At } : null;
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
        // Perkiraan per jam: jam berikutnya sampai lima jam ke depan.
        var hours = new List<HourForecast>();
        if (doc.RootElement.TryGetProperty("hourly", out var hr)
            && hr.TryGetProperty("time", out var times) && times.ValueKind == JsonValueKind.Array
            && hr.TryGetProperty("temperature_2m", out var temps) && temps.ValueKind == JsonValueKind.Array)
        {
            hr.TryGetProperty("weather_code", out var codes);
            hr.TryGetProperty("is_day", out var days);
            int n = Math.Min(times.GetArrayLength(), temps.GetArrayLength());
            for (int i = 1; i < n && hours.Count < 5; i++)
            {
                if (times[i].ValueKind != JsonValueKind.String || temps[i].ValueKind != JsonValueKind.Number) continue;
                if (!DateTime.TryParse(times[i].GetString(), CultureInfo.InvariantCulture, DateTimeStyles.None, out var tm)) continue;
                int hc = codes.ValueKind == JsonValueKind.Array && i < codes.GetArrayLength() && codes[i].ValueKind == JsonValueKind.Number ? codes[i].GetInt32() : code;
                bool hd = !(days.ValueKind == JsonValueKind.Array && i < days.GetArrayLength() && days[i].ValueKind == JsonValueKind.Number) || days[i].GetInt32() == 1;
                hours.Add(new HourForecast(tm, temps[i].GetDouble(), KindOf(hc), hd));
            }
        }
        double Num(JsonElement e, string key) => e.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDouble() : double.NaN;
        double uvMax = double.NaN;
        if (doc.RootElement.TryGetProperty("daily", out var dly) && dly.TryGetProperty("uv_index_max", out var um)
            && um.ValueKind == JsonValueKind.Array && um.GetArrayLength() > 0 && um[0].ValueKind == JsonValueKind.Number) uvMax = um[0].GetDouble();
        double hum = Num(cur, "relative_humidity_2m");
        // Tiga hari ke depan.
        var dayList = new List<DayForecast>();
        if (doc.RootElement.TryGetProperty("daily", out var dd) && dd.TryGetProperty("time", out var dts) && dts.ValueKind == JsonValueKind.Array
            && dd.TryGetProperty("temperature_2m_max", out var dmx) && dd.TryGetProperty("temperature_2m_min", out var dmn)
            && dmx.ValueKind == JsonValueKind.Array && dmn.ValueKind == JsonValueKind.Array)
        {
            dd.TryGetProperty("weather_code", out var dcode);
            dd.TryGetProperty("precipitation_probability_max", out var dpp);
            for (int i = 1; i < dts.GetArrayLength() && dayList.Count < 3; i++)
            {
                if (i >= dmx.GetArrayLength() || i >= dmn.GetArrayLength() || dmx[i].ValueKind != JsonValueKind.Number || dmn[i].ValueKind != JsonValueKind.Number) continue;
                if (dts[i].ValueKind != JsonValueKind.String || !DateTime.TryParse(dts[i].GetString(), CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt)) continue;
                int dc = dcode.ValueKind == JsonValueKind.Array && i < dcode.GetArrayLength() && dcode[i].ValueKind == JsonValueKind.Number ? dcode[i].GetInt32() : code;
                int dr = dpp.ValueKind == JsonValueKind.Array && i < dpp.GetArrayLength() && dpp[i].ValueKind == JsonValueKind.Number ? (int)Math.Round(dpp[i].GetDouble()) : 0;
                dayList.Add(new DayForecast(dt.Date, dmx[i].GetDouble(), dmn[i].GetDouble(), KindOf(dc), Math.Clamp(dr, 0, 100)));
            }
        }
        return new WeatherNow(temp, max, min, KindOf(code), day, DateTime.Now, Math.Clamp(rain, 0, 100), hours.Count > 0 ? hours : null)
        {
            Feels = Num(cur, "apparent_temperature"),
            Humidity = double.IsNaN(hum) ? -1 : (int)Math.Round(hum),
            Wind = Num(cur, "wind_speed_10m"),
            Uv = Num(cur, "uv_index"),
            UvMax = uvMax,
            Days = dayList,
        };
    }

    private const string AirApi = "https://air-quality-api.open-meteo.com/v1/air-quality";

    /// <summary>Kualitas udara (US AQI) di koordinat kota. Hanya koordinat kota yang dikirim. -1 kalau gagal.</summary>
    public static async Task<int> AqiAsync(double lat, double lon)
    {
        try
        {
            using var http = Http();
            var ci = CultureInfo.InvariantCulture;
            using var resp = await http.GetAsync($"{AirApi}?latitude={lat.ToString("0.####", ci)}&longitude={lon.ToString("0.####", ci)}&current=us_aqi");
            if (!resp.IsSuccessStatusCode) return -1;
            using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
            return doc.RootElement.TryGetProperty("current", out var c) && c.TryGetProperty("us_aqi", out var a) && a.ValueKind == JsonValueKind.Number
                ? (int)Math.Round(a.GetDouble()) : -1;
        }
        catch { return -1; }
    }

    public static string AqiLabel(int aqi) => aqi switch
    {
        < 0 => "",
        <= 50 => L.T("baik", "good"),
        <= 100 => L.T("sedang", "moderate"),
        <= 150 => L.T("kurang sehat", "unhealthy for some"),
        <= 200 => L.T("tidak sehat", "unhealthy"),
        <= 300 => L.T("sangat tidak sehat", "very unhealthy"),
        _ => L.T("berbahaya", "hazardous"),
    };

    /// <summary>Cuaca contoh untuk pratinjau dan rekaman (tanpa internet).</summary>
    public static WeatherNow Demo(WeatherKind kind = WeatherKind.PartCloud)
    {
        var h = DateTime.Today.AddHours(DateTime.Now.Hour);
        bool D(int i) { var hh = (h.Hour + i) % 24; return hh >= 6 && hh < 18; }
        var hours = new List<HourForecast>
        {
            new(h.AddHours(1), 29, WeatherKind.PartCloud, D(1)), new(h.AddHours(2), 30, WeatherKind.Cloud, D(2)),
            new(h.AddHours(3), 27, WeatherKind.Rain, D(3)), new(h.AddHours(4), 26, WeatherKind.Drizzle, D(4)),
            new(h.AddHours(5), 25, WeatherKind.Cloud, D(5)),
        };
        var days = new[]
        {
            new DayForecast(DateTime.Today.AddDays(1), 31, 24, WeatherKind.Rain, 70),
            new DayForecast(DateTime.Today.AddDays(2), 32, 24, WeatherKind.PartCloud, 30),
            new DayForecast(DateTime.Today.AddDays(3), 33, 25, WeatherKind.Clear, 10),
        };
        return new WeatherNow(28, 31, 24, kind, true, DateTime.Now, 0, hours) { Feels = 31, Humidity = 78, Wind = 9, Uv = 6, UvMax = 9, Days = days, Aqi = 62 };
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
