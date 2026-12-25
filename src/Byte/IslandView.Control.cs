using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using ByteIsland.Services;

namespace ByteIsland;

/// <summary>Fitur Byte 2.1: Pusat Kontrol, unduhan yang berjalan, dan cuaca per jam.</summary>
public partial class IslandView
{
    // ================= Pusat Kontrol =================
    private bool _ccOpen, _ccHadPointer;
    private DateTime _ccOpenedAt, _ccLeftAt = DateTime.MaxValue;
    private double _ccH = 300;
    public bool ControlOpen => _ccOpen;

    private const string CcMoon = "M12.5,2 A10,10 0 1 0 22,13.2 A7.6,7.6 0 0 1 12.5,2 Z";
    private const string ThemeFill = "M12,2.5 A9.5,9.5 0 1 1 11.99,2.5 Z M12,4.5 V19.5 A7.5,7.5 0 0 0 12,4.5 Z";
    private const string CcMicFill = "M12,3 A3,3 0 0 1 15,6 V12 A3,3 0 0 1 9,12 V6 A3,3 0 0 1 12,3 Z";
    private const string CcMicStroke = "M6,11.5 A6,6 0 0 0 18,11.5 M12,17.5 V21";
    private const string CcMicOff = "M6,11.5 A6,6 0 0 0 18,11.5 M12,17.5 V21 M4.5,3.5 L19.5,20.5";
    private const string FocusRing = "M3,12 A9,9 0 1 0 21,12 A9,9 0 1 0 3,12 Z M7.5,12 A4.5,4.5 0 1 0 16.5,12 A4.5,4.5 0 1 0 7.5,12 Z";
    private const string NoteStroke = "M6.5,3.5 H14 L18.5,8 V19 A1.5,1.5 0 0 1 17,20.5 H6.5 A1.5,1.5 0 0 1 5,19 V5 A1.5,1.5 0 0 1 6.5,3.5 Z M13.5,3.5 V8.5 H18.5 M8.5,12.5 H15 M8.5,16 H13";
    private const string SnipStroke = "M6,3.5 V18 H20.5 M3.5,6 H18 V20.5 M10,10 L14,14";
    private const string LockStroke = "M6,10.5 H18 A1.5,1.5 0 0 1 19.5,12 V19 A1.5,1.5 0 0 1 18,20.5 H6 A1.5,1.5 0 0 1 4.5,19 V12 A1.5,1.5 0 0 1 6,10.5 Z M8,10.5 V7.5 A4,4 0 0 1 16,7.5 V10.5 M12,14.5 V16.5";
    private const string SunStroke = "M12,8 A4,4 0 1 1 11.99,8 Z M12,2.5 V4.5 M12,19.5 V21.5 M2.5,12 H4.5 M19.5,12 H21.5 M5.3,5.3 L6.7,6.7 M17.3,17.3 L18.7,18.7 M5.3,18.7 L6.7,17.3 M17.3,6.7 L18.7,5.3";
    private const string SpeakerStroke = "M4,9.5 H7.5 L12,5.5 V18.5 L7.5,14.5 H4 Z M15.5,9 A4,4 0 0 1 15.5,15 M18,6.5 A7.5,7.5 0 0 1 18,17.5";

    public void ToggleControl()
    {
        if (_ccOpen) { CloseControl(); return; }
        if (_notesOpen) CloseNotes();
        if (_clipOpen) CloseClipHistory();
        _ccOpen = true;
        _ccHadPointer = _pointerInside;
        _ccLeftAt = DateTime.MaxValue;
        _ccOpenedAt = DateTime.Now;
        _popup = Popup.None;
        BuildControl();
        Apply();
    }

    /// <summary>Untuk gambar pratinjau: buka Pusat Kontrol tanpa membaliknya.</summary>
    public void PreviewControl() { if (!_ccOpen) ToggleControl(); else { BuildControl(); Apply(); } }

    public void CloseControl()
    {
        if (!_ccOpen) return;
        _ccOpen = false;
        _hover = false;
        _suppressHover = _pointerInside;
        _suppressSince = DateTime.Now;
        Apply();
    }

    /// <summary>Pusat Kontrol menutup sendiri setelah kursor pergi, atau kalau tidak disentuh sama sekali.</summary>
    private void TickControl(DateTime now)
    {
        if (!_ccOpen) return;
        if (_ccDragging || _dropping) { _ccHadPointer = true; _ccLeftAt = DateTime.MaxValue; return; }
        // Kursor dianggap di dalam kalau Byte atau Avalonia melihatnya di atas Pusat Kontrol.
        bool inside = _pointerInside || ControlLayer.IsPointerOver;
        if (inside) { _ccHadPointer = true; _ccLeftAt = DateTime.MaxValue; }
        else if (_ccHadPointer && _ccLeftAt == DateTime.MaxValue) _ccLeftAt = now;
        if ((_ccHadPointer && !inside && (now - _ccLeftAt).TotalSeconds > 0.8)
            || (!_ccHadPointer && (now - _ccOpenedAt).TotalSeconds > 10))
            CloseControl();
        else if (_ccHadPointer || (now - _ccOpenedAt).TotalSeconds > 0.4) RefreshControl();
    }

    private sealed class CcTile
    {
        public bool Mic;
        public Button Button = null!;
        public Border Box = null!;
        public Avalonia.Controls.Shapes.Path Fill = null!, Stroke = null!;
        public TextBlock Label = null!;
        public Func<bool> Active = () => false;
        public Color Tint;
        public bool? Shown;
        public Viewbox Icon = null!;
    }
    private readonly List<CcTile> _ccTiles = new();
    private FillBar? _ccVol, _ccBright;
    private TextBlock? _ccVolText, _ccBrightText;
    private bool _ccDragging;

    private void BuildControl()
    {
        CcTitle.Text = L.T("Pusat Kontrol", "Control Center");
        CcTiles.Children.Clear();
        foreach (var old in _ccTiles) _bounce.Remove(old.Icon);
        _ccTiles.Clear();
        bool win = OperatingSystem.IsWindows() || App.PreviewMode;
        var keys = CcChosen;
        foreach (var key in keys) AddTileFor(key, win);
        CcTiles.Rows = Math.Max(1, (keys.Count + 3) / 4);

        CcSliders.Children.Clear();
        _ccVol = _ccBright = null;
        double h = 44 + CcTiles.Rows * 72 + 4;
        h += AddMediaRow();
        UpdateCcHeader();
        if (_src != null && _src.Volume >= 0)
        {
            (_ccVol, _ccVolText) = AddSlider(SpeakerStroke, _src.Volume, v => { _src.SetVolume(v); });
            h += 34;
            // Nama perangkat suara yang sedang dipakai, di bawah penggeser volume.
            if (!string.IsNullOrWhiteSpace(_outputName))
            {
                CcSliders.Children.Add(new TextBlock { Text = _outputName, FontSize = 10.5, Margin = new Thickness(28, -6, 0, 0), Foreground = new SolidColorBrush(Color.FromArgb(120, 255, 255, 255)), TextTrimming = TextTrimming.CharacterEllipsis, MaxLines = 1 });
                h += 14;
            }
        }
        if (_src != null && _src.Brightness >= 0)
        {
            (_ccBright, _ccBrightText) = AddSlider(SunStroke, _src.Brightness / 100.0, v => _src.SetBrightness((int)Math.Round(v * 100)));
            h += 34;
        }
        if (CcSliders.Children.Count > 0) h += 10;
        h += BuildPins();
        _ccH = h;
        RefreshControl();
    }

    /// <summary>Satu tombol Pusat Kontrol menurut kuncinya (lihat CcCatalog).</summary>
    private void AddTileFor(string key, bool win)
    {
        switch (key)
        {
            case "quiet": AddTile(L.T("Senyap", "Quiet"), CcMoon, null, Color.FromRgb(167, 139, 250), () => Quiet, () => MenuAction?.Invoke(Quiet ? "dndoff" : "dnd1h")); break;
            case "dark": AddTile(L.T("Mode gelap", "Dark mode"), ThemeFill, null, Color.FromRgb(129, 140, 248), () => win && SystemActions.IsDark(), () => MenuAction?.Invoke("theme"), enabled: win); break;
            case "mic": AddTile(L.T("Bisukan mic", "Mute mic"), null, null, Red, () => _micMuted, ToggleMic, enabled: _src?.MicAvailable == true, mic: true); break;
            case "focus": AddTile(L.T("Fokus", "Focus"), null, FocusRing, Teal, () => FocusRunning, ToggleFocus); break;
            case "stopwatch": AddTile("Stopwatch", null, StopwatchStroke, SwBlue, () => StopwatchActive, () => { if (StopwatchActive) StopStopwatch(); else StartStopwatch(); }); break;
            case "notes": AddTile(L.T("Catatan", "Notes"), null, NoteStroke, Color.FromRgb(251, 191, 36), () => false, () => { CloseControl(); MenuAction?.Invoke("notes"); }, enabled: Settings.Current.NotesEnabled); break;
            case "snip": AddTile(L.T("Tangkapan", "Screenshot"), null, SnipStroke, Color.FromRgb(244, 114, 182), () => false, () => { CloseControl(); MenuAction?.Invoke("snip"); }, enabled: win); break;
            case "lock": AddTile(L.T("Kunci layar", "Lock"), null, LockStroke, Color.FromRgb(203, 213, 225), () => false, () => { CloseControl(); MenuAction?.Invoke("lock"); }, enabled: win); break;
            case "downloads": AddTile(L.T("Unduhan", "Downloads"), null, DownArrowStroke, Color.FromRgb(125, 180, 255), () => false, () => { CloseControl(); OpenFolder(FolderWatcher.DownloadsFolder); }); break;
            case "clips": AddTile(L.T("Salinan", "Clipboard"), null, ClipBoardStroke, Mint, () => false, () => { CloseControl(); ToggleClipHistory(); }, enabled: Settings.Current.ClipHistory); break;
            case "history": AddTile(L.T("Riwayat", "Notices"), null, BellStroke, Color.FromRgb(167, 139, 250), () => false, () => { CloseControl(); ToggleHistory(); }); break;
            case "settings": AddTile(L.T("Pengaturan", "Settings"), null, GearStroke, Color.FromRgb(203, 213, 225), () => false, () => { CloseControl(); MenuAction?.Invoke("settings"); }); break;
            case "awake": AddTile(L.T("Tetap menyala", "Stay awake"), null, CoffeeStroke, Color.FromRgb(251, 146, 60), () => KeepAwake, ToggleKeepAwake, enabled: win); break;
            case "mute": AddTile(L.T("Bisukan suara", "Mute sound"), null, SpeakerOffStroke, Red, () => _src?.SpeakerMuted == true, () => _src?.ToggleSpeakerMute(), enabled: _src != null && _src.Volume >= 0); break;
            case "wifi": AddTile("Wi-Fi", null, WifiStroke, Color.FromRgb(96, 165, 250), () => false, () => { CloseControl(); OpenUri("ms-settings:network-wifi"); }, enabled: win); break;
            case "bluetooth": AddTile("Bluetooth", null, BtGlyph, Color.FromRgb(96, 165, 250), () => false, () => { CloseControl(); OpenUri("ms-settings:bluetooth"); }, enabled: win); break;
            case "night": AddTile(L.T("Lampu malam", "Night light"), null, NightStroke, Color.FromRgb(251, 191, 36), () => false, () => { CloseControl(); OpenUri("ms-settings:nightlight"); }, enabled: win); break;
            case "calc": AddTile(L.T("Kalkulator", "Calculator"), null, CalcStroke, Color.FromRgb(110, 231, 168), () => false, () => { CloseControl(); MenuAction?.Invoke("calc"); }, enabled: Settings.Current.NotesEnabled); break;
            case "pick": AddTile(L.T("Ambil warna", "Pick color"), null, PickStroke, Color.FromRgb(244, 114, 182), () => false, () => { CloseControl(); MenuAction?.Invoke("pick"); }, enabled: win); break;
            case "bin": AddTile(L.T("Sampah", "Recycle Bin"), null, BinStroke, Color.FromRgb(203, 213, 225), () => false, () => { CloseControl(); OpenUri("shell:RecycleBinFolder"); }, enabled: win); break;
        }
    }

    /// <summary>Kontrol lagu mini di atas penggeser, saat ada lagu.</summary>
    private double AddMediaRow()
    {
        var m = _media;
        if (m == null || _src == null) return 0;
        var g = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), Height = 40, Margin = new Thickness(0, 0, 0, 6) };
        var art = new Border { Width = 32, Height = 32, CornerRadius = new CornerRadius(8), ClipToBounds = true, Background = new SolidColorBrush(Color.FromRgb(34, 34, 34)) };
        if (m.Thumbnail != null) art.Child = new Image { Source = m.Thumbnail, Stretch = Stretch.UniformToFill };
        g.Children.Add(art);
        var t = new StackPanel { Margin = new Thickness(10, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
        t.Children.Add(new TextBlock { Text = m.Title, FontSize = 12.5, FontWeight = FontWeight.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis, MaxLines = 1 });
        if (!string.IsNullOrWhiteSpace(m.Artist))
            t.Children.Add(new TextBlock { Text = m.Artist, FontSize = 11, Foreground = new SolidColorBrush(Color.FromArgb(150, 255, 255, 255)), TextTrimming = TextTrimming.CharacterEllipsis, MaxLines = 1 });
        Grid.SetColumn(t, 1);
        g.Children.Add(t);
        var btns = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 2, VerticalAlignment = VerticalAlignment.Center };
        Button B(string data, bool fillIt, string name, Func<System.Threading.Tasks.Task> act)
        {
            var p = new Avalonia.Controls.Shapes.Path { Data = StreamGeometry.Parse(data), Width = 14, Height = 14, Stretch = Stretch.Uniform };
            if (fillIt) p.Fill = Brushes.White; else { p.Stroke = Brushes.White; p.StrokeThickness = 2.2; p.StrokeLineCap = PenLineCap.Round; }
            var b = new Button { Content = p, Padding = new Thickness(8) };
            b.Classes.Add("icon");
            Avalonia.Automation.AutomationProperties.SetName(b, name);
            b.Click += (_, _) => { _ = act(); };
            return b;
        }
        btns.Children.Add(B("M19,5 V19 L8.5,12 Z M5,5 H7.6 V19 H5 Z", true, L.T("Lagu sebelumnya", "Previous"), _src.PreviousAsync));
        btns.Children.Add(B(m.IsPlaying ? "M7,5 H10 V19 H7 Z M14,5 H17 V19 H14 Z" : "M7,4.5 L19,12 L7,19.5 Z", true, m.IsPlaying ? L.T("Jeda", "Pause") : L.T("Putar", "Play"), _src.PlayPauseAsync));
        btns.Children.Add(B("M5,5 V19 L15.5,12 Z M16.4,5 H19 V19 H16.4 Z", true, L.T("Lagu berikutnya", "Next"), _src.NextAsync));
        Grid.SetColumn(btns, 2);
        g.Children.Add(btns);
        CcSliders.Children.Add(g);
        return 46;
    }

    private void AddTile(string label, string? fill, string? stroke, Color tint, Func<bool> active, Action act, bool enabled = true, bool mic = false)
    {
        var t = new CcTile { Active = active, Tint = tint, Mic = mic };
        t.Fill = new Avalonia.Controls.Shapes.Path { Data = fill == null ? (mic ? StreamGeometry.Parse(CcMicFill) : null) : StreamGeometry.Parse(fill) };
        t.Stroke = new Avalonia.Controls.Shapes.Path
        {
            Data = stroke == null ? (mic ? StreamGeometry.Parse(CcMicStroke) : null) : StreamGeometry.Parse(stroke),
            StrokeThickness = 2.2, StrokeLineCap = PenLineCap.Round, StrokeJoin = PenLineJoin.Round,
        };
        var icon = new Viewbox { Width = 20, Height = 20, Child = new Canvas { Width = 24, Height = 24, Children = { t.Fill, t.Stroke } } };
        t.Icon = icon;
        t.Label = new TextBlock { Text = label, FontSize = 10.5, FontWeight = FontWeight.SemiBold, HorizontalAlignment = HorizontalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 76 };
        var stack = new StackPanel { Spacing = 6, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
        stack.Children.Add(icon);
        stack.Children.Add(t.Label);
        t.Box = new Border { Height = 64, CornerRadius = new CornerRadius(16), Child = stack, Margin = new Thickness(3, 4) };
        // Warna tombol berganti halus saat dinyalakan atau dimatikan.
        t.Box.Transitions = new Avalonia.Animation.Transitions
        {
            new Avalonia.Animation.BrushTransition { Property = Border.BackgroundProperty, Duration = TimeSpan.FromSeconds(0.24), Easing = new Avalonia.Animation.Easings.CubicEaseOut() },
        };
        t.Button = new Button
        {
            Content = t.Box, Padding = new Thickness(0), Background = Brushes.Transparent, BorderThickness = new Thickness(0),
            HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch,
            Cursor = new Cursor(StandardCursorType.Hand), IsEnabled = enabled, Opacity = enabled ? 1 : 0.4,
        };
        t.Button.Classes.Add("cctile");
        var full = ReferenceEquals(fill, CcMoon) ? L.T("Jangan Ganggu selama 1 jam", "Do Not Disturb for 1 hour") : label;
        Avalonia.Automation.AutomationProperties.SetName(t.Button, full);
        ToolTip.SetTip(t.Button, full);
        t.Button.Click += (_, _) => { try { act(); } catch (Exception ex) { Dbg("cc: " + ex.Message); } RefreshControl(); };
        // Klik kanan tombol: buka Pengaturan untuk memilih tombol yang tampil.
        t.Button.PointerReleased += (_, e) => { if (e.InitialPressMouseButton == MouseButton.Right) { e.Handled = true; CloseControl(); MenuAction?.Invoke("settings-cc"); } };
        CcTiles.Children.Add(t.Button);
        _ccTiles.Add(t);
    }

    private (FillBar, TextBlock) AddSlider(string icon, double value, Action<double> set)
    {
        var g = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,40"), Height = 26 };
        g.Children.Add(new Viewbox
        {
            Width = 16, Height = 16, VerticalAlignment = VerticalAlignment.Center,
            Child = new Canvas { Width = 24, Height = 24, Children = { new Avalonia.Controls.Shapes.Path { Data = StreamGeometry.Parse(icon), Stroke = new SolidColorBrush(Color.FromArgb(200, 255, 255, 255)), StrokeThickness = 2.2, StrokeLineCap = PenLineCap.Round, StrokeJoin = PenLineJoin.Round } } },
        });
        var bar = new FillBar { BarHeight = 8, Height = 26, Margin = new Thickness(12, 0, 10, 0), Cursor = new Cursor(StandardCursorType.Hand), VerticalAlignment = VerticalAlignment.Center };
        bar.FillBrush = new SolidColorBrush(Color.FromArgb(235, 255, 255, 255));
        bar.Value = value;
        Grid.SetColumn(bar, 1);
        g.Children.Add(bar);
        var txt = new TextBlock { Text = $"{Math.Round(value * 100)}%", FontSize = 11.5, FontWeight = FontWeight.SemiBold, Foreground = new SolidColorBrush(Color.FromArgb(190, 255, 255, 255)), VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right };
        Grid.SetColumn(txt, 2);
        g.Children.Add(txt);
        void SetFrom(PointerEventArgs e)
        {
            double w = bar.Bounds.Width;
            if (w <= 0) return;
            double v = Math.Clamp(e.GetPosition(bar).X / w, 0, 1);
            bar.Value = v;
            txt.Text = $"{Math.Round(v * 100)}%";
            _volQuietUntil = DateTime.Now.AddSeconds(1.5);
            set(v);
        }
        bar.PointerPressed += (_, e) => { if (!e.GetCurrentPoint(bar).Properties.IsLeftButtonPressed) return; e.Handled = true; _ccDragging = true; e.Pointer.Capture(bar); SetFrom(e); };
        bar.PointerMoved += (_, e) => { if (_ccDragging) SetFrom(e); };
        bar.PointerReleased += (_, e) => { if (_ccDragging) { _ccDragging = false; e.Pointer.Capture(null); } };
        bar.PointerCaptureLost += (_, _) => _ccDragging = false;
        CcSliders.Children.Add(g);
        return (bar, txt);
    }

    /// <summary>Perbarui warna tombol dan posisi penggeser sesuai keadaan sekarang.</summary>
    private void RefreshControl()
    {
        if (!_ccOpen) return;
        foreach (var t in _ccTiles)
        {
            bool on = t.Active();
            // Hanya ubah warna saat keadaannya berubah, supaya peralihan warnanya tidak terulang terus.
            if (t.Shown == on) continue;
            bool changed = t.Shown != null;
            t.Shown = on;
            if (changed) Bounce(t.Icon, on ? 0.7 : 0.82);
            var c = t.Tint;
            t.Box.Background = new SolidColorBrush(on ? Color.FromArgb(235, c.R, c.G, c.B) : Color.FromArgb(26, 255, 255, 255));
            var fg = on ? new SolidColorBrush(Color.FromRgb(16, 16, 20)) : new SolidColorBrush(Color.FromArgb(235, 255, 255, 255));
            t.Fill.Fill = fg;
            t.Stroke.Stroke = fg;
            t.Label.Foreground = fg;
            if (t.Mic)
                t.Stroke.Data = StreamGeometry.Parse(on ? CcMicOff : CcMicStroke);
        }
        if (_src == null || _ccDragging) return;
        if (_ccVol != null && _src.Volume >= 0 && DateTime.Now >= _volQuietUntil) { _ccVol.Value = _src.Volume; _ccVolText!.Text = $"{Math.Round(_src.Volume * 100)}%"; }
        if (_ccBright != null && _src.Brightness >= 0 && DateTime.Now >= _volQuietUntil) { _ccBright.Value = _src.Brightness / 100.0; _ccBrightText!.Text = $"{_src.Brightness}%"; }
    }

    // ---------------- Aplikasi favorit ----------------
    private readonly Dictionary<string, Bitmap?> _iconCache = new(StringComparer.OrdinalIgnoreCase);

    private Bitmap? IconFor(string path)
    {
        if (_iconCache.TryGetValue(path, out var b)) return b;
        b = FileIcons.Get(path);
        _iconCache[path] = b;
        return b;
    }

    public void AddPins(IEnumerable<string> paths)
    {
        var pins = Settings.Current.Pins;
        int added = 0;
        foreach (var raw in paths)
        {
            string p;
            try { p = System.IO.Path.GetFullPath(raw); } catch { continue; }
            if (!System.IO.File.Exists(p) && !System.IO.Directory.Exists(p)) continue;
            pins.RemoveAll(x => string.Equals(x, p, StringComparison.OrdinalIgnoreCase));
            pins.Add(p);
            added++;
        }
        while (pins.Count > 8) pins.RemoveAt(0);
        if (added == 0) return;
        Settings.Save();
        StartGlow(Color.FromRgb(167, 139, 250));
        if (_ccOpen) BuildControl();
    }

    private double BuildPins()
    {
        CcPins.Children.Clear();
        var pins = Settings.Current.Pins.Where(p => System.IO.File.Exists(p) || System.IO.Directory.Exists(p)).ToList();
        CcPins.Children.Add(new TextBlock
        {
            Text = L.T("Aplikasi favorit", "Favorites"), FontSize = 11, FontWeight = FontWeight.SemiBold,
            Foreground = new SolidColorBrush(Color.FromArgb(140, 255, 255, 255)), Margin = new Thickness(4, 0, 0, 8),
        });
        if (pins.Count == 0)
        {
            CcPins.Children.Add(new Border
            {
                CornerRadius = new CornerRadius(14), Height = 52, Margin = new Thickness(0, 0, 0, 0),
                BorderBrush = new SolidColorBrush(Color.FromArgb(46, 255, 255, 255)), BorderThickness = new Thickness(1),
                Child = new TextBlock
                {
                    Text = L.T("Seret aplikasi atau folder ke sini untuk menyematkannya", "Drag an app or folder here to pin it"),
                    FontSize = 11.5, Foreground = new SolidColorBrush(Color.FromArgb(160, 255, 255, 255)), TextWrapping = TextWrapping.Wrap,
                    HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, TextAlignment = TextAlignment.Center, Margin = new Thickness(12, 0),
                },
            });
            return 6 + 25 + 52 + 12;
        }
        // Sampai 8 favorit: 6 per baris, sisanya turun ke baris kedua.
        var row = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(2, 0, 0, -10) };
        foreach (var p in pins) { var pin = MakePin(p); pin.Margin = new Thickness(0, 0, 10, 10); row.Children.Add(pin); }
        CcPins.Children.Add(row);
        int rows = (pins.Count + 5) / 6;
        return 6 + 25 + rows * 48 + (rows - 1) * 10 + 12;
    }

    private Control MakePin(string path)
    {
        var name = System.IO.Path.GetFileNameWithoutExtension(path.TrimEnd(System.IO.Path.DirectorySeparatorChar));
        if (string.IsNullOrEmpty(name)) name = path;
        bool folder = System.IO.Directory.Exists(path);
        Control inner;
        var icon = IconFor(path);
        if (icon != null) inner = new Image { Source = icon, Width = 30, Height = 30, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        else
        {
            // Tanpa ikon: kotak berwarna dengan huruf pertama, warnanya tetap untuk nama yang sama.
            var ext = folder ? "" : System.IO.Path.GetExtension(path).ToLowerInvariant();
            Color c;
            if (folder) c = Color.FromRgb(56, 152, 236);
            else if (ext is ".exe" or ".lnk" or ".url" or ".appref-ms")
            {
                Color[] pal = { Color.FromRgb(124, 92, 246), Color.FromRgb(236, 72, 153), Color.FromRgb(20, 184, 166), Color.FromRgb(245, 158, 11), Color.FromRgb(59, 130, 246), Color.FromRgb(239, 68, 68) };
                int hsh = 0; foreach (var ch in name.ToLowerInvariant()) hsh = hsh * 31 + ch;
                c = pal[Math.Abs(hsh) % pal.Length];
            }
            else c = ExtColor(ext);
            var light = Color.FromRgb((byte)Math.Min(255, c.R + 50), (byte)Math.Min(255, c.G + 50), (byte)Math.Min(255, c.B + 50));
            inner = new Border
            {
                Width = 32, Height = 32, CornerRadius = new CornerRadius(9),
                Background = new LinearGradientBrush
                {
                    StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative), EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
                    GradientStops = { new GradientStop(light, 0), new GradientStop(c, 1) },
                },
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock
                {
                    Text = name.Length > 0 ? char.ToUpper(name[0]).ToString() : "?", FontSize = 16, FontWeight = FontWeight.Bold, Foreground = Brushes.White,
                    HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                },
            };
        }
        var tile = new Border
        {
            Width = 48, Height = 48, CornerRadius = new CornerRadius(13), Background = new SolidColorBrush(Color.FromArgb(26, 255, 255, 255)),
            Cursor = new Cursor(StandardCursorType.Hand), Child = inner, RenderTransformOrigin = RelativePoint.Center,
        };
        ToolTip.SetTip(tile, name + "\n" + L.T("Klik untuk membuka, klik kanan untuk melepas", "Click to open, right-click to unpin"));
        Avalonia.Automation.AutomationProperties.SetName(tile, L.T("Buka ", "Open ") + name);
        tile.PointerEntered += (_, _) => tile.RenderTransform = new ScaleTransform(1.07, 1.07);
        tile.PointerExited += (_, _) => tile.RenderTransform = null;
        tile.PointerReleased += (_, e) =>
        {
            e.Handled = true;
            if (e.InitialPressMouseButton == MouseButton.Right)
            {
                Settings.Current.Pins.RemoveAll(x => string.Equals(x, path, StringComparison.OrdinalIgnoreCase));
                Settings.Save();
                BuildControl();
                Apply();
                return;
            }
            if (e.InitialPressMouseButton != MouseButton.Left) return;
            try { OpenFile(path); CloseControl(); } catch (Exception ex) { Dbg("pin open: " + ex.Message); }
        };
        tile.PointerPressed += (_, e) => e.Handled = true;
        return tile;
    }

    // ================= Unduhan yang sedang berjalan =================
    private DownloadActivity? _dl;
    private DownloadWatch? _dlWatch;

    private static string DlShort(DownloadActivity a) =>
        a.Speed > 1024 ? NetMeter.Fmt(a.Speed, L.Culture) : FmtSize(a.Bytes);

    private void OnDownloadActivity(DownloadActivity? a)
    {
        bool changed = (_dl == null) != (a == null);
        _dl = a;
        if (_active == InfoLayer) { UpdateExtras(false); Apply(); }
        else if (changed || _active == CompactLayer) Apply();
    }

    public void PreviewDownload(DownloadActivity a) { _dl = a; Apply(); }

    /// <summary>Nama panjang dipotong di tengah supaya awal dan jenis filenya tetap terlihat.</summary>
    private static string MidTrim(string s, int max)
    {
        if (s.Length <= max) return s;
        int tail = Math.Min(8, max / 3);
        return s[..(max - tail - 1)] + "…" + s[^tail..];
    }

    private void UpdateDownloadLine()
    {
        var a = _dl;
        bool on = a != null && Settings.Current.DownloadProgress;
        InfoDl.IsVisible = on;
        if (!on) return;
        // Kecepatan dan ukuran di depan, supaya tetap terlihat walau nama filenya panjang.
        string what = a!.Count > 1 ? L.T($"{a.Count} file", $"{a.Count} files") : (a.Name.Length > 0 ? MidTrim(a.Name, 26) : "");
        string speed = a.Speed > 1024 ? NetMeter.Fmt(a.Speed, L.Culture) + " · " : "";
        DlText.Text = speed + FmtSize(a.Bytes) + (what.Length > 0 ? " · " + what : "");
        ToolTip.SetTip(InfoDl, L.T("Sedang mengunduh ", "Downloading ") + (a.Count > 1 ? what : a.Name));
    }

    // ================= Cuaca per jam =================
    private IReadOnlyList<HourForecast>? _fcShown;

    private void UpdateForecast()
    {
        var hours = _weather?.Hours;
        bool on = Settings.Current.HourlyForecast && Settings.Current.WeatherReady && InfoWx.IsVisible && hours is { Count: > 0 };
        InfoForecast.IsVisible = on;
        if (!on || ReferenceEquals(hours, _fcShown)) return;
        _fcShown = hours;
        ForecastCells.Children.Clear();
        foreach (var h in hours!.Take(5))
        {
            var col = new StackPanel { Spacing = 3, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
            col.Children.Add(new TextBlock
            {
                Text = Settings.Current.Use12h ? h.Time.ToString("h tt", System.Globalization.CultureInfo.InvariantCulture) : L.Hm(h.Time),
                FontSize = 10.5, Foreground = new SolidColorBrush(Color.FromArgb(150, 255, 255, 255)), HorizontalAlignment = HorizontalAlignment.Center,
            });
            col.Children.Add(new WeatherIcon { Kind = h.Kind, IsDay = h.IsDay, Size = 16, HorizontalAlignment = HorizontalAlignment.Center });
            col.Children.Add(new TextBlock { Text = $"{Math.Round(h.Temp):0}°", FontSize = 12, FontWeight = FontWeight.SemiBold, HorizontalAlignment = HorizontalAlignment.Center });
            ForecastCells.Children.Add(col);
        }
    }
}
