using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using ByteIsland.Services;

namespace ByteIsland;

/// <summary>
/// Jendela Pengaturan Byte: sambutan, umum, tampilan, fitur, dan tentang.
/// Setiap perubahan langsung disimpan dan langsung terlihat di pulau.
/// </summary>
public partial class SettingsWindow : Window
{
    public const string Version = UpdateChecker.Current;

    /// <summary>Dipanggil saat pengguna ingin melihat contoh sapaan pulau.</summary>
    public Action? OnTryIsland { get; set; }
    /// <summary>Dipanggil saat pemeriksaan manual menemukan versi baru.</summary>
    public Action<UpdateChecker.Result>? OnUpdateFound { get; set; }
    /// <summary>Dipanggil saat Jangan Ganggu diubah dari jendela ini.</summary>
    public Action<DateTime?>? OnDnd { get; set; }

    private readonly Dictionary<string, RadioButton> _nav = new();
    private string _page = "home";

    private static readonly (string key, string label, string icon)[] Pages =
    {
        ("home", "Beranda", "M12,2.5 L14.2,9.8 L21.5,12 L14.2,14.2 L12,21.5 L9.8,14.2 L2.5,12 L9.8,9.8 Z"),
        ("general", "Umum", "M3,5.5 H21 V7.5 H3 Z M3,11 H21 V13 H3 Z M3,16.5 H21 V18.5 H3 Z M8,3.5 A3,3 0 1 1 8,9.5 A3,3 0 1 1 8,3.5 Z M16,9 A3,3 0 1 1 16,15 A3,3 0 1 1 16,9 Z M10,14.5 A3,3 0 1 1 10,20.5 A3,3 0 1 1 10,14.5 Z"),
        ("look", "Tampilan", "F0 M4,3 H20 A2,2 0 0 1 22,5 V17 A2,2 0 0 1 20,19 H4 A2,2 0 0 1 2,17 V5 A2,2 0 0 1 4,3 Z M8.5,5.5 H15.5 A1.5,1.5 0 0 1 15.5,8.5 H8.5 A1.5,1.5 0 0 1 8.5,5.5 Z M9,20.5 H15 V22 H9 Z"),
        ("features", "Fitur", "M13.5,2 L4,13.5 H11 L10,22 L20,10 H13 Z"),
        ("about", "Tentang", "F0 M12,2 A10,10 0 1 1 11.99,2 Z M11,10.5 H13 V17 H11 Z M11,6.5 H13 V8.5 H11 Z"),
    };

    public SettingsWindow() : this("home") { }

    public SettingsWindow(string page)
    {
        AvaloniaXamlLoader.Load(this);
        this.FindControl<TextBlock>("SideVersion")!.Text = "Versi " + Version;
        var nav = this.FindControl<StackPanel>("Nav")!;
        foreach (var (key, label, icon) in Pages)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 11 };
            row.Children.Add(new Path { Data = Geometry.Parse(icon), Width = 16, Height = 16, Stretch = Stretch.Uniform, VerticalAlignment = VerticalAlignment.Center });
            var tb = new TextBlock { Text = label, FontSize = 13.5, FontWeight = FontWeight.Medium, VerticalAlignment = VerticalAlignment.Center };
            row.Children.Add(tb);
            var rb = new RadioButton { Content = row, GroupName = "nav" };
            tb[!TextBlock.ForegroundProperty] = rb[!ForegroundProperty];
            rb.Classes.Add("nav");
            var k = key;
            rb.IsCheckedChanged += (_, _) => { if (rb.IsChecked == true) ShowPage(k); };
            _nav[key] = rb;
            nav.Children.Add(rb);
        }
        Opened += (_, _) => DarkTitleBar();
        Go(page);
    }

    public void Go(string page)
    {
        if (!_nav.ContainsKey(page)) page = "home";
        if (_nav[page].IsChecked == true) ShowPage(page);
        else _nav[page].IsChecked = true;
    }

    private void ShowPage(string key)
    {
        _page = key;
        var p = this.FindControl<StackPanel>("Page")!;
        p.Children.Clear();
        switch (key)
        {
            case "general": BuildGeneral(p); break;
            case "look": BuildLook(p); break;
            case "features": BuildFeatures(p); break;
            case "about": BuildAbout(p); break;
            default: BuildHome(p); break;
        }
        this.FindControl<ScrollViewer>("Scroller")!.Offset = default;
    }

    // ================= Halaman =================

    private void BuildHome(StackPanel p)
    {
        var hero = new Border
        {
            CornerRadius = new CornerRadius(18),
            Padding = new Thickness(28, 26),
            Background = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
                GradientStops =
                {
                    new GradientStop(Color.Parse("#26238A"), 0),
                    new GradientStop(Color.Parse("#4A1E9E"), 0.6),
                    new GradientStop(Color.Parse("#6A1FA8"), 1),
                },
            },
        };
        var hs = new StackPanel { Spacing = 0 };
        hs.Children.Add(MiniIsland());
        hs.Children.Add(new TextBlock { Text = "Selamat datang di Byte", FontSize = 26, FontWeight = FontWeight.Bold, Foreground = Brushes.White, Margin = new Thickness(0, 22, 0, 6) });
        hs.Children.Add(new TextBlock
        {
            Text = "Pulau kecil di atas layar yang menampilkan lagu, lirik, unduhan, baterai, dan timer. Semuanya rapi di satu tempat, tanpa mengganggu kerjamu.",
            FontSize = 14, Foreground = new SolidColorBrush(Color.FromArgb(220, 255, 255, 255)), TextWrapping = TextWrapping.Wrap, MaxWidth = 500, HorizontalAlignment = HorizontalAlignment.Left,
        });
        var btns = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, Margin = new Thickness(0, 20, 0, 0) };
        var setup = new Button { Content = "Atur Byte" };
        setup.Classes.Add("primary");
        setup.Background = Brushes.White;
        setup.Foreground = new SolidColorBrush(Color.Parse("#3B1C8C"));
        setup.Click += (_, _) => Go("look");
        var tryIt = new Button { Content = "Coba sapaan pulau" };
        tryIt.Classes.Add("ghost");
        tryIt.Background = new SolidColorBrush(Color.FromArgb(46, 255, 255, 255));
        tryIt.Foreground = Brushes.White;
        tryIt.Click += (_, _) => OnTryIsland?.Invoke();
        btns.Children.Add(setup);
        btns.Children.Add(tryIt);
        hs.Children.Add(btns);
        hero.Child = hs;
        p.Children.Add(hero);

        p.Children.Add(Section("Cara memakai"));
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,10,*,10,*") };
        AddTip(grid, 0, "M5,3 L5,19 L9.5,14.8 L12.6,21.5 L15.3,20.3 L12.3,13.7 L18.5,13.4 Z", "Arahkan kursor", "Pulau membesar dan menampilkan kontrol lagu, jam, dan timer.");
        AddTip(grid, 2, "F0 M12,2 A6,6 0 0 1 18,8 V16 A6,6 0 0 1 6,16 V8 A6,6 0 0 1 12,2 Z M11,5.5 H13 V10 H11 Z", "Putar roda mouse", "Di atas pulau untuk mengubah volume dengan cepat.");
        AddTip(grid, 4, "F0 M3,6 H21 A1,1 0 0 1 22,7 V17 A1,1 0 0 1 21,18 H3 A1,1 0 0 1 2,17 V7 A1,1 0 0 1 3,6 Z M5,9 H7 V11 H5 Z M9,9 H11 V11 H9 Z M13,9 H15 V11 H13 Z M17,9 H19 V11 H17 Z M7,14 H17 V15.5 H7 Z", "Ctrl + Alt + B", "Sembunyikan atau tampilkan Byte dari mana saja.");
        p.Children.Add(grid);

        p.Children.Add(Section("Baru di versi " + Version));
        var news = new Grid { ColumnDefinitions = new ColumnDefinitions("*,10,*,10,*") };
        AddTip(news, 0, "M12,3.5 V15 M7,10.5 L12,15.5 L17,10.5 M4.5,19.5 H19.5", "Unduhan selesai", "Pulau memberi tahu saat unduhan atau tangkapan layar selesai. Klik untuk melihatnya.", true);
        AddTip(news, 2, "M12.5,2 A10,10 0 1 0 22,13.2 A7.6,7.6 0 0 1 12.5,2 Z", "Jangan Ganggu", "Sembunyikan pemberitahuan kecil selama 1 jam atau sampai besok pagi.");
        AddTip(news, 4, "F0 M2,5 H11 V15 H2 Z M13,5 H22 V15 H13 Z M5,18 H8 V19.5 H5 Z M16,18 H19 V19.5 H16 Z", "Pilih layar", "Pakai dua monitor? Pilih di layar mana pulau tampil.");
        p.Children.Add(news);

        p.Children.Add(Section("Mulai cepat"));
        p.Children.Add(Card(
            ToggleRow("Mulai bersama Windows", "Byte langsung aktif setiap kali komputer menyala.",
                () => StartupManager.IsEnabled, v => StartupManager.Set(v), StartupManager.Supported),
            ToggleRow("Tampilkan lirik lagu", "Lirik yang pas dengan lagu muncul di pulau.",
                () => Settings.Current.LyricsEnabled, v => Settings.Current.LyricsEnabled = v)));
    }

    private void BuildGeneral(StackPanel p)
    {
        Header(p, "Umum", "Cara Byte berjalan dan bergerak.");
        p.Children.Add(Section("Saat Windows menyala"));
        p.Children.Add(Card(
            ToggleRow("Mulai bersama Windows", "Byte langsung aktif setiap kali komputer menyala.",
                () => StartupManager.IsEnabled, v => StartupManager.Set(v), StartupManager.Supported)));

        p.Children.Add(Section("Gerak"));
        p.Children.Add(Card(
            ChoiceRow("Gaya gerak", "Seberapa cepat pulau membesar dan mengecil.",
                new[] { ("Lembut", "Lembut"), ("Normal", "Normal"), ("Cepat", "Cepat") },
                () => Settings.Current.Motion, v => Settings.Current.Motion = v),
            ToggleRow("Menyingkir saat atas layar tertutup", "Pulau mengecil jadi garis tipis saat jendela atau tab memenuhi bagian atas layar.",
                () => Settings.Current.AutoHide, v => Settings.Current.AutoHide = v),
            ToggleRow("Ukur kehalusan gerak", "Arahkan kursor ke ikon Byte di tray untuk melihat hasilnya.",
                () => Settings.Current.MeasureSmoothness, v => Settings.Current.MeasureSmoothness = v)));

        p.Children.Add(Section("Jangan Ganggu"));
        var dndState = new TextBlock { Classes = { "muted" } };
        var dndBtns = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        void Refresh()
        {
            dndState.Text = Settings.Current.DndActive
                ? $"Aktif sampai pukul {Settings.Current.DndUntil:HH.mm}. Pemberitahuan kecil disembunyikan."
                : "Lagu, timer, dan baterai hampir habis tetap tampil. Bisa juga dari menu ikon Byte di tray.";
        }
        foreach (var (label, get) in new (string, Func<DateTime?>)[]
                 {
                     ("1 jam", () => DateTime.Now.AddHours(1)),
                     ("Sampai pagi", () => { var t = DateTime.Today.AddHours(7); return t > DateTime.Now ? t : t.AddDays(1); }),
                     ("Matikan", () => null),
                 })
        {
            var b = new Button { Content = label };
            b.Classes.Add("ghost");
            b.Click += (_, _) =>
            {
                Settings.Current.DndUntil = get();
                Settings.Save();
                OnDnd?.Invoke(Settings.Current.DndUntil);
                Refresh();
            };
            dndBtns.Children.Add(b);
        }
        Refresh();
        var dndCol = new StackPanel { Spacing = 3 };
        dndCol.Children.Add(new TextBlock { Text = "Sembunyikan pemberitahuan sementara", FontSize = 14, FontWeight = FontWeight.SemiBold });
        dndCol.Children.Add(dndState);
        dndBtns.Margin = new Thickness(0, 10, 0, 0);
        dndCol.Children.Add(dndBtns);
        p.Children.Add(Card(dndCol));

        p.Children.Add(Section("Pembaruan"));
        var check = new Button { Content = "Periksa sekarang" };
        check.Classes.Add("ghost");
        var checkDesc = new TextBlock { Text = "Versi yang terpasang: " + Version + ".", Classes = { "muted" } };
        string? foundUrl = null;
        check.Click += async (_, _) =>
        {
            if (foundUrl != null) { UpdateChecker.OpenPage(foundUrl); return; }
            check.IsEnabled = false;
            check.Content = "Memeriksa…";
            var r = await UpdateChecker.CheckAsync();
            check.IsEnabled = true;
            if (!r.Ok) { check.Content = "Coba lagi"; checkDesc.Text = "Belum bisa memeriksa. Pastikan internet tersambung."; return; }
            Settings.Current.LastUpdateCheck = DateTime.Now;
            Settings.Save();
            if (r.Newer)
            {
                foundUrl = r.Url;
                check.Content = "Unduh " + r.Latest;
                check.Classes.Remove("ghost");
                check.Classes.Add("primary");
                checkDesc.Text = $"Byte {r.Latest} sudah tersedia. Kamu memakai {Version}.";
                OnUpdateFound?.Invoke(r);
            }
            else { check.Content = "Periksa sekarang"; checkDesc.Text = $"Byte {Version} sudah versi terbaru."; }
        };
        var updGrid = RowWith("Cari versi baru", checkDesc, check);
        p.Children.Add(Card(
            ToggleRow("Periksa versi baru otomatis", "Paling banyak sekali sehari. Pulau memberi tahu kalau ada versi baru.",
                () => Settings.Current.CheckUpdates, v => Settings.Current.CheckUpdates = v),
            updGrid));
    }

    private void BuildLook(StackPanel p)
    {
        Header(p, "Tampilan", "Atur ukuran dan letak pulau. Perubahan langsung terlihat.");
        p.Children.Add(Section("Pulau"));
        var gapLabel = new TextBlock { FontSize = 13, FontWeight = FontWeight.SemiBold, Foreground = new SolidColorBrush(Color.Parse("#B69CFB")), MinWidth = 44, TextAlignment = TextAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
        var slider = new Slider { Minimum = 0, Maximum = 40, Value = Settings.Current.TopGap, Width = 200, TickFrequency = 2, IsSnapToTickEnabled = true, VerticalAlignment = VerticalAlignment.Center };
        gapLabel.Text = $"{slider.Value:0} px";
        slider.PropertyChanged += (_, e) =>
        {
            if (e.Property != RangeBase.ValueProperty) return;
            gapLabel.Text = $"{slider.Value:0} px";
            Settings.Current.TopGap = slider.Value;
            Settings.Save();
        };
        var gapCtl = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, Children = { slider, gapLabel } };
        p.Children.Add(Card(
            ChoiceRow("Ukuran pulau", "Pilih yang paling nyaman untuk layarmu.",
                new[] { ("Kecil", "Kecil"), ("Normal", "Normal"), ("Besar", "Besar") },
                () => Settings.Current.Size, v => Settings.Current.Size = v),
            Row("Jarak dari atas layar", "Turunkan pulau kalau tertutup bagian atas aplikasi lain.", gapCtl)));

        var screens = IslandWindow.OrderedScreens(Screens);
        var monItems = new List<(string, string)> { ("0", "Utama") };
        for (int i = 1; i < screens.Count && i < 4; i++) monItems.Add((i.ToString(), $"Layar {i + 1}"));
        p.Children.Add(Section("Layar"));
        p.Children.Add(Card(
            ChoiceRow("Tampilkan di layar", screens.Count > 1
                    ? "Pilih monitor tempat pulau muncul. Layar utama dipakai kalau monitor dilepas."
                    : "Hanya satu layar terdeteksi. Pilihan lain muncul saat monitor kedua tersambung.",
                monItems.ToArray(),
                () => Math.Min(Settings.Current.Monitor, monItems.Count - 1).ToString(),
                v => Settings.Current.Monitor = int.Parse(v))));

        p.Children.Add(Section("Warna"));
        p.Children.Add(Card(
            ToggleRow("Warna mengikuti sampul lagu", "Garis waktu dan cahaya di belakang sampul memakai warna dari sampul lagu.",
                () => Settings.Current.AccentFromArt, v => Settings.Current.AccentFromArt = v)));
    }

    private void BuildFeatures(StackPanel p)
    {
        Header(p, "Fitur", "Pilih apa saja yang boleh muncul di pulau.");
        p.Children.Add(Section("Lagu"));
        p.Children.Add(Card(
            ToggleRow("Lirik lagu", "Lirik yang pas dengan lagu, dicari otomatis dari internet.",
                () => Settings.Current.LyricsEnabled, v => Settings.Current.LyricsEnabled = v),
            ToggleRow("Ubah volume dengan roda mouse", "Putar roda mouse di atas pulau untuk menaikkan atau menurunkan volume.",
                () => Settings.Current.WheelVolume, v => Settings.Current.WheelVolume = v)));

        p.Children.Add(Section("Pemberitahuan"));
        p.Children.Add(Card(
            ToggleRow("Volume, kecerahan, dan Caps Lock", "Tampilkan perubahan saat kamu menekan tombolnya.",
                () => Settings.Current.VolumePopup, v => Settings.Current.VolumePopup = v),
            ToggleRow("Baterai", "Saat pengisi daya dipasang atau dicabut, dan saat baterai lemah.",
                () => Settings.Current.BatteryNotice, v => Settings.Current.BatteryNotice = v),
            ToggleRow("Internet", "Saat internet terputus atau tersambung lagi.",
                () => Settings.Current.InternetNotice, v => Settings.Current.InternetNotice = v)));

        p.Children.Add(Section("File dan papan klip"));
        p.Children.Add(Card(
            ToggleRow("Unduhan selesai", "Nama dan ukuran file tampil. Klik pulau untuk melihatnya di folder.",
                () => Settings.Current.DownloadNotice, v => Settings.Current.DownloadNotice = v),
            ToggleRow("Tangkapan layar", "Gambar kecilnya tampil di pulau. Klik untuk membukanya.",
                () => Settings.Current.ScreenshotNotice, v => Settings.Current.ScreenshotNotice = v),
            ToggleRow("Teks dan file tersalin", "Hanya jumlah karakter atau file yang tampil, isinya tidak pernah dibaca ulang atau disimpan.",
                () => Settings.Current.ClipboardNotice, v => Settings.Current.ClipboardNotice = v),
            ToggleRow("Kilau di tepi pulau", "Cahaya berputar sekali saat pengisi daya dipasang atau unduhan selesai.",
                () => Settings.Current.ChargingGlow, v => Settings.Current.ChargingGlow = v)));

        p.Children.Add(Section("Privasi dan timer"));
        p.Children.Add(Card(
            ToggleRow("Tanda mikrofon dan kamera", "Titik oranye untuk mikrofon dan titik hijau untuk kamera saat sedang dipakai.",
                () => Settings.Current.PrivacyIndicator, v => Settings.Current.PrivacyIndicator = v),
            ToggleRow("Bunyi saat timer habis", "Bunyi pendek ikut terdengar saat waktunya selesai.",
                () => Settings.Current.TimerSound, v => Settings.Current.TimerSound = v)));
    }

    private bool _resetArmed;

    private void BuildAbout(StackPanel p)
    {
        var top = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 16, Margin = new Thickness(0, 4, 0, 4) };
        top.Children.Add(new Image { Source = new Avalonia.Media.Imaging.Bitmap(Avalonia.Platform.AssetLoader.Open(new Uri("avares://Byte/Assets/icon.png"))), Width = 64, Height = 64 });
        var t = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = 3 };
        t.Children.Add(new TextBlock { Text = "Byte", FontSize = 26, FontWeight = FontWeight.Bold });
        t.Children.Add(new TextBlock { Text = "Versi " + Version + " untuk Windows 10 dan 11", Classes = { "muted" }, FontSize = 13 });
        top.Children.Add(t);
        p.Children.Add(top);

        p.Children.Add(Section("Pintasan"));
        p.Children.Add(Card(
            Row("Sembunyikan atau tampilkan", "Bisa dipakai dari aplikasi apa pun.", Key("Ctrl + Alt + B")),
            Row("Ubah volume", "Putar roda mouse di atas pulau.", Key("Roda mouse")),
            Row("Lompat ke bagian lagu", "Klik atau seret garis waktu saat pulau terbuka.", Key("Klik / seret"))));

        p.Children.Add(Section("Data"));
        var open = new Button { Content = "Buka folder" };
        open.Classes.Add("ghost");
        open.Click += (_, _) => OpenDataFolder();
        var reset = new Button { Content = "Kembalikan" };
        reset.Classes.Add("ghost");
        reset.Click += (_, _) =>
        {
            if (!_resetArmed) { _resetArmed = true; reset.Content = "Klik lagi untuk yakin"; return; }
            _resetArmed = false;
            var keep = Settings.Current.FirstRunDone;
            Settings.Reset();
            Settings.Current.FirstRunDone = keep;
            Settings.Save();
            reset.Content = "Sudah dikembalikan";
        };
        p.Children.Add(Card(
            Row("Pengaturan dan catatan", "Tersimpan di folder Byte di AppData milikmu.", open),
            Row("Kembalikan pengaturan awal", "Semua pilihan kembali seperti saat pertama dipasang.", reset)));

        p.Children.Add(new TextBlock
        {
            Classes = { "muted" }, Margin = new Thickness(4, 18, 0, 0),
            TextWrapping = TextWrapping.Wrap,
            Text = "Byte tidak mengirim data apa pun tentang kamu. Internet hanya dipakai untuk mencari lirik lagu yang sedang diputar dan memeriksa versi baru.",
        });
    }

    // ================= Bagian kecil =================

    private static void Header(StackPanel p, string title, string sub)
    {
        p.Children.Add(new TextBlock { Text = title, Classes = { "h1" } });
        p.Children.Add(new TextBlock { Text = sub, Classes = { "muted" }, FontSize = 13.5, Margin = new Thickness(0, 4, 0, 0) });
    }

    private static TextBlock Section(string text) => new() { Text = text, Classes = { "section" } };

    private static Border Card(params Control[] rows)
    {
        var s = new StackPanel();
        for (int i = 0; i < rows.Length; i++)
        {
            if (i > 0) s.Children.Add(new Border { Height = 1, Background = new SolidColorBrush(Color.FromArgb(18, 255, 255, 255)), Margin = new Thickness(0, 12) });
            s.Children.Add(rows[i]);
        }
        var b = new Border { Child = s };
        b.Classes.Add("card");
        return b;
    }

    private static Control RowWith(string title, TextBlock desc, Control right)
    {
        var g = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        var t = new StackPanel { Spacing = 3, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 16, 0) };
        t.Children.Add(new TextBlock { Text = title, FontSize = 14, FontWeight = FontWeight.SemiBold });
        t.Children.Add(desc);
        g.Children.Add(t);
        right.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(right, 1);
        g.Children.Add(right);
        return g;
    }

    private static Control Row(string title, string desc, Control right)
    {
        var g = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        var t = new StackPanel { Spacing = 3, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 16, 0) };
        t.Children.Add(new TextBlock { Text = title, FontSize = 14, FontWeight = FontWeight.SemiBold });
        t.Children.Add(new TextBlock { Text = desc, Classes = { "muted" } });
        g.Children.Add(t);
        right.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(right, 1);
        g.Children.Add(right);
        return g;
    }

    private static Control ToggleRow(string title, string desc, Func<bool> get, Action<bool> set, bool enabled = true)
    {
        var ts = new ToggleSwitch { IsChecked = get(), IsEnabled = enabled };
        ts.IsCheckedChanged += (_, _) =>
        {
            set(ts.IsChecked == true);
            Settings.Save();
        };
        return Row(title, desc, ts);
    }

    private static Control ChoiceRow(string title, string desc, (string key, string label)[] items, Func<string> get, Action<string> set)
    {
        var group = "g" + Guid.NewGuid().ToString("N");
        var sp = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 2 };
        foreach (var (key, label) in items)
        {
            var tb = new TextBlock { Text = label, HorizontalAlignment = HorizontalAlignment.Center };
            var rb = new RadioButton { Content = tb, GroupName = group, IsChecked = get() == key };
            tb[!TextBlock.ForegroundProperty] = rb[!ForegroundProperty];
            tb[!TextBlock.FontSizeProperty] = rb[!FontSizeProperty];
            rb.Classes.Add("seg");
            var k = key;
            rb.IsCheckedChanged += (_, _) =>
            {
                if (rb.IsChecked != true || get() == k) return;
                set(k);
                Settings.Save();
            };
            sp.Children.Add(rb);
        }
        var box = new Border { Background = new SolidColorBrush(Color.Parse("#111115")), CornerRadius = new CornerRadius(9), Padding = new Thickness(3), Child = sp };
        return Row(title, desc, box);
    }

    private static Control Key(string text) => new Border
    {
        Background = new SolidColorBrush(Color.Parse("#2A2A33")),
        BorderBrush = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)),
        BorderThickness = new Thickness(0, 0, 0, 2),
        CornerRadius = new CornerRadius(7),
        Padding = new Thickness(10, 5),
        Child = new TextBlock { Text = text, FontSize = 12.5, FontWeight = FontWeight.SemiBold },
    };

    private static void AddTip(Grid g, int col, string icon, string title, string desc, bool stroke = false)
    {
        var accent = new SolidColorBrush(Color.Parse("#B69CFB"));
        var glyph = stroke
            ? new Path { Data = Geometry.Parse(icon), Stroke = accent, StrokeThickness = 2.2, StrokeLineCap = PenLineCap.Round, StrokeJoin = PenLineJoin.Round, Width = 17, Height = 17, Stretch = Stretch.Uniform }
            : new Path { Data = Geometry.Parse(icon), Fill = accent, Width = 17, Height = 17, Stretch = Stretch.Uniform };
        var s = new StackPanel { Spacing = 6 };
        var iconBox = new Border
        {
            Width = 34, Height = 34, CornerRadius = new CornerRadius(10),
            Background = new SolidColorBrush(Color.Parse("#2A2440")), HorizontalAlignment = HorizontalAlignment.Left,
            Child = glyph,
            Margin = new Thickness(0, 0, 0, 4),
        };
        s.Children.Add(iconBox);
        s.Children.Add(new TextBlock { Text = title, FontSize = 14, FontWeight = FontWeight.SemiBold });
        s.Children.Add(new TextBlock { Text = desc, Classes = { "muted" } });
        var b = new Border { Child = s };
        b.Classes.Add("card");
        b.Padding = new Thickness(16);
        Grid.SetColumn(b, col);
        g.Children.Add(b);
    }

    /// <summary>Gambar pulau kecil sebagai hiasan di halaman sambutan.</summary>
    private static Control MiniIsland()
    {
        var pill = new Border
        {
            Background = Brushes.Black, CornerRadius = new CornerRadius(24), Height = 48, Width = 280,
            HorizontalAlignment = HorizontalAlignment.Left, Padding = new Thickness(8, 0, 18, 0),
            BoxShadow = new BoxShadows(new BoxShadow { OffsetY = 8, Blur = 24, Color = Color.FromArgb(90, 0, 0, 0) }),
        };
        var g = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), VerticalAlignment = VerticalAlignment.Center };
        var art = new Border
        {
            Width = 32, Height = 32, CornerRadius = new CornerRadius(9),
            Background = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative), EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
                GradientStops = { new GradientStop(Color.Parse("#FF9A62"), 0), new GradientStop(Color.Parse("#E0457B"), 1) },
            },
        };
        g.Children.Add(art);
        var txt = new StackPanel { Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        txt.Children.Add(new TextBlock { Text = "Senja di Dermaga", FontSize = 12.5, FontWeight = FontWeight.SemiBold, Foreground = Brushes.White });
        txt.Children.Add(new TextBlock { Text = "Lagu contoh", FontSize = 11, Foreground = new SolidColorBrush(Color.FromArgb(150, 255, 255, 255)) });
        Grid.SetColumn(txt, 1);
        g.Children.Add(txt);
        var bars = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 3, VerticalAlignment = VerticalAlignment.Center };
        foreach (var h in new[] { 10.0, 18, 13, 20, 9 })
            bars.Children.Add(new Rectangle { Width = 3.5, Height = h, RadiusX = 1.75, RadiusY = 1.75, Fill = new SolidColorBrush(Color.Parse("#6EE7A8")), VerticalAlignment = VerticalAlignment.Center });
        Grid.SetColumn(bars, 2);
        g.Children.Add(bars);
        pill.Child = g;
        return pill;
    }

    private static void OpenDataFolder()
    {
        try
        {
            var dir = Settings.Folder;
            System.IO.Directory.CreateDirectory(dir);
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = OperatingSystem.IsWindows() ? "explorer.exe" : "xdg-open",
                Arguments = "\"" + dir + "\"",
                UseShellExecute = false,
            });
        }
        catch { }
    }

    /// <summary>Bilah judul gelap di Windows 10 dan 11, supaya serasi dengan isi jendela.</summary>
    private void DarkTitleBar()
    {
#if WINDOWS
        try
        {
            var h = TryGetPlatformHandle()?.Handle ?? IntPtr.Zero;
            if (h == IntPtr.Zero) return;
            int on = 1;
            if (Services.Native.DwmSetWindowAttribute(h, 20, ref on, sizeof(int)) != 0)
                Services.Native.DwmSetWindowAttribute(h, 19, ref on, sizeof(int));
        }
        catch { }
#endif
    }
}
