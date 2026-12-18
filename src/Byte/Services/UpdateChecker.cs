using System;
using System.Diagnostics;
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
    public const string Current = "1.3.0";
    public const string ReleasesPage = "https://github.com/ferlindrarain-bit/byte-windows/releases/latest";
    private const string Api = "https://api.github.com/repos/ferlindrarain-bit/byte-windows/releases/latest";
    private const string RepoPrefix = "https://github.com/ferlindrarain-bit/byte-windows/";

    public sealed record Result(bool Ok, bool Newer, string Latest, string Url);

    public static async Task<Result> CheckAsync()
    {
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
            http.DefaultRequestHeaders.UserAgent.ParseAdd("Byte-update-check");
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
            if (!url.StartsWith(RepoPrefix, StringComparison.Ordinal)) url = ReleasesPage;
            string latest = tag.TrimStart('v', 'V').Trim();
            bool newer = Version.TryParse(Pad(latest), out var lv) && Version.TryParse(Pad(Current), out var cv) && lv > cv;
            return new Result(true, newer, latest, url);
        }
        catch { return new Result(false, false, "", ReleasesPage); }
    }

    private static string Pad(string v) => v.Split('.').Length == 2 ? v + ".0" : v;

    public static void OpenPage(string? url)
    {
        if (string.IsNullOrEmpty(url) || !url.StartsWith(RepoPrefix, StringComparison.Ordinal)) url = ReleasesPage;
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
        catch
        {
            try { if (!OperatingSystem.IsWindows()) Process.Start("xdg-open", url); } catch { }
        }
    }
}
