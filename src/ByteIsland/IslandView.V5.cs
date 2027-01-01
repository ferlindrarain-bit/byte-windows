using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using ByteIsland.Services;

namespace ByteIsland;

// Byte 5.0: panel kalender, riwayat lagu, jam dunia, dan lap stopwatch.
public partial class IslandView
{
    public enum PanelKind { None, Calendar, Songs, Clocks, Laps, Activities, Monitor }

    private PanelKind _panel = PanelKind.None;
    private double _panelH = 160;
    private bool _panelHadPointer;
    private DateTime _panelOpenedAt, _panelLeftAt = DateTime.MaxValue;
    private int _calMonthOffset;

    private const string CalStroke = "M4.5,6 H19.5 V20 H4.5 Z M4.5,10 H19.5 M8.5,3.5 V7.5 M15.5,3.5 V7.5";
    private const string SongStroke = "M9,18 V6 L19,4 V16 M9,18 A2.5,2.5 0 1 1 9,17.99 M19,16 A2.5,2.5 0 1 1 19,15.99";
    private const string GlobeStroke = "M12,3 A9,9 0 1 1 11.99,3 Z M3,12 H21 M12,3 C8.5,7 8.5,17 12,21 M12,3 C15.5,7 15.5,17 12,21";
    private const string LapStroke = "M6,21 V4 M6,4 H17 L15,8 L17,12 H6";

    public PanelKind OpenPanelKind => _panel;
    private static readonly FontFeatureCollection TnumFeatures = new() { FontFeature.Parse("tnum") };

    public void TogglePanel(PanelKind kind)
    {
        if (_panel == kind) { ClosePanel(); return; }
        if (_notesOpen) CloseNotes();
        if (_clipOpen) CloseClipHistory();
        if (_ccOpen) CloseControl();
        if (_histOpen) CloseHistory();
        _panel = kind;
        _calMonthOffset = 0;
        _panelHadPointer = _pointerInside;
        _panelLeftAt = DateTime.MaxValue;
        _panelOpenedAt = DateTime.Now;
        _popup = Popup.None;
        RebuildPanel();
        Apply();
    }

    public void ClosePanel()
    {
        if (_panel == PanelKind.None) return;
        _panel = PanelKind.None;
        _hover = false;
        _suppressHover = _pointerInside;
        _suppressSince = DateTime.Now;
        Apply();
    }

    private void TickPanel(DateTime now)
    {
        if (_panel == PanelKind.None) return;
        bool inside = _pointerInside || PanelLayer.IsPointerOver;
        if (inside) { _panelHadPointer = true; _panelLeftAt = DateTime.MaxValue; }
        else if (_panelHadPointer && _panelLeftAt == DateTime.MaxValue) _panelLeftAt = now;
        if ((_panelHadPointer && !inside && (now - _panelLeftAt).TotalSeconds > 0.8)
            || (!_panelHadPointer && (now - _panelOpenedAt).TotalSeconds > 10))
            ClosePanel();
        // Jam dunia dan lap stopwatch ikut bergerak.
        else if ((_panel is PanelKind.Clocks or PanelKind.Laps or PanelKind.Activities or PanelKind.Monitor) && now.Millisecond < 520 && now.Second != _panelSec)
        {
            _panelSec = now.Second;
            double before = _panelH;
            RebuildPanel();
            // Isi panel bisa bertambah (misalnya angka pemantau baru terbaca): ikuti tingginya.
            if (Math.Abs(before - _panelH) > 0.5) Apply();
        }
    }
    private int _panelSec = -1;

    private void RebuildPanel()
    {
        PanelBody.Children.Clear();
        PanelActions.Children.Clear();
        double h = 44 + 10;
        switch (_panel)
        {
            case PanelKind.Calendar: h += BuildCalendar(); break;
            case PanelKind.Songs: h += BuildSongs(); break;
            case PanelKind.Clocks: h += BuildClocks(); break;
            case PanelKind.Laps: h += BuildLaps(); break;
            case PanelKind.Activities: h += BuildActivities(); break;
            case PanelKind.Monitor: h += BuildMonitor(); break;
        }
        _panelH = Math.Min(h, 470);
    }

    /// <summary>Judul panel berganti sebentar (misalnya "Tanggal tersalin"), lalu kembali seperti semula.</summary>
    private void FlashPanelTitle(string text)
    {
        var kind = _panel;
        PanelTitle.Text = text;
        DispatcherRun(() => { if (_panel == kind) RebuildPanel(); }, 1.6);
    }

    private void PanelHeader(string title, string icon, Color tint)
    {
        PanelTitle.Text = title;
        PanelIcon.Data = StreamGeometry.Parse(icon);
        PanelIcon.Stroke = new SolidColorBrush(tint);
    }

    private Button PanelChip(string label, Action act)
    {
        var b = new Button { Content = label, VerticalAlignment = VerticalAlignment.Center };
        b.Classes.Add("chip");
        b.Click += (_, _) => act();
        PanelActions.Children.Add(b);
        return b;
    }

    /// <summary>Beri nama untuk pembaca layar dan keterangan saat kursor diarahkan.</summary>
    private static Button Named(Button b, string name)
    {
        Avalonia.Automation.AutomationProperties.SetName(b, name);
        ToolTip.SetTip(b, name);
        return b;
    }

    /// <summary>Geser kalender sebulan, paling jauh dua tahun ke depan atau ke belakang.</summary>
    private void ShiftCalendar(int by)
    {
        int next = Math.Clamp(_calMonthOffset + by, -24, 24);
        if (next == _calMonthOffset) return;
        _calMonthOffset = next;
        RebuildPanel();
        Apply();
    }

    private static TextBlock Dim(string text, double size = 11.5, byte alpha = 140) => new()
    {
        Text = text, FontSize = size, Foreground = new SolidColorBrush(Color.FromArgb(alpha, 255, 255, 255)),
        TextTrimming = TextTrimming.CharacterEllipsis, MaxLines = 1, VerticalAlignment = VerticalAlignment.Center,
    };

    // ================= Kalender bulan (Ctrl+Alt+K) =================
    private static readonly Color HolidayRed = Color.FromRgb(248, 113, 113);

    private double BuildCalendar()
    {
        var today = DateTime.Today;
        var first = new DateTime(today.Year, today.Month, 1).AddMonths(_calMonthOffset);
        PanelHeader(first.ToString(L.En ? "MMMM yyyy" : "MMMM yyyy", L.Culture), CalStroke, Violet);
        Named(PanelChip("‹", () => ShiftCalendar(-1)), L.T("Bulan sebelumnya", "Previous month"));
        if (_calMonthOffset != 0) Named(PanelChip(L.T("Hari ini", "Today"), () => { _calMonthOffset = 0; RebuildPanel(); Apply(); }), L.T("Kembali ke bulan ini", "Back to this month"));
        Named(PanelChip("›", () => ShiftCalendar(1)), L.T("Bulan berikutnya", "Next month"));

        // Senin di kiri, seperti kalender Indonesia.
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*,*,*,*,*,*,24"), Margin = new Thickness(6, 0, 6, 0) };
        string[] names = L.En ? new[] { "Mo", "Tu", "We", "Th", "Fr", "Sa", "Su" } : new[] { "Sn", "Sl", "Rb", "Km", "Jm", "Sb", "Mg" };
        int rows = 1;
        grid.RowDefinitions.Add(new RowDefinition(20, GridUnitType.Pixel));
        for (int c = 0; c < 7; c++)
        {
            var t = Dim(names[c], 10.5, 120);
            t.HorizontalAlignment = HorizontalAlignment.Center;
            if (c == 6) t.Foreground = new SolidColorBrush(Color.FromArgb(170, HolidayRed.R, HolidayRed.G, HolidayRed.B));
            Grid.SetColumn(t, c);
            grid.Children.Add(t);
        }
        var wk = Dim(L.T("Pk", "Wk"), 9.5, 80);
        wk.HorizontalAlignment = HorizontalAlignment.Right;
        Grid.SetColumn(wk, 7);
        grid.Children.Add(wk);
        int lead = ((int)first.DayOfWeek + 6) % 7;
        int days = DateTime.DaysInMonth(first.Year, first.Month);
        var hols = Holidays.For(first.Year).Where(x => x.Date.Month == first.Month).ToList();
        for (int d = 1; d <= days; d++)
        {
            int idx = lead + d - 1, r = idx / 7 + 1, c = idx % 7;
            while (rows <= r) { grid.RowDefinitions.Add(new RowDefinition(28, GridUnitType.Pixel)); rows++; }
            var date = new DateTime(first.Year, first.Month, d);
            var hol = hols.FirstOrDefault(x => x.Date == date);
            bool isToday = date == today;
            var tb = new TextBlock
            {
                Text = d.ToString(), FontSize = 12.5, FontWeight = isToday ? FontWeight.Bold : FontWeight.Medium,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                Foreground = isToday ? Brushes.Black : hol != null || c == 6 ? new SolidColorBrush(HolidayRed) : Brushes.White,
            };
            var cell = new Border
            {
                Width = 26, Height = 26, CornerRadius = new CornerRadius(13), Child = tb,
                Background = isToday ? new SolidColorBrush(_accent) : Brushes.Transparent,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            };
            // Dua hari libur bisa jatuh di tanggal yang sama (misalnya Natal dan Isra Mikraj 2027).
            if (hol != null) ToolTip.SetTip(cell, string.Join("\n", hols.Where(x => x.Date == date).Select(x => x.Name + (x.Estimated ? L.T(" (perkiraan)", " (estimated)") : ""))));
            // Klik tanggal: salin tanggal lengkapnya, misalnya "Rabu, 30 Desember 2026".
            string full = date.ToString(L.En ? "dddd, MMMM d, yyyy" : "dddd, d MMMM yyyy", L.Culture);
            Avalonia.Automation.AutomationProperties.SetName(cell, full + (hol != null ? ", " + hol.Name : ""));
            cell.Cursor = new Cursor(StandardCursorType.Hand);
            cell.PointerReleased += (_, ev) =>
            {
                if (ev.InitialPressMouseButton != MouseButton.Left) return;
                _ = CopyText(full);
                FlashPanelTitle(L.T("Tanggal tersalin", "Date copied"));
            };
            if (!isToday) { cell.PointerEntered += (_, _) => cell.Background = new SolidColorBrush(Color.FromArgb(26, 255, 255, 255)); cell.PointerExited += (_, _) => cell.Background = Brushes.Transparent; }
            // Acara dari kalender iCal (6.0): titik kecil di bawah tanggal, daftar acaranya di keterangan.
            var evs = EventsOn(date);
            if (evs.Count > 0)
            {
                var dot = new Border { Width = 4, Height = 4, CornerRadius = new CornerRadius(2), Background = new SolidColorBrush(CalBlue), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, -1), IsHitTestVisible = false };
                Grid.SetRow(dot, r); Grid.SetColumn(dot, c);
                grid.Children.Add(dot);
                var evText = string.Join("\n", evs.Take(5).Select(e => (e.AllDay ? "" : ClockOf(e.Start) + " ") + e.Title));
                ToolTip.SetTip(cell, (ToolTip.GetTip(cell) is string old ? old + "\n" : "") + evText);
            }
            Grid.SetRow(cell, r);
            Grid.SetColumn(cell, c);
            grid.Children.Add(cell);
            if (c == 0 || d == 1)
            {
                var w = Dim(Holidays.Week(date).ToString(), 9.5, 80);
                w.HorizontalAlignment = HorizontalAlignment.Right;
                Grid.SetRow(w, r);
                Grid.SetColumn(w, 7);
                grid.Children.Add(w);
            }
        }
        PanelBody.Children.Add(grid);
        double h = 20 + (rows - 1) * 28 + 6;

        // Hari libur bulan ini, hari libur berikutnya, dan hitung mundur.
        var lines = new List<(string, Color)>();
        // Acara berikutnya dari kalender iCal (paling banyak 3).
        if (_calMonthOffset == 0)
            foreach (var e in IcsCalendar.Events.Where(e => e.End > DateTime.Now).Take(3))
                lines.Add(((e.Start.Date == today ? L.T("Hari ini", "Today") : e.Start.Date == today.AddDays(1) ? L.T("Besok", "Tomorrow") : e.Start.ToString(L.En ? "ddd MMM d" : "ddd d MMM", L.Culture))
                           + (e.AllDay ? "" : " " + ClockOf(e.Start)) + " · " + e.Title, CalBlue));
        foreach (var x in hols)
            lines.Add(($"{x.Date.Day} · {x.Name}{(x.Estimated ? L.T(" (perkiraan)", " (estimated)") : "")}", HolidayRed));
        if (_calMonthOffset == 0)
        {
            if (hols.All(x => x.Date < today) && Holidays.Next(today) is { } next)
                lines.Add((L.T($"Libur berikutnya: {next.Name}, {next.Date.ToString("d MMMM", L.Culture)}", $"Next holiday: {next.Name}, {next.Date.ToString("MMMM d", L.Culture)}"), HolidayRed));
            if (Settings.Current.RamadanCountdown && Holidays.NextRamadan(today) is { } ram && !IsRamadan(today))
            {
                int left = (int)(ram - today).TotalDays;
                if (left <= 120) lines.Add((L.T($"Ramadan sekitar {left} hari lagi", $"Ramadan in about {left} days"), PrayerGreen));
            }
            foreach (var (name, date) in CountdownList())
            {
                int left = (int)(date - today).TotalDays;
                if (left >= 0) lines.Add((left == 0 ? L.T($"Hari ini: {name}", $"Today: {name}") : L.T($"{left} hari lagi: {name}", $"{left} days to go: {name}"), Gold));
            }
            if (Settings.Current.MoonPhase)
            {
                double ph = Holidays.MoonPhase(DateTime.Now);
                lines.Add((Holidays.MoonName(ph) + " · " + (HijriText(today, false)), Color.FromRgb(203, 213, 225)));
            }
        }
        foreach (var (text, color) in lines.Take(6))
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(8, 4, 8, 0) };
            row.Children.Add(new Border { Width = 6, Height = 6, CornerRadius = new CornerRadius(3), Background = new SolidColorBrush(color), VerticalAlignment = VerticalAlignment.Center });
            var t = Dim(text, 11.5, 200);
            t.MaxWidth = 300;
            row.Children.Add(t);
            PanelBody.Children.Add(row);
            h += 19.5;
        }
        return h + 2;
    }

    /// <summary>Hitung mundur dari Pengaturan: yang lama (satu acara) dan yang baru (sampai 3).</summary>
    private static List<(string Name, DateTime Date)> CountdownList()
    {
        var s = Settings.Current;
        var list = new List<(string, DateTime)>();
        if (!string.IsNullOrWhiteSpace(s.CountdownName) && s.CountdownDate is { } cd) list.Add((s.CountdownName!, cd.Date));
        foreach (var e in s.Countdowns)
        {
            var parts = e.Split('|', 2);
            if (parts.Length == 2 && DateTime.TryParseExact(parts[0], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) && parts[1].Trim().Length > 0)
                list.Add((parts[1].Trim(), d));
        }
        return list.OrderBy(x => x.Item2).ToList();
    }

    // ================= Riwayat lagu hari ini (Ctrl+Alt+L) =================
    private string? _lastLoggedSong;

    /// <summary>Catat lagu yang diputar: jam, judul, artis. Hanya hari ini, paling banyak 30.</summary>
    private void LogSong(MediaInfo m)
    {
        if (App.PreviewMode || string.IsNullOrWhiteSpace(m.Title) || !m.IsPlaying) return;
        // Iklan dan nama aplikasi saja (misalnya "Spotify" saat jeda) tidak dicatat.
        if (m.Title.Trim() is "Advertisement" or "Iklan" or "Spotify" or "Spotify Free" or "Spotify Premium") return;
        string key = m.Title + "\u0001" + m.Artist;
        if (key == _lastLoggedSong) return;
        _lastLoggedSong = key;
        var s = Settings.Current;
        if (s.SongDay.Date != DateTime.Today) { s.SongDay = DateTime.Today; s.SongLog.Clear(); }
        s.SongLog.Insert(0, $"{DateTime.Now:HH:mm}|{m.Title.Replace('|', '/')}|{m.Artist.Replace('|', '/')}");
        if (s.SongLog.Count > 30) s.SongLog.RemoveRange(30, s.SongLog.Count - 30);
        // Artis minggu ini, dimulai hari Senin.
        var monday = DateTime.Today.AddDays(-(((int)DateTime.Today.DayOfWeek + 6) % 7));
        if (s.ArtistWeekStart.Date != monday) { s.ArtistWeekStart = monday; s.ArtistWeek.Clear(); }
        if (!string.IsNullOrWhiteSpace(m.Artist))
        {
            s.ArtistWeek[m.Artist] = (s.ArtistWeek.TryGetValue(m.Artist, out var n) ? n : 0) + 1;
            if (s.ArtistWeek.Count > 40)
                foreach (var k in s.ArtistWeek.OrderBy(x => x.Value).Take(s.ArtistWeek.Count - 40).Select(x => x.Key).ToList()) s.ArtistWeek.Remove(k);
        }
        Settings.SaveQuiet();
    }

    public static int SongsToday => Settings.Current.SongDay.Date == DateTime.Today ? Settings.Current.SongLog.Count : 0;

    public static string? TopArtistWeek
    {
        get
        {
            var s = Settings.Current;
            var monday = DateTime.Today.AddDays(-(((int)DateTime.Today.DayOfWeek + 6) % 7));
            if (s.ArtistWeekStart.Date != monday || s.ArtistWeek.Count == 0) return null;
            var top = s.ArtistWeek.OrderByDescending(x => x.Value).First();
            return $"{top.Key} ({top.Value}×)";
        }
    }

    private double BuildSongs()
    {
        var s = Settings.Current;
        var list = s.SongDay.Date == DateTime.Today ? s.SongLog : new List<string>();
        PanelHeader(L.T($"Lagu hari ini · {list.Count}", $"Songs today · {list.Count}"), SongStroke, Mint);
        if (list.Count > 0) Named(PanelChip(L.T("Bersihkan", "Clear"), () => { s.SongLog.Clear(); Settings.Save(); RebuildPanel(); Apply(); }), L.T("Hapus riwayat lagu hari ini", "Clear today's song history"));
        if (list.Count == 0)
        {
            var t = Dim(L.T("Belum ada lagu hari ini. Lagu yang diputar akan tercatat di sini, hanya di komputermu.", "No songs yet today. Songs you play show up here, kept only on your computer."), 12, 170);
            t.TextWrapping = TextWrapping.Wrap; t.MaxLines = 3; t.Margin = new Thickness(8, 2, 8, 4);
            PanelBody.Children.Add(t);
            return 50;
        }
        double h = 0;
        foreach (var e in list.Take(30))
        {
            var p = e.Split('|');
            if (p.Length < 3) continue;
            var g = new Grid { ColumnDefinitions = new ColumnDefinitions("42,*"), Height = 36, Background = Brushes.Transparent, Cursor = new Cursor(StandardCursorType.Hand) };
            var time = Dim(DateTime.TryParseExact(p[0], "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var at) ? ClockOf(at) : p[0], 11, 120);
            g.Children.Add(time);
            var col = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            col.Children.Add(new TextBlock { Text = p[1], FontSize = 12.5, FontWeight = FontWeight.Medium, TextTrimming = TextTrimming.CharacterEllipsis, MaxLines = 1 });
            if (p[2].Length > 0) col.Children.Add(Dim(p[2], 10.5, 130));
            Grid.SetColumn(col, 1);
            g.Children.Add(col);
            var title = p[2].Length > 0 ? $"{p[1]} - {p[2]}" : p[1];
            ToolTip.SetTip(g, L.T("Klik untuk menyalin judul dan penyanyi", "Click to copy the title and artist"));
            g.PointerReleased += (_, ev) =>
            {
                if (ev.InitialPressMouseButton != MouseButton.Left) return;
                _ = CopyText(title);
                ClosePanel();
                SetActIcon(null, SongStroke, Mint);
                SetActText(L.T("Judul tersalin", "Title copied"), p[1], Mint);
                Pop(Popup.Activity, 1.6);
            };
            var row = new Border { Child = g, Padding = new Thickness(8, 0), CornerRadius = new CornerRadius(10) };
            row.PointerEntered += (_, _) => row.Background = new SolidColorBrush(Color.FromArgb(18, 255, 255, 255));
            row.PointerExited += (_, _) => row.Background = Brushes.Transparent;
            PanelBody.Children.Add(row);
            h += 38;
        }
        if (TopArtistWeek is { } top)
        {
            var t = Dim(L.T("Paling sering minggu ini: ", "Most played this week: ") + top, 11, 140);
            t.Margin = new Thickness(8, 6, 8, 0);
            PanelBody.Children.Add(t);
            h += 22;
        }
        return h;
    }

    // ================= Jam dunia (sampai 3 kota) =================
    public static readonly (string id, string name)[] ZoneChoices =
    {
        ("Asia/Jakarta", "Jakarta"), ("Asia/Makassar", "Makassar"), ("Asia/Jayapura", "Jayapura"),
        ("Asia/Singapore", "Singapura"), ("Asia/Kuala_Lumpur", "Kuala Lumpur"), ("Asia/Tokyo", "Tokyo"), ("Asia/Seoul", "Seoul"),
        ("Asia/Shanghai", "Beijing"), ("Asia/Riyadh", "Mekah"), ("Asia/Dubai", "Dubai"), ("Asia/Kolkata", "New Delhi"),
        ("Europe/London", "London"), ("Europe/Paris", "Paris"), ("Europe/Amsterdam", "Amsterdam"), ("Europe/Berlin", "Berlin"),
        ("America/New_York", "New York"), ("America/Chicago", "Chicago"), ("America/Los_Angeles", "Los Angeles"),
        ("Australia/Sydney", "Sydney"), ("Australia/Perth", "Perth"), ("Pacific/Auckland", "Auckland"),
    };

    public static TimeZoneInfo? Zone(string id)
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
        catch
        {
            try { return TimeZoneInfo.TryConvertIanaIdToWindowsId(id, out var w) ? TimeZoneInfo.FindSystemTimeZoneById(w) : null; }
            catch { return null; }
        }
    }

    private static List<(string Name, TimeZoneInfo Zone)> WorldClocks()
    {
        var s = Settings.Current;
        var list = new List<(string, TimeZoneInfo)>();
        if (!string.IsNullOrEmpty(s.SecondZone) && Zone(s.SecondZone!) is { } z0) list.Add((s.SecondZoneName ?? s.SecondZone!, z0));
        foreach (var e in s.WorldZones)
        {
            var p = e.Split('|', 2);
            if (Zone(p[0]) is { } z && !list.Any(x => x.Item2.Id == z.Id)) list.Add((p.Length > 1 ? p[1] : p[0], z));
        }
        return list.Take(4).ToList();
    }

    private double BuildClocks()
    {
        PanelHeader(L.T("Jam dunia", "World clocks"), GlobeStroke, Blue);
        Named(PanelChip(L.T("Atur", "Edit"), () => { ClosePanel(); MenuAction?.Invoke("settings-extra"); }), L.T("Pilih kota di Pengaturan", "Pick cities in Settings"));
        var clocks = WorldClocks();
        if (clocks.Count == 0)
        {
            var t = Dim(L.T("Pilih sampai 3 kota di Pengaturan, Ekstra, Jam dunia.", "Pick up to 3 cities in Settings, Extras, World clocks."), 12, 170);
            t.TextWrapping = TextWrapping.Wrap; t.MaxLines = 2; t.Margin = new Thickness(8, 2, 8, 4);
            PanelBody.Children.Add(t);
            return 44;
        }
        double h = 0;
        var nowUtc = DateTime.UtcNow;
        var local = DateTime.Now;
        foreach (var (name, zone) in clocks)
        {
            var t = TimeZoneInfo.ConvertTimeFromUtc(nowUtc, zone);
            double diff = Math.Round((t - local).TotalHours * 2) / 2;
            string dayNote = t.Date > local.Date ? L.T("besok", "tomorrow") : t.Date < local.Date ? L.T("kemarin", "yesterday") : L.T("hari ini", "today");
            string diffText = diff == 0 ? L.T("sama", "same time") : (diff > 0 ? "+" : "") + diff.ToString("0.#", L.Culture) + L.T(" jam", " h");
            bool night = t.Hour < 6 || t.Hour >= 19;
            var g = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), Height = 46, Margin = new Thickness(8, 0), Background = Brushes.Transparent, Cursor = new Cursor(StandardCursorType.Hand) };
            // Klik baris: salin "Tokyo 11.19 (besok)".
            string copyText = $"{name} {ClockOf(t)}" + (dayNote != L.T("hari ini", "today") ? $" ({dayNote})" : "");
            ToolTip.SetTip(g, L.T("Klik untuk menyalin jamnya", "Click to copy the time"));
            Avalonia.Automation.AutomationProperties.SetName(g, $"{name}, {ClockOf(t)}, {dayNote}, {diffText}");
            g.PointerReleased += (_, ev) => { if (ev.InitialPressMouseButton == MouseButton.Left) { _ = CopyText(copyText); FlashPanelTitle(L.T("Jam tersalin", "Time copied")); } };
            var dot = new Border { Width = 8, Height = 8, CornerRadius = new CornerRadius(4), Margin = new Thickness(0, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center,
                                   Background = new SolidColorBrush(night ? Color.FromRgb(129, 140, 248) : Gold) };
            ToolTip.SetTip(dot, night ? L.T("Malam", "Night") : L.T("Siang", "Day"));
            g.Children.Add(dot);
            var col = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            col.Children.Add(new TextBlock { Text = name, FontSize = 13, FontWeight = FontWeight.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis, MaxLines = 1 });
            col.Children.Add(Dim($"{dayNote} · {diffText}", 11, 130));
            Grid.SetColumn(col, 1);
            g.Children.Add(col);
            var clock = new TextBlock { Text = ClockOf(t), FontSize = 22, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center, FontFeatures = TnumFeatures };
            Grid.SetColumn(clock, 2);
            g.Children.Add(clock);
            PanelBody.Children.Add(g);
            h += 46;
        }
        return h;
    }

    // ================= Lap stopwatch =================
    private readonly List<TimeSpan> _laps = new();

    public void AddLap()
    {
        if (!StopwatchActive) return;
        _laps.Insert(0, StopwatchElapsed);
        if (_laps.Count > 99) _laps.RemoveRange(99, _laps.Count - 99);
        SetActIcon(null, LapStroke, SwBlue);
        SetActText(L.T($"Lap {_laps.Count}", $"Lap {_laps.Count}"), FmtStopwatch(_laps[0]), SwBlue);
        Pop(Popup.Activity, 1.6);
        if (_panel == PanelKind.Laps) { RebuildPanel(); Apply(); }
    }

    public int LapCount => _laps.Count;

    private double BuildLaps()
    {
        PanelHeader(L.T($"Lap stopwatch · {_laps.Count}", $"Stopwatch laps · {_laps.Count}"), LapStroke, SwBlue);
        if (StopwatchActive) Named(PanelChip("Lap", AddLap), L.T("Catat waktu putaran", "Record a split"));
        if (_laps.Count > 0)
        {
            Named(PanelChip(L.T("Salin", "Copy"), () =>
            {
                var lines = _laps.AsEnumerable().Reverse().Select((t, i) => $"Lap {i + 1}: {FmtStopwatch(t)}");
                _ = CopyText(string.Join(Environment.NewLine, lines));
                FlashPanelTitle(L.T("Lap tersalin", "Laps copied"));
            }), L.T("Salin semua lap sebagai teks", "Copy all laps as text"));
            Named(PanelChip(L.T("Hapus", "Clear"), () => { _laps.Clear(); RebuildPanel(); Apply(); }), L.T("Hapus semua lap", "Clear all laps"));
        }
        double h = 0;
        if (StopwatchActive)
        {
            var now = new TextBlock { Text = FmtStopwatch(StopwatchElapsed), FontSize = 26, FontWeight = FontWeight.SemiBold, Margin = new Thickness(8, 0, 8, 4), FontFeatures = TnumFeatures };
            PanelBody.Children.Add(now);
            h += 38;
        }
        if (_laps.Count == 0)
        {
            var t = Dim(StopwatchActive ? L.T("Klik Lap untuk mencatat waktu putaran.", "Click Lap to record a split.")
                                        : L.T("Mulai stopwatch dulu, lalu klik Lap.", "Start the stopwatch, then click Lap."), 12, 170);
            t.Margin = new Thickness(8, 2, 8, 4);
            PanelBody.Children.Add(t);
            return h + 30;
        }
        // Lap tercepat hijau, terlama merah, seperti stopwatch di HP.
        var splits = new List<TimeSpan>();
        var ordered = _laps.AsEnumerable().Reverse().ToList();
        for (int i = 0; i < ordered.Count; i++) splits.Add(ordered[i] - (i > 0 ? ordered[i - 1] : TimeSpan.Zero));
        var best = splits.Count > 1 ? splits.Min() : TimeSpan.MinValue;
        var worst = splits.Count > 1 ? splits.Max() : TimeSpan.MinValue;
        for (int i = ordered.Count - 1; i >= 0; i--)
        {
            var g = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto"), Height = 28, Margin = new Thickness(8, 0) };
            g.Children.Add(Dim($"Lap {i + 1}", 12, 200));
            var sp = new TextBlock { Text = "+" + FmtStopwatch(splits[i]), FontSize = 12, Margin = new Thickness(0, 0, 16, 0), VerticalAlignment = VerticalAlignment.Center, FontFeatures = TnumFeatures,
                                     Foreground = new SolidColorBrush(splits[i] == best ? Mint : splits[i] == worst ? HolidayRed : Color.FromArgb(150, 255, 255, 255)) };
            Grid.SetColumn(sp, 1);
            g.Children.Add(sp);
            var tot = new TextBlock { Text = FmtStopwatch(ordered[i]), FontSize = 12.5, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center, FontFeatures = TnumFeatures };
            Grid.SetColumn(tot, 2);
            g.Children.Add(tot);
            PanelBody.Children.Add(g);
            h += 28;
        }
        return h;
    }

    // ================= Pusat Kontrol: tombol 5.0 =================
    private const string PulseStroke = "M3,12 H7 L9.5,6 L14,18 L16.5,12 H21";
    private const string NetStroke = "M4,6 H20 V14 H4 Z M12,14 V18 M7,18 H17";
    private const string PinStroke = "M9,3.5 H15 L14,9 L17,12 H7 L10,9 Z M12,12 V20.5";

    /// <summary>Salin alamat IP komputer di jaringan lokal (bukan IP internet, jadi tidak perlu internet).</summary>
    private void CopyLocalIp()
    {
        string? ip = LocalIp();
        CloseControl();
        if (ip == null)
        {
            SetActIcon(null, NetStroke, Color.FromArgb(170, 255, 255, 255));
            SetActText(L.T("Tidak ada jaringan", "No network"), "", Blue);
            Pop(Popup.Activity, 1.8);
            return;
        }
        _ = CopyText(ip);
        SetActIcon(null, NetStroke, Color.FromRgb(125, 211, 252));
        SetActText(L.T("IP tersalin", "IP copied"), ip, Color.FromRgb(125, 211, 252));
        Pop(Popup.Activity, 2);
    }

    public static string? LocalIp()
    {
        try
        {
            foreach (var ni in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != System.Net.NetworkInformation.OperationalStatus.Up) continue;
                if (ni.NetworkInterfaceType is System.Net.NetworkInformation.NetworkInterfaceType.Loopback or System.Net.NetworkInformation.NetworkInterfaceType.Tunnel) continue;
                var props = ni.GetIPProperties();
                if (props.GatewayAddresses.Count == 0) continue;
                // Lewati adaptor virtual (Hyper-V, VMware, VirtualBox) supaya yang tersalin alamat Wi-Fi atau kabel.
                if (System.Text.RegularExpressions.Regex.IsMatch(ni.Description + " " + ni.Name, "virtual|vethernet|vmware|hyper-v|loopback|vpn", System.Text.RegularExpressions.RegexOptions.IgnoreCase)) continue;
                foreach (var a in props.UnicastAddresses)
                    if (a.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork && !System.Net.IPAddress.IsLoopback(a.Address))
                        return a.Address.ToString();
            }
        }
        catch { }
        return null;
    }

    // ================= Lagu: lompat 10 detik, salin baris lirik, headphone =================
    private const string SeekStroke = "M12,5 A7,7 0 1 1 5,12 M5,5 V12 H12";

    private async void SeekBy(int seconds)
    {
        var m = _media;
        if (m == null || _src == null || m.Duration <= TimeSpan.Zero) return;
        // Beberapa putaran roda yang cepat dijumlahkan, karena posisi lagu belum sempat diperbarui.
        var from = _seekAt is { } at && (DateTime.Now - at).TotalSeconds < 2.5 ? _seekPos + (m.IsPlaying ? DateTime.Now - at : TimeSpan.Zero) : m.CurrentPosition;
        var to = from + TimeSpan.FromSeconds(seconds);
        if (to < TimeSpan.Zero) to = TimeSpan.Zero;
        if (to > m.Duration - TimeSpan.FromSeconds(1)) to = m.Duration - TimeSpan.FromSeconds(1);
        SetActIcon(null, seconds < 0 ? SeekStroke : "M12,5 A7,7 0 1 0 19,12 M19,5 V12 H12", _accent);
        SetActText(seconds < 0 ? L.T("Mundur 10 detik", "Back 10 seconds") : L.T("Maju 10 detik", "Forward 10 seconds"), FmtClock(to), _accent);
        _wheelUntil = DateTime.Now.AddSeconds(1.2);
        Pop(Popup.Activity, 1.2);
        _seekPos = to; _seekAt = DateTime.Now;   // garis waktu langsung pindah, tanpa menunggu pemutar
        UpdateTimeline();
        try { await _src.SeekAsync(to); } catch { }
    }

    private static string FmtClock(TimeSpan t) => t.TotalHours >= 1 ? t.ToString(@"h\:mm\:ss") : t.ToString(@"m\:ss");

    /// <summary>Klik lirik di pulau terbuka: baris yang sedang dinyanyikan disalin.</summary>
    private void CopyLyricLine()
    {
        var m = _media;
        if (m == null || _lyrics?.Synced is not { Count: > 0 } lines) return;
        int i = _lyrics.IndexAt(m.CurrentPosition + LyricShift);
        if (i < 0 || i >= lines.Count || string.IsNullOrWhiteSpace(lines[i].Text)) return;
        _ = CopyText(lines[i].Text);
        _hover = false;
        SetActIcon(ClipFill, ClipStroke, Mint);
        SetActText(L.T("Baris lirik tersalin", "Lyric line copied"), "", Mint);
        _wheelUntil = DateTime.Now.AddSeconds(1.6);
        Pop(Popup.Activity, 1.6);
    }

    private static bool LooksLikeHeadphones(string? name) =>
        name != null && System.Text.RegularExpressions.Regex.IsMatch(name, @"headphone|headset|earphone|earbud|buds|airpods|hands-free|wh-|wf-|tws", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

    /// <summary>Suara pindah dari headphone ke speaker: lagu dijeda supaya tidak tiba-tiba keras di ruangan.</summary>
    private void CheckUnplug(string? before, string after)
    {
        if (!Settings.Current.PauseOnUnplug || before == null) return;
        if (LooksLikeHeadphones(before) && !LooksLikeHeadphones(after) && _media is { IsPlaying: true } && _src != null)
        {
            _ = _src.PlayPauseAsync();
            var src = _src;
            ShowNotice(L.T("Lagu dijeda", "Music paused"), L.T("Earphone terlepas", "Earphones disconnected"), Blue, null, SongStroke, null,
                       L.T("Putar lagi", "Resume"), () => { if (_media is { IsPlaying: false }) _ = src.PlayPauseAsync(); }, 6);
        }
    }

    private DateTime _loudWarnedAt = DateTime.MinValue;

    /// <summary>Volume di atas 80 persen saat memakai headphone: pengingat sekali tiap 30 menit.</summary>
    private void CheckLoud(double level, bool muted)
    {
        if (!Settings.Current.LoudWarn || muted || level < 0.8 || !LooksLikeHeadphones(_outputName)) return;
        if ((DateTime.Now - _loudWarnedAt).TotalMinutes < 30 || Quiet) return;
        _loudWarnedAt = DateTime.Now;
        // Ditampilkan setelah tanda volume hilang, supaya tidak langsung tertimpa.
        DispatcherRun(() =>
        {
            if (_src == null || _src.Volume < 0.8 || NoticeShowing) return;
            ShowNotice(L.T("Volume cukup keras", "Volume is quite loud"), L.T("Turunkan sedikit untuk menjaga telingamu", "Turn it down a bit to protect your ears"),
                       Gold, null, SpeakerStroke, null, null, null, 4);
        }, 1.8);
    }

    // ================= Timer bernama dan target fokus harian =================
    private string? _timerLabel;
    public string? TimerLabelText => _timerLabel;
    private static readonly System.Text.RegularExpressions.Regex TimerRx = new(@"^!(\d{1,3})\s*(j|h|jam)?(?:\s+|$)(.*)$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

    private bool TryLabeledTimer(string input)
    {
        var m = TimerRx.Match(input.Trim());
        if (!m.Success || !int.TryParse(m.Groups[1].Value, out int min) || min < 1) return false;
        if (m.Groups[2].Success) min *= 60;   // "!1j Rapat" berarti 1 jam
        min = Math.Min(min, 180);   // paling lama 3 jam, sama seperti timer biasa
        string label = m.Groups[3].Value.Trim();
        if (label.Length > 40) label = label[..40];
        NoteInput.Text = "";
        StartTimer(min);
        _timerLabel = label.Length > 0 ? label : null;
        UpdateTimerView();
        TimerChanged?.Invoke();   // simpan lagi, kali ini dengan namanya
        CloseNotes();
        SetActIcon(null, BellStrokeV5, TimerOrange);
        SetActText(label.Length > 0 ? label : L.T("Timer dimulai", "Timer started"), Minutes(min), TimerOrange);
        _wheelUntil = DateTime.Now.AddSeconds(2);
        Pop(Popup.Activity, 2);
        return true;
    }
    private const string BellStrokeV5 = "M6,17 V11 A6,6 0 0 1 18,11 V17 L19.5,19 H4.5 Z M10,21 H14";

    public static int FocusMinutesToday => Settings.Current.FocusLog != null && Settings.Current.FocusLog.TryGetValue(DateTime.Now.ToString("yyyy-MM-dd"), out var m) ? m : 0;

    private DateTime _goalNotified = DateTime.MinValue;

    private void CheckFocusGoal()
    {
        int goal = Settings.Current.FocusGoal;
        if (goal <= 0 || _goalNotified.Date == DateTime.Today || Settings.Current.LastFocusGoal.Date == DateTime.Today || FocusMinutesToday < goal) return;
        _goalNotified = DateTime.Today;
        Settings.Current.LastFocusGoal = DateTime.Now;   // tetap sekali sehari walau Byte dibuka ulang
        Settings.SaveQuiet();
        ShowNotice(L.T("Target fokus tercapai", "Focus goal reached"), L.T($"{Dur(FocusMinutesToday * 60)} fokus hari ini", $"{Dur(FocusMinutesToday * 60)} of focus today"),
                   Teal, null, FocusRing, null, null, null, 8);
        StartGlow(Teal);
    }

    public void PreviewFocusGoal() => ShowNotice(L.T("Target fokus tercapai", "Focus goal reached"), L.T("2 jam 0 mnt fokus hari ini", "2 h 0 min of focus today"), Teal, null, FocusRing, null, null, null, 60);

    // ================= Tiap detik (dipanggil dari TickV4) =================
    private int _v5Sec = -1;
    private DateTime _cpuHighSince = DateTime.MaxValue, _ramHighSince = DateTime.MaxValue, _sysWarnedAt = DateTime.MinValue, _statsReadAt = DateTime.MinValue;
    private int _pingMs = -1;
    private DateTime _pingAt = DateTime.MinValue;
    private bool _pinging;

    private void TickV5(DateTime now)
    {
        if (now.Second == _v5Sec) return;
        _v5Sec = now.Second;
        TrackAway(now);
        if (now.Second % 5 == 0) CheckSystemLoad(now);
        if (now.Second == 20) CheckHolidayNotice(now);
        if (now.Second == 40) CheckHeat(now);
        if (now.Second == 50) CheckCountdownDay(now);
        // Hitung mundur salat di pulau kecil ikut berkurang tiap menit.
        if (now.Second % 5 == 0 && Settings.Current.PrayerCompact)
        {
            var ps = PrayerSoonText();
            if (ps != _shownPrayerSoon) { _shownPrayerSoon = ps; if (_active == CompactLayer) Apply(); }
        }
        if (Settings.Current.ShowPing && Settings.Current.ShowStats && (now - _pingAt).TotalSeconds > 15) _ = MeasurePing();
    }

    // ---- Sholat di pulau kecil ----
    private string? PrayerSoonText()
    {
        if (!Settings.Current.PrayerCompact || !PrayerReady || App.PreviewMode && !_prayerPreview) return null;
        var now = DateTime.Now;
        var next = PrayerTimes.Next(now, Settings.Current.WeatherLat, Settings.Current.WeatherLon);
        if (_prayerPreview && next != null) next = next with { Key = _prayerPreviewKey, At = _prayerPreviewAt };
        if (next == null || next.Key == "sunrise") return null;
        double mins = (next.At - now).TotalMinutes;
        if (mins > 15 || mins < 0) return null;
        return $"{PrayerTimes.NameOn(next.Key, next.At)} {(int)Math.Ceiling(mins)}" + L.T(" mnt", " min");
    }
    private bool _prayerPreview;
    private string? _shownPrayerSoon;
    private DateTime _prayerPreviewAt;
    private string _prayerPreviewKey = "asr";

    // ---- Disk dan ping ----
    private static DateTime _diskAt = DateTime.MinValue;
    private static string? _diskText;

    private static string? DiskFreeText()
    {
        if ((DateTime.Now - _diskAt).TotalSeconds < 30) return _diskText;
        _diskAt = DateTime.Now;
        try
        {
            // Drive tempat Windows terpasang (biasanya C, tapi tidak selalu).
            var root = OperatingSystem.IsWindows() ? (System.IO.Path.GetPathRoot(Environment.GetFolderPath(Environment.SpecialFolder.Windows)) is { Length: > 0 } r ? r : "C:\\") : "/";
            var d = new System.IO.DriveInfo(root);
            double gb = d.AvailableFreeSpace / 1024.0 / 1024 / 1024;
            _diskText = (OperatingSystem.IsWindows() ? root.TrimEnd('\\', ':') + " " : "") + (gb >= 100 ? gb.ToString("0", L.Culture) : gb.ToString("0.#", L.Culture)) + " GB";
        }
        catch { _diskText = null; }
        return _diskText;
    }

    /// <summary>Lama balasan ke 1.1.1.1 (Cloudflare). Hanya saat pilihan Ping dinyalakan.</summary>
    private async System.Threading.Tasks.Task MeasurePing()
    {
        if (_pinging) return;
        _pinging = true;
        _pingAt = DateTime.Now;
        try
        {
            using var p = new System.Net.NetworkInformation.Ping();
            var r = await p.SendPingAsync("1.1.1.1", 1500);
            _pingMs = r.Status == System.Net.NetworkInformation.IPStatus.Success ? (int)r.RoundtripTime : -1;
        }
        catch { _pingMs = -1; }
        finally { _pinging = false; }
    }

    // ---- Prosesor dan memori yang tinggi terus ----
    private void CheckSystemLoad(DateTime now)
    {
        var s = Settings.Current;
        if ((!s.CpuAlert && !s.RamAlert) || _src == null || App.PreviewMode) return;
        if ((now - _statsReadAt).TotalSeconds < 4.5) return;
        _statsReadAt = now;
        if (SharedStats() is not { } st) return;
        if (s.CpuAlert && st.Cpu >= 90) { if (_cpuHighSince == DateTime.MaxValue) _cpuHighSince = now; } else _cpuHighSince = DateTime.MaxValue;
        if (s.RamAlert && st.RamPct >= 90) { if (_ramHighSince == DateTime.MaxValue) _ramHighSince = now; } else _ramHighSince = DateTime.MaxValue;
        if ((now - _sysWarnedAt).TotalMinutes < 15 || Quiet) return;
        if ((now - _cpuHighSince).TotalSeconds >= 60)
        {
            _sysWarnedAt = now;
            ShowNotice(L.T("Prosesor sibuk terus", "Processor busy"), L.T($"{st.Cpu:0}% selama 1 menit", $"{st.Cpu:0}% for a minute"),
                       Gold, null, PulseStroke, null, L.T("Pengelola Tugas", "Task Manager"), () => MenuAction?.Invoke("taskmgr"), 7);
        }
        else if ((now - _ramHighSince).TotalSeconds >= 30)
        {
            _sysWarnedAt = now;
            ShowNotice(L.T("Memori hampir penuh", "Memory almost full"), L.T($"{st.RamUsedGb:0.0} dari {st.RamTotalGb:0} GB dipakai", $"{st.RamUsedGb:0.0} of {st.RamTotalGb:0} GB in use"),
                       Gold, null, PulseStroke, null, L.T("Pengelola Tugas", "Task Manager"), () => MenuAction?.Invoke("taskmgr"), 7);
        }
    }

    // ---- Besok libur ----
    private void CheckHolidayNotice(DateTime now)
    {
        var s = Settings.Current;
        if (!s.HolidayNotice || now.Hour < 16 || s.LastHolidayNotice.Date == now.Date || Quiet || App.PreviewMode) return;
        if (Holidays.On(now.Date.AddDays(1)) is not { } h) return;
        s.LastHolidayNotice = now;
        Settings.SaveQuiet();
        ShowNotice(L.T($"Besok libur: {h.Name}", $"Holiday tomorrow: {h.Name}"),
                   h.Estimated ? L.T("Tanggal perkiraan, bisa bergeser sehari", "Estimated date, may shift by a day") : h.Date.ToString(L.En ? "dddd, MMMM d" : "dddd, d MMMM", L.Culture),
                   HolidayRed, null, CalStroke, null, null, null, 8);
    }

    // ---- Hari acara hitung mundur ----
    private void CheckCountdownDay(DateTime now)
    {
        var s = Settings.Current;
        if (now.Hour < 8 || s.LastMultiCountdown.Date == now.Date || Quiet || App.PreviewMode) return;
        // Hitung mundur lama (dari halaman Fitur) sudah punya pemberitahuan sendiri.
        var today = CountdownList().FirstOrDefault(c => c.Date.Date == now.Date && !(c.Name == s.CountdownName && s.CountdownDate?.Date == c.Date.Date));
        if (today.Name == null) return;
        s.LastMultiCountdown = now;
        Settings.SaveQuiet();
        ShowNotice(L.T($"Hari ini: {today.Name}", $"Today: {today.Name}"), L.T("Hari yang kamu tunggu sudah tiba", "The day you were counting down to is here"),
                   Gold, null, CalStroke, null, null, null, 10);
        StartGlow(Gold);
    }

    public void PreviewHoliday() => ShowNotice(L.T("Besok libur: Tahun Baru", "Holiday tomorrow: New Year's Day"), L.T("Jumat, 1 Januari", "Friday, January 1"), HolidayRed, null, CalStroke, null, null, null, 60);

    // ---- Suhu sangat panas ----
    private void CheckHeat(DateTime now)
    {
        var s = Settings.Current;
        var w = _weather;
        // Data cuaca yang sudah lebih dari 3 jam tidak dipakai, supaya tidak memperingatkan dari suhu lama.
        if (!s.HeatAlert || w == null || !s.WeatherReady || App.PreviewMode || (now - w.At).TotalHours > 3) return;
        double hot = s.WeatherUnit == "f" ? 95 : 35;
        double t = double.IsNaN(w.Feels) ? w.Temp : Math.Max(w.Temp, w.Feels);
        if (t < hot || now.Hour < 9 || now.Hour >= 17 || s.LastHeatAlert.Date == now.Date || Quiet) return;
        s.LastHeatAlert = now;
        Settings.SaveQuiet();
        ShowNotice(L.T($"Panas sekali, terasa {Math.Round(t):0}°", $"Very hot, feels {Math.Round(t):0}°"), L.T("Minum lebih banyak dan hindari terik siang", "Drink more and avoid the midday sun"),
                   Color.FromRgb(251, 146, 60), null, "M12,8 A4,4 0 1 1 11.99,8 Z M12,2.5 V4.5 M12,19.5 V21.5 M2.5,12 H4.5 M19.5,12 H21.5", null, null, null, 8);
    }

    // ---- Ringkasan saat kembali ----
    private DateTime _awaySince = DateTime.MaxValue;
    private int _missed;
    private readonly List<string> _missedTitles = new();

    /// <summary>Dipanggil dari LogNotice: hitung pemberitahuan yang muncul saat kamu pergi.</summary>
    private void CountMissed(string title)
    {
        if (_awaySince == DateTime.MaxValue) return;
        _missed++;
        if (_missedTitles.Count < 3 && !_missedTitles.Contains(title)) _missedTitles.Add(title);
    }

    private void TrackAway(DateTime now)
    {
        if (_src == null || App.PreviewMode) return;
        double idle = _src.IdleSeconds;
        if (idle >= 600) { if (_awaySince == DateTime.MaxValue) { _awaySince = now; _missed = 0; _missedTitles.Clear(); } return; }
        if (_awaySince == DateTime.MaxValue) return;
        _awaySince = DateTime.MaxValue;
        if (!Settings.Current.ReturnSummary || _missed == 0 || Quiet) { _missed = 0; return; }
        int n = _missed;
        _missed = 0;
        var titles = string.Join(" · ", _missedTitles);
        DispatcherRun(() => ShowNotice(L.T($"{n} pemberitahuan saat kamu pergi", n == 1 ? "1 notice while you were away" : $"{n} notices while you were away"), titles,
                                       Violet, null, "M6,17 V11 A6,6 0 0 1 18,11 V17 L19.5,19 H4.5 Z M10,21 H14", null, L.T("Lihat", "View"), ToggleHistory, 8), 1.2);
    }

    private static void DispatcherRun(Action a, double seconds) => Avalonia.Threading.DispatcherTimer.RunOnce(a, TimeSpan.FromSeconds(seconds));

    public void PreviewReturn() => ShowNotice(L.T("3 pemberitahuan saat kamu pergi", "3 notices while you were away"), L.T("Unduhan selesai · Waktunya minum air", "Download finished · Time for some water"),
                                              Violet, null, "M6,17 V11 A6,6 0 0 1 18,11 V17 L19.5,19 H4.5 Z M10,21 H14", null, L.T("Lihat", "View"), () => { }, 60);

    // ---- Golden hour ----
    private static string? GoldenHourText()
    {
        var s = Settings.Current;
        if (!s.WeatherReady) return null;
        var now = DateTime.Now;
        var t = PrayerTimes.For(now, s.WeatherLat, s.WeatherLon);
        var rise = t[1].At.AddMinutes(2);
        var set = t[4].At.AddMinutes(-2);
        if (now < rise.AddMinutes(60)) return L.T($"Waktu emas pagi sampai {ClockOf(rise.AddMinutes(60))}", $"Morning golden hour until {ClockOf(rise.AddMinutes(60))}");
        if (now < set) return L.T($"Waktu emas sore mulai {ClockOf(set.AddMinutes(-60))}", $"Evening golden hour from {ClockOf(set.AddMinutes(-60))}");
        return null;
    }

    public void ShowScroll(bool on)
    {
        if (!Settings.Current.VolumePopup || !Settings.Current.ScrollLockNotice || Quiet) return;
        SetActIcon(null, "M4,6 H20 V18 H4 Z M12,9 V15 M9.5,11.5 L12,9 L14.5,11.5", on ? BatteryGlyph.Green : Color.FromArgb(160, 255, 255, 255));
        SetActText(on ? L.T("Scroll Lock aktif", "Scroll Lock on") : L.T("Scroll Lock mati", "Scroll Lock off"), "");
        Pop(Popup.Activity, 1.6);
    }

    // ================= Riwayat salinan: sematkan, ubah huruf, simpan =================
    private void ShowClipMenu(string text, Control anchor)
    {
        var items = new List<object>();
        MenuItem Item(string header, Action act) { var mi = new MenuItem { Header = header }; mi.Click += (_, _) => act(); return mi; }
        bool pinned = Settings.Current.ClipPins.Contains(text);
        items.Add(Item(pinned ? L.T("Lepas sematan", "Unpin") : L.T("Sematkan", "Pin"), () => TogglePinClip(text)));
        items.Add(new Separator());
        items.Add(Item(L.T("Salin HURUF BESAR", "Copy as UPPERCASE"), () => CopyTransformed(text.ToUpper(L.Culture), L.T("Huruf besar tersalin", "Uppercase copied"))));
        items.Add(Item(L.T("Salin huruf kecil", "Copy as lowercase"), () => CopyTransformed(text.ToLower(L.Culture), L.T("Huruf kecil tersalin", "Lowercase copied"))));
        items.Add(Item(L.T("Salin Huruf Awal Besar", "Copy as Title Case"), () => CopyTransformed(L.Culture.TextInfo.ToTitleCase(text.ToLower(L.Culture)), L.T("Huruf awal besar tersalin", "Title case copied"))));
        items.Add(Item(L.T("Salin tanpa spasi berlebih", "Copy without extra spaces"), () => CopyTransformed(TidySpaces(text), L.T("Spasi dirapikan", "Spaces tidied"))));
        if (text.Contains('\n'))
            items.Add(Item(L.T("Salin jadi satu baris", "Copy as one line"), () => CopyTransformed(System.Text.RegularExpressions.Regex.Replace(text.Trim(), @"\s*\r?\n\s*", " "), L.T("Digabung jadi satu baris", "Joined into one line"))));
        items.Add(new Separator());
        var trimmed = text.Trim();
        if (Uri.TryCreate(trimmed, UriKind.Absolute, out var link) && (link.Scheme == Uri.UriSchemeHttp || link.Scheme == Uri.UriSchemeHttps) && !trimmed.Contains(' '))
            items.Add(Item(L.T("Buka tautan", "Open link"), () => { CloseClipHistory(); OpenUri(link.AbsoluteUri); }));
        else if (trimmed.Length is > 0 and <= 200)
            items.Add(Item(L.T("Cari di web", "Search the web"), () => { CloseClipHistory(); OpenUri("https://www.google.com/search?q=" + Uri.EscapeDataString(trimmed)); }));
        items.Add(new Separator());
        int words = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;
        items.Add(new MenuItem { Header = L.T($"{words} kata · {text.Length} karakter", $"{words} words · {text.Length} characters"), IsEnabled = false });
        if (_clips.Count > 1) items.Add(Item(L.T("Gabungkan semua salinan", "Join all copies"), () =>
            CopyTransformed(string.Join(Environment.NewLine, _clips.AsEnumerable().Reverse().Select(c => c.Text)), L.T("Semua salinan digabung", "All copies joined"))));
        var menu = new ContextMenu
        {
            ItemsSource = items, Placement = Avalonia.Controls.PlacementMode.Pointer,
            Background = new SolidColorBrush(Color.FromArgb(246, 24, 24, 27)), BorderBrush = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)),
            BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(5), FontSize = 13,
        };
        _clipHadPointer = true;
        _clipMenuOpen = true;
        menu.Closed += (_, _) => { _clipMenuOpen = false; _clipLeftAt = DateTime.MaxValue; };
        menu.Open(anchor);
    }
    private bool _clipMenuOpen;

    private void TogglePinClip(string text)
    {
        var pins = Settings.Current.ClipPins;
        if (!pins.Remove(text))
        {
            if (pins.Count >= 5) pins.RemoveAt(pins.Count - 1);
            pins.Insert(0, text.Length > 2000 ? text[..2000] : text);
        }
        Settings.SaveQuiet();
        if (_clipOpen) { RebuildClipRows(); Apply(); }
    }

    private void CopyTransformed(string text, string what)
    {
        CopyBack(text);
        SetActText(what, L.T("Tempel dengan Ctrl+V", "Paste with Ctrl+V"), Mint);
    }

    public static string TidySpaces(string s)
    {
        var lines = s.Replace("\r\n", "\n").Split('\n').Select(l => System.Text.RegularExpressions.Regex.Replace(l, @"[ \t]+", " ").Trim());
        return System.Text.RegularExpressions.Regex.Replace(string.Join(Environment.NewLine, lines), @"(\r?\n){3,}", Environment.NewLine + Environment.NewLine).Trim();
    }

    /// <summary>Kalau "Simpan riwayat salinan" dinyalakan, riwayat ikut disimpan di komputer.</summary>
    private void SaveClipsIfKept()
    {
        var s = Settings.Current;
        if (!s.ClipKeep) { if (s.ClipSaved.Count > 0) { s.ClipSaved.Clear(); Settings.SaveQuiet(); } return; }
        // Kode sekali pakai (4 sampai 8 angka) tidak ikut disimpan.
        s.ClipSaved = _clips.Take(ClipMax).Where(c => !System.Text.RegularExpressions.Regex.IsMatch(c.Text.Trim(), @"^\d{4,8}$"))
                            .Select(c => c.Text.Length > 4000 ? c.Text[..4000] : c.Text).ToList();
        Settings.SaveQuiet();
    }

    private void RestoreSavedClips()
    {
        var s = Settings.Current;
        if (!s.ClipKeep || !s.ClipHistory || _clips.Count > 0) return;
        foreach (var t in s.ClipSaved.AsEnumerable().Reverse()) _clips.Insert(0, (t, DateTime.Now.AddMinutes(-1)));
    }

    // ================= Riwayat hitungan (5 terakhir) =================
    private static void LogCalc(string expr, string result)
    {
        if (expr.Length == 0 || App.PreviewMode) return;
        var log = Settings.Current.CalcLog;
        string line = $"{expr} = {result}";
        log.Remove(line);
        log.Insert(0, line.Length > 80 ? line[..80] : line);
        if (log.Count > 5) log.RemoveRange(5, log.Count - 5);
        Settings.SaveQuiet();
    }

    private string? CalcLogTip() => Settings.Current.CalcLog.Count == 0 ? null
        : L.T("Hitungan terakhir:\n", "Recent calculations:\n") + string.Join("\n", Settings.Current.CalcLog);

    // ================= Catatan: pengingat harian, urutan, hapus yang selesai =================
    private static readonly System.Text.RegularExpressions.Regex DailyRx = new(@"^@(?:tiap|setiap|harian|daily|every)\s+(\d{1,2})(?:[.:](\d{2}))?\s+(.+)$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

    private static readonly System.Text.RegularExpressions.Regex TomorrowRx = new(@"^@(?:besok|tomorrow)\s+(\d{1,2})(?:[.:](\d{2}))?\s+(.+)$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

    /// <summary>"@besok 08.00 Bawa laptop": pengingat sekali, besok pada jam itu.</summary>
    private static (string text, DateTime at)? ParseTomorrow(string t)
    {
        var m = TomorrowRx.Match(t.Trim());
        if (!m.Success) return null;
        int h = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
        int mi = m.Groups[2].Success ? int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture) : 0;
        if (h > 23 || mi > 59) return null;
        return (m.Groups[3].Value.Trim(), DateTime.Today.AddDays(1).AddHours(h).AddMinutes(mi));
    }

    private static (string text, DateTime at)? ParseDaily(string t)
    {
        var m = DailyRx.Match(t.Trim());
        if (!m.Success) return null;
        int h = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
        int mi = m.Groups[2].Success ? int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture) : 0;   // "@tiap 8 ..." berarti 08.00
        if (h > 23 || mi > 59) return null;
        var at = DateTime.Today.AddHours(h).AddMinutes(mi);
        if (at <= DateTime.Now) at = at.AddDays(1);
        return (m.Groups[3].Value.Trim(), at);
    }

    private static DateTime NextDaily(DateTime last, DateTime now)
    {
        var next = last;
        while (next <= now) next = next.AddDays(1);
        return next;
    }

    private readonly StackPanel _noteActions = new() { Orientation = Orientation.Horizontal, Spacing = 6, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 6, 4, 0) };

    /// <summary>Tombol kecil di bawah catatan: urutan dan hapus yang sudah selesai.</summary>
    private void BuildNoteActions(int done)
    {
        _noteActions.Children.Clear();
        if (Notes.Count > 1)
        {
            string label = Settings.Current.NoteSort switch { "old" => L.T("Terlama", "Oldest"), "az" => "A–Z", _ => L.T("Terbaru", "Newest") };
            var sort = new Button { Content = label };
            sort.Classes.Add("chip");
            ToolTip.SetTip(sort, L.T("Ganti urutan catatan", "Change the note order"));
            sort.Click += (_, _) =>
            {
                Settings.Current.NoteSort = Settings.Current.NoteSort switch { "new" => "old", "old" => "az", _ => "new" };
                Settings.SaveQuiet();
                RebuildNoteRows(); Apply();
            };
            _noteActions.Children.Add(sort);
        }
        if (done > 0)
        {
            var clear = new Button { Content = L.T($"Hapus {done} selesai", $"Clear {done} done") };
            clear.Classes.Add("chip");
            ToolTip.SetTip(clear, L.T("Hapus catatan yang sudah dicentang. Bisa diurungkan beberapa detik.", "Remove ticked notes. You can undo for a few seconds."));
            clear.Click += (_, _) =>
            {
                _undoDone = Notes.Select((n, i) => (n, i)).Where(x => x.n.Done).ToList();
                _undoUntil = DateTime.Now.AddSeconds(6);
                _undoNote = null;
                Notes.RemoveAll(n => n.Done);
                SaveNotes();
                RebuildNoteRows();
                NoteHint.Text = L.T($"{_undoDone.Count} dihapus · klik untuk urungkan", $"{_undoDone.Count} removed · click to undo");
                NoteHint.Cursor = new Cursor(StandardCursorType.Hand);
                Apply();
            };
            _noteActions.Children.Add(clear);
        }
        if (CalcLogTip() is { } tip) ToolTip.SetTip(NoteTitle, tip);
    }

    // ================= Tips harian setelah salam pagi =================
    private static readonly (string id, string en)[] TipList =
    {
        ("Ctrl+Alt+K membuka kalender", "Ctrl+Alt+K opens the calendar"),
        ("Ctrl+Alt+L untuk lagu hari ini", "Ctrl+Alt+L shows today's songs"),
        ("Shift + roda untuk maju 10 detik", "Shift + wheel skips 10 seconds"),
        ("Ketik !15 Masak di catatan", "Type !15 Cook in notes"),
        ("Ketik @tiap 08.00 Minum obat", "Type @daily 08:00 Take meds"),
        ("Ketik =17 agustus di catatan", "Type =17 august in notes"),
        ("Klik kanan salinan untuk sematkan", "Right-click a copy to pin it"),
        ("Klik ramalan untuk 3 hari", "Click the forecast for 3 days"),
        ("Ketik =dadu untuk undian", "Type =dice for a quick draw"),
        ("Klik baris lirik untuk menyalin", "Click a lyric line to copy it"),
    };

    private void ScheduleTip()
    {
        if (!Settings.Current.Tips) return;
        Avalonia.Threading.DispatcherTimer.RunOnce(() =>
        {
            if (_popup != Popup.None) return;
            var s = Settings.Current;
            var (id, en) = TipList[Math.Abs(s.TipIndex) % TipList.Length];
            s.TipIndex = (s.TipIndex + 1) % TipList.Length;
            Settings.SaveQuiet();
            ShowNotice(L.T("Tips ByteIsland", "ByteIsland tip"), L.T(id, en), Violet, null, NoteStroke, null, null, null, 7);
        }, TimeSpan.FromSeconds(7));
    }

    public void PreviewTip() => ShowNotice(L.T("Tips ByteIsland", "ByteIsland tip"), L.T(TipList[1].id, TipList[1].en), Violet, null, NoteStroke, null, null, null, 60);
}
