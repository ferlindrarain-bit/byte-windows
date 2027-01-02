using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using Avalonia.Media;
using ByteIsland.Services;

namespace ByteIsland;

/// <summary>Byte 6.0: aktivitas dari aplikasi lain, aktivitas buatan sendiri, dan berbagi dengan Byte Bar.</summary>
public partial class IslandView
{
    public static readonly Dictionary<string, (string path, bool fill)> ActIcons = new()
    {
        ["bell"] = ("M12,3 A6,6 0 0 1 18,9 V13.5 L20,17 H4 L6,13.5 V9 A6,6 0 0 1 12,3 Z M9.5,18.5 A2.5,2.5 0 0 0 14.5,18.5 Z", true),
        ["timer"] = ("M12,8.5 V13 M9.5,2.8 H14.5 M18.2,6.8 L19.6,5.4 M12,21.5 A8.2,8.2 0 1 1 12.01,21.5 Z", false),
        ["download"] = ("M12,4 V15 M7.5,10.5 L12,15 L16.5,10.5 M5,19.5 H19", false),
        ["upload"] = ("M12,19 V8 M7.5,12.5 L12,8 L16.5,12.5 M5,4.5 H19", false),
        ["music"] = ("M9,18 V6 L19,4 V16 M9,18 A2.5,2.5 0 1 1 9,17.99 M19,16 A2.5,2.5 0 1 1 19,15.99", false),
        ["check"] = ("M4.5,12.5 L9.5,17.5 L19.5,6.5", false),
        ["alert"] = ("M12,3.5 L21,19.5 H3 Z M12,10 V14 M12,17 V17.01", false),
        ["code"] = ("M8.5,7 L3.5,12 L8.5,17 M15.5,7 L20.5,12 L15.5,17 M13.5,5 L10.5,19", false),
        ["cloud"] = ("M7,18.5 H17 A4,4 0 0 0 17.5,10.5 A5.5,5.5 0 0 0 6.8,11 A3.75,3.75 0 0 0 7,18.5 Z", false),
        ["game"] = ("M6.5,8 H17.5 A4,4 0 0 1 21,14 L20,17 A2,2 0 0 1 16.5,17.5 L15,15.5 H9 L7.5,17.5 A2,2 0 0 1 4,17 L3,14 A4,4 0 0 1 6.5,8 Z M8,10.5 V13.5 M6.5,12 H9.5 M15.5,11 V11.01 M17,13 V13.01", false),
        ["heart"] = ("M12,20 C7,16 3,12.8 3,8.8 A4.5,4.5 0 0 1 12,6.8 A4.5,4.5 0 0 1 21,8.8 C21,12.8 17,16 12,20 Z", true),
        ["star"] = ("M12,3 L14.6,8.6 L20.6,9.3 L16.1,13.4 L17.4,19.4 L12,16.4 L6.6,19.4 L7.9,13.4 L3.4,9.3 L9.4,8.6 Z", true),
        ["chat"] = ("M4.5,5 H19.5 V15.5 H10 L5.5,19 V15.5 H4.5 Z", false),
        ["mail"] = ("M3.5,6 H20.5 V18 H3.5 Z M3.5,6.5 L12,13 L20.5,6.5", false),
        ["phone"] = ("M7.5,2.5 H16.5 A1.5,1.5 0 0 1 18,4 V20 A1.5,1.5 0 0 1 16.5,21.5 H7.5 A1.5,1.5 0 0 1 6,20 V4 A1.5,1.5 0 0 1 7.5,2.5 Z M11,18.5 H13", false),
        ["flag"] = ("M6,21 V4 M6,4 H17 L15,8 L17,12 H6", false),
        ["book"] = ("M4,5 C7,4 10,4.5 12,6 C14,4.5 17,4 20,5 V19 C17,18 14,18.5 12,20 C10,18.5 7,18 4,19 Z M12,6 V20", false),
        ["food"] = ("M7,3 V10 A2,2 0 0 0 11,10 V3 M9,3 V21 M17,3 C15,5 14.5,9 15,12 H17 V21", false),
        ["sport"] = ("M12,3 A9,9 0 1 1 11.99,3 Z M12,3 V21 M3.5,9 C8,11 16,11 20.5,9 M3.5,15 C8,13 16,13 20.5,15", false),
        ["work"] = ("M4,8 H20 V19 H4 Z M9,8 V5.5 H15 V8 M4,13 H20", false),
        ["home"] = ("M4,11 L12,4 L20,11 V20 H4 Z M10,20 V14.5 H14 V20", false),
        ["car"] = ("M5,16 V12 L7,7 H17 L19,12 V16 Z M5,16 V18 M19,16 V18 M7.5,13.5 V13.51 M16.5,13.5 V13.51", false),
    };

    private List<ExtActivity> _ext = new();
    private bool _inboxMade;
    private DateTime _extReadAt = DateTime.MinValue;
    private readonly HashSet<string> _extEnded = new();
    private string _sharedActs = "\u0002", _sharedTheme = "";
    private DateTime _sharedActsAt = DateTime.MinValue;
    // Huruf seperti titik tengah dan tanda plus ditulis apa adanya, supaya file bersama mudah dibaca.
    private static readonly JsonSerializerOptions SharedJson = new() { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private IEnumerable<LiveActivity> ExternalActivities()
    {
        var now = DateTime.Now;
        foreach (var a in _ext)
        {
            if (a.Expires is { } ex && ex <= now) continue;
            var (path, fill) = a.Glyph != null ? (a.Glyph, false) : ActIcons.TryGetValue(a.Icon, out var ic) ? ic : ActIcons["bell"];
            var tint = a.Color != null ? HexOr(a.Color, Violet) : Violet;
            double prog = a.Progress ?? (a.Started is { } st && a.Expires is { } en && en > st ? Math.Clamp((now - st).TotalSeconds / (en - st).TotalSeconds, 0, 1) : -1);
            string sub = a.Sub;
            if (a.Progress == null && a.Expires is { } e2 && e2 > now) sub = (sub.Length > 0 ? sub + " · " : "") + L.T($"{FmtTimer(e2 - now)} lagi", $"{FmtTimer(e2 - now)} left");
            if (a.Source.Length > 0 && a.Source is not ("ByteIsland" or "Byte")) sub = (sub.Length > 0 ? sub + " · " : "") + a.Source;
            var acts = new List<(string, Action)>();
            if (a.ActionUrl is { } url && a.ActionLabel is { } lbl) acts.Add((lbl, () => OpenUri(url)));
            var id = a.Id;
            acts.Add((L.T("Selesai", "Done"), () => { ActivityApi.EndActivity(id); _extReadAt = DateTime.MinValue; }));
            yield return new LiveActivity("ext:" + a.Id, a.Title, sub, path, fill, tint, prog, a.Priority, false, acts.ToArray());
        }
    }

    private void TickExternal(DateTime now)
    {
        if (App.PreviewMode) return;
        if (!_inboxMade && Settings.Current.ExternalApi && Settings.Current.ShareWithByteBar) { _inboxMade = true; ActivityApi.EnsureLegacyInbox(); }
        if ((now - _extReadAt).TotalSeconds < 2) return;
        _extReadAt = now;
        bool api = Settings.Current.ExternalApi;
        var before = string.Join("|", _ext.Select(a => a.Id + a.Title + a.Sub + a.Progress));
        var all = ActivityApi.ReadActivities();
        // Aktivitas dari aplikasi lain hanya dipakai kalau API dinyalakan; buatan sendiri selalu.
        _ext = all.Where(a => api || a.Source is "ByteIsland" or "Byte").ToList();
        // Yang sudah lewat waktunya: beri tahu sekali kalau diminta, lalu hapus filenya.
        foreach (var a in _ext.Where(a => a.Expires is { } e && e <= now).ToList())
        {
            if (a.NotifyEnd && _extEnded.Add(a.File))
            {
                var (path, fill) = ActIcons.TryGetValue(a.Icon, out var ic) ? ic : ActIcons["bell"];
                var c = a.Color != null ? HexOr(a.Color, Violet) : Violet;
                ShowNotice(a.Title, L.T("Selesai", "Done") + (a.Sub.Length > 0 ? " · " + a.Sub : ""), c, fill ? path : null, fill ? null : path, null, null, null, 8, priority: 2);
                Chime();
            }
            try { System.IO.File.Delete(a.File); } catch { }
        }
        if (api)
            foreach (var n in ActivityApi.TakeNotices())
            {
                var (path, fill) = n.Glyph != null ? (n.Glyph, false) : ActIcons.TryGetValue(n.Icon, out var ic) ? ic : ActIcons["bell"];
                var c = n.Color != null ? HexOr(n.Color, Violet) : Violet;
                Action? act = n.ActionUrl is { } u && n.ActionLabel != null ? () => OpenUri(u) : null;
                // 7.0: aturan per sumber. "hide" dibuang, "quiet" hanya masuk riwayat.
                string rule = SourceRule(n.Source);
                if (rule == "hide") continue;
                if (rule == "quiet")
                {
                    LogNotice(n.Title, n.Sub + (n.Source.Length > 0 ? (n.Sub.Length > 0 ? " · " : "") + n.Source : ""), c, fill ? path : null, fill ? null : path, act);
                    continue;
                }
                ShowNotice(n.Title, n.Sub + (n.Source.Length > 0 ? (n.Sub.Length > 0 ? " · " : "") + n.Source : ""), c, fill ? path : null, fill ? null : path, null, act != null ? n.ActionLabel : null, act, n.Seconds, priority: n.Priority);
            }
        var after = string.Join("|", _ext.Select(a => a.Id + a.Title + a.Sub + a.Progress));
        if (before != after) { if (_panel == PanelKind.Activities) RebuildPanel(); Apply(); }
        ShareWithByteBar();
    }

    // ---------------- Aktivitas buatan sendiri ----------------
    public void StartCustomActivity(CustomAct t)
    {
        try
        {
            string id = "byte-" + new string(t.Name.ToLowerInvariant().Where(char.IsLetterOrDigit).Take(24).ToArray());
            if (id == "byte-") id = "byte-act";
            var o = new JsonObject
            {
                ["id"] = id, ["title"] = t.Name, ["icon"] = t.Icon, ["color"] = t.Color, ["source"] = "ByteIsland", ["priority"] = 1,
                ["started"] = DateTimeOffset.Now.ToString("o", CultureInfo.InvariantCulture), ["notifyEnd"] = t.Minutes > 0,
            };
            if (t.Minutes > 0) o["expires"] = DateTimeOffset.Now.AddMinutes(t.Minutes).ToString("o", CultureInfo.InvariantCulture);
            ActivityApi.WriteActivity(o);
            _extReadAt = DateTime.MinValue;
            var (path, fill) = ActIcons.TryGetValue(t.Icon, out var ic) ? ic : ActIcons["star"];
            var c = HexOr(t.Color, Violet);
            SetActIcon(fill ? path : null, fill ? null : path, c);
            SetActText(t.Name, t.Minutes > 0 ? L.T($"Dimulai, selesai pukul {ClockOf(DateTime.Now.AddMinutes(t.Minutes))}", $"Started, ends at {ClockOf(DateTime.Now.AddMinutes(t.Minutes))}") : L.T("Dimulai", "Started"), c);
            Pop(Popup.Activity, 2.2);
            TickExternal(DateTime.Now.AddSeconds(3));
        }
        catch (Exception ex) { Dbg("custom act: " + ex.Message); }
    }

    // ---------------- Berbagi dengan Byte Bar ----------------
    /// <summary>Tulis gaya pulau dan daftar aktivitas ke %APPDATA%\ByteShared, hanya kalau berubah.</summary>
    private string? _sharedState;

    private void ShareWithByteBar()
    {
        if (!Settings.Current.ShareWithByteBar) return;
        var s = Settings.Current;
        var tc = PillSurface.ThemeColors(s.EffectiveTheme);
        var fill = tc?.a ?? PillSurface.FillFor(s.IslandColor);
        string Hex(Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";
        var theme = new JsonObject
        {
            ["format"] = 1, ["app"] = "ByteIsland", ["version"] = UpdateChecker.Current, ["theme"] = s.EffectiveTheme,
            ["fill"] = Hex(fill), ["fill2"] = Hex(tc?.b ?? fill), ["edge"] = tc is { } t && s.EffectiveTheme is not ("minimal" or "amoled") ? Hex(t.edge) : null,
            ["accent"] = Hex(_accent), ["opacity"] = s.IslandOpacity / 100.0, ["sheen"] = s.GlassSheen || s.EffectiveTheme == "glass",
            ["corner"] = s.Corner, ["language"] = L.En ? "en" : "id",
        }.ToJsonString(SharedJson);
        if (theme != _sharedTheme) { _sharedTheme = theme; ActivityApi.WriteShared("theme.json", theme); }
        // 7.0: keadaan bersama (Jangan Ganggu, fokus, tombol pintas) untuk Byte Bar, hanya ditulis kalau berubah.
        var keys = new JsonObject();
        foreach (var h in Services.Hotkey.Actions) keys[h.Key] = Services.Hotkey.Text(h.Key);
        var state = new JsonObject
        {
            ["format"] = 1, ["app"] = "ByteIsland", ["version"] = UpdateChecker.Current,
            ["quiet"] = Quiet, ["focus"] = TimerRunning && _timerKind == TimerKind.Focus, ["shortcuts"] = keys,
        }.ToJsonString(SharedJson);
        if (state != _sharedState) { _sharedState = state; ActivityApi.WriteShared("state.json", state); }
        var arr = new JsonArray();
        foreach (var a in CurrentActivities().Take(12))
            arr.Add(new JsonObject
            {
                ["id"] = a.Id, ["title"] = a.Title, ["subtitle"] = a.Sub, ["progress"] = a.Progress >= 0 ? Math.Round(a.Progress, 3) : null,
                ["color"] = Hex(a.Tint), ["priority"] = a.Priority,
            });
        var acts = new JsonObject { ["format"] = 1, ["app"] = "ByteIsland", ["updated"] = DateTimeOffset.Now.ToString("o", CultureInfo.InvariantCulture), ["activities"] = arr }.ToJsonString(SharedJson);
        // Daftar baru atau judul berubah: tulis sekarang. Hanya kemajuan yang bergerak: paling sering tiap 10 detik, supaya hemat disk.
        // Tanpa aktivitas pun ditulis tiap 30 detik, supaya Byte Bar tahu Byte masih berjalan.
        string key = string.Join("|", CurrentActivities().Take(12).Select(a => a.Id + "\u0001" + a.Title + "\u0001" + a.Sub.Split(" · ")[0]));
        if (key != _sharedActs || (DateTime.Now - _sharedActsAt).TotalSeconds >= (arr.Count > 0 ? 10 : 30))
        {
            _sharedActs = key; _sharedActsAt = DateTime.Now;
            ActivityApi.WriteShared("live-activities.json", acts);
        }
    }
}
