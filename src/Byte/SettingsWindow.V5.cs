using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace ByteIsland;

// Halaman "Ekstra": semua pilihan baru di Byte 5.0.
public partial class SettingsWindow
{
    private void BuildExtra(StackPanel p)
    {
        Header(p, L.T("Ekstra", "Extras"), L.T("Pilihan baru di Byte 5.0: kalender, jam dunia, hitung mundur, salinan, dan gaya pulau.",
                                               "New in Byte 5.0: calendar, world clocks, countdowns, copies, and island styles."));
        var s = Settings.Current;

        // ---------------- Gaya pulau ----------------
        p.Children.Add(Section(L.T("Gaya pulau", "Island style")));
        p.Children.Add(Card(
            ComboRow(L.T("Gaya", "Style"), L.T("Warna dan garis tepi pulau. Gaya menggantikan warna pulau dari halaman Tampilan.", "The island's colors and edge. A style replaces the island color from Appearance."),
                new[] { ("none", L.T("Polos", "Plain")), ("neon", "Neon"), ("pastel", "Pastel"), ("mono", "Mono"), ("dusk", L.T("Senja", "Dusk")), ("ocean", L.T("Laut", "Ocean")) },
                () => s.Theme, v => s.Theme = v),
            ChoiceRow(L.T("Sudut", "Corners"), L.T("Bulat seperti iPhone, atau sedikit lebih kotak saat pulau terbuka.", "Round like an iPhone, or a little squarer when the island is open."),
                new[] { ("round", L.T("Bulat", "Round")), ("soft", L.T("Lembut", "Soft")) },
                () => s.Corner, v => s.Corner = v),
            ChoiceRow(L.T("Lebar pulau kecil", "Small island width"), L.T("Seberapa lebar pulau saat diam.", "How wide the island is when idle."),
                new[] { ("narrow", L.T("Sempit", "Narrow")), ("normal", "Normal"), ("wide", L.T("Lebar", "Wide")) },
                () => s.CompactWidth, v => s.CompactWidth = v),
            ToggleRow(L.T("Bayangan", "Shadow"), L.T("Bayangan lembut di bawah pulau, supaya terlihat di latar gelap maupun terang.", "A soft shadow under the island, so it stands out on dark and light backgrounds."),
                () => s.IslandShadow, v => s.IslandShadow = v)));

        // ---------------- Lagu ----------------
        p.Children.Add(Section(L.T("Lagu", "Music")));
        p.Children.Add(Card(
            ToggleRow(L.T("Riwayat lagu hari ini", "Today's song history"), L.T("Judul dan penyanyi yang kamu putar hari ini, dibuka dengan Ctrl+Alt+L. Hanya disimpan di komputermu dan dihapus tiap hari.", "Titles and artists you played today, opened with Ctrl+Alt+L. Kept only on your computer and cleared each day."),
                () => s.SongLogOn, v => { s.SongLogOn = v; if (!v) { s.SongLog.Clear(); s.ArtistWeek.Clear(); } }),
            ToggleRow(L.T("Jeda saat earphone dilepas", "Pause when earphones come off"), L.T("Saat suara pindah dari earphone ke speaker, lagu dijeda supaya tidak tiba-tiba keras.", "When sound moves from earphones to speakers, music pauses so it doesn't suddenly play out loud."),
                () => s.PauseOnUnplug, v => s.PauseOnUnplug = v),
            ToggleRow(L.T("Peringatan volume keras", "Loud volume warning"), L.T("Pulau mengingatkan saat volume earphone 80% atau lebih, paling sering sekali tiap 30 menit.", "The island reminds you when earphone volume is 80% or more, at most once every 30 minutes."),
                () => s.LoudWarn, v => s.LoudWarn = v),
            ToggleRow(L.T("Nama album", "Album name"), L.T("Nama album tampil di samping penyanyi.", "The album name shows next to the artist."),
                () => s.ShowAlbum, v => s.ShowAlbum = v),
            ToggleRow(L.T("Nama aplikasi musik", "Music app name"), L.T("Nama aplikasi yang memutar lagu tampil di atas judul.", "The name of the app playing shows above the title."),
                () => s.ShowAppName, v => s.ShowAppName = v)));

        // ---------------- Waktu ----------------
        p.Children.Add(Section(L.T("Waktu dan kalender", "Time and calendar")));
        p.Children.Add(Card(
            ZonesRow(),
            CountdownsRow()).Gap());
        p.Children.Add(Card(
            ToggleRow(L.T("Hari libur besok", "Holiday tomorrow"), L.T("Sore sebelum hari libur nasional, pulau memberi tahu sekali.", "On the afternoon before a public holiday, the island lets you know once."),
                () => s.HolidayNotice, v => s.HolidayNotice = v),
            ToggleRow(L.T("Hitung mundur Ramadan", "Ramadan countdown"), L.T("Kalender menampilkan berapa hari lagi menuju Ramadan, mulai 120 hari sebelumnya. Tanggalnya perkiraan.", "The calendar shows the days left until Ramadan, from 120 days before. The date is an estimate."),
                () => s.RamadanCountdown, v => s.RamadanCountdown = v),
            ToggleRow(L.T("Fase bulan", "Moon phase"), L.T("Fase bulan tampil di kalender dan di keterangan cuaca.", "The moon phase shows in the calendar and in the weather details."),
                () => s.MoonPhase, v => s.MoonPhase = v),
            ToggleRow(L.T("Salat sebentar lagi di pulau kecil", "Prayer soon on the small island"), L.T("15 menit sebelum waktu salat, nama dan jamnya tampil di kiri pulau kecil. Perlu jadwal salat dinyalakan di Fitur.", "15 minutes before a prayer, its name and time show on the left of the small island. Needs prayer times on in Features."),
                () => s.PrayerCompact, v => s.PrayerCompact = v),
            ComboRow(L.T("Target fokus harian", "Daily focus goal"), L.T("Pulau memberi selamat saat total fokus hari ini mencapai target.", "The island congratulates you when today's focus time reaches the goal."),
                new[] { ("0", L.T("Mati", "Off")), ("60", L.T("1 jam", "1 h")), ("120", L.T("2 jam", "2 h")), ("180", L.T("3 jam", "3 h")), ("240", L.T("4 jam", "4 h")) },
                () => s.FocusGoal.ToString(CultureInfo.InvariantCulture), v => s.FocusGoal = int.Parse(v, CultureInfo.InvariantCulture)),
            ToggleRow(L.T("Istirahat panjang", "Long break"), L.T("Setelah 4 sesi fokus, istirahatnya 15 menit, bukan 5.", "After 4 focus sessions, the break is 15 minutes instead of 5."),
                () => s.LongBreak, v => s.LongBreak = v),
            Row(L.T("Fokus hari ini", "Focus today"), L.T("Total sesi fokus yang selesai hari ini.", "Total focus sessions finished today."),
                Pill(IslandView.Dur(IslandView.FocusMinutesToday * 60)))));

        // ---------------- Cuaca ----------------
        p.Children.Add(Section(L.T("Cuaca", "Weather")));
        p.Children.Add(Card(
            ToggleRow(L.T("Ramalan 3 hari", "3-day forecast"), L.T("Klik ramalan di pulau untuk berganti antara per jam dan 3 hari.", "Click the forecast on the island to switch between hourly and 3 days."),
                () => s.ThreeDay, v => s.ThreeDay = v),
            ToggleRow(L.T("Kualitas udara", "Air quality"), L.T("Angka kualitas udara di kotamu. Byte hanya mengirim letak kota ke layanan cuaca.", "The air quality number for your city. Byte only sends the city location to the weather service."),
                () => s.AirQuality, v => s.AirQuality = v),
            ToggleRow(L.T("Peringatan panas", "Heat warning"), L.T("Saat suhu 35° atau lebih di siang hari, pulau mengingatkan untuk minum, sekali sehari.", "When it's 35° or hotter during the day, the island reminds you to drink, once a day."),
                () => s.HeatAlert, v => s.HeatAlert = v),
            ToggleRow(L.T("Waktu emas", "Golden hour"), L.T("Jam matahari terbit dan terbenam yang bagus untuk foto tampil di keterangan cuaca.", "The best sunrise and sunset light for photos shows in the weather details."),
                () => s.GoldenHour, v => s.GoldenHour = v)));

        // ---------------- Pemberitahuan ----------------
        p.Children.Add(Section(L.T("Pemberitahuan", "Notices")));
        p.Children.Add(Card(
            ToggleRow(L.T("Ringkasan saat kembali", "Summary when you're back"), L.T("Setelah 10 menit pergi, pulau menampilkan berapa pemberitahuan yang terlewat.", "After 10 minutes away, the island shows how many notices you missed."),
                () => s.ReturnSummary, v => s.ReturnSummary = v),
            ToggleRow(L.T("Prosesor sibuk", "Busy processor"), L.T("Pulau memberi tahu saat prosesor hampir penuh selama satu menit, dengan tombol Pengelola Tugas.", "The island tells you when the processor has been nearly full for a minute, with a Task Manager button."),
                () => s.CpuAlert, v => s.CpuAlert = v),
            ToggleRow(L.T("Memori hampir penuh", "Memory almost full"), L.T("Pulau memberi tahu saat memori terpakai 90% atau lebih.", "The island tells you when 90% or more of the memory is in use."),
                () => s.RamAlert, v => s.RamAlert = v),
            ToggleRow(L.T("Scroll Lock", "Scroll Lock"), L.T("Pulau memberi tahu saat Scroll Lock dinyalakan atau dimatikan.", "The island tells you when Scroll Lock turns on or off."),
                () => s.ScrollLockNotice, v => s.ScrollLockNotice = v),
            ToggleRow(L.T("Tips harian", "Daily tips"), L.T("Setelah salam pagi, pulau menampilkan satu tips singkat tentang Byte.", "After the morning greeting, the island shows one short tip about Byte."),
                () => s.Tips, v => s.Tips = v)));

        // ---------------- Pusat Kontrol, salinan, catatan ----------------
        p.Children.Add(Section(L.T("Pusat Kontrol dan salinan", "Control Center and copies")));
        p.Children.Add(Card(
            ToggleRow(L.T("Kecepatan unggah", "Upload speed"), L.T("Kecepatan unggah tampil di samping kecepatan unduh.", "Upload speed shows next to download speed."),
                () => s.ShowUpload, v => s.ShowUpload = v),
            ToggleRow(L.T("Ping internet", "Internet ping"), L.T("Byte mengirim ping kecil ke 1.1.1.1 tiap 15 detik untuk mengukur jeda internet. Mati kalau tidak dinyalakan.", "Byte sends a small ping to 1.1.1.1 every 15 seconds to measure internet delay. Off unless you turn it on."),
                () => s.ShowPing, v => s.ShowPing = v),
            ToggleRow(L.T("Sisa ruang disk", "Free disk space"), L.T("Sisa ruang drive C tampil di baris status.", "Free space on drive C shows in the status line."),
                () => s.ShowDisk, v => s.ShowDisk = v),
            ToggleRow(L.T("Pusat Kontrol tetap terbuka", "Keep the Control Center open"), L.T("Pusat Kontrol tidak tertutup sendiri saat mouse keluar. Tutup dengan Esc atau klik di luar.", "The Control Center doesn't close by itself when the mouse leaves. Close it with Esc or a click outside."),
                () => s.PinControl, v => s.PinControl = v),
            ToggleRow(L.T("Simpan riwayat salinan", "Keep copy history"), L.T("Riwayat salinan tetap ada setelah komputer dinyalakan ulang. Tersimpan hanya di komputermu. Jangan dinyalakan kalau kamu sering menyalin kata sandi.", "Copy history stays after a restart. It's kept only on your computer. Leave it off if you often copy passwords."),
                () => s.ClipKeep, v => { s.ClipKeep = v; if (!v) s.ClipSaved.Clear(); }, s.ClipHistory),
            Row(L.T("Salinan disematkan", "Pinned copies"), L.T("Klik kanan salinan di pulau untuk menyematkan, paling banyak 5.", "Right-click a copy on the island to pin it, up to 5."),
                ClearPinsButton())));

        // ---------------- Pintasan baru ----------------
        p.Children.Add(Section(L.T("Pintasan baru", "New shortcuts")));
        p.Children.Add(Card(
            Row(L.T("Kalender", "Calendar"), L.T("Kalender bulan ini dengan hari libur nasional.", "This month's calendar with public holidays."), Key("Ctrl + Alt + K")),
            Row(L.T("Lagu hari ini", "Songs today"), L.T("Lagu yang kamu putar hari ini.", "Songs you played today."), Key("Ctrl + Alt + L")),
            Row(L.T("Maju atau mundur 10 detik", "Skip 10 seconds"), L.T("Putar roda mouse sambil menahan Shift di atas lagu.", "Scroll the mouse wheel while holding Shift over a song."), Key("Shift + roda")),
            Row(L.T("Timer bernama", "Named timer"), L.T("Tulis di catatan, misalnya !15 Masak mie.", "Type it in notes, for example !15 Cook noodles."), Key("!15 teks")),
            Row(L.T("Pengingat harian", "Daily reminder"), L.T("Tulis di catatan, misalnya @tiap 08.00 Minum obat.", "Type it in notes, for example @daily 08:00 Take meds."), Key("@tiap 08.00"))));
    }

    /// <summary>Pilihan dalam kotak tarik-turun, untuk daftar yang terlalu panjang bagi tombol berjajar.</summary>
    private static Control ComboRow(string title, string desc, (string key, string label)[] items, Func<string> get, Action<string> set)
    {
        var cb = new ComboBox { MinWidth = 150 };
        foreach (var (_, label) in items) cb.Items.Add(new ComboBoxItem { Content = label });
        cb.SelectedIndex = Math.Max(0, Array.FindIndex(items, i => i.key == get()));
        cb.SelectionChanged += (_, _) => { if (cb.SelectedIndex < 0) return; set(items[cb.SelectedIndex].key); Settings.Save(); };
        Avalonia.Automation.AutomationProperties.SetName(cb, title);
        return Row(title, desc, cb);
    }

    private static Control ClearPinsButton()
    {
        var b = new Button { Content = L.T($"Lepas semua ({Settings.Current.ClipPins.Count})", $"Unpin all ({Settings.Current.ClipPins.Count})"), IsEnabled = Settings.Current.ClipPins.Count > 0 };
        b.Classes.Add("ghost");
        b.Click += (_, _) => { Settings.Current.ClipPins.Clear(); Settings.Save(); b.Content = L.T("Lepas semua (0)", "Unpin all (0)"); b.IsEnabled = false; };
        return b;
    }

    /// <summary>Pilih sampai 3 kota untuk jam dunia.</summary>
    private static Control ZonesRow()
    {
        var col = new StackPanel { Spacing = 8 };
        var t = new StackPanel { Spacing = 3 };
        t.Children.Add(new TextBlock { Text = L.T("Jam dunia", "World clocks"), FontSize = 14, FontWeight = FontWeight.SemiBold });
        t.Children.Add(new TextBlock { Classes = { "muted" }, TextWrapping = TextWrapping.Wrap,
            Text = L.T("Pilih sampai 3 kota. Jamnya tampil di menu cepat dan di tombol Jam dunia di Pusat Kontrol.", "Pick up to 3 cities. Their times show in the quick menu and the World clocks button in the Control Center.") });
        col.Children.Add(t);
        var rows = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        var zones = Settings.Current.WorldZones;
        for (int i = 0; i < 3; i++)
        {
            int idx = i;
            var cb = new ComboBox { MinWidth = 140 };
            cb.Items.Add(new ComboBoxItem { Content = L.T("Kosong", "None") });
            foreach (var (_, name) in IslandView.ZoneChoices) cb.Items.Add(new ComboBoxItem { Content = name });
            string? cur = idx < zones.Count ? zones[idx].Split('|')[0] : null;
            int sel = cur == null ? 0 : Array.FindIndex(IslandView.ZoneChoices, z => z.id == cur) + 1;
            cb.SelectedIndex = Math.Max(0, sel);
            cb.SelectionChanged += (_, _) =>
            {
                if (cb.SelectedIndex < 0) return;
                var list = new string?[3];
                for (int k = 0; k < 3; k++) list[k] = k < zones.Count ? zones[k] : null;
                list[idx] = cb.SelectedIndex == 0 ? null : $"{IslandView.ZoneChoices[cb.SelectedIndex - 1].id}|{IslandView.ZoneChoices[cb.SelectedIndex - 1].name}";
                // Kota yang sudah dipilih di kotak lain tidak dipakai dua kali.
                if (list[idx] != null && list.Where((z, k) => k != idx && z == list[idx]).Any()) { cb.SelectedIndex = 0; return; }
                Settings.Current.WorldZones = list.Where(z => z != null).Distinct().Select(z => z!).ToList();
                zones = Settings.Current.WorldZones;
                Settings.Save();
            };
            rows.Children.Add(cb);
        }
        col.Children.Add(new ScrollViewer { Content = rows, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled });
        return col;
    }

    /// <summary>Sampai 3 hitung mundur dengan nama dan tanggal.</summary>
    private static Control CountdownsRow()
    {
        var col = new StackPanel { Spacing = 8 };
        var t = new StackPanel { Spacing = 3 };
        t.Children.Add(new TextBlock { Text = L.T("Hitung mundur", "Countdowns"), FontSize = 14, FontWeight = FontWeight.SemiBold });
        t.Children.Add(new TextBlock { Classes = { "muted" }, TextWrapping = TextWrapping.Wrap,
            Text = L.T("Sampai 3 acara, misalnya ulang tahun atau liburan. Sisa harinya tampil di kalender, dan pulau mengingatkan pada harinya.", "Up to 3 events, like a birthday or a holiday. The days left show in the calendar, and the island reminds you on the day.") });
        col.Children.Add(t);
        var list = new StackPanel { Spacing = 6 };
        col.Children.Add(list);

        void Rebuild()
        {
            list.Children.Clear();
            foreach (var entry in Settings.Current.Countdowns.ToList())
            {
                var parts = entry.Split('|', 2);
                if (parts.Length < 2 || !DateTime.TryParseExact(parts[0], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)) continue;
                int left = (int)(d.Date - DateTime.Today).TotalDays;
                var g = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
                g.Children.Add(new TextBlock
                {
                    Text = $"{parts[1]} · {d.ToString(L.En ? "MMM d, yyyy" : "d MMM yyyy", L.Culture)} · " +
                           (left > 0 ? L.T($"{left} hari lagi", $"{left} days left") : left == 0 ? L.T("hari ini", "today") : L.T("sudah lewat", "passed")),
                    VerticalAlignment = VerticalAlignment.Center, FontSize = 13, TextTrimming = TextTrimming.CharacterEllipsis,
                });
                var del = new Button { Content = L.T("Hapus", "Remove") };
                del.Classes.Add("ghost");
                Grid.SetColumn(del, 1);
                var e = entry;
                del.Click += (_, _) => { Settings.Current.Countdowns.Remove(e); Settings.Save(); Rebuild(); };
                g.Children.Add(del);
                list.Children.Add(g);
            }
            if (Settings.Current.Countdowns.Count < 3)
            {
                var name = new TextBox { Watermark = L.T("Nama acara", "Event name"), MinWidth = 160, MaxLength = 40 };
                var date = new CalendarDatePicker
                {
                    SelectedDate = DateTime.Today.AddDays(30), DisplayDateStart = DateTime.Today, MinWidth = 170,
                    SelectedDateFormat = CalendarDatePickerFormat.Custom, CustomDateFormatString = L.En ? "MMM d, yyyy" : "d MMM yyyy",
                };
                var add = new Button { Content = L.T("Tambah", "Add") };
                add.Classes.Add("ghost");
                add.Click += (_, _) =>
                {
                    var n = (name.Text ?? "").Replace("|", " ").Trim();
                    if (n.Length == 0 || date.SelectedDate is not { } sd) { name.Focus(); return; }
                    Settings.Current.Countdowns.Add($"{sd:yyyy-MM-dd}|{n}");
                    Settings.Save();
                    Rebuild();
                };
                var row = new WrapPanel();
                foreach (var c in new Control[] { name, date, add }) { c.Margin = new Thickness(0, 0, 6, 4); row.Children.Add(c); }
                list.Children.Add(row);
            }
        }
        Rebuild();
        return col;
    }
}
