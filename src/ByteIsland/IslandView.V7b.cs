using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using ByteIsland.Services;

namespace ByteIsland;

/// <summary>
/// ByteIsland 7.0: peluncur (Ctrl+Alt+R). Ketik nama aplikasi atau folder, lalu Enter.
/// Juga menghitung ("=12*8") dan membuka pencarian file Windows atau web.
/// </summary>
public partial class IslandView
{
    private bool _launchOpen;
    private double _launchH = 200;
    private int _launchSel;
    private readonly List<(LaunchItem Item, Action Go)> _launchHits = new();
    public bool LauncherOpen => _launchOpen;
    /// <summary>Peluncur ditutup, supaya jendela berhenti menerima papan ketik.</summary>
    public event Action? LauncherClosed;

    private static readonly Color LaunchBlue = Color.FromRgb(96, 165, 250);

    private void AttachV7b(ISystemSource src)
    {
        LauncherInput.KeyDown += OnLauncherKey;
        LauncherInput.TextChanged += (_, _) => { _launchSel = 0; RebuildLauncher(); };
        AttachV7c(src);
    }

    public void OpenLauncher()
    {
        if (_notesOpen) CloseNotes();
        if (_clipOpen) CloseClipHistory();
        if (_ccOpen) CloseControl();
        if (_histOpen) CloseHistory();
        if (_panel != PanelKind.None) ClosePanel();
        _launchOpen = true;
        _popup = Popup.None;
        _launchSel = 0;
        LauncherTitle.Text = L.T("Peluncur", "Launcher");
        LauncherHint.Text = L.T("Enter membuka · Esc menutup", "Enter opens · Esc closes");
        LauncherInput.Watermark = L.T("Cari aplikasi, folder, atau =hitung", "Search apps, folders, or =calculate");
        LauncherInput.Text = "";
        var t = AppIndex.Refresh();
        if (!t.IsCompleted) t.ContinueWith(_ => Dispatcher.UIThread.Post(() => { if (_launchOpen) RebuildLauncher(); }));
        RebuildLauncher();
        Apply();
        Dispatcher.UIThread.Post(() => LauncherInput.Focus(), DispatcherPriority.Input);
    }

    public void CloseLauncher()
    {
        if (!_launchOpen) return;
        _launchOpen = false;
        _hover = false;
        _suppressHover = _pointerInside;
        _suppressSince = DateTime.Now;
        Apply();
        LauncherClosed?.Invoke();
    }

    public void ToggleLauncher() { if (_launchOpen) CloseLauncher(); else OpenLauncher(); }

    private void OnLauncherKey(object? sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Escape: e.Handled = true; CloseLauncher(); break;
            case Key.Down: e.Handled = true; if (_launchHits.Count > 0) { _launchSel = (_launchSel + 1) % _launchHits.Count; RebuildLauncher(); } break;
            case Key.Up: e.Handled = true; if (_launchHits.Count > 0) { _launchSel = (_launchSel - 1 + _launchHits.Count) % _launchHits.Count; RebuildLauncher(); } break;
            case Key.Enter:
                e.Handled = true;
                if (_launchSel >= 0 && _launchSel < _launchHits.Count) _launchHits[_launchSel].Go();
                break;
        }
    }

    private void LaunchAndRemember(LaunchItem it)
    {
        if (!AppIndex.Launch(it.Target))
        {
            LauncherTitle.Text = L.T("Tidak bisa dibuka", "Couldn't open it");
            DispatcherRun(() => { if (_launchOpen) LauncherTitle.Text = L.T("Peluncur", "Launcher"); }, 1.6);
            return;
        }
        var rec = Settings.Current.RecentLaunch;
        rec.RemoveAll(r => string.Equals(r, it.Target, StringComparison.OrdinalIgnoreCase));
        rec.Insert(0, it.Target);
        while (rec.Count > 6) rec.RemoveAt(rec.Count - 1);
        Settings.SaveQuiet();
        CloseLauncher();
    }

    /// <summary>Cari nama yang cocok dari aplikasi, folder, dan favorit.</summary>
    private List<LaunchItem> LaunchMatches(string q)
    {
        var pool = new List<LaunchItem>(AppIndex.Apps);
        pool.AddRange(AppIndex.Folders());
        foreach (var p in Settings.Current.Pins)
        {
            var name = System.IO.Path.GetFileNameWithoutExtension(p.TrimEnd('\\', '/'));
            if (!string.IsNullOrEmpty(name) && !pool.Any(x => string.Equals(x.Target, p, StringComparison.OrdinalIgnoreCase)))
                pool.Add(new LaunchItem(name, p, System.IO.Directory.Exists(p) ? "folder" : "pin", p));
        }
        var recent = Settings.Current.RecentLaunch;
        return pool.Select(x => (x, s: AppIndex.Score(x.Lower, q) + (recent.Contains(x.Target) ? 15 : 0)))
                   .Where(t => t.s > 15).OrderByDescending(t => t.s).ThenBy(t => t.x.Name.Length)
                   .Select(t => t.x).GroupBy(x => x.Target, StringComparer.OrdinalIgnoreCase).Select(g => g.First()).Take(6).ToList();
    }

    private void RebuildLauncher()
    {
        LauncherRows.Children.Clear();
        _launchHits.Clear();
        string raw = (LauncherInput.Text ?? "").Trim();
        string q = raw.ToLowerInvariant();
        double h = 44 + 40 + 12;

        if (q.Length == 0)
        {
            var recent = Settings.Current.RecentLaunch.Take(4).Select(FindLaunchItem).Where(x => x != null).Select(x => x!).ToList();
            if (recent.Count > 0)
            {
                h += LaunchSection(L.T("Terakhir dibuka", "Recently opened"));
                foreach (var it in recent) h += LaunchRow(it, L.T("Terakhir", "Recent"));
            }
            var folders = AppIndex.Folders();
            if (folders.Count > 0)
            {
                h += LaunchSection(L.T("Folder", "Folders"));
                var wrap = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(4, 0, 0, 0) };
                foreach (var f in folders)
                {
                    var it = f;
                    var b = new Button { Content = f.Name, Margin = new Thickness(0, 0, 6, 6) };
                    b.Classes.Add("chip");
                    b.Click += (_, _) => LaunchAndRemember(it);
                    wrap.Children.Add(b);
                }
                LauncherRows.Children.Add(wrap);
                h += 34 * Math.Ceiling(folders.Count / 4.0) + 4;
            }
            if (recent.Count == 0 && !AppIndex.Ready)
            {
                LauncherRows.Children.Add(LaunchNote(L.T("Membaca daftar aplikasi…", "Reading the app list…")));
                h += 28;
            }
            else if (recent.Count == 0 && AppIndex.Apps.Count == 0)
            {
                LauncherRows.Children.Add(LaunchNote(L.T("Tidak ada aplikasi dari menu Start yang terbaca. Folder dan pencarian file tetap bisa dipakai.", "No Start menu apps could be read. Folders and file search still work.")));
                h += 44;
            }
            else if (recent.Count == 0)
            {
                LauncherRows.Children.Add(LaunchNote(L.T($"{AppIndex.Apps.Count} aplikasi siap dicari. Ketik sebagian namanya.", $"{AppIndex.Apps.Count} apps ready to search. Type part of a name.")));
                h += 28;
            }
        }
        else
        {
            // Hitungan: diawali "=", atau berisi angka dan tanda hitung.
            string expr = raw.StartsWith('=') ? raw[1..] : raw;
            bool looksMath = raw.StartsWith('=') || (expr.Any(char.IsDigit) && expr.IndexOfAny(new[] { '+', '-', '*', '/', '×', ':', '%', '^' }) > 0);
            if (looksMath && Calc.TryEval(expr, out var v))
            {
                string res = Calc.LastText ?? (Calc.Pretty(v) + (Calc.LastUnit != null ? " " + Calc.LastUnit : ""));
                var it = new LaunchItem("= " + res, res, "calc");
                h += LaunchRow(it, L.T("Enter menyalin hasil", "Enter copies the result"), () =>
                {
                    _ = CopyText(res);
                    LauncherTitle.Text = L.T("Hasil tersalin", "Result copied");
                    DispatcherRun(() => { if (_launchOpen) LauncherTitle.Text = L.T("Peluncur", "Launcher"); }, 1.4);
                });
            }
            foreach (var it in LaunchMatches(q))
                h += LaunchRow(it, it.Kind switch { "folder" => L.T("Folder", "Folder"), "pin" => L.T("Favorit", "Favorite"), _ => L.T("Aplikasi", "App") });
            if (!raw.StartsWith('=') && (OperatingSystem.IsWindows() || _src is DemoSource))
                h += LaunchRow(new LaunchItem(L.T($"Cari \"{raw}\" di file", $"Search files for \"{raw}\""), AppIndex.FileSearchUri(raw), "files"),
                               L.T("File Explorer", "File Explorer"));
            if (!raw.StartsWith('='))
            h += LaunchRow(new LaunchItem(L.T($"Cari \"{raw}\" di web", $"Search the web for \"{raw}\""), "https://www.google.com/search?q=" + Uri.EscapeDataString(raw), "web"),
                           L.T("Browser", "Browser"));
        }
        if (_launchSel >= _launchHits.Count) _launchSel = Math.Max(0, _launchHits.Count - 1);
        MarkLaunchSelection();
        double nh = Math.Min(h, 430);
        if (Math.Abs(nh - _launchH) > 0.5) { _launchH = nh; if (_launchOpen) Apply(); }
    }

    private LaunchItem? FindLaunchItem(string target)
    {
        var hit = AppIndex.Apps.FirstOrDefault(a => string.Equals(a.Target, target, StringComparison.OrdinalIgnoreCase))
               ?? AppIndex.Folders().FirstOrDefault(a => string.Equals(a.Target, target, StringComparison.OrdinalIgnoreCase));
        if (hit != null) return hit;
        if (!System.IO.File.Exists(target) && !System.IO.Directory.Exists(target)) return null;
        var name = System.IO.Path.GetFileNameWithoutExtension(target.TrimEnd('\\', '/'));
        return new LaunchItem(name, target, System.IO.Directory.Exists(target) ? "folder" : "app", target);
    }

    private double LaunchSection(string text)
    {
        LauncherRows.Children.Add(new TextBlock
        {
            Text = text, FontSize = 11, FontWeight = FontWeight.SemiBold, Margin = new Thickness(6, 6, 0, 4),
            Foreground = new SolidColorBrush(Color.FromArgb(140, 255, 255, 255)),
        });
        return 26;
    }

    private static TextBlock LaunchNote(string text) => new()
    {
        Text = text, FontSize = 11.5, Margin = new Thickness(6, 6, 6, 0), TextWrapping = TextWrapping.Wrap,
        Foreground = new SolidColorBrush(Color.FromArgb(150, 255, 255, 255)),
    };

    private double LaunchRow(LaunchItem it, string kind, Action? go = null)
    {
        go ??= () => LaunchAndRemember(it);
        int index = _launchHits.Count;
        _launchHits.Add((it, go));
        Control icon;
        var bmp = it.IconPath != null ? IconFor(it.IconPath) : null;
        if (bmp != null) icon = new Image { Source = bmp, Width = 22, Height = 22 };
        else
        {
            var (glyph, tint) = it.Kind switch
            {
                "calc" => ("M5,4 H19 V20 H5 Z M8,8 H16 M8,13 H9 M12,13 H13 M16,13 H16 M8,17 H9 M12,17 H13", Color.FromRgb(251, 191, 36)),
                "files" => ("M4,6 H10 L12,8 H20 V19 H4 Z M13,12 A2.5,2.5 0 1 0 13,17 A2.5,2.5 0 1 0 13,12 M15,16.5 L17,18.5", Color.FromRgb(56, 152, 236)),
                "web" => ("M12,3 A9,9 0 1 0 12,21 A9,9 0 1 0 12,3 M3,12 H21 M12,3 C8,7 8,17 12,21 C16,17 16,7 12,3", Color.FromRgb(52, 211, 153)),
                "folder" => ("M4,6 H10 L12,8 H20 V19 H4 Z", Color.FromRgb(56, 152, 236)),
                _ => ("M5,5 H11 V11 H5 Z M13,5 H19 V11 H13 Z M5,13 H11 V19 H5 Z M13,13 H19 V19 H13 Z", LaunchBlue),
            };
            icon = new Viewbox
            {
                Width = 18, Height = 18,
                Child = new Avalonia.Controls.Shapes.Path
                {
                    Data = StreamGeometry.Parse(glyph), Stroke = new SolidColorBrush(tint), StrokeThickness = 2,
                    StrokeLineCap = PenLineCap.Round, StrokeJoin = PenLineJoin.Round, Width = 24, Height = 24, Stretch = Stretch.None,
                },
            };
        }
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("30,*,Auto"), Height = 36 };
        var iconBox = new Border { Width = 26, Height = 26, CornerRadius = new CornerRadius(7), Child = icon, VerticalAlignment = VerticalAlignment.Center };
        if (bmp == null) iconBox.Background = new SolidColorBrush(Color.FromArgb(26, 255, 255, 255));
        grid.Children.Add(iconBox);
        var name = new TextBlock { Text = it.Name, FontSize = 13, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(8, 0, 8, 0) };
        Grid.SetColumn(name, 1);
        grid.Children.Add(name);
        var k = new TextBlock { Text = kind, FontSize = 11, VerticalAlignment = VerticalAlignment.Center, Foreground = new SolidColorBrush(Color.FromArgb(120, 255, 255, 255)) };
        Grid.SetColumn(k, 2);
        grid.Children.Add(k);
        var row = new Border { CornerRadius = new CornerRadius(10), Padding = new Thickness(6, 0, 10, 0), Child = grid, Tag = index, Cursor = new Cursor(StandardCursorType.Hand) };
        row.PointerEntered += (_, _) => { _launchSel = index; MarkLaunchSelection(); };
        row.PointerReleased += (_, e) => { if (e.InitialPressMouseButton == MouseButton.Left) { e.Handled = true; go(); } };
        LauncherRows.Children.Add(row);
        return 38;
    }

    private void MarkLaunchSelection()
    {
        foreach (var c in LauncherRows.Children)
            if (c is Border b && b.Tag is int i)
                b.Background = i == _launchSel ? new SolidColorBrush(Color.FromArgb(34, 255, 255, 255)) : Brushes.Transparent;
    }

    /// <summary>Pratinjau peluncur dengan contoh aplikasi, tanpa membaca menu Start.</summary>
    public void PreviewLauncher(string text)
    {
        AppIndex.UseSample(new[]
        {
            new LaunchItem("Spotify", "spotify.lnk", "app"), new LaunchItem("Visual Studio Code", "code.lnk", "app"),
            new LaunchItem("Microsoft Word", "word.lnk", "app"), new LaunchItem("WhatsApp", "wa.lnk", "app"),
            new LaunchItem("Google Chrome", "chrome.lnk", "app"), new LaunchItem("Figma", "figma.lnk", "app"),
            new LaunchItem("Pengaturan Windows", "ms-settings:", "app"), new LaunchItem("Microsoft Excel", "excel.lnk", "app"),
        });
        OpenLauncher();
        LauncherInput.Text = text;
        RebuildLauncher();
        Apply();
    }
}
