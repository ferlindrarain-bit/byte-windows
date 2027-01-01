using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace ByteIsland.Services;

/// <summary>Satu aktivitas dari aplikasi lain atau buatan sendiri, dibaca dari file JSON.</summary>
public sealed record ExtActivity(string Id, string Title, string Sub, double? Progress, string Icon, string? Glyph, string? Color,
                                 int Priority, DateTime? Started, DateTime? Expires, string Source, string? ActionLabel, string? ActionUrl,
                                 bool NotifyEnd, string File);

/// <summary>Pemberitahuan satu kali dari aplikasi lain.</summary>
public sealed record ExtNotice(string Title, string Sub, string Icon, string? Glyph, string? Color, double Seconds, int Priority, string? ActionLabel, string? ActionUrl, string Source);

/// <summary>
/// API aktivitas ByteIsland 6.0. Aplikasi lain (misalnya Byte Bar atau skrip) cukup menaruh file JSON kecil:
/// <list type="bullet">
/// <item>%APPDATA%\Byte\activities\&lt;id&gt;.json: aktivitas yang tampil selama filenya ada (atau sampai "expires").</item>
/// <item>%APPDATA%\Byte\notices\&lt;apa saja&gt;.json: pemberitahuan sekali tampil, lalu filenya dihapus Byte.</item>
/// </list>
/// Atau lewat baris perintah: ByteIsland.exe --activity, --end, --notify. Lihat dokumen byteisland-api.md.
/// Tidak ada jaringan: hanya file di folder pengguna sendiri.
/// </summary>
public static class ActivityApi
{
    public static string ActivitiesDir => Path.Combine(Settings.Folder, "activities");
    public static string NoticesDir => Path.Combine(Settings.Folder, "notices");
    /// <summary>
    /// Folder lama sebelum berganti nama jadi ByteIsland. Tetap dibaca, karena Byte Bar 3.1.0 dan skrip lama
    /// menulis ke %APPDATA%\Byte\activities dan %APPDATA%\Byte\notices.
    /// </summary>
    public static string LegacyActivitiesDir => Path.Combine(Settings.LegacyFolder, "activities");
    public static string LegacyNoticesDir => Path.Combine(Settings.LegacyFolder, "notices");

    /// <summary>
    /// Byte Bar 3.1.0 hanya mengirim ke pulau kalau folder %APPDATA%\Byte ada. Supaya tetap tersambung di komputer
    /// yang baru memasang ByteIsland, dua folder kosong itu dibuat (hanya saat berbagi dengan Byte Bar dan API menyala).
    /// </summary>
    public static void EnsureLegacyInbox()
    {
        try { Directory.CreateDirectory(LegacyActivitiesDir); Directory.CreateDirectory(LegacyNoticesDir); } catch { }
    }
    /// <summary>Folder bersama untuk Byte Bar: Byte menulis gaya dan daftar aktivitasnya di sini.</summary>
    public static string SharedDir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData, Environment.SpecialFolderOption.DoNotVerify), "ByteShared");

    public const int MaxActivities = 12;
    private const int MaxFileBytes = 16 * 1024;

    public static readonly string[] IconNames =
        { "bell", "timer", "download", "upload", "music", "check", "alert", "code", "cloud", "game", "heart", "star", "chat", "mail", "phone", "flag", "book", "food", "sport", "work", "home", "car" };

    public static List<ExtActivity> ReadActivities()
    {
        var list = new List<ExtActivity>();
        try
        {
            var files = new[] { ActivitiesDir, LegacyActivitiesDir }.Where(Directory.Exists)
                .SelectMany(d => new DirectoryInfo(d).GetFiles("*.json")).OrderByDescending(f => f.LastWriteTimeUtc).Take(MaxActivities * 2);
            var seen = new HashSet<string>();
            foreach (var f in files)
            {
                if (f.Length > MaxFileBytes) continue;
                var a = ParseActivity(SafeRead(f.FullName), f.FullName, Path.GetFileNameWithoutExtension(f.Name));
                // Id yang sama di folder baru dan lama: yang terbaru saja.
                if (a != null && seen.Add(a.Id)) list.Add(a);
                if (list.Count >= MaxActivities) break;
            }
        }
        catch { }
        return list;
    }

    private static string SafeRead(string path)
    {
        try
        {
            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var r = new StreamReader(fs);
            return r.ReadToEnd();
        }
        catch { return ""; }
    }

    private static JsonObject? Obj(string json)
    {
        try { return JsonNode.Parse(json, new JsonNodeOptions { PropertyNameCaseInsensitive = true }) as JsonObject; } catch { return null; }
    }

    private static string? Str(JsonObject o, string k, int max)
    {
        if (o[k] is not JsonValue v || !v.TryGetValue<string>(out var s)) return null;
        s = new string(s.Where(c => !char.IsControl(c) || c == ' ').ToArray()).Trim();
        return s.Length == 0 ? null : s.Length > max ? s[..max] : s;
    }

    private static double? Num(JsonObject o, string k)
    {
        if (o[k] is not JsonValue v) return null;
        if (v.TryGetValue<double>(out var d)) return d;
        if (v.TryGetValue<string>(out var s) && double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out d)) return d;
        return null;
    }

    private static DateTime? Time(JsonObject o, string k)
    {
        var s = Str(o, k, 40);
        return s != null && DateTimeOffset.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var t) ? t.LocalDateTime : null;
    }

    private static string? Glyph(JsonObject o)
    {
        var g = Str(o, "glyph", 800);
        if (g == null) return null;
        // Hanya huruf perintah jalur SVG dan angka: tidak ada hal lain yang bisa masuk.
        return g.All(c => "MmLlHhVvCcSsQqTtAaZz0123456789.,- eE".Contains(c)) ? g : null;
    }

    private static string? Url(JsonObject o)
    {
        var u = Str(o, "actionUrl", 500) ?? Str(o, "url", 500);
        return u != null && Uri.TryCreate(u, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp) ? uri.AbsoluteUri : null;
    }

    private static string Icon(JsonObject o) { var i = Str(o, "icon", 20)?.ToLowerInvariant(); return i != null && IconNames.Contains(i) ? i : "bell"; }

    private static string? Hex(JsonObject o)
    {
        var c = Str(o, "color", 9);
        return c != null && c.Length is 7 or 9 && c[0] == '#' && c.Skip(1).All(Uri.IsHexDigit) ? c : null;
    }

    public static ExtActivity? ParseActivity(string json, string file, string fallbackId)
    {
        var o = Obj(json);
        if (o == null) return null;
        var title = Str(o, "title", 60);
        if (title == null) return null;
        var id = Str(o, "id", 40) ?? fallbackId;
        double? p = Num(o, "progress");
        if (p is { } pv) p = pv > 1.0001 ? Math.Clamp(pv / 100, 0, 1) : Math.Clamp(pv, 0, 1);
        var started = Time(o, "started");
        var expires = Time(o, "expires");
        if (expires == null && Num(o, "seconds") is { } sec && sec > 0)
            expires = (started ?? File.GetLastWriteTime(file)).AddSeconds(Math.Min(sec, 7 * 86400));
        return new ExtActivity(id, title, Str(o, "subtitle", 90) ?? Str(o, "sub", 90) ?? "", p, Icon(o), Glyph(o), Hex(o),
            (int)Math.Clamp(Num(o, "priority") ?? 1, 0, 2), started, expires, Str(o, "source", 30) ?? "", Str(o, "actionLabel", 16), Url(o),
            o["notifyEnd"] is JsonValue ne && ne.TryGetValue<bool>(out var b) && b, file);
    }

    /// <summary>Ambil pemberitahuan yang menunggu dan hapus filenya. Paling banyak 5 sekali ambil.</summary>
    public static List<ExtNotice> TakeNotices()
    {
        var list = new List<ExtNotice>();
        try
        {
            var files = new[] { NoticesDir, LegacyNoticesDir }.Where(Directory.Exists)
                .SelectMany(d => new DirectoryInfo(d).GetFiles("*.json")).OrderBy(f => f.LastWriteTimeUtc).Take(5);
            foreach (var f in files)
            {
                string json = f.Length <= MaxFileBytes ? SafeRead(f.FullName) : "";
                try { f.Delete(); } catch { continue; }
                var o = Obj(json);
                var title = o != null ? Str(o, "title", 60) : null;
                if (o == null || title == null) continue;
                list.Add(new ExtNotice(title, Str(o, "subtitle", 90) ?? Str(o, "sub", 90) ?? "", Icon(o), Glyph(o), Hex(o), Math.Clamp(Num(o, "seconds") ?? 5, 2, 30),
                    (int)Math.Clamp(Num(o, "priority") ?? 1, 0, 2), Str(o, "actionLabel", 16), Url(o), Str(o, "source", 30) ?? ""));
            }
        }
        catch { }
        return list;
    }

    public static bool SafeId(string id) => id.Length is > 0 and <= 40 && id.All(c => char.IsLetterOrDigit(c) || c is '-' or '_' or '.') && !id.StartsWith('.');

    public static string WriteActivity(JsonObject o)
    {
        Directory.CreateDirectory(ActivitiesDir);
        var id = (string?)o["id"] ?? "act-" + DateTime.Now.Ticks;
        if (!SafeId(id)) throw new ArgumentException("id");
        string path = Path.Combine(ActivitiesDir, id + ".json");
        string tmp = path + ".tmp";
        File.WriteAllText(tmp, o.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
        File.Move(tmp, path, overwrite: true);
        return path;
    }

    public static void EndActivity(string id)
    {
        if (!SafeId(id)) return;
        try { File.Delete(Path.Combine(ActivitiesDir, id + ".json")); } catch { }
        try { File.Delete(Path.Combine(LegacyActivitiesDir, id + ".json")); } catch { }
    }

    public static void WriteNotice(JsonObject o)
    {
        Directory.CreateDirectory(NoticesDir);
        string path = Path.Combine(NoticesDir, DateTime.Now.Ticks + ".json");
        File.WriteAllText(path + ".tmp", o.ToJsonString());
        File.Move(path + ".tmp", path, overwrite: true);
    }

    /// <summary>Tulis file bersama untuk Byte Bar (gaya dan aktivitas), atomik supaya tidak terbaca setengah jadi.</summary>
    public static void WriteShared(string name, string json)
    {
        try
        {
            Directory.CreateDirectory(SharedDir);
            string path = Path.Combine(SharedDir, name);
            if (File.Exists(path) && SafeRead(path) == json) return;
            File.WriteAllText(path + ".tmp", json);
            File.Move(path + ".tmp", path, overwrite: true);
        }
        catch { }
    }

    /// <summary>
    /// Baris perintah: ByteIsland.exe --activity ID --title "..." [--sub "..."] [--progress 0.4] [--icon timer] [--color #60A5FA] [--seconds 600] [--priority 2]
    /// Byte.exe --end ID, Byte.exe --notify "Judul" ["Keterangan"]. Mengembalikan kode keluar.
    /// </summary>
    public static int RunCli(string[] args)
    {
        try
        {
            string? Arg(string name) { int i = Array.IndexOf(args, name); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
            if (args[0] == "--end") { if (args.Length < 2 || !SafeId(args[1])) return 2; EndActivity(args[1]); return 0; }
            if (args[0] == "--notify")
            {
                if (args.Length < 2) return 2;
                var n = new JsonObject { ["title"] = args[1], ["source"] = "cli" };
                if (args.Length > 2 && !args[2].StartsWith("--")) n["subtitle"] = args[2];
                if (Arg("--icon") is { } ni) n["icon"] = ni;
                if (Arg("--color") is { } nc) n["color"] = nc;
                WriteNotice(n);
                return 0;
            }
            if (args[0] == "--activity")
            {
                if (args.Length < 2 || !SafeId(args[1])) return 2;
                var o = new JsonObject { ["id"] = args[1], ["title"] = Arg("--title") ?? args[1], ["source"] = "cli", ["started"] = DateTimeOffset.Now.ToString("o") };
                if (Arg("--sub") is { } s) o["subtitle"] = s;
                if (Arg("--icon") is { } ic) o["icon"] = ic;
                if (Arg("--color") is { } c) o["color"] = c;
                if (double.TryParse(Arg("--progress"), NumberStyles.Float, CultureInfo.InvariantCulture, out var p)) o["progress"] = p;
                if (double.TryParse(Arg("--seconds"), NumberStyles.Float, CultureInfo.InvariantCulture, out var sec)) o["seconds"] = sec;
                if (int.TryParse(Arg("--priority"), out var pr)) o["priority"] = pr;
                if (Array.IndexOf(args, "--notify-end") >= 0) o["notifyEnd"] = true;
                WriteActivity(o);
                return 0;
            }
        }
        catch { return 1; }
        return 2;
    }

    public static bool IsCli(string[] args) => args.Length > 0 && args[0] is "--activity" or "--end" or "--notify";
}
