using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace ByteIsland;

// Halaman "Lainnya": semua pilihan baru di Byte 4.0.
public partial class SettingsWindow
{
    /// <summary>Tindakan kecil dari halaman ini, dijalankan oleh pulau (misalnya mulai pengatur waktu tidur).</summary>
    public Action<string>? OnAction { get; set; }

    private Button Act(string label, string key)
    {
        var b = new Button { Content = label };
        b.Classes.Add("ghost");
        b.Click += (_, _) => OnAction?.Invoke(key);
        return b;
    }

    private void BuildMore(StackPanel p)
    {
        Header(p, L.T("Lainnya", "More"), L.T("Pilihan tambahan untuk lagu, waktu, Pusat Kontrol, dan tampilan.", "More choices for music, time, the Control Center, and looks."));

        // ---------------- Lagu ----------------
        p.Children.Add(Section(L.T("Lagu", "Music")));
        var sleepBtns = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        sleepBtns.Children.Add(Act(L.T("Mulai", "Start"), "sleep"));
        sleepBtns.Children.Add(Act(L.T("Batalkan", "Cancel"), "sleep-off"));
        p.Children.Add(Card(
            ChoiceRow(L.T("Pengatur waktu tidur", "Sleep timer"), L.T("Lagu berhenti sendiri setelah sekian menit. Mulai dari sini atau dari menu tray.", "Music stops by itself after this many minutes. Start it here or from the tray menu."),
                new[] { ("15", "15"), ("30", "30"), ("60", "60"), ("90", "90") },
                () => Settings.Current.SleepMinutes.ToString(), v => Settings.Current.SleepMinutes = int.Parse(v)),
            Row(L.T("Jalankan pengatur waktu tidur", "Run the sleep timer"), L.T("Saat waktunya habis, lagu dijeda dan pulau memberi tahu.", "When time is up, the music pauses and the island lets you know."), sleepBtns),
            ChoiceRow(L.T("Ukuran lirik", "Lyrics size"), L.T("Besar teks lirik di pulau.", "How big the lyrics are on the island."),
                new[] { ("small", L.T("Kecil", "Small")), ("normal", "Normal"), ("large", L.T("Besar", "Large")) },
                () => Settings.Current.LyricSize ?? "normal", v => Settings.Current.LyricSize = v),
            ChoiceRow(L.T("Geser waktu lirik", "Lyrics timing"), L.T("Kalau lirik terasa terlambat atau terlalu cepat.", "If the lyrics feel late or early."),
                new[] { ("-0.5", L.T("-0,5 dtk", "-0.5 s")), ("0", "0"), ("0.5", L.T("+0,5 dtk", "+0.5 s")) },
                () => Settings.Current.LyricOffset.ToString(System.Globalization.CultureInfo.InvariantCulture), v => Settings.Current.LyricOffset = double.Parse(v, System.Globalization.CultureInfo.InvariantCulture)),
            ToggleRow(L.T("Judul lagu baru", "New song title"), L.T("Pulau menampilkan judul sebentar saat lagu berganti.", "The island shows the title briefly when the song changes."),
                () => Settings.Current.TrackNotice, v => Settings.Current.TrackNotice = v),
            ToggleRow(L.T("Jeda saat layar dikunci", "Pause when you lock the screen"), L.T("Lagu dijeda saat kamu menekan Win + L.", "Music pauses when you press Win + L."),
                () => Settings.Current.PauseOnLock, v => Settings.Current.PauseOnLock = v),
            ChoiceRow(L.T("Langkah volume roda mouse", "Volume step for the wheel"), L.T("Seberapa banyak volume berubah tiap putaran roda.", "How much the volume changes per wheel step."),
                new[] { ("2", "2%"), ("4", "4%"), ("10", "10%") },
                () => Settings.Current.WheelStep.ToString(), v => Settings.Current.WheelStep = int.Parse(v)),
            ToggleRow(L.T("Tampilkan lama lagu", "Show song length"), L.T("Angka di kanan garis waktu menampilkan lama lagu, bukan sisa waktunya. Bisa juga diklik.", "The number right of the timeline shows the song length instead of the time left. You can click it too."),
                () => Settings.Current.ShowTotalTime, v => Settings.Current.ShowTotalTime = v),
            Row(L.T("Lagu hari ini", "Music today"), L.T("Lama kamu mendengarkan lagu hari ini. Hanya angkanya yang disimpan.", "How long you've listened to music today. Only the number is kept."),
                Pill(IslandView.Dur(IslandView.MusicSecondsToday)))));

        // ---------------- Waktu ----------------
        p.Children.Add(Section(L.T("Waktu dan tanggal", "Time and date")));
        var alarmTest = Act(L.T("Coba", "Try it"), "alarm-test");
        p.Children.Add(Card(
            ToggleRow(L.T("Tanggal Hijriah", "Hijri date"), L.T("Tanggal Hijriah ikut tampil di samping tanggal saat pulau terbuka.", "The Hijri date shows next to the date when the island is open."),
                () => Settings.Current.HijriDate, v => Settings.Current.HijriDate = v),
            ToggleRow(L.T("Pasaran Jawa", "Javanese market day"), L.T("Hari pasaran (Legi, Pahing, Pon, Wage, Kliwon) ikut tampil di tanggal.", "The Javanese market day shows with the date."),
                () => Settings.Current.Pasaran, v => Settings.Current.Pasaran = v),
            ToggleRow(L.T("Alarm harian", "Daily alarm"), L.T("Pulau berbunyi dan menyala pada jam yang kamu pilih. Bisa ditunda 5 menit.", "The island rings and lights up at the time you pick. You can snooze it for 5 minutes."),
                () => Settings.Current.AlarmOn, v => { Settings.Current.AlarmOn = v; Settings.Current.LastAlarm = default; }),
            AlarmTimeRow(),
            ToggleRow(L.T("Alarm hanya hari kerja", "Alarm on weekdays only"), L.T("Alarm diam pada hari Sabtu, Minggu, dan hari libur nasional.", "The alarm stays quiet on Saturday, Sunday, and public holidays."),
                () => Settings.Current.AlarmWeekdays, v => Settings.Current.AlarmWeekdays = v),
            Row(L.T("Coba alarm", "Try the alarm"), L.T("Lihat seperti apa alarm tampil di pulau.", "See how the alarm looks on the island."), alarmTest)).Gap());
        p.Children.Add(Card(
            ToggleRow(L.T("Pengingat tidur", "Bedtime reminder"), L.T("Pulau mengingatkan untuk beristirahat pada jam ini, sekali tiap malam.", "The island reminds you to rest at this hour, once a night."),
                () => Settings.Current.BedtimeOn, v => Settings.Current.BedtimeOn = v),
            ChoiceRow(L.T("Jam tidur", "Bedtime"), L.T("Jam berapa pengingat tidur muncul.", "When the bedtime reminder appears."),
                new[] { ("21", "21.00"), ("22", "22.00"), ("23", "23.00"), ("0", "00.00") },
                () => Settings.Current.BedtimeHour.ToString(), v => { Settings.Current.BedtimeHour = int.Parse(v); Settings.Current.LastBedtime = default; }),
            ToggleRow(L.T("Ringkasan tiap Senin", "Monday summary"), L.T("Senin pagi, pulau menampilkan lama fokus dan waktu layar minggu lalu.", "On Monday morning, the island shows last week's focus and screen time."),
                () => Settings.Current.WeeklySummary, v => Settings.Current.WeeklySummary = v),
            Row(L.T("Waktu layar hari ini", "Screen time today"), L.T("Dihitung saat kamu memakai komputer. Hanya angka per hari yang disimpan, 14 hari terakhir.", "Counted while you use the computer. Only a number per day is kept, for the last 14 days."),
                Pill(IslandView.Dur(IslandView.ScreenSecondsToday)))));

        // ---------------- Pemberitahuan ----------------
        p.Children.Add(Section(L.T("Pemberitahuan", "Notices")));
        p.Children.Add(Card(
            ChoiceRow(L.T("Batas isi daya", "Charge limit"), L.T("Pulau memberi tahu saat baterai sampai angka ini, supaya pengisi daya bisa dicabut.", "The island tells you when the battery reaches this level, so you can unplug."),
                new[] { ("0", L.T("Mati", "Off")), ("80", "80%"), ("90", "90%"), ("100", "100%") },
                () => Settings.Current.ChargeLimit.ToString(), v => Settings.Current.ChargeLimit = int.Parse(v)),
            ToggleRow(L.T("Perangkat suara berganti", "Sound device changes"), L.T("Saat suara pindah, misalnya dari speaker ke earphone, nama perangkatnya tampil.", "When sound moves, like from speakers to earphones, the device name shows."),
                () => Settings.Current.AudioDeviceNotice, v => Settings.Current.AudioDeviceNotice = v),
            ToggleRow(L.T("Wi-Fi berganti", "Wi-Fi changes"), L.T("Nama Wi-Fi tampil saat komputer pindah ke jaringan lain.", "The Wi-Fi name shows when the computer moves to another network."),
                () => Settings.Current.WifiNotice, v => Settings.Current.WifiNotice = v),
            ChoiceRow(L.T("Jumlah riwayat", "History size"), L.T("Berapa pemberitahuan terakhir yang diingat di riwayat.", "How many recent notices the history keeps."),
                new[] { ("10", "10"), ("20", "20") },
                () => Settings.Current.HistCount.ToString(), v => Settings.Current.HistCount = int.Parse(v)),
            ToggleRow(L.T("Bunyi pemberitahuan", "Notice sound"), L.T("Bunyi pendek dari Windows saat pemberitahuan penting muncul.", "A short Windows sound when an important notice appears."),
                () => Settings.Current.NoticeSound, v => Settings.Current.NoticeSound = v),
            ToggleRow(L.T("Tanda Caps Lock", "Caps Lock badge"), L.T("Huruf A hijau kecil di pulau selama Caps Lock menyala.", "A small green A on the island while Caps Lock is on."),
                () => Settings.Current.CapsBadge, v => Settings.Current.CapsBadge = v),
            ToggleRow(L.T("Teks pemberitahuan besar", "Large notice text"), L.T("Judul dan isi pemberitahuan lebih besar dan mudah dibaca.", "Notice titles and text are bigger and easier to read."),
                () => Settings.Current.BigNoticeText, v => Settings.Current.BigNoticeText = v),
            ChoiceRow(L.T("Jarak istirahat mata", "Eye break interval"), L.T("Seberapa sering pengingat istirahat mata muncul, kalau dinyalakan di Fitur.", "How often the eye break reminder appears, when it's on in Features."),
                new[] { ("20", L.T("20 mnt", "20 min")), ("30", L.T("30 mnt", "30 min")), ("45", L.T("45 mnt", "45 min")) },
                () => Settings.Current.EyeMinutes.ToString(), v => Settings.Current.EyeMinutes = int.Parse(v))));

        // ---------------- Pusat Kontrol ----------------
        p.Children.Add(Section(L.T("Pusat Kontrol", "Control Center")));
        p.Children.Add(Card(CcTilesRow()));

        // ---------------- Tampilan ----------------
        p.Children.Add(Section(L.T("Tampilan tambahan", "More looks")));
        p.Children.Add(Card(
            ChoiceRow(L.T("Pulau saat diam", "Island when idle"), L.T("Pulau kecil sedikit transparan saat tidak dipakai.", "The small island is a little see-through when you're not using it."),
                new[] { ("1", "100%"), ("0.9", "90%"), ("0.8", "80%") },
                () => Settings.Current.IdleOpacity.ToString(System.Globalization.CultureInfo.InvariantCulture), v => Settings.Current.IdleOpacity = double.Parse(v, System.Globalization.CultureInfo.InvariantCulture)),
            ToggleRow(L.T("Redup saat kamu pergi", "Dim while you're away"), L.T("Setelah 5 menit tanpa mouse dan papan ketik, pulau meredup.", "After 5 minutes without mouse or keyboard, the island dims."),
                () => Settings.Current.DimWhenAway, v => Settings.Current.DimWhenAway = v),
            ChoiceRow(L.T("Kekuatan kilau", "Glow strength"), L.T("Seberapa terang cahaya di tepi pulau.", "How bright the light around the island is."),
                new[] { ("soft", L.T("Lembut", "Soft")), ("normal", "Normal"), ("bright", L.T("Terang", "Bright")) },
                () => Settings.Current.GlowLevel ?? "normal", v => Settings.Current.GlowLevel = v),
            ToggleRow(L.T("Persen baterai", "Battery percent"), L.T("Angka baterai tampil di samping ikon baterai di pulau kecil.", "The battery number shows next to the battery icon on the small island."),
                () => Settings.Current.CompactPercent, v => Settings.Current.CompactPercent = v),
            ChoiceRow(L.T("Kiri pulau kecil", "Left of the small island"), L.T("Yang tampil di kiri pulau kecil saat tidak ada lagu.", "What shows on the left of the small island when nothing is playing."),
                new[] { ("auto", L.T("Otomatis", "Auto")), ("weather", L.T("Cuaca", "Weather")), ("date", L.T("Tanggal", "Date")), ("none", L.T("Kosong", "None")) },
                () => Settings.Current.CompactLeft ?? "auto", v => Settings.Current.CompactLeft = v),
            ToggleRow(L.T("Baterai berwarna", "Colored battery"), L.T("Ikon baterai hijau saat mengisi, kuning saat mulai lemah, dan merah saat lemah.", "The battery icon is green when charging, yellow when getting low, and red when low."),
                () => Settings.Current.ColorBattery, v => Settings.Current.ColorBattery = v),
            ToggleRow(L.T("Tepi kontras tinggi", "High-contrast edge"), L.T("Garis tepi lebih terang supaya pulau jelas di latar putih.", "A brighter edge so the island stands out on white backgrounds."),
                () => Settings.Current.HighContrast, v => Settings.Current.HighContrast = v),
            ToggleRow(L.T("Animasi saat dibuka", "Startup animation"), L.T("Pulau berkilau sekali saat ByteIsland dibuka.", "The island glows once when ByteIsland starts."),
                () => Settings.Current.StartupAnim, v => Settings.Current.StartupAnim = v)));

        // ---------------- Pintasan ----------------
        p.Children.Add(Section(L.T("Pintasan", "Shortcuts")));
        p.Children.Add(Card(
            ToggleRow(L.T("Pintasan papan ketik", "Keyboard shortcuts"), L.T("Matikan kalau pintasan ByteIsland bentrok dengan aplikasi lain. Berlaku setelah ByteIsland dibuka ulang.", "Turn off if ByteIsland's shortcuts clash with another app. Takes effect after ByteIsland restarts."),
                () => Settings.Current.HotkeysOn, v => Settings.Current.HotkeysOn = v),
            Row("Stopwatch", L.T("Mulai atau hentikan stopwatch dari mana saja.", "Start or stop the stopwatch from anywhere."), Key("Ctrl + Alt + S")),
            Row(L.T("Timer cepat", "Quick timer"), L.T("Mulai timer dengan lama yang terakhir kamu pakai.", "Start a timer with the length you used last."), Key("Ctrl + Alt + T"))));
    }

    private static Control AlarmTimeRow()
    {
        var hb = new ComboBox { MinWidth = 76 };
        for (int h = 0; h < 24; h++) hb.Items.Add(new ComboBoxItem { Content = $"{h:00}" });
        hb.SelectedIndex = Math.Clamp(Settings.Current.AlarmHour, 0, 23);
        hb.SelectionChanged += (_, _) => { if (hb.SelectedIndex < 0) return; Settings.Current.AlarmHour = hb.SelectedIndex; Settings.Current.LastAlarm = default; Settings.Save(); };
        var mb = new ComboBox { MinWidth = 76 };
        for (int m = 0; m < 60; m += 5) mb.Items.Add(new ComboBoxItem { Content = $"{m:00}" });
        mb.SelectedIndex = Math.Clamp(Settings.Current.AlarmMinute / 5, 0, 11);
        mb.SelectionChanged += (_, _) => { if (mb.SelectedIndex < 0) return; Settings.Current.AlarmMinute = mb.SelectedIndex * 5; Settings.Current.LastAlarm = default; Settings.Save(); };
        var sp = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        sp.Children.Add(hb);
        sp.Children.Add(new TextBlock { Text = L.En ? ":" : ".", FontSize = 16, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center });
        sp.Children.Add(mb);
        return Row(L.T("Jam alarm", "Alarm time"), L.T("Jam dan menit alarm berbunyi.", "The hour and minute the alarm rings."), sp);
    }

    private static Control Pill(string text) => new Border
    {
        Background = new SolidColorBrush(Color.FromArgb(28, 182, 156, 251)), CornerRadius = new CornerRadius(8), Padding = new Thickness(10, 5),
        Child = new TextBlock { Text = text, FontSize = 13, FontWeight = FontWeight.SemiBold, Foreground = new SolidColorBrush(Color.Parse("#B69CFB")) },
    };

    /// <summary>Pilih tombol yang tampil di Pusat Kontrol, paling banyak 16.</summary>
    private static Control CcTilesRow()
    {
        var col = new StackPanel { Spacing = 10 };
        var t = new StackPanel { Spacing = 3 };
        t.Children.Add(new TextBlock { Text = L.T("Tombol di Pusat Kontrol", "Control Center buttons"), FontSize = 14, FontWeight = FontWeight.SemiBold });
        var desc = new TextBlock { Classes = { "muted" }, TextWrapping = TextWrapping.Wrap };
        t.Children.Add(desc);
        col.Children.Add(t);
        var wrap = new WrapPanel();
        var chips = new List<(string key, Border chip, TextBlock tb)>();
        List<string> Current() => IslandView.CcChosen;
        void Refresh()
        {
            var cur = Current();
            desc.Text = L.T($"Klik untuk menambah atau menghapus tombol. {cur.Count} dari 16 dipakai. Klik kanan tombol di Pusat Kontrol membuka halaman ini.",
                            $"Click to add or remove a button. {cur.Count} of 16 in use. Right-click a button in the Control Center to open this page.");
            foreach (var (k, chip, tb) in chips)
            {
                bool on = cur.Contains(k);
                chip.Background = new SolidColorBrush(on ? Color.FromArgb(60, 167, 139, 250) : Color.FromArgb(14, 255, 255, 255));
                chip.BorderBrush = new SolidColorBrush(on ? Color.FromArgb(150, 182, 156, 251) : Color.FromArgb(26, 255, 255, 255));
                tb.Foreground = new SolidColorBrush(on ? Colors.White : Color.FromArgb(160, 255, 255, 255));
            }
        }
        foreach (var (key, id, en) in IslandView.CcCatalog)
        {
            var tb = new TextBlock { Text = L.T(id, en), FontSize = 12.5, FontWeight = FontWeight.Medium };
            var chip = new Border { Child = tb, CornerRadius = new CornerRadius(14), BorderThickness = new Thickness(1), Padding = new Thickness(12, 6), Margin = new Thickness(0, 0, 6, 6), Cursor = new Cursor(StandardCursorType.Hand) };
            Avalonia.Automation.AutomationProperties.SetName(chip, L.T(id, en));
            var k = key;
            chip.PointerPressed += (_, _) =>
            {
                var cur = Current();
                if (cur.Contains(k)) { if (cur.Count <= 4) return; cur.Remove(k); }
                else { if (cur.Count >= 16) return; cur.Add(k); }
                // Simpan dalam urutan katalog supaya letaknya tetap rapi.
                Settings.Current.CcTileKeys = IslandView.CcCatalog.Select(c => c.key).Where(cur.Contains).ToList();
                Settings.Save();
                Refresh();
            };
            chips.Add((key, chip, tb));
            wrap.Children.Add(chip);
        }
        col.Children.Add(wrap);
        var reset = new Button { Content = L.T("Kembalikan 12 tombol bawaan", "Back to the 12 default buttons"), HorizontalAlignment = HorizontalAlignment.Left };
        reset.Classes.Add("ghost");
        reset.Click += (_, _) => { Settings.Current.CcTileKeys = new(); Settings.Save(); Refresh(); };
        col.Children.Add(reset);
        Refresh();
        return col;
    }
}
