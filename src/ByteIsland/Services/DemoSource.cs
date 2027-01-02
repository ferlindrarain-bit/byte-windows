using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace ByteIsland.Services;

/// <summary>Data contoh, dipakai di luar Windows (untuk pratinjau).</summary>
public sealed class DemoSource : ISystemSource
{
    public event Action<MediaInfo?>? MediaChanged;
    public event Action<double, bool>? VolumeChanged;
    public event Action<int>? BrightnessChanged;
    public event Action<BatteryInfo>? BatteryChanged;
    public event Action<bool>? CapsLockChanged;
    public event Action<bool>? FullscreenChanged;
    public event Action<bool>? TopCoveredChanged;
    public event Action<PrivacyInfo>? PrivacyChanged;
    public event Action<bool>? InternetChanged;
    public event Action<ClipInfo>? ClipboardChanged;
    public event Action<FileNotice>? FileArrived;
    public event Action<DeviceInfo>? DeviceChanged;
    public event Action<bool>? MicMuteChanged;
    public event Action<DriveNotice>? DriveChanged;
    public event Action<bool>? NumLockChanged;
    public void RaiseDrive(DriveNotice d) => DriveChanged?.Invoke(d);
    public void RaiseNumLock(bool on) => NumLockChanged?.Invoke(on);
    public event Action<bool>? ScrollLockChanged;
    public void RaiseScrollLock(bool on) => ScrollLockChanged?.Invoke(on);
    public event Action<string>? KeyboardLayoutChanged;
    public event Action<bool>? BatterySaverChanged;
    public void RaiseKeyboard(string name) => KeyboardLayoutChanged?.Invoke(name);
    public void RaiseSaver(bool on) => BatterySaverChanged?.Invoke(on);
    public double MicLevel => 0.35 + 0.3 * Math.Sin((DateTime.Now - _t0).TotalSeconds * 7) * Math.Sin((DateTime.Now - _t0).TotalSeconds * 2.3);
    public bool MicMuted { get; private set; }
    public bool MicAvailable => true;
    public void SetMicMuted(bool muted)
    {
        if (muted == MicMuted) return;
        MicMuted = muted;
        MicMuteChanged?.Invoke(muted);
    }
    public void RaiseDevice(DeviceInfo d) => DeviceChanged?.Invoke(d);
    public void RaiseInternet(bool on) => InternetChanged?.Invoke(on);
    public void RaiseClipboard(ClipInfo c) => ClipboardChanged?.Invoke(c);
    public void RaiseFile(FileNotice n) => FileArrived?.Invoke(n);
    private FolderWatcher? _downloads, _shots;
    public void RaisePrivacy(PrivacyInfo p) => PrivacyChanged?.Invoke(p);

    public MediaInfo? CurrentMedia { get; private set; }
    // Pratinjau 7.0: dua pemutar contoh, supaya pilihan pemutar bisa dilihat.
    public event Action? MediaSourcesChanged;
    public System.Collections.Generic.IReadOnlyList<MediaSourceInfo> MediaSources { get; private set; } = Array.Empty<MediaSourceInfo>();
    public string? PickedMediaApp { get; private set; }
    public void PickMediaSource(string? appId) { PickedMediaApp = appId; MediaSourcesChanged?.Invoke(); }
    public void SetDemoSources(params MediaSourceInfo[] list) { MediaSources = list; MediaSourcesChanged?.Invoke(); }
    public BatteryInfo Battery { get; private set; } = new(true, 76, false, false);
    private readonly DateTime _t0 = DateTime.Now;
    public SystemStats? ReadStats()
    {
        double t = (DateTime.Now - _t0).TotalSeconds;
        return new SystemStats(23 + 9 * Math.Sin(t / 3), 58 + 2 * Math.Sin(t / 11), 9.3, 16, 1.4e6 + 3e5 * Math.Sin(t / 2), 9e4);
    }
    public double IdleSeconds => 0;
    public string? NetworkName => "WiFi Rumah";
    public event Action<string>? OutputDeviceChanged;
    public event Action<string>? NetworkNameChanged;
    public bool SpeakerMuted { get; private set; }
    public void ToggleSpeakerMute() { SpeakerMuted = !SpeakerMuted; VolumeChanged?.Invoke(Volume, SpeakerMuted); }
    public void RaiseOutput(string name) => OutputDeviceChanged?.Invoke(name);
    public void RaiseNetworkName(string name) => NetworkNameChanged?.Invoke(name);

    public void Start()
    {
        CurrentMedia = Track(0, 83);
        MediaChanged?.Invoke(CurrentMedia);
        BatteryChanged?.Invoke(Battery);

        // Di luar Windows tetap mengawasi folder Unduhan, supaya fitur ini bisa dicoba.
        _downloads = FolderWatcher.TryStart(FolderWatcher.DownloadsFolder, false);
        _shots = FolderWatcher.TryStart(FolderWatcher.ScreenshotsFolder, true);
        if (_downloads != null) _downloads.Arrived += n => Avalonia.Threading.Dispatcher.UIThread.Post(() => FileArrived?.Invoke(n));
        if (_shots != null) _shots.Arrived += n => Avalonia.Threading.Dispatcher.UIThread.Post(() => FileArrived?.Invoke(n));
        if (Environment.GetEnvironmentVariable("BYTE_DEMO_BEAT") == "1")
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            _beat = new Avalonia.Threading.DispatcherTimer(TimeSpan.FromMilliseconds(30), Avalonia.Threading.DispatcherPriority.Background,
                (_, _) => { if (AudioMeter.Wanted) PushDemoBeat(clock.Elapsed.TotalSeconds); });
            _beat.Start();
        }
    }
    private Avalonia.Threading.DispatcherTimer? _beat;

    /// <summary>Untuk pratinjau dan video demo: denyut suara buatan 118 ketukan per menit.</summary>
    public static void PushDemoBeat(double seconds)
    {
        double beat = seconds * 118 / 60.0;
        double ph = beat - Math.Floor(beat);
        double kickEnv = Math.Exp(-ph * 7);
        double half = beat * 2 - Math.Floor(beat * 2);
        double hat = 0.25 * Math.Exp(-half * 12);
        double bed = 0.32 + 0.08 * Math.Sin(seconds * 2.1);
        double l = Math.Clamp(bed + 0.55 * kickEnv + hat, 0, 1);
        double r = Math.Clamp(bed * 0.92 + 0.5 * kickEnv + hat * 1.2 + 0.05 * Math.Sin(seconds * 5.3), 0, 1);
        AudioMeter.Push(l * 0.6, r * 0.6);
    }

    public void SetMedia(MediaInfo? m) { CurrentMedia = m; MediaChanged?.Invoke(m); }
    public void RaiseVolume(double v, bool muted = false) => VolumeChanged?.Invoke(v, muted);
    public void RaiseBrightness(int b) => BrightnessChanged?.Invoke(b);
    public void RaiseBattery(BatteryInfo b) { Battery = b; BatteryChanged?.Invoke(b); }
    public void RaiseCaps(bool on) => CapsLockChanged?.Invoke(on);
    public void RaiseFullscreen(bool f) => FullscreenChanged?.Invoke(f);
    public void RaiseTopCovered(bool c) => TopCoveredChanged?.Invoke(c);

    public Task PlayPauseAsync()
    {
        if (CurrentMedia is { } m) SetMedia(Copy(m, playing: !m.IsPlaying));
        return Task.CompletedTask;
    }

    private static MediaInfo Copy(MediaInfo m, bool? playing = null, bool? shuffle = null, int? repeat = null) => new()
    {
        Title = m.Title, Artist = m.Artist, Album = m.Album, AppName = m.AppName, Thumbnail = m.Thumbnail, AppId = m.AppId,
        IsPlaying = playing ?? m.IsPlaying, Position = m.CurrentPosition, Duration = m.Duration,
        PositionUpdatedAt = DateTimeOffset.Now, CanSkip = m.CanSkip, Shuffle = shuffle ?? m.Shuffle, Repeat = repeat ?? m.Repeat,
    };

    public Task ToggleShuffleAsync()
    {
        if (CurrentMedia is { Shuffle: { } sh } m) SetMedia(Copy(m, shuffle: !sh));
        return Task.CompletedTask;
    }

    public Task CycleRepeatAsync()
    {
        if (CurrentMedia is { Repeat: { } r } m) SetMedia(Copy(m, repeat: r == 0 ? 2 : r == 2 ? 1 : 0));
        return Task.CompletedTask;
    }

    public void SetVolume(double level)
    {
        _demoVol = Math.Clamp(level, 0, 1);
        VolumeChanged?.Invoke(_demoVol, false);
    }
    // Daftar lagu contoh (judul dan artis rekaan), supaya geser ganti lagu bisa dicoba.
    private int _track;
    private static MediaInfo Track(int i, double pos)
    {
        var (title, artist, dur) = i switch
        {
            1 => (L.T("Pagi di Ladang Teh", "Tea Fields at Dawn"), L.T("Sora dan Teman", "Sora and Friends"), 187),
            2 => (L.T("Neon Pukul Dua", "Neon at Two"), L.T("Kota Tanpa Tidur", "Sleepless City"), 236),
            _ => (L.T("Senja di Pelabuhan", "Harbor Sunset"), L.T("Orkes Angin Selatan", "Southern Wind Orchestra"), 214),
        };
        return new MediaInfo
        {
            Title = title, Artist = artist, AppName = "Spotify", Thumbnail = MakeArt(i), IsPlaying = true,
            Position = TimeSpan.FromSeconds(pos), Duration = TimeSpan.FromSeconds(dur), PositionUpdatedAt = DateTimeOffset.Now,
            CanSkip = true, AppId = "SpotifyAB.SpotifyMusic_zpdnekdrzrea0!Spotify", Shuffle = false, Repeat = 0,
        };
    }
    public Task NextAsync() { _track = (_track + 1) % 3; SetMedia(Track(_track, 0)); return Task.CompletedTask; }
    public Task PreviousAsync() { _track = (_track + 2) % 3; SetMedia(Track(_track, 0)); return Task.CompletedTask; }
    public Task SeekAsync(TimeSpan position) => Task.CompletedTask;
    private double _demoVol = 0.5;
    public double Volume => _demoVol;
    public int Brightness { get; private set; } = 70;
    public void SetBrightness(int value) { Brightness = Math.Clamp(value, 0, 100); }
    public void ChangeVolume(double delta)
    {
        _demoVol = Math.Clamp(_demoVol + delta, 0, 1);
        VolumeChanged?.Invoke(_demoVol, false);
    }

    public static Bitmap MakeArt(int variant = 0)
    {
        const int n = 128;
        var wb = new WriteableBitmap(new PixelSize(n, n), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Premul);
        using var fb = wb.Lock();
        unsafe
        {
            var p = (byte*)fb.Address;
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                double t = (x + y) / (2.0 * n);
                int r, g, b;
                if (variant == 1)
                {
                    // Bukit hijau di pagi hari.
                    double hill = 78 + 14 * Math.Sin(x / 17.0) + (x > 60 ? 6 : 0);
                    double sun = Math.Max(0, 1 - Math.Sqrt(Math.Pow(x - 38, 2) + Math.Pow(y - 40, 2)) / 20.0);
                    r = (int)Math.Min(255, 190 + 50 * sun - 40 * t); g = (int)Math.Min(255, 220 + 30 * sun - 30 * t); b = (int)Math.Min(255, 170 + 40 * t);
                    if (y > hill) { r = 40 + (int)(20 * t); g = 150 - (int)(50 * t); b = 90 - (int)(20 * t); }
                }
                else if (variant == 2)
                {
                    // Lampu neon di malam hari.
                    double ring = Math.Abs(Math.Sqrt(Math.Pow(x - 64, 2) + Math.Pow(y - 60, 2)) - 30);
                    double glow = Math.Max(0, 1 - ring / 7.0);
                    r = (int)Math.Min(255, 40 + 70 * t + 215 * glow); g = (int)Math.Min(255, 20 + 30 * glow); b = (int)Math.Min(255, 90 + 80 * (1 - t) + 140 * glow);
                }
                else
                {
                    double sun = Math.Max(0, 1 - Math.Sqrt(Math.Pow(x - 80, 2) + Math.Pow(y - 70, 2)) / 26.0);
                    r = (int)Math.Min(255, 250 - 60 * t + 40 * sun);
                    g = (int)Math.Min(255, 120 - 40 * t + 120 * sun);
                    b = (int)Math.Min(255, 70 + 110 * t);
                    if (y > 92) { r /= 3; g /= 3; b = (int)(b * 0.6); }
                }
                var o = y * fb.RowBytes + x * 4;
                p[o] = (byte)b; p[o + 1] = (byte)g; p[o + 2] = (byte)r; p[o + 3] = 255;
            }
        }
        return wb;
    }

    public void Dispose() { _downloads?.Dispose(); _shots?.Dispose(); _beat?.Stop(); }
}
