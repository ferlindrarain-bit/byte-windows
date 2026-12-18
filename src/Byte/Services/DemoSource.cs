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
    public BatteryInfo Battery { get; private set; } = new(true, 76, false, false);

    public void Start()
    {
        CurrentMedia = new MediaInfo
        {
            Title = L.T("Senja di Pelabuhan", "Harbor Sunset"),
            Artist = L.T("Orkes Angin Selatan", "Southern Wind Orchestra"),
            AppName = "Spotify",
            Thumbnail = MakeArt(),
            IsPlaying = true,
            Position = TimeSpan.FromSeconds(83),
            Duration = TimeSpan.FromSeconds(214),
            PositionUpdatedAt = DateTimeOffset.Now,
        };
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
        if (CurrentMedia is { } m)
            SetMedia(new MediaInfo
            {
                Title = m.Title, Artist = m.Artist, Album = m.Album, AppName = m.AppName, Thumbnail = m.Thumbnail,
                IsPlaying = !m.IsPlaying, Position = m.CurrentPosition, Duration = m.Duration,
                PositionUpdatedAt = DateTimeOffset.Now,
            });
        return Task.CompletedTask;
    }
    public Task NextAsync() => Task.CompletedTask;
    public Task PreviousAsync() => Task.CompletedTask;
    public Task SeekAsync(TimeSpan position) => Task.CompletedTask;
    private double _demoVol = 0.5;
    public void ChangeVolume(double delta)
    {
        _demoVol = Math.Clamp(_demoVol + delta, 0, 1);
        VolumeChanged?.Invoke(_demoVol, false);
    }

    public static Bitmap MakeArt()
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
                double sun = Math.Max(0, 1 - Math.Sqrt(Math.Pow(x - 80, 2) + Math.Pow(y - 70, 2)) / 26.0);
                int r = (int)Math.Min(255, 250 - 60 * t + 40 * sun);
                int g = (int)Math.Min(255, 120 - 40 * t + 120 * sun);
                int b = (int)Math.Min(255, 70 + 110 * t);
                if (y > 92) { r /= 3; g /= 3; b = (int)(b * 0.6); }
                var o = y * fb.RowBytes + x * 4;
                p[o] = (byte)b; p[o + 1] = (byte)g; p[o + 2] = (byte)r; p[o + 3] = 255;
            }
        }
        return wb;
    }

    public void Dispose() { _downloads?.Dispose(); _shots?.Dispose(); _beat?.Stop(); }
}
