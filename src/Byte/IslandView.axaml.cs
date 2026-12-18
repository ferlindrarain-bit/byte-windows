using System;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Media.Transformation;
using Avalonia.Platform;
using Avalonia.Threading;
using ByteIsland.Services;

namespace ByteIsland;

public partial class IslandView : UserControl
{
    public static bool AnimationsEnabled { get; set; } = true;

    private enum Popup { None, Activity, Track, Notice }

    // Ukuran tiap keadaan (lebar, tinggi, sudut).
    private const double CompactH = 34, CompactR = 17;
    private const double ActW = 340, ActH = 42, ActR = 21;
    private const double TrackW = 360, TrackH = 62, TrackR = 26;
    private const double NoticeW = 372, NoticeH = 62, NoticeR = 26;
    private const double MediaW = 400, MediaH = 172, MediaR = 36;
    private const double InfoW = 360, InfoH = 156, InfoR = 34;
    private const double CompactLyricsW = 340;       // ringkas + lirik berjalan
    private const double PeekW = 96, PeekH = 6, PeekR = 3;

    // Ikon (kotak 24x24).
    private const string SpeakerFill = "M3,9.5 H7 L12,5 V19 L7,14.5 H3 Z";
    private const string Wave1 = "M15.5,9 A4,4 0 0 1 15.5,15";
    private const string Wave2 = "M18.2,6.5 A7.5,7.5 0 0 1 18.2,17.5";
    private const string MuteX = "M16,9.5 L21,14.5 M21,9.5 L16,14.5";
    private const string SunFill = "M12,8 A4,4 0 1 1 11.99,8 Z";
    private const string SunRays = "M12,2.5 V4.5 M12,19.5 V21.5 M2.5,12 H4.5 M19.5,12 H21.5 M5.3,5.3 L6.7,6.7 M17.3,17.3 L18.7,18.7 M5.3,18.7 L6.7,17.3 M17.3,6.7 L18.7,5.3";
    private const string MicFill = "M12,3 A3,3 0 0 1 15,6 V12 A3,3 0 0 1 9,12 V6 A3,3 0 0 1 12,3 Z";
    private const string MicStroke = "M6,11.5 A6,6 0 0 0 18,11.5 M12,17.5 V21";
    private const string CamFill = "M2.5,8.5 A2,2 0 0 1 4.5,6.5 H13.5 A2,2 0 0 1 15.5,8.5 V15.5 A2,2 0 0 1 13.5,17.5 H4.5 A2,2 0 0 1 2.5,15.5 Z M16.5,10.5 L21.5,7.5 V16.5 L16.5,13.5 Z";
    private static readonly Color MicColor = Color.FromRgb(255, 159, 10), CamColor = Color.FromRgb(48, 209, 88);
    private PrivacyInfo _privacy = PrivacyInfo.None;
    private const string BellFill = "M12,3 A6,6 0 0 1 18,9 V13.5 L20,17 H4 L6,13.5 V9 A6,6 0 0 1 12,3 Z M9.5,18.5 A2.5,2.5 0 0 0 14.5,18.5 Z";
    private const string WifiDot = "M12,17 A1.8,1.8 0 1 1 11.99,17 Z";
    private const string WifiArcs = "M2.8,9.2 A13.5,13.5 0 0 1 21.2,9.2 M5.8,12.4 A9,9 0 0 1 18.2,12.4 M8.8,15.4 A4.6,4.6 0 0 1 15.2,15.4";
    private const string WifiSlash = " M4,3.5 L20,19.5";
    private static readonly IBrush TimerBrush = new SolidColorBrush(Color.FromRgb(255, 159, 10));
    private const string ClipFill = "M8.5,3 H15.5 V6 H8.5 Z";
    private const string ClipStroke = "M8.5,4.5 H6.5 A1.5,1.5 0 0 0 5,6 V19.5 A1.5,1.5 0 0 0 6.5,21 H17.5 A1.5,1.5 0 0 0 19,19.5 V6 A1.5,1.5 0 0 0 17.5,4.5 H15.5 M9,12.5 L11.2,14.7 L15.2,10.5";
    private const string DownStroke = "M12,3.5 V15 M7,10.5 L12,15.5 L17,10.5 M4.5,19.5 H19.5";
    private const string SparkFill = "M12,2.5 L14.2,9.8 L21.5,12 L14.2,14.2 L12,21.5 L9.8,14.2 L2.5,12 L9.8,9.8 Z";
    private const string MoonFill = "M12.5,2 A10,10 0 1 0 22,13.2 A7.6,7.6 0 0 1 12.5,2 Z";
    private static readonly Color Mint = Color.FromRgb(110, 231, 168), Blue = Color.FromRgb(96, 165, 250),
        Violet = Color.FromRgb(167, 139, 250);
    private const string HeadFill = "M3,14 A1.5,1.5 0 0 1 4.5,12.5 H7.5 V20.5 H4.5 A1.5,1.5 0 0 1 3,19 Z M21,14 A1.5,1.5 0 0 0 19.5,12.5 H16.5 V20.5 H19.5 A1.5,1.5 0 0 0 21,19 Z";
    private const string HeadStroke = "M4,14.5 V12 A8,8 0 0 1 20,12 V14.5";
    private const string BtStroke = "M7,7.5 L17,16.5 L12,21 V3 L17,7.5 L7,16.5";
    private const string CapsFill = "M12,3.5 L20.5,12.5 H15.8 V16.5 H8.2 V12.5 H3.5 Z M8.2,18.5 H15.8 V21 H8.2 Z";

    private ISystemSource? _src;
    private MediaInfo? _media;
    private BatteryInfo _battery;
    private bool _hover;
    private Popup _popup;
    // Satu timer yang selalu jalan mengatur hover, durasi popup dan jam.
    private readonly DispatcherTimer _tick = new(DispatcherPriority.Normal) { Interval = TimeSpan.FromMilliseconds(60) };
    private bool _pointerInside;
    private DateTime _pointerChangedAt = DateTime.MinValue;
    private DateTime _popupUntil = DateTime.MinValue;
    private DateTime _lastClock = DateTime.MinValue;
    // Pemberitahuan yang bisa diklik (unduhan, tangkapan layar, versi baru).
    private Action? _noticeAction;
    private DateTime _noticeMax;
    // Setelah pemberitahuan diklik, pulau tidak langsung terbuka sampai kursor keluar dulu.
    private bool _suppressHover;
    // Kilau tepi: kemajuan 0..1, di bawah 0 = mati.
    private double _glowP = -1;
    private Color _glowColor = BatteryGlyph.Green;
    private static bool Quiet => Settings.Current.DndActive;

    /// <summary>
    /// Cek cadangan apakah kursor masih di atas pulau (diisi oleh jendela di Windows),
    /// karena sinyal "kursor keluar" kadang tidak terkirim.
    /// </summary>
    public Func<double, bool?>? CursorInsidePill { get; set; }
    private readonly DateTime _startedAt = DateTime.Now;
    private Color _accent = Color.FromRgb(120, 230, 160);
    private Grid[] _layers = Array.Empty<Grid>();

    // ---- Lirik ----
    private enum LyricsState { Off, Loading, Found, NotFound }
    /// <summary>Pencari lirik (bisa diganti, misalnya untuk pratinjau).</summary>
    public static Func<MediaInfo, Task<Lyrics?>> LyricsProvider { get; set; } =
        m => LyricsService.GetAsync(m.Title, m.Artist, m.Album, m.Duration);
    private Lyrics? _lyrics;
    private LyricsState _lyricsState = LyricsState.Off;
    private string _lyricsKey = "";
    private int _lyricIdx = int.MinValue;
    private DateTime _lastLyricCheck = DateTime.MinValue;

    // ---- Menyingkir otomatis ----
    private bool _topCovered;
    private bool _peeking;

    /// <summary>Ukuran tujuan pulau berubah (lebar, tinggi, sudut) sebelum animasi berjalan.</summary>
    public event Action<double, double, double>? TargetChanged;
    /// <summary>Semua gerakan sudah berhenti.</summary>
    public event Action? Settled;
    /// <summary>Putaran animasi baru dimulai.</summary>
    public event Action? AnimationStarted;

    // ---- Mesin animasi pegas ----
    private readonly Spring _sw = new(148) { Epsilon = 0.05 };
    private readonly Spring _sh = new(34) { Epsilon = 0.05 };
    private readonly Spring _sr = new(17) { Epsilon = 0.05 };
    private readonly Spring _fill = new(0) { Epsilon = 0.002 };
    private readonly Spring _lyr = new(0) { Epsilon = 0.004 };
    private sealed class LayerAnim
    {
        public readonly Spring Op = new(0) { Epsilon = 0.003 };
        public readonly Spring Sc = new(0.94) { Epsilon = 0.0008 };
        public readonly ScaleTransform Scale = new(0.94, 0.94);
        public double LastBlur = -1;
    }
    private readonly System.Collections.Generic.Dictionary<Grid, LayerAnim> _la = new();
    private Grid? _active;
    private bool _loopRunning;
    private TimeSpan _lastFrameT = TimeSpan.Zero;
    private DateTime _lastFrameWall = DateTime.MinValue;
    private readonly TranslateTransform _lyrMove = new();
    private readonly TranslateTransform _compactLyrMove = new();
    public bool IsMoving => _loopRunning;

    // ---- Ukuran kehalusan ----
    private int _frames;
    private double _frameSum, _frameMax;
    // Efek kabur saat pergantian isi berat di sebagian komputer Windows, jadi dimatikan kecuali diminta.
    private bool _blurOff = Environment.GetEnvironmentVariable("BYTE_BLUR") != "1";
    /// <summary>Setelah satu gerakan selesai: rata-rata bingkai per detik dan jeda bingkai terlama (ms).</summary>
    public event Action<double, double>? FrameStats;

    /// <summary>Pengali lama gerakan sesuai pilihan gaya gerak.</summary>
    private static double MotionScale => Settings.Current.Motion switch
    {
        "Cepat" => 0.75,
        "Normal" => 1.0,
        _ => 1.3,
    };

    /// <summary>Ukuran atau posisi pulau berubah (dipakai jendela untuk mengatur area klik).</summary>
    public event Action? PillGeometryChanged;
    /// <summary>Kotak pulau saat ini, dalam koordinat tampilan ini.</summary>
    public Rect PillRect => Surface.PillRect;

    public IslandView()
    {
        InitializeComponent();
        _layers = new[] { PeekLayer, CompactLayer, ActivityLayer, TrackLayer, NoticeLayer, MediaLayer, InfoLayer };

        foreach (var l in _layers)
        {
            var a = new LayerAnim();
            _la[l] = a;
            l.RenderTransformOrigin = new RelativePoint(0.5, 0, RelativeUnit.Relative);
            l.RenderTransform = a.Scale;
            l.Opacity = 0;
            l.IsVisible = false;
        }
        LyricsSynced.RenderTransform = _lyrMove;
        CompactLyric.RenderTransform = _compactLyrMove;
        PillHost.SizeChanged += (_, _) => ApplyFrame();
        PillHost.PointerWheelChanged += OnWheel;
        Timer5.Click += (_, _) => StartTimer(5);
        Timer15.Click += (_, _) => StartTimer(15);
        Timer25.Click += (_, _) => StartTimer(25);
        TimerCancel.Click += (_, _) => CancelTimer();
        MediaBar.PointerPressed += OnSeekPressed;
        MediaBar.PointerMoved += OnSeekMoved;
        MediaBar.PointerReleased += OnSeekReleased;
        MediaBar.PointerCaptureLost += (_, _) => { if (_dragging) { _dragging = false; SetBarThick(false); } };
        MediaBar.PointerEntered += (_, _) => SetBarThick(true);
        MediaBar.PointerExited += (_, _) => SetBarThick(false);

        PillHost.PointerEntered += (_, _) =>
        {
            Dbg("enter");
            SetPointerInside(true);
            // Langsung terbuka tanpa jeda (kecuali saat sedang menyingkir, supaya tidak
            // terbuka sendiri ketika kursor lewat menuju tab).
            if (!_hover && !_peeking && !_suppressHover) { _hover = true; Apply(); }
        };
        PillHost.PointerExited += (_, _) => { Dbg("exit"); SetPointerInside(false); };
        PillHost.PointerPressed += (_, e) =>
        {
            if (_popup == Popup.Notice && _noticeAction != null && e.GetCurrentPoint(PillHost).Properties.IsLeftButtonPressed)
            {
                var act = _noticeAction;
                _noticeAction = null;
                // Lepaskan tangkapan kursor, supaya keluar-masuk kursor tetap terbaca setelah diklik.
                e.Pointer.Capture(null);
                _popup = Popup.None;
                _suppressHover = true;
                _hover = false;
                Apply();
                try { act(); } catch (Exception ex) { Dbg("notice action: " + ex.Message); }
                e.Handled = true;
                return;
            }
            if (!_hover && e.GetCurrentPoint(PillHost).Properties.IsLeftButtonPressed)
            {
                _pointerInside = true; _hover = true; Apply();
            }
        };
        _tick.Tick += (_, _) =>
        {
            try { OnTick(); }
            catch (Exception ex) { Dbg("tick error: " + ex); }
        };
        if (AnimationsEnabled) _tick.Start();

        BtnPlay.Click += async (_, _) =>
        {
            if (_media != null) PlayGlyph.Data = Geo(_media.IsPlaying ? "GPlay" : "GPause");
            if (_src != null) await _src.PlayPauseAsync();
        };
        BtnNext.Click += async (_, _) => { if (_src != null) await _src.NextAsync(); };
        BtnPrev.Click += async (_, _) => { if (_src != null) await _src.PreviousAsync(); };
        BtnLyrics.Click += (_, _) =>
        {
            Settings.Current.LyricsEnabled = !Settings.Current.LyricsEnabled;
            Settings.Save();
        };
        Settings.Changed += () => Dispatcher.UIThread.Post(OnSettingsChanged);
        UpdateLyricsButton();
        ApplyLanguage();

        UpdateClock();
        Apply();
    }

    private static readonly bool DebugOn = Environment.GetEnvironmentVariable("PULAU_DEBUG") == "1";
    private static void Dbg(string m) { if (DebugOn) Console.Error.WriteLine($"{DateTime.Now:HH:mm:ss.fff} {m}"); }

    private void SetPointerInside(bool inside)
    {
        if (_pointerInside == inside) return;
        _pointerInside = inside;
        if (!inside) _suppressHover = false;
        _pointerChangedAt = DateTime.Now;
    }

    private void OnTick()
    {
        var now = DateTime.Now;

        // Cadangan: tanya posisi kursor langsung (di Windows), kalau sinyal keluar/masuk terlewat.
        if (_hover || _pointerInside || _peeking)
        {
            var inside = CursorInsidePill?.Invoke(_peeking ? 9 : 3);
            if (inside.HasValue) SetPointerInside(inside.Value);
        }

        var since = now - _pointerChangedAt;
        double openDelay = _peeking ? 220 : 0;
        if (!_hover && _pointerInside && !_suppressHover && since.TotalMilliseconds >= openDelay) { _hover = true; Apply(); }
        else if (_hover && !_pointerInside && since.TotalMilliseconds >= 260 && now >= _wheelUntil && !_dragging) { _hover = false; Apply(); }

        // Penjaga: kalau layar berhenti mengirim bingkai (misalnya jendela disembunyikan), selesaikan animasi.
        if (_loopRunning && (now - _lastFrameWall).TotalMilliseconds > 300)
        {
            _loopRunning = false;
            SnapAll(); ApplyFrame(); Settled?.Invoke();
        }

        if (_hover && _media != null) UpdateTimeline();

        if (_lyricsState == LyricsState.Found && _lyrics?.HasSynced == true && _media != null
            && (now - _lastLyricCheck).TotalMilliseconds >= 100)
        {
            _lastLyricCheck = now;
            UpdateLyricLine(false);
        }

        if (TimerRunning) TickTimer(now);

        // Pemberitahuan tetap tampil selama kursor ada di atasnya (paling lama sampai batasnya).
        if (_popup == Popup.Notice && _pointerInside && now < _noticeMax && _popupUntil < now.AddSeconds(1.2))
            _popupUntil = now.AddSeconds(1.2);
        if (_popup != Popup.None && now >= _popupUntil)
        {
            if (_popup == Popup.Notice) _noticeAction = null;
            _popup = Popup.None;
            Apply();
        }

        if ((now - _lastClock).TotalMilliseconds >= 500)
        {
            _lastClock = now;
            UpdateClock();
            if (DndMoon.IsVisible != Quiet) { DndMoon.IsVisible = Quiet; Apply(); }
        }
    }

    private Geometry Geo(string key) => (Geometry)Resources[key]!;

    // ================= Animasi =================
    /// <summary>Mulai (atau lanjutkan) putaran animasi per bingkai layar.</summary>
    private void Kick()
    {
        if (!AnimationsEnabled) { SnapAll(); ApplyFrame(); return; }
        if (_loopRunning) return;
        var tl = TopLevel.GetTopLevel(this);
        if (tl == null || !tl.IsVisible) { SnapAll(); ApplyFrame(); Settled?.Invoke(); return; }
        _loopRunning = true;
        AnimationStarted?.Invoke();
        _frames = 0; _frameSum = 0; _frameMax = 0;
        _lastFrameT = TimeSpan.Zero;
        _lastFrameWall = DateTime.Now;
        tl.RequestAnimationFrame(OnFrame);
    }

    private void OnFrame(TimeSpan t)
    {
        if (!_loopRunning) return;
        double dt = _lastFrameT == TimeSpan.Zero ? 1.0 / 60 : (t - _lastFrameT).TotalSeconds;
        if (_lastFrameT != TimeSpan.Zero) { _frames++; _frameSum += dt; _frameMax = Math.Max(_frameMax, dt); }
        _lastFrameT = t;
        _lastFrameWall = DateTime.Now;
        dt = Math.Clamp(dt, 0.0005, 1.0 / 25);
        bool moving = StepAll(dt);
        ApplyFrame();
        if (DebugOn) Dbg($"frame dt={dt * 1000:0.0} w={_sw.Value:0.0} h={_sh.Value:0.0}");
        if (moving) TopLevel.GetTopLevel(this)?.RequestAnimationFrame(OnFrame);
        else
        {
            _loopRunning = false;
            ReportFrames();
            Settled?.Invoke();
        }
    }

    private void ReportFrames()
    {
        if (_frames < 8 || _frameSum <= 0) return;
        double fps = _frames / _frameSum, worst = _frameMax * 1000;
        // Kalau komputer kesulitan menggambar, matikan efek kabur supaya gerakan tetap lancar.
        if (fps < 45) _blurOff = true;
        Dbg($"stats fps={fps:0.0} worst={worst:0.0}ms");
        FrameStats?.Invoke(fps, worst);
    }

    private bool StepAll(double dt)
    {
        bool m = false;
        m |= _sw.Step(dt); m |= _sh.Step(dt); m |= _sr.Step(dt);
        m |= _fill.Step(dt); m |= _lyr.Step(dt);
        if (_glowP >= 0)
        {
            _glowP += dt / 1.9;
            if (_glowP > 1) _glowP = -1; else m = true;
        }
        foreach (var a in _la.Values) { m |= a.Op.Step(dt); m |= a.Sc.Step(dt); }
        return m;
    }

    private void SnapAll()
    {
        foreach (var sp in new[] { _sw, _sh, _sr, _fill, _lyr }) sp.Snap(sp.Target);
        _glowP = -1;
        foreach (var a in _la.Values) { a.Op.Snap(a.Op.Target); a.Sc.Snap(a.Sc.Target); }
    }

    /// <summary>Tulis nilai pegas saat ini ke tampilan.</summary>
    private void ApplyFrame()
    {
        // Tidak ada perubahan ukuran kontrol di sini: hanya gambar dan potongan yang berubah,
        // jadi tiap bingkai tidak perlu menyusun ulang tata letak.
        double w = Math.Max(2, _sw.Value), h = Math.Max(2, _sh.Value);
        double r = Math.Clamp(_sr.Value, 0, Math.Min(w, h) / 2);
        double hostW = PillHost.Bounds.Width > 0 ? PillHost.Bounds.Width : 460;
        var rect = new Rect(Math.Round((hostW - w) / 2 * 4) / 4, 0, w, h);
        if (rect != Surface.PillRect || r != Surface.Radius)
        {
            Surface.SetShape(rect, r);
            LayerPanel.Clip = new RectangleGeometry { Rect = rect.Translate(new Vector(0, -1)), RadiusX = r, RadiusY = r };
            PillGeometryChanged?.Invoke();
        }

        foreach (var (l, a) in _la)
        {
            double op = Math.Clamp(a.Op.Value, 0, 1);
            l.Opacity = op;
            l.IsVisible = op > 0.004;
            a.Scale.ScaleX = a.Scale.ScaleY = a.Sc.Value;
            // Sedikit kabur saat muncul/hilang supaya pergantian isi terasa halus.
            double blur = AnimationsEnabled && !_blurOff && op > 0.004 && op < 0.985 ? Math.Round((1 - op) * 7 * 2) / 2 : 0;
            if (blur != a.LastBlur)
            {
                a.LastBlur = blur;
                l.Effect = blur > 0 ? new ImmutableBlurEffect(blur) : null;
            }
        }

        ActBar.Value = _fill.Value;
        Surface.SetGlow(_glowP, _glowColor);

        double ly = _lyr.Value;
        _lyrMove.Y = ly * 14;
        LyricsSynced.Opacity = 1 - Math.Clamp(Math.Abs(ly), 0, 1) * 0.75;
        _compactLyrMove.Y = ly * 7;
        CompactLyric.Opacity = 1 - Math.Clamp(Math.Abs(ly), 0, 1) * 0.85;
    }

    // ================= Sambungan ke sumber data =================
    public void Attach(ISystemSource src)
    {
        _src = src;
        src.MediaChanged += OnMedia;
        src.VolumeChanged += ShowVolume;
        src.BrightnessChanged += ShowBrightness;
        src.BatteryChanged += OnBattery;
        src.CapsLockChanged += ShowCaps;
        src.TopCoveredChanged += c => { _topCovered = c; Apply(); };
        src.PrivacyChanged += OnPrivacy;
        src.InternetChanged += OnInternet;
        src.ClipboardChanged += OnClipboard;
        src.FileArrived += OnFile;
        src.DeviceChanged += OnDevice;
        _battery = src.Battery;
        UpdateBatteryGlyphs();
        ApplyAccent();
        if (src.CurrentMedia != null) OnMedia(src.CurrentMedia);
        Apply();
    }

    // ================= Keadaan =================
    private void Apply()
    {
        _peeking = false;
        if (_popup == Popup.Notice && _noticeAction != null) { Show(NoticeLayer, NoticeW, NoticeH, NoticeR); return; }
        if (_hover && !(_popup == Popup.Activity && DateTime.Now < _wheelUntil))
        {
            if (_media != null)
            {
                UpdateTimeline();
                double mh = MediaH + (LyricsPanel.IsVisible ? LyricsPanel.Height + 12 : 0);
                MediaLayer.Height = mh;
                Show(MediaLayer, MediaW, mh, MediaR);
            }
            else { UpdateClock(); Show(InfoLayer, InfoW, InfoH, InfoR); }
            return;
        }
        switch (_popup)
        {
            case Popup.Activity: Show(ActivityLayer, ActW, ActH, ActR); return;
            case Popup.Track: Show(TrackLayer, TrackW, TrackH, TrackR); return;
            case Popup.Notice: Show(NoticeLayer, NoticeW, NoticeH, NoticeR); return;
        }

        if (Settings.Current.AutoHide && _topCovered)
        {
            _peeking = true;
            Show(PeekLayer, PeekW, PeekH, PeekR);
            return;
        }

        bool hasMedia = _media != null;
        bool batt = _battery.HasBattery;
        bool lyricLine = CompactShowsLyrics;
        bool pi = Settings.Current.PrivacyIndicator;
        int dots = (pi ? (_privacy.Mic ? 1 : 0) + (_privacy.Camera ? 1 : 0) : 0) + (Quiet ? 1 : 0);
        DndMoon.IsVisible = Quiet;
        double w = (lyricLine ? CompactLyricsW : hasMedia ? 236 : batt ? 148 : 112) + dots * 13;
        CompactLayer.Width = w;
        CompactArt.IsVisible = hasMedia;
        CompactEq.IsVisible = hasMedia;
        CompactLyric.IsVisible = lyricLine;
        CompactClock.IsVisible = !lyricLine;
        CompactBattery.IsVisible = !hasMedia && batt;
        CompactClock.HorizontalAlignment = !hasMedia && batt ? Avalonia.Layout.HorizontalAlignment.Left : Avalonia.Layout.HorizontalAlignment.Center;
        CompactClock.Margin = !hasMedia && batt ? new Thickness(18, 0, 0, 0) : new Thickness(0);
        Show(CompactLayer, w, CompactH, CompactR);
    }

    private void Show(Grid layer, double w, double h, double r)
    {
        bool sizeChanged = w != _sw.Target || h != _sh.Target || r != _sr.Target;
        bool layerChanged = layer != _active;
        if (!sizeChanged && !layerChanged) return;

        if (sizeChanged)
        {
            // Membesar: sedikit memantul. Mengecil: lebih tenang dan sedikit lebih cepat.
            bool grow = w * h >= _sw.Target * _sh.Target;
            double k = MotionScale;
            double resp = (grow ? 0.52 : 0.44) * k, damp = grow ? (k > 1 ? 0.82 : 0.78) : 0.92;
            _sw.Set(w, resp, damp);
            _sh.Set(h, resp, damp);
            _sr.Set(r, resp * 0.85, 1.0);
            TargetChanged?.Invoke(w, h, r);
        }

        foreach (var (l, a) in _la)
        {
            bool on = l == layer;
            l.IsHitTestVisible = on;
            l.ZIndex = on ? 1 : 0;
            if (on)
            {
                if (layerChanged && a.Op.Value < 0.05) a.Sc.Snap(0.9);
                // Isi baru muncul sesaat setelah yang lama mulai menghilang.
                double k = MotionScale;
                a.Op.Set(1, 0.34 * k, 1.0, layerChanged && _active != null ? 0.06 * k : 0);
                a.Sc.Set(1, 0.5 * k, 0.82, layerChanged && _active != null ? 0.03 * k : 0);
            }
            else
            {
                a.Op.Set(0, 0.2 * MotionScale, 1.0);
                a.Sc.Set(0.94, 0.3 * MotionScale, 1.0);
            }
        }
        _active = layer;
        Kick();
    }

    private void Pop(Popup kind, double seconds)
    {
        _popup = kind;
        _popupUntil = DateTime.Now.AddSeconds(seconds);
        Apply();
    }

    // ================= Aktivitas =================
    private void SetActIcon(string? fill, string? stroke, Color? color = null)
    {
        ActIconFill.Data = fill == null ? null : StreamGeometry.Parse(fill);
        ActIconStroke.Data = stroke == null ? null : StreamGeometry.Parse(stroke);
        var b = new SolidColorBrush(color ?? Colors.White);
        ActIconFill.Fill = b;
        ActIconStroke.Stroke = b;
        ActBattery.IsVisible = false;
    }

    private void SetActBar(double level)
    {
        ActText.IsVisible = false;
        ActBar.IsVisible = true;
        level = Math.Clamp(level, 0, 1);
        // Kalau bar belum tampil, langsung ke nilainya; kalau sudah tampil, bergeser halus.
        if (_active != ActivityLayer || _la[ActivityLayer].Op.Value < 0.3) _fill.Snap(level);
        else _fill.Set(level, 0.28, 1.0);
        ActValue.Foreground = Brushes.White;
    }

    private void SetActText(string text, string value, Color? valueColor = null)
    {
        ActText.Text = text;
        ActText.IsVisible = true;
        ActBar.IsVisible = false;
        ActValue.Text = value;
        ActValue.Foreground = new SolidColorBrush(valueColor ?? Colors.White);
    }

    public void ShowVolume(double level, bool muted)
    {
        if ((!Settings.Current.VolumePopup || Quiet) && DateTime.Now >= _wheelUntil) return;
        if (muted || level < 0.005) SetActIcon(SpeakerFill, MuteX);
        else if (level < 0.34) SetActIcon(SpeakerFill, Wave1);
        else SetActIcon(SpeakerFill, Wave1 + " " + Wave2);
        SetActBar(muted ? 0 : level);
        ActValue.Text = muted ? L.T("Bisu", "Muted") : $"{Math.Round(level * 100)}%";
        Pop(Popup.Activity, 1.8);
    }

    public void ShowBrightness(int value)
    {
        if (!Settings.Current.VolumePopup || Quiet) return;
        SetActIcon(SunFill, SunRays);
        SetActBar(value / 100.0);
        ActValue.Text = $"{value}%";
        Pop(Popup.Activity, 1.8);
    }

    public void ShowCaps(bool on)
    {
        if (!Settings.Current.VolumePopup || Quiet) return;
        SetActIcon(CapsFill, null, on ? BatteryGlyph.Green : Color.FromArgb(160, 255, 255, 255));
        SetActText(on ? L.T("Caps Lock aktif", "Caps Lock on") : L.T("Caps Lock mati", "Caps Lock off"), "");
        Pop(Popup.Activity, 1.6);
    }

    /// <summary>Sapaan singkat saat Byte pertama kali dijalankan.</summary>
    public void ShowWelcome()
    {
        var mint = Color.FromRgb(110, 231, 168);
        SetActIcon("M12,2.5 L14.2,9.8 L21.5,12 L14.2,14.2 L12,21.5 L9.8,14.2 L2.5,12 L9.8,9.8 Z", null, mint);
        SetActText(L.T("Halo, Byte sudah aktif", "Hi, Byte is ready"), "", mint);
        _wheelUntil = DateTime.Now.AddSeconds(4);
        Pop(Popup.Activity, 4);
    }

    // ================= Kilau tepi =================
    /// <summary>Cahaya yang berputar sekali mengelilingi tepi pulau.</summary>
    public void StartGlow(Color color)
    {
        _glowColor = color;
        _glowP = 0;
        if (!AnimationsEnabled) { _glowP = -1; return; }
        Kick();
    }

    // ================= Pemberitahuan dua baris =================
    private bool NoticeShowing => _popup == Popup.Notice && DateTime.Now < _popupUntil;

    /// <summary>
    /// Tampilkan pemberitahuan dua baris. Kalau ada tindakan, pulau bisa diklik untuk
    /// menjalankannya, dan pemberitahuan tetap tampil selama kursor ada di atasnya.
    /// </summary>
    public void ShowNotice(string title, string sub, Color tint, string? fill, string? stroke, Bitmap? image,
                           string? actionLabel, Action? action, double seconds)
    {
        NoticeTitle.Text = title;
        NoticeSub.Text = sub;
        NoticeTile.Background = new SolidColorBrush(Color.FromArgb(56, tint.R, tint.G, tint.B));
        var b = new SolidColorBrush(tint);
        NoticeGlyphFill.Data = fill == null ? null : StreamGeometry.Parse(fill);
        NoticeGlyphStroke.Data = stroke == null ? null : StreamGeometry.Parse(stroke);
        NoticeGlyphFill.Fill = b;
        NoticeGlyphStroke.Stroke = b;
        var oldImg = NoticeImage.Source as Bitmap;
        NoticeImage.Source = image;
        if (oldImg != null && !ReferenceEquals(oldImg, image)) oldImg.Dispose();
        NoticeImage.IsVisible = image != null;
        NoticeGlyph.IsVisible = image == null;
        NoticeAction.IsVisible = action != null && !string.IsNullOrEmpty(actionLabel);
        NoticeActionText.Text = actionLabel ?? "";
        NoticeActionText.Foreground = b;
        NoticeAction.Background = new SolidColorBrush(Color.FromArgb(40, tint.R, tint.G, tint.B));
        _noticeAction = action;
        _noticeMax = DateTime.Now.AddSeconds(seconds + 10);
        Pop(Popup.Notice, seconds);
    }

    private void OnClipboard(ClipInfo c)
    {
        if (!Settings.Current.ClipboardNotice || Quiet || _hover || NoticeShowing) return;
        // Jangan menimpa pemberitahuan penting yang sedang tampil (misalnya timer selesai).
        if (_popup == Popup.Activity && DateTime.Now < _wheelUntil) return;
        SetActIcon(ClipFill, ClipStroke, Mint);
        switch (c.Kind)
        {
            case ClipKind.Text: SetActText(L.T("Teks tersalin", "Text copied"), L.T($"{c.Count.ToString("N0", L.Culture)} karakter", c.Count == 1 ? "1 character" : $"{c.Count.ToString("N0", L.Culture)} characters"), Mint); break;
            case ClipKind.Files: SetActText(L.T("File tersalin", c.Count == 1 ? "File copied" : "Files copied"), L.T($"{c.Count} file", c.Count == 1 ? "1 file" : $"{c.Count} files"), Mint); break;
            default: SetActText(L.T("Gambar tersalin", "Image copied"), "", Mint); break;
        }
        Pop(Popup.Activity, 1.5);
    }

    private void OnFile(FileNotice n)
    {
        if (Quiet) return;
        if (n.Screenshot)
        {
            if (!Settings.Current.ScreenshotNotice) return;
            Bitmap? thumb = null;
            try { using var fs = System.IO.File.OpenRead(n.Path); thumb = Bitmap.DecodeToWidth(fs, 120); } catch { }
            string path = n.Path;
            ShowNotice(n.Count > 1 ? L.T($"{n.Count} tangkapan layar tersimpan", $"{n.Count} screenshots saved") : L.T("Tangkapan layar tersimpan", "Screenshot saved"),
                       L.T("Di folder Gambar, Tangkapan layar", "In Pictures, Screenshots"), Violet, SparkFill, null, thumb, L.T("Buka", "Open"), () => OpenFile(path), 4.5);
        }
        else
        {
            if (!Settings.Current.DownloadNotice) return;
            string path = n.Path;
            string sub = n.Count > 1 ? L.T($"Terakhir: {n.Name}", $"Latest: {n.Name}") : $"{n.Name} · {FmtSize(n.Size)}";
            ShowNotice(n.Count > 1 ? L.T($"{n.Count} unduhan selesai", $"{n.Count} downloads finished") : L.T("Unduhan selesai", "Download finished"), sub, Blue, null, DownStroke, null,
                       L.T("Lihat", "Show"), () => ShowInFolder(path), 5);
        }
        StartGlow(n.Screenshot ? Violet : Blue);
    }

    /// <summary>Earphone atau perangkat Bluetooth lain baru tersambung atau terputus.</summary>
    private void OnDevice(DeviceInfo d)
    {
        if (!Settings.Current.DeviceNotice || Quiet || NoticeShowing) return;
        if (_popup == Popup.Activity && DateTime.Now < _wheelUntil) return;
        var dim = Color.FromArgb(170, 255, 255, 255);
        var c = d.Connected ? Blue : dim;
        if (d.Kind == DeviceKind.Audio) SetActIcon(HeadFill, HeadStroke, c);
        else SetActIcon(null, BtStroke, c);
        string name = string.IsNullOrWhiteSpace(d.Name) ? L.T("Perangkat Bluetooth", "Bluetooth device") : d.Name.Trim();
        SetActText(name, d.Connected ? L.T("Tersambung", "Connected") : L.T("Terputus", "Disconnected"), c);
        _wheelUntil = DateTime.Now.AddSeconds(2.2);
        Pop(Popup.Activity, 2.2);
        if (d.Connected) StartGlow(Blue);
    }

    /// <summary>Konfirmasi singkat saat Jangan Ganggu dinyalakan atau dimatikan.</summary>
    public void ShowDnd(DateTime? until)
    {
        bool on = until is { } u && u > DateTime.Now;
        DndMoon.IsVisible = on;
        SetActIcon(MoonFill, null, on ? Violet : Color.FromArgb(170, 255, 255, 255));
        SetActText(on ? L.T("Jangan Ganggu aktif", "Do Not Disturb on") : L.T("Jangan Ganggu mati", "Do Not Disturb off"), on && until is { } uu ? L.T($"s.d. {L.Hm(uu)}", $"until {L.Hm(uu)}") : "", Violet);
        _wheelUntil = DateTime.Now.AddSeconds(2);
        Pop(Popup.Activity, 2);
    }

    /// <summary>Pemberitahuan versi baru Byte.</summary>
    public void ShowUpdate(string version, Action open)
    {
        if (Quiet) return;
        ShowNotice(L.T($"Byte {version} sudah tersedia", $"Byte {version} is available"), L.T("Klik untuk melihat yang baru", "Click to see what's new"), Mint, SparkFill, null, null, L.T("Lihat", "View"), open, 8);
        StartGlow(Mint);
    }

    private static string FmtSize(long bytes)
    {
        double v = bytes;
        string[] u = { "B", "KB", "MB", "GB", "TB" };
        int i = 0;
        while (v >= 1024 && i < u.Length - 1) { v /= 1024; i++; }
        return (i == 0 ? v.ToString("0", L.Culture) : v.ToString(v < 10 ? "0.0" : "0", L.Culture)) + " " + u[i];
    }

    /// <summary>Tampilkan file di File Explorer (file unduhan tidak pernah dijalankan otomatis).</summary>
    private static void ShowInFolder(string path)
    {
        if (OperatingSystem.IsWindows())
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("explorer.exe", $"/select,\"{path}\"")
            {
                UseShellExecute = false,
            });
        else
            System.Diagnostics.Process.Start("xdg-open", System.IO.Path.GetDirectoryName(path) ?? ".");
    }

    private static void OpenFile(string path)
    {
        if (OperatingSystem.IsWindows())
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path) { UseShellExecute = true });
        else
            System.Diagnostics.Process.Start("xdg-open", path);
    }

    private void ShowBatteryPopup(string text, Color valueColor)
    {
        // Saat Jangan Ganggu, hanya peringatan baterai hampir habis yang tetap muncul.
        if (!Settings.Current.BatteryNotice || (Quiet && _battery.Percent > 10)) { Apply(); return; }
        SetActIcon(null, null);
        ActBattery.IsVisible = true;
        SetActText(text, $"{_battery.Percent}%", valueColor);
        Pop(Popup.Activity, 2.6);
    }

    private void OnBattery(BatteryInfo b)
    {
        var old = _battery;
        _battery = b;
        UpdateBatteryGlyphs();
        if (!b.HasBattery) { Apply(); return; }
        if (b.PluggedIn && !old.PluggedIn)
        {
            ShowBatteryPopup(L.T("Mengisi daya", "Charging"), BatteryGlyph.Green);
            if (Settings.Current.ChargingGlow && !Quiet) StartGlow(BatteryGlyph.Green);
        }
        else if (!b.PluggedIn && old.PluggedIn)
            ShowBatteryPopup(L.T("Pengisi daya dicabut", "Charger unplugged"), Colors.White);
        else if (!b.PluggedIn && (old.Percent > 20 && b.Percent <= 20 || old.Percent > 10 && b.Percent <= 10))
        {
            ShowBatteryPopup(L.T("Baterai lemah", "Battery low"), BatteryGlyph.Red);
            if (Settings.Current.ChargingGlow) StartGlow(BatteryGlyph.Red);
        }
        else
            Apply();
    }

    private static string FmtLeft(int seconds)
    {
        int m = seconds / 60, h = m / 60;
        m %= 60;
        return L.En ? (h > 0 ? (m > 0 ? $"{h} h {m} min" : $"{h} h") : $"{m} min")
                    : (h > 0 ? (m > 0 ? $"{h} jam {m} menit" : $"{h} jam") : $"{m} menit");
    }

    private void UpdateBatteryGlyphs()
    {
        foreach (var g in new[] { CompactBattery, ActBattery, InfoBattery })
        {
            g.Percent = _battery.Percent;
            g.Charging = _battery.Charging;
        }
        InfoBatteryPanel.IsVisible = _battery.HasBattery;
        InfoHint.IsVisible = !_battery.HasBattery;
        InfoBatteryPct.Text = $"{_battery.Percent}%";
        InfoBatteryText.Text = _battery.Charging ? L.T("Mengisi daya", "Charging")
            : _battery.PluggedIn ? L.T("Terhubung ke listrik", "Plugged in")
            : _battery.SecondsLeft > 0 ? L.T("Sisa sekitar ", "About ") + FmtLeft(_battery.SecondsLeft) + L.T("", " left")
            : L.T("Pakai baterai", "On battery");
    }

    // ================= Media =================
    private void OnMedia(MediaInfo? m)
    {
        var prev = _media;
        _media = m;
        if (m != null)
        {
            if (!ReferenceEquals(prev?.Thumbnail, m.Thumbnail))
            {
                CompactArtImage.Source = TrackArtImage.Source = MediaArtImage.Source = m.Thumbnail;
                prev?.Thumbnail?.Dispose();
                _accent = m.Thumbnail != null ? AccentFrom(m.Thumbnail) : Color.FromRgb(120, 230, 160);
            }
            foreach (var eq in new[] { CompactEq, TrackEq, MediaEq }) { eq.IsPlaying = m.IsPlaying; eq.Color = _accent; }
            ApplyAccent();
            MediaApp.Text = string.IsNullOrEmpty(m.AppName) ? L.T("Sedang diputar", "Now playing") : m.AppName;
            MediaTitle.Text = TrackTitle.Text = m.Title;
            MediaArtist.Text = TrackArtist.Text = m.Artist;
            PlayGlyph.Data = Geo(m.IsPlaying ? "GPause" : "GPlay");
            BtnNext.IsEnabled = m.CanSkip;
            UpdateTimeline();
            if (!m.SameTrack(prev)) RequestLyrics(m);

            bool quietStart = (DateTime.Now - _startedAt).TotalSeconds < 3;
            if (!m.SameTrack(prev) && m.IsPlaying && !quietStart && !_hover && !Quiet && !NoticeShowing)
                Pop(Popup.Track, 3.2);
            else Apply();
        }
        else
        {
            CompactArtImage.Source = TrackArtImage.Source = MediaArtImage.Source = null;
            prev?.Thumbnail?.Dispose();
            ClearLyrics();
            if (_popup == Popup.Track) _popup = Popup.None;
            ApplyAccent();
            Apply();
        }
    }

    private void UpdateTimeline()
    {
        var m = _media;
        if (m == null) return;
        bool has = m.Duration > TimeSpan.Zero;
        MediaTimeline.IsVisible = has;
        if (!has) return;
        var pos = m.CurrentPosition;
        // Setelah menggeser posisi lagu, pakai posisi baru sampai pemutar melaporkannya.
        if (_seekAt is { } at && (DateTime.Now - at).TotalSeconds < 2.5)
            pos = _seekPos + (m.IsPlaying ? DateTime.Now - at : TimeSpan.Zero);
        else _seekAt = null;
        if (_dragging) pos = TimeSpan.FromSeconds(m.Duration.TotalSeconds * _dragFrac);
        if (pos > m.Duration) pos = m.Duration;
        MediaElapsed.Text = Fmt(pos);
        MediaRemaining.Text = "-" + Fmt(m.Duration - pos);
        MediaBar.Value = pos.TotalSeconds / m.Duration.TotalSeconds;
    }

    private TimeSpan _seekPos;
    private DateTime? _seekAt;

    // ================= Timer =================
    private DateTime? _timerEnd;
    private int _timerMinutes;
    private int _timerLastShown = -1;
    public bool TimerRunning => _timerEnd.HasValue;
    private TimeSpan TimerRemaining => _timerEnd is { } e && e > DateTime.Now ? e - DateTime.Now : TimeSpan.Zero;
    /// <summary>Timer dimulai atau berhenti (untuk menu tray).</summary>
    public event Action? TimerChanged;

    private static string FmtTimer(TimeSpan t)
    {
        int s = (int)Math.Ceiling(t.TotalSeconds);
        return s >= 3600 ? $"{s / 3600}:{s / 60 % 60:00}:{s % 60:00}" : $"{s / 60}:{s % 60:00}";
    }

    public void StartTimer(int minutes)
    {
        _timerMinutes = minutes;
        _timerEnd = DateTime.Now.AddMinutes(minutes);
        _timerLastShown = -1;
        UpdateTimerView();
        UpdateClock();
        SetActIcon(null, "M12,8 V13 L15,15 M9.5,2.8 H14.5 M12,21.5 A8.5,8.5 0 1 1 12.01,21.5 Z", Color.FromRgb(255, 159, 10));
        SetActText(L.T("Timer dimulai", "Timer started"), L.T($"{minutes} menit", minutes == 1 ? "1 minute" : $"{minutes} minutes"), Color.FromRgb(255, 159, 10));
        Pop(Popup.Activity, 1.8);
        TimerChanged?.Invoke();
    }

    public void CancelTimer()
    {
        if (!TimerRunning) return;
        _timerEnd = null;
        UpdateTimerView();
        UpdateClock();
        Apply();
        TimerChanged?.Invoke();
    }

    private void TickTimer(DateTime now)
    {
        if (_timerEnd is not { } end) return;
        if (now >= end)
        {
            _timerEnd = null;
            UpdateTimerView();
            UpdateClock();
            SetActIcon(BellFill, null, Color.FromRgb(255, 159, 10));
            SetActText(L.T("Waktu habis", "Time's up"), L.T($"{_timerMinutes} menit", _timerMinutes == 1 ? "1 minute" : $"{_timerMinutes} minutes"), Color.FromRgb(255, 159, 10));
            _wheelUntil = now.AddSeconds(8); // tetap tampil walau kursor sedang di atas pulau
            Pop(Popup.Activity, 8);
#if WINDOWS
            if (Settings.Current.TimerSound)
                try { ByteIsland.Services.Native.MessageBeep(0x40); } catch { }
#endif
            TimerChanged?.Invoke();
            return;
        }
        int sec = (int)Math.Ceiling((end - now).TotalSeconds);
        if (sec == _timerLastShown) return;
        _timerLastShown = sec;
        var txt = FmtTimer(end - now);
        TimerLeft.Text = txt;
        CompactClock.Text = txt;
    }

    private void UpdateTimerView()
    {
        bool on = TimerRunning;
        TimerChips.IsVisible = !on;
        TimerCancel.IsVisible = on;
        TimerLeft.IsVisible = on;
        TimerLabel.Text = on ? L.T("Sisa", "Remaining") : "Timer";
        if (on) TimerLeft.Text = FmtTimer(TimerRemaining);
    }

    // ================= Internet =================
    private void OnInternet(bool on)
    {
        if (!Settings.Current.InternetNotice || Quiet) return;
        if (on)
        {
            SetActIcon(WifiDot, WifiArcs, Color.FromRgb(48, 209, 88));
            SetActText(L.T("Internet tersambung lagi", "Back online"), "", Color.FromRgb(48, 209, 88));
        }
        else
        {
            SetActIcon(WifiDot, WifiArcs + WifiSlash, Color.FromRgb(255, 69, 58));
            SetActText(L.T("Internet terputus", "No internet"), "", Color.FromRgb(255, 69, 58));
        }
        Pop(Popup.Activity, 2.6);
    }

    // ================= Mikrofon dan kamera =================
    private void OnPrivacy(PrivacyInfo p)
    {
        var old = _privacy;
        _privacy = p;
        bool en = Settings.Current.PrivacyIndicator;
        MicDot.IsVisible = en && p.Mic;
        CamDot.IsVisible = en && p.Camera;
        if (!en || Quiet) { Apply(); return; }
        if (p.Camera && !old.Camera)
        {
            SetActIcon(CamFill, null, CamColor);
            SetActText(L.T("Kamera sedang dipakai", "Camera in use"), p.CameraApp, CamColor);
            Pop(Popup.Activity, 2.6);
        }
        else if (p.Mic && !old.Mic)
        {
            SetActIcon(MicFill, MicStroke, MicColor);
            SetActText(L.T("Mikrofon sedang dipakai", "Microphone in use"), p.MicApp, MicColor);
            Pop(Popup.Activity, 2.6);
        }
        else Apply();
    }

    // ================= Garis waktu: klik atau seret =================
    private bool _dragging;
    private double _dragFrac;

    private double FracAt(PointerEventArgs e) =>
        MediaBar.Bounds.Width <= 0 ? 0 : Math.Clamp(e.GetPosition(MediaBar).X / MediaBar.Bounds.Width, 0, 1);

    private void OnSeekPressed(object? sender, PointerPressedEventArgs e)
    {
        var m = _media;
        if (m == null || _src == null || m.Duration <= TimeSpan.Zero || MediaBar.Bounds.Width <= 0) return;
        if (!e.GetCurrentPoint(MediaBar).Properties.IsLeftButtonPressed) return;
        e.Handled = true;
        _dragging = true;
        _dragFrac = FracAt(e);
        e.Pointer.Capture(MediaBar);
        SetBarThick(true);
        UpdateTimeline();
    }

    private void OnSeekMoved(object? sender, PointerEventArgs e)
    {
        if (!_dragging) return;
        _dragFrac = FracAt(e);
        UpdateTimeline();
    }

    private async void OnSeekReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (!_dragging) return;
        _dragging = false;
        _dragFrac = FracAt(e);
        e.Pointer.Capture(null);
        SetBarThick(MediaBar.IsPointerOver);
        var m = _media;
        if (m == null || _src == null || m.Duration <= TimeSpan.Zero) return;
        _seekPos = TimeSpan.FromSeconds(m.Duration.TotalSeconds * _dragFrac);
        _seekAt = DateTime.Now;
        UpdateTimeline();
        try { await _src.SeekAsync(_seekPos); } catch { }
    }

    /// <summary>Garis waktu sedikit menebal saat disentuh kursor, supaya mudah diseret.</summary>
    private void SetBarThick(bool thick)
    {
        double h = thick || _dragging ? 8 : 5;
        if (MediaBar.BarHeight == h) return;
        MediaBar.BarHeight = h;
        MediaBar.InvalidateVisual();
    }

    /// <summary>Putar roda tetikus di atas pulau untuk mengubah volume.</summary>
    private void OnWheel(object? sender, PointerWheelEventArgs e)
    {
        if (_src == null || !Settings.Current.WheelVolume || Math.Abs(e.Delta.Y) < 0.01) return;
        e.Handled = true;
        _wheelUntil = DateTime.Now.AddSeconds(1.4);
        _src.ChangeVolume(Math.Sign(e.Delta.Y) * 0.04);
    }
    private DateTime _wheelUntil;

    private static string Fmt(TimeSpan t)
    {
        if (t < TimeSpan.Zero) t = TimeSpan.Zero;
        return t.TotalHours >= 1 ? t.ToString(@"h\:mm\:ss") : $"{(int)t.TotalMinutes}:{t.Seconds:00}";
    }

    private void UpdateClock()
    {
        var now = DateTime.Now;
        var hm = now.ToString("HH:mm", CultureInfo.InvariantCulture);
        CompactClock.Text = TimerRunning ? FmtTimer(TimerRemaining) : hm;
        CompactClock.Foreground = TimerRunning ? TimerBrush : Brushes.White;
        InfoTime.Text = hm;
        var d = now.ToString(L.En ? "dddd, MMMM d" : "dddd, d MMMM", L.Culture);
        InfoDate.Text = d.Length > 0 ? char.ToUpper(d[0]) + d[1..] : d;
        if (_hover && _media != null) UpdateTimeline();
    }

    /// <summary>Ambil warna menonjol dari sampul lagu, untuk warna batang equalizer.</summary>
    /// <summary>Garis waktu dan cahaya lembut di belakang sampul mengikuti warna lagu.</summary>
    private void ApplyAccent()
    {
        var a = Settings.Current.AccentFromArt ? _accent : Color.FromRgb(235, 235, 245);
        // Campur dengan putih supaya tetap terang dan mudah dibaca.
        var bar = Color.FromRgb((byte)((a.R + 255 * 2) / 3), (byte)((a.G + 255 * 2) / 3), (byte)((a.B + 255 * 2) / 3));
        MediaBar.FillBrush = new SolidColorBrush(bar);
        bool hasArt = _media?.Thumbnail != null;
        MediaArtGlow.BoxShadow = hasArt
            ? new BoxShadows(new BoxShadow { OffsetY = 5, Blur = 22, Spread = -2, Color = Color.FromArgb(110, a.R, a.G, a.B) })
            : default;
        // Warna pulau dan garis tepi berwarna. Tanpa lagu, garis tepi memakai ungu Byte.
        Color? edge = null;
        if (Settings.Current.ColorEdge)
            edge = _media != null && Settings.Current.AccentFromArt ? _accent : Color.FromRgb(0xB6, 0x9C, 0xFB);
        Surface.SetLook(PillSurface.FillFor(Settings.Current.IslandColor), edge);
    }

    public static Color AccentFrom(Bitmap bmp)
    {
        try
        {
            int w = bmp.PixelSize.Width, hgt = bmp.PixelSize.Height;
            if (w <= 0 || hgt <= 0 || w > 4096 || hgt > 4096) return Color.FromRgb(120, 230, 160);
            var buf = new byte[w * hgt * 4];
            var h = GCHandle.Alloc(buf, GCHandleType.Pinned);
            try { bmp.CopyPixels(new PixelRect(0, 0, w, hgt), h.AddrOfPinnedObject(), buf.Length, w * 4); }
            finally { h.Free(); }
            bool rgba = bmp.Format?.Equals(PixelFormat.Rgba8888) == true;
            int step = Math.Max(1, Math.Min(w, hgt) / 14);
            double bestScore = -1, br = 0, bg = 0, bb = 0;
            for (int y = 0; y < hgt; y += step)
            for (int x = 0; x < w; x += step)
            {
                int i = y * w + x;
                double c0 = buf[i * 4], c1 = buf[i * 4 + 1], c2 = buf[i * 4 + 2];
                double r = rgba ? c0 : c2, g = c1, b = rgba ? c2 : c0;
                double max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b));
                double sat = max <= 0 ? 0 : (max - min) / max, val = max / 255.0;
                double score = sat * 0.7 + val * 0.3;
                if (val < 0.2) score *= 0.3;
                if (score > bestScore) { bestScore = score; br = r; bg = g; bb = b; }
            }
            // Cerahkan supaya tetap terlihat di atas latar hitam.
            double m2 = Math.Max(br, Math.Max(bg, bb));
            if (m2 < 1) return Color.FromRgb(120, 230, 160);
            double k = 235 / m2;
            byte R = (byte)Math.Min(255, br * k), G = (byte)Math.Min(255, bg * k), B = (byte)Math.Min(255, bb * k);
            // Kalau hampir abu-abu, campur dengan putih agar tetap enak dilihat.
            return Color.FromRgb(R, G, B);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            if (Environment.GetEnvironmentVariable("PULAU_DEBUG") == "1") Console.Error.WriteLine(ex);
            return Color.FromRgb(120, 230, 160);
        }
    }

    // ================= Lirik =================
    private bool CompactShowsLyrics => !TimerRunning && CompactShowsLyricsRaw;
    private bool CompactShowsLyricsRaw =>
        Settings.Current.LyricsEnabled && _media != null && _media.IsPlaying
        && _lyricsState == LyricsState.Found && _lyrics?.HasSynced == true;

    private static string KeyOf(MediaInfo m) => (m.Title + "\u0001" + m.Artist).ToLowerInvariant();

    private void ClearLyrics()
    {
        _lyrics = null;
        _lyricsKey = "";
        _lyricsState = LyricsState.Off;
        _lyricIdx = int.MinValue;
        UpdateLyricsView();
    }

    private void RequestLyrics(MediaInfo m)
    {
        if (!Settings.Current.LyricsEnabled || string.IsNullOrWhiteSpace(m.Title)) { ClearLyrics(); return; }
        var key = KeyOf(m);
        if (key == _lyricsKey && _lyricsState != LyricsState.Off) return;
        _lyricsKey = key;
        _lyrics = null;
        _lyricIdx = int.MinValue;
        _lyricsState = LyricsState.Loading;
        UpdateLyricsView();
        Task<Lyrics?> task;
        try { task = LyricsProvider(m); }
        catch { task = Task.FromResult<Lyrics?>(null); }
        task.ContinueWith(t =>
        {
            Dbg($"lyrics done {t.Status}");
            var result = t.Status == TaskStatus.RanToCompletion ? t.Result : null;
            Dispatcher.UIThread.Post(() =>
            {
                Dbg($"lyrics apply key match={_lyricsKey == key} result={(result == null ? "null" : result.Synced.Count.ToString())}");
                if (_lyricsKey != key) return; // lagu sudah berganti
                _lyrics = result;
                _lyricsState = result == null || result.IsEmpty ? LyricsState.NotFound : LyricsState.Found;
                _lyricIdx = int.MinValue;
                UpdateLyricsView();
                Apply();
            });
        }, TaskScheduler.Default);
    }

    private string _lang = "";

    /// <summary>Teks tetap di pulau mengikuti bahasa yang dipilih.</summary>
    private void ApplyLanguage()
    {
        var lang = L.Resolve(Settings.Current.Language);
        if (lang == _lang) return;
        _lang = lang;
        ToolTip.SetTip(BtnPrev, L.T("Sebelumnya", "Previous"));
        ToolTip.SetTip(BtnPlay, L.T("Putar / jeda", "Play / pause"));
        ToolTip.SetTip(BtnNext, L.T("Berikutnya", "Next"));
        InfoHint.Text = L.T("Tidak ada\nmedia diputar", "Nothing\nplaying");
        Timer5.Content = L.T("5 mnt", "5 min");
        Timer15.Content = L.T("15 mnt", "15 min");
        Timer25.Content = L.T("25 mnt", "25 min");
        TimerCancel.Content = L.T("Batal", "Cancel");
        if (!TimerRunning) TimerLabel.Text = "Timer";
        else TimerLabel.Text = L.T("Sisa", "Remaining");
        UpdateClock();
        UpdateBatteryGlyphs();
        if (_media != null) MediaApp.Text = string.IsNullOrEmpty(_media.AppName) ? L.T("Sedang diputar", "Now playing") : _media.AppName;
        UpdateLyricsView();
    }

    private void OnSettingsChanged()
    {
        ApplyLanguage();
        UpdateLyricsButton();
        MicDot.IsVisible = Settings.Current.PrivacyIndicator && _privacy.Mic;
        CamDot.IsVisible = Settings.Current.PrivacyIndicator && _privacy.Camera;
        DndMoon.IsVisible = Quiet;
        ApplyAccent();
        if (Settings.Current.LyricsEnabled && _media != null) RequestLyrics(_media);
        else if (!Settings.Current.LyricsEnabled) { _lyricsState = LyricsState.Off; UpdateLyricsView(); }
        Apply();
    }

    private void UpdateLyricsButton()
    {
        LyricsGlyph.Opacity = Settings.Current.LyricsEnabled ? 1 : 0.4;
        ToolTip.SetTip(BtnLyrics, Settings.Current.LyricsEnabled ? L.T("Sembunyikan lirik", "Hide lyrics") : L.T("Tampilkan lirik", "Show lyrics"));
    }

    private void UpdateLyricsView()
    {
        bool show = Settings.Current.LyricsEnabled && _media != null && _lyricsState != LyricsState.Off;
        Dbg($"lyricsView show={show} state={_lyricsState} en={Settings.Current.LyricsEnabled} media={_media != null}");
        LyricsPanel.IsVisible = show;
        LyricsSynced.IsVisible = false;
        LyricsPlainScroll.IsVisible = false;
        LyrStatus.IsVisible = false;
        if (!show) return;
        // Status singkat (mencari / tidak ketemu) cukup satu baris; lirik dapat ruang penuh.
        LyricsPanel.Height = _lyricsState == LyricsState.Found && (_lyrics!.HasSynced || !string.IsNullOrWhiteSpace(_lyrics.Plain)) ? 86 : 26;
        switch (_lyricsState)
        {
            case LyricsState.Loading:
                LyrStatus.Text = L.T("Mencari lirik…", "Finding lyrics…"); LyrStatus.IsVisible = true; break;
            case LyricsState.NotFound:
                LyrStatus.Text = L.T("Lirik tidak ditemukan", "No lyrics found"); LyrStatus.IsVisible = true; break;
            case LyricsState.Found when _lyrics!.HasSynced:
                LyricsSynced.IsVisible = true; UpdateLyricLine(true); break;
            case LyricsState.Found when !string.IsNullOrWhiteSpace(_lyrics!.Plain):
                LyrPlain.Text = _lyrics.Plain.Trim(); LyricsPlainScroll.IsVisible = true;
                LyricsPlainScroll.Offset = new Vector(0, 0); break;
            default:
                LyrStatus.Text = L.T("Lagu instrumental", "Instrumental"); LyrStatus.IsVisible = true; break;
        }
    }

    private void UpdateLyricLine(bool force)
    {
        var l = _lyrics;
        var m = _media;
        if (l == null || !l.HasSynced || m == null) return;
        int i = l.IndexAt(m.CurrentPosition);
        if (!force && i == _lyricIdx) return;
        bool animate = !force && _lyricIdx != int.MinValue && i > _lyricIdx;
        _lyricIdx = i;
        if (animate) { _lyr.Snap(1); _lyr.Set(0, 0.5, 0.86); Kick(); }
        string Line(int k) => k >= 0 && k < l.Synced.Count ? l.Synced[k].Text : "";
        var cur = Line(i);
        LyrPrev.Text = Line(i - 1);
        LyrCur.Text = string.IsNullOrWhiteSpace(cur) ? "♪" : cur;
        LyrNext.Text = Line(i + 1);
        CompactLyric.Text = string.IsNullOrWhiteSpace(cur) ? "♪" : cur;
    }

    // ================= Untuk pratinjau =================
    public void ForceExpanded(bool on) { _hover = on; _pointerInside = on; _pointerChangedAt = DateTime.Now; Apply(); }
    public void PreviewTrack() => Pop(Popup.Track, 60);
    public void PreviewEndPopup() { _popup = Popup.None; Apply(); }

    public void PreviewTopCovered(bool on) { _topCovered = on; Apply(); }
    public void PreviewGlow(double p, Color c) { _glowColor = c; _glowP = p; ApplyFrame(); }
}
