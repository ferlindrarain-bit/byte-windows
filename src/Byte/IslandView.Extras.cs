using System.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;
using ByteIsland.Services;

namespace ByteIsland;

/// <summary>Fitur Byte 2.0: stopwatch, timer bebas, volume, acak/ulang, karaoke, catatan, jam kedua, dan lainnya.</summary>
public partial class IslandView
{
    private static readonly Color SwBlue = Color.FromRgb(125, 180, 255);
    private Color _accentLight = Colors.White;

    /// <summary>Jam di pulau kecil sedang dipakai timer atau stopwatch.</summary>
    private bool ClockBusy => TimerRunning || StopwatchActive;

    // ================= Stopwatch =================
    private bool _swActive, _swRunning;
    private DateTime _swStartedAt;
    private TimeSpan _swAccum;
    private int _swLastShown = -1;
    public bool StopwatchActive => _swActive;
    private TimeSpan StopwatchElapsed => _swAccum + (_swRunning ? DateTime.Now - _swStartedAt : TimeSpan.Zero);

    private static string FmtStopwatch(TimeSpan t)
    {
        int s = (int)t.TotalSeconds;
        return s >= 3600 ? $"{s / 3600}:{s / 60 % 60:00}:{s % 60:00}" : $"{s / 60}:{s % 60:00}";
    }

    public void StartStopwatch()
    {
        if (TimerRunning) CancelTimer();
        _swActive = true; _swRunning = true;
        _swStartedAt = DateTime.Now; _swAccum = TimeSpan.Zero; _swLastShown = -1;
        _laps.Clear();   // lap dari stopwatch sebelumnya tidak terbawa
        UpdateTimerView();
        UpdateClock();
        SetActIcon(null, StopwatchStroke, SwBlue);
        SetActText(L.T("Stopwatch berjalan", "Stopwatch started"), "0:00", SwBlue);
        Pop(Popup.Activity, 1.6);
        TimerChanged?.Invoke();
    }

    private const string StopwatchStroke = "M12,8.5 V13 M9.5,2.8 H14.5 M18.2,6.8 L19.6,5.4 M12,21.5 A8.2,8.2 0 1 1 12.01,21.5 Z";

    public void PauseStopwatch()
    {
        if (!_swActive) return;
        if (_swRunning) { _swAccum += DateTime.Now - _swStartedAt; _swRunning = false; }
        else { _swStartedAt = DateTime.Now; _swRunning = true; }
        _swLastShown = -1;
        UpdateTimerView();
        UpdateClock();
    }

    /// <summary>Selesaikan stopwatch dan tampilkan hasilnya sebentar.</summary>
    public void StopStopwatch()
    {
        if (!_swActive) return;
        var total = StopwatchElapsed;
        ResetStopwatch();
        SetActIcon(null, StopwatchStroke, SwBlue);
        SetActText(L.T("Stopwatch selesai", "Stopwatch stopped"), FmtStopwatch(total), SwBlue);
        _wheelUntil = DateTime.Now.AddSeconds(3);
        Pop(Popup.Activity, 3);
    }

    private void ResetStopwatch()
    {
        if (!_swActive) return;
        _swActive = false; _swRunning = false; _swAccum = TimeSpan.Zero;
        UpdateTimerView();
        UpdateClock();
        Apply();
        TimerChanged?.Invoke();
    }

    private void TickStopwatch()
    {
        if (!_swRunning) return;
        int sec = (int)StopwatchElapsed.TotalSeconds;
        if (sec == _swLastShown) return;
        _swLastShown = sec;
        var txt = FmtStopwatch(StopwatchElapsed);
        TimerLeft.Text = txt;
        if (!TimerRunning)
        {
            int oldLen = (CompactClock.Text ?? "").Length;
            CompactClock.Text = txt;
            if (oldLen != txt.Length) Apply();
        }
    }

    public void PreviewStopwatch(double seconds)
    {
        StartStopwatch();
        _swStartedAt = DateTime.Now.AddSeconds(-seconds);
        _swLastShown = -1;
        _popup = Popup.None;
        TickStopwatch();
        UpdateTimerView();
        UpdateClock();
        Apply();
    }

    // ================= Timer bebas (roda mouse di atas tombol timer) =================
    private void OnTimerWheel(object? sender, PointerWheelEventArgs e)
    {
        e.Handled = true;
        int m = Settings.Current.TimerMinutes;
        int step = m < 10 || (m == 10 && e.Delta.Y < 0) ? 1 : m < 60 || (m == 60 && e.Delta.Y < 0) ? 5 : 15;
        m += e.Delta.Y > 0 ? step : -step;
        Settings.Current.TimerMinutes = Math.Clamp(m, 1, 180);
        Timer5.Content = L.T($"{Settings.Current.TimerMinutes} mnt", $"{Settings.Current.TimerMinutes} min");
        _wheelUntil = DateTime.Now.AddSeconds(1);
        _saveTimerMinutesAt = DateTime.Now.AddSeconds(1.5);
    }
    private DateTime? _saveTimerMinutesAt;

    /// <summary>Simpan lama timer sebentar setelah roda berhenti diputar.</summary>
    private void SaveTimerMinutesIfDue()
    {
        if (_saveTimerMinutesAt is { } t && DateTime.Now >= t) { _saveTimerMinutesAt = null; Settings.Save(); }
    }

    // ================= Volume di pulau terbuka =================
    private bool _volDragging;
    private DateTime _volQuietUntil;

    private void OnVolPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(VolBar).Properties.IsLeftButtonPressed) return;
        e.Handled = true;
        _volDragging = true;
        e.Pointer.Capture(VolBar);
        SetVolFrom(e.GetPosition(VolBar).X);
    }

    private void OnVolMoved(object? sender, PointerEventArgs e)
    {
        if (!_volDragging) return;
        SetVolFrom(e.GetPosition(VolBar).X);
    }

    private void SetVolFrom(double x)
    {
        double w = VolBar.Bounds.Width;
        if (w <= 0) return;
        double v = Math.Clamp(x / w, 0, 1);
        VolBar.Value = v;
        _volQuietUntil = DateTime.Now.AddSeconds(1.5);
        _wheelUntil = DateTime.Now.AddSeconds(1);
        _src?.SetVolume(v);
    }

    // ================= Acak dan ulang =================
    private void UpdateShuffleRepeat(MediaInfo m)
    {
        // Warna sampul yang dicerahkan, supaya keadaan menyala jelas terlihat.
        var c = Settings.Current.AccentFromArt ? _accent : Color.FromRgb(167, 139, 250);
        var lit = Color.FromRgb((byte)((c.R * 2 + 255) / 3), (byte)((c.G * 2 + 255) / 3), (byte)((c.B * 2 + 255) / 3));
        var on = new SolidColorBrush(lit);
        var off = new SolidColorBrush(Color.FromArgb(0x73, 255, 255, 255));
        BtnShuffle.IsVisible = m.Shuffle != null;
        ShuffleGlyph.Stroke = m.Shuffle == true ? on : off;
        ShuffleDot.Fill = on;
        ShuffleDot.IsVisible = m.Shuffle == true;
        BtnRepeat.IsVisible = m.Repeat != null;
        RepeatGlyph.Stroke = m.Repeat is > 0 ? on : off;
        RepeatDot.Fill = on;
        RepeatDot.IsVisible = m.Repeat is > 0;
        RepeatOne.IsVisible = m.Repeat == 1;
        RepeatOne.Background = on;
        MediaControls.Spacing = m.Shuffle != null || m.Repeat != null ? 14 : 26;
        ToolTip.SetTip(BtnShuffle, m.Shuffle == true ? L.T("Acak: menyala", "Shuffle: on") : L.T("Acak: mati", "Shuffle: off"));
        ToolTip.SetTip(BtnRepeat, m.Repeat switch
        {
            1 => L.T("Ulang satu lagu", "Repeat one"),
            2 => L.T("Ulang semua", "Repeat all"),
            _ => L.T("Ulang: mati", "Repeat: off"),
        });
    }

    // ================= Klik dua kali: buka aplikasi musik =================
    private void OnDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (e.Source is Visual v)
            foreach (var a in v.GetSelfAndVisualAncestors())
            {
                if (a is Button || a is TextBox || a is FillBar) return;
                if (ReferenceEquals(a, PillHost)) break;
            }
        if (_notesOpen || _clipOpen || _histOpen) return;
        if (_media == null) { if (!_ccOpen && !_longFired) ToggleControl(); return; }
        if (SystemActions.OpenPlayer(_media.AppId)) { _hover = false; Apply(); }
    }

    // ================= Lirik karaoke =================
    private static readonly IBrush LyrDim = new SolidColorBrush(Color.FromArgb(0x73, 255, 255, 255));
    private double _karaokeP = -1;

    private void UpdateKaraoke()
    {
        var l = _lyrics;
        var m = _media;
        if (l == null || m == null || !Settings.Current.KaraokeLyrics)
        {
            if (_karaokeP != -1) { _karaokeP = -1; LyrCur.Foreground = Brushes.White; CompactLyric.Foreground = Brushes.White; }
            return;
        }
        var pos = m.CurrentPosition + LyricShift + TimeSpan.FromMilliseconds(250);
        int i = l.IndexAt(m.CurrentPosition + LyricShift);
        double p;
        if (i < 0) p = 0;
        else
        {
            double start = l.Synced[i].Time.TotalSeconds;
            double end = i + 1 < l.Synced.Count ? l.Synced[i + 1].Time.TotalSeconds : start + 4;
            // Baris dianggap selesai dinyanyikan sedikit sebelum baris berikutnya.
            double len = Math.Max(0.6, Math.Min(end - start, 12) - 0.35);
            p = Math.Clamp((pos.TotalSeconds - start) / len, 0, 1);
        }
        if (Math.Abs(p - _karaokeP) < 0.004) return;
        _karaokeP = p;
        LyrCur.Foreground = KaraokeBrush(p, 0x73);
        CompactLyric.Foreground = KaraokeBrush(p, 0x8C);
    }

    private static IBrush KaraokeBrush(double p, byte dim)
    {
        if (p >= 0.999) return Brushes.White;
        var d = Color.FromArgb(dim, 255, 255, 255);
        return new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative),
            GradientStops =
            {
                new GradientStop(Colors.White, 0),
                new GradientStop(Colors.White, p),
                new GradientStop(d, Math.Min(1, p + 0.04)),
                new GradientStop(d, 1),
            },
        };
    }

    // ================= Garis kemajuan lagu di pulau kecil =================
    private void UpdateCompactProgress()
    {
        var m = _media;
        if (!CompactProg.IsVisible || m == null || m.Duration <= TimeSpan.Zero) return;
        double frac = Math.Clamp(m.CurrentPosition.TotalSeconds / m.Duration.TotalSeconds, 0, 1);
        double w = Math.Max(0, CompactLayer.Width - 36);
        CompactProgFill.Width = Math.Round(frac * w * 2) / 2;
    }

    // ================= Jam kedua =================
    private TimeZoneInfo? _zone;
    private string? _zoneId;

    private string SecondClockText(DateTime now)
    {
        var id = Settings.Current.SecondZone;
        if (string.IsNullOrEmpty(id)) return "";
        if (id != _zoneId) { _zoneId = id; _zone = FindZone(id); }
        if (_zone == null) return "";
        var t = TimeZoneInfo.ConvertTime(now, _zone);
        string name = string.IsNullOrWhiteSpace(Settings.Current.SecondZoneName) ? id : Settings.Current.SecondZoneName!;
        int diff = (int)Math.Round((t - now).TotalHours);
        string off = diff == 0 ? "" : diff > 0 ? $" (+{diff} " + L.T("jam", "h") + ")" : $" ({diff} " + L.T("jam", "h") + ")";
        return name + " " + ClockText(t, false) + off;
    }

    public static TimeZoneInfo? FindZone(string id)
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById(id); } catch { }
        try
        {
            if (TimeZoneInfo.TryConvertIanaIdToWindowsId(id, out var win)) return TimeZoneInfo.FindSystemTimeZoneById(win);
        }
        catch { }
        return null;
    }

    // ================= Bahasa papan ketik dan Penghemat baterai =================
    private const string KeyboardStroke = "M3,6.5 H21 A1,1 0 0 1 22,7.5 V16.5 A1,1 0 0 1 21,17.5 H3 A1,1 0 0 1 2,16.5 V7.5 A1,1 0 0 1 3,6.5 Z M6,10 H6.5 M9.5,10 H10 M13,10 H13.5 M16.5,10 H17 M7.5,14 H16.5";
    private const string LeafStroke = "M5,19 C5,10 10,5 20,4 C19,14 14,19 5,19 Z M5,19 L12.5,11.5";

    public void ShowKeyboard(string name)
    {
        if (!Settings.Current.KeyboardNotice || Quiet) return;
        SetActIcon(null, KeyboardStroke, Color.FromRgb(196, 181, 253));
        SetActText(name, "", Color.FromRgb(196, 181, 253));
        Pop(Popup.Activity, 1.6);
    }

    public void ShowSaver(bool on)
    {
        if (!Settings.Current.SaverNotice || Quiet) return;
        var c = on ? Color.FromRgb(250, 204, 21) : Color.FromArgb(170, 255, 255, 255);
        SetActIcon(null, LeafStroke, c);
        SetActText(on ? L.T("Penghemat baterai menyala", "Battery saver on") : L.T("Penghemat baterai mati", "Battery saver off"), "", c);
        Pop(Popup.Activity, 2.2);
    }

    // ================= Catatan cepat (Ctrl+Alt+N) =================
    private sealed record Note(string Text, DateTime At, bool Done = false, bool Pinned = false, DateTime? RemindAt = null, bool Daily = false);
    private List<Note>? _notes;
    private bool _notesOpen;
    private double _noteH = 140;
    public bool NotesOpen => _notesOpen;
    /// <summary>Catatan ditutup, supaya jendela berhenti menerima papan ketik.</summary>
    public event Action? NotesClosed;
    private const int NoteMax = 20;

    private static string NotesPath => Path.Combine(Settings.Folder, "notes.json");

    private List<Note> Notes
    {
        get
        {
            if (_notes != null) return _notes;
            _notes = new List<Note>();
            try
            {
                if (File.Exists(NotesPath))
                    _notes = JsonSerializer.Deserialize<List<Note>>(File.ReadAllText(NotesPath)) ?? new List<Note>();
            }
            catch { _notes = new List<Note>(); }
            return _notes;
        }
    }

    private void SaveNotes()
    {
        try
        {
            Directory.CreateDirectory(Settings.Folder);
            File.WriteAllText(NotesPath, JsonSerializer.Serialize(Notes));
        }
        catch { }
    }

    public void OpenNotes()
    {
        if (!Settings.Current.NotesEnabled) return;
        // Hanya satu panel terbuka sekaligus.
        if (_clipOpen) CloseClipHistory();
        if (_ccOpen) CloseControl();
        if (_histOpen) CloseHistory();
        if (_panel != PanelKind.None) ClosePanel();
        _notesOpen = true;
        _popup = Popup.None;
        NoteInput.Text = "";
        RebuildNoteRows();
        Apply();
        Avalonia.Threading.Dispatcher.UIThread.Post(() => NoteInput.Focus(), Avalonia.Threading.DispatcherPriority.Input);
    }

    public void CloseNotes()
    {
        if (!_notesOpen) return;
        // Teks yang belum disimpan tetap disimpan, supaya tidak hilang.
        AddNoteFromInput();
        _notesOpen = false;
        _hover = false;
        _suppressHover = _pointerInside;
        _suppressSince = DateTime.Now;
        Apply();
        NotesClosed?.Invoke();
    }

    private void OnNoteKey(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) { e.Handled = true; if (!TryCopyCalc()) AddNoteFromInput(); }
        else if (e.Key == Key.Escape) { e.Handled = true; CloseNotes(); }
    }

    private void AddNoteFromInput()
    {
        var t = (NoteInput.Text ?? "").Trim();
        if (t.Length == 0 || _calcResult != null) return;
        if (t.StartsWith('?')) return;   // pencarian, bukan catatan baru
        NoteInput.Text = "";
        // "!15 Masak mie": timer 15 menit dengan nama, tidak disimpan sebagai catatan.
        if (TryLabeledTimer(t)) return;
        // "@tiap 08.00 Minum obat": pengingat setiap hari pada jam itu.
        var (text, remind, daily) = ParseDaily(t) is { } pd ? (pd.text, (DateTime?)pd.at, true)
                                  : ParseTomorrow(t) is { } pt ? (pt.text, (DateTime?)pt.at, false)
                                  : (ParseReminder(t).text, ParseReminder(t).at, false);
        Notes.Insert(0, new Note(text, DateTime.Now, RemindAt: remind, Daily: daily));
        if (remind is { } rr && !daily && rr.Date > DateTime.Today) _remindHint = L.T($"Diingatkan besok pukul {ClockOf(rr)}", $"Reminder tomorrow at {ClockOf(rr)}");
        else if (remind is { } r) _remindHint = daily ? L.T($"Diingatkan tiap hari pukul {ClockOf(r)}", $"Reminder every day at {ClockOf(r)}") : L.T($"Diingatkan pukul {ClockOf(r)}", $"Reminder at {ClockOf(r)}");
        if (Notes.Count > NoteMax) Notes.RemoveRange(NoteMax, Notes.Count - NoteMax);
        SaveNotes();
        if (_notesOpen) { RebuildNoteRows(); Apply(); }
    }

    public void PreviewNotes(params string[] texts)
    {
        _notes = new List<Note>();
        for (int i = 0; i < texts.Length; i++) _notes.Add(new Note(texts[i], DateTime.Now.AddMinutes(-(i * 37 + 3))));
        _notesOpen = true;
        _popup = Popup.None;
        RebuildNoteRows();
        Apply();
    }

    private void RebuildNoteRows()
    {
        int open = Notes.Count(x => !x.Done), done = Notes.Count - open;
        NoteTitle.Text = Notes.Count == 0 ? L.T("Catatan", "Notes") : L.T($"Catatan · {open}", $"Notes · {open}");
        BuildNoteActions(done);
        NoteHint.Text = _remindHint ?? L.T("Enter untuk simpan", "Enter to save");
        _remindHint = null;
        NoteHint.Cursor = null;
        ToolTip.SetTip(NoteHint, L.T("Tips: =12*3 untuk hitung, =17 agustus untuk sisa hari, @15 teks untuk pengingat 15 menit lagi, @tiap 08.00 teks untuk pengingat harian, !15 teks untuk timer bernama, klik kanan catatan untuk menyematkan",
                                     "Tips: =12*3 to calculate, =17 august for days left, @15 text for a reminder in 15 minutes, @daily 08:00 text for a daily reminder, !15 text for a named timer, right-click a note to pin it"));
        NoteInput.Watermark = L.T("Tulis catatan…", "Write a note…");
        NoteRows.Children.Clear();
        double h = 44 + 40 + 12;
        // Catatan yang disematkan selalu di atas.
        IEnumerable<Note> rest = Notes.Where(n => !n.Pinned);
        rest = Settings.Current.NoteSort switch
        {
            "old" => rest.OrderBy(n => n.At),
            "az" => rest.OrderBy(n => n.Text, StringComparer.Create(L.Culture, true)),
            _ => rest,
        };
        var list = Notes.Where(n => n.Pinned).Concat(rest).ToList();
        if (!string.IsNullOrEmpty(_noteFilter)) list = list.Where(n => n.Text.Contains(_noteFilter, StringComparison.CurrentCultureIgnoreCase)).ToList();
        if (list.Count == 0)
        {
            NoteRows.Children.Add(new TextBlock
            {
                Text = L.T("Belum ada catatan. Coba =17 agustus, !15 Masak mie, atau @tiap 08.00 Minum obat.",
                           "No notes yet. Try =17 august, !15 Cook noodles, or @daily 08:00 Take meds."),
                TextWrapping = TextWrapping.Wrap, FontSize = 12, Margin = new Thickness(8, 2, 8, 0),
                Foreground = new SolidColorBrush(Color.FromArgb(170, 255, 255, 255)),
            });
            _noteH = h + 36;
            return;
        }
        int shown = 0;
        foreach (var n in list)
        {
            if (shown++ >= 8) break;
            string one = string.Join(" ", n.Text.Split(new[] { '\r', '\n', '\t' }, StringSplitOptions.RemoveEmptyEntries)).Trim();
            var g = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
            g.Children.Add(new TextBlock
            {
                Text = one, FontSize = 12.5, TextTrimming = TextTrimming.CharacterEllipsis, MaxLines = 1, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
                TextDecorations = n.Done ? TextDecorations.Strikethrough : null,
                Foreground = n.Done ? new SolidColorBrush(Color.FromArgb(120, 255, 255, 255)) : Brushes.White,
            });
            var ago = new TextBlock
            {
                Text = n.RemindAt is { } ra ? (n.Daily ? L.T($"tiap {ClockOf(ra)}", $"daily {ClockOf(ra)}") : L.T($"ingat {ClockOf(ra)}", $"at {ClockOf(ra)}")) : n.Pinned ? L.T("disematkan", "pinned") : AgoLong(n.At),
                FontSize = 11, Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
                Foreground = n.RemindAt != null ? new SolidColorBrush(Gold) : n.Pinned ? new SolidColorBrush(Color.FromRgb(167, 139, 250)) : new SolidColorBrush(Color.FromArgb(120, 255, 255, 255)),
            };
            Grid.SetColumn(ago, 1);
            g.Children.Add(ago);
            var b = new Button
            {
                Content = g, Padding = new Thickness(9, 7), CornerRadius = new CornerRadius(10), Background = Brushes.Transparent,
                BorderThickness = new Thickness(0), HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch,
                HorizontalContentAlignment = Avalonia.Layout.HorizontalAlignment.Stretch, Cursor = new Cursor(StandardCursorType.Hand), Height = 34,
            };
            b.Classes.Add("cliprow");
            var text = n.Text;
            b.Click += async (_, _) =>
            {
                try { var cb = TopLevel.GetTopLevel(this)?.Clipboard; if (cb != null) await cb.SetTextAsync(text); } catch { }
                NoteHint.Text = L.T("Tersalin", "Copied");
            };
            Avalonia.Automation.AutomationProperties.SetName(b, L.T("Salin catatan: ", "Copy note: ") + one);
            var del = new Button { Padding = new Thickness(7), Margin = new Thickness(2, 0, 0, 0), VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center };
            del.Classes.Add("icon");
            del.Content = new Avalonia.Controls.Shapes.Path
            {
                Data = StreamGeometry.Parse("M6,6 L18,18 M18,6 L6,18"), Stroke = new SolidColorBrush(Color.FromArgb(150, 255, 255, 255)),
                StrokeThickness = 2.2, StrokeLineCap = PenLineCap.Round, Width = 9, Height = 9, Stretch = Stretch.Uniform,
            };
            Avalonia.Automation.AutomationProperties.SetName(del, L.T("Hapus catatan", "Delete note"));
            ToolTip.SetTip(del, L.T("Hapus", "Delete"));
            var note = n;
            del.Click += (_, _) => DeleteNoteWithUndo(note);
            b.PointerReleased += (_, e) => { if (e.InitialPressMouseButton == MouseButton.Right) { e.Handled = true; TogglePin(note); } };
            // Lingkaran centang: tandai catatan selesai (dicoret), klik lagi untuk membatalkan.
            var check = new Button { Padding = new Thickness(6), Margin = new Thickness(0, 0, 2, 0), VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center };
            check.Classes.Add("icon");
            check.Content = new Avalonia.Controls.Shapes.Path
            {
                Data = StreamGeometry.Parse(n.Done ? "M12,3 A9,9 0 1 1 11.99,3 Z M7.5,12.5 L10.5,15.5 L16.5,9" : "M12,3 A9,9 0 1 1 11.99,3 Z"),
                Stroke = new SolidColorBrush(n.Done ? Color.FromRgb(110, 231, 168) : Color.FromArgb(150, 255, 255, 255)),
                StrokeThickness = 2.2, StrokeLineCap = PenLineCap.Round, StrokeJoin = PenLineJoin.Round, Width = 14, Height = 14, Stretch = Stretch.Uniform,
            };
            Avalonia.Automation.AutomationProperties.SetName(check, n.Done ? L.T("Tandai belum selesai", "Mark as not done") : L.T("Tandai selesai", "Mark as done"));
            ToolTip.SetTip(check, n.Done ? L.T("Belum selesai", "Not done") : L.T("Selesai", "Done"));
            check.Click += (_, _) =>
            {
                int idx = Notes.IndexOf(note);
                if (idx >= 0) Notes[idx] = note with { Done = !note.Done };
                SaveNotes(); RebuildNoteRows(); Apply();
            };
            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
            row.Children.Add(check);
            Grid.SetColumn(b, 1);
            row.Children.Add(b);
            Grid.SetColumn(del, 2);
            row.Children.Add(del);
            NoteRows.Children.Add(row);
            h += 36;
        }
        // Baris kecil di bawah: urutan dan hapus yang sudah selesai (5.0).
        if (_noteActions.Children.Count > 0) { NoteRows.Children.Add(_noteActions); h += 34; }
        _noteH = h;
    }

    private static string AgoLong(DateTime at)
    {
        var d = DateTime.Now - at;
        if (d.TotalMinutes < 1) return L.T("baru saja", "just now");
        if (d.TotalMinutes < 60) return L.T($"{(int)d.TotalMinutes} mnt lalu", $"{(int)d.TotalMinutes} min ago");
        if (d.TotalHours < 24) return L.T($"{(int)d.TotalHours} jam lalu", $"{(int)d.TotalHours} h ago");
        return at.ToString(L.En ? "MMM d" : "d MMM", L.Culture);
    }

    // ================= Untuk pratinjau =================
    public void PreviewKaraoke(double p)
    {
        _karaokeP = p;
        LyrCur.Foreground = KaraokeBrush(p, 0x73);
        CompactLyric.Foreground = KaraokeBrush(p, 0x8C);
    }

    public void PreviewMicLevel(double level)
    {
        for (int i = 0; i < 12; i++) MicBars.Step(level);
    }

    public void PreviewTimerDone() => ShowNotice(L.T("Waktu habis", "Time's up"), L.T("Timer 10 menit selesai", "10 minute timer done"),
        TimerOrange, BellFill, null, null, L.T("+5 mnt", "+5 min"), () => { }, 10);
}
