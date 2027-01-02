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
    private static App? _self;
    /// <summary>Muat ulang kalender iCal sekarang (dari Pengaturan).</summary>
    public static void ReloadCalendar() => _self?._win?.View.ReloadCalendar();
    /// <summary>Tulisan menu tray diperbarui, misalnya setelah huruf tombol pintas diganti (7.0).</summary>
    public static void RelabelAll() => _self?.RelabelTray();
    private bool _userHidden;
    private TrayIcon? _tray;
    private NativeMenuItem? _startItem;
    private SettingsWindow? _settingsWin;
    private NativeMenuItem? _updateItem, _dndItem, _dndOff;
    private string? _updateUrl;

    /// <summary>Buka jendela Pengaturan (hanya satu yang terbuka).</summary>
    private void OpenSettings(string page)
    {
        if (_settingsWin != null)
        {
            _settingsWin.Go(page);
            _settingsWin.Activate();
            return;
        }
        var w = new SettingsWindow(page)
        {
            OnTryIsland = () => { if (_userHidden) SetHidden(false); _win?.View.ShowWelcome(); },
            OnTestNotice = () => { if (_userHidden) SetHidden(false); _win?.View.ShowTestNotice(); },
            OnUpdateFound = r => UpdateFound(r),
            OnInstallUpdate = r => StartUpdate(r),
            CanInstallUpdate = r => CanInstall(r),
            OnDnd = u => { UpdateDndMenu(); _win?.View.ShowDnd(u); },
            OnAction = key =>
            {
                if (_userHidden) SetHidden(false);
                switch (key)
                {
                    case "sleep": _win?.View.StartSleepTimer(Settings.Current.SleepMinutes); break;
                    case "sleep-off": _win?.View.CancelSleepTimer(); break;
                    case "alarm-test": _win?.View.PreviewAlarm(8); break;
                }
            },
        };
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
            _self = this;
            _win = new IslandWindow(src);
            src.FullscreenChanged += fs => { _fullscreen = fs; UpdateVisibility(); };
            _win.ShowIsland();
            // Sembunyikan Byte saat aplikasi tertentu sedang dipakai (diatur di Pengaturan).
            var appWatch = new Avalonia.Threading.DispatcherTimer(TimeSpan.FromSeconds(1), Avalonia.Threading.DispatcherPriority.Background, (_, _) =>
            {
                // Layar dikunci: lagu bisa dijeda (pilihan di Pengaturan).
                bool locked = ForegroundProcess() == "LockApp";
                if (locked && !_wasLocked && Settings.Current.PauseOnLock) _win?.View.PauseIfPlaying();
                _wasLocked = locked;
                bool match = ForegroundAppHidden();
                if (match != _appHidden) { _appHidden = match; UpdateVisibility(); }
            });
            appWatch.Start();
            desktop.ShutdownRequested += (_, _) => { try { Settings.Save(); } catch { } };
            if (Settings.Current.StartHidden && Settings.Current.FirstRunDone) Avalonia.Threading.DispatcherTimer.RunOnce(() => { SetHidden(true); if (_hideItem != null) _hideItem.IsChecked = true; }, TimeSpan.FromSeconds(0.3));
            _win.View.MenuAction = key =>
            {
                switch (key)
                {
                    case "settings": OpenSettings("general"); break;
                    case "hide": SetHidden(true); if (_hideItem != null) _hideItem.IsChecked = true; break;
                    case "dnd1h": SetDnd(DateTime.Now.AddHours(1)); break;
                    case "dndoff": SetDnd(null); break;
                    case "notes": if (_userHidden) SetHidden(false); _win?.ToggleNotes(); break;
                    case "launcher": if (_userHidden) SetHidden(false); _win?.ToggleLauncher(); break;
                    case "theme": SystemActions.ToggleDarkMode(); break;
                    case "lock": SystemActions.LockScreen(); break;
                    case "snip": SystemActions.Snip(); break;
                    case "control": if (_userHidden) SetHidden(false); _win?.View.ToggleControl(); break;
                    case "history": if (_userHidden) SetHidden(false); _win?.View.ToggleHistory(); break;
                    case "pick": PickColor(); break;
                    case "calc": if (_userHidden) SetHidden(false); _win?.OpenNotesWith("="); break;
                    case "settings-cc": OpenSettings("more"); break;
                    case "settings-more": OpenSettings("more"); break;
                    case "settings-extra": OpenSettings("extra"); break;
                    case "taskmgr": SystemActions.Run("taskmgr.exe"); break;
                    case "sound": SystemActions.Run("control.exe", "mmsys.cpl"); break;
                }
            };
#if WINDOWS
            src.OwnWindow = _win.Handle;
            var win = _win;
            src.IslandSpan = () => win.ScreenSpan;
            src.IslandRegion = () => win.RegionScreen;
#endif
            src.Start();
            if (!PreviewMode) MemoryTidy.Start();
#if !WINDOWS
            // Untuk uji di luar Windows: pura-pura ada jendela yang menutupi bagian atas layar.
            if (Environment.GetEnvironmentVariable("BYTE_DEMO_COVERED") == "1") src.RaiseTopCovered(true);
#endif
            StartupManager.RefreshPathIfEnabled();
            _desktop = desktop;
            Updater.CleanUp();
            SettingsWindow.OnRolledBack = () => Avalonia.Threading.DispatcherTimer.RunOnce(() => _desktop?.Shutdown(), TimeSpan.FromSeconds(0.5));
            // Kabar "apa yang baru": setelah pembaruan otomatis, atau saat Byte.exe versi baru
            // dijalankan untuk pertama kali (misalnya file lama diganti dengan tangan).
            var updatedArg = desktop.Args != null && Array.IndexOf(desktop.Args, Updater.UpdatedArg) >= 0;
            var newVersion = Settings.Current.FirstRunDone && Settings.Current.LastVersion != UpdateChecker.Current;
            if (updatedArg || newVersion)
                Avalonia.Threading.DispatcherTimer.RunOnce(() => _win?.View.ShowUpdated(UpdateChecker.Current, () => OpenSettings("home")), TimeSpan.FromSeconds(1.5));
            if (Settings.Current.LastVersion != UpdateChecker.Current)
            {
                Settings.Current.LastVersion = UpdateChecker.Current;
                Settings.Save();
            }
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

            // Periksa versi baru paling banyak sekali sehari, sesudah Byte berjalan sebentar.
            Avalonia.Threading.DispatcherTimer.RunOnce(() => _ = AutoCheckUpdate(), TimeSpan.FromSeconds(25));
            var upd = new Avalonia.Threading.DispatcherTimer(TimeSpan.FromHours(3), Avalonia.Threading.DispatcherPriority.Background,
                (_, _) => _ = AutoCheckUpdate());
            upd.Start();

            // Cuaca: ambil sekarang, lalu tiap 30 menit, dan saat kota atau satuan suhu diganti.
            _wxKey = WeatherKey();
            if (Settings.Current.WeatherReady && WeatherService.Cached(Settings.Current.WeatherLat, Settings.Current.WeatherLon, Settings.Current.WeatherUnit == "f") is { } cw)
                _win?.View.SetWeather(cw);
            _ = RefreshWeather();
            // Saat internet tersambung lagi, cuaca langsung diperbarui.
            src.InternetChanged += on => { if (on) _ = RefreshWeather(); };
            var wx = new Avalonia.Threading.DispatcherTimer(TimeSpan.FromMinutes(30), Avalonia.Threading.DispatcherPriority.Background,
                (_, _) => _ = RefreshWeather());
            wx.Start();
            Settings.Changed += () => Avalonia.Threading.Dispatcher.UIThread.Post(() =>
            {
                var k = WeatherKey();
                if (k == _wxKey) return;
                _wxKey = k;
                _ = RefreshWeather(force: true);
            });
        }
        base.OnFrameworkInitializationCompleted();
    }

    private string _wxKey = "";
    private int _wxGen;
    private static string WeatherKey() => Settings.Current.WeatherReady
        ? $"{Settings.Current.WeatherLat}|{Settings.Current.WeatherLon}|{Settings.Current.WeatherUnit}" : "off";

    private async System.Threading.Tasks.Task RefreshWeather(bool force = false)
    {
        int gen = ++_wxGen;
        var s = Settings.Current;
        if (!s.WeatherReady) { _win?.View.SetWeather(null); return; }
#if !WINDOWS
        // Di luar Windows (uji dan rekaman): cuaca contoh, tanpa internet.
        if (Environment.GetEnvironmentVariable("BYTE_DEMO_WEATHER") is { } demo)
        {
            _win?.View.SetWeather(WeatherService.Demo(Enum.TryParse<WeatherKind>(demo, out var k) ? k : WeatherKind.PartCloud));
            return;
        }
#endif
        // Saat Penghemat baterai menyala, cuaca cukup diambil tiap satu jam.
        if (!force && _win?.View.SaverOn == true && _win.View.WeatherAge is { } fresh && fresh < TimeSpan.FromMinutes(55)) return;
        var w = await WeatherService.CurrentAsync(s.WeatherLat, s.WeatherLon, s.WeatherUnit == "f");
        if (gen != _wxGen) return;
        // Kalau gagal (misalnya internet putus), cuaca lama tetap tampil paling lama 3 jam.
        // Kualitas udara, permintaan terpisah ke Open-Meteo dengan koordinat kota yang sama.
        if (w != null && s.AirQuality)
        {
            int aqi = await WeatherService.AqiAsync(s.WeatherLat, s.WeatherLon);
            if (gen != _wxGen) return;
            if (aqi >= 0) w = w with { Aqi = aqi };
        }
        if (w != null) _win?.View.SetWeather(w);
        else if (_win?.View.WeatherAge is { } age && age > TimeSpan.FromHours(3)) _win.View.SetWeather(null);
    }

    private void SetupTray(IClassicDesktopStyleApplicationLifetime desktop)
    {
        var icon = new WindowIcon(AssetLoader.Open(new Uri("avares://ByteIsland/Assets/icon.ico")));
        var menu = new NativeMenu();

        var title = new NativeMenuItem("ByteIsland") { IsEnabled = false };
        var hide = new NativeMenuItem() { ToggleType = NativeMenuItemToggleType.CheckBox };
        Label(hide, () => Hotkey.Registered ? L.T("Sembunyikan ByteIsland (Ctrl+Alt+B)", "Hide ByteIsland (Ctrl+Alt+B)") : L.T("Sembunyikan ByteIsland", "Hide ByteIsland"));
        hide.Click += (_, _) => { SetHidden(!_userHidden); hide.IsChecked = _userHidden; };
        _hideItem = hide;

        var lyrics = new NativeMenuItem()
        {
            ToggleType = NativeMenuItemToggleType.CheckBox,
            IsChecked = Settings.Current.LyricsEnabled,
        };
        Label(lyrics, () => L.T("Tampilkan lirik lagu", "Show song lyrics"));
        lyrics.Click += (_, _) => { Settings.Current.LyricsEnabled = !Settings.Current.LyricsEnabled; Settings.Save(); };
        var settings = new NativeMenuItem();
        Label(settings, () => L.T("Pengaturan…", "Settings…"));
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
            var it = new NativeMenuItem();
            Label(it, () => L.T($"{min} menit", min == 1 ? "1 minute" : $"{min} minutes"));
            it.Click += (_, _) => _win?.View.StartTimer(min);
            timerMenu.Add(it);
        }
        timerMenu.Add(new NativeMenuItemSeparator());
        var focus = new NativeMenuItem();
        Label(focus, () => L.T($"Mode fokus ({Settings.Current.FocusMinutes} + {Settings.Current.BreakMinutes} menit)", $"Focus mode ({Settings.Current.FocusMinutes} + {Settings.Current.BreakMinutes} min)"));
        focus.Click += (_, _) => _win?.View.StartFocus();
        timerMenu.Add(focus);
        timerMenu.Add(new NativeMenuItemSeparator());
        var cancelTimer = new NativeMenuItem() { IsEnabled = false };
        Label(cancelTimer, () => L.T("Batalkan timer", "Cancel timer"));
        cancelTimer.Click += (_, _) => _win?.View.CancelTimer();
        timerMenu.Add(cancelTimer);
        if (_win != null) _win.View.TimerChanged += () => cancelTimer.IsEnabled = _win.View.TimerRunning;
        menu.Add(new NativeMenuItem("Timer") { Menu = timerMenu });

        // Lagu: pengatur waktu tidur dan salin judul.
        var musicMenu = new NativeMenu();
        foreach (var min in new[] { 15, 30, 45, 60, 90 })
        {
            var it = new NativeMenuItem();
            Label(it, () => L.T($"Hentikan lagu setelah {min} menit", $"Stop music after {min} minutes"));
            it.Click += (_, _) => { if (_userHidden) SetHidden(false); _win?.View.StartSleepTimer(min); };
            musicMenu.Add(it);
        }
        var sleepOff = new NativeMenuItem();
        Label(sleepOff, () => L.T("Batalkan pengatur waktu tidur", "Cancel sleep timer"));
        sleepOff.Click += (_, _) => _win?.View.CancelSleepTimer();
        musicMenu.Add(sleepOff);
        musicMenu.Add(new NativeMenuItemSeparator());
        var copyTrack = new NativeMenuItem();
        Label(copyTrack, () => L.T("Salin judul lagu", "Copy song title"));
        copyTrack.Click += (_, _) => _win?.View.CopyTrackTitle();
        musicMenu.Add(copyTrack);
        var musicRoot = new NativeMenuItem { Menu = musicMenu };
        Label(musicRoot, () => L.T("Lagu", "Music"));
        menu.Add(musicRoot);

        // Bisukan mikrofon untuk semua aplikasi.
        var mic = new NativeMenuItem() { ToggleType = NativeMenuItemToggleType.CheckBox, IsChecked = _src?.MicMuted == true };
        Label(mic, () => L.T("Bisukan mikrofon (Ctrl+Alt+M)", "Mute microphone (Ctrl+Alt+M)"));
        mic.Click += (_, _) => _win?.View.ToggleMic();
        if (_win != null) _win.View.MicMuteChanged += m => mic.IsChecked = m;
        menu.Add(mic);

        // Pusat Kontrol.
        var cc = new NativeMenuItem();
        Label(cc, () => L.T("Pusat Kontrol (Ctrl+Alt+C)", "Control Center (Ctrl+Alt+C)"));
        cc.Click += (_, _) => { if (_userHidden) SetHidden(false); _win?.View.ToggleControl(); };
        menu.Add(cc);

        // Riwayat pemberitahuan dan pengambil warna.
        var hist = new NativeMenuItem();
        Label(hist, () => L.T("Riwayat pemberitahuan (Ctrl+Alt+H)", "Notice history (Ctrl+Alt+H)"));
        hist.Click += (_, _) => { if (_userHidden) SetHidden(false); _win?.View.ToggleHistory(); };
        menu.Add(hist);
        var pick = new NativeMenuItem();
        Label(pick, () => L.T("Ambil warna di layar (Ctrl+Alt+P)", "Pick a color on screen (Ctrl+Alt+P)"));
        pick.Click += (_, _) => PickColor();
        menu.Add(pick);

        // Riwayat salinan.
        var clip = new NativeMenuItem();
        Label(clip, () => L.T("Riwayat salinan (Ctrl+Alt+V)", "Clipboard history (Ctrl+Alt+V)"));
        clip.Click += (_, _) => { if (_userHidden) SetHidden(false); _win?.View.ToggleClipHistory(); };
        menu.Add(clip);

        // Baru di 5.0: kalender dan lagu hari ini juga ada di menu tray.
        var cal = new NativeMenuItem();
        Label(cal, () => L.T("Kalender (Ctrl+Alt+K)", "Calendar (Ctrl+Alt+K)"));
        cal.Click += (_, _) => { if (_userHidden) SetHidden(false); _win?.View.TogglePanel(IslandView.PanelKind.Calendar); };
        menu.Add(cal);
        var songs = new NativeMenuItem();
        Label(songs, () => L.T("Lagu hari ini (Ctrl+Alt+L)", "Songs today (Ctrl+Alt+L)"));
        songs.Click += (_, _) => { if (_userHidden) SetHidden(false); _win?.View.TogglePanel(IslandView.PanelKind.Songs); };
        menu.Add(songs);
        var acts = new NativeMenuItem();
        Label(acts, () => L.T("Aktivitas (Ctrl+Alt+A)", "Activities (Ctrl+Alt+A)"));
        acts.Click += (_, _) => { if (_userHidden) SetHidden(false); _win?.View.TogglePanel(IslandView.PanelKind.Activities); };
        menu.Add(acts);
        var launch = new NativeMenuItem();
        Label(launch, () => L.T("Peluncur (Ctrl+Alt+R)", "Launcher (Ctrl+Alt+R)"));
        launch.Click += (_, _) => { if (_userHidden) SetHidden(false); _win?.ToggleLauncher(); };
        menu.Add(launch);
        var mon = new NativeMenuItem();
        Label(mon, () => L.T("Pemantau sistem (Ctrl+Alt+G)", "System monitor (Ctrl+Alt+G)"));
        mon.Click += (_, _) => { if (_userHidden) SetHidden(false); _win?.View.TogglePanel(IslandView.PanelKind.Monitor); };
        menu.Add(mon);

        // Jangan Ganggu: pemberitahuan kecil disembunyikan untuk sementara.
        var dndMenu = new NativeMenu();
        foreach (var (label, get) in new (Func<string>, Func<DateTime>)[]
                 {
                     (() => L.T("Selama 1 jam", "For 1 hour"), () => DateTime.Now.AddHours(1)),
                     (() => L.T("Selama 3 jam", "For 3 hours"), () => DateTime.Now.AddHours(3)),
                     (() => L.T("Sampai besok pagi", "Until tomorrow morning"), NextMorning),
                 })
        {
            var it = new NativeMenuItem();
            Label(it, label);
            it.Click += (_, _) => SetDnd(get());
            dndMenu.Add(it);
        }
        dndMenu.Add(new NativeMenuItemSeparator());
        _dndOff = new NativeMenuItem();
        Label(_dndOff, () => L.T("Matikan", "Turn off"));
        _dndOff.Click += (_, _) => SetDnd(null);
        dndMenu.Add(_dndOff);
        _dndItem = new NativeMenuItem() { Menu = dndMenu };
        menu.Add(_dndItem);
        UpdateDndMenu();
        var dndWatch = new Avalonia.Threading.DispatcherTimer(TimeSpan.FromSeconds(20), Avalonia.Threading.DispatcherPriority.Background,
            (_, _) => UpdateDndMenu());
        dndWatch.Start();
        Settings.Changed += () => Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            lyrics.IsChecked = Settings.Current.LyricsEnabled;
            if (!Settings.Current.MeasureSmoothness && _tray != null) _tray.ToolTipText = "ByteIsland";
            if (_startItem != null) _startItem.IsChecked = StartupManager.IsEnabled;
            UpdateDndMenu();
            if (L.Resolve(Settings.Current.Language) != _menuLang) RelabelTray();
            else foreach (var (item, text) in _labels) item.Header = text();
        });
        if (StartupManager.Supported)
        {
            var start = new NativeMenuItem()
            {
                ToggleType = NativeMenuItemToggleType.CheckBox,
                IsChecked = StartupManager.IsEnabled,
            };
            start.Click += (_, _) =>
            {
                StartupManager.Set(!StartupManager.IsEnabled);
                start.IsChecked = StartupManager.IsEnabled;
            };
            Label(start, () => L.T("Mulai bersama Windows", "Start with Windows"));
            _startItem = start;
            menu.Add(start);
        }
        menu.Add(new NativeMenuItemSeparator());
        _updateItem = new NativeMenuItem() { IsVisible = false };
        Label(_updateItem, () => _updateVersion == null ? L.T("Unduh versi baru…", "Download new version…")
            : _update != null && CanInstall(_update) ? L.T($"Perbarui ke ByteIsland {_updateVersion}", $"Update to ByteIsland {_updateVersion}")
            : L.T($"Unduh ByteIsland {_updateVersion}…", $"Download ByteIsland {_updateVersion}…"));
        _updateItem.Click += (_, _) =>
        {
            if (_update != null) StartUpdate(_update);
            else UpdateChecker.OpenPage(_updateUrl);
        };
        menu.Add(_updateItem);
        _skipItem = new NativeMenuItem() { IsVisible = false };
        Label(_skipItem, () => L.T("Lewati versi ini", "Skip this version"));
        _skipItem.Click += (_, _) =>
        {
            Settings.Current.SkipVersion = _updateVersion;
            Settings.Save();
            if (_updateItem != null) _updateItem.IsVisible = false;
            _skipItem.IsVisible = false;
        };
        menu.Add(_skipItem);
        var checkNow = new NativeMenuItem();
        Label(checkNow, () => L.T("Periksa pembaruan sekarang", "Check for updates now"));
        checkNow.Click += async (_, _) =>
        {
            var r = await UpdateChecker.CheckAsync();
            if (!r.Ok) { _win?.View.ShowUpdateCheck(false, null); return; }
            Settings.Current.LastUpdateCheck = DateTime.Now;
            Settings.Save();
            if (r.Newer) { Settings.Current.SkipVersion = null; UpdateFound(r); }
            else _win?.View.ShowUpdateCheck(true, null);
        };
        menu.Add(checkNow);
        var notesText = new NativeMenuItem();
        Label(notesText, () => L.T("Buka catatan sebagai teks", "Open notes as text"));
        notesText.Click += (_, _) => _win?.View.OpenNotesAsText();
        menu.Add(notesText);
        var exit = new NativeMenuItem();
        Label(exit, () => L.T("Keluar", "Quit"));
        exit.Click += (_, _) => desktop.Shutdown();
        menu.Add(exit);

        var tray = new TrayIcon { Icon = icon, ToolTipText = "ByteIsland", Menu = menu, IsVisible = true };
        _tray = tray;
        // Hasil ukur ditampilkan saat kursor diarahkan ke ikon Byte di tray.
        if (_win != null)
            _win.View.FrameStats += (fps, worst) =>
            {
                if (Settings.Current.MeasureSmoothness)
                    tray.ToolTipText = L.T($"ByteIsland: {fps:0} gambar per detik, jeda terlama {worst:0} ms", $"ByteIsland: {fps:0} frames per second, longest pause {worst:0} ms");
            };
        tray.Clicked += (_, _) => { SetHidden(!_userHidden); hide.IsChecked = _userHidden; };

        // Baru di 3.0: Ctrl+Alt+Spasi, Ctrl+Alt+P, dan Ctrl+Alt+H.
        Hotkey.OnOpen = () => Avalonia.Threading.Dispatcher.UIThread.Post(() => { if (_userHidden) SetHidden(false); _win?.View.ToggleOpenByKey(); });
        Hotkey.OnPick = () => Avalonia.Threading.Dispatcher.UIThread.Post(PickColor);
        Hotkey.OnHistory = () => Avalonia.Threading.Dispatcher.UIThread.Post(() => { if (_userHidden) SetHidden(false); _win?.View.ToggleHistory(); });
        Hotkey.OnStopwatch = () => Avalonia.Threading.Dispatcher.UIThread.Post(() => { if (_userHidden) SetHidden(false); if (_win == null) return; if (_win.View.StopwatchActive) _win.View.StopStopwatch(); else _win.View.StartStopwatch(); });
        Hotkey.OnCalendar = () => Avalonia.Threading.Dispatcher.UIThread.Post(() => { if (_userHidden) SetHidden(false); _win?.View.TogglePanel(IslandView.PanelKind.Calendar); });
        Hotkey.OnSongs = () => Avalonia.Threading.Dispatcher.UIThread.Post(() => { if (_userHidden) SetHidden(false); _win?.View.TogglePanel(IslandView.PanelKind.Songs); });
        Hotkey.OnActivities = () => Avalonia.Threading.Dispatcher.UIThread.Post(() => { if (_userHidden) SetHidden(false); _win?.View.TogglePanel(IslandView.PanelKind.Activities); });
        Hotkey.OnMonitor = () => Avalonia.Threading.Dispatcher.UIThread.Post(() => { if (_userHidden) SetHidden(false); _win?.View.TogglePanel(IslandView.PanelKind.Monitor); });
        Hotkey.OnLauncher = () => Avalonia.Threading.Dispatcher.UIThread.Post(() => { if (_userHidden) SetHidden(false); _win?.ToggleLauncher(); });
        Hotkey.OnTimer = () => Avalonia.Threading.Dispatcher.UIThread.Post(() => { if (_userHidden) SetHidden(false); _win?.View.StartTimer(Settings.Current.TimerMinutes); });
        // Ctrl+Alt+B: sembunyikan atau tampilkan Byte dari mana saja.
        if (Settings.Current.HotkeysOn)
        Hotkey.Start(() => Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            SetHidden(!_userHidden);
            hide.IsChecked = _userHidden;
        }),
        // Ctrl+Alt+M: bisukan atau aktifkan mikrofon.
        () => Avalonia.Threading.Dispatcher.UIThread.Post(() => _win?.View.ToggleMic()),
        // Ctrl+Alt+V: riwayat salinan.
        () => Avalonia.Threading.Dispatcher.UIThread.Post(() => { if (_userHidden) SetHidden(false); _win?.View.ToggleClipHistory(); }),
        // Ctrl+Alt+F: mode fokus (atau batalkan kalau sedang berjalan).
        () => Avalonia.Threading.Dispatcher.UIThread.Post(() => { if (_userHidden) SetHidden(false); _win?.View.ToggleFocus(); }),
        // Ctrl+Alt+N: catatan cepat.
        () => Avalonia.Threading.Dispatcher.UIThread.Post(() => { if (_userHidden) SetHidden(false); _win?.ToggleNotes(); }),
        // Ctrl+Alt+C: Pusat Kontrol.
        () => Avalonia.Threading.Dispatcher.UIThread.Post(() => { if (_userHidden) SetHidden(false); _win?.View.ToggleControl(); }));
        RelabelTray();
        TrayIcon.SetIcons(this, new TrayIcons { tray });
    }

    // ---------------- Bahasa menu tray ----------------
    private readonly System.Collections.Generic.List<(NativeMenuItem Item, Func<string> Text)> _labels = new();
    private string _menuLang = "";
    private string? _updateVersion;

    private void Label(NativeMenuItem item, Func<string> text)
    {
        _labels.Add((item, text));
        item.Header = text();
    }

    private void RelabelTray()
    {
        _menuLang = L.Resolve(Settings.Current.Language);
        foreach (var (item, text) in _labels) item.Header = text();
        UpdateDndMenu();
    }

    // ---------------- Versi baru ----------------
    private async System.Threading.Tasks.Task AutoCheckUpdate()
    {
        if (PreviewMode || !Settings.Current.CheckUpdates) return;
        if ((DateTime.Now - Settings.Current.LastUpdateCheck).TotalHours < 20) return;
        var r = await UpdateChecker.CheckAsync();
        if (!r.Ok) return;
        Settings.Current.LastUpdateCheck = DateTime.Now;
        Settings.Save();
        if (r.Newer) UpdateFound(r);
    }

    private void UpdateFound(UpdateChecker.Result r)
    {
        if (!r.Newer) return;
        if (Settings.Current.SkipVersion == r.Latest) return;
        if (_skipItem != null) _skipItem.IsVisible = true;
        _updateUrl = r.Url;
        if (_updateItem != null)
        {
            _updateVersion = r.Latest;
            RelabelTray();
            _updateItem.IsVisible = true;
        }
        _update = r;
        _win?.View.ShowUpdate(r.Latest, CanInstall(r), () => StartUpdate(r));
    }

    private UpdateChecker.Result? _update;
    private NativeMenuItem? _skipItem;
    private NativeMenuItem? _hideItem;
    private bool _updating;
    private IClassicDesktopStyleApplicationLifetime? _desktop;

    private static bool CanInstall(UpdateChecker.Result r) => r.ZipUrl != null && Updater.Supported;

    /// <summary>Pembaruan sekali klik. Kalau tidak bisa, halaman unduhan dibuka seperti dulu.</summary>
    private async void StartUpdate(UpdateChecker.Result r)
    {
        if (_updating) return;
        if (!CanInstall(r)) { UpdateChecker.OpenPage(r.Url); return; }
        _updating = true;
        if (_userHidden) SetHidden(false);
        _win?.View.ShowUpdateProgress(r.Latest, 0, false);
        var outcome = await Updater.InstallAsync(r.ZipUrl!, r.Latest,
            p => Avalonia.Threading.Dispatcher.UIThread.Post(() => _win?.View.ShowUpdateProgress(r.Latest, p, false)), r.Sha256);
        if (outcome == Updater.Outcome.Restarting)
        {
            _win?.View.ShowUpdateProgress(r.Latest, 1, true);
            // Beri waktu sebentar supaya pesan "memasang" terlihat, lalu tutup Byte lama.
            Avalonia.Threading.DispatcherTimer.RunOnce(() => _desktop?.Shutdown(), TimeSpan.FromSeconds(1.2));
            return;
        }
        _updating = false;
        _win?.View.ShowUpdateFailed();
        UpdateChecker.OpenPage(r.Url);
    }

    // ---------------- Jangan Ganggu ----------------
    private void SetDnd(DateTime? until)
    {
        if (until == null && Settings.Current.DndScheduledNow) Settings.Current.DndOffUntil = Settings.Current.ScheduleEnd;
        Settings.Current.DndUntil = until;
        Settings.Save();
        UpdateDndMenu();
        _win?.View.ShowDnd(until);
    }

    private void UpdateDndMenu()
    {
        if (_dndItem == null || _dndOff == null) return;
        bool on = Settings.Current.DndActive;
        _dndItem.Header = on ? L.T($"Jangan ganggu (sampai {L.Hm(Settings.Current.DndUntil!.Value)})", $"Do not disturb (until {L.Hm(Settings.Current.DndUntil!.Value)})") : L.T("Jangan ganggu", "Do not disturb");
        _dndOff.IsEnabled = on;
    }

    /// <summary>Pukul 07.00 berikutnya.</summary>
    private static DateTime NextMorning()
    {
        var t = DateTime.Today.AddHours(7);
        return t > DateTime.Now ? t : t.AddDays(1);
    }

    private void SetHidden(bool hidden)
    {
        _userHidden = hidden;
        UpdateVisibility();
    }

    private bool _fullscreen, _appHidden;

    /// <summary>Tampilkan atau sembunyikan pulau: disembunyikan sendiri, layar penuh, atau aplikasi dalam daftar.</summary>
    private void UpdateVisibility()
    {
        if (_win == null) return;
        bool hide = _userHidden || _fullscreen || _appHidden;
        if (hide) _win.Hide(); else _win.ShowIsland();
        // Selama tidak terlihat, pemantauan yang tidak perlu ikut berhenti supaya hemat daya.
        _win.View.SetPaused(hide);
    }

    private bool _wasLocked;

    /// <summary>Nama proses aplikasi yang sedang di depan, tanpa .exe.</summary>
    private static string? ForegroundProcess()
    {
#if WINDOWS
        try
        {
            var h = Native.GetForegroundWindow();
            if (h == IntPtr.Zero) return null;
            Native.GetWindowThreadProcessId(h, out uint pid);
            if (pid == 0) return null;
            using var p = System.Diagnostics.Process.GetProcessById((int)pid);
            return p.ProcessName;
        }
        catch { return null; }
#else
        return null;
#endif
    }

    /// <summary>Apakah aplikasi yang sedang di depan ada di daftar "sembunyikan ByteIsland" di Pengaturan.</summary>
    private static bool ForegroundAppHidden()
    {
        var list = Settings.Current.HideApps;
        if (list == null || list.Count == 0) return false;
#if !WINDOWS
        return false;
#else
        try
        {
            var h = Native.GetForegroundWindow();
            if (h == IntPtr.Zero) return false;
            Native.GetWindowThreadProcessId(h, out uint pid);
            if (pid == 0 || pid == (uint)Environment.ProcessId) return false;
            using var p = System.Diagnostics.Process.GetProcessById((int)pid);
            var name = p.ProcessName;
            foreach (var n in list)
            {
                var t = n.Trim();
                if (t.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) t = t[..^4];
                if (t.Length > 0 && string.Equals(t, name, StringComparison.OrdinalIgnoreCase)) return true;
            }
        }
        catch { }
        return false;
#endif
    }

    /// <summary>Pengambil warna: warna di bawah kursor disalin sebagai kode HEX.</summary>
    private void PickColor()
    {
        var c = ColorPicker.AtCursor();
        if (c == null || _win == null) return;
        if (_userHidden) SetHidden(false);
        _win.View.ShowPickedColor(Avalonia.Media.Color.FromRgb(c.Value.R, c.Value.G, c.Value.B));
    }
}
