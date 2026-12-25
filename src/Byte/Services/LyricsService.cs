using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace ByteIsland.Services;

public sealed class LyricLine
{
    public TimeSpan Time { get; init; }
    public string Text { get; init; } = "";
}

public sealed class Lyrics
{
    public IReadOnlyList<LyricLine> Synced { get; init; } = Array.Empty<LyricLine>();
    public string Plain { get; init; } = "";
    public bool Instrumental { get; init; }
    public bool HasSynced => Synced.Count > 0;
    public bool IsEmpty => !HasSynced && string.IsNullOrWhiteSpace(Plain) && !Instrumental;

    /// <summary>Indeks baris yang sedang dinyanyikan, atau -1 sebelum baris pertama.</summary>
    public int IndexAt(TimeSpan pos)
    {
        // Tampilkan sedikit lebih awal supaya terasa pas dengan suara.
        var t = pos + TimeSpan.FromMilliseconds(250);
        int lo = 0, hi = Synced.Count - 1, ans = -1;
        while (lo <= hi)
        {
            int mid = (lo + hi) / 2;
            if (Synced[mid].Time <= t) { ans = mid; lo = mid + 1; } else hi = mid - 1;
        }
        return ans;
    }

    public static Lyrics ParseLrc(string? lrc, string? plain, bool instrumental)
    {
        var lines = new List<LyricLine>();
        if (!string.IsNullOrWhiteSpace(lrc))
        {
            var rx = new Regex(@"\[(\d{1,3}):(\d{1,2}(?:[.:]\d{1,3})?)\]");
            foreach (var raw in lrc.Split('\n'))
            {
                var matches = rx.Matches(raw);
                if (matches.Count == 0) continue;
                var text = rx.Replace(raw, "").Trim();
                foreach (Match m in matches)
                {
                    int min = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
                    double sec = double.Parse(m.Groups[2].Value.Replace(':', '.'), CultureInfo.InvariantCulture);
                    lines.Add(new LyricLine { Time = TimeSpan.FromSeconds(min * 60 + sec), Text = text });
                }
            }
            lines.Sort((a, b) => a.Time.CompareTo(b.Time));
        }
        return new Lyrics { Synced = lines, Plain = plain?.Trim() ?? "", Instrumental = instrumental };
    }
}

/// <summary>
/// Mencari lirik dari LRCLIB (lrclib.net), layanan lirik gratis tanpa akun.
/// Yang dikirim hanya judul, artis, album dan durasi lagu.
/// </summary>
public static class LyricsService
{
    private static readonly HttpClient Http = CreateClient();
    private static readonly ConcurrentDictionary<string, Task<Lyrics?>> Cache = new();

    private static HttpClient CreateClient()
    {
        var c = new HttpClient { Timeout = TimeSpan.FromSeconds(10), BaseAddress = new Uri("https://lrclib.net/") };
        c.DefaultRequestHeaders.UserAgent.ParseAdd("Byte-Island/1.0 (Windows desktop app)");
        return c;
    }

    public static Task<Lyrics?> GetAsync(string title, string artist, string album, TimeSpan duration)
    {
        var (t, a) = Clean(title, artist);
        var key = (t + "|" + a).ToLowerInvariant();
        var task = Cache.GetOrAdd(key, _ => FromDiskOrFetchAsync(key, t, a, album, duration));
        // Kalau gagal karena jaringan, jangan disimpan permanen.
        task.ContinueWith(x => { if (x.IsFaulted || x.Result == null) Cache.TryRemove(key, out _); },
            TaskScheduler.Default);
        return task;
    }

    // ---------------- Lirik tersimpan di komputer ----------------
    // Lirik lagu yang pernah diputar disimpan di folder Byte, jadi tetap muncul tanpa internet.
    // Lagu tanpa lirik diingat 7 hari supaya tidak dicari berulang-ulang.
    private static string DiskFolder => System.IO.Path.Combine(ByteIsland.Settings.Folder, "lyrics");

    private sealed class Stored
    {
        public List<double> T { get; set; } = new();
        public List<string> L { get; set; } = new();
        public string P { get; set; } = "";
        public bool I { get; set; }
        public bool None { get; set; }
        public DateTime Saved { get; set; }
    }

    private static string DiskPath(string key)
    {
        var hash = Convert.ToHexString(System.Security.Cryptography.SHA1.HashData(System.Text.Encoding.UTF8.GetBytes(key)))[..20];
        return System.IO.Path.Combine(DiskFolder, hash + ".json");
    }

    private static async Task<Lyrics?> FromDiskOrFetchAsync(string key, string t, string a, string album, TimeSpan duration)
    {
        var path = DiskPath(key);
        try
        {
            if (System.IO.File.Exists(path))
            {
                var st = JsonSerializer.Deserialize<Stored>(await System.IO.File.ReadAllTextAsync(path));
                if (st != null && !(st.None && (DateTime.Now - st.Saved).TotalDays > 7))
                {
                    if (st.None) return Empty;
                    var lines = new List<LyricLine>();
                    for (int i = 0; i < Math.Min(st.T.Count, st.L.Count); i++) lines.Add(new LyricLine { Time = TimeSpan.FromSeconds(st.T[i]), Text = st.L[i] });
                    return new Lyrics { Synced = lines, Plain = st.P, Instrumental = st.I };
                }
            }
        }
        catch { }
        var got = await FetchAsync(t, a, album, duration);
        if (got != null) _ = Task.Run(() => SaveToDisk(path, got));
        return got;
    }

    private static void SaveToDisk(string path, Lyrics l)
    {
        try
        {
            System.IO.Directory.CreateDirectory(DiskFolder);
            var st = new Stored
            {
                T = l.Synced.Select(x => x.Time.TotalSeconds).ToList(), L = l.Synced.Select(x => x.Text).ToList(),
                P = l.Plain, I = l.Instrumental, None = l.IsEmpty, Saved = DateTime.Now,
            };
            System.IO.File.WriteAllText(path, JsonSerializer.Serialize(st));
            // Paling banyak 800 lagu; yang paling lama dibuang.
            var files = new System.IO.DirectoryInfo(DiskFolder).GetFiles("*.json");
            if (files.Length > 800)
                foreach (var f in files.OrderBy(f => f.LastWriteTimeUtc).Take(files.Length - 800)) f.Delete();
        }
        catch { }
    }

    /// <summary>Bersihkan judul seperti "Artis - Judul (Official Video)" dari YouTube.</summary>
    public static (string title, string artist) Clean(string title, string artist)
    {
        string t = title ?? "", a = artist ?? "";
        t = Regex.Replace(t, @"\s*[\(\[][^\)\]]*\b(official|video|lyrics?|lirik|audio|visualizer|mv|hd|4k|live)\b[^\)\]]*[\)\]]", "",
            RegexOptions.IgnoreCase).Trim();
        a = Regex.Replace(a, @"\s*-\s*Topic$", "", RegexOptions.IgnoreCase).Trim();
        a = Regex.Replace(a, @"VEVO$", "", RegexOptions.IgnoreCase).Trim();
        int dash = t.IndexOf(" - ", StringComparison.Ordinal);
        if (dash > 0 && (string.IsNullOrEmpty(a) || t[..dash].Trim().Equals(a, StringComparison.OrdinalIgnoreCase)
                         || a.Contains(t[..dash].Trim(), StringComparison.OrdinalIgnoreCase)))
        {
            a = t[..dash].Trim();
            t = t[(dash + 3)..].Trim();
        }
        t = Regex.Replace(t, @"\s*[\|｜].*$", "").Trim();
        return (t, a);
    }

    private static async Task<Lyrics?> FetchAsync(string title, string artist, string album, TimeSpan duration)
    {
        if (string.IsNullOrWhiteSpace(title)) return null;
        try
        {
            // 1. Cocok persis (paling akurat).
            if (!string.IsNullOrWhiteSpace(artist))
            {
                var q = $"api/get?track_name={Uri.EscapeDataString(title)}&artist_name={Uri.EscapeDataString(artist)}";
                if (!string.IsNullOrWhiteSpace(album)) q += $"&album_name={Uri.EscapeDataString(album)}";
                if (duration.TotalSeconds > 1) q += $"&duration={(int)Math.Round(duration.TotalSeconds)}";
                using var r = await Http.GetAsync(q);
                if (r.IsSuccessStatusCode)
                {
                    using var doc = JsonDocument.Parse(await r.Content.ReadAsStringAsync());
                    var l = FromJson(doc.RootElement);
                    if (l != null && !l.IsEmpty) return l;
                }
            }

            // 2. Cari, lalu pilih yang durasinya paling dekat dan punya lirik tersinkron.
            var sq = $"api/search?track_name={Uri.EscapeDataString(title)}";
            if (!string.IsNullOrWhiteSpace(artist)) sq += $"&artist_name={Uri.EscapeDataString(artist)}";
            using var sr = await Http.GetAsync(sq);
            if (!sr.IsSuccessStatusCode) return sr.StatusCode == HttpStatusCode.NotFound ? Empty : null;
            using var sdoc = JsonDocument.Parse(await sr.Content.ReadAsStringAsync());
            if (sdoc.RootElement.ValueKind != JsonValueKind.Array) return Empty;
            var items = sdoc.RootElement.EnumerateArray().ToList();
            double Dist(JsonElement e) =>
                duration.TotalSeconds > 1 && e.TryGetProperty("duration", out var d) && d.ValueKind == JsonValueKind.Number
                    ? Math.Abs(d.GetDouble() - duration.TotalSeconds) : 0;
            var best = items
                .Select(e => (e, l: FromJson(e)))
                .Where(x => x.l != null && !x.l.IsEmpty && Dist(x.e) < 15)
                .OrderByDescending(x => x.l!.HasSynced)
                .ThenBy(x => Dist(x.e))
                .Select(x => x.l)
                .FirstOrDefault();
            return best ?? Empty;
        }
        catch
        {
            return null; // jaringan bermasalah: coba lagi lain kali
        }
    }

    private static readonly Lyrics Empty = new();

    private static Lyrics? FromJson(JsonElement e)
    {
        if (e.ValueKind != JsonValueKind.Object) return null;
        string? S(string n) => e.TryGetProperty(n, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
        bool instr = e.TryGetProperty("instrumental", out var i) && i.ValueKind == JsonValueKind.True;
        return Lyrics.ParseLrc(S("syncedLyrics"), S("plainLyrics"), instr);
    }
}
