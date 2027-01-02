using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using ByteIsland.Services;

namespace ByteIsland;

/// <summary>ByteIsland 7.0: halaman Pintasan (tombol pintas, klik tengah, peluncur) dan aturan pemberitahuan per sumber.</summary>
public partial class SettingsWindow
{
    private void BuildShortcuts(StackPanel p)
    {
        Header(p, L.T("Pintasan", "Shortcuts"), L.T("Pilih huruf untuk tiap tombol pintas, dan apa yang terjadi saat pulau diklik tengah.",
                                                  "Pick the letter for each shortcut, and what a middle click on the island does."));
        var s = Settings.Current;

        p.Children.Add(Section(L.T("Tombol pintas (Ctrl + Alt + huruf)", "Shortcuts (Ctrl + Alt + letter)")));
        var letters = new List<(string, string)>();
        for (char c = 'A'; c <= 'Z'; c++) letters.Add((c.ToString(), c.ToString()));
        for (char c = '0'; c <= '9'; c++) letters.Add((c.ToString(), c.ToString()));
        var rows = new List<Control>();
        foreach (var a in Hotkey.Actions)
        {
            var key = a.Key;
            var items = key == "open" ? new List<(string, string)> { (" ", L.T("Spasi", "Space")) }.Concat(letters).ToArray() : letters.ToArray();
            string desc = !s.HotkeysOn ? L.T("Tombol pintas sedang dimatikan di Umum.", "Shortcuts are turned off in General.")
                        : Hotkey.Failed.ContainsKey(key) ? L.T("Tidak terpasang: huruf ini sudah dipakai tindakan lain atau aplikasi lain.", "Not set: this letter is taken by another action or app.")
                        : Hotkey.Text(key, spaced: true) + (Hotkey.KeyFor(key) != a.Default ? L.T($" (bawaan {(a.Default == ' ' ? "Spasi" : a.Default.ToString())})", $" (default {(a.Default == ' ' ? "Space" : a.Default.ToString())})") : "");
            rows.Add(ComboRow(L.T(a.NameId, a.NameEn), desc, items,
                () => Hotkey.KeyFor(key).ToString(),
                v =>
                {
                    if (v.Length == 1 && v[0] == a.Default) s.HotkeyKeys.Remove(key); else s.HotkeyKeys[key] = v;
                    Hotkey.Reapply();
                    App.RelabelAll();
                    DispatcherRunOnce(() => ShowPage("shortcuts"), 0.4);
                }));
        }
        var reset = new Button { Content = L.T("Kembalikan semua", "Reset all") };
        reset.Classes.Add("ghost");
        reset.Click += (_, _) => { s.HotkeyKeys.Clear(); Settings.Save(); Hotkey.Reapply(); App.RelabelAll(); DispatcherRunOnce(() => ShowPage("shortcuts"), 0.4); };
        rows.Add(Row(L.T("Huruf bawaan", "Default letters"), L.T("Kembalikan semua tombol pintas ke huruf awalnya.", "Put every shortcut back to its original letter."), reset));
        p.Children.Add(Card(rows.ToArray()));

        p.Children.Add(Section(L.T("Klik dan peluncur", "Clicks and launcher")));
        p.Children.Add(Card(
            ComboRow(L.T("Klik tengah pada pulau", "Middle click on the island"), L.T("Tombol roda mouse yang ditekan.", "Pressing the mouse wheel."),
                new[] { ("auto", L.T("Putar/jeda lagu", "Play/pause music")), ("mute", L.T("Bisukan suara", "Mute sound")), ("launcher", L.T("Buka peluncur", "Open launcher")), ("activities", L.T("Daftar aktivitas", "Activities")), ("none", L.T("Tidak ada", "Nothing")) },
                () => s.MiddleClick, v => s.MiddleClick = v),
            Row(L.T("Peluncur", "Launcher"), L.T("Ketik nama aplikasi atau folder lalu Enter. Bisa juga menghitung (=12*8) dan mencari file. Aplikasi yang tampil adalah yang ada di menu Start.",
                                                 "Type an app or folder name, then Enter. It also calculates (=12*8) and searches files. Apps are the ones in your Start menu."),
                Key(Hotkey.Text("launcher", spaced: true))),
            ToggleRow(L.T("Diam saat presentasi", "Quiet while presenting"), L.T("Saat Windows dalam mode presentasi (misalnya PowerPoint sedang tayang), pemberitahuan kecil ditahan seperti Jangan Ganggu.",
                                                                              "While Windows is in presentation mode (for example a PowerPoint slideshow), small notices are held like Do Not Disturb."),
                () => s.QuietInPresentation, v => s.QuietInPresentation = v)));

        p.Children.Add(Section(L.T("Pemantau sistem", "System monitor")));
        p.Children.Add(Card(
            ChoiceRow(L.T("Perbarui angka tiap", "Refresh every"), L.T("Lebih jarang berarti lebih hemat. Hanya berlaku saat pemantau terbuka.", "Less often uses less power. Only while the monitor is open."),
                new[] { ("1", L.T("1 detik", "1 sec")), ("2", L.T("2 detik", "2 sec")), ("5", L.T("5 detik", "5 sec")) },
                () => s.MonitorInterval.ToString(), v => s.MonitorInterval = int.Parse(v))));
    }

    private static void DispatcherRunOnce(Action a, double seconds) => Avalonia.Threading.DispatcherTimer.RunOnce(a, TimeSpan.FromSeconds(seconds));

    /// <summary>Tambahan halaman Aktivitas (7.0): riwayat aktivitas dan aturan pemberitahuan per sumber.</summary>
    private void BuildActivitiesV7(StackPanel p)
    {
        var s = Settings.Current;
        p.Children.Add(Section(L.T("Riwayat dan sematan", "History and pinning")));
        p.Children.Add(Card(
            ToggleRow(L.T("Catat aktivitas yang selesai", "Keep a list of finished activities"), L.T("Timer, stopwatch, unduhan, dan aktivitasmu yang selesai tampil di daftar aktivitas sebagai Selesai hari ini. Hanya disimpan selama ByteIsland berjalan.",
                                                                                                "Finished timers, stopwatches, downloads, and activities show in the activity list under Done today. Only kept while ByteIsland runs."),
                () => s.ActivityLog, v => s.ActivityLog = v),
            Row(L.T("Sematkan aktivitas", "Pin an activity"), L.T("Di daftar aktivitas (Ctrl+Alt+A), klik lingkaran sebuah aktivitas supaya selalu tampil duluan dan mengisi gelembung.",
                                                                 "In the activity list (Ctrl+Alt+A), click an activity's ring so it always shows first and fills the bubble."),
                Key(Hotkey.Text("activities", spaced: true)))));

        p.Children.Add(Section(L.T("Pemberitahuan dari aplikasi lain", "Notices from other apps")));
        var rows = new List<Control>();
        if (s.SeenSources.Count == 0)
            rows.Add(new TextBlock { Text = L.T("Belum ada aplikasi lain yang mengirim pemberitahuan. Setelah ada, namanya muncul di sini dan bisa diatur: tampil, hanya dicatat di riwayat, atau disembunyikan.",
                                                "No other app has sent a notice yet. When one does, its name shows here and you can choose: show, history only, or hide."),
                                     Classes = { "muted" }, TextWrapping = TextWrapping.Wrap });
        foreach (var src in s.SeenSources.AsEnumerable().Reverse())
        {
            var key = src;
            rows.Add(ChoiceRow(key == "?" ? L.T("Tanpa nama", "Unnamed") : key, L.T("Pemberitahuan dari sumber ini", "Notices from this source"),
                new[] { ("show", L.T("Tampil", "Show")), ("quiet", L.T("Riwayat saja", "History only")), ("hide", L.T("Sembunyikan", "Hide")) },
                () => s.SourceRules.TryGetValue(key, out var r) ? r : "show",
                v => { if (v == "show") s.SourceRules.Remove(key); else s.SourceRules[key] = v; }));
        }
        p.Children.Add(Card(rows.ToArray()));
    }
}
