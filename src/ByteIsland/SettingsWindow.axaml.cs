using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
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
    /// <summary>Tanggal rilis versi ini.</summary>
    public static string ReleaseDate => L.T("2 Januari 2027", "January 2, 2027");

    /// <summary>Dipanggil saat pengguna ingin melihat contoh sapaan pulau.</summary>
    public Action? OnTryIsland { get; set; }
    /// <summary>Dipanggil saat pemeriksaan manual menemukan versi baru.</summary>
    public Action<UpdateChecker.Result>? OnUpdateFound { get; set; }
    /// <summary>Versi sebelumnya sudah dijalankan; versi ini perlu ditutup.</summary>
    public static Action? OnRolledBack;
    public Action<UpdateChecker.Result>? OnInstallUpdate { get; set; }
    public Func<UpdateChecker.Result, bool>? CanInstallUpdate { get; set; }
    /// <summary>Dipanggil saat Jangan Ganggu diubah dari jendela ini.</summary>
    public Action<DateTime?>? OnDnd { get; set; }

    private readonly Dictionary<string, RadioButton> _nav = new();
    private string _page = "home";

    private static readonly (string key, Func<string> label, string icon)[] Pages =
    {
        ("home", () => L.T("Beranda", "Home"), "M12,2.5 L14.2,9.8 L21.5,12 L14.2,14.2 L12,21.5 L9.8,14.2 L2.5,12 L9.8,9.8 Z"),
        ("general", () => L.T("Umum", "General"), "M3,5.5 H21 V7.5 H3 Z M3,11 H21 V13 H3 Z M3,16.5 H21 V18.5 H3 Z M8,3.5 A3,3 0 1 1 8,9.5 A3,3 0 1 1 8,3.5 Z M16,9 A3,3 0 1 1 16,15 A3,3 0 1 1 16,9 Z M10,14.5 A3,3 0 1 1 10,20.5 A3,3 0 1 1 10,14.5 Z"),
        ("look", () => L.T("Tampilan", "Appearance"), "F0 M4,3 H20 A2,2 0 0 1 22,5 V17 A2,2 0 0 1 20,19 H4 A2,2 0 0 1 2,17 V5 A2,2 0 0 1 4,3 Z M8.5,5.5 H15.5 A1.5,1.5 0 0 1 15.5,8.5 H8.5 A1.5,1.5 0 0 1 8.5,5.5 Z M9,20.5 H15 V22 H9 Z"),
        ("studio", () => "Studio", "M12,3 A9,9 0 1 0 12,21 C13.4,21 13.6,19.8 12.9,19 C12.2,18.2 12.6,16.8 14,16.8 H16 A5,5 0 0 0 21,11.8 C21,7 17,3 12,3 Z M7.5,12 A1.5,1.5 0 1 1 7.49,12 Z M10,7.5 A1.5,1.5 0 1 1 9.99,7.5 Z M15,7.5 A1.5,1.5 0 1 1 14.99,7.5 Z"),
        ("activities", () => L.T("Aktivitas", "Activities"), "M3,5 H6 V8 H3 Z M3,10.5 H6 V13.5 H3 Z M3,16 H6 V19 H3 Z M8,5.5 H21 V7.5 H8 Z M8,11 H21 V13 H8 Z M8,16.5 H21 V18.5 H8 Z"),
        ("shortcuts", () => L.T("Pintasan", "Shortcuts"), "F0 M3,6 H21 A1,1 0 0 1 22,7 V17 A1,1 0 0 1 21,18 H3 A1,1 0 0 1 2,17 V7 A1,1 0 0 1 3,6 Z M5,9 H7 V11 H5 Z M9,9 H11 V11 H9 Z M13,9 H15 V11 H13 Z M17,9 H19 V11 H17 Z M7,14 H17 V15.5 H7 Z"),
        ("features", () => L.T("Fitur", "Features"), "M13.5,2 L4,13.5 H11 L10,22 L20,10 H13 Z"),
        ("more", () => L.T("Lainnya", "More"), "M4,4 H10 V10 H4 Z M14,4 H20 V10 H14 Z M4,14 H10 V20 H4 Z M14,14 H20 V20 H14 Z"),
        ("extra", () => L.T("Ekstra", "Extras"), "M12,2 L13.8,8.2 L20,10 L13.8,11.8 L12,18 L10.2,11.8 L4,10 L10.2,8.2 Z M18.5,15 L19.4,17.6 L22,18.5 L19.4,19.4 L18.5,22 L17.6,19.4 L15,18.5 L17.6,17.6 Z"),
        ("about", () => L.T("Tentang", "About"), "F0 M12,2 A10,10 0 1 1 11.99,2 Z M11,10.5 H13 V17 H11 Z M11,6.5 H13 V8.5 H11 Z"),
    };

    public SettingsWindow() : this("home") { }

    public SettingsWindow(string page)
    {
        AvaloniaXamlLoader.Load(this);
        var nav = this.FindControl<StackPanel>("Nav")!;
        foreach (var (key, label, icon) in Pages)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 11 };
            row.Children.Add(new Path { Data = Geometry.Parse(icon), Width = 16, Height = 16, Stretch = Stretch.Uniform, VerticalAlignment = VerticalAlignment.Center });
            var tb = new TextBlock { Text = label(), FontSize = 13.5, FontWeight = FontWeight.Medium, VerticalAlignment = VerticalAlignment.Center };
            row.Children.Add(tb);
            var rb = new RadioButton { Content = row, GroupName = "nav" };
            tb[!TextBlock.ForegroundProperty] = rb[!ForegroundProperty];
            rb.Classes.Add("nav");
            var k = key;
            rb.IsCheckedChanged += (_, _) => { if (rb.IsChecked == true) ShowPage(k); };
            rb.Click += (_, _) => { if (_searching) ShowPage(k); };
            _nav[key] = rb;
            _navLabels.Add((tb, label));
            nav.Children.Add(rb);
        }
        Opened += (_, _) => DarkTitleBar();
        var search = this.FindControl<TextBox>("SearchBox")!;
        search.TextChanged += (_, _) =>
        {
            var q = (search.Text ?? "").Trim();
            if (q.Length >= 2) ShowSearch(q);
            else if (_searching) { _searching = false; ShowPage(_page); }
        };
        ApplyChrome();
        Settings.Changed += OnSettingsChanged;
        Closed += (_, _) => Settings.Changed -= OnSettingsChanged;
        Go(page);
    }

    private readonly List<(TextBlock Text, Func<string> Label)> _navLabels = new();
    private string _lang = "";

    /// <summary>Judul jendela dan menu samping mengikuti bahasa yang dipilih.</summary>
    private void ApplyChrome()
    {
        _lang = L.Resolve(Settings.Current.Language);
        Title = L.T("Pengaturan ByteIsland", "ByteIsland Settings");
        this.FindControl<TextBlock>("SideVersion")!.Text = L.T("Versi ", "Version ") + Version;
        this.FindControl<TextBlock>("SideHint")!.Text = L.T("Ctrl + Alt + B untuk menyembunyikan", "Ctrl + Alt + B to hide");
        foreach (var (tb, label) in _navLabels) tb.Text = label();
        this.FindControl<TextBox>("SearchBox")!.Watermark = L.T("Cari pengaturan", "Search settings");
    }

    // ================= Cari =================
    /// <summary>Isi kotak cari (untuk pratinjau).</summary>
    public void Search(string q) => this.FindControl<TextBox>("SearchBox")!.Text = q;

    private bool _searching;

    private static string Fold(string s)
    {
        var d = s.ToLowerInvariant().Normalize(System.Text.NormalizationForm.FormD);
        var sb = new System.Text.StringBuilder(d.Length);
        foreach (var c in d)
            if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark) sb.Append(c);
        return sb.ToString();
    }

    private static void CollectText(Avalonia.LogicalTree.ILogical l, System.Text.StringBuilder sb)
    {
        switch (l)
        {
            case TextBlock tb when tb.Text != null: sb.Append(tb.Text).Append(' '); break;
            case Button { Content: string s }: sb.Append(s).Append(' '); break;
        }
        foreach (var c in l.LogicalChildren) CollectText(c, sb);
    }

    /// <summary>Tampilkan baris pengaturan dari semua halaman yang memuat kata yang dicari.</summary>
    private void ShowSearch(string q)
    {
        _searching = true;
        var p = this.FindControl<StackPanel>("Page")!;
        p.Children.Clear();
        Header(p, L.T("Hasil pencarian", "Search results"), L.T($"Pengaturan yang memuat \"{q}\".", $"Settings that mention \"{q}\"."));
        var words = Fold(q).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        int found = 0;
        foreach (var (key, label, _) in Pages)
        {
            if (key == "home") continue;
            var tmp = new StackPanel();
            switch (key)
            {
                case "general": BuildGeneral(tmp); break;
                case "look": BuildLook(tmp); break;
                case "studio": BuildStudio(tmp); break;
                case "activities": BuildActivitiesPage(tmp); break;
                case "shortcuts": BuildShortcuts(tmp); break;
                case "features": BuildFeatures(tmp); break;
                case "more": BuildMore(tmp); break;
                case "extra": BuildExtra(tmp); break;
                case "about": BuildAbout(tmp); break;
            }
            var rows = new List<Control>();
            foreach (var child in tmp.Children.ToList())
            {
                if (child is not Border { Child: StackPanel sp } card || !card.Classes.Contains("card")) continue;
                foreach (var r in sp.Children.ToList())
                {
                    if (r is Border { Height: 1 }) continue;
                    var sb = new System.Text.StringBuilder();
                    CollectText(r, sb);
                    var text = Fold(sb.ToString());
                    if (words.All(w => text.Contains(w))) { sp.Children.Remove(r); rows.Add(r); }
                }
            }
            if (rows.Count == 0) continue;
            found += rows.Count;
            p.Children.Add(Section(label()));
            p.Children.Add(Card(rows.ToArray()));
        }
        if (found == 0)
            p.Children.Add(new TextBlock { Text = L.T("Tidak ada pengaturan yang cocok. Coba kata lain, misalnya \"lirik\" atau \"baterai\".", "No matching settings. Try another word, like \"lyrics\" or \"battery\"."), Classes = { "muted" }, Margin = new Thickness(4, 18, 0, 0), TextWrapping = TextWrapping.Wrap });
        this.FindControl<ScrollViewer>("Scroller")!.Offset = default;
    }

    private void OnSettingsChanged()
    {
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            if (L.Resolve(Settings.Current.Language) == _lang) return;
            ApplyChrome();
            ShowPage(_page);
        });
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
        if (_searching) { _searching = false; var sb = this.FindControl<TextBox>("SearchBox"); if (sb != null) sb.Text = ""; }
        var p = this.FindControl<StackPanel>("Page")!;
        p.Children.Clear();
        switch (key)
        {
            case "general": BuildGeneral(p); break;
            case "look": BuildLook(p); break;
            case "studio": BuildStudio(p); break;
            case "activities": BuildActivitiesPage(p); break;
            case "shortcuts": BuildShortcuts(p); break;
            case "features": BuildFeatures(p); break;
            case "more": BuildMore(p); break;
            case "extra": BuildExtra(p); break;
            case "about": BuildAbout(p); break;
            default: BuildHome(p); break;
        }
        this.FindControl<ScrollViewer>("Scroller")!.Offset = default;
        EnterPage(p);
    }

    /// <summary>Isi halaman masuk berurutan: tiap bagian muncul dan naik sedikit, satu per satu.</summary>
    private static void EnterPage(StackPanel p)
    {
        if (!IslandView.AnimationsEnabled) return;
        int i = 0;
        var start = Avalonia.Media.Transformation.TransformOperations.Parse("translateY(14px)");
        var items = new System.Collections.Generic.List<Control>();
        foreach (var c in p.Children)
        {
            if (c is not Control ctl || ctl.RenderTransform != null) continue;
            if (i >= 10) break;
            var delay = TimeSpan.FromMilliseconds(i * 32);
            // Nilai awal dipasang sebelum peralihannya, supaya tidak ikut beranimasi ke keadaan awal.
            ctl.Transitions = null;
            ctl.Opacity = 0;
            ctl.RenderTransform = start;
            ctl.Transitions = new Avalonia.Animation.Transitions
            {
                new Avalonia.Animation.DoubleTransition { Property = OpacityProperty, Duration = TimeSpan.FromMilliseconds(260), Delay = delay, Easing = new Avalonia.Animation.Easings.CubicEaseOut() },
                new Avalonia.Animation.TransformOperationsTransition { Property = RenderTransformProperty, Duration = TimeSpan.FromMilliseconds(420), Delay = delay, Easing = new Avalonia.Animation.Easings.QuinticEaseOut() },
            };
            items.Add(ctl);
            i++;
        }
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            foreach (var c in items)
            {
                c.Opacity = 1;
                c.RenderTransform = Avalonia.Media.Transformation.TransformOperations.Identity;
            }
        }, Avalonia.Threading.DispatcherPriority.Background);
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
        hs.Children.Add(new TextBlock { Text = L.T("Selamat datang di ByteIsland", "Welcome to ByteIsland"), FontSize = 26, FontWeight = FontWeight.Bold, Foreground = Brushes.White, Margin = new Thickness(0, 22, 0, 6) });
        hs.Children.Add(new TextBlock
        {
            Text = L.T("Pulau kecil di atas layar yang menampilkan lagu, lirik, unduhan, baterai, dan timer. Semuanya rapi di satu tempat, tanpa mengganggu kerjamu.", "A small island at the top of your screen for music, lyrics, downloads, battery, and timers. Everything in one tidy place, out of your way."),
            FontSize = 14, Foreground = new SolidColorBrush(Color.FromArgb(220, 255, 255, 255)), TextWrapping = TextWrapping.Wrap, MaxWidth = 500, HorizontalAlignment = HorizontalAlignment.Left,
        });
        var btns = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, Margin = new Thickness(0, 20, 0, 0) };
        var setup = new Button { Content = L.T("Atur ByteIsland", "Set up ByteIsland") };
        setup.Classes.Add("primary");
        setup.Background = Brushes.White;
        setup.Foreground = new SolidColorBrush(Color.Parse("#3B1C8C"));
        setup.Click += (_, _) => Go("look");
        var tryIt = new Button { Content = L.T("Coba sapaan pulau", "Try the greeting") };
        tryIt.Classes.Add("ghost");
        tryIt.Background = new SolidColorBrush(Color.FromArgb(46, 255, 255, 255));
        tryIt.Foreground = Brushes.White;
        tryIt.Click += (_, _) => OnTryIsland?.Invoke();
        btns.Children.Add(setup);
        btns.Children.Add(tryIt);
        hs.Children.Add(btns);
        hero.Child = hs;
        p.Children.Add(hero);

        p.Children.Add(Section(L.T("Cara memakai", "How to use")));
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,10,*,10,*") };
        AddTip(grid, 0, "M5,3 L5,19 L9.5,14.8 L12.6,21.5 L15.3,20.3 L12.3,13.7 L18.5,13.4 Z", L.T("Arahkan kursor", "Hover"), L.T("Pulau membesar dan menampilkan kontrol lagu, jam, dan timer.", "The island grows to show music controls, the clock, and a timer."));
        AddTip(grid, 2, "F0 M12,2 A6,6 0 0 1 18,8 V16 A6,6 0 0 1 6,16 V8 A6,6 0 0 1 12,2 Z M11,5.5 H13 V10 H11 Z", L.T("Putar roda mouse", "Scroll"), L.T("Di atas pulau untuk mengubah volume dengan cepat.", "Over the island to change the volume quickly."));
        AddTip(grid, 4, "F0 M3,6 H21 A1,1 0 0 1 22,7 V17 A1,1 0 0 1 21,18 H3 A1,1 0 0 1 2,17 V7 A1,1 0 0 1 3,6 Z M5,9 H7 V11 H5 Z M9,9 H11 V11 H9 Z M13,9 H15 V11 H13 Z M17,9 H19 V11 H17 Z M7,14 H17 V15.5 H7 Z", "Ctrl + Alt + B", L.T("Sembunyikan atau tampilkan ByteIsland dari mana saja.", "Hide or show ByteIsland from anywhere."));
        p.Children.Add(grid);

        p.Children.Add(Section(L.T("Baru di versi ", "New in version ") + Version));
        var news = new Grid { ColumnDefinitions = new ColumnDefinitions("*,10,*,10,*") };
        AddTip(news, 0, "M11,4 A7,7 0 1 0 11,18 A7,7 0 1 0 11,4 M16,16 L21,21", L.T("Peluncur", "Launcher"), L.T("Ctrl+Alt+R: ketik nama aplikasi atau folder lalu Enter. Bisa menghitung dan mencari file juga.", "Ctrl+Alt+R: type an app or folder name, then Enter. It also calculates and searches files."), stroke: true);
        AddTip(news, 2, "M9,18 V6 L20,4 V16 M9,18 A3,3 0 1 1 3,18 A3,3 0 1 1 9,18 M20,16 A3,3 0 1 1 14,16 A3,3 0 1 1 20,16", L.T("Pilih pemutar", "Pick a player"), L.T("Ada Spotify dan YouTube sekaligus? Klik nama pemutar di pulau terbuka untuk memilih.", "Spotify and YouTube at once? Click the player name on the open island to choose."), stroke: true);
        AddTip(news, 4, "F0 M3,6 H21 A1,1 0 0 1 22,7 V17 A1,1 0 0 1 21,18 H3 A1,1 0 0 1 2,17 V7 A1,1 0 0 1 3,6 Z M5,9 H7 V11 H5 Z M9,9 H11 V11 H9 Z M13,9 H15 V11 H13 Z M17,9 H19 V11 H17 Z M7,14 H17 V15.5 H7 Z", L.T("Pintasan sendiri", "Your own shortcuts"), L.T("Ganti huruf tiap tombol pintas di halaman Pintasan, juga aksi klik tengah.", "Change each shortcut's letter on the Shortcuts page, plus the middle-click action."));
        p.Children.Add(news);

        p.Children.Add(Section(L.T("Mulai cepat", "Quick start")));
        p.Children.Add(Card(
            LanguageRow(),
            ToggleRow(L.T("Mulai bersama Windows", "Start with Windows"), L.T("ByteIsland langsung aktif setiap kali komputer menyala.", "ByteIsland starts every time your computer turns on."),
                () => StartupManager.IsEnabled, v => StartupManager.Set(v), StartupManager.Supported),
            ToggleRow(L.T("Tampilkan lirik lagu", "Show song lyrics"), L.T("Lirik yang pas dengan lagu muncul di pulau.", "Lyrics in time with the song appear on the island."),
                () => Settings.Current.LyricsEnabled, v => Settings.Current.LyricsEnabled = v)));
    }

    private void BuildGeneral(StackPanel p)
    {
        Header(p, L.T("Umum", "General"), L.T("Cara ByteIsland berjalan dan bergerak.", "How ByteIsland runs and moves."));
        p.Children.Add(Section(L.T("Bahasa dan mulai", "Language and startup")));
        p.Children.Add(Card(
            LanguageRow(),
            ToggleRow(L.T("Mulai bersama Windows", "Start with Windows"), L.T("ByteIsland langsung aktif setiap kali komputer menyala.", "ByteIsland starts every time your computer turns on."),
                () => StartupManager.IsEnabled, v => StartupManager.Set(v), StartupManager.Supported),
            ToggleRow(L.T("Mulai dalam keadaan tersembunyi", "Start hidden"), L.T("ByteIsland berjalan di tray dan pulau baru muncul saat kamu menekan Ctrl + Alt + B.", "ByteIsland runs in the tray and the island appears when you press Ctrl + Alt + B."),
                () => Settings.Current.StartHidden, v => Settings.Current.StartHidden = v)));

        p.Children.Add(Section(L.T("Gerak", "Motion")));
        p.Children.Add(Card(
            ChoiceRow(L.T("Gaya gerak", "Motion style"), L.T("Seberapa cepat pulau membesar dan mengecil.", "How fast the island grows and shrinks."),
                new[] { ("Lembut", L.T("Lembut", "Gentle")), ("Normal", "Normal"), ("Cepat", L.T("Cepat", "Quick")) },
                () => Settings.Current.Motion, v => Settings.Current.Motion = v),
            ToggleRow(L.T("Menyingkir saat atas layar tertutup", "Step aside when the top is covered"), L.T("Pulau mengecil jadi garis tipis supaya tab dan tombol di bagian atas layar tetap bisa diklik.", "The island slims to a thin line so tabs and buttons at the top of the screen stay clickable."),
                () => Settings.Current.AutoHide, v => Settings.Current.AutoHide = v),
            ChoiceRow(L.T("Kapan menyingkir", "When to step aside"), L.T("Pintar: hanya kalau ada tab, tulisan, atau tombol di belakang pulau. Latar polos aplikasi tidak membuatnya menyingkir. Selalu: setiap jendela yang menempel di atas layar.", "Smart: only when tabs, text, or buttons sit behind the island. A plain app background keeps it showing. Always: any window touching the top of the screen."),
                new[] { ("smart", L.T("Pintar", "Smart")), ("always", L.T("Selalu", "Always")) },
                () => Settings.Current.CoverMode ?? "smart", v => Settings.Current.CoverMode = v),
            ToggleRow(L.T("Ukur kehalusan gerak", "Measure smoothness"), L.T("Arahkan kursor ke ikon ByteIsland di tray untuk melihat hasilnya.", "Hover the ByteIsland icon in the tray to see the result."),
                () => Settings.Current.MeasureSmoothness, v => Settings.Current.MeasureSmoothness = v),
            ChoiceRow(L.T("Buka saat kursor di atas pulau", "Open when hovering"), L.T("Beri jeda supaya pulau tidak terbuka saat kursor hanya lewat. Pilih Klik supaya pulau hanya terbuka saat diklik.", "Add a pause so the island doesn't open when the pointer just passes by. Pick Click to open it only when clicked."),
                new[] { ("0", L.T("Langsung", "Instantly")), ("300", L.T("0,3 dtk", "0.3 s")), ("600", L.T("0,6 dtk", "0.6 s")), ("-1", L.T("Klik", "Click")) },
                () => Settings.Current.HoverDelay.ToString(), v => Settings.Current.HoverDelay = int.Parse(v)),
            ToggleRow(L.T("Tahan untuk Pusat Kontrol", "Hold for Control Center"), L.T("Tekan dan tahan pulau sebentar untuk membuka Pusat Kontrol.", "Press and hold the island for a moment to open the Control Center."),
                () => Settings.Current.LongPressControl, v => Settings.Current.LongPressControl = v),
            ToggleRow(L.T("Ikuti pengaturan animasi Windows", "Follow Windows animation settings"), L.T("Saat animasi Windows dimatikan atau Penghemat baterai menyala, gerak pulau jadi lebih tenang dan cahayanya mati.", "When Windows animations are off or Battery saver is on, the island moves more calmly and its glow turns off."),
                () => Settings.Current.FollowWindowsMotion, v => Settings.Current.FollowWindowsMotion = v)));

        p.Children.Add(Section(L.T("Jangan Ganggu", "Do Not Disturb")));
        var dndState = new TextBlock { Classes = { "muted" } };
        var dndBtns = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        void Refresh()
        {
            dndState.Text = Settings.Current.DndActive
                ? L.T($"Aktif sampai pukul {L.Hm(Settings.Current.DndUntil!.Value)}. Pemberitahuan kecil disembunyikan.", $"On until {L.Hm(Settings.Current.DndUntil!.Value)}. Small notices are hidden.")
                : L.T("Lagu, timer, dan baterai hampir habis tetap tampil. Bisa juga dari menu ikon ByteIsland di tray.", "Music, timers, and a nearly empty battery still show. Also available from the ByteIsland tray menu.");
        }
        foreach (var (label, get) in new (string, Func<DateTime?>)[]
                 {
                     (L.T("1 jam", "1 hour"), () => DateTime.Now.AddHours(1)),
                     (L.T("Sampai pagi", "Until morning"), () => { var t = DateTime.Today.AddHours(7); return t > DateTime.Now ? t : t.AddDays(1); }),
                     (L.T("Matikan", "Turn off"), () => null),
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
        dndCol.Children.Add(new TextBlock { Text = L.T("Sembunyikan pemberitahuan sementara", "Pause notices for a while"), FontSize = 14, FontWeight = FontWeight.SemiBold });
        dndCol.Children.Add(dndState);
        dndBtns.Margin = new Thickness(0, 10, 0, 0);
        dndCol.Children.Add(dndBtns);
        p.Children.Add(Card(dndCol, DndScheduleRow(),
            ToggleRow(L.T("Saat kamera menyala", "While the camera is on"), L.T("Pemberitahuan kecil ditahan selama rapat video, lalu kembali seperti biasa.", "Small notices wait during video calls, then come back as usual."),
                () => Settings.Current.CameraDnd, v => Settings.Current.CameraDnd = v)));

        p.Children.Add(Section(L.T("Pembaruan", "Updates")));
        var check = new Button { Content = L.T("Periksa sekarang", "Check now") };
        check.Classes.Add("ghost");
        var checkDesc = new TextBlock { Text = L.T("Versi yang terpasang: ", "Installed version: ") + Version + ".", Classes = { "muted" } };
        UpdateChecker.Result? found = null;
        var notesBox = new Border { IsVisible = false, Padding = new Thickness(16, 10, 16, 14), Background = new SolidColorBrush(Color.FromArgb(14, 255, 255, 255)), CornerRadius = new CornerRadius(8), Margin = new Thickness(12, 0, 12, 12) };
        check.Click += async (_, _) =>
        {
            if (found != null)
            {
                if (CanInstallUpdate?.Invoke(found) == true) { OnInstallUpdate?.Invoke(found); check.IsEnabled = false; check.Content = L.T("Memperbarui…", "Updating…"); }
                else UpdateChecker.OpenPage(found.Url);
                return;
            }
            check.IsEnabled = false;
            check.Content = L.T("Memeriksa…", "Checking…");
            var r = await UpdateChecker.CheckAsync();
            check.IsEnabled = true;
            if (!r.Ok) { check.Content = L.T("Coba lagi", "Try again"); checkDesc.Text = L.T("Belum bisa memeriksa. Pastikan internet tersambung.", "Couldn't check. Make sure you're online."); return; }
            Settings.Current.LastUpdateCheck = DateTime.Now;
            Settings.Save();
            if (r.Newer)
            {
                found = r;
                check.Content = CanInstallUpdate?.Invoke(r) == true ? L.T("Perbarui ke ", "Update to ") + r.Latest : L.T("Unduh ", "Download ") + r.Latest;
                check.Classes.Remove("ghost");
                check.Classes.Add("primary");
                checkDesc.Text = L.T($"ByteIsland {r.Latest} sudah tersedia. Kamu memakai {Version}.", $"ByteIsland {r.Latest} is available. You have {Version}.");
                OnUpdateFound?.Invoke(r);
                // 7.0: catatan rilis tampil di sini sebelum memperbarui.
                if (r.Notes != null)
                {
                    notesBox.Child = new TextBlock { Text = r.Notes, FontSize = 12, TextWrapping = TextWrapping.Wrap, LineHeight = 18, Foreground = new SolidColorBrush(Color.FromArgb(200, 255, 255, 255)) };
                    notesBox.IsVisible = true;
                }
            }
            else { check.Content = L.T("Periksa sekarang", "Check now"); checkDesc.Text = L.T($"ByteIsland {Version} sudah versi terbaru.", $"ByteIsland {Version} is up to date."); }
        };
        var updGrid = RowWith(L.T("Cari versi baru", "Look for a new version"), checkDesc, check);
        var rows = new List<Control>
        {
            ToggleRow(L.T("Periksa versi baru otomatis", "Check for updates automatically"), L.T("Paling banyak sekali sehari. Pulau memberi tahu kalau ada versi baru.", "At most once a day. The island tells you when a new version is out."),
                () => Settings.Current.CheckUpdates, v => Settings.Current.CheckUpdates = v),
            updGrid,
            notesBox,
        };
        // 7.0: kembali ke versi sebelumnya, kalau versi itu masih tersimpan setelah pembaruan.
        if (Services.Updater.PreviousVersion is { } pv)
        {
            var back = new Button { Content = L.T("Kembali ke ", "Go back to ") + pv };
            back.Classes.Add("ghost");
            bool armed = false;
            back.Click += (_, _) =>
            {
                if (!armed) { armed = true; back.Content = L.T("Klik lagi untuk yakin", "Click again to confirm"); return; }
                Settings.Current.SkipVersion = Version;
                Settings.Save();
                if (Services.Updater.RollBack()) OnRolledBack?.Invoke();
                else back.Content = L.T("Tidak berhasil", "Didn't work");
            };
            rows.Add(Row(L.T("Versi sebelumnya", "Previous version"),
                L.T($"ByteIsland {pv} masih tersimpan. Pengaturanmu tetap sama. Versi {Version} tidak ditawarkan lagi sampai ada versi yang lebih baru.",
                    $"ByteIsland {pv} is still saved. Your settings stay the same. Version {Version} won't be offered again until a newer one is out."), back));
        }
        p.Children.Add(Card(rows.ToArray()));
    }

    private void BuildLook(StackPanel p)
    {
        Header(p, L.T("Tampilan", "Appearance"), L.T("Atur ukuran, letak, dan warna pulau. Perubahan langsung terlihat.", "Set the island's size, position and color. Changes show right away."));
        p.Children.Add(Section(L.T("Pulau", "Island")));
        var gapLabel = new TextBlock { FontSize = 13, FontWeight = FontWeight.SemiBold, Foreground = new SolidColorBrush(Color.Parse("#B69CFB")), MinWidth = 44, TextAlignment = TextAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
        var slider = new Slider { Minimum = 0, Maximum = 40, Value = Settings.Current.TopGap, Width = 200, TickFrequency = 2, IsSnapToTickEnabled = true, VerticalAlignment = VerticalAlignment.Center };
        gapLabel.Text = $"{slider.Value:0} px";
        slider.PropertyChanged += (_, e) =>
        {
            if (e.Property != RangeBase.ValueProperty) return;
            gapLabel.Text = $"{slider.Value:0} px";
            Settings.Current.TopGap = slider.Value;
            Settings.SaveSoon();
        };
        var gapCtl = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, Children = { slider, gapLabel } };
        p.Children.Add(Card(
            ChoiceRow(L.T("Ukuran pulau", "Island size"), L.T("Pilih yang paling nyaman untuk layarmu.", "Pick what feels right for your screen."),
                new[] { ("Kecil", L.T("Kecil", "Small")), ("Normal", "Normal"), ("Besar", L.T("Besar", "Large")), ("Sangat besar", L.T("Sangat besar", "Extra large")) },
                () => Settings.Current.Size, v => Settings.Current.Size = v),
            Row(L.T("Jarak dari atas layar", "Distance from the top"), L.T("Turunkan pulau kalau tertutup bagian atas aplikasi lain.", "Move the island down if other apps cover it."), gapCtl),
            ChoiceRow(L.T("Letak pulau", "Island position"), L.T("Geser pulau dari tengah kalau tertutup tab atau tombol aplikasi lain.", "Move the island off center if tabs or buttons of other apps sit under it."),
                new[] { ("-240", L.T("Kiri", "Left")), ("0", L.T("Tengah", "Center")), ("240", L.T("Kanan", "Right")) },
                () => Settings.Current.OffsetX.ToString(), v => Settings.Current.OffsetX = int.Parse(v))));

        var screens = IslandWindow.OrderedScreens(Screens);
        var monItems = new List<(string, string)> { ("0", L.T("Utama", "Main")) };
        for (int i = 1; i < screens.Count && i < 4; i++) monItems.Add((i.ToString(), L.T($"Layar {i + 1}", $"Screen {i + 1}")));
        p.Children.Add(Section(L.T("Layar", "Screen")));
        p.Children.Add(Card(
            ChoiceRow(L.T("Tampilkan di layar", "Show on screen"), screens.Count > 1
                    ? L.T("Pilih monitor tempat pulau muncul. Layar utama dipakai kalau monitor dilepas.", "Pick the monitor for the island. The main screen is used if that monitor is unplugged.")
                    : L.T("Hanya satu layar terdeteksi. Pilihan lain muncul saat monitor kedua tersambung.", "Only one screen found. More choices appear when a second monitor is connected."),
                monItems.ToArray(),
                () => Math.Min(Settings.Current.Monitor, monItems.Count - 1).ToString(),
                v => Settings.Current.Monitor = int.Parse(v))));

        p.Children.Add(Section(L.T("Jam", "Clock")));
        p.Children.Add(Card(
            ChoiceRow(L.T("Format jam", "Clock format"), L.T("24 jam (14.30) atau 12 jam (2.30 PM). Otomatis mengikuti pengaturan Windows.", "24-hour (14:30) or 12-hour (2:30 PM). Auto follows your Windows setting."),
                new[] { ("auto", L.T("Otomatis", "Auto")), ("24", L.T("24 jam", "24-hour")), ("12", L.T("12 jam", "12-hour")) },
                () => Settings.Current.ClockFormat ?? "24", v => Settings.Current.ClockFormat = v),
            ToggleRow(L.T("Tampilkan detik", "Show seconds"), L.T("Jam di pulau kecil ikut menampilkan detik.", "The clock on the small island shows seconds too."),
                () => Settings.Current.ShowSeconds, v => Settings.Current.ShowSeconds = v),
            ToggleRow(L.T("Tanggal di pulau kecil", "Date on the small island"), L.T("Hari dan tanggal tampil di samping jam, misalnya Sen 21.", "The day and date show next to the clock, like Mon 21."),
                () => Settings.Current.CompactDate, v => Settings.Current.CompactDate = v),
            SecondClockRow()));

        p.Children.Add(Section(L.T("Warna", "Color")));
        p.Children.Add(Card(
            SwatchRow(),
            AccentRow(),
            ToggleRow(L.T("Garis tepi berwarna", "Colored edge"), L.T("Garis tipis di tepi pulau, berwarna mengikuti sampul lagu.", "A thin line around the island, colored by the album art."),
                () => Settings.Current.ColorEdge, v => Settings.Current.ColorEdge = v),
            ToggleRow(L.T("Garis tepi pakai warna Windows", "Edge uses the Windows color"), L.T("Garis tipis di tepi pulau memakai warna aksen yang kamu pilih di Windows.", "The thin edge around the island uses the accent color you picked in Windows."),
                () => Settings.Current.EdgeWindows, v => Settings.Current.EdgeWindows = v),
            ToggleRow(L.T("Cahaya sampul", "Album glow"), L.T("Cahaya lembut warna sampul lagu di belakang kontrol musik.", "A soft glow in the album art's color behind the music controls."),
                () => Settings.Current.AmbientArt, v => Settings.Current.AmbientArt = v),
            ToggleRow(L.T("Warna mengikuti sampul lagu", "Colors from album art"), L.T("Garis waktu dan cahaya di belakang sampul memakai warna dari sampul lagu.", "The timeline and the glow behind the cover use colors from the album art."),
                () => Settings.Current.AccentFromArt, v => Settings.Current.AccentFromArt = v),
            ToggleRow(L.T("Equalizer mengikuti irama", "Equalizer follows the beat"), L.T("Batang kecil di samping lagu bergerak sesuai keras-pelannya suara. Hanya tingkat suaranya yang dibaca.", "The little bars next to the song move with how loud the sound is. Only the level is read."),
                () => Settings.Current.EqFollowsSound, v => Settings.Current.EqFollowsSound = v)));
    }

    private void BuildFeatures(StackPanel p)
    {
        Header(p, L.T("Fitur", "Features"), L.T("Pilih apa saja yang boleh muncul di pulau.", "Choose what may appear on the island."));
        p.Children.Add(Section(L.T("Lagu", "Music")));
        p.Children.Add(Card(
            ToggleRow(L.T("Lirik lagu", "Song lyrics"), L.T("Lirik yang pas dengan lagu, dicari otomatis dari internet.", "Lyrics in time with the song, found online automatically."),
                () => Settings.Current.LyricsEnabled, v => Settings.Current.LyricsEnabled = v),
            ToggleRow(L.T("Ubah volume dengan roda mouse", "Scroll to change volume"), L.T("Putar roda mouse di atas pulau untuk menaikkan atau menurunkan volume. Tahan Ctrl untuk kecerahan, atau Shift untuk maju dan mundur 10 detik.", "Scroll over the island to turn the volume up or down. Hold Ctrl for brightness, or Shift to skip 10 seconds."),
                () => Settings.Current.WheelVolume, v => Settings.Current.WheelVolume = v),
            ToggleRow(L.T("Lirik karaoke", "Karaoke lyrics"), L.T("Baris lirik yang sedang dinyanyikan terisi warna dari kiri ke kanan.", "The line being sung fills with color from left to right."),
                () => Settings.Current.KaraokeLyrics, v => Settings.Current.KaraokeLyrics = v),
            ToggleRow(L.T("Garis lagu di pulau kecil", "Song progress on the small island"), L.T("Garis tipis di bawah pulau kecil menunjukkan seberapa jauh lagu sudah diputar.", "A thin line under the small island shows how far the song has played."),
                () => Settings.Current.CompactProgress, v => Settings.Current.CompactProgress = v),
            ToggleRow(L.T("Geser untuk ganti lagu", "Swipe to change songs"), L.T("Seret pulau ke kiri untuk lagu berikutnya, ke kanan untuk lagu sebelumnya. Bisa juga geser dua jari di touchpad.", "Drag the island left for the next song, right for the previous one. A two-finger swipe on a touchpad works too."),
                () => Settings.Current.SwipeTracks, v => Settings.Current.SwipeTracks = v)));

        p.Children.Add(Section(L.T("Cuaca", "Weather")));
        p.Children.Add(Card(
            ToggleRow(L.T("Cuaca di pulau", "Weather on the island"), L.T("Suhu dan ikon cuaca di samping jam saat tidak ada lagu.", "Temperature and a weather icon next to the clock when nothing is playing."),
                () => Settings.Current.WeatherEnabled, v => Settings.Current.WeatherEnabled = v),
            CityRow(),
            ChoiceRow(L.T("Satuan suhu", "Temperature unit"), L.T("Celsius atau Fahrenheit.", "Celsius or Fahrenheit."),
                new[] { ("c", "°C"), ("f", "°F") }, () => Settings.Current.WeatherUnit ?? "c", v => Settings.Current.WeatherUnit = v),
            ToggleRow(L.T("Peringatan hujan", "Rain alert"), L.T("Pulau memberi tahu kalau kemungkinan hujan tinggi dalam dua jam ke depan.", "The island tells you when rain is likely in the next two hours."),
                () => Settings.Current.RainAlert, v => Settings.Current.RainAlert = v),
            ToggleRow(L.T("Cuaca per jam", "Hourly forecast"), L.T("Lima jam ke depan tampil saat pulau terbuka.", "The next five hours show when the island is open."),
                () => Settings.Current.HourlyForecast, v => Settings.Current.HourlyForecast = v),
            ToggleRow(L.T("Rincian cuaca", "Weather details"), L.T("Terasa seperti, kelembapan, dan angin tampil di bawah cuaca saat pulau terbuka.", "Feels like, humidity, and wind show under the weather when the island is open."),
                () => Settings.Current.WeatherDetails, v => Settings.Current.WeatherDetails = v),
            ToggleRow(L.T("Matahari terbit dan terbenam", "Sunrise and sunset"), L.T("Jam matahari terbit dan terbenam di kotamu ikut tampil di rincian cuaca.", "Sunrise and sunset times for your city show in the weather details."),
                () => Settings.Current.SunTimes, v => Settings.Current.SunTimes = v),
            ToggleRow(L.T("Peringatan sinar UV", "UV alert"), L.T("Paling banyak sekali sehari, saat sinar matahari sedang sangat terik di kotamu.", "At most once a day, when the sun is very strong in your city."),
                () => Settings.Current.UvAlert, v => Settings.Current.UvAlert = v)));

        p.Children.Add(Section(L.T("Jadwal salat", "Prayer times")));
        p.Children.Add(Card(
            ToggleRow(L.T("Jadwal salat", "Prayer times"), L.T("Waktu salat berikutnya tampil saat pulau terbuka. Dihitung di komputermu dari kota cuaca, dengan cara hitung Kemenag.", "The next prayer time shows when the island is open. Worked out on your computer from the weather city, using the Kemenag method."),
                () => Settings.Current.PrayerTimes, v => Settings.Current.PrayerTimes = v),
            ToggleRow(L.T("Pengingat salat", "Prayer reminder"), L.T("Pulau memberi tahu 10 menit sebelumnya dan saat waktunya tiba.", "The island lets you know 10 minutes before and when it's time."),
                () => Settings.Current.PrayerReminder, v => Settings.Current.PrayerReminder = v),
            PrayerTodayRow()));

        p.Children.Add(Section(L.T("Pemberitahuan", "Notices")));
        var test = new Button { Content = L.T("Coba", "Try it") };
        test.Classes.Add("ghost");
        test.Click += (_, _) => OnTestNotice?.Invoke();
        p.Children.Add(Card(
            ChoiceRow(L.T("Lama pemberitahuan tampil", "How long notices stay"), L.T("Seberapa lama pemberitahuan kecil terlihat sebelum pulau mengecil lagi.", "How long a small notice stays before the island shrinks again."),
                new[] { ("short", L.T("Singkat", "Short")), ("normal", "Normal"), ("long", L.T("Lama", "Long")) },
                () => Settings.Current.NoticeLength ?? "normal", v => Settings.Current.NoticeLength = v),
            ChoiceRow(L.T("Baterai lemah", "Low battery"), L.T("Pulau memberi tahu saat baterai turun sampai angka ini.", "The island lets you know when the battery drops to this level."),
                new[] { ("10", "10%"), ("15", "15%"), ("20", "20%"), ("30", "30%") },
                () => Settings.Current.LowBattery.ToString(), v => Settings.Current.LowBattery = int.Parse(v)),
            Row(L.T("Riwayat pemberitahuan", "Notice history"), L.T("Pemberitahuan terakhir bisa dilihat lagi dengan Ctrl + Alt + H. Jumlahnya diatur di Lainnya. Hanya disimpan di memori sampai ByteIsland ditutup.", "Recent notices can be seen again with Ctrl + Alt + H. Set how many on the More page. Kept in memory only until ByteIsland closes."), Key("Ctrl + Alt + H")),
            Row(L.T("Coba pemberitahuan", "Try a notice"), L.T("Lihat seperti apa pemberitahuan tampil di pulau.", "See how a notice looks on the island."), test)).Gap());
        p.Children.Add(Card(
            ToggleRow(L.T("Volume, kecerahan, dan Caps Lock", "Volume, brightness, and Caps Lock"), L.T("Tampilkan perubahan saat kamu menekan tombolnya.", "Show the change when you press the key."),
                () => Settings.Current.VolumePopup, v => Settings.Current.VolumePopup = v),
            ToggleRow(L.T("Baterai", "Battery"), L.T("Saat pengisi daya dipasang atau dicabut, dan saat baterai lemah.", "When the charger is plugged in or out, and when the battery is low."),
                () => Settings.Current.BatteryNotice, v => Settings.Current.BatteryNotice = v),
            ToggleRow("Internet", L.T("Saat internet terputus atau tersambung lagi.", "When you go offline or come back online."),
                () => Settings.Current.InternetNotice, v => Settings.Current.InternetNotice = v),
            ToggleRow(L.T("Sapaan Hello dari HP", "Hello from your phone"), L.T("Pulau menyapa Hello saat HP-mu tersambung ke laptop lewat Bluetooth. Paling banyak sekali tiap 10 menit.", "The island says Hello when your phone connects to the laptop over Bluetooth. At most once every 10 minutes."),
                () => Settings.Current.PhoneHello, v => Settings.Current.PhoneHello = v),
            ToggleRow(L.T("Earphone dan Bluetooth", "Earphones and Bluetooth"), L.T("Nama perangkat tampil saat tersambung atau terputus.", "Shows the device name when it connects or disconnects."),
                () => Settings.Current.DeviceNotice, v => Settings.Current.DeviceNotice = v),
            ToggleRow(L.T("Flashdisk", "USB drives"), L.T("Saat flashdisk dicolok atau dicabut. Klik Buka untuk melihat isinya.", "When a USB drive is plugged in or removed. Click Open to see what's on it."),
                () => Settings.Current.DriveNotice, v => Settings.Current.DriveNotice = v),
            ToggleRow(L.T("Bahasa papan ketik", "Keyboard language"), L.T("Nama bahasa tampil saat kamu mengganti bahasa papan ketik, misalnya dengan Win + Spasi.", "Shows the language name when you switch keyboard language, for example with Win + Space."),
                () => Settings.Current.KeyboardNotice, v => Settings.Current.KeyboardNotice = v),
            ToggleRow(L.T("Penghemat baterai", "Battery saver"), L.T("Saat Penghemat baterai Windows menyala atau mati.", "When Windows Battery saver turns on or off."),
                () => Settings.Current.SaverNotice, v => Settings.Current.SaverNotice = v),
            ToggleRow(L.T("Penyimpanan hampir penuh", "Storage almost full"), L.T("Paling banyak sekali sehari, saat ruang kosong di drive C tinggal sedikit.", "At most once a day, when drive C is running out of free space."),
                () => Settings.Current.DiskNotice, v => Settings.Current.DiskNotice = v)));

        p.Children.Add(Section(L.T("File dan papan klip", "Files and clipboard")));
        p.Children.Add(Card(
            ToggleRow(L.T("Unduhan selesai", "Finished downloads"), L.T("Nama dan ukuran file tampil. Klik pulau untuk melihatnya di folder.", "Shows the file name and size. Click the island to see it in its folder."),
                () => Settings.Current.DownloadNotice, v => Settings.Current.DownloadNotice = v),
            ToggleRow(L.T("Unduhan yang sedang berjalan", "Downloads in progress"), L.T("Kecepatan dan ukuran unduhan tampil di pulau selama file masih diunduh.", "Speed and size show on the island while a file is still downloading."),
                () => Settings.Current.DownloadProgress, v => Settings.Current.DownloadProgress = v),
            ToggleRow(L.T("Tangkapan layar", "Screenshots"), L.T("Gambar kecilnya tampil di pulau. Klik untuk membukanya.", "A thumbnail shows on the island. Click to open it."),
                () => Settings.Current.ScreenshotNotice, v => Settings.Current.ScreenshotNotice = v),
            ToggleRow(L.T("Riwayat salinan", "Clipboard history"), L.T("Ctrl + Alt + V membuka teks terakhir yang kamu salin. Disimpan di memori saja dan hilang saat ByteIsland ditutup, kecuali Simpan riwayat salinan dinyalakan di Ekstra. Isi dari pengelola kata sandi tidak ikut.", "Ctrl + Alt + V opens the last texts you copied. Kept in memory only and gone when ByteIsland closes, unless Keep copy history is on in Extras. Password managers' content is skipped."),
                () => Settings.Current.ClipHistory, v => Settings.Current.ClipHistory = v),
            ChoiceRow(L.T("Jumlah salinan diingat", "Copies to remember"), L.T("Berapa banyak teks terakhir yang tampil di riwayat salinan.", "How many recent texts the clipboard history keeps."),
                new[] { ("6", "6"), ("8", "8"), ("10", "10") },
                () => Settings.Current.ClipCount.ToString(), v => Settings.Current.ClipCount = int.Parse(v)),
            ToggleRow(L.T("Teks dan file tersalin", "Copied text and files"), L.T("Hanya jumlah karakter atau file yang tampil, isinya tidak pernah dibaca ulang atau disimpan.", "Only the number of characters or files shows. The content is never read back or saved."),
                () => Settings.Current.ClipboardNotice, v => Settings.Current.ClipboardNotice = v),
            ToggleRow(L.T("Kilau di tepi pulau", "Edge glow"), L.T("Cahaya berputar sekali saat pengisi daya dipasang atau unduhan selesai.", "A light sweeps around once when you plug in or a download finishes."),
                () => Settings.Current.ChargingGlow, v => Settings.Current.ChargingGlow = v)));

        p.Children.Add(Section(L.T("Hitung mundur dan pemakaian komputer", "Countdown and computer use")));
        p.Children.Add(Card(
            CountdownRow(),
            ToggleRow(L.T("Pemakaian komputer", "Computer use"), L.T("Pemakaian prosesor (CPU), memori (RAM), dan kecepatan unduh internet tampil saat pulau terbuka tanpa lagu.", "Processor (CPU), memory (RAM), and download speed show when the island is open without music."),
                () => Settings.Current.ShowStats, v => Settings.Current.ShowStats = v)));

        p.Children.Add(Section(L.T("Catatan cepat", "Quick notes")));
        p.Children.Add(Card(
            ToggleRow(L.T("Catatan cepat", "Quick notes"), L.T("Ctrl + Alt + N membuka kotak catatan di pulau. Tulis, tekan Enter, dan catatan tersimpan di komputermu.", "Ctrl + Alt + N opens a note box on the island. Type, press Enter, and the note is saved on your computer."),
                () => Settings.Current.NotesEnabled, v => Settings.Current.NotesEnabled = v)));

        p.Children.Add(Section(L.T("Pengingat", "Reminders")));
        p.Children.Add(Card(
            ToggleRow(L.T("Sapaan pagi", "Morning greeting"), L.T("Saat pertama memakai komputer di pagi hari, pulau menyapa dengan cuaca hari ini.", "The first time you use the computer in the morning, the island greets you with today's weather."),
                () => Settings.Current.MorningGreeting, v => Settings.Current.MorningGreeting = v),
            ToggleRow(L.T("Tanda setiap jam", "Hourly chime"), L.T("Pulau berdenyut pelan dan menampilkan jam setiap pergantian jam.", "The island pulses softly and shows the time at the top of every hour."),
                () => Settings.Current.HourChime, v => Settings.Current.HourChime = v),
            ToggleRow(L.T("Pengingat peregangan", "Stretch reminder"), L.T("Setelah satu jam memakai komputer tanpa jeda, pulau mengajak berdiri dan meregangkan badan.", "After an hour at the computer without a pause, the island suggests you stand up and stretch."),
                () => Settings.Current.StretchReminder, v => Settings.Current.StretchReminder = v)).Gap());
        p.Children.Add(Card(
            ToggleRow(L.T("Istirahatkan mata", "Rest your eyes"), L.T("Tiap 20 menit di depan layar, pulau mengingatkan untuk melihat benda jauh selama 20 detik.", "Every 20 minutes at the screen, the island reminds you to look at something far away for 20 seconds."),
                () => Settings.Current.EyeReminder, v => Settings.Current.EyeReminder = v),
            ToggleRow(L.T("Minum air", "Drink water"), L.T("Pengingat minum tiap satu jam. Tidak muncul saat Jangan Ganggu atau saat kamu sedang tidak di depan komputer.", "A reminder to drink every hour. It stays quiet during Do Not Disturb or when you're away from the computer."),
                () => Settings.Current.WaterReminder, v => Settings.Current.WaterReminder = v)));

        p.Children.Add(Section(L.T("Rak file", "File shelf")));
        p.Children.Add(Card(
            ToggleRow(L.T("Rak file", "File shelf"), L.T("Seret file ke pulau untuk disimpan sebentar. File tidak dipindah atau disalin, ByteIsland hanya mengingat letaknya sampai ditutup.", "Drag files onto the island to keep them handy. Nothing is moved or copied, ByteIsland just remembers where they are until it closes."),
                () => Settings.Current.ShelfEnabled, v => Settings.Current.ShelfEnabled = v)));

        p.Children.Add(Section(L.T("Mode fokus", "Focus mode")));
        p.Children.Add(Card(
            ChoiceRow(L.T("Lama sesi", "Session length"), L.T("Fokus, lalu istirahat. Mulai dari tombol Fokus di pulau atau menu Timer.", "Focus, then a break. Start from the Focus button on the island or the Timer menu."),
                new[] { ("15", "15 + 3"), ("25", "25 + 5"), ("45", "45 + 10"), ("60", "60 + 10"), ("90", "90 + 15") },
                () => Settings.Current.FocusMinutes.ToString(),
                v => { Settings.Current.FocusMinutes = int.Parse(v); Settings.Current.BreakMinutes = v switch { "15" => 3, "25" => 5, "90" => 15, _ => 10 }; }),
            ToggleRow(L.T("Jangan Ganggu saat fokus", "Do Not Disturb while focusing"), L.T("Pemberitahuan kecil disembunyikan sampai sesi fokus selesai.", "Small notices stay hidden until the focus session ends."),
                () => Settings.Current.FocusDnd, v => Settings.Current.FocusDnd = v)));

        var focusLog = Card(FocusLogRow());
        focusLog.Margin = new Thickness(0, 10, 0, 0);
        p.Children.Add(focusLog);

        p.Children.Add(Section(L.T("Privasi dan timer", "Privacy and timer")));
        p.Children.Add(Card(
            ToggleRow(L.T("Tanda mikrofon dan kamera", "Microphone and camera dots"), L.T("Titik oranye untuk mikrofon dan titik hijau untuk kamera saat sedang dipakai.", "An orange dot for the microphone and a green dot for the camera while in use."),
                () => Settings.Current.PrivacyIndicator, v => Settings.Current.PrivacyIndicator = v),
            ToggleRow(L.T("Level suara mikrofon", "Microphone level"), L.T("Saat mikrofon dipakai, batang oranye kecil bergerak mengikuti suaramu. Hanya kerasnya suara yang dibaca, bukan isinya.", "While the mic is in use, small orange bars move with your voice. Only how loud it is gets read, never what you say."),
                () => Settings.Current.MicMeter, v => Settings.Current.MicMeter = v),
            ToggleRow(L.T("Tombol bisukan mikrofon", "Mic mute button"), L.T("Saat mikrofon dipakai, tombol bisukan muncul di pulau. Ctrl + Alt + M selalu bisa dipakai.", "While the mic is in use, a mute button shows on the island. Ctrl + Alt + M always works."),
                () => Settings.Current.MicControls, v => Settings.Current.MicControls = v),
            ChoiceRow(L.T("Timer kedua", "Second timer"), L.T("Lama tombol timer kedua. Bisa juga diubah dengan roda mouse di atas tombolnya.", "Length of the second timer button. You can also scroll over the button to change it."),
                new[] { ("10", L.T("10 mnt", "10 min")), ("15", L.T("15 mnt", "15 min")), ("30", L.T("30 mnt", "30 min")), ("60", L.T("60 mnt", "60 min")) },
                () => Settings.Current.Timer2Minutes.ToString(), v => Settings.Current.Timer2Minutes = int.Parse(v)),
            ToggleRow(L.T("Bunyi saat timer habis", "Timer sound"), L.T("Bunyi pendek ikut terdengar saat waktunya selesai.", "A short sound plays when time is up."),
                () => Settings.Current.TimerSound, v => Settings.Current.TimerSound = v)));

        p.Children.Add(Section(L.T("Sembunyikan untuk aplikasi tertentu", "Hide for certain apps")));
        p.Children.Add(Card(HideAppsRow()));
    }

    private bool _resetArmed;

    private void BuildAbout(StackPanel p)
    {
        var top = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 16, Margin = new Thickness(0, 4, 0, 4) };
        top.Children.Add(new Image { Source = new Avalonia.Media.Imaging.Bitmap(Avalonia.Platform.AssetLoader.Open(new Uri("avares://ByteIsland/Assets/icon.png"))), Width = 64, Height = 64 });
        var t = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = 3 };
        t.Children.Add(new TextBlock { Text = "ByteIsland", FontSize = 26, FontWeight = FontWeight.Bold });
        t.Children.Add(new TextBlock { Text = L.T("Versi " + Version + " untuk Windows 10 dan 11", "Version " + Version + " for Windows 10 and 11"), Classes = { "muted" }, FontSize = 13 });
        t.Children.Add(new TextBlock { Text = L.T("Dirilis " + ReleaseDate, "Released " + ReleaseDate), Classes = { "muted" }, FontSize = 12 });
        top.Children.Add(t);
        p.Children.Add(top);
        var mem = MemoryTidy.UsedMb();
        if (mem > 0)
            p.Children.Add(new TextBlock { Text = L.T($"ByteIsland sedang memakai sekitar {mem} MB memori.", $"ByteIsland is using about {mem} MB of memory."), Classes = { "muted" }, FontSize = 12.5, Margin = new Thickness(0, 0, 0, 4) });

        // Salin info untuk laporan masalah: versi, Windows, dan memori. Tanpa data pribadi.
        var copyInfo = new Button { Content = L.T("Salin info ByteIsland", "Copy ByteIsland info"), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 2, 0, 6) };
        copyInfo.Classes.Add("ghost");
        copyInfo.Click += async (_, _) =>
        {
            var info = $"ByteIsland {Version} ({ReleaseDate})\n{System.Runtime.InteropServices.RuntimeInformation.OSDescription}\n{System.Runtime.InteropServices.RuntimeInformation.OSArchitecture}, .NET {Environment.Version}\n" +
                       L.T($"Memori: {MemoryTidy.UsedMb()} MB, bahasa: {L.Resolve(Settings.Current.Language)}", $"Memory: {MemoryTidy.UsedMb()} MB, language: {L.Resolve(Settings.Current.Language)}");
            try { if (Clipboard != null) await Clipboard.SetTextAsync(info); copyInfo.Content = L.T("Tersalin", "Copied"); } catch { }
        };
        ToolTip.SetTip(copyInfo, L.T("Versi ByteIsland dan Windows, untuk ditempel saat melaporkan masalah.", "ByteIsland and Windows versions, to paste when reporting a problem."));
        p.Children.Add(copyInfo);

        p.Children.Add(Section(L.T("Pintasan", "Shortcuts")));
        p.Children.Add(Card(
            Row(L.T("Sembunyikan atau tampilkan", "Hide or show"), L.T("Bisa dipakai dari aplikasi apa pun.", "Works from any app."), Key("Ctrl + Alt + B")),
            Row(L.T("Bisukan mikrofon", "Mute microphone"), L.T("Berlaku untuk semua aplikasi, misalnya Zoom, Meet, dan Discord.", "Works for every app, like Zoom, Meet, and Discord."), Key("Ctrl + Alt + M")),
            Row(L.T("Riwayat salinan", "Clipboard history"), L.T("Teks terakhir yang disalin, kalau dinyalakan di Fitur.", "The last texts you copied, when turned on in Features."), Key("Ctrl + Alt + V")),
            Row(L.T("Mulai atau hentikan fokus", "Start or stop focus"), L.T("Sesi fokus langsung jalan tanpa membuka pulau.", "A focus session starts without opening the island."), Key("Ctrl + Alt + F")),
            Row(L.T("Catatan cepat", "Quick notes"), L.T("Tulis catatan singkat langsung di pulau.", "Write a short note right on the island."), Key("Ctrl + Alt + N")),
            Row(L.T("Pusat Kontrol", "Control Center"), L.T("Tombol cepat, volume, kecerahan, dan aplikasi favorit. Bisa juga dengan menahan pulau.", "Quick toggles, volume, brightness, and favorite apps. Holding the island works too."), Key("Ctrl + Alt + C")),
            Row(L.T("Buka pulau", "Open the island"), L.T("Pulau terbuka tanpa kursor, lalu menutup sendiri setelah beberapa detik.", "The island opens without the pointer, then closes by itself after a few seconds."), Key("Ctrl + Alt + Spasi")),
            Row(L.T("Ambil warna di layar", "Pick a color on screen"), L.T("Warna di bawah kursor disalin sebagai kode HEX.", "The color under the pointer is copied as a HEX code."), Key("Ctrl + Alt + P")),
            Row(L.T("Riwayat pemberitahuan", "Notice history"), L.T("Pemberitahuan terakhir, lengkap dengan jamnya. Yang punya tombol, misalnya unduhan, bisa diklik lagi.", "Your recent notices, with their times. Ones with a button, like downloads, can be clicked again."), Key("Ctrl + Alt + H")),
            Row(L.T("Hitung cepat", "Quick math"), L.T("Di catatan cepat, ketik = lalu hitungannya, misalnya =12*3+4, =akar 81, =20% dari 150000, atau =5 km ke mil. Tekan Enter untuk menyalin hasilnya.", "In quick notes, type = and then the sum, like =12*3+4, =sqrt 81, =20% of 150000, or =5 km to mi. Press Enter to copy the answer."), Key("Ctrl + Alt + N")),
            Row(L.T("Buka aplikasi musik", "Open the music app"), L.T("Klik dua kali pulau saat lagu diputar.", "Double-click the island while music plays."), Key(L.T("Klik dua kali", "Double-click"))),
            Row(L.T("Ubah lama timer", "Change the timer length"), L.T("Putar roda mouse di atas tombol timer pertama, dari 1 sampai 180 menit.", "Scroll over the first timer button, from 1 to 180 minutes."), Key(L.T("Roda mouse", "Mouse wheel"))),
            Row(L.T("Menu cepat", "Quick menu"), L.T("Lagu, timer, Jangan Ganggu, dan pengaturan dalam satu menu.", "Music, timer, Do Not Disturb, and settings in one menu."), Key(L.T("Klik kanan", "Right-click"))),
            Row(L.T("Putar atau jeda", "Play or pause"), L.T("Klik tengah di atas pulau, tanpa perlu membukanya. Tanpa lagu, klik tengah membuka catatan cepat.", "Middle-click the island, no need to open it. With no music, a middle-click opens quick notes."), Key(L.T("Klik tengah", "Middle-click"))),
            Row("Stopwatch", L.T("Mulai atau hentikan stopwatch dari mana saja.", "Start or stop the stopwatch from anywhere."), Key("Ctrl + Alt + S")),
            Row(L.T("Timer cepat", "Quick timer"), L.T("Mulai timer dengan lama yang terakhir kamu pakai.", "Start a timer with the length you used last."), Key("Ctrl + Alt + T")),
            Row(L.T("Kalender", "Calendar"), L.T("Kalender bulan ini dengan hari libur nasional dan hitung mundur.", "This month's calendar with public holidays and countdowns."), Key("Ctrl + Alt + K")),
            Row(L.T("Lagu hari ini", "Songs today"), L.T("Lagu yang kamu putar hari ini. Klik judul untuk menyalinnya.", "The songs you played today. Click a title to copy it."), Key("Ctrl + Alt + L")),
            Row(L.T("Maju atau mundur 10 detik", "Skip 10 seconds"), L.T("Tahan Shift lalu putar roda mouse di atas lagu.", "Hold Shift and scroll over a song."), Key("Shift + roda")),
            Row(L.T("Timer bernama", "Named timer"), L.T("Di catatan cepat, ketik !15 Masak mie untuk timer 15 menit dengan nama.", "In quick notes, type !15 Cook noodles for a 15-minute timer with a name."), Key("!15")),
            Row(L.T("Pengingat harian", "Daily reminder"), L.T("Ketik @tiap 08.00 lalu catatannya untuk diingatkan setiap hari.", "Type @daily 08:00 and the note to be reminded every day."), Key("@tiap")),
            Row(L.T("Hitung tanggal dan lainnya", "Dates and more"), L.T("=17 agustus, =30 hari lagi, =80 ke 100, =255 ke hex, =dadu, atau =koin.", "=17 august, =30 days, =80 to 100, =255 to hex, =dice, or =coin."), Key("=")),
            Row(L.T("Pengingat di catatan", "Reminder in notes"), L.T("Ketik @15 lalu catatannya untuk diingatkan 15 menit lagi, atau @14.30 untuk jam tertentu.", "Type @15 and the note to be reminded in 15 minutes, or @14.30 for a set time."), Key("@15")),
            Row(L.T("Simpan file di rak", "Keep a file on the shelf"), L.T("Seret file ke pulau, lalu seret keluar saat dibutuhkan.", "Drag a file onto the island, then drag it out when you need it."), Key(L.T("Seret", "Drag"))),
            Row(L.T("Ganti lagu", "Change songs"), L.T("Seret pulau ke kiri atau kanan saat lagu diputar.", "Drag the island left or right while music plays."), Key(L.T("Geser", "Swipe"))),
            Row(L.T("Ubah volume", "Change volume"), L.T("Putar roda mouse di atas pulau.", "Scroll over the island."), Key(L.T("Roda mouse", "Mouse wheel"))),
            Row(L.T("Lompat ke bagian lagu", "Jump in a song"), L.T("Klik atau seret garis waktu saat pulau terbuka.", "Click or drag the timeline while the island is open."), Key(L.T("Klik / seret", "Click / drag")))));

        p.Children.Add(Section("Data"));
        var open = new Button { Content = L.T("Buka folder", "Open folder") };
        open.Classes.Add("ghost");
        open.Click += (_, _) => OpenDataFolder();
        var reset = new Button { Content = L.T("Kembalikan", "Reset") };
        reset.Classes.Add("ghost");
        reset.Click += (_, _) =>
        {
            if (!_resetArmed) { _resetArmed = true; reset.Content = L.T("Klik lagi untuk yakin", "Click again to confirm"); return; }
            _resetArmed = false;
            var keep = Settings.Current.FirstRunDone;
            Settings.Reset();
            Settings.Current.FirstRunDone = keep;
            Settings.Save();
            reset.Content = L.T("Sudah dikembalikan", "Reset done");
        };
        var backup = new Button { Content = L.T("Cadangkan", "Back up") };
        backup.Classes.Add("ghost");
        backup.Click += async (_, _) => await BackupSettings(backup);
        var restore = new Button { Content = L.T("Pulihkan", "Restore") };
        restore.Classes.Add("ghost");
        restore.Click += async (_, _) => await RestoreSettings(restore);
        var br = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        br.Children.Add(backup);
        br.Children.Add(restore);
        p.Children.Add(Card(
            Row(L.T("Cadangkan pengaturan", "Back up settings"), L.T("Simpan semua pilihanmu ke satu file, lalu pulihkan di komputer lain atau setelah pasang ulang.", "Save all your choices to one file, then restore them on another computer or after a reinstall."), br),
            Row(L.T("Pengaturan dan catatan", "Settings and logs"), L.T("Tersimpan di folder ByteIsland di AppData milikmu.", "Saved in the ByteIsland folder in your AppData."), open),
            Row(L.T("Kembalikan pengaturan awal", "Reset settings"), L.T("Semua pilihan kembali seperti saat pertama dipasang.", "Every choice goes back to how it was at first."), reset)));

        p.Children.Add(new TextBlock
        {
            Classes = { "muted" }, Margin = new Thickness(4, 18, 0, 0),
            TextWrapping = TextWrapping.Wrap,
            Text = L.T("ByteIsland tidak mengirim data apa pun tentang kamu. Internet hanya dipakai untuk mencari lirik lagu yang sedang diputar, mengambil cuaca kota yang kamu pilih, dan memeriksa versi baru. Riwayat salinan hanya ada di memori komputermu.", "ByteIsland sends no data about you. It only goes online to find lyrics for the song that is playing, get the weather for the city you picked, and check for a new version. Clipboard history stays in your computer's memory only."),
        });
    }

    private static readonly (string id, string idName, string enName)[] Zones =
    {
        ("Asia/Jakarta", "Jakarta", "Jakarta"), ("Asia/Makassar", "Makassar", "Makassar"), ("Asia/Jayapura", "Jayapura", "Jayapura"),
        ("Asia/Singapore", "Singapura", "Singapore"), ("Asia/Kuala_Lumpur", "Kuala Lumpur", "Kuala Lumpur"),
        ("Asia/Tokyo", "Tokyo", "Tokyo"), ("Asia/Seoul", "Seoul", "Seoul"), ("Asia/Shanghai", "Beijing", "Beijing"),
        ("Asia/Kolkata", "New Delhi", "New Delhi"), ("Asia/Dubai", "Dubai", "Dubai"), ("Asia/Riyadh", "Mekkah", "Mecca"),
        ("Europe/London", "London", "London"), ("Europe/Amsterdam", "Amsterdam", "Amsterdam"), ("Europe/Paris", "Paris", "Paris"),
        ("Europe/Berlin", "Berlin", "Berlin"), ("America/New_York", "New York", "New York"), ("America/Chicago", "Chicago", "Chicago"),
        ("America/Los_Angeles", "Los Angeles", "Los Angeles"), ("Australia/Sydney", "Sydney", "Sydney"), ("Pacific/Auckland", "Auckland", "Auckland"),
    };

    /// <summary>Jam kedua: kota yang jamnya ikut tampil di samping tanggal.</summary>
    public Action? OnTestNotice { get; set; }

    private static readonly (string key, string id, string en, string hex)[] Accents =
    {
        ("auto", "Otomatis", "Auto", "#9AA3B2"), ("violet", "Ungu", "Violet", "#A78BFA"), ("blue", "Biru", "Blue", "#60A5FA"),
        ("green", "Hijau", "Green", "#4ADE80"), ("orange", "Jingga", "Orange", "#FB923C"), ("pink", "Merah muda", "Pink", "#F472B6"),
        ("red", "Merah", "Red", "#F87171"), ("yellow", "Kuning", "Yellow", "#FACC15"), ("teal", "Hijau toska", "Teal", "#2DD4BF"),
    };

    /// <summary>Warna aksen tetap untuk garis lagu dan cahaya, atau otomatis dari sampul lagu.</summary>
    private static Control AccentRow()
    {
        var sp = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
        var name = new TextBlock { FontSize = 13, FontWeight = FontWeight.SemiBold, Foreground = new SolidColorBrush(Color.Parse("#B69CFB")), MinWidth = 82, VerticalAlignment = VerticalAlignment.Center };
        var rings = new List<(string key, Border ring)>();
        void Refresh()
        {
            var cur = Settings.Current.Accent ?? "auto";
            foreach (var (k, r) in rings) r.BorderBrush = k == cur ? Brushes.White : Brushes.Transparent;
            foreach (var a in Accents) if (a.key == cur) name.Text = L.T(a.id, a.en);
        }
        foreach (var a in Accents)
        {
            var c = Color.Parse(a.hex);
            IBrush fill = a.key == "auto"
                ? new LinearGradientBrush
                {
                    StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative), EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
                    GradientStops = { new GradientStop(Color.Parse("#A78BFA"), 0), new GradientStop(Color.Parse("#4ADE80"), 0.5), new GradientStop(Color.Parse("#FB923C"), 1) },
                }
                : new SolidColorBrush(c);
            var dot = new Border { Width = 20, Height = 20, CornerRadius = new CornerRadius(10), Background = fill };
            var ring = new Border { Padding = new Thickness(2), CornerRadius = new CornerRadius(13), BorderThickness = new Thickness(2), Child = dot, Cursor = new Cursor(StandardCursorType.Hand) };
            ToolTip.SetTip(ring, L.T(a.id, a.en));
            Avalonia.Automation.AutomationProperties.SetName(ring, L.T(a.id, a.en));
            var key = a.key;
            ring.PointerPressed += (_, _) => { Settings.Current.Accent = key; Settings.Save(); Refresh(); };
            rings.Add((key, ring));
            sp.Children.Add(ring);
        }
        sp.Children.Add(name);
        Refresh();
        return Row(L.T("Warna aksen", "Accent color"), L.T("Warna garis lagu dan cahaya di pulau. Otomatis mengikuti sampul lagu.", "Color of the song line and glow on the island. Auto follows the album art."), sp);
    }

    /// <summary>Jadwal salat hari ini untuk kota cuaca, dihitung langsung di komputer.</summary>
    private static Control PrayerTodayRow()
    {
        var s = Settings.Current;
        string desc;
        if (string.IsNullOrEmpty(s.WeatherPlace))
            desc = L.T("Pilih kota di bagian Cuaca dulu, lalu jadwal hari ini tampil di sini.", "Pick a city under Weather first, then today's times show here.");
        else
        {
            var all = PrayerTimes.For(DateTime.Today, s.WeatherLat, s.WeatherLon);
            desc = string.Join("   ", all.Select(t => $"{PrayerTimes.Name(t.Key)} {t.At:HH.mm}"));
        }
        var t = new TextBlock { Text = desc, Classes = { "muted" }, TextWrapping = TextWrapping.Wrap };
        var sp = new StackPanel { Spacing = 3 };
        sp.Children.Add(new TextBlock { Text = L.T("Hari ini", "Today") + (string.IsNullOrEmpty(s.WeatherPlace) ? "" : " · " + s.WeatherPlace!.Split(',')[0]), FontSize = 14, FontWeight = FontWeight.SemiBold });
        sp.Children.Add(t);
        return sp;
    }

    /// <summary>Menit fokus 7 hari terakhir, sebagai batang kecil.</summary>
    private static Control FocusLogRow()
    {
        var log = Settings.Current.FocusLog ?? new();
        var days = Enumerable.Range(0, 7).Select(i => DateTime.Today.AddDays(i - 6)).ToList();
        var mins = days.Select(d => log.TryGetValue(d.ToString("yyyy-MM-dd"), out var m) ? m : 0).ToList();
        int max = Math.Max(25, mins.Max());
        var bars = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, VerticalAlignment = VerticalAlignment.Bottom };
        for (int i = 0; i < 7; i++)
        {
            double h = 4 + 34.0 * mins[i] / max;
            var col = new StackPanel { Spacing = 4, Width = 22 };
            var bar = new Border
            {
                Height = h, Width = 14, CornerRadius = new CornerRadius(4), HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Bottom,
                Background = new SolidColorBrush(Color.Parse(i == 6 ? "#A78BFA" : mins[i] > 0 ? "#6D5BD0" : "#2A2A33")),
            };
            ToolTip.SetTip(bar, L.T($"{mins[i]} menit", $"{mins[i]} min"));
            col.Children.Add(new Border { Height = 38, Child = bar });
            col.Children.Add(new TextBlock { Text = days[i].ToString("ddd", L.Culture)[..Math.Min(3, days[i].ToString("ddd", L.Culture).Length)], FontSize = 10.5, HorizontalAlignment = HorizontalAlignment.Center, Classes = { "muted" } });
            bars.Children.Add(col);
        }
        int total = mins.Sum();
        string desc = total == 0
            ? L.T("Belum ada sesi fokus minggu ini. Hasil tiap sesi yang selesai tercatat di sini.", "No focus sessions this week yet. Each finished session is counted here.")
            : L.T($"{total / 60} jam {total % 60} menit fokus dalam 7 hari terakhir.", $"{total / 60} h {total % 60} min of focus in the last 7 days.");
        return Row(L.T("Catatan fokus", "Focus log"), desc, bars);
    }

    /// <summary>Daftar nama aplikasi; pulau menghilang selama salah satunya ada di depan.</summary>
    private static Control HideAppsRow()
    {
        var root = new StackPanel { Spacing = 8 };
        var box = new TextBox
        {
            Watermark = L.T("Contoh: obs64, PowerPoint", "Example: obs64, PowerPoint"), MaxLength = 300,
            Text = string.Join(", ", Settings.Current.HideApps ?? new()),
        };
        Avalonia.Automation.AutomationProperties.SetName(box, L.T("Nama aplikasi", "App names"));
        void Save()
        {
            var list = (box.Text ?? "").Split(new[] { ',', ';', '\n' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                                       .Where(x => x.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).Take(20).ToList();
            Settings.Current.HideApps = list;
            Settings.Save();
        }
        box.LostFocus += (_, _) => Save();
        box.KeyDown += (_, e) => { if (e.Key == Avalonia.Input.Key.Enter) Save(); };
        root.Children.Add(new TextBlock { Text = L.T("Sembunyikan ByteIsland saat aplikasi ini dipakai", "Hide ByteIsland while these apps are in use"), FontSize = 14, FontWeight = FontWeight.SemiBold });
        root.Children.Add(new TextBlock { Classes = { "muted" }, TextWrapping = TextWrapping.Wrap,
            Text = L.T("Tulis nama aplikasinya, pisahkan dengan koma. Nama bisa dilihat di Task Manager, tab Detail, tanpa .exe. Cocok untuk presentasi atau rekam layar.", "Type the app names, separated by commas. You can find the name in Task Manager, Details tab, without .exe. Handy for presenting or screen recording.") });
        root.Children.Add(box);
        return root;
    }

    private static Control SecondClockRow()
    {
        var box = new ComboBox { Width = 170 };
        box.Items.Add(new ComboBoxItem { Content = L.T("Tidak ada", "None"), Tag = "" });
        int sel = 0;
        for (int i = 0; i < Zones.Length; i++)
        {
            var (id, idn, enn) = Zones[i];
            if (IslandView.FindZone(id) == null) continue;
            box.Items.Add(new ComboBoxItem { Content = L.T(idn, enn), Tag = id });
            if (id == Settings.Current.SecondZone) sel = box.Items.Count - 1;
        }
        box.SelectedIndex = sel;
        box.SelectionChanged += (_, _) =>
        {
            if (box.SelectedItem is not ComboBoxItem it) return;
            var id = it.Tag as string;
            Settings.Current.SecondZone = string.IsNullOrEmpty(id) ? null : id;
            Settings.Current.SecondZoneName = string.IsNullOrEmpty(id) ? null : it.Content as string;
            Settings.Save();
        };
        return Row(L.T("Jam kedua", "Second clock"), L.T("Jam kota lain tampil di bawah tanggal saat pulau terbuka.", "Another city's time shows under the date when the island is open."), box);
    }

    /// <summary>Jangan Ganggu otomatis setiap malam.</summary>
    private static Control DndScheduleRow()
    {
        ComboBox Hours(Func<int> get, Action<int> set)
        {
            var b = new ComboBox { MinWidth = 96 };
            for (int h = 0; h < 24; h++) b.Items.Add(new ComboBoxItem { Content = L.Hm(DateTime.Today.AddHours(h)), Tag = h });
            b.SelectedIndex = Math.Clamp(get(), 0, 23);
            b.SelectionChanged += (_, _) => { if (b.SelectedIndex >= 0) { set(b.SelectedIndex); Settings.Current.DndOffUntil = null; Settings.Save(); } };
            return b;
        }
        var root = new StackPanel { Spacing = 10 };
        root.Children.Add(ToggleRow(L.T("Jangan Ganggu terjadwal", "Scheduled Do Not Disturb"), L.T("Pemberitahuan kecil disembunyikan setiap hari pada jam yang kamu pilih, misalnya saat tidur.", "Small notices stay hidden every day during the hours you pick, for example while you sleep."),
            () => Settings.Current.DndSchedule, v => { Settings.Current.DndSchedule = v; Settings.Current.DndOffUntil = null; }));
        var hrs = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        hrs.Children.Add(new TextBlock { Text = L.T("Dari", "From"), Classes = { "muted" }, VerticalAlignment = VerticalAlignment.Center });
        hrs.Children.Add(Hours(() => Settings.Current.DndFrom, v => Settings.Current.DndFrom = v));
        hrs.Children.Add(new TextBlock { Text = L.T("sampai", "to"), Classes = { "muted" }, VerticalAlignment = VerticalAlignment.Center });
        hrs.Children.Add(Hours(() => Settings.Current.DndTo, v => Settings.Current.DndTo = v));
        root.Children.Add(hrs);
        return root;
    }

    private async System.Threading.Tasks.Task BackupSettings(Button b)
    {
        try
        {
            var file = await StorageProvider.SaveFilePickerAsync(new Avalonia.Platform.Storage.FilePickerSaveOptions
            {
                Title = L.T("Cadangkan pengaturan ByteIsland", "Back up ByteIsland settings"),
                SuggestedFileName = "byte-pengaturan.json",
                DefaultExtension = "json",
                FileTypeChoices = new[] { new Avalonia.Platform.Storage.FilePickerFileType("JSON") { Patterns = new[] { "*.json" } } },
            });
            if (file == null) return;
            await using var st = await file.OpenWriteAsync();
            await using var w = new System.IO.StreamWriter(st);
            await w.WriteAsync(Settings.Export());
            b.Content = L.T("Tersimpan", "Saved");
        }
        catch (Exception ex) { CrashLog.Write("Cadangan", ex); b.Content = L.T("Gagal menyimpan", "Couldn't save"); }
    }

    private async System.Threading.Tasks.Task RestoreSettings(Button b)
    {
        try
        {
            var files = await StorageProvider.OpenFilePickerAsync(new Avalonia.Platform.Storage.FilePickerOpenOptions
            {
                Title = L.T("Pulihkan pengaturan ByteIsland", "Restore ByteIsland settings"),
                AllowMultiple = false,
                FileTypeFilter = new[] { new Avalonia.Platform.Storage.FilePickerFileType("JSON") { Patterns = new[] { "*.json" } } },
            });
            if (files.Count == 0) return;
            await using var st = await files[0].OpenReadAsync();
            using var r = new System.IO.StreamReader(st);
            var text = await r.ReadToEndAsync();
            if (text.Length > 200_000 || !Settings.Import(text)) { b.Content = L.T("File tidak cocok", "Not a ByteIsland file"); return; }
            b.Content = L.T("Sudah dipulihkan", "Restored");
            Go("about");
        }
        catch (Exception ex) { CrashLog.Write("Pulihkan", ex); b.Content = L.T("Gagal membuka", "Couldn't open"); }
    }

    // ================= Bagian kecil =================

    private static void Header(StackPanel p, string title, string sub)
    {
        p.Children.Add(new TextBlock { Text = title, Classes = { "h1" } });
        p.Children.Add(new TextBlock { Text = sub, Classes = { "muted" }, FontSize = 13.5, Margin = new Thickness(0, 4, 0, 0) });
    }

    /// <summary>Hitung mundur: nama acara dan tanggalnya.</summary>
    private static Control CountdownRow()
    {
        var root = new StackPanel { Spacing = 10 };
        var desc = new TextBlock { Classes = { "muted" }, TextWrapping = TextWrapping.Wrap };
        void ShowCurrent() => desc.Text = Settings.Current.CountdownActive
            ? L.T("Sekarang: ", "Now: ") + Settings.Current.CountdownName + ", " + Settings.Current.CountdownDate!.Value.ToString(L.En ? "MMMM d, yyyy" : "d MMMM yyyy", L.Culture)
            : L.T("Misalnya libur, ulang tahun, atau ujian. Tampil saat pulau terbuka tanpa lagu.", "For example a holiday, a birthday or an exam. Shows when the island is open without music.");
        ShowCurrent();
        var title = new TextBlock { Text = L.T("Hitung mundur", "Countdown"), FontSize = 14, FontWeight = FontWeight.SemiBold };
        var t = new StackPanel { Spacing = 3 };
        t.Children.Add(title);
        t.Children.Add(desc);
        root.Children.Add(t);

        var name = new TextBox { Width = 180, Watermark = L.T("Nama acara", "Event name"), MaxLength = 40, Text = Settings.Current.CountdownName ?? "" };
        var date = new CalendarDatePicker
        {
            Width = 150, SelectedDate = Settings.Current.CountdownDate, DisplayDateStart = DateTime.Today,
            Watermark = L.T("Tanggal", "Date"), CornerRadius = new CornerRadius(10),
        };
        var save = new Button { Content = L.T("Simpan", "Save") };
        save.Classes.Add("ghost");
        var clear = new Button { Content = L.T("Hapus", "Remove") };
        clear.Classes.Add("ghost");
        save.Click += (_, _) =>
        {
            var n = (name.Text ?? "").Trim();
            if (n.Length == 0 || date.SelectedDate is not { } d) { desc.Text = L.T("Isi nama acara dan pilih tanggalnya dulu.", "Type a name and pick a date first."); return; }
            Settings.Current.CountdownName = n;
            Settings.Current.CountdownDate = d.Date;
            Settings.Save();
            ShowCurrent();
        };
        clear.Click += (_, _) =>
        {
            Settings.Current.CountdownName = null;
            Settings.Current.CountdownDate = null;
            Settings.Save();
            name.Text = "";
            date.SelectedDate = null;
            ShowCurrent();
        };
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        row.Children.Add(name);
        row.Children.Add(date);
        row.Children.Add(save);
        row.Children.Add(clear);
        root.Children.Add(row);
        return root;
    }

    /// <summary>Pilih kota untuk cuaca: ketik namanya, tekan Cari, lalu klik salah satu hasil.</summary>
    private static Control CityRow()
    {
        var root = new StackPanel { Spacing = 10 };
        var desc = new TextBlock { Classes = { "muted" }, TextWrapping = TextWrapping.Wrap };
        void ShowCurrent() => desc.Text = string.IsNullOrEmpty(Settings.Current.WeatherPlace)
            ? L.T("Belum dipilih. Cuaca tampil setelah kamu memilih kota.", "Not set yet. Weather shows once you pick a city.")
            : L.T("Sekarang: ", "Now: ") + Settings.Current.WeatherPlace;
        ShowCurrent();

        var box = new TextBox { Width = 190, Watermark = L.T("Nama kota", "City name"), MaxLength = 60 };
        var go = new Button { Content = L.T("Cari", "Search") };
        go.Classes.Add("ghost");
        var right = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        right.Children.Add(box);
        right.Children.Add(go);
        var title = new TextBlock { Text = L.T("Kota", "City"), FontSize = 14, FontWeight = FontWeight.SemiBold };
        var g = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        var t = new StackPanel { Spacing = 3, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 16, 0) };
        t.Children.Add(title);
        t.Children.Add(desc);
        g.Children.Add(t);
        right.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(right, 1);
        g.Children.Add(right);
        root.Children.Add(g);

        var results = new WrapPanel { Orientation = Orientation.Horizontal };
        root.Children.Add(results);

        async void Search()
        {
            var q = box.Text ?? "";
            if (q.Trim().Length < 2) return;
            go.IsEnabled = false;
            results.Children.Clear();
            results.Children.Add(new TextBlock { Text = L.T("Mencari…", "Searching…"), Classes = { "muted" } });
            var found = await WeatherService.SearchAsync(q, L.En);
            go.IsEnabled = true;
            results.Children.Clear();
            if (found == null) { results.Children.Add(new TextBlock { Text = L.T("Tidak bisa tersambung. Periksa internet, lalu coba lagi.", "Couldn't connect. Check the internet and try again."), Classes = { "muted" } }); return; }
            if (found.Count == 0) { results.Children.Add(new TextBlock { Text = L.T("Kota tidak ditemukan. Coba tulis dengan cara lain.", "No city found. Try another spelling."), Classes = { "muted" } }); return; }
            foreach (var pl in found)
            {
                var b = new Button { Content = pl.Name, Margin = new Thickness(0, 0, 8, 8) };
                b.Classes.Add("ghost");
                var place = pl;
                b.Click += (_, _) =>
                {
                    Settings.Current.WeatherPlace = place.Name;
                    Settings.Current.WeatherLat = place.Lat;
                    Settings.Current.WeatherLon = place.Lon;
                    Settings.Current.WeatherEnabled = true;
                    Settings.Save();
                    results.Children.Clear();
                    box.Text = "";
                    ShowCurrent();
                };
                results.Children.Add(b);
            }
        }
        go.Click += (_, _) => Search();
        box.KeyDown += (_, e) => { if (e.Key == Avalonia.Input.Key.Enter) { e.Handled = true; Search(); } };
        return root;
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
        t.Children.Add(new TextBlock { Text = title, FontSize = 14, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap });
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

    /// <summary>Pilihan warna pulau: lingkaran warna yang bisa diklik.</summary>
    private static Control SwatchRow()
    {
        var items = new[]
        {
            ("black", L.T("Hitam", "Black")), ("graphite", L.T("Grafit", "Graphite")),
            ("midnight", L.T("Biru malam", "Midnight")), ("plum", L.T("Ungu tua", "Plum")),
            ("forest", L.T("Hijau hutan", "Forest")), ("wine", L.T("Merah anggur", "Wine")),
        };
        var sp = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, VerticalAlignment = VerticalAlignment.Center };
        var name = new TextBlock { FontSize = 13, FontWeight = FontWeight.SemiBold, Foreground = new SolidColorBrush(Color.Parse("#B69CFB")), MinWidth = 78, VerticalAlignment = VerticalAlignment.Center };
        var rings = new List<(string key, Border ring)>();
        void Refresh()
        {
            string cur = Settings.Current.IslandColor ?? "black";
            foreach (var (k, r) in rings)
                r.BorderBrush = new SolidColorBrush(k == cur ? Color.Parse("#B69CFB") : Color.FromArgb(0, 0, 0, 0));
            name.Text = Array.Find(items, i => i.Item1 == cur).Item2 ?? items[0].Item2;
        }
        foreach (var (key, label) in items)
        {
            var dot = new Border
            {
                Width = 24, Height = 24, CornerRadius = new CornerRadius(12),
                Background = new SolidColorBrush(PillSurface.FillFor(key)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(120, 255, 255, 255)), BorderThickness = new Thickness(1),
            };
            var ring = new Border
            {
                Width = 32, Height = 32, CornerRadius = new CornerRadius(16), BorderThickness = new Thickness(2),
                Padding = new Thickness(2), Child = dot, Background = Brushes.Transparent, Cursor = new Cursor(StandardCursorType.Hand),
            };
            ToolTip.SetTip(ring, label);
            var k = key;
            ring.PointerPressed += (_, _) =>
            {
                if (Settings.Current.IslandColor == k && Settings.Current.Theme == "none") return;
                Settings.Current.IslandColor = k;
                Settings.Current.Theme = "none";   // warna yang dipilih langsung terlihat, gaya pulau dimatikan
                Settings.Save();
                Refresh();
            };
            rings.Add((key, ring));
            sp.Children.Add(ring);
        }
        sp.Children.Add(name);
        Refresh();
        return Row(L.T("Warna pulau", "Island color"), L.T("Hitam paling mirip aslinya. Memilih warna di sini mematikan gaya pulau dari halaman Ekstra.", "Black looks most like the original. Picking a color here turns off the island style from Extras."), sp);
    }

    /// <summary>Pilihan bahasa tampilan. Berlaku langsung untuk pulau, menu tray, dan jendela ini.</summary>
    private static Control LanguageRow() =>
        ChoiceRow(L.T("Bahasa", "Language"), L.T("Otomatis mengikuti bahasa Windows.", "Auto matches your Windows language."),
            new[] { ("auto", L.T("Otomatis", "Auto")), ("id", "Indonesia"), ("en", "English") },
            () => Settings.Current.Language ?? "auto", v => Settings.Current.Language = v);

    private static Control Key(string text) => new Border
    {
        Background = new SolidColorBrush(Color.Parse("#2A2A33")),
        BorderBrush = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)),
        BorderThickness = new Thickness(0, 0, 0, 2),
        CornerRadius = new CornerRadius(7),
        Padding = new Thickness(10, 5),
        Child = new TextBlock { Text = Services.Hotkey.Fix(text), FontSize = 12.5, FontWeight = FontWeight.SemiBold },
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
            Background = new SolidColorBrush(PillSurface.FillFor(Settings.Current.IslandColor)), CornerRadius = new CornerRadius(24), Height = 48, Width = 280,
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
        txt.Children.Add(new TextBlock { Text = L.T("Senja di Dermaga", "Harbor Sunset"), FontSize = 12.5, FontWeight = FontWeight.SemiBold, Foreground = Brushes.White });
        txt.Children.Add(new TextBlock { Text = L.T("Lagu contoh", "Sample song"), FontSize = 11, Foreground = new SolidColorBrush(Color.FromArgb(150, 255, 255, 255)) });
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

internal static class CardExt
{
    /// <summary>Jarak di bawah kartu, untuk dua kartu yang bertumpuk dalam satu bagian.</summary>
    public static Avalonia.Controls.Border Gap(this Avalonia.Controls.Border b) { b.Margin = new Avalonia.Thickness(0, 0, 0, 10); return b; }
}
