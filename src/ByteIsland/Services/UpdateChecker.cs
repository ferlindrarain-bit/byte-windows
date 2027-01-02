using System;
using System.Diagnostics;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace ByteIsland.Services;

/// <summary>
/// Memeriksa apakah ada versi Byte yang lebih baru di halaman rilis GitHub.
/// Hanya nomor versi yang diambil; tidak ada data pengguna yang dikirim.
/// </summary>
public static class UpdateChecker
{
    public const string Current = "7.0.0";
    public const string ReleasesPage = "https://github.com/ferlindrarain-bit/ByteIsland/releases/latest";
    private const string Api = "https://api.github.com/repos/ferlindrarain-bit/ByteIsland/releases/latest";
    private const string RepoPrefix = "https://github.com/ferlindrarain-bit/ByteIsland/";

    public sealed record Result(bool Ok, bool Newer, string Latest, string Url, string? ZipUrl = null, string? Sha256 = null, string? Notes = null);
    /// <summary>Alamat unduhan file rilis Byte. Hanya file dari rilis repositori Byte sendiri yang dipakai.</summary>
    public const string DownloadPrefix = "https://github.com/ferlindrarain-bit/ByteIsland/releases/download/";
    public const string ZipName = "ByteIsland-windows-x64.zip";
    /// <summary>Kalau rilis tidak punya zip, Byte.exe yang dilampirkan langsung juga bisa dipakai.</summary>
    public const string ExeName = "ByteIsland.exe";

    public static async Task<Result> CheckAsync()
    {
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
            http.DefaultRequestHeaders.UserAgent.ParseAdd("ByteIsland-update-check");
            http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
            using var resp = await http.GetAsync(Api);
            if (!resp.IsSuccessStatusCode) return new Result(false, false, "", ReleasesPage);
            using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
            var root = doc.RootElement;
            if (root.TryGetProperty("draft", out var d) && d.ValueKind == JsonValueKind.True) return new Result(true, false, Current, ReleasesPage);
            if (root.TryGetProperty("prerelease", out var pr) && pr.ValueKind == JsonValueKind.True) return new Result(true, false, Current, ReleasesPage);
            string tag = root.TryGetProperty("tag_name", out var t) ? t.GetString() ?? "" : "";
            string url = root.TryGetProperty("html_url", out var u) ? u.GetString() ?? "" : "";
            // Hanya halaman di repositori Byte sendiri yang boleh dibuka.
            if (!url.StartsWith(RepoPrefix, StringComparison.OrdinalIgnoreCase)) url = ReleasesPage;
            string latest = tag.TrimStart('v', 'V').Trim();
            bool newer = Version.TryParse(Pad(latest), out var lv) && Version.TryParse(Pad(Current), out var cv) && lv > cv;
            string? zip = null, exeUrl = null, zipSha = null, exeSha = null;
            if (root.TryGetProperty("assets", out var assets) && assets.ValueKind == JsonValueKind.Array)
                foreach (var a in assets.EnumerateArray())
                {
                    string name = a.TryGetProperty("name", out var n) ? n.GetString() ?? "" : "";
                    string dl = a.TryGetProperty("browser_download_url", out var b) ? b.GetString() ?? "" : "";
                    if (!dl.StartsWith(DownloadPrefix, StringComparison.OrdinalIgnoreCase)) continue;
                    // GitHub memberi sidik SHA-256 untuk tiap file rilis; dipakai untuk memeriksa unduhan.
                    string? sha = a.TryGetProperty("digest", out var dg) && dg.GetString() is { } ds && ds.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase)
                        ? ds[7..].ToLowerInvariant() : null;
                    if (sha != null && (sha.Length != 64 || !sha.All(Uri.IsHexDigit))) sha = null;
                    if (name == ZipName) { zip = dl; zipSha = sha; break; }
                    // Nama file sebelum berganti nama jadi ByteIsland juga dikenali.
                    if (name == "Byte-windows-x64.zip" && zip == null) { zip = dl; zipSha = sha; }
                    if (name == ExeName || name == "Byte.exe" && exeUrl == null) { exeUrl = dl; exeSha = sha; }
                }
            if (zip == null) { zip = exeUrl; zipSha = exeSha; }
            string? notes = root.TryGetProperty("body", out var bd) && bd.ValueKind == JsonValueKind.String ? PlainNotes(bd.GetString()) : null;
            return new Result(true, newer, latest, url, zip, zipSha, notes);
        }
        catch { return new Result(false, false, "", ReleasesPage); }
    }

    /// <summary>
    /// Catatan rilis jadi teks biasa yang pendek: tanda Markdown dibuang, paling banyak 14 baris.
    /// Hanya ditampilkan sebagai tulisan, tidak ada tautan atau isi yang dijalankan.
    /// </summary>
    public static string? PlainNotes(string? md)
    {
        if (string.IsNullOrWhiteSpace(md)) return null;
        var lines = new System.Collections.Generic.List<string>();
        foreach (var raw in md.Replace("\r", "").Split('\n'))
        {
            var l = raw.Trim();
            if (l.Length == 0 || l.StartsWith("---") || l.StartsWith("```") || l.StartsWith("<")) continue;
            l = l.TrimStart('#', ' ').Replace("**", "").Replace("`", "");
            l = System.Text.RegularExpressions.Regex.Replace(l, @"\[([^\]]+)\]\([^)]*\)", "$1");
            if (l.StartsWith("- ") || l.StartsWith("* ")) l = "• " + l[2..];
            if (l.Length > 160) l = l[..157] + "…";
            lines.Add(l);
            if (lines.Count >= 14) { lines.Add("…"); break; }
        }
        return lines.Count == 0 ? null : string.Join("\n", lines);
    }

    public static string Pad(string v) => v.Split('.').Length == 2 ? v + ".0" : v;

    public static void OpenPage(string? url)
    {
        if (string.IsNullOrEmpty(url) || !url.StartsWith(RepoPrefix, StringComparison.OrdinalIgnoreCase)) url = ReleasesPage;
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
        catch
        {
            try { if (!OperatingSystem.IsWindows()) Process.Start("xdg-open", url); } catch { }
        }
    }
}
