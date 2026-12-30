using System;
using System.Collections.Generic;

namespace ByteIsland;

// Keadaan contoh untuk gambar promosi Byte 5.0, dan perintah uji langsung.
public partial class IslandView
{
    public void PreviewPanel(PanelKind kind)
    {
        _popup = Popup.None;
        if (_panel != kind) TogglePanel(kind); else { RebuildPanel(); Apply(); }
    }

    public void PreviewSongs()
    {
        var s = Settings.Current;
        s.SongDay = DateTime.Today;
        s.SongLog = new List<string>
        {
            "14:32|Senja di Dermaga|Nara Biru", "14:28|Kota Tanpa Tidur|Arka Lima", "13:55|Pulang|Nara Biru",
            "13:51|Hujan Bulan Juni|Sora", "11:20|Pagi yang Pelan|Kala", "10:47|Lampu Jalan|Arka Lima",
        };
        s.ArtistWeek = new Dictionary<string, int> { ["Nara Biru"] = 14, ["Arka Lima"] = 9, ["Sora"] = 4 };
        s.ArtistWeekStart = DateTime.Today.AddDays(-(((int)DateTime.Today.DayOfWeek + 6) % 7));
        PreviewPanel(PanelKind.Songs);
    }

    public void PreviewLaps(params double[] seconds)
    {
        double total = 0;
        foreach (var sec in seconds) total += sec;
        PreviewStopwatch(total + 4.2);   // stopwatch baru menghapus lap lama, jadi dimulai dulu
        _laps.Clear();
        total = 0;
        foreach (var sec in seconds) { total += sec; _laps.Insert(0, TimeSpan.FromSeconds(total)); }
        PreviewPanel(PanelKind.Laps);
    }

    public void PreviewClips5(string[] pins, params string[] clips)
    {
        Settings.Current.ClipHistory = true;
        Settings.Current.ClipPins = new List<string>(pins);
        _clips.Clear();
        for (int i = 0; i < clips.Length; i++) _clips.Add((clips[i], DateTime.Now.AddMinutes(-(i * 7 + 2))));
        PreviewOpenClip();
    }

    /// <summary>Catatan dengan pengingat harian, satu yang selesai, dan tombol urutan.</summary>
    public void PreviewNotes5(string input, string daily, string done, params string[] rest)
    {
        var at = DateTime.Today.AddHours(20) > DateTime.Now ? DateTime.Today.AddHours(20) : DateTime.Today.AddDays(1).AddHours(8);
        _notes = new List<Note> { new(daily, DateTime.Now.AddDays(-3), RemindAt: at, Daily: true) };
        for (int i = 0; i < rest.Length; i++) _notes.Add(new Note(rest[i], DateTime.Now.AddMinutes(-(i * 37 + 9))));
        _notes.Add(new Note(done, DateTime.Now.AddHours(-5), Done: true));
        _notesOpen = true;
        _popup = Popup.None;
        RebuildNoteRows();
        NoteInput.Text = input;
        OnNoteTextChanged();
        Apply();
    }

    public void PreviewNamedTimer(int minutes, string label, double left)
    {
        StartTimer(minutes);
        _timerLabel = label;
        _popup = Popup.None;
        PreviewTimerLeft(left);
        Apply();
    }

    public void PreviewCpu() => ShowNotice(L.T("Prosesor sibuk terus", "Processor busy"), L.T("97% selama 1 menit", "97% for a minute"),
                                           Gold, null, PulseStroke, null, L.T("Pengelola Tugas", "Task Manager"), () => { }, 60);
    public void PreviewHeat() => ShowNotice(L.T("Panas sekali, terasa 36°", "Very hot, feels 36°"), L.T("Minum lebih banyak dan hindari terik siang", "Drink more and avoid the midday sun"),
                                            Avalonia.Media.Color.FromRgb(251, 146, 60), null, "M12,8 A4,4 0 1 1 11.99,8 Z M12,2.5 V4.5 M12,19.5 V21.5 M2.5,12 H4.5 M19.5,12 H21.5", null, null, null, 60);
    public void PreviewLoud() => ShowNotice(L.T("Volume cukup keras", "Volume is quite loud"), L.T("Turunkan sedikit untuk menjaga telingamu", "Turn it down a bit to protect your ears"),
                                            Gold, null, SpeakerStroke, null, null, null, 60);
    public void PreviewUnplug() => ShowNotice(L.T("Lagu dijeda", "Music paused"), L.T("Earphone terlepas", "Earphones disconnected"), Blue, null, SongStroke, null, null, null, 60);
    public void PreviewCountdownDay(string name) => ShowNotice(L.T($"Hari ini: {name}", $"Today: {name}"), L.T("Hari yang kamu tunggu sudah tiba", "The day you were counting down to is here"),
                                                              Gold, null, CalStroke, null, null, null, 60);
    public void PreviewScroll() { ShowScroll(true); _popupUntil = DateTime.Now.AddSeconds(60); }

    public void PreviewDays() { _fcDays = true; Apply(); }
    public void PreviewPrayerCompact(DateTime at, string key) { _prayerPreview = true; _prayerPreviewAt = at; _prayerPreviewKey = key; _popup = Popup.None; Apply(); }

    // ---- Hanya untuk uji langsung ----
    public void DemoPanel(string which) => TogglePanel(which switch { "songs" => PanelKind.Songs, "clocks" => PanelKind.Clocks, "laps" => PanelKind.Laps, _ => PanelKind.Calendar });
    public void DemoLap() => AddLap();
    public void DemoPinClip(string text) => TogglePinClip(text);
    public string DemoPanelText() => $"panel={_panel} laps={_laps.Count} timerLabel={_timerLabel} pins={Settings.Current.ClipPins.Count} clips={_clips.Count}";
}
