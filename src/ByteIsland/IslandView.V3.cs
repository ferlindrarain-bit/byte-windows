using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using ByteIsland.Services;

namespace ByteIsland;

/// <summary>Fitur Byte 3.0: riwayat pemberitahuan, jadwal sholat, cuaca lengkap, pengingat baru, dan kontrol baru.</summary>
public partial class IslandView
{
    // ================= Riwayat pemberitahuan (Ctrl+Alt+H) =================
    private sealed record NoticeLog(string Title, string Sub, Color Tint, string? Fill, string? Stroke, DateTime At, Action? Act = null);
    private readonly List<NoticeLog> _hist = new();
    private bool _histOpen, _histHadPointer;
    private DateTime _histOpenedAt, _histLeftAt = DateTime.MaxValue;
    private double _histH = 120;
    private static int HistMax => Settings.Current.HistCount;
    public bool HistoryOpen => _histOpen;

    private void LogNotice(string title, string sub, Color tint, string? fill, string? stroke, Action? act = null)
    {
        if (App.PreviewMode && !_histPreview) return;
        _hist.Insert(0, new NoticeLog(title, sub, tint, fill, stroke, DateTime.Now, act));
        CountMissed(title);
        if (_hist.Count > HistMax) _hist.RemoveRange(HistMax, _hist.Count - HistMax);
        if (_histOpen) { RebuildHistRows(); Apply(); }
    }
    private bool _histPreview;
    private readonly HashSet<string> _histExpanded = new();

    public void ToggleHistory()
    {
        if (_histOpen) { CloseHistory(); return; }
        if (_notesOpen) CloseNotes();
        if (_clipOpen) CloseClipHistory();
        if (_ccOpen) CloseControl();
        if (_panel != PanelKind.None) ClosePanel();
        _histOpen = true;
        _histHadPointer = _pointerInside;
        _histLeftAt = DateTime.MaxValue;
        _histOpenedAt = DateTime.Now;
        _popup = Popup.None;
        RebuildHistRows();
        Apply();
    }

    private void CloseHistory()
    {
        if (!_histOpen) return;
        _histOpen = false;
        _hover = false;
        _suppressHover = _pointerInside;
        _suppressSince = DateTime.Now;
        Apply();
    }

    private void TickHistory(DateTime now)
    {
        if (!_histOpen) return;
        bool inside = _pointerInside || HistLayer.IsPointerOver;
        if (inside) { _histHadPointer = true; _histLeftAt = DateTime.MaxValue; }
        else if (_histHadPointer && _histLeftAt == DateTime.MaxValue) _histLeftAt = now;
        if ((_histHadPointer && !inside && (now - _histLeftAt).TotalSeconds > 0.7)
            || (!_histHadPointer && (now - _histOpenedAt).TotalSeconds > 9))
            CloseHistory();
    }

    private void RebuildHistRows()
    {
        HistTitle.Text = L.T("Pemberitahuan terakhir", "Recent notices");
        HistClear.Content = L.T("Bersihkan", "Clear");
        HistClear.IsVisible = _hist.Count > 0;
        HistRows.Children.Clear();
        double h = 44 + 10;
        if (_hist.Count == 0)
        {
            HistRows.Children.Add(new TextBlock
            {
                Text = L.T("Belum ada pemberitahuan. Yang muncul di pulau akan tercatat di sini sampai ByteIsland ditutup.",
                           "No notices yet. Anything shown on the island is listed here until ByteIsland closes."),
                TextWrapping = TextWrapping.Wrap, FontSize = 12, Margin = new Thickness(8, 2, 8, 0),
                Foreground = new SolidColorBrush(Color.FromArgb(170, 255, 255, 255)),
            });
            _histH = h + 40;
            return;
        }
        // 7.0: pemberitahuan dengan judul sama dikelompokkan jadi satu baris dengan jumlahnya.
        // Klik jumlahnya untuk membuka atau menutup kelompok.
        var rows = new List<(NoticeLog N, int Count, bool Head)>();
        foreach (var grp in _hist.GroupBy(x => x.Title))
        {
            var list = grp.ToList();
            bool open = _histExpanded.Contains(grp.Key);
            rows.Add((list[0], list.Count, true));
            if (open) foreach (var more in list.Skip(1)) rows.Add((more, 1, false));
        }
        foreach (var (n, count, head) in rows)
        {
            var g = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), Height = 38, Margin = new Thickness(head ? 4 : 22, 0, 4, 0) };
            var tile = new Border
            {
                Width = 26, Height = 26, CornerRadius = new CornerRadius(8), VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
                Background = new SolidColorBrush(Color.FromArgb(52, n.Tint.R, n.Tint.G, n.Tint.B)),
            };
            var brush = new SolidColorBrush(n.Tint);
            tile.Child = new Viewbox
            {
                Width = 14, Height = 14,
                Child = new Canvas
                {
                    Width = 24, Height = 24,
                    Children =
                    {
                        new Avalonia.Controls.Shapes.Path { Data = n.Fill == null ? null : StreamGeometry.Parse(n.Fill), Fill = brush },
                        new Avalonia.Controls.Shapes.Path { Data = n.Stroke == null ? null : StreamGeometry.Parse(n.Stroke), Stroke = brush, StrokeThickness = 2.2, StrokeLineCap = PenLineCap.Round, StrokeJoin = PenLineJoin.Round },
                    },
                },
            };
            g.Children.Add(tile);
            var texts = new StackPanel { Margin = new Thickness(10, 0, 8, 0), VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center };
            texts.Children.Add(new TextBlock { Text = n.Title, FontSize = 12.5, FontWeight = FontWeight.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis, MaxLines = 1 });
            if (n.Sub.Length > 0)
                texts.Children.Add(new TextBlock { Text = n.Sub, FontSize = 11, Foreground = new SolidColorBrush(Color.FromArgb(150, 255, 255, 255)), TextTrimming = TextTrimming.CharacterEllipsis, MaxLines = 1 });
            Grid.SetColumn(texts, 1);
            g.Children.Add(texts);
            var ago = new TextBlock { Text = AgoLong(n.At), FontSize = 11, Foreground = new SolidColorBrush(Color.FromArgb(120, 255, 255, 255)), VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center };
            if (count > 1)
            {
                var title = n.Title;
                bool isOpen = _histExpanded.Contains(title);
                var badge = new Button
                {
                    Content = (isOpen ? "▴ " : "") + count + "×", FontSize = 11, Padding = new Thickness(7, 1), Margin = new Thickness(0, 0, 8, 0),
                    VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
                };
                badge.Classes.Add("chip");
                ToolTip.SetTip(badge, isOpen ? L.T("Tutup kelompok", "Collapse") : L.T($"Tampilkan {count} pemberitahuan ini", $"Show all {count}"));
                badge.Click += (_, _) => { if (!_histExpanded.Remove(title)) _histExpanded.Add(title); RebuildHistRows(); Apply(); };
                var right = new StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center };
                right.Children.Add(badge);
                right.Children.Add(ago);
                Grid.SetColumn(right, 2);
                g.Children.Add(right);
            }
            else
            {
                Grid.SetColumn(ago, 2);
                g.Children.Add(ago);
            }
            Avalonia.Automation.AutomationProperties.SetName(g, n.Title + ", " + n.Sub);
            // Pemberitahuan yang punya tindakan (misalnya membuka file unduhan) bisa diklik lagi dari sini.
            if (n.Act is { } act)
            {
                g.Cursor = new Cursor(StandardCursorType.Hand);
                g.Background = Brushes.Transparent;
                ToolTip.SetTip(g, L.T("Klik untuk membuka lagi", "Click to open again"));
                g.PointerReleased += (_, e) =>
                {
                    if (e.InitialPressMouseButton != MouseButton.Left) return;
                    CloseHistory();
                    try { act(); } catch { }
                };
            }
            // Klik kanan: hapus pemberitahuan ini saja dari riwayat (baru di 5.0).
            var item = n;
            g.Background ??= Brushes.Transparent;
            g.PointerReleased += (_, e) =>
            {
                if (e.InitialPressMouseButton != MouseButton.Right) return;
                e.Handled = true;
                // Kelompok yang tertutup: hapus semua yang berjudul sama.
                if (head && count > 1 && !_histExpanded.Contains(item.Title)) _hist.RemoveAll(x => x.Title == item.Title);
                else _hist.Remove(item);
                RebuildHistRows();
                Apply();
            };
            if (n.Act == null) ToolTip.SetTip(g, L.T("Klik kanan untuk menghapus dari riwayat", "Right-click to remove from history"));
            HistRows.Children.Add(g);
            h += 40;
        }
        // Paling tinggi 10 baris; sisanya bisa digulir.
        _histH = Math.Min(h, 44 + 10 + 10 * 40);
    }

    public void PreviewHistory()
    {
        _histPreview = true;
        _hist.Clear();
        LogNotice(L.T("Unduhan selesai", "Download finished"), "laporan-akhir-tahun.pdf · 2,4 MB", Blue, null, DownArrowStroke);
        LogNotice(L.T("Waktunya minum air", "Time for some water"), L.T("Segelas air bikin tetap segar", "A glass of water keeps you fresh"), Blue, null, DropStroke);
        LogNotice(L.T("Waktu habis", "Time's up"), L.T("Timer 10 menit selesai", "10 minute timer done"), TimerOrange, BellFill, null);
        LogNotice(L.T("Tangkapan layar tersimpan", "Screenshot saved"), "Screenshot 2026-12-24 101522.png", Mint, null, ShotStroke);
        _hist[0] = _hist[0] with { At = DateTime.Now.AddMinutes(-2) };
        _hist[1] = _hist[1] with { At = DateTime.Now.AddMinutes(-18) };
        _hist[2] = _hist[2] with { At = DateTime.Now.AddMinutes(-41) };
        _hist[3] = _hist[3] with { At = DateTime.Now.AddMinutes(-75) };
        _histPreview = false;
        if (!_histOpen) ToggleHistory(); else { RebuildHistRows(); Apply(); }
    }

    private const string DownArrowStroke = "M12,4 V15 M7.5,10.5 L12,15 L16.5,10.5 M5,19.5 H19";
    private const string ShotStroke = "M4,8 V5.5 A1.5,1.5 0 0 1 5.5,4 H8 M16,4 H18.5 A1.5,1.5 0 0 1 20,5.5 V8 M20,16 V18.5 A1.5,1.5 0 0 1 18.5,20 H16 M8,20 H5.5 A1.5,1.5 0 0 1 4,18.5 V16";

    // ================= Jadwal sholat =================
    private string? _prayerNotified;
    private const string MosqueFill = "M14.5,3 A9,9 0 1 0 21,15.2 A7,7 0 0 1 14.5,3 Z";
    private static readonly Color PrayerGreen = Color.FromRgb(110, 231, 183);

    private bool PrayerReady => Settings.Current.PrayerTimes && !string.IsNullOrEmpty(Settings.Current.WeatherPlace)
                                && Math.Abs(Settings.Current.WeatherLat) <= 90 && Math.Abs(Settings.Current.WeatherLon) <= 180;

    private void UpdatePrayerLine(DateTime now)
    {
        if (!PrayerReady) { InfoPrayer.IsVisible = false; return; }
        var s = Settings.Current;
        var next = PrayerTimes.Next(now, s.WeatherLat, s.WeatherLon);
        if (next == null) { InfoPrayer.IsVisible = false; return; }
        InfoPrayer.IsVisible = true;
        var left = next.At - now;
        string when = left.TotalMinutes < 1 ? L.T("sekarang", "now")
            : left.TotalMinutes < 60 ? L.T($"{(int)Math.Ceiling(left.TotalMinutes)} menit lagi", $"in {(int)Math.Ceiling(left.TotalMinutes)} min")
            : L.T($"{(int)left.TotalHours} jam {left.Minutes} mnt lagi", $"in {(int)left.TotalHours} h {left.Minutes} min");
        PrayerText.Text = $"{PrayerTimes.NameOn(next.Key, next.At)} {ClockOf(next.At)} · {when}";
        var all = PrayerTimes.For(now, s.WeatherLat, s.WeatherLon);
        // Imsak 10 menit sebelum Subuh, seperti jadwal Kemenag.
        string imsak = all.FirstOrDefault(p => p.Key == "fajr") is { } fj ? L.T("Imsak  ", "Imsak  ") + ClockOf(fj.At.AddMinutes(-10)) + "\n" : "";
        if (IsRamadan(now) && next.Key == "fajr" && next.At.AddMinutes(-10) > now)
            PrayerText.Text = $"Imsak {ClockOf(next.At.AddMinutes(-10))} · {PrayerTimes.Name(next.Key)} {ClockOf(next.At)}";
        ToolTip.SetTip(InfoPrayer, imsak + string.Join("\n", all.Select(p => $"{PrayerTimes.Name(p.Key)}  {ClockOf(p.At)}")) + "\n" +
                                   L.T("Dihitung dengan cara Kemenag untuk ", "Calculated with the Kemenag method for ") + s.WeatherPlace);
    }

    /// <summary>Pengingat 10 menit sebelum waktu sholat, dan saat waktunya tiba.</summary>
    private void CheckPrayer(DateTime now)
    {
        if (!PrayerReady || !Settings.Current.PrayerReminder) return;
        var next = PrayerTimes.Next(now, Settings.Current.WeatherLat, Settings.Current.WeatherLon);
        if (next == null) return;
        double mins = (next.At - now).TotalMinutes;
        string name = PrayerTimes.NameOn(next.Key, next.At);
        string keySoon = next.At.ToString("yyyyMMddHHmm") + "s", keyNow = next.At.ToString("yyyyMMddHHmm") + "n";
        if (mins <= 10 && mins > 9 && _prayerNotified != keySoon && _prayerNotified != keyNow)
        {
            _prayerNotified = keySoon;
            if (Quiet) return;
            ShowNotice(L.T($"{name} 10 menit lagi", $"{name} in 10 minutes"), L.T($"Pukul {ClockOf(next.At)}", $"At {ClockOf(next.At)}"),
                       PrayerGreen, MosqueFill, null, null, null, null, 7);
        }
        // Tepat waktunya: satu menit setelah waktu sebelumnya berlalu, "Next" sudah menunjuk ke waktu berikutnya,
        // jadi periksa waktu-waktu hari ini.
        foreach (var p in PrayerTimes.For(now, Settings.Current.WeatherLat, Settings.Current.WeatherLon))
        {
            if (p.Key == "sunrise") continue;
            double since = (now - p.At).TotalSeconds;
            string k = p.At.ToString("yyyyMMddHHmm") + "n";
            if (since >= 0 && since < 60 && _prayerNotified != k)
            {
                _prayerNotified = k;
                if (Quiet) return;
                ShowNotice(L.T($"Waktunya {PrayerTimes.NameOn(p.Key, p.At)}", $"Time for {PrayerTimes.NameOn(p.Key, p.At)}"), L.T($"Pukul {ClockOf(p.At)}, {Settings.Current.WeatherPlace?.Split(',')[0]}", $"{ClockOf(p.At)}, {Settings.Current.WeatherPlace?.Split(',')[0]}"),
                           PrayerGreen, MosqueFill, null, null, null, null, 9, priority: 2);
                StartGlow(PrayerGreen);
                return;
            }
        }
    }

    public void PreviewPrayerSoon(DateTime at, string key, double secs = 60) =>
        ShowNotice(L.T($"{PrayerTimes.Name(key)} 10 menit lagi", $"{PrayerTimes.Name(key)} in 10 minutes"), L.T($"Pukul {ClockOf(at)}", $"At {ClockOf(at)}"),
                   PrayerGreen, MosqueFill, null, null, null, null, secs);

    private static string ClockOf(DateTime t) => Settings.Current.Use12h
        ? t.ToString("h:mm tt", CultureInfo.InvariantCulture)
        : t.ToString(L.En ? "HH:mm" : "HH.mm", CultureInfo.InvariantCulture);

    // ================= Cuaca lengkap dan matahari =================
    private int _wxMoreLines;

    private void UpdateWeatherMore()
    {
        var w = _weather;
        var s = Settings.Current;
        if (w == null || !InfoWx.IsVisible) { InfoWxMore.IsVisible = false; return; }
        var parts = new List<string>();
        bool f = s.WeatherUnit == "f";
        if (s.WeatherDetails)
        {
            if (!double.IsNaN(w.Feels) && Math.Abs(w.Feels - w.Temp) >= 1.5) parts.Add(L.T($"Terasa {Math.Round(w.Feels):0}°", $"Feels {Math.Round(w.Feels):0}°"));
            if (w.Humidity >= 0) parts.Add(L.T($"Lembap {w.Humidity}%", $"Humidity {w.Humidity}%"));
            if (!double.IsNaN(w.Wind)) parts.Add(L.T($"Angin {Math.Round(w.Wind):0} {(f ? "mph" : "km/j")}", $"Wind {Math.Round(w.Wind):0} {(f ? "mph" : "km/h")}"));
        }
        if (s.SunTimes && s.WeatherReady)
        {
            var now = DateTime.Now;
            var t = PrayerTimes.For(now, s.WeatherLat, s.WeatherLon);
            // Tanpa ihtiyat: matahari terbit dan terbenam yang sebenarnya.
            var rise = t[1].At.AddMinutes(2);
            var set = t[4].At.AddMinutes(-2);
            if (now < rise) parts.Add(L.T($"Terbit {ClockOf(rise)}", $"Sunrise {ClockOf(rise)}"));
            else if (now < set) parts.Add(L.T($"Terbenam {ClockOf(set)}", $"Sunset {ClockOf(set)}"));
            else parts.Add(L.T($"Terbit {ClockOf(PrayerTimes.For(now.AddDays(1), s.WeatherLat, s.WeatherLon)[1].At.AddMinutes(2))}", $"Sunrise {ClockOf(PrayerTimes.For(now.AddDays(1), s.WeatherLat, s.WeatherLon)[1].At.AddMinutes(2))}"));
        }
        // Kualitas udara (baru di 5.0), di baris sendiri supaya tidak terpotong.
        string? air = s.AirQuality && w.Aqi >= 0 ? L.T($"Udara {WeatherService.AqiLabel(w.Aqi)} (AQI {w.Aqi})", $"Air {WeatherService.AqiLabel(w.Aqi)} (AQI {w.Aqi})") : null;
        InfoWxMore.IsVisible = parts.Count > 0 || air != null;
        // Baris pendek supaya tidak terpotong: dua keterangan per baris.
        var lines = new List<string>();
        for (int i = 0; i < parts.Count; i += 2) lines.Add(string.Join(" · ", parts.Skip(i).Take(2)));
        if (air != null) lines.Add(air);
        if (lines.Count > 3) lines = lines.Take(3).ToList();
        InfoWxMore.Text = string.Join("\n", lines);
        _wxMoreLines = lines.Count;
        var tip = new List<string>();
        if (!double.IsNaN(w.UvMax)) tip.Add(L.T($"Indeks UV tertinggi hari ini: {Math.Round(w.UvMax):0}", $"Highest UV index today: {Math.Round(w.UvMax):0}"));
        if (s.GoldenHour && s.WeatherReady && GoldenHourText() is { } gh) tip.Add(gh);
        if (s.MoonPhase) tip.Add(Holidays.MoonName(Holidays.MoonPhase(DateTime.Now)));
        // Kapan cuaca terakhir diambil, supaya tahu kalau datanya sudah lama (misalnya saat tanpa internet).
        var age = DateTime.Now - w.At;
        if (age.TotalMinutes >= 1)
            tip.Add(age.TotalMinutes < 60 ? L.T($"Diperbarui {(int)age.TotalMinutes} menit lalu", $"Updated {(int)age.TotalMinutes} min ago")
                                          : L.T($"Diperbarui {(int)age.TotalHours} jam lalu", $"Updated {(int)age.TotalHours} h ago"));
        ToolTip.SetTip(InfoWxMore, tip.Count > 0 ? string.Join("\n", tip) : null);
        if (s.GoldenHour && GoldenHourText() is { } g2 && lines.Count < 3) { InfoWxMore.Text += "\n" + g2; _wxMoreLines++; }
    }

    /// <summary>Indeks UV tinggi di siang hari: sekali sehari, ajak pakai pelindung.</summary>
    private void CheckUv(DateTime now)
    {
        var w = _weather;
        var s = Settings.Current;
        if (w == null || !s.UvAlert || !s.WeatherReady || double.IsNaN(w.Uv) || w.Uv < 8) return;
        if (now.Hour < 9 || now.Hour >= 15 || s.LastUvAlert.Date == now.Date || Quiet || NoticeShowing || _hover) return;
        s.LastUvAlert = now;
        Settings.Save();
        ShowNotice(L.T($"UV sangat tinggi ({Math.Round(w.Uv):0})", $"Very high UV ({Math.Round(w.Uv):0})"),
                   L.T("Pakai tabir surya kalau keluar ruangan", "Wear sunscreen if you go outside"), Gold, null, UvSunRays, null, null, null, 7);
    }

    private const string UvSunRays = "M12,8 A4,4 0 1 1 11.99,8 Z M12,2.5 V4.5 M12,19.5 V21.5 M2.5,12 H4.5 M19.5,12 H21.5 M5.3,5.3 L6.7,6.7 M17.3,17.3 L18.7,18.7 M5.3,18.7 L6.7,17.3 M17.3,6.7 L18.7,5.3";

    // ================= Tanda jam penuh, peregangan, dan sapaan pagi =================
    private int _lastChimeHour = -1;
    private DateTime _stretchSince = DateTime.Now;
    private bool _stretchOn;
    private const string StretchStroke = "M12,4.5 A1.8,1.8 0 1 1 11.99,4.5 Z M5,9 L12,10.5 L19,9 M12,10.5 V15 M12,15 L8.5,21 M12,15 L15.5,21";

    private void CheckRhythm(DateTime now)
    {
        var s = Settings.Current;
        // Tanda jam penuh.
        if (s.HourChime && now.Minute == 0 && now.Second < 5 && now.Hour != _lastChimeHour)
        {
            _lastChimeHour = now.Hour;
            if (!Quiet && !NoticeShowing && !_hover)
            {
                SetActIcon(null, "M12,3 A9,9 0 1 1 11.99,3 Z M12,7 V12 L15.5,14", _accent);
                SetActText(L.T("Pukul ", "It's ") + ClockOf(now), "", _accent);
                Pop(Popup.Activity, 2.2);
                StartGlow(_accent);
            }
        }
        // Peregangan setiap jam pemakaian.
        if (s.StretchReminder != _stretchOn) { _stretchOn = s.StretchReminder; _stretchSince = now; }
        if (_stretchOn)
        {
            double idle = _src?.IdleSeconds ?? 0;
            if (idle > 300) _stretchSince = now;
            else if ((now - _stretchSince).TotalMinutes >= 60 && !Quiet && !NoticeShowing && !_hover && _popup == Popup.None)
            {
                _stretchSince = now;
                ShowNotice(L.T("Waktunya peregangan", "Time to stretch"), L.T("Berdiri dan gerakkan badan sebentar", "Stand up and move for a moment"),
                           Teal, null, StretchStroke, null, L.T("Oke", "OK"), () => { }, 9);
            }
        }
        // Sapaan pagi: sekali sehari, saat komputer mulai dipakai.
        if (s.MorningGreeting && now.Hour >= 5 && now.Hour < 11 && s.LastGreeting.Date != now.Date
            && (DateTime.Now - _startedAt).TotalSeconds > 20 && (_src?.IdleSeconds ?? 0) < 30 && !Quiet && !NoticeShowing && !_hover && _popup == Popup.None)
        {
            s.LastGreeting = now;
            Settings.Save();
            ShowGreeting(now);
        }
    }

    private void ShowGreeting(DateTime now)
    {
        string sub;
        var w = _weather;
        if (w != null && Settings.Current.WeatherReady)
            sub = L.T($"{Math.Round(w.Temp):0}° {WeatherWord(w.Kind)} di {Settings.Current.WeatherPlace?.Split(',')[0]}",
                      $"{Math.Round(w.Temp):0}° and {WeatherWord(w.Kind).ToLowerInvariant()} in {Settings.Current.WeatherPlace?.Split(',')[0]}");
        else
            sub = now.ToString(L.En ? "dddd, MMMM d" : "dddd, d MMMM", L.Culture);
        ShowNotice(L.T("Selamat pagi", "Good morning"), sub, Gold, null, UvSunRays, null, null, null, 6);
        StartGlow(Gold);
        ScheduleTip();
    }

    public void PreviewGreeting(bool hold = true) { ShowGreeting(DateTime.Now); if (hold) _popupUntil = DateTime.Now.AddSeconds(60); }

    private static string WeatherWord(WeatherKind k) => k switch
    {
        WeatherKind.Clear => L.T("cerah", "Clear"),
        WeatherKind.PartCloud => L.T("cerah berawan", "Partly cloudy"),
        WeatherKind.Cloud => L.T("berawan", "Cloudy"),
        WeatherKind.Fog => L.T("berkabut", "Foggy"),
        WeatherKind.Drizzle => L.T("gerimis", "Drizzle"),
        WeatherKind.Rain => L.T("hujan", "Rain"),
        WeatherKind.Snow => L.T("bersalju", "Snow"),
        _ => L.T("badai petir", "Thunderstorm"),
    };

    // ================= Perkiraan baterai penuh =================
    private DateTime _chgAt;
    private int _chgPct = -1;
    private double _chgRate; // persen per menit

    private void TrackCharge(BatteryInfo b)
    {
        if (!b.HasBattery || !b.PluggedIn || !b.Charging || b.Percent >= 100) { _chgPct = -1; _chgRate = 0; return; }
        var now = DateTime.Now;
        if (_chgPct < 0 || b.Percent < _chgPct) { _chgPct = b.Percent; _chgAt = now; return; }
        double mins = (now - _chgAt).TotalMinutes;
        if (b.Percent > _chgPct && mins >= 2)
        {
            double rate = (b.Percent - _chgPct) / mins;
            _chgRate = _chgRate <= 0 ? rate : _chgRate * 0.5 + rate * 0.5;
            _chgPct = b.Percent; _chgAt = now;
        }
    }

    /// <summary>Teks perkiraan penuh, atau null kalau belum bisa diperkirakan.</summary>
    private string? FullInText()
    {
        if (_chgRate <= 0.05 || !_battery.Charging || _battery.Percent >= 100) return null;
        int mins = (int)Math.Round((100 - _battery.Percent) / _chgRate);
        if (mins <= 0 || mins > 600) return null;
        return mins < 60 ? L.T($"Penuh ±{mins} menit lagi", $"Full in ~{mins} min")
                         : L.T($"Penuh ±{mins / 60} jam {mins % 60} menit lagi", $"Full in ~{mins / 60} h {mins % 60} min");
    }

    public void PreviewCharging(int pct, double ratePerMin) { _chgRate = ratePerMin; _battery = new BatteryInfo(true, pct, true, true); UpdateBatteryGlyphs(); }

    // ================= Kalkulator di kotak catatan =================
    private string? _calcResult;
    private double _calcValue;

    private DateTime _calcCopiedAt = DateTime.MinValue;

    private void OnNoteTextChanged()
    {
        var t = (NoteInput.Text ?? "").Trim();
        _calcResult = null;
        // Kabar "tersalin" tetap terlihat sebentar setelah kotak dikosongkan.
        if (t.Length == 0 && (DateTime.Now - _calcCopiedAt).TotalSeconds < 2.5) return;
        if (t.StartsWith('=') && t.Length > 1 && Calc.TryEval(t[1..], out var v))
        {
            _calcResult = Calc.Format(v);
            _calcValue = v;
            if (Calc.LastText is { } lt) _calcResult = lt;
            string res = Calc.LastText ?? Calc.Pretty(v) + (Calc.LastUnit is { } u ? " " + u : "");
            // Hasil panjang (misalnya tanggal) tampil tanpa petunjuk Enter, supaya tidak menabrak judul.
            NoteHint.Text = "= " + res + (res.Length <= 14 ? L.T("  · Enter untuk salin", "  · Enter to copy") : "");
            ToolTip.SetTip(NoteHint, L.T("Tekan Enter untuk menyalin hasilnya", "Press Enter to copy the answer"));
        }
        else if (t.StartsWith('?'))
        {
            // "?kopi": cari catatan yang memuat kata itu (baru di 5.0).
            _noteFilter = t[1..].Trim();
            RebuildNoteRows();
            Apply();
            int found = _noteFilter.Length == 0 ? Notes.Count : Notes.Count(n => n.Text.Contains(_noteFilter, StringComparison.CurrentCultureIgnoreCase));
            NoteHint.Text = _noteFilter.Length == 0 ? L.T("Ketik kata yang dicari", "Type a word to find") : L.T($"{found} cocok", $"{found} found");
            return;
        }
        else NoteHint.Text = L.T("Enter untuk simpan", "Enter to save");
        if (_noteFilter != null) { _noteFilter = null; RebuildNoteRows(); Apply(); }
    }
    private string? _noteFilter;

    /// <summary>Enter pada hitungan: hasilnya disalin, bukan disimpan sebagai catatan.</summary>
    private bool TryCopyCalc()
    {
        if (_calcResult == null) return false;
        var r = _calcResult;
        Calc.Ans = _calcValue;
        LogCalc((NoteInput.Text ?? "").Trim().TrimStart('='), r);
        _ = CopyText(r);
        NoteInput.Text = "";
        NoteHint.Text = L.T($"{r} tersalin", $"{r} copied");
        _calcCopiedAt = DateTime.Now;
        _calcResult = null;
        return true;
    }

    private async System.Threading.Tasks.Task CopyText(string text)
    {
        try { var cb = TopLevel.GetTopLevel(this)?.Clipboard; if (cb != null) await cb.SetTextAsync(text); } catch { }
    }

    // ================= Timer kedua bisa diatur =================
    private void OnTimer2Wheel(object? sender, PointerWheelEventArgs e)
    {
        e.Handled = true;
        int m = Settings.Current.Timer2Minutes;
        int step = m >= 60 ? 10 : m >= 20 ? 5 : 1;
        m = Math.Clamp(m + (e.Delta.Y > 0 ? step : -step), 1, 180);
        Settings.Current.Timer2Minutes = m;
        _timer2Dirty = DateTime.Now;
        UpdateTimer2Label();
    }
    private DateTime _timer2Dirty = DateTime.MinValue;

    private void UpdateTimer2Label() =>
        Timer15.Content = L.T($"{Settings.Current.Timer2Minutes} mnt", $"{Settings.Current.Timer2Minutes} min");

    private void SaveTimer2IfDue(DateTime now)
    {
        if (_timer2Dirty != DateTime.MinValue && (now - _timer2Dirty).TotalSeconds > 1.5) { _timer2Dirty = DateTime.MinValue; Settings.Save(); }
    }

    // ================= Musik: waktu total dan lompat 5 detik =================
    private bool _showTotal;
    private int _v3Sec = -1;

    /// <summary>Roda mouse di atas garis waktu lagu: lompat 5 detik maju atau mundur.</summary>
    private void OnTimelineWheel(object? sender, PointerWheelEventArgs e)
    {
        var m = _media;
        if (m == null || _src == null || m.Duration <= TimeSpan.Zero) return;
        e.Handled = true;
        var basePos = _seekAt is { } at && (DateTime.Now - at).TotalSeconds < 2.5 ? _seekPos + (m.IsPlaying ? DateTime.Now - at : TimeSpan.Zero) : m.CurrentPosition;
        var target = basePos + TimeSpan.FromSeconds(e.Delta.Y > 0 ? 5 : -5);
        if (target < TimeSpan.Zero) target = TimeSpan.Zero;
        if (target >= m.Duration) target = m.Duration - TimeSpan.FromSeconds(1);
        _seekPos = target;
        _seekAt = DateTime.Now;
        _ = _src.SeekAsync(target);
        UpdateTimeline();
    }

    // ================= Kontrol baru =================
    private DateTime _pressAt = DateTime.MinValue;
    private Point _pressPos;
    private bool _longFired;

    /// <summary>Tekan dan tahan pulau sebentar: buka Pusat Kontrol.</summary>
    private void CheckLongPress(DateTime now)
    {
        if (_pressAt == DateTime.MinValue || _longFired || !Settings.Current.LongPressControl || _moveFrom != null) return;
        if ((now - _pressAt).TotalSeconds >= 0.6)
        {
            _longFired = true;
            _pressAt = DateTime.MinValue;
            if (!_ccOpen) ToggleControl();
        }
    }

    /// <summary>Ctrl+Alt+Space: buka pulau tanpa mouse, atau tutup lagi.</summary>
    private bool _keyOpen;
    private DateTime _keyOpenedAt;

    public void ToggleOpenByKey()
    {
        if (_ccOpen) { CloseControl(); return; }
        if (_histOpen) { CloseHistory(); return; }
        if (_hover) { _hover = false; _keyOpen = false; Apply(); return; }
        _hover = true;
        _keyOpen = true;
        _keyOpenedAt = DateTime.Now;
        _popup = Popup.None;
        Apply();
    }

    private void TickKeyOpen(DateTime now)
    {
        if (!_keyOpen) return;
        if (_pointerInside) { _keyOpen = false; return; }
        if (!_hover) { _keyOpen = false; return; }
        // Tanpa kursor, pulau tetap terbuka 6 detik lalu menutup sendiri.
        if ((now - _keyOpenedAt).TotalSeconds > 6) { _keyOpen = false; _hover = false; Apply(); }
    }

    /// <summary>Pengambil warna (Ctrl+Alt+P): warna di bawah kursor disalin sebagai kode HEX.</summary>
    public void ShowPickedColor(Color c)
    {
        string hex = $"#{c.R:X2}{c.G:X2}{c.B:X2}";
        _ = CopyText(hex);
        SetActIcon("M12,3 A9,9 0 1 1 11.99,3 Z", null, c);
        SetActText(hex, L.T("Disalin", "Copied"), c.R + c.G + c.B < 120 ? Colors.White : c);
        Pop(Popup.Activity, 2.6);
        LogNotice(L.T($"Warna {hex} disalin", $"Color {hex} copied"), $"RGB {c.R}, {c.G}, {c.B}", c, "M12,3 A9,9 0 1 1 11.99,3 Z", null);
    }

    // ================= Pusat Kontrol: judul dan tombol baru =================
    private const string ClipBoardStroke = "M9,4 H15 V7 H9 Z M9,5.5 H6.5 A1.5,1.5 0 0 0 5,7 V19.5 A1.5,1.5 0 0 0 6.5,21 H17.5 A1.5,1.5 0 0 0 19,19.5 V7 A1.5,1.5 0 0 0 17.5,5.5 H15 M8.5,12 H15.5 M8.5,16 H13";
    private const string BellStroke = "M6,17 V11 A6,6 0 0 1 18,11 V17 L19.5,19 H4.5 Z M10,21 H14";
    private const string GearStroke = "M12,9 A3,3 0 1 1 11.99,9 Z M12,2.5 V5 M12,19 V21.5 M2.5,12 H5 M19,12 H21.5 M5.3,5.3 L7.1,7.1 M16.9,16.9 L18.7,18.7 M5.3,18.7 L7.1,16.9 M16.9,7.1 L18.7,5.3";

    /// <summary>Judul Pusat Kontrol menampilkan baterai dan lama komputer menyala.</summary>
    private void UpdateCcHeader()
    {
        var up = TimeSpan.FromMilliseconds(Environment.TickCount64);
        string upText = up.TotalHours >= 1 ? L.T($"Menyala {(int)up.TotalHours} jam {up.Minutes} mnt", $"On for {(int)up.TotalHours} h {up.Minutes} min")
                                           : L.T($"Menyala {up.Minutes} mnt", $"On for {up.Minutes} min");
        // Kalau waktu layar dicatat, tampilkan waktu layar hari ini.
        if (ScreenSecondsToday >= 60)
            upText = L.T("Layar hari ini ", "Screen today ") + Dur(ScreenSecondsToday);
        CcHint.Text = _battery.HasBattery ? $"{_battery.Percent}% · {upText}" : upText;
        ToolTip.SetTip(CcHint, L.T("Buka dan tutup dengan Ctrl+Alt+C", "Open and close with Ctrl+Alt+C"));
    }

    private static void OpenFolder(string path)
    {
        try
        {
            if (OperatingSystem.IsWindows())
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("explorer.exe", $"\"{path}\"") { UseShellExecute = false });
            else
                System.Diagnostics.Process.Start("xdg-open", path);
        }
        catch { }
    }

    // ================= Catatan fokus 7 hari =================
    /// <summary>Menambah menit fokus hari ini. Hanya angka per tanggal yang disimpan, 14 hari terakhir.</summary>
    private static void LogFocus(int minutes)
    {
        var log = Settings.Current.FocusLog ??= new();
        string key = DateTime.Now.ToString("yyyy-MM-dd");
        log[key] = (log.TryGetValue(key, out var m) ? m : 0) + minutes;
        var old = DateTime.Now.AddDays(-14).ToString("yyyy-MM-dd");
        foreach (var k in new List<string>(log.Keys)) if (string.CompareOrdinal(k, old) < 0) log.Remove(k);
        Settings.Save();
    }

    // ---- Pratinjau untuk gambar promosi ----
    public void PreviewUv(double uv, double secs = 60) =>
        ShowNotice(L.T($"UV sangat tinggi ({Math.Round(uv):0})", $"Very high UV ({Math.Round(uv):0})"),
                   L.T("Pakai tabir surya kalau keluar ruangan", "Wear sunscreen if you go outside"), Gold, null, UvSunRays, null, null, null, secs);

    public void PreviewNoteInput(string text) { NoteInput.Text = text; NoteInput.CaretIndex = text.Length; Apply(); }
    public void PreviewNoteEnter() { if (!TryCopyCalc()) AddNoteFromInput(); }

    public void PreviewStretch() =>
        ShowNotice(L.T("Waktunya peregangan", "Time to stretch"), L.T("Berdiri dan gerakkan badan sebentar", "Stand up and move for a moment"),
                   Teal, null, StretchStroke, null, L.T("Oke", "OK"), () => { }, 60);

    public void PreviewNotesDone(string input, int doneIndex, params string[] texts)
    {
        PreviewNotes(texts);
        if (doneIndex >= 0 && doneIndex < _notes.Count) { _notes[doneIndex] = _notes[doneIndex] with { Done = true }; RebuildNoteRows(); }
        NoteInput.Text = input;
        OnNoteTextChanged();
        Apply();
    }

    // ================= Sapaan "Hello" saat HP tersambung =================
    private readonly Dictionary<string, DateTime> _helloAt = new(StringComparer.OrdinalIgnoreCase);
    private const string PhoneStroke = "M8.5,2.5 H15.5 A2,2 0 0 1 17.5,4.5 V19.5 A2,2 0 0 1 15.5,21.5 H8.5 A2,2 0 0 1 6.5,19.5 V4.5 A2,2 0 0 1 8.5,2.5 Z M10.5,18.5 H13.5";

    /// <summary>
    /// HP tersambung lewat Bluetooth: pulau menyapa "Hello". Sambungan HP sering putus-sambung sendiri,
    /// jadi sapaan untuk HP yang sama paling banyak sekali tiap 10 menit, dan putusnya tidak diumumkan.
    /// </summary>
    private void OnPhone(DeviceInfo d)
    {
        if (!d.Connected || !Settings.Current.PhoneHello || Quiet) return;
        string name = string.IsNullOrWhiteSpace(d.Name) ? L.T("HP-mu", "Your phone") : d.Name.Trim();
        var now = DateTime.Now;
        if (_helloAt.TryGetValue(name, out var last) && (now - last).TotalMinutes < 10) return;
        _helloAt[name] = now;
        ShowHello(name, 4.5);
    }

    private void ShowHello(string name, double secs)
    {
        ShowNotice("Hello", L.T($"{name} tersambung ke laptop ini", $"{name} is connected to this laptop"), Blue, null, PhoneStroke, null, null, null, secs);
        // Sapaan dibuat lebih besar dari pemberitahuan biasa.
        NoticeTitle.FontSize = 17;
        StartGlow(Blue);
    }

    public void PreviewHello(string name, double secs = 60) => ShowHello(name, secs);

    /// <summary>Contoh pemberitahuan dari tombol Coba di Pengaturan.</summary>
    public void ShowTestNotice()
    {
        ShowNotice(L.T("Halo dari ByteIsland", "Hello from ByteIsland"), L.T("Begini pemberitahuan tampil di pulau", "This is how notices look on the island"),
                   Mint, SparkFill, null, null, null, null, 4);
        StartGlow(Mint);
    }

    // ================= Warna aksen pilihan =================
    private static Color? UserAccent => Settings.Current.Accent switch
    {
        "violet" => Color.FromRgb(167, 139, 250),
        "blue" => Color.FromRgb(96, 165, 250),
        "green" => Color.FromRgb(110, 231, 168),
        "orange" => Color.FromRgb(251, 146, 60),
        "pink" => Color.FromRgb(244, 114, 182),
        "red" => Color.FromRgb(248, 113, 113),
        "yellow" => Color.FromRgb(250, 204, 21),
        "teal" => Color.FromRgb(45, 212, 191),
        _ => null,
    };

    // ================= Hemat daya saat tersembunyi =================
    private bool _paused;

    /// <summary>Saat pulau tidak terlihat (layar penuh, disembunyikan), pemantauan yang tidak perlu dihentikan.</summary>
    public void SetPaused(bool paused)
    {
        if (paused == _paused) return;
        _paused = paused;
        _dlWatch?.SetPaused(paused);
        if (paused && _dl != null) { _dl = null; }
    }
}

/// <summary>Kalkulator kecil untuk kotak catatan: + - × ÷ ^ %, kurung, dan koma atau titik desimal.</summary>
public static class Calc
{
    /// <summary>Hasil hitungan terakhir, dipakai lagi lewat kata "ans" atau "hasil".</summary>
    public static double Ans;

    /// <summary>Satuan yang bisa diubah dengan "ke" atau "to", misalnya "5 km ke mil".</summary>
    private static readonly (string[] Names, string Group, double Factor)[] Units =
    {
        (new[] { "km" }, "len", 1000), (new[] { "m", "meter" }, "len", 1), (new[] { "cm" }, "len", 0.01), (new[] { "mm" }, "len", 0.001),
        (new[] { "mil", "mi", "mile", "miles" }, "len", 1609.344), (new[] { "ft", "kaki", "feet" }, "len", 0.3048), (new[] { "inch", "in", "inci" }, "len", 0.0254),
        (new[] { "kg" }, "mass", 1), (new[] { "g", "gram" }, "mass", 0.001), (new[] { "ons" }, "mass", 0.1), (new[] { "lb", "lbs", "pon" }, "mass", 0.45359237),
        (new[] { "l", "liter" }, "vol", 1), (new[] { "ml" }, "vol", 0.001), (new[] { "gal", "galon" }, "vol", 3.785411784),
        (new[] { "jam", "h", "hour", "hours" }, "time", 3600), (new[] { "menit", "min" }, "time", 60), (new[] { "detik", "s", "sec" }, "time", 1), (new[] { "hari", "day", "days" }, "time", 86400),
        (new[] { "gb" }, "data", 1024), (new[] { "mb" }, "data", 1), (new[] { "tb" }, "data", 1024 * 1024), (new[] { "kb" }, "data", 1.0 / 1024),
    };

    /// <summary>Satuan hasil ubahan terakhir, untuk ditampilkan di samping angka.</summary>
    public static string? LastUnit;

    public static bool TryEval(string expr, out double value)
    {
        value = 0;
        LastUnit = null;
        LastText = null;
        try
        {
            var raw = expr.Trim().ToLowerInvariant();
            // Baru di 5.0: dadu, koin, tanggal, heksadesimal, biner, dan perubahan persen.
            if (Special(raw, out value)) return true;
            // "20% dari 150000" atau "20% of 150000" menjadi (20/100)*150000, juga di tengah hitungan.
            raw = System.Text.RegularExpressions.Regex.Replace(raw, @"(\d[\d.,]*)\s*%\s*(dari|of)\s*", "($1/100)*");
            // Ubah satuan: "5 km ke mil", "100 f to c".
            var conv = System.Text.RegularExpressions.Regex.Match(raw, @"^(.+?)\s*([a-z]+)\s+(ke|to|in)\s+([a-z]+)$");
            if (conv.Success && TryEval(conv.Groups[1].Value, out var n) && Convert(n, conv.Groups[2].Value, conv.Groups[4].Value, out var outv))
            {
                value = outv;
                LastUnit = conv.Groups[4].Value switch { "c" or "celsius" => "°C", "f" or "fahrenheit" => "°F", "k" or "kelvin" => "K", var u => u };
                return Done(ref value);
            }
            var s = raw.Replace(" ", "").Replace("ans", "(" + Ans.ToString("R", CultureInfo.InvariantCulture) + ")")
                       .Replace("hasil", "(" + Ans.ToString("R", CultureInfo.InvariantCulture) + ")")
                       .Replace("akar", "√").Replace("sqrt", "√").Replace("pi", "(3.141592653589793)")
                       .Replace('×', '*').Replace('x', '*').Replace('÷', '/').Replace(':', '/');
            // Titik sebagai pemisah ribuan ("1.250.000"), koma sebagai desimal (kebiasaan Indonesia).
            s = System.Text.RegularExpressions.Regex.Replace(s, @"(?<![\d.])[1-9]\d{0,2}(\.\d{3})+(?![\d.])", m => m.Value.Replace(".", ""));
            s = s.Replace(',', '.');
            if (s.Length == 0 || s.Length > 160) return false;
            int i = 0;
            value = Expr(s, ref i);
            if (i != s.Length) return false;
            return Done(ref value);
        }
        catch { return false; }
    }

    /// <summary>Hasil berupa tulisan (misalnya "FF" atau "Senin, 17 Agustus"), dipakai sebagai pengganti angka.</summary>
    public static string? LastText;
    private static readonly Random Rng = new();

    private static readonly string[] IdMonths = { "januari", "februari", "maret", "april", "mei", "juni", "juli", "agustus", "september", "oktober", "november", "desember" };
    private static readonly string[] EnMonths = { "january", "february", "march", "april", "may", "june", "july", "august", "september", "october", "november", "december" };

    private static bool Special(string raw, out double value)
    {
        value = 0;
        static System.Text.RegularExpressions.Match R(string i, string p) => System.Text.RegularExpressions.Regex.Match(i, p);
        if (raw is "dadu" or "dice")
        {
            value = Rng.Next(1, 7);
            LastText = L.T($"Dadu: {value}", $"Dice: {value}");
            return true;
        }
        if (raw is "koin" or "coin")
        {
            value = Rng.Next(0, 2);
            LastText = value == 1 ? L.T("Koin: Gambar", "Coin: Heads") : L.T("Koin: Angka", "Coin: Tails");
            return true;
        }
        // "255 ke hex", "255 ke bin", "0xff ke des", "1010 ke des" (biner ditulis dengan 0b).
        var m = R(raw, @"^(0x[0-9a-f]+|0b[01]+|\d+)\s*(ke|to)\s*(hex|bin|des|dec|oct)$");
        if (m.Success)
        {
            string a = m.Groups[1].Value;
            long n = a.StartsWith("0x") ? System.Convert.ToInt64(a[2..], 16) : a.StartsWith("0b") ? System.Convert.ToInt64(a[2..], 2) : long.Parse(a, CultureInfo.InvariantCulture);
            value = n;
            LastText = m.Groups[3].Value switch
            {
                "hex" => n.ToString("X"),
                "bin" => System.Convert.ToString(n, 2),
                "oct" => System.Convert.ToString(n, 8),
                _ => n.ToString(CultureInfo.InvariantCulture),
            };
            return true;
        }
        // "10 mod 3" atau "10 sisa 3": sisa pembagian.
        m = R(raw, @"^(-?[\d.,]+)\s*(mod|sisa)\s*(-?[\d.,]+)$");
        if (m.Success && TryEval(m.Groups[1].Value, out var ma) && TryEval(m.Groups[3].Value, out var mb) && mb != 0)
        {
            value = ma % mb;
            LastText = null;
            return true;
        }
        // "80 ke 100": berubah berapa persen.
        m = R(raw, @"^(-?[\d.,]+)\s*(ke|to|->)\s*(-?[\d.,]+)$");
        if (m.Success && TryEval(m.Groups[1].Value, out var from) && TryEval(m.Groups[3].Value, out var to) && from != 0)
        {
            value = (to - from) / Math.Abs(from) * 100;
            LastText = (value >= 0 ? "+" : "") + Math.Round(value, 2).ToString("0.##", L.Culture) + "%";
            return true;
        }
        // "30 hari lagi" atau "2 minggu lagi": tanggalnya.
        m = R(raw, @"^(\d{1,4})\s*(hari|minggu|bulan|days?|weeks?|months?)\s*(lagi|from now)?$");
        if (m.Success)
        {
            int k = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
            var u = m.Groups[2].Value;
            var d = u.StartsWith("minggu") || u.StartsWith("week") ? DateTime.Today.AddDays(7 * k) : u.StartsWith("bulan") || u.StartsWith("month") ? DateTime.Today.AddMonths(k) : DateTime.Today.AddDays(k);
            value = (d - DateTime.Today).TotalDays;
            LastText = d.ToString(L.En ? "dddd, MMMM d, yyyy" : "dddd, d MMMM yyyy", L.Culture);
            return true;
        }
        // "17 agustus" atau "17 agt 2027": berapa hari lagi. ("17/8" tetap pembagian.)
        m = R(raw, @"^(\d{1,2})()\s+([a-z]+)(?:\s+(\d{4}))?$");
        if (m.Success)
        {
            int day = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
            int month = 0;
            if (m.Groups[3].Success)
            {
                string w = m.Groups[3].Value;
                w = w switch { "agt" or "ags" => "agu", "nop" => "nov", "peb" => "feb", "mrt" => "mar", _ => w };
                for (int i = 0; i < 12; i++)
                    if (w.Length >= 3 && (IdMonths[i].StartsWith(w) || EnMonths[i].StartsWith(w))) { month = i + 1; break; }
            }
            if (month < 1 || month > 12 || day < 1 || day > 31) return false;
            int year = m.Groups[4].Success ? int.Parse(m.Groups[4].Value, CultureInfo.InvariantCulture) : DateTime.Today.Year;
            if (day > DateTime.DaysInMonth(year, month)) return false;
            var d = new DateTime(year, month, day);
            if (!m.Groups[4].Success && d < DateTime.Today) d = d.AddYears(1);
            int left = (int)(d - DateTime.Today).TotalDays;
            value = left;
            string when = left == 0 ? L.T("hari ini", "today") : left > 0 ? L.T($"{left} hari lagi", $"in {left} days") : L.T($"{-left} hari lalu", $"{-left} days ago");
            LastText = d.ToString(L.En ? "ddd, MMM d" : "ddd, d MMM", L.Culture) + " · " + when;
            return true;
        }
        return false;
    }

    private static bool Done(ref double v)
    {
        if (double.IsNaN(v) || double.IsInfinity(v)) return false;
        return true;
    }

    private static bool Convert(double n, string from, string to, out double result)
    {
        result = 0;
        // Suhu tidak sebanding, jadi dihitung sendiri.
        static string T(string u) => u switch { "c" or "celsius" => "c", "f" or "fahrenheit" => "f", "k" or "kelvin" => "k", _ => "" };
        string tf = T(from), tt = T(to);
        if (tf != "" && tt != "")
        {
            double c = tf == "c" ? n : tf == "f" ? (n - 32) * 5 / 9 : n - 273.15;
            result = tt == "c" ? c : tt == "f" ? c * 9 / 5 + 32 : c + 273.15;
            return true;
        }
        (string[] Names, string Group, double Factor)? a = null, b = null;
        foreach (var u in Units) { if (Array.IndexOf(u.Names, from) >= 0) a = u; if (Array.IndexOf(u.Names, to) >= 0) b = u; }
        if (a == null || b == null || a.Value.Group != b.Value.Group) return false;
        result = n * a.Value.Factor / b.Value.Factor;
        return true;
    }

    /// <summary>Angka untuk dibaca: dengan pemisah ribuan, misalnya 1.250.000.</summary>
    public static string Pretty(double v)
    {
        // Hasil ubah satuan cukup dua angka di belakang koma.
        if (LastUnit != null && Math.Abs(v - Math.Round(v)) > 1e-9 && Math.Abs(v) < 1e12)
            return Math.Round(v, 2).ToString(Math.Abs(v) >= 10000 ? "#,0.##" : "0.##", L.Culture);
        if (Math.Abs(v) >= 10000 && Math.Abs(v) < 1e15)
        {
            bool whole = Math.Abs(v - Math.Round(v)) < 1e-9;
            return v.ToString(whole ? "#,0" : "#,0.##", L.Culture);
        }
        return Format(v);
    }

    public static string Format(double v)
    {
        if (Math.Abs(v - Math.Round(v)) < 1e-9 && Math.Abs(v) < 1e15) return Math.Round(v).ToString("0", CultureInfo.InvariantCulture);
        return Math.Round(v, 6).ToString("0.######", L.Culture);
    }

    private static double Expr(string s, ref int i)
    {
        double v = Term(s, ref i);
        while (i < s.Length && (s[i] == '+' || s[i] == '-'))
        {
            char op = s[i++];
            double r = Term(s, ref i);
            v = op == '+' ? v + r : v - r;
        }
        return v;
    }

    private static double Term(string s, ref int i)
    {
        double v = Power(s, ref i);
        while (i < s.Length && (s[i] == '*' || s[i] == '/'))
        {
            char op = s[i++];
            double r = Power(s, ref i);
            v = op == '*' ? v * r : v / r;
        }
        return v;
    }

    private static double Power(string s, ref int i)
    {
        double v = Unary(s, ref i);
        if (i < s.Length && s[i] == '^') { i++; v = Math.Pow(v, Power(s, ref i)); }
        return v;
    }

    private static double Unary(string s, ref int i)
    {
        if (i < s.Length && s[i] == '-') { i++; return -Unary(s, ref i); }
        if (i < s.Length && s[i] == '+') { i++; return Unary(s, ref i); }
        double v = Atom(s, ref i);
        if (i < s.Length && s[i] == '%') { i++; v /= 100; }
        return v;
    }

    private static double Atom(string s, ref int i)
    {
        if (i < s.Length && s[i] == '(')
        {
            i++;
            double v = Expr(s, ref i);
            if (i >= s.Length || s[i] != ')') throw new FormatException();
            i++;
            return v;
        }
        int start = i;
        while (i < s.Length && (char.IsDigit(s[i]) || s[i] == '.')) i++;
        if (start == i)
        {
            // Akar: "√9" atau "√(2+7)".
            if (i < s.Length && s[i] == '√') { i++; return Math.Sqrt(Unary(s, ref i)); }
            throw new FormatException();
        }
        return double.Parse(s[start..i], CultureInfo.InvariantCulture);
    }
}
