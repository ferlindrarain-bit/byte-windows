using System;
using System.Collections.Generic;

namespace ByteIsland;

// Keadaan contoh untuk gambar promosi Byte 4.0.
public partial class IslandView
{
    public void PreviewSleep(int minutes) { StartSleepTimer(minutes); _popupUntil = DateTime.Now.AddSeconds(60); }
    public void PreviewChargeLimit(int pct) { ShowChargeLimit(pct); _popupUntil = DateTime.Now.AddSeconds(60); }
    public void PreviewBedtime()
    {
        var at = DateTime.Today.AddHours(23);
        ShowNotice(L.T($"Sudah pukul {ClockOf(at)}", $"It's {ClockOf(at)}"), L.T("Simpan kerjaan, lalu istirahat", "Save your work and get some rest"),
                   Violet, MoonFill, null, null, L.T("Oke", "OK"), () => { }, 60);
    }
    public void PreviewWater4(int count)
    {
        Settings.Current.WaterDay = DateTime.Today;
        Settings.Current.WaterToday = count;
        ShowWaterReminder(60);
    }
    public void PreviewSpecialClip(string text) { ShowSpecialClip(text); _popupUntil = DateTime.Now.AddSeconds(60); }
    public void PreviewWifi(string name) { OnNetworkName(name); _popupUntil = DateTime.Now.AddSeconds(60); }

    /// <summary>Catatan dengan satu yang disematkan dan satu pengingat.</summary>
    public void PreviewNotes4(string input, string pinned, string remind, params string[] rest)
    {
        _notes = new List<Note>
        {
            new(pinned, DateTime.Now.AddDays(-2), Pinned: true),
            new(remind, DateTime.Now.AddMinutes(-4), RemindAt: DateTime.Today.AddHours(15).AddMinutes(30) > DateTime.Now ? DateTime.Today.AddHours(15).AddMinutes(30) : DateTime.Now.AddMinutes(25)),
        };
        for (int i = 0; i < rest.Length; i++) _notes.Add(new Note(rest[i], DateTime.Now.AddMinutes(-(i * 41 + 12))));
        _notesOpen = true;
        _popup = Popup.None;
        RebuildNoteRows();
        NoteInput.Text = input;
        OnNoteTextChanged();
        Apply();
    }

    // ---- Hanya untuk uji langsung ----
    public void DemoSleepIn(double seconds) => _sleepAt = DateTime.Now.AddSeconds(seconds);
    public void DemoDeleteFirstNote() { if (Notes.Count > 0) DeleteNoteWithUndo(Notes[0]); }
    public void DemoUndo() => UndoDeleteNote();
    public void DemoPinLast() { if (Notes.Count > 0) TogglePin(Notes[^1]); }
    public string DemoNotesText() => string.Join(" | ", Notes.ConvertAll(n => $"{n.Text}{(n.Pinned ? "[pin]" : "")}{(n.RemindAt is { } r ? "[@" + r.ToString("HH:mm:ss") + "]" : "")}"));
    public string DemoNoticeText() => $"{NoticeTitle.Text} / {NoticeSub.Text} / showing={NoticeShowing}";
}
