using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Input;
using Avalonia.VisualTree;
using Avalonia.Platform.Storage;
using ByteIsland.Services;

namespace ByteIsland;

// Halaman "Studio" (Byte 6.0): semua pengaturan tampilan pulau dengan pratinjau langsung.
public partial class SettingsWindow
{
    public static readonly (string key, Func<string> label)[] ThemeList =
    {
        ("none", () => L.T("Klasik", "Classic")), ("minimal", () => L.T("Hitam minimal", "Minimal black")), ("glass", () => L.T("Kaca", "Glass")),
        ("neon", () => "Neon"), ("cyberpunk", () => "Cyberpunk"), ("amoled", () => "AMOLED"),
        ("pastel", () => "Pastel"), ("mono", () => "Mono"), ("dusk", () => L.T("Senja", "Dusk")), ("ocean", () => L.T("Laut", "Ocean")),
        ("custom", () => L.T("Kustom", "Custom")),
    };

    private Action? _studioRefresh;

    private void BuildStudio(StackPanel p)
    {
        Header(p, "Studio", L.T("Gaya, warna, kilau, dan bentuk pulau. Semua perubahan langsung terlihat di pratinjau dan di pulau.",
                                "Style, colors, sheen, and shape of the island. Every change shows right away in the preview and on the island."));
        var s = Settings.Current;

        // ---------------- Pratinjau ----------------
        var prev = StudioPreview(out var refreshPreview);
        p.Children.Add(prev);

        // ---------------- Gaya ----------------
        p.Children.Add(Section(L.T("Gaya pulau", "Island style")));
        var gallery = new WrapPanel { Orientation = Orientation.Horizontal };
        var tiles = new List<(string key, Border ring)>();
        void MarkTiles() { foreach (var (k, r) in tiles) r.BorderBrush = new SolidColorBrush(k == s.Theme ? Color.Parse("#B69CFB") : Color.FromArgb(0, 0, 0, 0)); }
        foreach (var (key, label) in ThemeList)
        {
            var ps = new PillSurface { Width = 116, Height = 34, IsHitTestVisible = false };
            ps.SetShape(new Rect(8, 6, 100, 24), 12);
            ps.SetLook(key == "none" ? PillSurface.FillFor(s.IslandColor) : Colors.Black, null, key);
            var box = new StackPanel { Spacing = 4, Children = { ps, new TextBlock { Text = label(), FontSize = 12, HorizontalAlignment = HorizontalAlignment.Center } } };
            var ring = new Border
            {
                Child = box, Padding = new Thickness(6, 6, 6, 8), Margin = new Thickness(0, 0, 8, 8), CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(2),
                Background = new LinearGradientBrush
                {
                    StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative), EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
                    GradientStops = { new GradientStop(Color.Parse("#2A3350"), 0), new GradientStop(Color.Parse("#3B2A48"), 1) },
                },
                Cursor = new Cursor(StandardCursorType.Hand),
            };
            Avalonia.Automation.AutomationProperties.SetName(ring, label());
            ToolTip.SetTip(ring, label());
            var k = key;
            ring.PointerPressed += (_, _) => { s.Theme = k; Settings.Save(); MarkTiles(); refreshPreview(); _studioRefresh?.Invoke(); };
            tiles.Add((key, ring));
            gallery.Children.Add(ring);
        }
        MarkTiles();
        var galleryCard = Card(gallery);
        p.Children.Add(galleryCard);

        // ---------------- Warna kustom ----------------
        var customCard = Card(
            HexRow(L.T("Warna atas", "Top color"), L.T("Warna isi pulau di kiri atas.", "The island's fill at the top left."), () => s.CustomA, v => s.CustomA = v, refreshPreview),
            HexRow(L.T("Warna bawah", "Bottom color"), L.T("Warna isi pulau di kanan bawah.", "The island's fill at the bottom right."), () => s.CustomB, v => s.CustomB = v, refreshPreview),
            HexRow(L.T("Warna tepi", "Edge color"), L.T("Garis tipis di sekeliling pulau.", "The thin line around the island."), () => s.CustomEdge, v => s.CustomEdge = v, refreshPreview));
        customCard.IsVisible = s.Theme == "custom";
        p.Children.Add(customCard);
        _studioRefresh = () => customCard.IsVisible = s.Theme == "custom";

        // ---------------- Kaca ----------------
        p.Children.Add(Section(L.T("Kaca dan cahaya", "Glass and light")));
        p.Children.Add(Card(
            SliderRow(L.T("Kepekatan pulau", "Island opacity"), L.T("Di bawah 100%, desktop terlihat samar di balik pulau. Tulisan dan ikon tetap pekat.", "Below 100%, the desktop shows faintly behind the island. Text and icons stay solid."),
                60, 100, 2, () => s.IslandOpacity, v => { s.IslandOpacity = (int)v; refreshPreview(); }, v => $"{v:0}%"),
            ToggleRow(L.T("Kilau kaca", "Glass sheen"), L.T("Pantulan cahaya lembut di bagian atas pulau, di semua gaya. Gaya Kaca selalu memakainya.", "A soft reflection along the top of the island, in every style. The Glass style always has it."),
                () => s.GlassSheen, v => { s.GlassSheen = v; refreshPreview(); }),
            ToggleRow(L.T("Bayangan", "Shadow"), L.T("Bayangan lembut di bawah pulau, supaya terlihat di latar gelap maupun terang. AMOLED tidak memakai bayangan.", "A soft shadow under the island, so it stands out on dark and light backgrounds. AMOLED has no shadow."),
                () => s.IslandShadow, v => { s.IslandShadow = v; refreshPreview(); })));

        // ---------------- Bentuk ----------------
        p.Children.Add(Section(L.T("Bentuk", "Shape")));
        p.Children.Add(Card(
            ChoiceRow(L.T("Sudut", "Corners"), L.T("Bulat seperti iPhone, atau sedikit lebih kotak saat pulau terbuka.", "Round like an iPhone, or a little squarer when the island is open."),
                new[] { ("round", L.T("Bulat", "Round")), ("soft", L.T("Lembut", "Soft")) },
                () => s.Corner, v => { s.Corner = v; refreshPreview(); }),
            ChoiceRow(L.T("Lebar pulau kecil", "Small island width"), L.T("Seberapa lebar pulau saat diam.", "How wide the island is when idle."),
                new[] { ("narrow", L.T("Sempit", "Narrow")), ("normal", "Normal"), ("wide", L.T("Lebar", "Wide")) },
                () => s.CompactWidth, v => s.CompactWidth = v),
            ToggleRow(L.T("Gelembung aktivitas", "Activity bubble"), L.T("Saat ada aktivitas kedua (misalnya timer sambil ada lirik, atau pengatur waktu tidur), gelembung kecil muncul di kanan pulau. Klik untuk melihat semua aktivitas.", "When a second activity runs (like a timer with lyrics showing, or a sleep timer), a small bubble shows to the right of the island. Click it to see every activity."),
                () => s.ActivityBubble, v => { s.ActivityBubble = v; refreshPreview(); })));

        // ---------------- Gaya malam ----------------
        p.Children.Add(Section(L.T("Gaya malam", "Night style")));
        var nightItems = ThemeList.Where(t => t.key != "custom" || true).Select(t => (t.key, t.label())).ToArray();
        p.Children.Add(Card(
            ToggleRow(L.T("Ganti gaya di malam hari", "Switch style at night"), L.T("Pulau memakai gaya lain di malam hari, lalu kembali di pagi hari.", "The island uses another style at night, then switches back in the morning."),
                () => s.AutoTheme, v => s.AutoTheme = v),
            ComboRow(L.T("Gaya malam", "Night style"), L.T("Gaya yang dipakai di malam hari.", "The style used at night."), nightItems, () => s.NightTheme, v => s.NightTheme = v),
            ComboRow(L.T("Malam mulai", "Night starts"), L.T("Jam mulai gaya malam.", "When the night style starts."),
                Enumerable.Range(16, 8).Select(h => (h.ToString(), $"{h:00}.00")).ToArray(), () => s.NightFrom.ToString(), v => s.NightFrom = int.Parse(v)),
            ComboRow(L.T("Pagi mulai", "Morning starts"), L.T("Jam kembali ke gaya biasa.", "When the usual style comes back."),
                Enumerable.Range(4, 6).Select(h => (h.ToString(), $"{h:00}.00")).ToArray(), () => s.NightTo.ToString(), v => s.NightTo = int.Parse(v))));

        // ---------------- Preset dan berbagi ----------------
        p.Children.Add(Section(L.T("Preset", "Presets")));
        var presets = new WrapPanel();
        foreach (var (name, apply) in Presets())
        {
            var b = new Button { Content = name, Margin = new Thickness(0, 0, 8, 8) };
            b.Classes.Add("ghost");
            b.Click += (_, _) => { apply(s); Settings.Save(); ShowPage("studio"); };
            presets.Children.Add(b);
        }
        p.Children.Add(Card(Row(L.T("Sekali klik", "One click"), L.T("Ganti beberapa pengaturan tampilan sekaligus. Bisa diubah lagi setelahnya.", "Change several look settings at once. You can still adjust them afterwards."), new Border()), presets));

        var exp = new Button { Content = L.T("Ekspor gaya", "Export style") };
        exp.Classes.Add("ghost");
        exp.Click += async (_, _) => await ExportStyle(exp);
        var imp = new Button { Content = L.T("Impor gaya", "Import style") };
        imp.Classes.Add("ghost");
        imp.Click += async (_, _) => await ImportStyle(imp);
        var reset = new Button { Content = L.T("Atur ulang", "Reset") };
        reset.Classes.Add("ghost");
        reset.Click += (_, _) => { ApplyStyleJson(DefaultStyle()); Settings.Save(); ShowPage("studio"); };
        p.Children.Add(Card(
            Row(L.T("Bagikan gaya", "Share a style"), L.T("Simpan gaya pulau ke file kecil, atau pakai file gaya dari orang lain. Hanya pengaturan tampilan yang ikut.", "Save the island style to a small file, or use a style file from someone else. Only look settings are included."),
                new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { exp, imp } }),
            Row(L.T("Kembalikan tampilan awal", "Restore the default look"), L.T("Gaya, warna, kepekatan, kilau, sudut, dan lebar kembali seperti semula.", "Style, colors, opacity, sheen, corners, and width go back to the defaults."), reset)));
    }

    // ---------------- Pratinjau langsung ----------------
    private Control StudioPreview(out Action refresh)
    {
        var canvas = new Canvas { Width = 560, Height = 170, ClipToBounds = true };
        var bg = new Border
        {
            CornerRadius = new CornerRadius(14), ClipToBounds = true, Margin = new Thickness(0, 14, 0, 4), HorizontalAlignment = HorizontalAlignment.Stretch,
            Background = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative), EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
                GradientStops = { new GradientStop(Color.Parse("#5B7FD6"), 0), new GradientStop(Color.Parse("#B98AD9"), 0.55), new GradientStop(Color.Parse("#F2B48C"), 1) },
            },
            Child = new Viewbox { Stretch = Stretch.Uniform, MaxHeight = 200, Child = canvas },
        };
        var small = new PillSurface { Width = 560, Height = 60 };
        var big = new PillSurface { Width = 560, Height = 120 };
        var bubble = new BubbleView { Width = 560, Height = 60 };
        Canvas.SetTop(small, 10); Canvas.SetTop(bubble, 10); Canvas.SetTop(big, 58);
        canvas.Children.Add(small); canvas.Children.Add(bubble); canvas.Children.Add(big);
        var clock = new TextBlock { Text = L.Hm(DateTime.Now), FontSize = 14, FontWeight = FontWeight.SemiBold, Foreground = Brushes.White };
        var title = new TextBlock { Text = L.T("Senja di Pelabuhan", "Harbor at Dusk"), FontSize = 15, FontWeight = FontWeight.SemiBold, Foreground = Brushes.White };
        var artist = new TextBlock { Text = L.T("Orkes Angin Selatan", "South Wind Orchestra"), FontSize = 12.5, Foreground = new SolidColorBrush(Color.FromArgb(160, 255, 255, 255)) };
        var art = new Border { Width = 52, Height = 52, CornerRadius = new CornerRadius(12), Background = new LinearGradientBrush { StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative), EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative), GradientStops = { new GradientStop(Color.Parse("#F28C6B"), 0), new GradientStop(Color.Parse("#7A4BC2"), 1) } } };
        var bar = new Border { Height = 4, Width = 200, CornerRadius = new CornerRadius(2), Background = new SolidColorBrush(Color.FromArgb(50, 255, 255, 255)), Child = new Border { Width = 86, HorizontalAlignment = HorizontalAlignment.Left, CornerRadius = new CornerRadius(2), Background = new SolidColorBrush(Color.FromRgb(242, 180, 140)) } };
        canvas.Children.Add(clock); canvas.Children.Add(title); canvas.Children.Add(artist); canvas.Children.Add(art); canvas.Children.Add(bar);
        refresh = () =>
        {
            var st = Settings.Current;
            var theme = st.Theme;
            double op = PillSurface.FillOpacity; bool sh = PillSurface.Sheen, shadow = PillSurface.Shadow; var cust = PillSurface.Custom;
            PillSurface.FillOpacity = st.IslandOpacity / 100.0; PillSurface.Sheen = st.GlassSheen; PillSurface.Shadow = st.IslandShadow;
            PillSurface.Custom = (IslandView.HexOr(st.CustomA, cust.a), IslandView.HexOr(st.CustomB, cust.b), IslandView.HexOr(st.CustomEdge, cust.edge));
            double cw = 150 + st.CompactWidth switch { "narrow" => -12, "wide" => 28, _ => 0 };
            bool bub = st.ActivityBubble;
            double total = cw + (bub ? 7 + 34 : 0);
            double x0 = (560 - total) / 2;
            small.SetShape(new Rect(x0, 0, cw, 34), 17);
            small.SetBubble(bub ? new Rect(x0 + cw + 7, 0, 34, 34) : default);
            bubble.Area = bub ? new Rect(x0 + cw + 7, 0, 34, 34) : default;
            bubble.Set("M12.5,2 A10,10 0 1 0 22,13.2 A7.6,7.6 0 0 1 12.5,2 Z", true, Color.FromRgb(167, 139, 250), 0.35, null);
            double bigR = st.Corner == "soft" ? 18 : 34;
            big.SetShape(new Rect(100, 20, 360, 92), bigR);
            var fill = PillSurface.FillFor(st.IslandColor);
            small.SetLook(fill, null, theme);
            big.SetLook(fill, null, theme);
            PillSurface.FillOpacity = op; PillSurface.Sheen = sh; PillSurface.Shadow = shadow; PillSurface.Custom = cust;
            Canvas.SetLeft(clock, x0 + cw / 2 - 20); Canvas.SetTop(clock, 17);
            Canvas.SetLeft(art, 120); Canvas.SetTop(art, 98);
            Canvas.SetLeft(title, 188); Canvas.SetTop(title, 100);
            Canvas.SetLeft(artist, 188); Canvas.SetTop(artist, 122);
            Canvas.SetLeft(bar, 188); Canvas.SetTop(bar, 146);
        };
        refresh();
        return bg;
    }

    private static Control HexRow(string title, string desc, Func<string> get, Action<string> set, Action refresh)
    {
        var dot = new Border { Width = 22, Height = 22, CornerRadius = new CornerRadius(11), BorderBrush = new SolidColorBrush(Color.FromArgb(120, 255, 255, 255)), BorderThickness = new Thickness(1) };
        var tb = new TextBox { Text = get(), Width = 100, MaxLength = 7, VerticalAlignment = VerticalAlignment.Center };
        void Paint() => dot.Background = new SolidColorBrush(IslandView.HexOr(tb.Text, Colors.Black));
        Paint();
        tb.TextChanged += (_, _) =>
        {
            var t = (tb.Text ?? "").Trim();
            if (!t.StartsWith('#')) t = "#" + t;
            if (t.Length != 7 || !Color.TryParse(t, out _)) return;
            set(t.ToUpperInvariant());
            Paint();
            Settings.SaveSoon();
            refresh();
        };
        Avalonia.Automation.AutomationProperties.SetName(tb, title);
        return Row(title, desc, new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { dot, tb } });
    }

    private static Control SliderRow(string title, string desc, double min, double max, double step, Func<double> get, Action<double> set, Func<double, string> fmt)
    {
        var label = new TextBlock { FontSize = 13, FontWeight = FontWeight.SemiBold, Foreground = new SolidColorBrush(Color.Parse("#B69CFB")), MinWidth = 44, TextAlignment = TextAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
        var slider = new Slider { Minimum = min, Maximum = max, Value = get(), Width = 200, TickFrequency = step, IsSnapToTickEnabled = true, VerticalAlignment = VerticalAlignment.Center };
        label.Text = fmt(slider.Value);
        slider.PropertyChanged += (_, e) =>
        {
            if (e.Property != RangeBase.ValueProperty) return;
            label.Text = fmt(slider.Value);
            set(slider.Value);
            Settings.SaveSoon();
        };
        Avalonia.Automation.AutomationProperties.SetName(slider, title);
        return Row(title, desc, new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, Children = { slider, label } });
    }

    private static IEnumerable<(string name, Action<Settings> apply)> Presets()
    {
        yield return (L.T("Seperti iPhone", "iPhone-like"), s => { s.Theme = "none"; s.IslandColor = "black"; s.IslandOpacity = 100; s.GlassSheen = false; s.Corner = "round"; s.CompactWidth = "normal"; s.IslandShadow = true; });
        yield return (L.T("Kaca berkilau", "Shiny glass"), s => { s.Theme = "glass"; s.IslandOpacity = 88; s.GlassSheen = true; s.Corner = "round"; s.IslandShadow = true; });
        yield return (L.T("Layar OLED", "OLED screen"), s => { s.Theme = "amoled"; s.IslandOpacity = 100; s.GlassSheen = false; s.IslandShadow = false; });
        yield return (L.T("Kerja tenang", "Quiet work"), s => { s.Theme = "minimal"; s.CompactWidth = "narrow"; s.GlassSheen = false; s.Corner = "soft"; });
        yield return (L.T("Malam main game", "Game night"), s => { s.Theme = "cyberpunk"; s.GlassSheen = true; s.IslandOpacity = 100; s.CompactWidth = "wide"; });
    }

    // ---------------- Ekspor dan impor gaya ----------------
    private static readonly string[] StyleKeys = { "Theme", "IslandColor", "CustomA", "CustomB", "CustomEdge", "IslandOpacity", "GlassSheen", "Corner", "CompactWidth", "IslandShadow", "AutoTheme", "NightTheme", "NightFrom", "NightTo", "ActivityBubble" };

    public static string StyleJson()
    {
        var all = JsonNode.Parse(Settings.Export())!.AsObject();
        var o = new JsonObject { ["byteStyle"] = 1 };
        foreach (var k in StyleKeys) if (all.TryGetPropertyValue(k, out var v)) o[k] = v?.DeepClone();
        return o.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
    }

    private static string DefaultStyle()
    {
        var d = JsonNode.Parse(JsonSerializer.Serialize(new Settings()))!.AsObject();
        var o = new JsonObject { ["byteStyle"] = 1 };
        foreach (var k in StyleKeys) if (d.TryGetPropertyValue(k, out var v)) o[k] = v?.DeepClone();
        return o.ToJsonString();
    }

    /// <summary>Pakai file gaya: hanya kunci tampilan yang dikenal dan nilainya diperiksa dulu.</summary>
    public static bool ApplyStyleJson(string json)
    {
        try
        {
            var o = JsonNode.Parse(json) as JsonObject;
            if (o == null || !o.ContainsKey("byteStyle")) return false;
            var s = Settings.Current;
            string Str(string k, string cur) => o[k] is JsonValue v && v.TryGetValue<string>(out var x) && x.Length <= 24 ? x : cur;
            bool Bool(string k, bool cur) => o[k] is JsonValue v && v.TryGetValue<bool>(out var x) ? x : cur;
            int Int(string k, int cur, int lo, int hi) => o[k] is JsonValue v && v.TryGetValue<int>(out var x) ? Math.Clamp(x, lo, hi) : cur;
            string Hex(string k, string cur) { var x = Str(k, cur); return x.Length == 7 && x[0] == '#' && Color.TryParse(x, out _) ? x : cur; }
            var themes = ThemeList.Select(t => t.key).ToHashSet();
            var t = Str("Theme", s.Theme); if (themes.Contains(t)) s.Theme = t;
            var nt = Str("NightTheme", s.NightTheme); if (themes.Contains(nt)) s.NightTheme = nt;
            var ic = Str("IslandColor", s.IslandColor ?? "black"); if (ic is "black" or "graphite" or "midnight" or "plum" or "forest" or "wine") s.IslandColor = ic;
            s.CustomA = Hex("CustomA", s.CustomA); s.CustomB = Hex("CustomB", s.CustomB); s.CustomEdge = Hex("CustomEdge", s.CustomEdge);
            s.IslandOpacity = Int("IslandOpacity", s.IslandOpacity, 60, 100);
            s.GlassSheen = Bool("GlassSheen", s.GlassSheen);
            var c = Str("Corner", s.Corner); if (c is "round" or "soft") s.Corner = c;
            var w = Str("CompactWidth", s.CompactWidth); if (w is "narrow" or "normal" or "wide") s.CompactWidth = w;
            s.IslandShadow = Bool("IslandShadow", s.IslandShadow);
            s.AutoTheme = Bool("AutoTheme", s.AutoTheme);
            s.NightFrom = Int("NightFrom", s.NightFrom, 0, 23); s.NightTo = Int("NightTo", s.NightTo, 0, 23);
            s.ActivityBubble = Bool("ActivityBubble", s.ActivityBubble);
            return true;
        }
        catch { return false; }
    }

    private async System.Threading.Tasks.Task ExportStyle(Button b)
    {
        try
        {
            var file = await StorageProvider.SaveFilePickerAsync(new Avalonia.Platform.Storage.FilePickerSaveOptions
            {
                Title = L.T("Ekspor gaya pulau", "Export island style"), SuggestedFileName = "gaya-byte.json", DefaultExtension = "json",
                FileTypeChoices = new[] { new Avalonia.Platform.Storage.FilePickerFileType("JSON") { Patterns = new[] { "*.json" } } },
            });
            if (file == null) return;
            await using var st = await file.OpenWriteAsync();
            await using var wr = new System.IO.StreamWriter(st);
            await wr.WriteAsync(StyleJson());
            b.Content = L.T("Tersimpan", "Saved");
        }
        catch (Exception ex) { CrashLog.Write("Ekspor gaya", ex); b.Content = L.T("Gagal menyimpan", "Couldn't save"); }
    }

    private async System.Threading.Tasks.Task ImportStyle(Button b)
    {
        try
        {
            var files = await StorageProvider.OpenFilePickerAsync(new Avalonia.Platform.Storage.FilePickerOpenOptions
            {
                Title = L.T("Impor gaya pulau", "Import island style"), AllowMultiple = false,
                FileTypeFilter = new[] { new Avalonia.Platform.Storage.FilePickerFileType("JSON") { Patterns = new[] { "*.json" } } },
            });
            if (files.Count == 0) return;
            await using var st = await files[0].OpenReadAsync();
            using var r = new System.IO.StreamReader(st);
            var text = await r.ReadToEndAsync();
            if (text.Length > 20_000 || !ApplyStyleJson(text)) { b.Content = L.T("Bukan file gaya ByteIsland", "Not a ByteIsland style file"); return; }
            Settings.Save();
            ShowPage("studio");
        }
        catch (Exception ex) { CrashLog.Write("Impor gaya", ex); b.Content = L.T("Gagal membuka", "Couldn't open"); }
    }
}

// Halaman "Aktivitas" (Byte 6.0): aktivitas buatan sendiri, kalender iCal, antrean, API, dan Byte Bar.
public partial class SettingsWindow
{
    private static readonly (string name, string icon, string color, int minutes)[] ActTemplates =
    {
        ("Masak", "food", "#FB923C", 15), ("Belajar", "book", "#60A5FA", 45), ("Olahraga", "sport", "#34D399", 30),
        ("Cucian", "home", "#22D3EE", 40), ("Rapat", "work", "#A78BFA", 60), ("Main game", "game", "#F472B6", 60),
    };

    private static bool _calHooked;
    private static Action? _calStatusHook;

    private void BuildActivitiesPage(StackPanel p)
    {
        Header(p, L.T("Aktivitas", "Activities"), L.T("Aktivitas buatan sendiri, acara dari kalendermu, urutan pemberitahuan, dan sambungan ke aplikasi lain.",
                                                      "Your own activities, events from your calendar, notice order, and connections to other apps."));
        var s = Settings.Current;

        // ---------------- Buatan sendiri ----------------
        p.Children.Add(Section(L.T("Aktivitas buatan sendiri", "Your own activities")));
        var list = new StackPanel { Spacing = 8 };
        void Refresh()
        {
            list.Children.Clear();
            if (s.CustomActs.Count == 0)
                list.Children.Add(new TextBlock { Classes = { "muted" }, TextWrapping = TextWrapping.Wrap, Text = L.T("Belum ada. Tambah dari contoh di bawah, atau buat sendiri.", "None yet. Add one from the examples below, or make your own.") });
            foreach (var a in s.CustomActs.ToList())
            {
                var row = new Grid { ColumnDefinitions = new ColumnDefinitions("28,*,Auto,Auto") };
                var (path, fill) = IslandView.ActIcons.TryGetValue(a.Icon, out var ic) ? ic : IslandView.ActIcons["star"];
                var col = IslandView.HexOr(a.Color, Colors.White);
                var icon = new Avalonia.Controls.Shapes.Path { Data = StreamGeometry.Parse(path), Width = 18, Height = 18, Stretch = Stretch.Uniform, VerticalAlignment = VerticalAlignment.Center };
                if (fill) icon.Fill = new SolidColorBrush(col); else { icon.Stroke = new SolidColorBrush(col); icon.StrokeThickness = 2; icon.StrokeLineCap = PenLineCap.Round; icon.StrokeJoin = PenLineJoin.Round; }
                row.Children.Add(icon);
                var name = new TextBlock { Text = a.Name, FontSize = 14, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0) };
                Grid.SetColumn(name, 1); row.Children.Add(name);
                var dur = new TextBlock { Text = a.Minutes > 0 ? L.T($"{a.Minutes} menit", $"{a.Minutes} min") : L.T("tanpa batas", "no limit"), Classes = { "muted" }, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) };
                Grid.SetColumn(dur, 2); row.Children.Add(dur);
                var del = new Button { Content = L.T("Hapus", "Remove") };
                del.Classes.Add("ghost");
                var aa = a;
                del.Click += (_, _) => { s.CustomActs.Remove(aa); Settings.Save(); Refresh(); };
                Grid.SetColumn(del, 3); row.Children.Add(del);
                list.Children.Add(row);
            }
        }
        Refresh();
        var examples = new WrapPanel();
        foreach (var t in ActTemplates)
        {
            var b = new Button { Content = "+ " + L.T(t.name, t.name switch { "Masak" => "Cooking", "Belajar" => "Study", "Olahraga" => "Workout", "Cucian" => "Laundry", "Rapat" => "Meeting", _ => "Gaming" }), Margin = new Thickness(0, 0, 8, 8) };
            b.Classes.Add("ghost");
            var tt = t;
            b.Click += (_, _) =>
            {
                string nm = b.Content!.ToString()![2..];
                if (s.CustomActs.Count >= 12 || s.CustomActs.Any(x => x.Name == nm)) return;
                s.CustomActs.Add(new CustomAct { Name = nm, Icon = tt.icon, Color = tt.color, Minutes = tt.minutes });
                Settings.Save(); Refresh();
            };
            examples.Children.Add(b);
        }
        // Buat sendiri: nama, ikon, lama.
        var nameBox = new TextBox { Watermark = L.T("Nama, misalnya Seduh kopi", "Name, like Brew coffee"), Width = 200, MaxLength = 24 };
        var iconBox = new ComboBox { Width = 120 };
        foreach (var n in Services.ActivityApi.IconNames) iconBox.Items.Add(new ComboBoxItem { Content = IconLabel(n) });
        iconBox.SelectedIndex = Array.IndexOf(Services.ActivityApi.IconNames, "star");
        var minBox = new ComboBox { Width = 110 };
        int[] mins = { 0, 5, 10, 15, 20, 25, 30, 45, 60, 90, 120 };
        foreach (var m in mins) minBox.Items.Add(new ComboBoxItem { Content = m == 0 ? L.T("Tanpa batas", "No limit") : L.T($"{m} menit", $"{m} min") });
        minBox.SelectedIndex = 6;
        var add = new Button { Content = L.T("Tambah", "Add") };
        add.Classes.Add("ghost");
        add.Click += (_, _) =>
        {
            var nm = (nameBox.Text ?? "").Trim();
            if (nm.Length == 0 || s.CustomActs.Count >= 12) return;
            string icon = Services.ActivityApi.IconNames[Math.Max(0, iconBox.SelectedIndex)];
            s.CustomActs.Add(new CustomAct { Name = nm, Icon = icon, Color = "#A78BFA", Minutes = mins[Math.Max(0, minBox.SelectedIndex)] });
            nameBox.Text = "";
            Settings.Save(); Refresh();
        };
        var maker = new WrapPanel { Children = { nameBox, iconBox, minBox, add } };
        foreach (var c in maker.Children.OfType<Control>()) c.Margin = new Thickness(0, 0, 8, 8);
        p.Children.Add(Card(
            Row(L.T("Aktivitasmu", "Your activities"), L.T("Mulai dari daftar aktivitas (Ctrl+Alt+A). Pulau menampilkan sisa waktunya di gelembung dan memberi tahu saat selesai.", "Start them from the activity list (Ctrl+Alt+A). The island shows the time left in the bubble and tells you when it's done."), new Border()),
            list,
            Row(L.T("Contoh", "Examples"), L.T("Sekali klik untuk menambah.", "One click to add."), new Border()),
            examples,
            Row(L.T("Buat sendiri", "Make your own"), L.T("Nama, ikon, dan berapa lama.", "Name, icon, and how long."), new Border()),
            maker));

        // ---------------- Kalender ----------------
        p.Children.Add(Section(L.T("Kalender", "Calendar")));
        var urlBox = new TextBox { Text = s.IcsUrl ?? "", Watermark = "https://calendar.google.com/calendar/ical/.../basic.ics", Width = 330, PasswordChar = s.IcsUrl is { Length: > 0 } ? '•' : '\0' };
        var status = new TextBlock { Classes = { "muted" }, TextWrapping = TextWrapping.Wrap };
        void ShowStatus()
        {
            if (string.IsNullOrWhiteSpace(s.IcsUrl)) { status.Text = L.T("Belum disambungkan.", "Not connected."); return; }
            if (Services.IcsCalendar.LastError is { } err)
                status.Text = err switch
                {
                    "url" => L.T("Tautan tidak valid. Pakai tautan yang diawali https:// atau webcal://.", "The link isn't valid. Use a link that starts with https:// or webcal://."),
                    "format" => L.T("Tautan bisa dibuka, tapi isinya bukan kalender iCal.", "The link opens, but it isn't an iCal calendar."),
                    "timeout" or "net" => L.T("Tidak bisa dihubungi. ByteIsland mencoba lagi dalam 5 menit.", "Couldn't reach it. ByteIsland tries again in 5 minutes."),
                    "size" => L.T("Kalendernya terlalu besar (lebih dari 6 MB).", "The calendar is too large (over 6 MB)."),
                    _ => L.T($"Ditolak oleh server (kode {err}). Periksa tautannya.", $"The server refused it (code {err}). Check the link."),
                };
            else if (Services.IcsCalendar.LoadedAt != default)
                status.Text = L.T($"Tersambung. {Services.IcsCalendar.Events.Count} acara dalam 2 bulan ke depan. Diperbarui tiap 30 menit.", $"Connected. {Services.IcsCalendar.Events.Count} events in the next 2 months. Refreshed every 30 minutes.");
            else status.Text = L.T("Memuat…", "Loading…");
        }
        ShowStatus();
        // Satu langganan saja untuk semua halaman yang pernah dibuka (tidak menumpuk).
        if (!_calHooked) { _calHooked = true; IslandView.CalendarLoaded += () => _calStatusHook?.Invoke(); }
        _calStatusHook = () => Avalonia.Threading.Dispatcher.UIThread.Post(() => { if (status.IsAttachedToVisualTree()) ShowStatus(); });
        var save = new Button { Content = L.T("Simpan", "Save") };
        save.Classes.Add("ghost");
        save.Click += (_, _) =>
        {
            var u = (urlBox.Text ?? "").Trim();
            if (u.Length > 0 && !Services.IcsCalendar.ValidUrl(u)) { status.Text = L.T("Tautan tidak valid. Pakai tautan yang diawali https:// atau webcal://.", "The link isn't valid. Use a link that starts with https:// or webcal://."); return; }
            s.IcsUrl = u.Length > 0 ? u : null;
            Settings.Save();
            urlBox.PasswordChar = u.Length > 0 ? '•' : '\0';
            status.Text = u.Length > 0 ? L.T("Memuat…", "Loading…") : L.T("Kalender dilepas.", "Calendar removed.");
            App.ReloadCalendar();
        };
        urlBox.Width = 370;
        var icalHead = new StackPanel { Spacing = 3 };
        icalHead.Children.Add(new TextBlock { Text = L.T("Tautan iCal", "iCal link"), FontSize = 14, FontWeight = FontWeight.SemiBold });
        icalHead.Children.Add(new TextBlock { Classes = { "muted" }, TextWrapping = TextWrapping.Wrap,
            Text = L.T("Di Google Kalender: Setelan kalender, lalu \"Alamat rahasia dalam format iCal\". Di Outlook: Kalender, Bagikan, Publikasikan, tautan ICS. Tautan hanya disimpan di komputer ini dan hanya dipakai untuk membaca acaramu.",
                       "In Google Calendar: calendar settings, then \"Secret address in iCal format\". In Outlook: Calendar, Share, Publish, ICS link. The link stays on this computer and is only used to read your events.") });
        icalHead.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 8, 0, 0), Children = { urlBox, save } });
        icalHead.Children.Add(status);
        p.Children.Add(Card(
            icalHead,
            ComboRow(L.T("Ingatkan sebelum acara", "Remind before events"), L.T("Pulau memberi tahu sebelum acara dimulai, dengan tombol Gabung kalau acaranya punya tautan rapat.", "The island lets you know before an event starts, with a Join button when it has a meeting link."),
                new[] { ("0", L.T("Tidak", "Off")), ("5", L.T("5 menit", "5 min")), ("10", L.T("10 menit", "10 min")), ("15", L.T("15 menit", "15 min")), ("30", L.T("30 menit", "30 min")) },
                () => s.IcsRemind.ToString(), v => s.IcsRemind = int.Parse(v))));

        // ---------------- Pemberitahuan ----------------
        p.Children.Add(Section(L.T("Antrean pemberitahuan", "Notice queue")));
        var queueCard = Card(
            ChoiceRow(L.T("Urutan", "Order"), L.T("Saat beberapa pemberitahuan datang bersamaan, semuanya antre dan tampil bergantian. Alarm, timer selesai, dan waktu salat selalu didahulukan.", "When several notices arrive at once, they queue and show one after another. Alarms, finished timers, and prayer times always go first."),
                new[] { ("priority", L.T("Penting dulu", "Important first")), ("fifo", L.T("Sesuai urutan", "In order")) },
                () => s.QueueOrder, v => s.QueueOrder = v));
        p.Children.Add(queueCard);

        var soundName = new TextBlock { Classes = { "muted" }, VerticalAlignment = VerticalAlignment.Center, MaxWidth = 180, TextTrimming = TextTrimming.CharacterEllipsis,
                                        Text = string.IsNullOrEmpty(s.ChimeFile) ? L.T("Suara Windows", "Windows sound") : System.IO.Path.GetFileName(s.ChimeFile) };
        var pick = new Button { Content = L.T("Pilih WAV", "Choose WAV") };
        pick.Classes.Add("ghost");
        pick.Click += async (_, _) =>
        {
            var files = await StorageProvider.OpenFilePickerAsync(new Avalonia.Platform.Storage.FilePickerOpenOptions
            {
                Title = L.T("Pilih suara pemberitahuan", "Choose a notice sound"), AllowMultiple = false,
                FileTypeFilter = new[] { new Avalonia.Platform.Storage.FilePickerFileType("WAV") { Patterns = new[] { "*.wav" } } },
            });
            var path = files.Count > 0 ? files[0].TryGetLocalPath() : null;
            if (path == null) return;
            if (new System.IO.FileInfo(path).Length > 2 * 1024 * 1024) { soundName.Text = L.T("Terlalu besar (maks. 2 MB)", "Too large (max 2 MB)"); return; }
            s.ChimeFile = path; Settings.Save();
            soundName.Text = System.IO.Path.GetFileName(path);
            IslandView.PlayChime(false);
        };
        var def = new Button { Content = L.T("Bawaan", "Default") };
        def.Classes.Add("ghost");
        def.Click += (_, _) => { s.ChimeFile = null; Settings.Save(); soundName.Text = L.T("Suara Windows", "Windows sound"); IslandView.PlayChime(false); };
        ((StackPanel)queueCard.Child!).Children.Add(new Border { Height = 1, Background = new SolidColorBrush(Color.FromArgb(18, 255, 255, 255)), Margin = new Thickness(0, 12) });
        ((StackPanel)queueCard.Child!).Children.Add(
            Row(L.T("Suara pemberitahuan", "Notice sound"), L.T("Dipakai untuk timer, alarm, pengingat, dan pemberitahuan yang bersuara. File WAV pendek, paling besar 2 MB.", "Used for timers, alarms, reminders, and notices with sound. A short WAV file, up to 2 MB."),
                new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { soundName, pick, def } }));

        // ---------------- Aplikasi lain ----------------
        p.Children.Add(Section(L.T("Aplikasi lain dan Byte Bar", "Other apps and Byte Bar")));
        var openApi = new Button { Content = L.T("Buka folder", "Open folder") };
        openApi.Classes.Add("ghost");
        openApi.Click += (_, _) => OpenFolder(Services.ActivityApi.ActivitiesDir);
        var test = new Button { Content = L.T("Coba", "Try it") };
        test.Classes.Add("ghost");
        test.Click += (_, _) =>
        {
            try
            {
                Services.ActivityApi.WriteNotice(new System.Text.Json.Nodes.JsonObject { ["title"] = L.T("Halo dari API ByteIsland", "Hello from the ByteIsland API"), ["subtitle"] = L.T("File ini dibaca dari folder notices", "This came from the notices folder"), ["icon"] = "code", ["color"] = "#5EEAD4" });
                test.Content = L.T("Terkirim", "Sent");
            }
            catch { test.Content = L.T("Gagal", "Failed"); }
        };
        var openShared = new Button { Content = L.T("Buka folder", "Open folder") };
        openShared.Classes.Add("ghost");
        openShared.Click += (_, _) => OpenFolder(Services.ActivityApi.SharedDir);
        p.Children.Add(Card(
            ToggleRow(L.T("Terima dari aplikasi lain", "Accept from other apps"), L.T("Aplikasi atau skrip di komputer ini bisa menampilkan aktivitas dan pemberitahuan di pulau dengan menaruh file kecil di folder ByteIsland, atau lewat ByteIsland.exe --activity dan --notify. Petunjuknya ada di byteisland-api.md.",
                                                                                       "Apps or scripts on this computer can show activities and notices on the island by dropping a small file in ByteIsland's folder, or with ByteIsland.exe --activity and --notify. See byteisland-api.md."),
                () => s.ExternalApi, v => s.ExternalApi = v),
            Row(L.T("Folder aktivitas", "Activities folder"), Services.ActivityApi.ActivitiesDir, new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { test, openApi } }),
            ToggleRow(L.T("Berbagi dengan Byte Bar", "Share with Byte Bar"), L.T("ByteIsland menulis gaya pulau dan daftar aktivitasnya ke folder ByteShared, supaya Byte Bar bisa memakai warna dan aktivitas yang sama. ByteIsland tetap jalan sendiri tanpa Byte Bar.",
                                                                                "ByteIsland writes its island style and activity list to the ByteShared folder, so Byte Bar can use the same colors and activities. ByteIsland still works on its own without Byte Bar."),
                () => s.ShareWithByteBar, v => s.ShareWithByteBar = v),
            Row(L.T("Folder bersama", "Shared folder"), Services.ActivityApi.SharedDir, openShared)));
        BuildActivitiesV7(p);
    }

    private static string IconLabel(string n) => n switch
    {
        "bell" => L.T("Lonceng", "Bell"), "timer" => L.T("Pengatur waktu", "Timer"), "download" => L.T("Unduh", "Download"), "upload" => L.T("Unggah", "Upload"),
        "music" => L.T("Musik", "Music"), "check" => L.T("Centang", "Check"), "alert" => L.T("Peringatan", "Alert"), "code" => L.T("Kode", "Code"),
        "cloud" => L.T("Awan", "Cloud"), "game" => "Game", "heart" => L.T("Hati", "Heart"), "star" => L.T("Bintang", "Star"), "chat" => L.T("Obrolan", "Chat"),
        "mail" => L.T("Surat", "Mail"), "phone" => L.T("Ponsel", "Phone"), "flag" => L.T("Bendera", "Flag"), "book" => L.T("Buku", "Book"),
        "food" => L.T("Makanan", "Food"), "sport" => L.T("Olahraga", "Sport"), "work" => L.T("Kerja", "Work"), "home" => L.T("Rumah", "Home"), "car" => L.T("Mobil", "Car"),
        _ => n,
    };

    private static void OpenFolder(string dir)
    {
        try
        {
            System.IO.Directory.CreateDirectory(dir);
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo { FileName = OperatingSystem.IsWindows() ? "explorer.exe" : "xdg-open", Arguments = "\"" + dir + "\"", UseShellExecute = false });
        }
        catch { }
    }
}
