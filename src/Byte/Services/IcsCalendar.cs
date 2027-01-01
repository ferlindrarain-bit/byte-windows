using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace ByteIsland.Services;

public sealed record CalEvent(string Title, DateTime Start, DateTime End, bool AllDay, string? Location, string? Link);

/// <summary>
/// Kalender dari tautan iCal (ICS) milik pengguna, misalnya "alamat rahasia dalam format iCal" dari Google Kalender
/// atau kalender yang dipublikasikan dari Outlook. Hanya dibaca dari tautan itu, tidak dikirim ke mana pun.
/// Mendukung acara berulang sederhana (harian, mingguan dengan hari, bulanan, tahunan, INTERVAL, COUNT, UNTIL, EXDATE).
/// </summary>
public static class IcsCalendar
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(20) };
    private const int MaxBytes = 6 * 1024 * 1024;

    public static List<CalEvent> Events { get; private set; } = new();
    public static DateTime LoadedAt { get; private set; }
    public static string? LastError { get; private set; }

    public static string Normalize(string url)
    {
        url = url.Trim();
        if (url.StartsWith("webcal://", StringComparison.OrdinalIgnoreCase)) url = "https://" + url[9..];
        return url;
    }

    public static bool ValidUrl(string url) => Uri.TryCreate(Normalize(url), UriKind.Absolute, out var u) && (u.Scheme == Uri.UriSchemeHttps || u.Scheme == Uri.UriSchemeHttp);

    public static async Task<bool> LoadAsync(string url)
    {
        try
        {
            url = Normalize(url);
            if (!ValidUrl(url)) { LastError = "url"; return false; }
            using var resp = await Http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead);
            if (!resp.IsSuccessStatusCode) { LastError = ((int)resp.StatusCode).ToString(); return false; }
            if (resp.Content.Headers.ContentLength > MaxBytes) { LastError = "size"; return false; }
            var bytes = await resp.Content.ReadAsByteArrayAsync();
            if (bytes.Length > MaxBytes) { LastError = "size"; return false; }
            var text = Encoding.UTF8.GetString(bytes);
            if (!text.Contains("BEGIN:VCALENDAR")) { LastError = "format"; return false; }
            Events = Parse(text, DateTime.Now.AddDays(-2), DateTime.Now.AddDays(62));
            LoadedAt = DateTime.Now;
            LastError = null;
            return true;
        }
        catch (Exception ex) { LastError = ex is TaskCanceledException ? "timeout" : "net"; return false; }
    }

    public static void Clear() { Events = new(); LoadedAt = default; }

    // ---------------- Pembaca ICS ----------------
    public static List<CalEvent> Parse(string text, DateTime from, DateTime to)
    {
        var lines = Unfold(text);
        var result = new List<CalEvent>();
        Dictionary<string, (string val, Dictionary<string, string> p)>? ev = null;
        var exdates = new List<(string val, Dictionary<string, string> p)>();
        var overrides = new HashSet<(string uid, DateTime start)>();
        var pending = new List<(Dictionary<string, (string val, Dictionary<string, string> p)> ev, List<(string, Dictionary<string, string>)> ex)>();
        foreach (var line in lines)
        {
            if (line == "BEGIN:VEVENT") { ev = new(); exdates = new(); continue; }
            if (line == "END:VEVENT")
            {
                if (ev != null) pending.Add((ev, exdates));
                ev = null;
                continue;
            }
            if (ev == null) continue;
            int colon = IndexOfColon(line);
            if (colon <= 0) continue;
            var head = line[..colon];
            var val = line[(colon + 1)..];
            var parts = head.Split(';');
            var name = parts[0].ToUpperInvariant();
            var prm = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var p in parts.Skip(1)) { int eq = p.IndexOf('='); if (eq > 0) prm[p[..eq]] = p[(eq + 1)..].Trim('"'); }
            if (name == "EXDATE") exdates.Add((val, prm));
            else ev[name] = (val, prm);
        }
        // Acara yang mengganti satu kejadian dari acara berulang (RECURRENCE-ID).
        foreach (var (e, _) in pending)
            if (e.TryGetValue("RECURRENCE-ID", out var rid) && e.TryGetValue("UID", out var uid) && ToTime(rid.val, rid.p) is { } rt)
                overrides.Add((uid.val, rt.t));

        foreach (var (e, ex) in pending)
        {
            try
            {
                if (!e.TryGetValue("DTSTART", out var ds) || ToTime(ds.val, ds.p) is not { } start) continue;
                if (e.TryGetValue("STATUS", out var stt) && stt.val.Equals("CANCELLED", StringComparison.OrdinalIgnoreCase)) continue;
                DateTime end = e.TryGetValue("DTEND", out var de) && ToTime(de.val, de.p) is { } en ? en.t
                             : e.TryGetValue("DURATION", out var du) && Duration(du.val) is { } dur ? start.t + dur
                             : start.allDay ? start.t.AddDays(1) : start.t.AddHours(1);
                var len = end - start.t;
                if (len < TimeSpan.Zero || len > TimeSpan.FromDays(60)) len = TimeSpan.FromHours(1);
                string title = Unescape(e.TryGetValue("SUMMARY", out var sm) ? sm.val : "");
                if (title.Length == 0) title = "(tanpa judul)";
                if (title.Length > 80) title = title[..80];
                string? loc = e.TryGetValue("LOCATION", out var lc) ? Unescape(lc.val) : null;
                string? link = FindLink(e.TryGetValue("URL", out var ul) ? ul.val : null) ?? FindLink(loc) ?? FindLink(e.TryGetValue("DESCRIPTION", out var dc) ? Unescape(dc.val) : null);
                var exSet = new HashSet<DateTime>();
                foreach (var (v, p) in ex) foreach (var one in v.Split(',')) if (ToTime(one, p) is { } x) exSet.Add(x.t);
                string? uidv = e.TryGetValue("UID", out var u) ? u.val : null;
                bool isOverride = e.ContainsKey("RECURRENCE-ID");
                IEnumerable<DateTime> starts = e.TryGetValue("RRULE", out var rr) && !isOverride ? Expand(start.t, rr.val, from, to) : new[] { start.t };
                foreach (var s in starts)
                {
                    if (exSet.Contains(s)) continue;
                    if (!isOverride && uidv != null && rr.val != null && overrides.Contains((uidv, s))) continue;
                    if (s + len < from || s > to) continue;
                    result.Add(new CalEvent(title, s, s + len, start.allDay, loc, link));
                    if (result.Count > 2000) break;
                }
            }
            catch { }
        }
        return result.OrderBy(x => x.Start).ToList();
    }

    private static int IndexOfColon(string line)
    {
        bool q = false;
        for (int i = 0; i < line.Length; i++) { if (line[i] == '"') q = !q; else if (line[i] == ':' && !q) return i; }
        return -1;
    }

    private static List<string> Unfold(string text)
    {
        var raw = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        var res = new List<string>();
        foreach (var l in raw)
        {
            if ((l.StartsWith(' ') || l.StartsWith('\t')) && res.Count > 0) res[^1] += l[1..];
            else if (l.Length > 0) res.Add(l);
        }
        return res;
    }

    private static string Unescape(string s) => s.Replace("\\n", " ").Replace("\\N", " ").Replace("\\,", ",").Replace("\\;", ";").Replace("\\\\", "\\").Trim();

    private static string? FindLink(string? s)
    {
        if (string.IsNullOrEmpty(s)) return null;
        int i = s.IndexOf("https://", StringComparison.OrdinalIgnoreCase);
        if (i < 0) return null;
        int j = i;
        while (j < s.Length && !char.IsWhiteSpace(s[j]) && s[j] is not ('<' or '>' or '"' or ')')) j++;
        var url = s[i..j].TrimEnd('.', ',');
        return Uri.TryCreate(url, UriKind.Absolute, out var u) && u.Scheme == Uri.UriSchemeHttps ? u.AbsoluteUri : null;
    }

    private static (DateTime t, bool allDay)? ToTime(string v, Dictionary<string, string> p)
    {
        v = v.Trim();
        if ((p.TryGetValue("VALUE", out var vt) && vt.Equals("DATE", StringComparison.OrdinalIgnoreCase)) || v.Length == 8)
            return DateTime.TryParseExact(v[..Math.Min(8, v.Length)], "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? (d, true) : null;
        bool utc = v.EndsWith('Z');
        var core = v.TrimEnd('Z');
        if (!DateTime.TryParseExact(core, new[] { "yyyyMMdd'T'HHmmss", "yyyyMMdd'T'HHmm" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out var t)) return null;
        if (utc) return (DateTime.SpecifyKind(t, DateTimeKind.Utc).ToLocalTime(), false);
        if (p.TryGetValue("TZID", out var tz) && Zone(tz) is { } zi)
        {
            try { return (TimeZoneInfo.ConvertTime(DateTime.SpecifyKind(t, DateTimeKind.Unspecified), zi, TimeZoneInfo.Local), false); } catch { }
        }
        return (t, false);
    }

    private static readonly Dictionary<string, TimeZoneInfo?> ZoneCache = new();
    private static TimeZoneInfo? Zone(string id)
    {
        lock (ZoneCache)
        {
            if (ZoneCache.TryGetValue(id, out var z)) return z;
            TimeZoneInfo? r = null;
            try { r = TimeZoneInfo.FindSystemTimeZoneById(id); }
            catch
            {
                try { if (TimeZoneInfo.TryConvertIanaIdToWindowsId(id, out var w)) r = TimeZoneInfo.FindSystemTimeZoneById(w); } catch { }
                try { if (r == null && TimeZoneInfo.TryConvertWindowsIdToIanaId(id, out var ia)) r = TimeZoneInfo.FindSystemTimeZoneById(ia); } catch { }
            }
            ZoneCache[id] = r;
            return r;
        }
    }

    private static TimeSpan? Duration(string v)
    {
        try { return System.Xml.XmlConvert.ToTimeSpan(v.Trim()); } catch { return null; }
    }

    private static readonly Dictionary<string, DayOfWeek> Days = new()
    {
        ["MO"] = DayOfWeek.Monday, ["TU"] = DayOfWeek.Tuesday, ["WE"] = DayOfWeek.Wednesday, ["TH"] = DayOfWeek.Thursday,
        ["FR"] = DayOfWeek.Friday, ["SA"] = DayOfWeek.Saturday, ["SU"] = DayOfWeek.Sunday,
    };

    /// <summary>Kejadian acara berulang dalam rentang [from, to]. Aturan yang tidak dikenal hanya memakai kejadian pertama.</summary>
    public static IEnumerable<DateTime> Expand(DateTime start, string rule, DateTime from, DateTime to)
    {
        var r = rule.Split(';').Select(x => x.Split('=')).Where(x => x.Length == 2).ToDictionary(x => x[0].ToUpperInvariant(), x => x[1].ToUpperInvariant());
        string freq = r.GetValueOrDefault("FREQ", "");
        int interval = int.TryParse(r.GetValueOrDefault("INTERVAL", "1"), out var iv) && iv > 0 ? iv : 1;
        int? count = int.TryParse(r.GetValueOrDefault("COUNT", ""), out var cn) ? cn : null;
        DateTime until = to;
        if (r.TryGetValue("UNTIL", out var un))
        {
            var u = ToTime(un, new Dictionary<string, string>());
            if (u is { } uu && uu.t < until) until = uu.allDay ? uu.t.AddDays(1).AddTicks(-1) : uu.t;
        }
        var byDay = r.TryGetValue("BYDAY", out var bd)
            ? bd.Split(',').Select(d => d.Length >= 2 ? d[^2..] : d).Where(Days.ContainsKey).Select(d => Days[d]).ToHashSet()
            : null;
        if (freq is not ("DAILY" or "WEEKLY" or "MONTHLY" or "YEARLY")) { yield return start; yield break; }
        // BYDAY dengan angka (misalnya 2MO pada bulanan) tidak didukung: pakai kejadian pertama saja.
        if (byDay != null && freq is "MONTHLY" or "YEARLY") { yield return start; yield break; }
        int n = 0, guard = 0;
        if (freq == "WEEKLY")
        {
            var days = byDay ?? new HashSet<DayOfWeek> { start.DayOfWeek };
            var weekStart = start.Date.AddDays(-(((int)start.DayOfWeek + 6) % 7));
            for (var w = weekStart; w <= until && guard < 5000; w = w.AddDays(7 * interval), guard++)
                for (int i = 0; i < 7; i++)
                {
                    var d = w.AddDays(i) + start.TimeOfDay;
                    if (!days.Contains(d.DayOfWeek) || d < start) continue;
                    if (d > until || (count is { } c1 && n >= c1)) yield break;
                    n++;
                    if (d >= from.AddDays(-1)) yield return d;
                }
            yield break;
        }
        for (var d = start; d <= until && guard < 5000; guard++)
        {
            if (count is { } c && n >= c) yield break;
            if (byDay == null || byDay.Contains(d.DayOfWeek))
            {
                n++;
                if (d >= from.AddDays(-1)) yield return d;
            }
            d = freq switch
            {
                "DAILY" => d.AddDays(interval),
                "MONTHLY" => start.AddMonths(interval * (guard + 1)),
                _ => start.AddYears(interval * (guard + 1)),
            };
        }
    }
}
