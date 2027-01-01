using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Media;
using Avalonia.Threading;
using ByteIsland.Services;

namespace ByteIsland;

/// <summary>Byte 6.0: acara dari kalender iCal milik pengguna.</summary>
public partial class IslandView
{
    private DateTime _icsNextLoad = DateTime.MinValue;
    private string? _icsLoadedUrl;
    private bool _icsLoading;
    private readonly HashSet<string> _icsReminded = new();
    private static readonly Color CalBlue = Color.FromRgb(129, 140, 248);

    /// <summary>Muat ulang kalender sekarang (misalnya setelah tautan diubah di Pengaturan).</summary>
    public void ReloadCalendar() { _icsNextLoad = DateTime.MinValue; TickCalendar(DateTime.Now); }

    private void TickCalendar(DateTime now)
    {
        var url = Settings.Current.IcsUrl;
        if (string.IsNullOrWhiteSpace(url)) { if (_icsLoadedUrl != null) { IcsCalendar.Clear(); _icsLoadedUrl = null; } return; }
        if (App.PreviewMode) return;
        if (!_icsLoading && (now >= _icsNextLoad || url != _icsLoadedUrl))
        {
            _icsLoading = true;
            _icsNextLoad = now.AddMinutes(30);
            var u = url;
            Task.Run(async () =>
            {
                bool ok = await IcsCalendar.LoadAsync(u);
                Dispatcher.UIThread.Post(() =>
                {
                    _icsLoading = false;
                    _icsLoadedUrl = u;
                    if (!ok) _icsNextLoad = DateTime.Now.AddMinutes(5);
                    if (_panel == PanelKind.Calendar) RebuildPanel();
                    Apply();
                    CalendarLoaded?.Invoke();
                });
            });
        }
        CheckEventReminders(now);
    }

    /// <summary>Kalender selesai dimuat (untuk Pengaturan).</summary>
    public static event Action? CalendarLoaded;

    private void CheckEventReminders(DateTime now)
    {
        int mins = Settings.Current.IcsRemind;
        if (mins <= 0) return;
        foreach (var e in IcsCalendar.Events)
        {
            if (e.AllDay || e.Start <= now || e.Start - now > TimeSpan.FromMinutes(mins)) continue;
            string key = e.Title + "|" + e.Start.Ticks;
            if (!_icsReminded.Add(key)) continue;
            int left = Math.Max(1, (int)Math.Round((e.Start - now).TotalMinutes));
            var link = e.Link;
            ShowNotice(e.Title, L.T($"{left} menit lagi · pukul {ClockOf(e.Start)}", $"In {left} min · at {ClockOf(e.Start)}") + (e.Location is { Length: > 0 } loc && link == null ? " · " + loc : ""),
                       CalBlue, null, CalStroke, null, link != null ? L.T("Gabung", "Join") : null, link != null ? () => OpenUri(link) : null, 10, priority: 2);
            Chime();
        }
        if (_icsReminded.Count > 500) _icsReminded.Clear();
    }

    /// <summary>Acara yang sedang berlangsung atau mulai dalam satu jam, sebagai aktivitas.</summary>
    private IEnumerable<LiveActivity> CalendarActivities()
    {
        var now = DateTime.Now;
        foreach (var e in IcsCalendar.Events.Where(e => !e.AllDay && e.End > now && e.Start - now < TimeSpan.FromMinutes(60)).Take(2))
        {
            bool on = e.Start <= now;
            var link = e.Link;
            var acts = link != null ? new (string, Action)[] { (L.T("Gabung", "Join"), () => OpenUri(link)) } : Array.Empty<(string, Action)>();
            yield return new LiveActivity("cal:" + e.Start.Ticks, e.Title,
                on ? L.T($"Sedang berlangsung, selesai {ClockOf(e.End)}", $"Happening now, ends {ClockOf(e.End)}")
                   : L.T($"Mulai {ClockOf(e.Start)}, {Math.Max(1, (int)Math.Ceiling((e.Start - now).TotalMinutes))} menit lagi", $"Starts {ClockOf(e.Start)}, in {Math.Max(1, (int)Math.Ceiling((e.Start - now).TotalMinutes))} min"),
                CalStroke, false, CalBlue, on ? Math.Clamp((now - e.Start).TotalSeconds / Math.Max(60, (e.End - e.Start).TotalSeconds), 0, 1) : -1,
                on ? 1 : (e.Start - now).TotalMinutes <= 15 ? 1 : 0, false, acts);
        }
    }

    private static List<CalEvent> EventsOn(DateTime date) => IcsCalendar.Events.Where(e => e.Start.Date <= date && (e.AllDay ? e.End.Date > date : e.End > date)).ToList();

    public void PreviewCalendarEvents()
    {
        var t = DateTime.Today;
        var ics = "BEGIN:VCALENDAR\nBEGIN:VEVENT\nUID:p1\nDTSTART:" + t.AddHours(9).ToString("yyyyMMdd'T'HHmmss") + "\nDTEND:" + t.AddHours(9.5).ToString("yyyyMMdd'T'HHmmss")
                + "\nRRULE:FREQ=WEEKLY;BYDAY=MO,WE,FR\nSUMMARY:" + L.T("Stand-up tim", "Team stand-up") + "\nLOCATION:https://meet.google.com/abc-defg-hij\nEND:VEVENT\n"
                + "BEGIN:VEVENT\nUID:p2\nDTSTART:" + DateTime.Now.AddMinutes(12).ToString("yyyyMMdd'T'HHmmss") + "\nDTEND:" + DateTime.Now.AddMinutes(72).ToString("yyyyMMdd'T'HHmmss")
                + "\nSUMMARY:" + L.T("Presentasi ke klien", "Client presentation") + "\nEND:VEVENT\n"
                + "BEGIN:VEVENT\nUID:p3\nDTSTART;VALUE=DATE:" + t.AddDays(4).ToString("yyyyMMdd") + "\nDTEND;VALUE=DATE:" + t.AddDays(5).ToString("yyyyMMdd")
                + "\nSUMMARY:" + L.T("Ulang tahun Ibu", "Mom's birthday") + "\nEND:VEVENT\nEND:VCALENDAR\n";
        typeof(IcsCalendar).GetProperty("Events")!.SetValue(null, IcsCalendar.Parse(ics, t.AddDays(-2), t.AddDays(60)));
    }
}
