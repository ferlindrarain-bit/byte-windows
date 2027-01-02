using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace ByteIsland;

/// <summary>Byte 6.0: antrean pemberitahuan dengan prioritas.</summary>
public partial class IslandView
{
    private sealed record QueuedNotice(string Title, string Sub, Color Tint, string? Fill, string? Stroke, Bitmap? Image,
                                       string? ActionLabel, Action? Action, double Seconds, int Priority, DateTime At);

    private readonly List<QueuedNotice> _queue = new();
    private QueuedNotice? _current;
    private bool _dequeuing;

    /// <summary>0 = biasa, 1 = penting, 2 = mendesak. Bisa diberikan langsung oleh pemanggil.</summary>
    private static int NoticePriorityOf(string title, Action? action)
    {
        string t = title.ToLowerInvariant();
        if (t.StartsWith("alarm") || t.Contains("waktu habis") || t.Contains("time's up") || t.StartsWith("baterai tinggal") || t.StartsWith("battery at")
            || t.StartsWith("pengingat") || t.StartsWith("reminder") || t.StartsWith("daily reminder"))
            return 2;
        return action != null ? 1 : 0;
    }

    public int QueuedNotices => _queue.Count;

    private bool QueueIfBusy(QueuedNotice n)
    {
        if (!NoticeShowing || _current == null) return false;
        bool fifo = Settings.Current.QueueOrder == "fifo";
        if (n.Priority > _current.Priority && (!fifo || n.Priority >= 2)) { RequeueCurrent(); return false; }
        // Yang sama persis tidak diantrekan dua kali.
        if (_queue.Any(q => q.Title == n.Title && q.Sub == n.Sub) || (_current.Title == n.Title && _current.Sub == n.Sub)) return true;
        _queue.Add(n);
        // Paling banyak 8 yang menunggu: yang paling lama dan paling tidak penting dibuang.
        if (_queue.Count > 8) _queue.Remove(_queue.OrderBy(q => q.Priority).ThenBy(q => q.At).First());
        LogNotice(n.Title, n.Sub, n.Tint, n.Fill, n.Stroke, n.Action);
        UpdateQueueBadge();
        return true;
    }

    /// <summary>Pemberitahuan yang sedang tampil dipotong oleh yang lain: simpan sisanya di depan antrean.</summary>
    private void RequeueCurrent()
    {
        var c = _current;
        _current = null;
        if (c == null || !NoticeShowing) return;
        double left = (_popupUntil - DateTime.Now).TotalSeconds;
        if (left < 1.5) return;
        // Waktu datang aslinya dipertahankan, supaya urutannya tetap adil.
        double sc = Settings.Current.NoticeScale > 0 ? Settings.Current.NoticeScale : 1;
        // ShowNotice memanjangkan lagi durasinya dengan skala pemberitahuan, jadi yang disimpan dibagi dulu.
        _queue.Insert(0, c with { Seconds = Math.Max(2.5, left) / sc });
    }

    private bool ShowNextQueued()
    {
        _current = null;
        // Yang sudah menunggu lebih dari 3 menit sudah basi; tetap ada di riwayat.
        _queue.RemoveAll(q => (DateTime.Now - q.At).TotalMinutes > 3);
        if (_queue.Count == 0 || Quiet && _queue.All(q => q.Priority < 2)) { _queue.Clear(); UpdateQueueBadge(); return false; }
        var next = Settings.Current.QueueOrder == "fifo" ? _queue.OrderBy(q => q.At).First() : _queue.OrderByDescending(q => q.Priority).ThenBy(q => q.At).First();
        _queue.Remove(next);
        _dequeuing = true;
        try { ShowNotice(next.Title, next.Sub, next.Tint, next.Fill, next.Stroke, next.Image, next.ActionLabel, next.Action, next.Seconds, next.Priority); }
        finally { _dequeuing = false; }
        return true;
    }

    private TextBlock? _queueBadge;
    private Border? _queueBadgeBox;

    /// <summary>Tanda "+2" di pojok pemberitahuan saat masih ada yang menunggu.</summary>
    private void UpdateQueueBadge()
    {
        if (_queueBadge == null)
        {
            _queueBadge = new TextBlock { FontSize = 10, FontWeight = FontWeight.Bold, Foreground = Brushes.White };
            _queueBadgeBox = new Border
            {
                Child = _queueBadge, CornerRadius = new CornerRadius(8), Padding = new Thickness(6, 1, 6, 2),
                HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 6, 18, 0),
                Background = new SolidColorBrush(Color.FromArgb(64, 255, 255, 255)), IsHitTestVisible = false,
            };
            Grid.SetColumnSpan(_queueBadgeBox, 3);
            NoticeLayer.Children.Add(_queueBadgeBox);
        }
        _queueBadgeBox!.IsVisible = _queue.Count > 0;
        _queueBadge.Text = "+" + _queue.Count;
        ToolTip.SetTip(NoticeLayer, _queue.Count > 0 ? L.T($"{_queue.Count} pemberitahuan lagi menunggu", $"{_queue.Count} more notices waiting") : null);
    }

    public void PreviewQueue()
    {
        ShowNotice(L.T("Unduhan selesai", "Download finished"), "laporan-akhir-tahun.pdf · 2,4 MB", Blue, null, DownArrowStroke, null, L.T("Buka", "Open"), () => { }, 60);
        ShowNotice(L.T("Waktunya minum air", "Time for some water"), L.T("Segelas air bikin tetap segar", "A glass of water keeps you fresh"), Blue, null, DropStroke, null, null, null, 60);
        ShowNotice(L.T("Tangkapan layar tersimpan", "Screenshot saved"), "Screenshot 2027-01-01.png", Mint, null, ShotStroke, null, null, null, 60);
    }
}

/// <summary>Byte 6.0: semua aktivitas yang sedang berjalan, gelembung aktivitas kedua, dan daftarnya.</summary>
public partial class IslandView
{
    public sealed record LiveActivity(string Id, string Title, string Sub, string Icon, bool Fill, Color Tint, double Progress,
                                      int Priority, bool InCompact, (string label, Action act)[] Actions);

    private const double BubbleSize = 34, BubbleGap = 7;
    public double BubbleExtent => Settings.Current.ActivityBubble ? BubbleSize + BubbleGap + 4 : 0;
    private const string ActListStroke = "M8,6 H20 M8,12 H20 M8,18 H20 M4,6 H4.01 M4,12 H4.01 M4,18 H4.01";
    private const string RecDotFill = "M12,6 A6,6 0 1 1 11.99,6 Z";
    private const string CamStroke = "M3.5,7.5 H14.5 V16.5 H3.5 Z M14.5,10.5 L20.5,7.5 V16.5 L14.5,13.5";

    /// <summary>Semua aktivitas yang sedang berjalan, yang paling penting lebih dulu.</summary>
    public List<LiveActivity> CurrentActivities()
    {
        var list = new List<LiveActivity>();
        var now = DateTime.Now;
        if (TimerRunning)
        {
            double total = Math.Max(1, _timerMinutes * 60.0);
            string name = _timerLabel is { Length: > 0 } tl ? tl
                        : _timerKind switch { TimerKind.Focus => L.T("Fokus", "Focus"), TimerKind.Break => L.T("Istirahat", "Break"), _ => L.T("Timer", "Timer") };
            list.Add(new("timer", name, FmtTimer(TimerRemaining) + L.T($" lagi dari {Minutes(_timerMinutes)}", $" left of {Minutes(_timerMinutes)}"),
                BellFill, true, TimerColor, 1 - TimerRemaining.TotalSeconds / total, 3, !BubbleTakesTimer,
                new (string, Action)[] { (L.T("+5 mnt", "+5 min"), () => ExtendTimer(5)), (L.T("Batal", "Cancel"), CancelTimer) }));
        }
        if (StopwatchActive)
            list.Add(new("stopwatch", L.T("Stopwatch", "Stopwatch"), FmtStopwatch(StopwatchElapsed) + (_laps.Count > 0 ? $" · {_laps.Count} lap" : ""),
                StopwatchStroke, false, SwBlue, StopwatchElapsed.TotalSeconds % 60 / 60, 3, !BubbleTakesTimer,
                new (string, Action)[] { (_swRunning ? L.T("Jeda", "Pause") : L.T("Lanjut", "Resume"), PauseStopwatch), ("Lap", AddLap), (L.T("Selesai", "Stop"), StopStopwatch) }));
        if (_media is { } m)
            list.Add(new("media", m.Title is { Length: > 0 } t ? t : L.T("Lagu", "Music"), (m.Artist ?? "") + (m.IsPlaying ? "" : L.T(" · dijeda", " · paused")),
                SongStroke, false, _accent, m.Duration > TimeSpan.Zero ? Math.Clamp(m.CurrentPosition.TotalSeconds / m.Duration.TotalSeconds, 0, 1) : -1, m.IsPlaying ? 2 : 1, true,
                new (string, Action)[] { (m.IsPlaying ? L.T("Jeda", "Pause") : L.T("Putar", "Play"), () => { if (_src != null) _ = _src.PlayPauseAsync(); }), (L.T("Berikutnya", "Next"), () => { if (_src != null) _ = _src.NextAsync(); }) }));
        if (_sleepAt is { } sa && sa > now)
            list.Add(new("sleep", L.T("Pengatur waktu tidur", "Sleep timer"), L.T($"Lagu berhenti pukul {ClockOf(sa)}", $"Music stops at {ClockOf(sa)}"),
                MoonFill, true, Violet, 1 - (sa - now).TotalMinutes / Math.Max(1, _sleepMinutes), 1, false,
                new (string, Action)[] { (L.T("Batal", "Cancel"), CancelSleepTimer) }));
        if (_dl is { } d)
            list.Add(new("download", d.Count > 1 ? L.T($"{d.Count} unduhan", $"{d.Count} downloads") : L.T("Mengunduh", "Downloading"), d.Name + " · " + DlShort(d),
                DownArrowStroke, false, Blue, -1, 1, Settings.Current.DownloadProgress, Array.Empty<(string, Action)>()));
        if (_privacy.Mic && !_micMuted)
            list.Add(new("mic", L.T("Mikrofon dipakai", "Microphone in use"), string.IsNullOrWhiteSpace(_privacy.MicApp) ? L.T("Ada aplikasi yang sedang mendengarkan", "An app is listening") : _privacy.MicApp,
                RecDotFill, true, Color.FromRgb(255, 159, 10), -1, 2, Settings.Current.PrivacyIndicator,
                new (string, Action)[] { (L.T("Bisukan", "Mute"), () => _src?.SetMicMuted(true)) }));
        if (_privacy.Camera)
            list.Add(new("camera", L.T("Kamera dipakai", "Camera in use"), string.IsNullOrWhiteSpace(_privacy.CameraApp) ? L.T("Ada aplikasi yang memakai kamera", "An app is using the camera") : _privacy.CameraApp,
                CamStroke, false, Mint, -1, 2, Settings.Current.PrivacyIndicator, Array.Empty<(string, Action)>()));
        if (Quiet)
            list.Add(new("quiet", L.T("Jangan Ganggu", "Do Not Disturb"), Settings.Current.DndUntil is { } du && du > now ? L.T($"Sampai {ClockOf(du)}", $"Until {ClockOf(du)}") : L.T("Pemberitahuan ditahan", "Notices are held"),
                MoonFill, true, Color.FromArgb(200, 255, 255, 255), -1, 0, true,
                new (string, Action)[] { (L.T("Matikan", "Turn off"), () => MenuAction?.Invoke("dndoff")) }));
        list.AddRange(ExternalActivities());
        list.AddRange(CalendarActivities());
        // 7.0: aktivitas yang disematkan selalu paling depan (dan mengisi gelembung).
        var pin = Settings.Current.PinnedActivity;
        return list.OrderByDescending(a => pin != null && a.Id == pin ? 99 : a.Priority).ToList();
    }

    /// <summary>Saat baris lirik tampil di pulau kecil, timer pindah ke gelembung, supaya liriknya tidak hilang.</summary>
    private bool BubbleTakesTimer => Settings.Current.ActivityBubble && CompactShowsLyricsRaw && (TimerRunning || StopwatchActive);

    private LiveActivity? _bubbleAct;

    /// <summary>Pilih aktivitas untuk gelembung: yang paling penting dan belum terlihat di pulau kecil.</summary>
    private void UpdateBubble()
    {
        bool compact = _active == CompactLayer && !_hover && _popup == Popup.None;
        LiveActivity? pick = null;
        int more = 0;
        if (compact && Settings.Current.ActivityBubble )
        {
            var hidden = CurrentActivities().Where(a => !a.InCompact).ToList();
            pick = hidden.FirstOrDefault();
            more = Math.Max(0, hidden.Count - 1);
        }
        _bubbleAct = pick;
        if (pick != null) Bubble.Set(pick.Icon, pick.Fill, pick.Tint, pick.Progress, more > 0 ? "+" + more : null);
        double target = pick != null ? BubbleSize : 0;
        if (_bub.Target != target)
        {
            if (AnimationsEnabled && !Calm) _bub.Set(target, target > 0 ? 0.42 : 0.3, target > 0 ? 0.62 : 1);
            else _bub.Snap(target);
            Kick();
        }
        ToolTip.SetTip(Bubble, pick == null ? null : pick.Title + " · " + pick.Sub + (more > 0 ? L.T($"\n{more} aktivitas lain. Klik untuk melihat semua.", $"\n{more} more. Click to see all.") : L.T("\nKlik untuk melihat semua aktivitas.", "\nClick to see all activities.")));
    }

    private void TickV6(DateTime now)
    {
        CheckResume(now);
        // Cincin kemajuan di gelembung ikut berjalan.
        if (_active == CompactLayer) UpdateBubble();
        TickExternal(now);
        TickMonitor(now);
        TrackActivityLog(now);
        TickCalendar(now);
        CheckAutoTheme(now);
    }

    public static Color HexOr(string? hex, Color fallback) => hex != null && Color.TryParse(hex.Trim(), out var c) ? Color.FromRgb(c.R, c.G, c.B) : fallback;

    private string _lastTheme = "";
    /// <summary>Gaya malam: cek tiap menit apakah gaya yang berlaku berganti.</summary>
    private void CheckAutoTheme(DateTime now)
    {
        if (now.Second != 5) return;
        var t = Settings.Current.EffectiveTheme;
        if (t == _lastTheme) return;
        bool first = _lastTheme.Length == 0;
        _lastTheme = t;
        if (!first) ApplyAccent();
    }

    private bool OverBubble(Point p) => Surface.BubbleRect.Width > 4 && Surface.BubbleRect.Inflate(2).Contains(p);

    private double BuildActivities()
    {
        var acts = CurrentActivities();
        PanelHeader(L.T($"Aktivitas · {acts.Count}", $"Activities · {acts.Count}"), ActListStroke, Color.FromArgb(220, 255, 255, 255));
        // Aktivitas buatan sendiri bisa dimulai dari sini.
        foreach (var t in Settings.Current.CustomActs.Take(3))
        {
            var tt = t;
            Named(PanelChip("+ " + (t.Name.Length > 12 ? t.Name[..12] : t.Name), () => StartCustomActivity(tt)),
                  t.Minutes > 0 ? L.T($"Mulai {t.Name} ({t.Minutes} menit)", $"Start {t.Name} ({t.Minutes} min)") : L.T($"Mulai {t.Name}", $"Start {t.Name}"));
        }
        if (acts.Count == 0)
        {
            double lh = BuildActivityLog();
            if (lh > 0) return 8 + lh;
            var t = Dim(L.T("Tidak ada yang sedang berjalan. Timer, stopwatch, lagu, unduhan, dan aktivitas dari aplikasi lain tampil di sini.",
                            "Nothing is running. Timers, the stopwatch, music, downloads, and activities from other apps show here."), 12, 170);
            t.TextWrapping = TextWrapping.Wrap; t.MaxLines = 3;
            t.Margin = new Thickness(8, 2, 8, 4);
            PanelBody.Children.Add(t);
            return 52;
        }
        double h = 0;
        foreach (var a in acts.Take(7))
        {
            var g = new Grid { ColumnDefinitions = new ColumnDefinitions("34,*,Auto"), Height = 44, Margin = new Thickness(6, 0) };
            var ring = new BubbleView { Width = 30, Height = 30, VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false };
            ring.Area = new Rect(0, 0, 30, 30);
            ring.Set(a.Icon, a.Fill, a.Tint, a.Progress, null);
            // 7.0: klik lingkarannya untuk menyematkan aktivitas ini supaya selalu tampil duluan.
            bool pinned = Settings.Current.PinnedActivity == a.Id;
            var ringHost = new Border { Child = ring, Background = Brushes.Transparent, Cursor = new Cursor(StandardCursorType.Hand) };
            var aid = a.Id;
            if (aid != "quiet")
            {
                ToolTip.SetTip(ringHost, pinned ? L.T("Lepas sematan", "Unpin") : L.T("Sematkan: selalu tampil duluan", "Pin: always shown first"));
                ringHost.PointerReleased += (_, e) =>
                {
                    if (e.InitialPressMouseButton != MouseButton.Left) return;
                    e.Handled = true;
                    Settings.Current.PinnedActivity = Settings.Current.PinnedActivity == aid ? null : aid;
                    Settings.SaveQuiet();
                    RebuildPanel(); UpdateBubble(); Apply();
                };
            }
            g.Children.Add(ringHost);
            var txt = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 6, 0) };
            txt.Children.Add(new TextBlock { Text = (pinned ? "● " : "") + a.Title, FontSize = 12.5, FontWeight = FontWeight.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis, MaxLines = 1 });
            txt.Children.Add(Dim(a.Sub + (pinned ? L.T(" · disematkan", " · pinned") : ""), 11, 150));
            Grid.SetColumn(txt, 1);
            g.Children.Add(txt);
            var btns = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, VerticalAlignment = VerticalAlignment.Center };
            foreach (var (label, act) in a.Actions.Take(3))
            {
                var b = new Button { Content = label, FontSize = 11, Padding = new Thickness(8, 3) };
                b.Classes.Add("chip");
                b.Click += (_, _) => { try { act(); } catch { } DispatcherRun(() => { if (_panel == PanelKind.Activities) { RebuildPanel(); Apply(); } }, 0.15); };
                btns.Children.Add(b);
            }
            Grid.SetColumn(btns, 2);
            g.Children.Add(btns);
            PanelBody.Children.Add(g);
            h += 44;
        }
        if (acts.Count > 7) { var more = Dim(L.T($"dan {acts.Count - 7} lainnya", $"and {acts.Count - 7} more"), 11, 140); more.Margin = new Thickness(10, 0); PanelBody.Children.Add(more); h += 18; }
        h += BuildActivityLog();
        return h + 4;
    }

    public void PreviewActivities() { if (_panel != PanelKind.Activities) TogglePanel(PanelKind.Activities); else { RebuildPanel(); Apply(); } }
}
