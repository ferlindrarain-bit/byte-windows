using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Platform;
using ByteIsland.Services;

namespace ByteIsland;

public partial class App : Application
{
    /// <summary>True saat dipakai alat pratinjau (tanpa jendela dan ikon tray).</summary>
    public static bool PreviewMode { get; set; }

    private ISystemSource? _src;
    private IslandWindow? _win;
    private bool _userHidden;
    private TrayIcon? _tray;
    private NativeMenuItem? _startItem;
    private SettingsWindow? _settingsWin;

    /// <summary>Buka jendela Pengaturan (hanya satu yang terbuka).</summary>
    private void OpenSettings(string page)
    {
        if (_settingsWin != null)
        {
            _settingsWin.Go(page);
            _settingsWin.Activate();
            return;
        }
        var w = new SettingsWindow(page) { OnTryIsland = () => { if (_userHidden) SetHidden(false); _win?.View.ShowWelcome(); } };
        w.Closed += (_, _) => _settingsWin = null;
        _settingsWin = w;
        w.Show();
        w.Activate();
    }

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (!PreviewMode && ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            Settings.Load();
            CrashLog.InstallUi();
#if WINDOWS
            var src = new WindowsSource();
#else
            var src = new DemoSource();
#endif
            _src = src;
            _win = new IslandWindow(src);
            src.FullscreenChanged += fs =>
            {
                if (_userHidden) return;
                if (fs) _win.Hide(); else _win.ShowIsland();
            };
            _win.ShowIsland();
#if WINDOWS
            src.OwnWindow = _win.Handle;
            var win = _win;
            src.IslandSpan = () => win.ScreenSpan;
#endif
            src.Start();
#if !WINDOWS
            // Untuk uji di luar Windows: pura-pura ada jendela yang menutupi bagian atas layar.
            if (Environment.GetEnvironmentVariable("BYTE_DEMO_COVERED") == "1") src.RaiseTopCovered(true);
#endif
            StartupManager.RefreshPathIfEnabled();
            SetupTray(desktop);
            if (!Settings.Current.FirstRunDone)
            {
                // Pertama kali dijalankan: pulau menyapa, lalu jendela sambutan terbuka.
                Settings.Current.FirstRunDone = true;
                Settings.Save();
                Avalonia.Threading.DispatcherTimer.RunOnce(() => _win?.View.ShowWelcome(), TimeSpan.FromSeconds(1.2));
                Avalonia.Threading.DispatcherTimer.RunOnce(() => OpenSettings("home"), TimeSpan.FromSeconds(2.4));
            }
            desktop.Exit += (_, _) => _src?.Dispose();
        }
        base.OnFrameworkInitializationCompleted();
    }

    private void SetupTray(IClassicDesktopStyleApplicationLifetime desktop)
    {
        var icon = new WindowIcon(AssetLoader.Open(new Uri("avares://Byte/Assets/icon.ico")));
        var menu = new NativeMenu();

        var title = new NativeMenuItem("Byte") { IsEnabled = false };
        var hide = new NativeMenuItem("Sembunyikan Byte") { ToggleType = NativeMenuItemToggleType.CheckBox };
        hide.Click += (_, _) => { SetHidden(!_userHidden); hide.IsChecked = _userHidden; };

        var lyrics = new NativeMenuItem("Tampilkan lirik lagu")
        {
            ToggleType = NativeMenuItemToggleType.CheckBox,
            IsChecked = Settings.Current.LyricsEnabled,
        };
        lyrics.Click += (_, _) => { Settings.Current.LyricsEnabled = !Settings.Current.LyricsEnabled; Settings.Save(); };
        var settings = new NativeMenuItem("Pengaturan…");
        settings.Click += (_, _) => OpenSettings("general");

        menu.Add(title);
        menu.Add(settings);
        menu.Add(new NativeMenuItemSeparator());
        menu.Add(hide);
        menu.Add(lyrics);

        // Timer
        var timerMenu = new NativeMenu();
        foreach (var min in new[] { 1, 5, 10, 15, 25, 45, 60 })
        {
            var it = new NativeMenuItem($"{min} menit");
            it.Click += (_, _) => _win?.View.StartTimer(min);
            timerMenu.Add(it);
        }
        timerMenu.Add(new NativeMenuItemSeparator());
        var cancelTimer = new NativeMenuItem("Batalkan timer") { IsEnabled = false };
        cancelTimer.Click += (_, _) => _win?.View.CancelTimer();
        timerMenu.Add(cancelTimer);
        if (_win != null) _win.View.TimerChanged += () => cancelTimer.IsEnabled = _win.View.TimerRunning;
        menu.Add(new NativeMenuItem("Timer") { Menu = timerMenu });
        Settings.Changed += () => Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            lyrics.IsChecked = Settings.Current.LyricsEnabled;
            if (!Settings.Current.MeasureSmoothness && _tray != null) _tray.ToolTipText = "Byte";
            if (_startItem != null) _startItem.IsChecked = StartupManager.IsEnabled;
        });
        if (StartupManager.Supported)
        {
            var start = new NativeMenuItem("Mulai bersama Windows")
            {
                ToggleType = NativeMenuItemToggleType.CheckBox,
                IsChecked = StartupManager.IsEnabled,
            };
            start.Click += (_, _) =>
            {
                StartupManager.Set(!StartupManager.IsEnabled);
                start.IsChecked = StartupManager.IsEnabled;
            };
            _startItem = start;
            menu.Add(start);
        }
        menu.Add(new NativeMenuItemSeparator());
        var exit = new NativeMenuItem("Keluar");
        exit.Click += (_, _) => desktop.Shutdown();
        menu.Add(exit);

        var tray = new TrayIcon { Icon = icon, ToolTipText = "Byte", Menu = menu, IsVisible = true };
        _tray = tray;
        // Hasil ukur ditampilkan saat kursor diarahkan ke ikon Byte di tray.
        if (_win != null)
            _win.View.FrameStats += (fps, worst) =>
            {
                if (Settings.Current.MeasureSmoothness)
                    tray.ToolTipText = $"Byte: {fps:0} gambar per detik, jeda terlama {worst:0} ms";
            };
        tray.Clicked += (_, _) => { SetHidden(!_userHidden); hide.IsChecked = _userHidden; };

        // Ctrl+Alt+B: sembunyikan atau tampilkan Byte dari mana saja.
        Hotkey.Start(() => Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            SetHidden(!_userHidden);
            hide.IsChecked = _userHidden;
        }));
        if (Hotkey.Registered) hide.Header = "Sembunyikan Byte (Ctrl+Alt+B)";
        TrayIcon.SetIcons(this, new TrayIcons { tray });
    }

    private void SetHidden(bool hidden)
    {
        _userHidden = hidden;
        if (_win == null) return;
        if (hidden) _win.Hide(); else _win.ShowIsland();
    }
}
