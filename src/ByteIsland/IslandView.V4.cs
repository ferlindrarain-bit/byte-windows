using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using ByteIsland.Services;

namespace ByteIsland;

/// <summary>Tambahan Byte 4.0: musik, jam, pemberitahuan, catatan, tampilan, dan kestabilan.</summary>
public partial class IslandView
{
    private bool _capsOn;
    private string? _lastNoticeTitle, _lastNoticeSub;
    private DateTime _lastNoticeAt = DateTime.MinValue;
    private int _v4Sec = -1;
    private string? _remindHint;

    /// <summary>Geser waktu lirik dari Pengaturan (lirik bisa dimajukan atau dimundurkan).</summary>
    private static TimeSpan LyricShift => TimeSpan.FromSeconds(Settings.Current.LyricOffset);

    private void AttachV4(ISystemSource src)
    {
        _showTotal = Settings.Current.ShowTotalTime;
        // Animasi kecil saat Byte dibuka: pulau berkilau sekali dengan warna aksen.
        if (Settings.Current.StartupAnim && !App.PreviewMode)
            Avalonia.Threading.DispatcherTimer.RunOnce(() => StartGlow(UserAccent ?? Color.FromRgb(125, 180, 255)), TimeSpan.FromSeconds(0.9));
        src.OutputDeviceChanged += OnOutputDevice;
        src.NetworkNameChanged += OnNetworkName;
        TimerChanged += SaveTimerState;
        NoteHint.PointerPressed += (_, _) => UndoDeleteNote();
        RestoreTimerState();
        RestoreSavedClips();
        ApplyLookV4();
        Settings.Changed += () => Dispatcher.UIThread.Post(ApplyLookV4);
    }

    /// <summary>Dipanggil dua kali per detik dari OnHalfSecond.</summary>
    private void TickV4(DateTime now)
    {
        UpdateIdleLook();
        if (now.Second == _v4Sec) return;
        _v4Sec = now.Second;
        CheckSleepTimer(now);
        CheckAlarm(now);
        CheckBedtime(now);
        CheckNoteReminders(now);
        // Waktu urungkan habis: petunjuk "klik untuk urungkan" kembali seperti biasa.
        if ((_undoNote != null || _undoDone != null) && now > _undoUntil) { _undoNote = null; _undoDone = null; if (_notesOpen) { NoteHint.Text = L.T("Enter untuk simpan", "Enter to save"); NoteHint.Cursor = null; } }
        if (now.Second == 5) CheckWeekly(now);
        TickV5(now);
        TickV6(now);
        TickEyeBreak(now);
        CountUsage(now);
        if (_swActive) SaveStopwatchState();
    }

    // ================= Musik =================
    private DateTime? _sleepAt;
    public DateTime? SleepAt => _sleepAt;
    private int _sleepMinutes = 30;

    /// <summary>Pengatur waktu tidur: lagu dijeda setelah sekian menit.</summary>
    public void StartSleepTimer(int minutes)
    {
        _sleepAt = DateTime.Now.AddMinutes(minutes);
        _sleepMinutes = minutes;
        SetActIcon(MoonFill, null, Violet);
        SetActText(L.T("Lagu berhenti pukul", "Music stops at"), ClockOf(_sleepAt.Value), Violet);
        _wheelUntil = DateTime.Now.AddSeconds(2);
        Pop(Popup.Activity, 2.2);
    }

    public void CancelSleepTimer()
    {
        if (_sleepAt == null) return;
        _sleepAt = null;
        if (_sleepVol >= 0 && _src != null) { _src.SetVolume(_sleepVol); _sleepVol = -1; }
        SetActIcon(MoonFill, null, Color.FromArgb(170, 255, 255, 255));
        SetActText(L.T("Pengatur waktu tidur dibatalkan", "Sleep timer off"), "", Violet);
        Pop(Popup.Activity, 1.8);
    }

    private double _sleepVol = -1;

    private void CheckSleepTimer(DateTime now)
    {
        if (_sleepAt is not { } at) return;
        // 20 detik terakhir: volume turun pelan-pelan, supaya lagu tidak berhenti mendadak.
        double left = (at - now).TotalSeconds;
        if (left > 0 && left <= 20 && _media is { IsPlaying: true } && _src != null && _src.Volume > 0.02)
        {
            if (_sleepVol < 0) _sleepVol = _src.Volume;
            _src.SetVolume(_sleepVol * Math.Max(0.15, left / 20));
            return;
        }
        if (now < at) return;
        _sleepAt = null;
        if (_media is { IsPlaying: true } && _src != null)
        {
            _ = _src.PlayPauseAsync();
            // Volume dikembalikan setelah lagu dijeda, supaya besok tidak terlalu pelan.
            if (_sleepVol >= 0) { var v = _sleepVol; var s2 = _src; DispatcherTimer.RunOnce(() => s2.SetVolume(v), TimeSpan.FromSeconds(1.2)); }
            _sleepVol = -1;
            ShowNotice(L.T("Lagu dijeda", "Music paused"), L.T("Pengatur waktu tidur selesai. Selamat istirahat", "Sleep timer finished. Rest well"),
                       Violet, MoonFill, null, null, null, null, 5);
        }
    }

    /// <summary>Salin "Judul - Artis" lagu yang sedang diputar.</summary>
    public void CopyTrackTitle()
    {
        if (_media == null) return;
        string t = string.IsNullOrWhiteSpace(_media.Artist) ? _media.Title : $"{_media.Title} - {_media.Artist}";
        _ = CopyText(t);
        SetActIcon(ClipFill, ClipStroke, Mint);
        SetActText(L.T("Judul lagu tersalin", "Song title copied"), t, Mint);
        Pop(Popup.Activity, 1.8);
    }

    /// <summary>Jeda lagu (dipakai saat layar dikunci).</summary>
    public void PauseIfPlaying()
    {
        if (_media is { IsPlaying: true } && _src != null) _ = _src.PlayPauseAsync();
    }

    private static readonly (string key, double cur, double prev, double next)[] LyricSizes =
    {
        ("small", 15, 11, 12), ("normal", 17, 12, 13), ("large", 20, 13.5, 14.5),
    };

    private void ApplyLyricSize()
    {
        var z = LyricSizes.FirstOrDefault(x => x.key == Settings.Current.LyricSize);
        if (z.key == null) z = LyricSizes[1];
        LyrCur.FontSize = z.cur; LyrPrev.FontSize = z.prev; LyrNext.FontSize = z.next;
        LyricsPanel.Height = z.key == "large" ? 98 : 86;
    }

    // ================= Waktu layar dan musik hari ini =================
    private DateTime _usageSaved = DateTime.Now;

    private void CountUsage(DateTime now)
    {
        var s = Settings.Current;
        string day = now.ToString("yyyy-MM-dd");
        bool changed = false;
        if ((_src?.IdleSeconds ?? 0) < 120) { s.ScreenLog[day] = (s.ScreenLog.TryGetValue(day, out var v) ? v : 0) + 1; changed = true; }
        if (_media is { IsPlaying: true }) { s.MusicLog[day] = (s.MusicLog.TryGetValue(day, out var m) ? m : 0) + 1; changed = true; }
        // Disimpan tiap menit saja. Hanya angka detik per tanggal, 14 hari terakhir.
        if (changed && (now - _usageSaved).TotalSeconds >= 60)
        {
            _usageSaved = now;
            string old = now.AddDays(-14).ToString("yyyy-MM-dd");
            foreach (var log in new[] { s.ScreenLog, s.MusicLog })
                foreach (var k in log.Keys.Where(k => string.CompareOrdinal(k, old) < 0).ToList()) log.Remove(k);
            Settings.SaveQuiet();
        }
    }

    public static int ScreenSecondsToday => Settings.Current.ScreenLog.TryGetValue(DateTime.Now.ToString("yyyy-MM-dd"), out var v) ? v : 0;
    public static int MusicSecondsToday => Settings.Current.MusicLog.TryGetValue(DateTime.Now.ToString("yyyy-MM-dd"), out var v) ? v : 0;

    public static string Dur(int seconds)
    {
        int m = seconds / 60, h = m / 60; m %= 60;
        return h > 0 ? L.T($"{h} jam {m} mnt", $"{h} h {m} min") : L.T($"{m} mnt", $"{m} min");
    }

    // ================= Tanggal Hijriah dan pasaran Jawa =================
    private static readonly string[] HijriMonths =
    {
        "Muharram", "Safar", "Rabiul Awal", "Rabiul Akhir", "Jumadil Awal", "Jumadil Akhir",
        "Rajab", "Syakban", "Ramadan", "Syawal", "Zulkaidah", "Zulhijah",
    };
    private static readonly string[] PasaranNames = { "Legi", "Pahing", "Pon", "Wage", "Kliwon" };

    /// <summary>Pasaran Jawa. 17 Agustus 1945 adalah Jumat Legi.</summary>
    public static string PasaranOf(DateTime d)
    {
        int days = (int)(d.Date - new DateTime(1945, 8, 17)).TotalDays;
        return PasaranNames[((days % 5) + 5) % 5];
    }

    /// <summary>Tanggal Hijriah (perhitungan Umm al-Qura), misalnya "4 Rajab 1448".</summary>
    public static (int day, int month, int year)? HijriOf(DateTime d)
    {
        try
        {
            var cal = new UmAlQuraCalendar();
            return (cal.GetDayOfMonth(d), cal.GetMonth(d), cal.GetYear(d));
        }
        catch { return null; }
    }

    public static string HijriText(DateTime d, bool year)
    {
        if (HijriOf(d) is not { } h) return "";
        return year ? $"{h.day} {HijriMonths[h.month - 1]} {h.year}" : $"{h.day} {HijriMonths[h.month - 1]}";
    }

    public static bool IsRamadan(DateTime d) => HijriOf(d) is { month: 9 };

    /// <summary>Tanggal di pulau terbuka, dengan pasaran dan tanggal Hijriah kalau dinyalakan.</summary>
    private static string DateExtras(DateTime now, string d)
    {
        var s = Settings.Current;
        if (s.Pasaran)
        {
            int comma = d.IndexOf(',');
            d = comma > 0 ? d[..comma] + " " + PasaranOf(now) + d[comma..] : d + " " + PasaranOf(now);
        }
        if (s.HijriDate) d += " · " + HijriText(now, false);
        return d;
    }

    // ================= Alarm harian =================
    private DateTime? _snoozeUntil;
    private const string AlarmStroke = "M12,21 A8,8 0 1 1 12.01,21 Z M12,9 V13 L14.5,14.5 M4.5,4.5 L7,2.5 M19.5,4.5 L17,2.5";

    private void CheckAlarm(DateTime now)
    {
        var s = Settings.Current;
        if (_snoozeUntil is { } sn && now >= sn) { _snoozeUntil = null; RingAlarm(now); return; }
        if (!s.AlarmOn || now.Hour != s.AlarmHour || now.Minute != s.AlarmMinute) return;
        if (s.LastAlarm.Date == now.Date) return;
        if (s.AlarmWeekdays && now.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) return;
        // Alarm hari kerja juga diam di hari libur nasional.
        if (s.AlarmWeekdays && Holidays.On(now.Date) != null) return;
        s.LastAlarm = now;
        Settings.Save();
        RingAlarm(now);
    }

    private void RingAlarm(DateTime now)
    {
        // Alarm tetap berbunyi walau Jangan Ganggu menyala, karena dipasang sendiri.
        ShowNotice(L.T($"Alarm {ClockOf(now)}", $"Alarm {ClockOf(now)}"), now.Hour < 11 ? L.T("Selamat pagi", "Good morning") : L.T("Waktunya", "It's time"),
                   TimerOrange, null, AlarmStroke, null, L.T("Tunda 5 mnt", "Snooze 5 min"), () => { _snoozeUntil = DateTime.Now.AddMinutes(5); }, 25);
        StartGlow(TimerOrange);
        Beep(true);
    }

    public void PreviewAlarm(double secs = 60)
    {
        var at = DateTime.Today.AddHours(Settings.Current.AlarmHour).AddMinutes(Settings.Current.AlarmMinute);
        ShowNotice("Alarm " + ClockOf(at), L.T("Selamat pagi", "Good morning"), TimerOrange, null, AlarmStroke, null, L.T("Tunda 5 mnt", "Snooze 5 min"), () => { }, secs);
        if (secs < 30 && !App.PreviewMode) { Beep(true); StartGlow(TimerOrange); }
    }

    // ================= Pengingat tidur =================
    private void CheckBedtime(DateTime now)
    {
        var s = Settings.Current;
        if (!s.BedtimeOn || now.Hour != s.BedtimeHour || now.Minute != 0 || s.LastBedtime.Date == now.Date || Quiet) return;
        if ((_src?.IdleSeconds ?? 0) > 120) return;
        s.LastBedtime = now;
        Settings.Save();
        ShowNotice(L.T($"Sudah pukul {ClockOf(now)}", $"It's {ClockOf(now)}"), L.T("Simpan kerjaan, lalu istirahat", "Save your work and get some rest"),
                   Violet, MoonFill, null, null, L.T("Oke", "OK"), () => { }, 9);
    }

    // ================= Istirahat mata dengan hitung mundur =================
    private DateTime? _eyeEnds;

    private void StartEyeBreak()
    {
        _eyeEnds = DateTime.Now.AddSeconds(20);
        ShowNotice(L.T("Istirahatkan matamu", "Rest your eyes"), L.T("Lihat benda jauh · 20 detik", "Look far away · 20 seconds"), Teal, null, EyeStroke, null,
                   L.T("Lewati", "Skip"), () => { _eyeEnds = null; }, 22);
    }

    private void TickEyeBreak(DateTime now)
    {
        if (_eyeEnds is not { } end) return;
        if (!NoticeShowing) { _eyeEnds = null; return; }
        int left = (int)Math.Ceiling((end - now).TotalSeconds);
        if (left > 0) { NoticeSub.Text = L.T($"Lihat benda jauh · {left} detik", $"Look far away · {left} seconds"); return; }
        _eyeEnds = null;
        NoticeTitle.Text = L.T("Mata sudah istirahat", "Eyes rested");
        NoticeSub.Text = L.T("Lanjutkan kerjamu", "Back to work");
        _popupUntil = now.AddSeconds(2.5);
        StartGlow(Teal);
    }

    public void PreviewEyeCountdown(int left)
    {
        ShowNotice(L.T("Istirahatkan matamu", "Rest your eyes"), L.T($"Lihat benda jauh · {left} detik", $"Look far away · {left} seconds"), Teal, null, EyeStroke, null, L.T("Lewati", "Skip"), () => { }, 60);
    }

    // ================= Minum air: hitungan gelas hari ini =================
    private void ShowWaterReminder(double secs)
    {
        var s = Settings.Current;
        if (s.WaterDay.Date != DateTime.Today) { s.WaterDay = DateTime.Today; s.WaterToday = 0; }
        string sub = s.WaterToday == 0 ? L.T("Segelas air bikin tetap segar", "A glass of water keeps you fresh")
                   : s.WaterToday >= 8 ? L.T($"Sudah {s.WaterToday} gelas, target harian tercapai", $"{s.WaterToday} glasses, daily goal reached")
                                       : L.T($"Hari ini sudah {s.WaterToday} gelas dari 8", $"{s.WaterToday} of 8 glasses so far today");
        ShowNotice(L.T("Waktunya minum air", "Time for some water"), sub, Blue, null, DropStroke, null, L.T("Sudah minum", "Done"), () =>
        {
            var st = Settings.Current;
            if (st.WaterDay.Date != DateTime.Today) { st.WaterDay = DateTime.Today; st.WaterToday = 0; }
            st.WaterToday++;
            Settings.Save();
            SetActIcon(null, DropStroke, Blue);
            SetActText(L.T($"{st.WaterToday} gelas hari ini", $"{st.WaterToday} glasses today"), L.T("Mantap, tetap terhidrasi", "Nice, stay hydrated"), Blue);
            Pop(Popup.Activity, 2);
        }, secs);
    }

    // ================= Baterai =================
    private void ShowCriticalBattery(int pct)
    {
        ShowNotice(L.T($"Baterai tinggal {pct}%", $"Battery at {pct}%"), L.T("Colokkan pengisi daya sekarang", "Plug in your charger now"),
                   BatteryGlyph.Red, null, null, null, null, null, 12);
        NoticeGlyphStroke.Data = StreamGeometry.Parse("M3,7 H19 V17 H3 Z M21,10 V14 M6,10 V14");
        StartGlow(BatteryGlyph.Red);
        Beep(false);
    }

    private void ShowChargeLimit(int pct)
    {
        ShowNotice(L.T($"Baterai sudah {pct}%", $"Battery at {pct}%"), L.T("Cabut pengisi daya supaya baterai lebih awet", "Unplug to help your battery last longer"),
                   BatteryGlyph.Green, null, "M3,7 H19 V17 H3 Z M21,10 V14 M6,10 V14 M9,10 V14 M12,10 V14", null, null, null, 7);
    }

    public void PreviewCritical() { ShowCriticalBattery(5); _popupUntil = DateTime.Now.AddSeconds(60); }

    // ================= Suara pemberitahuan =================
    private void NoticeSound()
    {
        if (!Settings.Current.NoticeSound || Quiet || App.PreviewMode) return;
        Beep(false);
    }

    private static void Beep(bool loud)
    {
        PlayChime(loud);
    }

    // ================= Perangkat suara dan Wi-Fi =================
    private string? _outputName;
    private const string WifiStroke = "M2.5,9 A14,14 0 0 1 21.5,9 M5.5,12.5 A9.5,9.5 0 0 1 18.5,12.5 M8.5,16 A5,5 0 0 1 15.5,16 M12,19.5 H12.01";

    private void OnOutputDevice(string name)
    {
        bool first = _outputName == null;
        if (name == _outputName) return;   // nama yang sama dilaporkan lagi: tidak perlu diberitahukan
        var before = _outputName;
        _outputName = name;
        if (!first) CheckUnplug(before, name);
        if (first || !Settings.Current.AudioDeviceNotice || Quiet || NoticeShowing) return;
        // Nama perangkat sering panjang, jadi tampil di baris kedua.
        ShowNotice(L.T("Suara pindah ke", "Sound moved to"), name, Blue, null, SpeakerStroke, null, null, null, 3);
    }

    private void OnNetworkName(string name)
    {
        if (!Settings.Current.WifiNotice || Quiet || NoticeShowing) return;
        SetActIcon(null, WifiStroke, Mint);
        SetActText(L.T("Tersambung ke", "Connected to"), name, Mint);
        Pop(Popup.Activity, 2.2);
    }

    public void PreviewOutput(string name) { _outputName = "x"; OnOutputDevice(name); _popupUntil = DateTime.Now.AddSeconds(60); }

    // ================= Salinan: warna dan tautan =================
    private static readonly Regex HexRx = new(@"^#?([0-9a-fA-F]{6}|[0-9a-fA-F]{3})$");

    /// <summary>Teks yang disalin berupa kode warna atau tautan. Hanya saat riwayat salinan menyala.</summary>
    private bool ShowSpecialClip(string text)
    {
        var t = text.Trim();
        var m = HexRx.Match(t);
        // Angka biasa seperti "123" atau "202412" bukan warna: tanpa tanda #, harus ada huruf a sampai f.
        if (m.Success && !t.StartsWith('#') && (m.Groups[1].Value.Length == 3 || !m.Groups[1].Value.Any(char.IsLetter))) m = Match.Empty;
        if (m.Success)
        {
            var hex = m.Groups[1].Value;
            if (hex.Length == 3) hex = string.Concat(hex.Select(c => $"{c}{c}"));
            var c = Color.Parse("#" + hex);
            SetActIcon("M12,3 A9,9 0 1 1 11.99,3 Z", null, c);
            SetActText(L.T("Warna tersalin", "Color copied"), "#" + hex.ToUpperInvariant(), c);
            Pop(Popup.Activity, 2);
            return true;
        }
        if (Uri.TryCreate(t, UriKind.Absolute, out var u) && (u.Scheme == Uri.UriSchemeHttp || u.Scheme == Uri.UriSchemeHttps) && !t.Contains(' '))
        {
            var host = u.Host.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? u.Host[4..] : u.Host;
            SetActIcon(null, "M10,14 L14,10 M9,7.5 L11,5.5 A4,4 0 0 1 18.5,13 L16.5,15 M15,16.5 L13,18.5 A4,4 0 0 1 5.5,11 L7.5,9", Mint);
            SetActText(L.T("Tautan tersalin", "Link copied"), host, Mint);
            Pop(Popup.Activity, 1.8);
            return true;
        }
        return false;
    }

    // ================= Catatan: pengingat, sematkan, urungkan =================
    private static readonly Regex RemindRx = new(@"^@(?:(\d{1,3})|(\d{1,2})[.:](\d{2}))\s+(.+)$");

    /// <summary>"@15 beli kopi" = ingatkan 15 menit lagi. "@14.30 rapat" = ingatkan pukul 14.30.</summary>
    private static (string text, DateTime? at) ParseReminder(string t)
    {
        var m = RemindRx.Match(t.Trim());
        if (!m.Success) return (t, null);
        var now = DateTime.Now;
        DateTime at;
        if (m.Groups[1].Success)
        {
            int mins = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
            if (mins < 1) return (t, null);
            at = now.AddMinutes(mins);
        }
        else
        {
            int h = int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture), mi = int.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture);
            if (h > 23 || mi > 59) return (t, null);
            at = now.Date.AddHours(h).AddMinutes(mi);
            if (at <= now) at = at.AddDays(1);
        }
        return (m.Groups[4].Value.Trim(), at);
    }

    private void CheckNoteReminders(DateTime now)
    {
        if (_notes == null && !System.IO.File.Exists(NotesPath)) return;
        var due = Notes.FirstOrDefault(n => n.RemindAt is { } r && r <= now && !n.Done);
        if (due == null) return;
        int i = Notes.IndexOf(due);
        // Pengingat harian dijadwalkan lagi besok pada jam yang sama.
        Notes[i] = due with { RemindAt = due.Daily ? NextDaily(due.RemindAt!.Value, now) : null };
        SaveNotes();
        if (_notesOpen) RebuildNoteRows();
        // Pengingat harian tidak ditandai selesai, supaya besok tetap muncul.
        if (due.Daily)
            ShowNotice(L.T("Pengingat harian", "Daily reminder"), due.Text, Gold, null, NoteStroke, null, L.T("Oke", "OK"), () => { }, 15);
        else
        ShowNotice(L.T("Pengingat", "Reminder"), due.Text, Gold, null, NoteStroke, null, L.T("Selesai", "Done"), () =>
        {
            int k = Notes.FindIndex(n => n.Text == due.Text && n.At == due.At);
            if (k >= 0) { Notes[k] = Notes[k] with { Done = true }; SaveNotes(); }
        }, 15);
        StartGlow(Gold);
        Beep(false);
    }

    private Note? _undoNote;
    private int _undoIndex;
    private DateTime _undoUntil;

    private void DeleteNoteWithUndo(Note note)
    {
        _undoIndex = Notes.IndexOf(note);
        _undoNote = note;
        _undoUntil = DateTime.Now.AddSeconds(6);
        Notes.Remove(note);
        SaveNotes();
        RebuildNoteRows();
        NoteHint.Text = L.T("Dihapus · klik untuk urungkan", "Deleted · click to undo");
        NoteHint.Cursor = new Cursor(StandardCursorType.Hand);
        Apply();
    }

    private List<(Note n, int i)>? _undoDone;

    private void UndoDeleteNote()
    {
        // Urungkan "Hapus yang selesai": semua catatan kembali ke tempatnya.
        if (_undoDone is { Count: > 0 } many && DateTime.Now <= _undoUntil)
        {
            foreach (var (n, i) in many.OrderBy(x => x.i)) Notes.Insert(Math.Clamp(i, 0, Notes.Count), n);
            _undoDone = null;
            SaveNotes();
            RebuildNoteRows();
            NoteHint.Text = L.T("Catatan kembali", "Notes restored");
            Apply();
            return;
        }
        if (_undoNote == null || DateTime.Now > _undoUntil) return;
        Notes.Insert(Math.Clamp(_undoIndex, 0, Notes.Count), _undoNote);
        _undoNote = null;
        SaveNotes();
        RebuildNoteRows();
        NoteHint.Text = L.T("Catatan kembali", "Note restored");
        Apply();
    }

    private void TogglePin(Note note)
    {
        int i = Notes.IndexOf(note);
        if (i < 0) return;
        Notes[i] = note with { Pinned = !note.Pinned };
        SaveNotes();
        RebuildNoteRows();
        NoteHint.Text = Notes[i].Pinned ? L.T("Disematkan di atas", "Pinned to top") : L.T("Tidak disematkan", "Unpinned");
        Apply();
    }

    /// <summary>Semua catatan sebagai file teks biasa, lalu dibuka.</summary>
    public void OpenNotesAsText()
    {
        try
        {
            var path = System.IO.Path.Combine(Settings.Folder, L.T("catatan.txt", "notes.txt"));
            var lines = Notes.Select(n => (n.Done ? "[x] " : n.Pinned ? "[*] " : "[ ] ") + n.Text + $"   ({n.At:yyyy-MM-dd HH:mm})"
                + (n.RemindAt is { } r ? (n.Daily ? L.T($"   [tiap {ClockOf(r)}]", $"   [daily {ClockOf(r)}]") : L.T($"   [ingat {r:yyyy-MM-dd} {ClockOf(r)}]", $"   [remind {r:yyyy-MM-dd} {ClockOf(r)}]")) : ""));
            System.IO.Directory.CreateDirectory(Settings.Folder);
            System.IO.File.WriteAllLines(path, lines);
            if (OperatingSystem.IsWindows())
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch { }
    }

    public void OpenNotesWith(string text)
    {
        OpenNotes();
        NoteInput.Text = text;
        NoteInput.CaretIndex = text.Length;
    }

    // ================= Timer dan stopwatch tetap jalan setelah Byte dibuka ulang =================
    private void SaveTimerState()
    {
        var s = Settings.Current;
        s.TimerEndsAt = _timerEnd;
        s.TimerKindSaved = _timerEnd == null ? null : _timerKind.ToString();
        s.TimerLabelSaved = _timerEnd == null ? null : _timerLabel;   // nama timer ikut tersimpan
        Settings.SaveQuiet();
    }

    private void RestoreTimerState()
    {
        var s = Settings.Current;
        if (s.TimerEndsAt is { } end && end > DateTime.Now.AddSeconds(5) && !App.PreviewMode)
        {
            _timerKind = Enum.TryParse<TimerKind>(s.TimerKindSaved, out var k) ? k : TimerKind.Plain;
            _timerEnd = end;
            _timerMinutes = Math.Max(1, (int)Math.Ceiling((end - DateTime.Now).TotalMinutes));
            _timerLabel = s.TimerLabelSaved;
            _timerLastShown = -1;
            UpdateTimerView();
            UpdateClock();
        }
        else if (s.TimerEndsAt != null) { s.TimerEndsAt = null; s.TimerKindSaved = null; Settings.SaveQuiet(); }
        if (s.StopwatchStartedAt is { } st && st < DateTime.Now && (DateTime.Now - st).TotalHours < 24 && !App.PreviewMode && !TimerRunning)
        {
            _swActive = true; _swRunning = true;
            _swStartedAt = st; _swAccum = TimeSpan.Zero; _swLastShown = -1;
            UpdateTimerView();
            UpdateClock();
        }
    }

    private DateTime? _swSavedStart;

    private void SaveStopwatchState()
    {
        DateTime? start = _swActive && _swRunning ? _swStartedAt - _swAccum : null;
        if (start == _swSavedStart) return;
        _swSavedStart = start;
        Settings.Current.StopwatchStartedAt = start;
        Settings.SaveQuiet();
    }

    // ================= Tampilan =================
    private void ApplyLookV4()
    {
        var s = Settings.Current;
        PillSurface.GlowScale = s.GlowLevel switch { "soft" => 0.6, "bright" => 1.4, _ => 1.0 };
        BatteryGlyph.LowAt = s.LowBattery;
        BatteryGlyph.Colored = s.ColorBattery;
        PillSurface.HighContrast = s.HighContrast;
        Surface.InvalidateVisual();
        foreach (var g in new[] { CompactBattery, ActBattery, InfoBattery }) g.InvalidateVisual();
        ApplyLyricSize();
        if (!s.StopwatchStartedAt.HasValue && _swActive && _swRunning) SaveStopwatchState();
        if (!_swActive && s.StopwatchStartedAt.HasValue) SaveStopwatchState();
    }

    private double _idleOpacity = 1;

    /// <summary>Pulau kecil bisa dibuat sedikit transparan, dan meredup saat komputer tidak dipakai.</summary>
    private void UpdateIdleLook()
    {
        var s = Settings.Current;
        bool compact = (_active == CompactLayer || _active == PeekLayer) && !_hover;
        double target = 1;
        if (compact)
        {
            target = s.IdleOpacity;
            if (s.DimWhenAway && (_src?.IdleSeconds ?? 0) > 300) target = Math.Min(target, 0.45);
        }
        if (Math.Abs(target - _idleOpacity) < 0.01) return;
        // Pelan-pelan supaya tidak terasa berkedip.
        _idleOpacity += Math.Sign(target - _idleOpacity) * Math.Min(Math.Abs(target - _idleOpacity), target > _idleOpacity ? 0.5 : 0.08);
        PillHost.Opacity = _idleOpacity;
    }

    // ================= Ringkasan fokus tiap Senin =================
    private void CheckWeekly(DateTime now)
    {
        var s = Settings.Current;
        if (!s.WeeklySummary || now.DayOfWeek != DayOfWeek.Monday || now.Hour < 8 || s.LastWeekly.Date == now.Date) return;
        if (Quiet || NoticeShowing || (_src?.IdleSeconds ?? 0) > 60) return;
        s.LastWeekly = now;
        Settings.SaveQuiet();
        int focus = 0, screen = 0;
        for (int d = 1; d <= 7; d++)
        {
            string k = now.AddDays(-d).ToString("yyyy-MM-dd");
            if (s.FocusLog != null && s.FocusLog.TryGetValue(k, out var f)) focus += f;
            if (s.ScreenLog.TryGetValue(k, out var sc)) screen += sc;
        }
        if (focus == 0 && screen < 3600) return;
        string sub = focus > 0 ? L.T($"Fokus {Dur(focus * 60)}", $"Focus {Dur(focus * 60)}") : "";
        if (screen >= 3600) sub += (sub.Length > 0 ? " · " : "") + L.T($"layar {Dur(screen)}", $"screen {Dur(screen)}");
        ShowNotice(L.T("Minggu lalu", "Last week"), sub, Teal, null, FocusRing, null, null, null, 8);
    }

    public void PreviewWeekly() { Settings.Current.LastWeekly = default; ShowNotice(L.T("Minggu lalu", "Last week"), L.T("Fokus 6 jam 15 mnt · layar 31 jam 40 mnt", "Focus 6 h 15 min · screen 31 h 40 min"), Teal, null, FocusRing, null, null, null, 60); }

    /// <summary>Penghemat baterai Windows sedang menyala: cuaca diambil lebih jarang.</summary>
    public bool SaverOn { get; private set; }

    /// <summary>Hasil "Periksa pembaruan sekarang" dari menu tray.</summary>
    public void ShowUpdateCheck(bool ok, string? latest)
    {
        SetActIcon(SparkFill, null, ok ? Mint : Color.FromArgb(170, 255, 255, 255));
        SetActText(ok ? L.T("ByteIsland sudah versi terbaru", "ByteIsland is up to date") : L.T("Tidak bisa memeriksa pembaruan", "Couldn't check for updates"),
                   ok ? UpdateChecker.Current : L.T("Periksa internetmu", "Check your connection"), Mint);
        Pop(Popup.Activity, 2.4);
    }

    // ================= Pusat Kontrol: tombol baru =================
    private static bool _keepAwake;
    public static bool KeepAwake => _keepAwake;

    /// <summary>Layar tidak mati dan komputer tidak tidur selama tombol ini menyala.</summary>
    public static void ToggleKeepAwake()
    {
        _keepAwake = !_keepAwake;
#if WINDOWS
        const uint ES_CONTINUOUS = 0x80000000, ES_SYSTEM_REQUIRED = 0x1, ES_DISPLAY_REQUIRED = 0x2;
        try { Services.Native.SetThreadExecutionState(_keepAwake ? ES_CONTINUOUS | ES_SYSTEM_REQUIRED | ES_DISPLAY_REQUIRED : ES_CONTINUOUS); } catch { }
#endif
    }

    private static void OpenUri(string uri)
    {
        try
        {
            if (OperatingSystem.IsWindows())
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(uri) { UseShellExecute = true });
        }
        catch { }
    }

    private const string CoffeeStroke = "M5,9 H16 V14 A5,5 0 0 1 11,19 H10 A5,5 0 0 1 5,14 Z M16,10.5 H17.5 A2.5,2.5 0 0 1 17.5,15.5 H16 M8,3 V6 M11,3 V6 M14,3 V6";
    private const string SpeakerOffStroke = "M4,9.5 H7.5 L12,5.5 V18.5 L7.5,14.5 H4 Z M16,9.5 L21,14.5 M21,9.5 L16,14.5";
    private const string BtGlyph = "M7,7.5 L17,16.5 L12,21 V3 L17,7.5 L7,16.5";
    private const string NightStroke = "M12,3 A9,9 0 1 0 21,12 A7,7 0 0 1 12,3 Z M17,3 V6 M15.5,4.5 H18.5";
    private const string CalcStroke = "M6,3 H18 A1.5,1.5 0 0 1 19.5,4.5 V19.5 A1.5,1.5 0 0 1 18,21 H6 A1.5,1.5 0 0 1 4.5,19.5 V4.5 A1.5,1.5 0 0 1 6,3 Z M8,7 H16 M8,12 H9 M12,12 H13 M16,12 H16 M8,16 H9 M12,16 H13 M16,16 V16";
    private const string PickStroke = "M14.5,4.5 L19.5,9.5 M17,7 L8,16 L5,19 H5 L4,20 M8,16 L5.5,13.5 L14.5,4.5";
    private const string BinStroke = "M4,6.5 H20 M9.5,6.5 V4 H14.5 V6.5 M6.5,6.5 L7.5,20 H16.5 L17.5,6.5 M10.5,10.5 V16 M13.5,10.5 V16";

    /// <summary>Semua tombol Pusat Kontrol, dalam urutan bawaan.</summary>
    public static readonly (string key, string id, string en)[] CcCatalog =
    {
        ("quiet", "Senyap", "Quiet"), ("dark", "Mode gelap", "Dark mode"), ("mic", "Bisukan mic", "Mute mic"), ("focus", "Fokus", "Focus"),
        ("stopwatch", "Stopwatch", "Stopwatch"), ("notes", "Catatan", "Notes"), ("snip", "Tangkapan", "Screenshot"), ("lock", "Kunci layar", "Lock"),
        ("downloads", "Unduhan", "Downloads"), ("clips", "Salinan", "Clipboard"), ("history", "Riwayat", "Notices"), ("settings", "Pengaturan", "Settings"),
        ("awake", "Tetap menyala", "Stay awake"), ("mute", "Bisukan suara", "Mute sound"), ("wifi", "Wi-Fi", "Wi-Fi"), ("bluetooth", "Bluetooth", "Bluetooth"),
        ("night", "Lampu malam", "Night light"), ("calc", "Kalkulator", "Calculator"), ("pick", "Ambil warna", "Pick color"), ("bin", "Sampah", "Recycle Bin"),
        ("calendar", "Kalender", "Calendar"), ("songs", "Lagu hari ini", "Songs today"), ("clocks", "Jam dunia", "World clocks"), ("laps", "Lap", "Laps"),
        ("taskmgr", "Pengelola Tugas", "Task Manager"), ("sound", "Panel suara", "Sound panel"), ("ip", "Alamat IP", "IP address"), ("pinpanel", "Tahan terbuka", "Keep open"),
        ("monitor", "Pemantau", "Monitor"), ("activities", "Aktivitas", "Activities"), ("launcher", "Peluncur", "Launcher"),
    };

    /// <summary>Tombol yang dipilih di Pengaturan, atau 12 tombol bawaan.</summary>
    public static List<string> CcChosen
    {
        get
        {
            var list = Settings.Current.CcTileKeys.Where(k => CcCatalog.Any(c => c.key == k)).Distinct().Take(16).ToList();
            return list.Count > 0 ? list : CcCatalog.Take(12).Select(c => c.key).ToList();
        }
    }
}
