using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using ByteIsland.Services;

namespace ByteIsland;

/// <summary>ByteIsland 7.0: klik tengah, aturan pemberitahuan per sumber, mode presentasi, dan riwayat aktivitas.</summary>
public partial class IslandView
{
    private void AttachV7c(ISystemSource src)
    {
        src.PresentationChanged += _ => Apply();
    }

    private void MiddleClickAction(string what)
    {
        switch (what)
        {
            case "mute":
                _src!.ToggleSpeakerMute();
                StartGlow(_accent);
                break;
            case "launcher": MenuAction?.Invoke("launcher"); break;
            case "activities": TogglePanel(PanelKind.Activities); break;
        }
    }

    // ---------------- Pemantau: tab Info (7.0) ----------------
    private bool _monInfo;
    private DateTime _monReadAt;

    private double BuildMonitorInfo()
    {
        double h = 0;
        var ci = L.Culture;
        void Row(string name, string? value, string? sub = null)
        {
            var g = new Grid { ColumnDefinitions = new ColumnDefinitions("110,*"), MinHeight = 30, Margin = new Thickness(8, 0) };
            g.Children.Add(new TextBlock { Text = name, FontSize = 11.5, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center, Foreground = new SolidColorBrush(Color.FromArgb(170, 255, 255, 255)) });
            var right = new StackPanel { VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center };
            right.Children.Add(new TextBlock { Text = string.IsNullOrWhiteSpace(value) ? L.T("Tidak terbaca", "Not available") : value, FontSize = 12.5, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap, MaxLines = 2, TextTrimming = TextTrimming.CharacterEllipsis });
            if (sub != null) right.Children.Add(new TextBlock { Text = sub, FontSize = 11, Foreground = new SolidColorBrush(Color.FromArgb(140, 255, 255, 255)) });
            Grid.SetColumn(right, 1);
            g.Children.Add(right);
            PanelBody.Children.Add(g);
            h += sub != null || (value?.Length ?? 0) > 34 ? 36 : 30;
        }
        var hw = SystemInfo.Hardware;
        if (hw == null)
        {
            Row(L.T("Perangkat", "Device"), L.T("Sedang dibaca…", "Reading…"));
        }
        else
        {
            Row(L.T("Prosesor", "Processor"), hw.Cpu, L.T($"{Environment.ProcessorCount} inti", $"{Environment.ProcessorCount} cores"));
            Row(L.T("Memori", "Memory"), hw.RamTotalGb > 0 ? $"{Math.Round(hw.RamTotalGb):0} GB" : null);
            Row(L.T("Kartu grafis", "Graphics"), hw.Gpu);
            Row(L.T("Sistem", "System"), hw.Os);
        }
        Row(L.T("Menyala sejak", "Up for"), SystemInfo.UptimeText(SystemInfo.Uptime),
            L.T("dinyalakan ", "started ") + DateTime.Now.Subtract(SystemInfo.Uptime).ToString(L.En ? "ddd HH:mm" : "ddd HH.mm", ci));
        if (_battery.HasBattery)
        {
            string state = _battery.Charging ? L.T("sedang diisi", "charging") : _battery.PluggedIn ? L.T("tersambung ke listrik", "plugged in") : L.T("memakai baterai", "on battery");
            if (!_battery.Charging && !_battery.PluggedIn && _battery.SecondsLeft > 0)
            {
                var left = TimeSpan.FromSeconds(_battery.SecondsLeft);
                state += L.T($" · sisa ±{(int)left.TotalHours} j {left.Minutes} mnt", $" · ~{(int)left.TotalHours} h {left.Minutes} min left");
            }
            Row(L.T("Baterai", "Battery"), $"{_battery.Percent}%", state);
        }
        foreach (var d in SystemInfo.Drives())
            Row(L.T("Drive ", "Drive ") + d.Letter, L.T($"Sisa {d.FreeGb:0} dari {d.TotalGb:0} GB", $"{d.FreeGb:0} of {d.TotalGb:0} GB free"),
                string.IsNullOrWhiteSpace(d.Label) ? null : d.Label);
        return h + 2;
    }

    // ---------------- Aturan pemberitahuan per sumber (7.0) ----------------
    /// <summary>Aturan untuk pemberitahuan dari aplikasi lain, menurut nama sumbernya. Sumber baru dicatat supaya bisa diatur.</summary>
    private static string SourceRule(string source)
    {
        var key = source.Trim();
        if (key.Length == 0) key = "?";
        var seen = Settings.Current.SeenSources;
        if (!seen.Contains(key))
        {
            seen.Add(key);
            if (seen.Count > 20) seen.RemoveAt(0);
            Settings.SaveQuiet();
        }
        return Settings.Current.SourceRules.TryGetValue(key, out var r) && r is "quiet" or "hide" ? r : "show";
    }

    // ---------------- Riwayat aktivitas (7.0) ----------------
    private sealed record ActLogEntry(string Title, string Icon, bool Fill, Color Tint, DateTime Start, DateTime End);
    private readonly List<ActLogEntry> _actLog = new();
    private readonly Dictionary<string, (LiveActivity A, DateTime Start)> _actSeen = new();
    private DateTime _actTrackAt;

    /// <summary>
    /// Tiap detik: aktivitas yang tadi ada lalu hilang dicatat sebagai selesai (timer, stopwatch, unduhan,
    /// aktivitas sendiri, dan dari aplikasi lain). Lagu, mikrofon, kamera, dan acara kalender tidak dicatat.
    /// </summary>
    private void TrackActivityLog(DateTime now)
    {
        if ((now - _actTrackAt).TotalSeconds < 1) return;
        _actTrackAt = now;
        if (!Settings.Current.ActivityLog) { _actSeen.Clear(); return; }
        var cur = CurrentActivities().Where(a => a.Id is not ("media" or "mic" or "camera" or "quiet") && !a.Id.StartsWith("cal:", StringComparison.Ordinal)).ToList();
        // Timer fokus lalu istirahat memakai kode yang sama; namanya ikut dipakai supaya fokus yang selesai tetap tercatat.
        static string LogKey(LiveActivity a) => a.Id == "timer" ? "timer:" + a.Title : a.Id;
        var ids = new HashSet<string>(cur.Select(LogKey));
        foreach (var (id, seen) in _actSeen.ToList())
        {
            if (ids.Contains(id)) continue;
            _actSeen.Remove(id);
            if ((now - seen.Start).TotalSeconds < 5) continue; // muncul sebentar saja
            _actLog.Insert(0, new ActLogEntry(seen.A.Title, seen.A.Icon, seen.A.Fill, seen.A.Tint, seen.Start, now));
            if (_actLog.Count > 20) _actLog.RemoveAt(_actLog.Count - 1);
            if (Settings.Current.PinnedActivity == seen.A.Id && !cur.Any(x => x.Id == seen.A.Id)) { Settings.Current.PinnedActivity = null; Settings.SaveQuiet(); }
            if (_panel == PanelKind.Activities) { RebuildPanel(); Apply(); }
        }
        foreach (var a in cur)
            _actSeen[LogKey(a)] = _actSeen.TryGetValue(LogKey(a), out var old) ? (a, old.Start) : (a, now);
        // Hanya hari ini yang disimpan.
        _actLog.RemoveAll(e => e.End.Date != now.Date);
    }

    private double BuildActivityLog()
    {
        if (!Settings.Current.ActivityLog || _actLog.Count == 0) return 0;
        double h = 0;
        var head = new TextBlock
        {
            Text = L.T("Selesai hari ini", "Done today"), FontSize = 11, FontWeight = FontWeight.SemiBold, Margin = new Thickness(10, 8, 0, 2),
            Foreground = new SolidColorBrush(Color.FromArgb(140, 255, 255, 255)),
        };
        PanelBody.Children.Add(head);
        h += 26;
        foreach (var e in _actLog.Take(4))
        {
            var g = new Grid { ColumnDefinitions = new ColumnDefinitions("26,*,Auto"), Height = 28, Margin = new Thickness(8, 0), Opacity = 0.75 };
            var ic = new Viewbox
            {
                Width = 13, Height = 13, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left,
                Child = new Avalonia.Controls.Shapes.Path
                {
                    Data = StreamGeometry.Parse(e.Icon), Width = 24, Height = 24, Stretch = Stretch.None,
                    Fill = e.Fill ? new SolidColorBrush(e.Tint) : null, Stroke = e.Fill ? null : new SolidColorBrush(e.Tint), StrokeThickness = 2.2,
                    StrokeLineCap = PenLineCap.Round, StrokeJoin = PenLineJoin.Round,
                },
            };
            g.Children.Add(ic);
            var t = new TextBlock { Text = e.Title, FontSize = 12, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 0, 10, 0) };
            Grid.SetColumn(t, 1);
            g.Children.Add(t);
            var mins = (int)Math.Round((e.End - e.Start).TotalMinutes);
            var when = new TextBlock
            {
                Text = L.Hm(e.Start) + "–" + L.Hm(e.End) + (mins >= 1 ? L.T($" · {mins} mnt", $" · {mins} min") : ""),
                FontSize = 11, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center, Foreground = new SolidColorBrush(Color.FromArgb(130, 255, 255, 255)),
            };
            Grid.SetColumn(when, 2);
            g.Children.Add(when);
            PanelBody.Children.Add(g);
            h += 28;
        }
        return h;
    }

    /// <summary>Pratinjau: riwayat aktivitas dan pemberitahuan yang dikelompokkan.</summary>
    public void PreviewActivityLog()
    {
        var n = DateTime.Now;
        _actLog.Clear();
        _actLog.Add(new ActLogEntry(L.T("Masak", "Cooking"), BellFill, true, Color.FromRgb(251, 146, 60), n.AddMinutes(-52), n.AddMinutes(-37)));
        _actLog.Add(new ActLogEntry(L.T("Fokus", "Focus"), BellFill, true, TimerColor, n.AddMinutes(-130), n.AddMinutes(-105)));
        _actLog.Add(new ActLogEntry("Ubuntu-24.04-desktop-amd64.iso", DownArrowStroke, false, Blue, n.AddMinutes(-160), n.AddMinutes(-141)));
    }

    public void PreviewHistoryGrouped()
    {
        _histPreview = true;
        _hist.Clear();
        LogNotice(L.T("Tangkapan layar tersimpan", "Screenshot saved"), "Screenshot 2027-01-02 101522.png", Mint, null, ShotStroke);
        LogNotice(L.T("Unduhan selesai", "Download finished"), "foto-liburan.zip · 120 MB", Blue, null, DownArrowStroke);
        LogNotice(L.T("Unduhan selesai", "Download finished"), "invoice-desember.pdf · 180 KB", Blue, null, DownArrowStroke);
        LogNotice(L.T("Build selesai", "Build finished"), L.T("Semua tes lulus · Skrip build", "All tests passed · Build script"), Mint, null, "M5,12 L10,17 L19,7");
        LogNotice(L.T("Unduhan selesai", "Download finished"), "laporan-akhir-tahun.pdf · 2,4 MB", Blue, null, DownArrowStroke);
        for (int i = 0; i < _hist.Count; i++) _hist[i] = _hist[i] with { At = DateTime.Now.AddMinutes(-3 - i * 14) };
        _histPreview = false;
        if (!_histOpen) ToggleHistory(); else { RebuildHistRows(); Apply(); }
    }

    /// <summary>Pratinjau tab Info pemantau, dengan keterangan perangkat contoh.</summary>
    public void PreviewMonitorInfo()
    {
        SystemInfo.UseSample(new HardwareInfo("12th Gen Intel(R) Core(TM) i5-1235U", "Intel(R) Iris(R) Xe Graphics", "Windows 11 24H2", 16),
            new() { new DriveSpace("C:", "Windows", 212, 476), new DriveSpace("D:", "Data", 318, 931) });
        _monInfo = true;
        PreviewMonitor();
    }
}
