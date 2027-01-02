using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;
using Avalonia.Media.Imaging;
using Avalonia.Media.Transformation;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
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
    private const double ShelfW = 372, ShelfH = 74, ShelfR = 28;   // file sedang diseret ke pulau
    private const double ShelfStripH = 66;                         // baris rak di bawah isi pulau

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
    private const string MicSlash = " M4.5,3.5 L19.5,20.5";
    private const string TrayStroke = "M3.5,13.5 L6,5.5 A1.5,1.5 0 0 1 7.4,4.5 H16.6 A1.5,1.5 0 0 1 18,5.5 L20.5,13.5 V18.5 A1.5,1.5 0 0 1 19,20 H5 A1.5,1.5 0 0 1 3.5,18.5 Z M3.5,13.5 H8.5 L10,16 H14 L15.5,13.5 H20.5";
    private const string FocusStroke = "M12,3 A9,9 0 1 1 11.99,3 Z M12,7.5 A4.5,4.5 0 1 1 11.99,7.5 Z";
    private const string FocusDot = "M12,10.3 A1.7,1.7 0 1 1 11.99,10.3 Z";
    private const string CupStroke = "M5,9.5 H16 V13.5 A5,5 0 0 1 11,18.5 H10 A5,5 0 0 1 5,13.5 Z M16,10.5 H17.3 A2.4,2.4 0 0 1 17.3,15.3 H15.6 M8.3,3.5 V6 M11.7,3.5 V6 M4.5,21 H16.5";
    private static readonly Color Red = Color.FromRgb(255, 69, 58), Teal = Color.FromRgb(94, 234, 212),
        TimerOrange = Color.FromRgb(255, 159, 10);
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
    private DateTime _suppressSince;
    // Kilau tepi: kemajuan 0..1, di bawah 0 = mati.
    private double _glowP = -1;
    private Color _glowColor = BatteryGlyph.Green;
    private bool Quiet => Settings.Current.QuietNow || (Settings.Current.CameraDnd && _privacy.Camera) || (Settings.Current.QuietInPresentation && _src != null && _src.PresentationMode);

    /// <summary>
    /// Cek cadangan apakah kursor masih di atas pulau (diisi oleh jendela di Windows),
    /// karena sinyal "kursor keluar" kadang tidak terkirim.
    /// </summary>
    public Func<double, bool?>? CursorInsidePill { get; set; }
    private readonly DateTime _startedAt = DateTime.Now;
    private Color _accent = Color.FromRgb(120, 230, 160), _artAccent = Color.FromRgb(120, 230, 160);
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
        public readonly TranslateTransform Move = new();
        public double LastBlur = -1;
    }
    private readonly System.Collections.Generic.Dictionary<Grid, LayerAnim> _la = new();
    // Isi yang baru muncul masuk berurutan dari bawah, baris demi baris.
    private readonly System.Collections.Generic.Dictionary<Control, (TranslateTransform T, Spring S)> _stag = new();
    // Ikon yang muncul dengan sedikit memantul.
    private readonly System.Collections.Generic.Dictionary<Control, (ScaleTransform T, Spring S)> _bounce = new();
    // Pulau sedikit mengecil saat ditekan, lalu memantul kembali.
    private readonly Spring _press = new(1) { Epsilon = 0.0006 };
    private readonly ScaleTransform _pressScale = new(1, 1);
    private Grid? _active;
    // Geser pulau ke kiri atau kanan untuk ganti lagu: isi pulau ikut bergeser sedikit.
    private readonly Spring _swipe = new(0) { Epsilon = 0.05 };
    private readonly Spring _bub = new(0) { Epsilon = 0.05 };
    private static readonly IBrush HintBg = new SolidColorBrush(Color.FromArgb(46, 255, 255, 255));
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
    private static double MotionScale => Calm ? 0.7 : Settings.Current.Motion switch
    {
        "Cepat" => 0.75,
        "Normal" => 1.0,
        _ => 1.3,
    };
    /// <summary>Gerak tenang: efek animasi Windows dimatikan atau Penghemat baterai aktif (kalau diikuti).</summary>
    private static bool Calm;

    /// <summary>Ukuran atau posisi pulau berubah (dipakai jendela untuk mengatur area klik).</summary>
    public event Action? PillGeometryChanged;
    /// <summary>Kotak pulau saat ini, dalam koordinat tampilan ini.</summary>
    public Rect PillRect => Surface.PillRect;
    /// <summary>Pulau ditambah gelembung aktivitas: area yang bisa diklik.</summary>
    public Rect HitRect => Surface.BubbleRect.Width > 1 ? Surface.PillRect.Union(Surface.BubbleRect) : Surface.PillRect;

    public IslandView()
    {
        InitializeComponent();
        _layers = new[] { PeekLayer, CompactLayer, ActivityLayer, TrackLayer, NoticeLayer, ShelfLayer, MediaLayer, InfoLayer, ClipLayer, NoteLayer, ControlLayer, HistLayer, PanelLayer, LauncherLayer };

        foreach (var l in _layers)
        {
            var a = new LayerAnim();
            _la[l] = a;
            l.RenderTransformOrigin = new RelativePoint(0.5, 0, RelativeUnit.Relative);
            l.RenderTransform = new TransformGroup { Children = { a.Scale, a.Move } };
            l.Opacity = 0;
            l.IsVisible = false;
        }
        LyricsSynced.RenderTransform = _lyrMove;
        // Klik lirik: salin baris yang sedang dinyanyikan.
        LyricsSynced.Background = Brushes.Transparent;
        LyricsSynced.Cursor = new Cursor(StandardCursorType.Hand);
        LyricsSynced.PointerReleased += (_, e) => { if (e.InitialPressMouseButton == MouseButton.Left) { e.Handled = true; CopyLyricLine(); } };
        ToolTip.SetTip(LyricsSynced, L.T("Klik untuk menyalin baris ini", "Click to copy this line"));
        CompactLyric.RenderTransform = _compactLyrMove;
        PillHost.SizeChanged += (_, _) => ApplyFrame();
        PillHost.PointerWheelChanged += OnWheel;
        Timer5.Click += (_, _) => StartTimer(Settings.Current.TimerMinutes);
        Timer5.PointerWheelChanged += OnTimerWheel;
        Timer15.PointerWheelChanged += OnTimer2Wheel;
        SwStart.Click += (_, _) => StartStopwatch();
        SwPause.Click += (_, _) => PauseStopwatch();
        SwReset.Click += (_, _) => StopStopwatch();
        BtnShuffle.Click += async (_, _) => { if (_src != null) await _src.ToggleShuffleAsync(); };
        BtnRepeat.Click += async (_, _) => { if (_src != null) await _src.CycleRepeatAsync(); };
        VolBar.PointerPressed += OnVolPressed;
        VolBar.PointerMoved += OnVolMoved;
        VolBar.PointerReleased += (_, e) => { if (_volDragging) { _volDragging = false; e.Pointer.Capture(null); } };
        VolBar.PointerCaptureLost += (_, _) => _volDragging = false;
        PillHost.DoubleTapped += OnDoubleTapped;
        NoteInput.KeyDown += OnNoteKey;
        NoteInput.TextChanged += (_, _) => OnNoteTextChanged();
        HistClear.Click += (_, _) => { _hist.Clear(); RebuildHistRows(); Apply(); };
        MediaRemaining.PointerPressed += (_, e) => { e.Handled = true; _showTotal = !_showTotal; Settings.Current.ShowTotalTime = _showTotal; Settings.Save(); UpdateTimeline(); };
        MediaRemaining.Cursor = new Cursor(StandardCursorType.Hand);
        MediaBar.PointerWheelChanged += OnTimelineWheel;
        CcBtn.Click += (_, _) => ToggleControl();
        MicLevelBars.LevelSource = () => _src?.MicLevel ?? -1;
        Timer15.Click += (_, _) => StartTimer(Settings.Current.Timer2Minutes);
        TimerFocus.Click += (_, _) => StartFocus();
        MicBtnMedia.Click += (_, _) => ToggleMic();
        MicBtnInfo.Click += (_, _) => ToggleMic();
        ShelfClearMedia.Click += (_, _) => ClearShelf();
        ShelfClearInfo.Click += (_, _) => ClearShelf();
        DragDrop.SetAllowDrop(PillHost, true);
        PillHost.AddHandler(DragDrop.DragEnterEvent, OnDragEnter);
        PillHost.AddHandler(DragDrop.DragOverEvent, OnDragOver);
        PillHost.AddHandler(DragDrop.DragLeaveEvent, OnDragLeave);
        PillHost.AddHandler(DragDrop.DropEvent, OnDrop);
        TimerCancel.Click += (_, _) => CancelTimer();
        TimerPlus5.Click += (_, _) => ExtendTimer(5);
        ClipClear.Click += (_, _) => { _clips.Clear(); SaveClipsIfKept(); RebuildClipRows(); Apply(); };
        MediaBar.PointerPressed += OnSeekPressed;
        MediaBar.PointerMoved += OnSeekMoved;
        MediaBar.PointerReleased += OnSeekReleased;
        MediaBar.PointerCaptureLost += (_, _) => { if (_dragging) { _dragging = false; SetBarThick(false); } };
        MediaBar.PointerEntered += (_, _) => SetBarThick(true);
        MediaBar.PointerExited += (_, _) => SetBarThick(false);

        PillHost.PointerEntered += (_, e) =>
        {
            // Kursor masuk lewat gelembung aktivitas: jangan membuka pulau.
            if (OverBubble(e.GetPosition(PillHost))) return;
            Dbg("enter");
            SetPointerInside(true);
            // Masuk lagi setelah mengeklik pemberitahuan: buka seperti biasa. Kadang kabar
            // "keluar" datang terlambat atau tidak datang sama sekali, jadi jangan menunggunya.
            if (_suppressHover && (DateTime.Now - _suppressSince).TotalMilliseconds > 700) _suppressHover = false;
            // Langsung terbuka tanpa jeda (kecuali saat sedang menyingkir, supaya tidak
            // terbuka sendiri ketika kursor lewat menuju tab).
            if (!_hover && !_peeking && !_suppressHover && !_menuOpen && Settings.Current.HoverDelay == 0) { _hover = true; Apply(); }
        };
        PillHost.PointerExited += (_, _) => { Dbg("exit"); SetPointerInside(false); };
        PillHost.PointerPressed += (_, e) =>
        {
            if (OverBubble(e.GetPosition(PillHost)) && e.GetCurrentPoint(PillHost).Properties.IsLeftButtonPressed)
            {
                e.Handled = true;
                TogglePanel(PanelKind.Activities);
                return;
            }
            if (_popup == Popup.Notice && _noticeAction != null && e.GetCurrentPoint(PillHost).Properties.IsLeftButtonPressed)
            {
                var act = _noticeAction;
                _noticeAction = null;
                // Lepaskan tangkapan kursor, supaya keluar-masuk kursor tetap terbaca setelah diklik.
                e.Pointer.Capture(null);
                _popup = Popup.None;
                _suppressHover = true;
                _suppressSince = DateTime.Now;
                _hover = false;
                Apply();
                try { act(); } catch (Exception ex) { Dbg("notice action: " + ex.Message); }
                e.Handled = true;
                return;
            }
            var props = e.GetCurrentPoint(PillHost).Properties;
            // 7.0: klik tengah bisa diatur di Pengaturan.
            if (props.IsMiddleButtonPressed && Settings.Current.MiddleClick != "auto")
            {
                e.Handled = true;
                MiddleClickAction(Settings.Current.MiddleClick);
                return;
            }
            // Klik tengah: putar atau jeda lagu.
            if (props.IsMiddleButtonPressed && _media == null && Settings.Current.NotesEnabled)
            {
                // Klik tengah tanpa lagu: buka catatan cepat.
                e.Handled = true;
                MenuAction?.Invoke("notes");
                return;
            }
            if (props.IsMiddleButtonPressed && _media != null && _src != null)
            {
                e.Handled = true;
                PlayGlyph.Data = Geo(_media.IsPlaying ? "GPlay" : "GPause");
                _ = _src.PlayPauseAsync();
                StartGlow(_accent);
                return;
            }
            // Klik kanan: menu cepat.
            if (props.IsRightButtonPressed)
            {
                e.Handled = true;
                ShowQuickMenu();
                return;
            }
            if (!_hover && props.IsLeftButtonPressed)
            {
                _pointerInside = true; _hover = true; Apply();
            }
        };
        // 6.0: Ctrl + seret memindahkan pulau. Dipasang paling awal supaya tidak dianggap geser lagu.
        PillHost.AddHandler(PointerPressedEvent, OnMovePressed, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        PillHost.AddHandler(PointerMovedEvent, OnMoveMoved, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        PillHost.AddHandler(PointerReleasedEvent, OnMoveReleased, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        PillHost.AddHandler(PointerPressedEvent, OnSwipePressed, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        // Tekan pulau: sedikit mengecil, lalu memantul kembali saat dilepas.
        PillHost.RenderTransformOrigin = new RelativePoint(0.5, 0, RelativeUnit.Relative);
        PillHost.RenderTransform = _pressScale;
        PillHost.AddHandler(PointerPressedEvent, (_, e) =>
        {
            if (InOwnGestureArea(e.Source) || !e.GetCurrentPoint(PillHost).Properties.IsLeftButtonPressed) return;
            if (!Surface.PillRect.Contains(e.GetPosition(PillHost))) return;
            _pressAt = DateTime.Now; _pressPos = e.GetPosition(PillHost); _longFired = false;
            // Tahan 0,6 detik: Pusat Kontrol. Pakai pewaktu sendiri, karena gambar tidak selalu diperbarui saat diam.
            var at = _pressAt;
            DispatcherTimer.RunOnce(() => { if (_pressAt == at) CheckLongPress(DateTime.Now); }, TimeSpan.FromMilliseconds(620));
            if (!AnimationsEnabled || Calm) return;
            _press.Set(0.965, 0.16, 1.0);
            Kick();
        }, Avalonia.Interactivity.RoutingStrategies.Tunnel, handledEventsToo: true);
        PillHost.AddHandler(PointerMovedEvent, (_, e) =>
        {
            if (_pressAt != DateTime.MinValue && Point.Distance(e.GetPosition(PillHost), _pressPos) > 6) _pressAt = DateTime.MinValue;
        }, Avalonia.Interactivity.RoutingStrategies.Tunnel, handledEventsToo: true);
        void Release() { _pressAt = DateTime.MinValue; if (_press.Target < 1) { _press.Set(1, 0.46, 0.42); Kick(); } }
        PillHost.AddHandler(PointerReleasedEvent, (_, _) =>
        {
            // "Buka dengan klik saja": klik singkat pada pulau kecil membukanya.
            bool click = _pressAt != DateTime.MinValue && !_longFired && (DateTime.Now - _pressAt).TotalMilliseconds < 500;
            Release();
            if (click && Settings.Current.HoverDelay < 0 && !_hover && !_swiping && !_menuOpen && !_ccOpen && !_histOpen && _panel == PanelKind.None)
            { _hover = true; Apply(); }
        }, Avalonia.Interactivity.RoutingStrategies.Tunnel, handledEventsToo: true);
        PillHost.AddHandler(PointerCaptureLostEvent, (_, _) => Release(), Avalonia.Interactivity.RoutingStrategies.Bubble, handledEventsToo: true);
        PillHost.PointerExited += (_, _) => Release();
        PillHost.PointerMoved += OnSwipeMoved;
        PillHost.PointerReleased += OnSwipeReleased;
        PillHost.PointerCaptureLost += (_, _) => EndSwipe(false);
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
        if (_hover || _pointerInside || _ccOpen || _notesOpen) MemoryTidy.Touch();

        // Cadangan: tanya posisi kursor langsung (di Windows), kalau sinyal keluar/masuk terlewat.
        if (_hover || _pointerInside || _peeking || _ccOpen)
        {
            var inside = CursorInsidePill?.Invoke(_peeking ? 9 : 3);
            if (inside.HasValue) SetPointerInside(inside.Value);
        }

        var since = now - _pointerChangedAt;
        double openDelay = _peeking ? Math.Max(220, Settings.Current.HoverDelay) : Settings.Current.HoverDelay;
        if (!_hover && _pointerInside && !_suppressHover && !_menuOpen && Settings.Current.HoverDelay >= 0 && since.TotalMilliseconds >= openDelay) { _hover = true; Apply(); }
        else if (_hover && !_keyOpen && !_holdOpen && !_pointerInside && since.TotalMilliseconds >= 260 && now >= _wheelUntil && !_dragging) { _hover = false; Apply(); }

        // Penjaga: kalau layar berhenti mengirim bingkai (misalnya jendela disembunyikan), selesaikan animasi.
        if (_loopRunning && (now - _lastFrameWall).TotalMilliseconds > 300)
        {
            _loopRunning = false;
            SnapAll(); ApplyFrame(); Settled?.Invoke();
        }

        if (_hover && _media != null) { UpdateTimeline(); UpdateVolumeBar(); }

        if (_lyricsState == LyricsState.Found && _lyrics?.HasSynced == true && _media != null
            && (now - _lastLyricCheck).TotalMilliseconds >= 100)
        {
            _lastLyricCheck = now;
            UpdateLyricLine(false);
        }

        if (TimerRunning) TickTimer(now);
        if (StopwatchActive) TickStopwatch();
        SaveTimerMinutesIfDue();
        if (_lyricsState == LyricsState.Found && _lyrics?.HasSynced == true && _media != null) UpdateKaraoke();

        // Seret file: selesai kalau kursor sudah keluar (atau tidak ada kabar lagi dari Windows).
        if (_dropping && ((_dragLeft && (now - _dragSeen).TotalMilliseconds > 140) || (now - _dragSeen).TotalSeconds > 8))
        {
            _dropping = false;
            Apply();
        }

        // Pemberitahuan tetap tampil selama kursor ada di atasnya (paling lama sampai batasnya).
        if (_popup == Popup.Notice && _pointerInside && now < _noticeMax && _popupUntil < now.AddSeconds(1.2))
            _popupUntil = now.AddSeconds(1.2);
        if (_popup != Popup.None && now >= _popupUntil)
        {
            if (_popup == Popup.Notice) _noticeAction = null;
            _popup = Popup.None;
            // Pemberitahuan berikutnya di antrean langsung menyusul.
            if (!ShowNextQueued()) Apply();
        }

        if ((now - _lastClock).TotalMilliseconds >= 500)
        {
            _lastClock = now;
            UpdateClock();
            OnHalfSecond(now);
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
        m |= _fill.Step(dt); m |= _lyr.Step(dt); m |= _swipe.Step(dt); m |= _bub.Step(dt);
        if (_glowP >= 0)
        {
            _glowP += dt / 1.9;
            if (_glowP > 1) _glowP = -1; else m = true;
        }
        foreach (var a in _la.Values) { m |= a.Op.Step(dt); m |= a.Sc.Step(dt); }
        foreach (var (_, (_, sp)) in _stag) m |= sp.Step(dt);
        foreach (var (_, (_, sp)) in _bounce) m |= sp.Step(dt);
        m |= _press.Step(dt);
        return m;
    }

    private void SnapAll()
    {
        foreach (var sp in new[] { _sw, _sh, _sr, _fill, _lyr, _swipe, _bub }) sp.Snap(sp.Target);
        _glowP = -1;
        foreach (var a in _la.Values) { a.Op.Snap(a.Op.Target); a.Sc.Snap(a.Sc.Target); }
        foreach (var (_, (_, sp)) in _stag) sp.Snap(sp.Target);
        foreach (var (_, (_, sp)) in _bounce) sp.Snap(sp.Target);
        _press.Snap(_press.Target);
    }

    /// <summary>Tulis nilai pegas saat ini ke tampilan.</summary>
    private void ApplyFrame()
    {
        // Tidak ada perubahan ukuran kontrol di sini: hanya gambar dan potongan yang berubah,
        // jadi tiap bingkai tidak perlu menyusun ulang tata letak.
        double w = Math.Max(2, _sw.Value), h = Math.Max(2, _sh.Value);
        double r = Math.Clamp(_sr.Value, 0, Math.Min(w, h) / 2);
        // Sudut lembut (5.0): pulau besar sedikit lebih kotak, pulau ringkas tetap bulat.
        if (PillSurface.SoftCorners && h > 40) r = Math.Min(r, 14 + (h - 40) * 0.05);
        double hostW = PillHost.Bounds.Width > 0 ? PillHost.Bounds.Width : 460;
        // Byte 6.0: aktivitas kedua tampil sebagai gelembung bulat di kanan pulau; keduanya tetap di tengah.
        double bub = Math.Clamp(_bub.Value, 0, BubbleSize * 1.15);
        double gap = bub > 0.5 ? BubbleGap * Math.Min(1, bub / BubbleSize) : 0;
        double total = w + (bub > 0.5 ? gap + bub : 0);
        var rect = new Rect(Math.Round((hostW - total) / 2 * 4) / 4, 0, w, h);
        double shift = rect.X - Math.Round((hostW - w) / 2 * 4) / 4;
        var bubRect = bub > 0.5 ? new Rect(rect.Right + gap, Math.Max(0, (CompactH - bub) / 2), bub, bub) : default;
        if (bubRect != Surface.BubbleRect) { Surface.SetBubble(bubRect); Bubble.Area = bubRect; PillGeometryChanged?.Invoke(); }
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
            a.Move.X = (l == CompactLayer || l == TrackLayer || l == MediaLayer ? Math.Round(_swipe.Value * 4) / 4 : 0) + shift;
            // Sedikit kabur saat muncul/hilang supaya pergantian isi terasa halus.
            double blur = AnimationsEnabled && !_blurOff && op > 0.004 && op < 0.985 ? Math.Round((1 - op) * 7 * 2) / 2 : 0;
            if (blur != a.LastBlur)
            {
                a.LastBlur = blur;
                l.Effect = blur > 0 ? new ImmutableBlurEffect(blur) : null;
            }
        }

        // Geser untuk ganti lagu: tanda panah muncul di sisi tujuan.
        double sv = _swipe.Value;
        double hintOp = Math.Clamp((Math.Abs(sv) - 4) / 30, 0, 1);
        if (hintOp > 0)
        {
            bool nextDir = sv < 0;
            SwipeHintPath.Data = Geo(nextDir ? "GSwipeNext" : "GSwipePrev");
            bool small = h < 60;
            double d = small ? 24 : 28, pad = small ? 5 : 12;
            SwipeHint.Width = SwipeHint.Height = d;
            SwipeHint.CornerRadius = new CornerRadius(d / 2);
            SwipeHint.Background = small ? Brushes.Black : HintBg;
            double hx = nextDir ? rect.Right - d - pad : rect.X + pad;
            Canvas.SetLeft(SwipeHint, hx);
            Canvas.SetTop(SwipeHint, small ? rect.Y + (h - d) / 2 - 1 : rect.Y + 46 - d / 2);
        }
        SwipeHint.Opacity = hintOp;
        foreach (var (_, (t, sp)) in _stag) t.Y = Math.Round(sp.Value * 4) / 4;
        foreach (var (_, (t, sp)) in _bounce) t.ScaleX = t.ScaleY = sp.Value;
        _pressScale.ScaleX = _press.Value;
        _pressScale.ScaleY = 1 - (1 - _press.Value) * 0.7;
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
        src.MicMuteChanged += OnMicMute;
        src.DriveChanged += OnDrive;
        src.NumLockChanged += ShowNum;
        src.ScrollLockChanged += ShowScroll;
        src.KeyboardLayoutChanged += ShowKeyboard;
        if (!App.PreviewMode)
        {
            _dlWatch = DownloadWatch.TryStart(FolderWatcher.DownloadsFolder);
            if (_dlWatch != null) _dlWatch.Changed += a => Dispatcher.UIThread.Post(() => OnDownloadActivity(a));
        }
        src.BatterySaverChanged += ShowSaver;
        src.BatterySaverChanged += on => SaverOn = on;
        _micMuted = src.MicMuted;
        UpdateMicView();
        _battery = src.Battery;
        UpdateBatteryGlyphs();
        ApplyAccent();
        AttachV4(src);
        AttachV7(src);
        if (src.CurrentMedia != null) OnMedia(src.CurrentMedia);
        Apply();
    }

    // ================= Keadaan =================
    private void Apply()
    {
        _peeking = false;
        if (_ccOpen) { RefreshControl(); ControlLayer.Height = _ccH; Show(ControlLayer, 372, _ccH, 30); return; }
        if (_dropping) { Show(ShelfLayer, ShelfW, ShelfH, ShelfR); return; }
        if (_notesOpen) { NoteLayer.Height = _noteH; Show(NoteLayer, 360, _noteH, 28); return; }
        if (_launchOpen) { LauncherLayer.Height = _launchH; Show(LauncherLayer, 380, _launchH, 28); return; }
        if (_histOpen) { HistLayer.Height = _histH; Show(HistLayer, 360, _histH, 28); return; }
        if (_panel != PanelKind.None) { PanelLayer.Height = _panelH; Show(PanelLayer, 360, _panelH, 28); return; }
        if (_clipOpen) { ClipLayer.Height = _clipH; Show(ClipLayer, 360, _clipH, 28); return; }
        if (_popup == Popup.Notice && _noticeAction != null) { Show(NoticeLayer, NoticeW, NoticeH, NoticeR); return; }
        if (_hover && !(_popup == Popup.Activity && DateTime.Now < _wheelUntil))
        {
            if (_media != null)
            {
                UpdateTimeline();
                double mh = MediaH + (LyricsPanel.IsVisible ? LyricsPanel.Height + 12 : 0) + (ShelfStripMedia.IsVisible ? ShelfStripH : 0);
                MediaLayer.Height = mh;
                UpdateVolumeBar();
                Show(MediaLayer, MediaW, mh, MediaR);
            }
            else
            {
                UpdateClock();
                UpdateExtras(false);
                double ih = InfoH + (InfoHeader.Height - 110) + (InfoForecast.IsVisible ? 68 : 0) + (InfoExtras.IsVisible ? 38 : 0) + (ShelfStripInfo.IsVisible ? ShelfStripH : 0);
                InfoLayer.Height = ih;
                Show(InfoLayer, InfoW, ih, InfoR);
            }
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
        int dots = (pi ? (_privacy.Mic && !_micMuted ? 1 : 0) + (_privacy.Camera ? 1 : 0) : 0) + (Quiet ? 1 : 0) + (_micMuted ? 1 : 0);
        DndMoon.IsVisible = Quiet;
        bool badge = _shelf.Count > 0;
        ShelfBadge.IsVisible = badge;
        string left = Settings.Current.CompactLeft;
        bool wx = !hasMedia && _weather != null && Settings.Current.WeatherReady && left is "auto" or "weather";
        WxCompact.IsVisible = wx;
        // 15 menit sebelum waktu sholat, sisa waktunya tampil di kiri pulau kecil.
        string? prayerSoon = !lyricLine ? PrayerSoonText() : null;
        bool leftDate = (!hasMedia && !lyricLine && left == "date") || prayerSoon != null;
        CompactLeftDate.IsVisible = leftDate;
        if (prayerSoon != null) { CompactLeftDate.Text = prayerSoon; WxCompact.IsVisible = wx = false; }
        else if (leftDate) CompactLeftDate.Text = DateTime.Now.ToString(L.En ? "ddd d" : "ddd d", L.Culture);
        CompactLeftDate.Foreground = prayerSoon != null ? new SolidColorBrush(PrayerGreen) : new SolidColorBrush(Color.FromArgb(200, 255, 255, 255));
        bool caps = _capsOn && Settings.Current.CapsBadge;
        CapsChip.IsVisible = caps;
        bool pct = !hasMedia && batt && Settings.Current.CompactPercent;
        CompactPct.IsVisible = pct;
        if (pct) CompactPct.Text = $"{_battery.Percent}%";
        int extraChars = lyricLine || ClockBusy ? 0 : Math.Max(0, (CompactClock.Text ?? "").Length - 5);
        bool micBars = pi && _privacy.Mic && !_micMuted && Settings.Current.MicMeter;
        MicBars.IsVisible = micBars;
        MicDot.IsVisible = pi && _privacy.Mic && !_micMuted && !micBars;
        double w = (lyricLine ? CompactLyricsW : hasMedia ? 236 : batt ? 148 : 112) + dots * 13 + extraChars * 7.4 + (wx ? (batt ? 70 : 60) : 0)
                   + (badge ? 26 + 6.5 * ShelfBadgeText.Text!.Length : 0);
        if (micBars) w += 7;
        if (leftDate) w += 20 + 7.2 * CompactLeftDate.Text!.Length;
        if (caps) w += 22;
        if (pct) w += 8 + 7 * CompactPct.Text!.Length;
        bool dl = _dl != null && Settings.Current.DownloadProgress;
        DlChip.IsVisible = dl;
        if (dl) { DlChipText.Text = DlShort(_dl!); w += 20 + 6.2 * DlChipText.Text.Length; }
        // Baru di 5.0: lebar ringkas bisa dipilih (sempit, normal, lebar).
        if (!lyricLine) w += Settings.Current.CompactWidth switch { "narrow" => -12, "wide" => 28, _ => 0 };
        CompactLayer.Width = w;
        CompactProg.IsVisible = hasMedia && Settings.Current.CompactProgress && _media!.Duration > TimeSpan.Zero;
        UpdateCompactProgress();
        CompactArt.IsVisible = hasMedia;
        CompactEq.IsVisible = hasMedia;
        CompactLyric.IsVisible = lyricLine;
        CompactClock.IsVisible = !lyricLine;
        CompactBattery.IsVisible = !hasMedia && batt;
        bool clockLeft = !hasMedia && batt && !wx && !leftDate;
        CompactClock.HorizontalAlignment = clockLeft ? Avalonia.Layout.HorizontalAlignment.Left : Avalonia.Layout.HorizontalAlignment.Center;
        CompactClock.Margin = clockLeft ? new Thickness(18, 0, 0, 0) : new Thickness(0);
        if (Math.Abs(w - RestW) > 0.5) { RestW = w; RestChanged?.Invoke(); }
        Show(CompactLayer, w, CompactH, CompactR);
    }

    /// <summary>
    /// Lebar pulau kecil saat diam (tanpa hover, pemberitahuan, atau mode menyingkir). Dipakai untuk
    /// melihat isi di samping pulau di tempat yang sama, apa pun bentuk pulau saat itu. Kalau tempatnya
    /// ikut bergeser saat pulau menyingkir, pulau bisa muncul dan hilang berulang.
    /// </summary>
    public double RestW { get; private set; } = 148;
    public const double RestH = CompactH;
    public event Action? RestChanged;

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
            double resp = (grow ? 0.52 : 0.44) * k, damp = Calm ? 1.0 : grow ? (k > 1 ? 0.82 : 0.78) : 0.92;
            // Gerak seperti cairan: saat membesar lebar memimpin dan tinggi menyusul sedikit,
            // saat mengecil tinggi lebih dulu turun lalu lebar menyusul.
            double lag = Calm ? 0 : 0.018 * k;
            if (grow) { _sw.Set(w, resp * 0.94, damp); _sh.Set(h, resp * 1.06, damp, lag); }
            else { _sh.Set(h, resp * 0.92, damp); _sw.Set(w, resp * 1.04, damp, lag); }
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
        if (layerChanged && _active != null && AnimationsEnabled && !Calm) Enter(layer);
        _active = layer;
        UpdateBubble();
        Kick();
    }

    /// <summary>Baris-baris isi baru masuk berurutan dari bawah, dan ikonnya memantul kecil.</summary>
    private void Enter(Grid layer)
    {
        double k = MotionScale;
        var kids = new System.Collections.Generic.List<Control>();
        foreach (var c in layer.Children)
            if (c is Control ctl && ctl.IsVisible && (ctl.RenderTransform == null || _stag.ContainsKey(ctl))) kids.Add(ctl);
        // Urut dari atas ke bawah, supaya urutan masuknya sama dengan yang terlihat.
        kids.Sort((a, b) => Grid.GetRow(a).CompareTo(Grid.GetRow(b)));
        // Hanya pulau yang punya beberapa baris yang perlu masuk berurutan.
        if (layer.Height > 56 && kids.Count > 0)
        {
            int i = 0, lastRow = -1;
            foreach (var c in kids)
            {
                int row = Grid.GetRow(c);
                if (row != lastRow) { i++; lastRow = row; }
                if (!_stag.TryGetValue(c, out var st))
                {
                    st = (new TranslateTransform(), new Spring(0) { Epsilon = 0.02 });
                    _stag[c] = st;
                    c.RenderTransform = st.T;
                }
                st.S.Snap(9 + i * 3);
                st.S.Set(0, 0.42 * k, 0.78, 0.02 * k + i * 0.035 * k);
            }
        }
        if (layer == NoticeLayer) Bounce(NoticeTile, 0.55);
        else if (layer == ActivityLayer) Bounce(ActIconBox, 0.6);
    }

    /// <summary>Ikon muncul dari kecil dengan sedikit pantulan.</summary>
    private void Bounce(Control c, double from)
    {
        if (!AnimationsEnabled || Calm) return;
        if (!_bounce.TryGetValue(c, out var b))
        {
            if (c.RenderTransform != null) return;
            b = (new ScaleTransform(1, 1), new Spring(1) { Epsilon = 0.001 });
            _bounce[c] = b;
            c.RenderTransformOrigin = RelativePoint.Center;
            c.RenderTransform = b.T;
        }
        b.S.Snap(from);
        b.S.Set(1, 0.42 * MotionScale, 0.5, 0.05 * MotionScale);
        Kick();
    }

    private void Pop(Popup kind, double seconds)
    {
        // Pemberitahuan yang tertimpa tanda singkat (misalnya volume) kembali lagi setelahnya.
        if (_popup == Popup.Notice && kind != Popup.Notice) RequeueCurrent();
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
        CheckLoud(level, muted);
        if (!_volDragging) VolBar.Value = muted ? 0 : level;
        // Saat volume digeser di pulau yang terbuka, tidak perlu pemberitahuan volume.
        if (DateTime.Now < _volQuietUntil) return;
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
        if (DateTime.Now < _volQuietUntil) return;
        if (!Settings.Current.VolumePopup || Quiet) return;
        SetActIcon(SunFill, SunRays);
        SetActBar(value / 100.0);
        ActValue.Text = $"{value}%";
        Pop(Popup.Activity, 1.8);
    }

    public void ShowNum(bool on)
    {
        if (!Settings.Current.VolumePopup || Quiet) return;
        SetActIcon(null, "M4,6 H20 V18 H4 Z M8,10 V14 M12,9.5 V14.5 M16,10 V14", on ? BatteryGlyph.Green : Color.FromArgb(160, 255, 255, 255));
        SetActText(on ? L.T("Num Lock aktif", "Num Lock on") : L.T("Num Lock mati", "Num Lock off"), "");
        Pop(Popup.Activity, 1.6);
    }

    // ================= Flashdisk, baterai penuh, disk hampir penuh, hujan =================
    private const string UsbStroke = "M9,2.5 H15 V8 H9 Z M7,8 H17 V18.5 A2.5,2.5 0 0 1 14.5,21 H9.5 A2.5,2.5 0 0 1 7,18.5 Z M10.5,4.5 V6 M13.5,4.5 V6";
    private const string DiskStroke = "M3,7 A2,2 0 0 1 5,5 H19 A2,2 0 0 1 21,7 V17 A2,2 0 0 1 19,19 H5 A2,2 0 0 1 3,17 Z M7,15 H11 M16.5,15 A0.5,0.5 0 1 1 16.49,15 Z";
    private const string RainStroke = "M7,15 A4.5,4.5 0 0 1 6.6,6.02 A6,6 0 0 1 18.2,5.2 A4.9,4.9 0 0 1 18,15 Z M8,18 L7,21 M12,18 L11,21 M16,18 L15,21";

    private void OnDrive(DriveNotice d)
    {
        if (!Settings.Current.DriveNotice || Quiet) return;
        string name = (string.IsNullOrWhiteSpace(d.Label) ? L.T("Flashdisk", "USB drive") : d.Label.Trim()) + $" ({d.Root.TrimEnd('\\', '/')})";
        if (d.Added)
        {
            string root = d.Root;
            ShowNotice(L.T("Flashdisk tersambung", "USB drive connected"),
                       name + " · " + L.T($"{FmtSize(d.FreeBytes)} kosong", $"{FmtSize(d.FreeBytes)} free"),
                       Blue, null, UsbStroke, null, L.T("Buka", "Open"), () => OpenFile(root), 5);
            StartGlow(Blue);
        }
        else
        {
            if (NoticeShowing) return;
            SetActIcon(null, UsbStroke, Color.FromArgb(170, 255, 255, 255));
            SetActText(L.T("Flashdisk dilepas", "USB drive removed"), name, Color.FromArgb(170, 255, 255, 255));
            _wheelUntil = DateTime.Now.AddSeconds(2);
            Pop(Popup.Activity, 2);
        }
    }

    private DateTime _lastDiskCheck = DateTime.MinValue, _lastRainAlert = DateTime.MinValue;
    private bool _fullShown;

    /// <summary>Disk sistem hampir penuh: beri tahu paling banyak sekali sehari.</summary>
    private void CheckDisk(DateTime now)
    {
        if (!Settings.Current.DiskNotice || (now - _lastDiskCheck).TotalMinutes < 30) return;
        _lastDiskCheck = now;
        if (Settings.Current.LastDiskNotice.Date == now.Date || Quiet || NoticeShowing || _hover) return;
        try
        {
            string root = System.IO.Path.GetPathRoot(Environment.SystemDirectory) ?? "/";
            if (string.IsNullOrEmpty(root)) root = "/";
            var di = new System.IO.DriveInfo(root);
            if (!di.IsReady || di.TotalSize <= 0) return;
            long free = di.AvailableFreeSpace;
            bool low = free < 5L * 1024 * 1024 * 1024 || free < di.TotalSize / 20;
            if (Environment.GetEnvironmentVariable("BYTE_DEMO_DISKLOW") == "1") low = true;
            if (!low) return;
            Settings.Current.LastDiskNotice = now;
            Settings.Save();
            ShowDiskNotice(root.TrimEnd('\\', '/'), free, di.TotalSize);
        }
        catch { }
    }

    private void ShowDiskNotice(string letter, long free, long total) =>
        ShowNotice(L.T($"Disk {letter} hampir penuh", $"Drive {letter} is almost full"),
                   L.T($"Sisa {FmtSize(free)} dari {FmtSize(total)}", $"{FmtSize(free)} left of {FmtSize(total)}"),
                   TimerOrange, null, DiskStroke, null, L.T("Bersihkan", "Clean up"), OpenStorageSettings, 8);

    public void PreviewDisk() => ShowDiskNotice("C:", 3_400_000_000, 237_000_000_000);
    public void PreviewRain() => ShowRainNotice(80, "Bandung");

    private static void OpenStorageSettings()
    {
        try
        {
            if (OperatingSystem.IsWindows())
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("ms-settings:storagesense") { UseShellExecute = true });
        }
        catch { }
    }

    /// <summary>Hujan kemungkinan besar turun dalam dua jam: beri tahu paling sering tiap 4 jam.</summary>
    private void CheckRain(DateTime now)
    {
        var w = _weather;
        if (w == null || !Settings.Current.RainAlert || !Settings.Current.WeatherReady) return;
        if (w.RainChance < 60 || w.Kind is WeatherKind.Rain or WeatherKind.Storm or WeatherKind.Drizzle) return;
        // Tidak ada yang di depan komputer: peringatan hujan ditunda sampai kamu kembali.
        if ((now - _lastRainAlert).TotalHours < 4 || Quiet || NoticeShowing || _hover || (_src?.IdleSeconds ?? 0) > 600) return;
        _lastRainAlert = now;
        ShowRainNotice(w.RainChance, (Settings.Current.WeatherPlace ?? "").Split(',')[0].Trim());
    }

    private void ShowRainNotice(int chance, string place) =>
        ShowNotice(L.T($"Kemungkinan hujan {chance}%", $"{chance}% chance of rain"),
                   string.IsNullOrEmpty(place) ? L.T("Dalam dua jam ke depan, siapkan payung", "In the next two hours, take an umbrella")
                                               : L.T($"Dalam dua jam di {place}, siapkan payung", $"In the next two hours in {place}, take an umbrella"),
                   Blue, null, RainStroke, null, null, null, 6);

    public void ShowCaps(bool on)
    {
        if (on != _capsOn) { _capsOn = on; if (Settings.Current.CapsBadge) Apply(); }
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
        SetActText(L.T("Halo, ByteIsland sudah aktif", "Hi, ByteIsland is ready"), "", mint);
        _wheelUntil = DateTime.Now.AddSeconds(4);
        Pop(Popup.Activity, 4);
    }

    // ================= Kilau tepi =================
    /// <summary>Cahaya yang berputar sekali mengelilingi tepi pulau.</summary>
    public void StartGlow(Color color)
    {
        _glowColor = color;
        _glowP = 0;
        if (!AnimationsEnabled || Calm) { _glowP = -1; return; }
        Kick();
    }

    // ================= Pemberitahuan dua baris =================
    private bool NoticeShowing => _popup == Popup.Notice && DateTime.Now < _popupUntil;

    /// <summary>
    /// Tampilkan pemberitahuan dua baris. Kalau ada tindakan, pulau bisa diklik untuk
    /// menjalankannya, dan pemberitahuan tetap tampil selama kursor ada di atasnya.
    /// </summary>
    public void ShowNotice(string title, string sub, Color tint, string? fill, string? stroke, Bitmap? image,
                           string? actionLabel, Action? action, double seconds, int priority = -1)
    {
        // Byte 6.0: pemberitahuan tidak lagi saling menimpa. Kalau ada yang sedang tampil,
        // yang baru masuk antrean, kecuali lebih penting.
        if (priority < 0) priority = NoticePriorityOf(title, action);
        if (!_dequeuing && QueueIfBusy(new QueuedNotice(title, sub, tint, fill, stroke, image, actionLabel, action, seconds, priority, DateTime.Now))) return;
        _current = new QueuedNotice(title, sub, tint, fill, stroke, image, actionLabel, action, seconds, priority, DateTime.Now);
        // Pemberitahuan yang persis sama dalam 3 detik tidak ditampilkan dua kali.
        if (title == _lastNoticeTitle && sub == _lastNoticeSub && (DateTime.Now - _lastNoticeAt).TotalSeconds < 3 && NoticeShowing) return;
        _lastNoticeTitle = title; _lastNoticeSub = sub; _lastNoticeAt = DateTime.Now;
        NoticeTitle.Text = title;
        NoticeTitle.FontSize = Settings.Current.BigNoticeText ? 15.5 : 13.5;
        NoticeSub.FontSize = Settings.Current.BigNoticeText ? 13 : 12;
        NoticeSub.Text = sub;
        NoticeSound();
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
        if (seconds < 30) seconds *= Settings.Current.NoticeScale;
        _noticeMax = DateTime.Now.AddSeconds(seconds + 10);
        if (!_dequeuing) LogNotice(title, sub, tint, fill, stroke, action);
        Pop(Popup.Notice, seconds);
        UpdateQueueBadge();
    }

    private void OnClipboard(ClipInfo c)
    {
        if (c.Kind == ClipKind.Text && !string.IsNullOrEmpty(c.Text) && Settings.Current.ClipHistory) AddClip(c.Text);
        if (_clipOpen || (DateTime.Now - _clipCopiedAt).TotalSeconds < 2) return;
        if (!Settings.Current.ClipboardNotice || Quiet || _hover || NoticeShowing) return;
        // Jangan menimpa pemberitahuan penting yang sedang tampil (misalnya timer selesai).
        if (_popup == Popup.Activity && DateTime.Now < _wheelUntil) return;
        if (c.Kind == ClipKind.Text && !string.IsNullOrEmpty(c.Text) && ShowSpecialClip(c.Text)) return;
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
        if (d.Kind == DeviceKind.Phone) { OnPhone(d); return; }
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
    public void ShowUpdate(string version, bool canInstall, Action act)
    {
        if (Quiet) return;
        ShowNotice(L.T($"ByteIsland {version} sudah tersedia", $"ByteIsland {version} is available"),
                   canInstall ? L.T("Pengaturanmu tetap aman", "Your settings stay") : L.T("Klik untuk melihat yang baru", "Click to see what's new"),
                   Mint, SparkFill, null, null, canInstall ? L.T("Perbarui", "Update") : L.T("Lihat", "View"), act, 8);
        StartGlow(Mint);
    }

    private const string DownArrow = "M12,4 V15 M7,10.5 L12,15.5 L17,10.5 M5,20 H19";
    private bool _updShowing;

    /// <summary>Kemajuan pembaruan sekali klik: mengunduh (0..1), lalu memasang.</summary>
    public void ShowUpdateProgress(string version, double p, bool installing)
    {
        string sub = installing ? L.T("Memasang, lalu mulai ulang…", "Installing, then restarting…")
                                : L.T($"Mengunduh… {Math.Round(p * 100):0}%", $"Downloading… {Math.Round(p * 100):0}%");
        string title = L.T($"Memperbarui ke ByteIsland {version}", $"Updating to ByteIsland {version}");
        if (_updShowing && _popup == Popup.Notice && _noticeAction == null && NoticeTitle.Text == title)
        {
            NoticeSub.Text = sub;
            _popupUntil = DateTime.Now.AddSeconds(30);
            _noticeMax = DateTime.Now.AddSeconds(40);
            return;
        }
        _updShowing = true;
        _hover = false;
        ShowNotice(title, sub, Mint, null, DownArrow, null, null, null, 30);
    }

    public void ShowUpdateFailed()
    {
        _updShowing = false;
        ShowNotice(L.T("Pembaruan otomatis belum berhasil", "The automatic update didn't work"),
                   L.T("Halaman unduhan dibuka di browser", "The download page is open in your browser"), TimerOrange, null, DownArrow, null, null, null, 7);
    }

    /// <summary>Byte baru saja diperbarui dan mulai ulang.</summary>
    public void ShowUpdated(string version, Action whatsNew)
    {
        bool renamed = Settings.MigratedFromByte;
        ShowNotice(renamed ? L.T("Byte sekarang bernama ByteIsland", "Byte is now ByteIsland") : L.T($"Diperbarui ke versi {version}", $"Updated to version {version}"),
                   renamed ? L.T("Pengaturanmu sudah ikut pindah", "Your settings came along") : L.T("Lihat apa saja yang baru", "See what's new"), Mint, SparkFill, null, null,
                   L.T("Lihat", "See"), whatsNew, 8);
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
        TrackCharge(b);
        if (!b.PluggedIn || b.Percent < 95) _fullShown = false;
        UpdateBatteryGlyphs();
        if (!b.HasBattery) { Apply(); return; }
        if (b.PluggedIn && !old.PluggedIn)
        {
            ShowBatteryPopup(L.T("Mengisi daya", "Charging"), BatteryGlyph.Green);
            if (Settings.Current.ChargingGlow && !Quiet) StartGlow(BatteryGlyph.Green);
        }
        else if (!b.PluggedIn && old.PluggedIn)
            ShowBatteryPopup(L.T("Pengisi daya dicabut", "Charger unplugged"), Colors.White);
        else if (b.PluggedIn && b.Percent >= 100 && old.Percent < 100 && !_fullShown && Settings.Current.BatteryNotice && !Quiet)
        {
            _fullShown = true;
            ShowBatteryPopup(L.T("Baterai penuh", "Battery full"), BatteryGlyph.Green);
        }
        else if (!b.PluggedIn && old.Percent > 5 && b.Percent <= 5 && Settings.Current.BatteryNotice)
            ShowCriticalBattery(b.Percent);
        else if (b.Charging && Settings.Current.ChargeLimit > 0 && Settings.Current.ChargeLimit < 100 && old.Percent < Settings.Current.ChargeLimit
                 && b.Percent >= Settings.Current.ChargeLimit && Settings.Current.BatteryNotice && !Quiet)
            ShowChargeLimit(b.Percent);
        else if (!b.PluggedIn && (old.Percent > Settings.Current.LowBattery && b.Percent <= Settings.Current.LowBattery || old.Percent > 10 && b.Percent <= 10))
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
        InfoBatteryText.Text = _battery.Charging ? (FullInText() ?? L.T("Mengisi daya", "Charging"))
            : _battery.PluggedIn ? L.T("Terhubung ke listrik", "Plugged in")
            : _battery.SecondsLeft > 0 ? L.T("Sisa sekitar ", "About ") + FmtLeft(_battery.SecondsLeft) + L.T("", " left")
            : L.T("Pakai baterai", "On battery");
    }

    // ================= Media =================
    private void OnMedia(MediaInfo? m)
    {
        var prev = _media;
        _media = m;
        if (m != null && Settings.Current.SongLogOn) LogSong(m);
        if (m != null)
        {
            if (!ReferenceEquals(prev?.Thumbnail, m.Thumbnail))
            {
                CompactArtImage.Source = TrackArtImage.Source = MediaArtImage.Source = m.Thumbnail;
                prev?.Thumbnail?.Dispose();
                _artAccent = m.Thumbnail != null ? AccentFrom(m.Thumbnail) : Color.FromRgb(120, 230, 160);
                _accent = UserAccent ?? _artAccent;
            }
            foreach (var eq in new[] { CompactEq, TrackEq, MediaEq }) { eq.IsPlaying = m.IsPlaying; eq.Color = _accent; }
            ApplyAccent();
            UpdateMediaSourceLabel();
            MediaTitle.Text = TrackTitle.Text = m.Title;
            MediaArtist.Text = TrackArtist.Text = m.Artist;
            // Nama album di pulau terbuka, kalau berbeda dari judul lagu.
            if (Settings.Current.ShowAlbum && !string.IsNullOrWhiteSpace(m.Album) && m.Album != m.Title)
                MediaArtist.Text = string.IsNullOrWhiteSpace(m.Artist) ? m.Album : $"{m.Artist} · {m.Album}";
            PlayGlyph.Data = Geo(m.IsPlaying ? "GPause" : "GPlay");
            BtnNext.IsEnabled = m.CanSkip;
            UpdateShuffleRepeat(m);
            UpdateTimeline();
            if (!m.SameTrack(prev)) RequestLyrics(m);

            bool quietStart = (DateTime.Now - _startedAt).TotalSeconds < 3;
            if (!m.SameTrack(prev) && m.IsPlaying && !quietStart && !_hover && !Quiet && !NoticeShowing && Settings.Current.TrackNotice)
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
        MediaRemaining.Text = _showTotal ? Fmt(m.Duration) : "-" + Fmt(m.Duration - pos);
        MediaBar.Value = pos.TotalSeconds / m.Duration.TotalSeconds;
    }

    private void UpdateVolumeBar()
    {
        if (_volDragging || _src == null) return;
        double v = _src.Volume;
        VolPanel.IsVisible = v >= 0;
        if (v >= 0) VolBar.Value = v;
    }

    private TimeSpan _seekPos;
    private DateTime? _seekAt;

    // ================= Timer dan mode fokus =================
    private enum TimerKind { Plain, Focus, Break }
    private DateTime? _timerEnd;
    private int _timerMinutes;
    private int _timerLastShown = -1;
    private TimerKind _timerKind = TimerKind.Plain;
    // Jangan Ganggu yang dinyalakan oleh mode fokus (dimatikan lagi saat fokus selesai atau dibatalkan).
    private DateTime? _focusDndUntil;
    private int _focusRounds;
    private DateTime _focusDay = DateTime.Today;
    public bool TimerRunning => _timerEnd.HasValue;
    /// <summary>True saat sesi fokus atau istirahatnya sedang berjalan.</summary>
    public bool FocusRunning => TimerRunning && _timerKind != TimerKind.Plain;
    private TimeSpan TimerRemaining => _timerEnd is { } e && e > DateTime.Now ? e - DateTime.Now : TimeSpan.Zero;
    /// <summary>Timer dimulai atau berhenti (untuk menu tray).</summary>
    public event Action? TimerChanged;

    private Color TimerColor => _timerKind switch { TimerKind.Focus => Teal, TimerKind.Break => Mint, _ => TimerOrange };

    private static string FmtTimer(TimeSpan t)
    {
        int s = (int)Math.Ceiling(t.TotalSeconds);
        return s >= 3600 ? $"{s / 3600}:{s / 60 % 60:00}:{s % 60:00}" : $"{s / 60}:{s % 60:00}";
    }

    private static string Minutes(int m) => L.T($"{m} menit", m == 1 ? "1 minute" : $"{m} minutes");

    /// <summary>Tambah waktu timer yang sedang berjalan.</summary>
    public void ExtendTimer(int minutes)
    {
        if (_timerEnd is not { } end || !TimerRunning) return;
        _timerEnd = end.AddMinutes(minutes);
        if (_focusDndUntil is { } fu && Settings.Current.DndUntil == fu)
        {
            _focusDndUntil = _timerEnd;
            Settings.Current.DndUntil = _timerEnd;
            Settings.Save();
        }
        _timerLastShown = -1;
        UpdateTimerView();
        UpdateClock();
        TimerChanged?.Invoke();
    }

    public void StartTimer(int minutes)
    {
        _timerLabel = null;
        ResetStopwatch();
        EndFocusDnd();
        _timerKind = TimerKind.Plain;
        _timerMinutes = minutes;
        _timerEnd = DateTime.Now.AddMinutes(minutes);
        _timerLastShown = -1;
        UpdateTimerView();
        UpdateClock();
        SetActIcon(null, "M12,8 V13 L15,15 M9.5,2.8 H14.5 M12,21.5 A8.5,8.5 0 1 1 12.01,21.5 Z", TimerOrange);
        SetActText(L.T("Timer dimulai", "Timer started"), Minutes(minutes), TimerOrange);
        Pop(Popup.Activity, 1.8);
        TimerChanged?.Invoke();
    }

    /// <summary>
    /// Mode fokus: fokus beberapa menit dengan Jangan Ganggu otomatis, lalu istirahat singkat.
    /// </summary>
    public void StartFocus()
    {
        var now = DateTime.Now;
        if (now.Date != _focusDay) { _focusDay = now.Date; _focusRounds = 0; }
        ResetStopwatch();
        EndFocusDnd();
        _timerKind = TimerKind.Focus;
        _timerMinutes = Settings.Current.FocusMinutes;
        _timerEnd = now.AddMinutes(_timerMinutes);
        _timerLastShown = -1;
        // Jangan Ganggu sampai fokus selesai, kecuali sudah aktif lebih lama.
        if (Settings.Current.FocusDnd && !(Settings.Current.DndUntil is { } u && u >= _timerEnd))
        {
            Settings.Current.DndUntil = _timerEnd;
            _focusDndUntil = _timerEnd;
            Settings.Save();
        }
        UpdateTimerView();
        UpdateClock();
        SetActIcon(FocusDot, FocusStroke, Teal);
        SetActText(L.T("Mode fokus dimulai", "Focus started"), Minutes(_timerMinutes), Teal);
        _wheelUntil = now.AddSeconds(2);
        Pop(Popup.Activity, 2);
        StartGlow(Teal);
        TimerChanged?.Invoke();
    }

    /// <summary>Matikan Jangan Ganggu yang dinyalakan mode fokus (kalau belum diubah pengguna).</summary>
    private void EndFocusDnd()
    {
        if (_focusDndUntil is { } fu && Settings.Current.DndUntil == fu)
        {
            Settings.Current.DndUntil = null;
            Settings.Save();
        }
        _focusDndUntil = null;
    }

    /// <summary>Ctrl+Alt+F: mulai mode fokus, atau batalkan kalau fokus sedang berjalan.</summary>
    public void ToggleFocus()
    {
        if (FocusRunning) CancelTimer(); else StartFocus();
    }

    public void CancelTimer()
    {
        if (!TimerRunning) return;
        _timerEnd = null;
        EndFocusDnd();
        _timerKind = TimerKind.Plain;
        UpdateTimerView();
        UpdateClock();
        Apply();
        TimerChanged?.Invoke();
    }

    private void Chime()
    {
#if WINDOWS
        if (Settings.Current.TimerSound) PlayChime(false);
#endif
    }

    /// <summary>Suara pemberitahuan: suara Windows, atau file WAV pilihan sendiri (6.0).</summary>
    public static void PlayChime(bool loud)
    {
#if WINDOWS
        try
        {
            var f = Settings.Current.ChimeFile;
            if (!string.IsNullOrEmpty(f) && f.EndsWith(".wav", StringComparison.OrdinalIgnoreCase) && System.IO.File.Exists(f)
                && ByteIsland.Services.Native.PlaySound(f, IntPtr.Zero, ByteIsland.Services.Native.SND_FILENAME | ByteIsland.Services.Native.SND_ASYNC | ByteIsland.Services.Native.SND_NODEFAULT))
                return;
            ByteIsland.Services.Native.MessageBeep(loud ? 0x30u : 0x40u);
        }
        catch { }
#endif
    }

    private void TickTimer(DateTime now)
    {
        if (_timerEnd is not { } end) return;
        if (now >= end)
        {
            _timerEnd = null;
            var kind = _timerKind;
            if (kind == TimerKind.Focus)
            {
                // Fokus selesai: Jangan Ganggu dimatikan, istirahat langsung berjalan.
                EndFocusDnd();
                _focusRounds++;
                LogFocus(Settings.Current.FocusMinutes);
                CheckFocusGoal();
                int brk = Settings.Current.BreakMinutes;
                // Tiap 4 sesi fokus, istirahatnya lebih panjang (15 menit, atau 30 untuk sesi 90 menit).
                if (Settings.Current.LongBreak && _focusRounds > 0 && _focusRounds % 4 == 0) brk = Settings.Current.FocusMinutes >= 90 ? 30 : 15;
                _timerKind = TimerKind.Break;
                _timerMinutes = brk;
                _timerEnd = now.AddMinutes(brk);
                _timerLastShown = -1;
                UpdateTimerView();
                UpdateClock();
                SetActIcon(null, CupStroke, Mint);
                SetActText(L.T("Waktunya istirahat", "Time for a break"), Minutes(brk), Mint);
                _wheelUntil = now.AddSeconds(8);
                Pop(Popup.Activity, 8);
                StartGlow(Mint);
                Chime();
                TimerChanged?.Invoke();
                return;
            }
            _timerKind = TimerKind.Plain;
            UpdateTimerView();
            UpdateClock();
            if (kind == TimerKind.Break)
            {
                int n = _focusRounds;
                ShowNotice(L.T("Istirahat selesai", "Break's over"),
                           L.T(n == 1 ? "1 sesi fokus selesai hari ini" : $"{n} sesi fokus selesai hari ini",
                               n == 1 ? "1 focus session done today" : $"{n} focus sessions done today"),
                           Teal, FocusDot, FocusStroke, null, L.T("Fokus lagi", "Focus again"), StartFocus, 12);
                StartGlow(Teal);
            }
            else
            {
                // Timer dengan nama (dari catatan, misalnya "!15 Masak mie") menampilkan namanya.
                string label = _timerLabel ?? "";
                _timerLabel = null;
                ShowNotice(label.Length > 0 ? label : L.T("Waktu habis", "Time's up"),
                           label.Length > 0 ? L.T($"Waktu habis · timer {Minutes(_timerMinutes)}", $"Time's up · {Minutes(_timerMinutes)} timer") : L.T($"Timer {Minutes(_timerMinutes)} selesai", $"{Minutes(_timerMinutes)} timer done"),
                           TimerOrange, BellFill, null, null, L.T("+5 mnt", "+5 min"), () => StartTimer(5), 10, priority: 2);
            }
            Chime();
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
        if (StopwatchActive && !TimerRunning)
        {
            TimerChips.IsVisible = false;
            TimerRunChips.IsVisible = false;
            SwRunChips.IsVisible = true;
            TimerLeft.IsVisible = true;
            TimerLeft.Foreground = new SolidColorBrush(SwBlue);
            TimerLeft.Text = FmtStopwatch(StopwatchElapsed);
            TimerLabel.Text = "Stopwatch";
            TimerGlyph.Stroke = new SolidColorBrush(SwBlue);
            SwPause.Content = _swRunning ? L.T("Jeda", "Pause") : L.T("Lanjut", "Resume");
            return;
        }
        SwRunChips.IsVisible = false;
        Timer5.Content = L.T($"{Settings.Current.TimerMinutes} mnt", $"{Settings.Current.TimerMinutes} min");
        bool on = TimerRunning;
        TimerChips.IsVisible = !on;
        TimerRunChips.IsVisible = on;
        TimerLeft.IsVisible = on;
        TimerLeft.Foreground = new SolidColorBrush(TimerColor);
        TimerLabel.Text = !on ? "Timer" : _timerKind switch
        {
            TimerKind.Focus => L.T("Fokus", "Focus"),
            TimerKind.Break => L.T("Istirahat", "Break"),
            _ => _timerLabel ?? L.T("Sisa", "Remaining"),
        } + (on && _timerEnd is { } te && (_timerLabel == null || _timerKind != TimerKind.Plain) ? L.T($" · selesai {ClockOf(te)}", $" · ends {ClockOf(te)}") : "");
        // Timer bernama: nama saja, jam selesainya di keterangan saat kursor diarahkan.
        ToolTip.SetTip(TimerLabel, on && _timerEnd is { } te2 ? L.T($"Selesai pukul {ClockOf(te2)}", $"Ends at {ClockOf(te2)}") : null);
        TimerGlyph.Stroke = on && _timerKind != TimerKind.Plain ? new SolidColorBrush(TimerColor) : new SolidColorBrush(Color.FromArgb(0xB3, 255, 255, 255));
        if (on) TimerLeft.Text = FmtTimer(TimerRemaining);
    }

    // ================= Internet =================
    private void OnInternet(bool on)
    {
        if (!Settings.Current.InternetNotice || Quiet) return;
        if (on)
        {
            SetActIcon(WifiDot, WifiArcs, Color.FromRgb(48, 209, 88));
            var net = _src?.NetworkName;
            SetActText(L.T("Internet tersambung lagi", "Back online"), string.IsNullOrEmpty(net) ? "" : net!, Color.FromRgb(48, 209, 88));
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
        UpdateMicView();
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
            string app = string.IsNullOrWhiteSpace(p.MicApp) ? "" : p.MicApp;
            bool canMute = Settings.Current.MicControls && _src?.MicAvailable == true;
            if (_micMuted)
                ShowNotice(L.T("Mikrofon sedang dibisukan", "Microphone is muted"),
                           app.Length > 0 ? L.T($"{app} tidak mendengarmu", $"{app} can't hear you") : L.T("Aplikasi tidak mendengarmu", "Apps can't hear you"),
                           Red, MicFill, MicStroke + MicSlash, null, canMute ? L.T("Aktifkan", "Unmute") : null, canMute ? ToggleMic : null, 4);
            else
                ShowNotice(L.T("Mikrofon sedang dipakai", "Microphone in use"),
                           app.Length > 0 ? (canMute ? L.T($"{app} · bisukan dengan Ctrl+Alt+M", $"{app} · mute with Ctrl+Alt+M") : app)
                                          : (canMute ? L.T("Bisukan dengan Ctrl+Alt+M", "Mute with Ctrl+Alt+M") : ""),
                           MicColor, MicFill, MicStroke, null, canMute ? L.T("Bisukan", "Mute") : null, canMute ? ToggleMic : null, 3.2);
        }
        else Apply();
    }

    // ================= Bisukan mikrofon =================
    private bool _micMuted;

    /// <summary>Bisukan atau aktifkan mikrofon (tombol di pulau, Ctrl+Alt+M, menu tray).</summary>
    public void ToggleMic()
    {
        if (_src == null) return;
        if (!_src.MicAvailable)
        {
            var dim = Color.FromArgb(170, 255, 255, 255);
            SetActIcon(MicFill, MicStroke + MicSlash, dim);
            SetActText(L.T("Mikrofon tidak ditemukan", "No microphone found"), "", dim);
            _wheelUntil = DateTime.Now.AddSeconds(2);
            Pop(Popup.Activity, 2);
            return;
        }
        _micByButton = _hover;
        _micRequested = true;
        _src.SetMicMuted(!_micMuted);
    }
    private bool _micByButton, _micRequested;
    public bool MicMuted => _micMuted;
    /// <summary>Mikrofon dibisukan atau diaktifkan (untuk menu tray).</summary>
    public event Action<bool>? MicMuteChanged;

    private void OnMicMute(bool muted)
    {
        _micMuted = muted;
        UpdateMicView();
        MicMuteChanged?.Invoke(muted);
        // Keadaan awal saat Byte baru menyala tidak perlu diumumkan.
        bool quietStart = !_micRequested && (DateTime.Now - _startedAt).TotalSeconds < 3;
        // Ditekan dari tombol di pulau yang sedang terbuka: cukup tombolnya berubah.
        if (quietStart || (_micByButton && _hover)) { _micByButton = false; Apply(); return; }
        _micByButton = false;
        var c = muted ? Red : MicColor;
        SetActIcon(MicFill, muted ? MicStroke + MicSlash : MicStroke, c);
        SetActText(muted ? L.T("Mikrofon dibisukan", "Microphone muted") : L.T("Mikrofon aktif", "Microphone on"),
                   Hotkey.MicRegistered || !OperatingSystem.IsWindows() ? "Ctrl+Alt+M" : "", Color.FromArgb(150, 255, 255, 255));
        _wheelUntil = DateTime.Now.AddSeconds(1.8);
        Pop(Popup.Activity, 1.8);
    }

    private void UpdateMicView()
    {
        bool en = Settings.Current.PrivacyIndicator;
        bool bars = en && _privacy.Mic && !_micMuted && Settings.Current.MicMeter;
        MicBars.IsVisible = bars;
        MicDot.IsVisible = en && _privacy.Mic && !_micMuted && !bars;
        MicOff.IsVisible = _micMuted;
        bool btn = Settings.Current.MicControls && _src?.MicAvailable == true && (_privacy.Mic || _micMuted);
        MicBtnMedia.IsVisible = MicBtnInfo.IsVisible = btn;
        var glyph = new SolidColorBrush(_micMuted ? Red : Colors.White);
        var bg = new SolidColorBrush(_micMuted ? Color.FromArgb(56, 255, 69, 58) : Color.FromArgb(26, 255, 255, 255));
        var stroke = StreamGeometry.Parse(_micMuted ? MicStroke + MicSlash : MicStroke);
        foreach (var (f, st, b) in new[] { (MicBtnMediaFill, MicBtnMediaStroke, MicBtnMediaBg), (MicBtnInfoFill, MicBtnInfoStroke, MicBtnInfoBg) })
        {
            f.Fill = glyph; st.Stroke = glyph; st.Data = stroke; b.Background = bg;
        }
        var tip = _micMuted ? L.T("Aktifkan mikrofon (Ctrl+Alt+M)", "Unmute microphone (Ctrl+Alt+M)")
                            : L.T("Bisukan mikrofon (Ctrl+Alt+M)", "Mute microphone (Ctrl+Alt+M)");
        ToolTip.SetTip(MicBtnMedia, tip);
        ToolTip.SetTip(MicBtnInfo, tip);
    }

    // ================= Rak file =================
    private sealed class ShelfItem
    {
        public required string Path { get; init; }
        public required string Name { get; init; }
        public bool IsFolder { get; init; }
        public Bitmap? Thumb { get; set; }
        public IStorageItem? Storage { get; set; }
    }
    private const int ShelfMax = 12;
    private readonly List<ShelfItem> _shelf = new();
    private bool _dropping, _dragLeft, _shelfDragging;
    private DateTime _dragSeen;
    public int ShelfCount => _shelf.Count;

    private static readonly string[] ImageExt = { ".png", ".jpg", ".jpeg", ".gif", ".bmp", ".webp" };

    private bool AcceptsDrag(DragEventArgs e) =>
        (Settings.Current.ShelfEnabled || _ccOpen) && !_shelfDragging && e.Data.Contains(DataFormats.Files);

    private static DragDropEffects ShelfEffect(DragEventArgs e) =>
        // Byte hanya mengingat letak file, jadi tanda kursornya "tautan" (bukan salin atau pindah).
        (e.DragEffects & DragDropEffects.Link) != 0 ? DragDropEffects.Link : e.DragEffects & DragDropEffects.Copy;

    private void OnDragEnter(object? sender, DragEventArgs e)
    {
        if (!AcceptsDrag(e)) { e.DragEffects = DragDropEffects.None; return; }
        e.DragEffects = ShelfEffect(e);
        _dragSeen = DateTime.Now;
        _dragLeft = false;
        if (!_dropping) { _dropping = true; Apply(); }
    }

    private void OnDragOver(object? sender, DragEventArgs e) => OnDragEnter(sender, e);

    private void OnDragLeave(object? sender, DragEventArgs e)
    {
        // Pindah antar bagian pulau juga memicu "keluar"; diputuskan sesaat kemudian di OnTick.
        _dragLeft = true;
        _dragSeen = DateTime.Now;
    }

    private void OnDrop(object? sender, DragEventArgs e)
    {
        bool ok = AcceptsDrag(e);
        _dropping = false;
        if (!ok) { Apply(); return; }
        e.DragEffects = ShelfEffect(e);
        var items = e.Data.GetFiles()?.ToList() ?? new List<IStorageItem>();
        var paths = items.Select(i => i.TryGetLocalPath()).Where(p => !string.IsNullOrEmpty(p)).Cast<string>().ToList();
        if (_ccOpen) { AddPins(paths); Apply(); return; }
        int added = AddToShelf(paths, items);
        if (added > 0)
        {
            StartGlow(Mint);
            // Tunjukkan raknya, supaya file yang baru masuk langsung terlihat.
            _pointerInside = true; _pointerChangedAt = DateTime.Now; _hover = true;
        }
        Apply();
    }

    /// <summary>Simpan letak file di rak. Mengembalikan jumlah yang masuk.</summary>
    public int AddToShelf(IEnumerable<string> paths, IList<IStorageItem>? storage = null)
    {
        int n = 0;
        foreach (var raw in paths)
        {
            string path;
            try { path = System.IO.Path.GetFullPath(raw); } catch { continue; }
            bool folder = System.IO.Directory.Exists(path);
            if (!folder && !System.IO.File.Exists(path)) continue;
            int old = _shelf.FindIndex(x => string.Equals(x.Path, path, StringComparison.OrdinalIgnoreCase));
            if (old >= 0) { _shelf[old].Thumb?.Dispose(); _shelf.RemoveAt(old); }
            var name = System.IO.Path.GetFileName(path.TrimEnd(System.IO.Path.DirectorySeparatorChar));
            var item = new ShelfItem { Path = path, Name = string.IsNullOrEmpty(name) ? path : name, IsFolder = folder };
            item.Storage = storage?.FirstOrDefault(s => string.Equals(s.TryGetLocalPath(), raw, StringComparison.OrdinalIgnoreCase));
            if (!folder && ImageExt.Contains(System.IO.Path.GetExtension(path).ToLowerInvariant()))
            {
                try
                {
                    var len = new System.IO.FileInfo(path).Length;
                    if (len < 60_000_000) { using var fs = System.IO.File.OpenRead(path); item.Thumb = Bitmap.DecodeToWidth(fs, 96); }
                }
                catch { }
            }
            _shelf.Insert(0, item);
            n++;
        }
        while (_shelf.Count > ShelfMax) { _shelf[^1].Thumb?.Dispose(); _shelf.RemoveAt(_shelf.Count - 1); }
        if (n > 0) RebuildShelf();
        return n;
    }

    public void ClearShelf()
    {
        foreach (var it in _shelf) it.Thumb?.Dispose();
        _shelf.Clear();
        RebuildShelf();
    }

    private void RemoveFromShelf(ShelfItem it)
    {
        if (!_shelf.Remove(it)) return;
        it.Thumb?.Dispose();
        RebuildShelf();
    }

    private void RebuildShelf()
    {
        bool any = _shelf.Count > 0;
        ShelfStripMedia.IsVisible = ShelfStripInfo.IsVisible = any;
        ShelfBadgeText.Text = _shelf.Count.ToString(CultureInfo.InvariantCulture);
        foreach (var panel in new[] { ShelfTilesMedia, ShelfTilesInfo })
        {
            panel.Children.Clear();
            foreach (var it in _shelf) panel.Children.Add(MakeTile(it));
        }
        ShelfScrollMedia.Offset = ShelfScrollInfo.Offset = new Vector(0, 0);
        Apply();
    }

    private static Color ExtColor(string ext) => ext switch
    {
        ".pdf" => Color.FromRgb(255, 118, 102),
        ".doc" or ".docx" or ".txt" or ".md" or ".rtf" => Color.FromRgb(96, 165, 250),
        ".xls" or ".xlsx" or ".csv" => Color.FromRgb(74, 222, 128),
        ".ppt" or ".pptx" or ".key" => Color.FromRgb(251, 146, 60),
        ".zip" or ".rar" or ".7z" => Color.FromRgb(250, 204, 21),
        ".mp3" or ".wav" or ".flac" or ".m4a" or ".mp4" or ".mov" or ".mkv" => Color.FromRgb(244, 114, 182),
        _ => Color.FromRgb(196, 181, 253),
    };

    private Control MakeTile(ShelfItem it)
    {
        var ext = it.IsFolder ? "" : System.IO.Path.GetExtension(it.Name).ToLowerInvariant();
        var c = it.IsFolder ? Color.FromRgb(125, 211, 252) : ExtColor(ext);
        Control inner;
        if (it.Thumb != null)
            inner = new Image { Source = it.Thumb, Stretch = Stretch.UniformToFill };
        else if (it.IsFolder)
            inner = new Viewbox
            {
                Width = 20, Height = 20, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
                Child = new Canvas
                {
                    Width = 24, Height = 24,
                    Children = { new Avalonia.Controls.Shapes.Path { Fill = new SolidColorBrush(c), Data = StreamGeometry.Parse("M2.5,6.5 A1.5,1.5 0 0 1 4,5 H9.5 L11.5,7 H20 A1.5,1.5 0 0 1 21.5,8.5 V18 A1.5,1.5 0 0 1 20,19.5 H4 A1.5,1.5 0 0 1 2.5,18 Z") } },
                },
            };
        else
        {
            var label = ext.Length > 1 ? ext[1..].ToUpperInvariant() : "FILE";
            if (label.Length > 4) label = label[..4];
            inner = new TextBlock
            {
                Text = label, FontSize = label.Length > 3 ? 10 : 11, FontWeight = FontWeight.Bold, Foreground = new SolidColorBrush(c),
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
            };
        }
        var tile = new Border
        {
            Width = 44, Height = 44, CornerRadius = new CornerRadius(11), ClipToBounds = true,
            Background = new SolidColorBrush(Color.FromArgb(it.Thumb != null ? (byte)40 : (byte)34, c.R, c.G, c.B)),
            BorderBrush = new SolidColorBrush(Color.FromArgb(46, 255, 255, 255)), BorderThickness = new Thickness(it.Thumb != null ? 0 : 1),
            Cursor = new Cursor(StandardCursorType.Hand),
            Child = inner,
            RenderTransformOrigin = RelativePoint.Center,
        };
        ToolTip.SetTip(tile, it.Name + "\n" + L.T("Klik untuk membuka, seret untuk memindahkan", "Click to open, drag to move it"));
        Point? down = null;
        tile.PointerEntered += (_, _) => tile.RenderTransform = new ScaleTransform(1.06, 1.06);
        tile.PointerExited += (_, _) => tile.RenderTransform = null;
        tile.PointerPressed += (_, e) =>
        {
            if (!e.GetCurrentPoint(tile).Properties.IsLeftButtonPressed) return;
            down = e.GetPosition(this);
            e.Handled = true;
        };
        tile.PointerMoved += (_, e) =>
        {
            if (down is not { } d || !e.GetCurrentPoint(tile).Properties.IsLeftButtonPressed) return;
            var p = e.GetPosition(this);
            if (Math.Abs(p.X - d.X) + Math.Abs(p.Y - d.Y) < 6) return;
            down = null;
            DragOut(it, e);
        };
        tile.PointerReleased += (_, e) =>
        {
            if (down == null) return;
            down = null;
            e.Handled = true;
            if (!System.IO.File.Exists(it.Path) && !System.IO.Directory.Exists(it.Path)) { RemoveFromShelf(it); return; }
            try { OpenFile(it.Path); } catch (Exception ex) { Dbg("shelf open: " + ex.Message); }
        };
        return tile;
    }

    /// <summary>Seret file dari rak ke folder, email, atau aplikasi lain.</summary>
    private async void DragOut(ShelfItem it, PointerEventArgs e)
    {
        try
        {
            var top = TopLevel.GetTopLevel(this);
            var storage = it.Storage;
            if (storage == null && top != null)
            {
                storage = it.IsFolder ? await top.StorageProvider.TryGetFolderFromPathAsync(it.Path)
                                      : await top.StorageProvider.TryGetFileFromPathAsync(it.Path);
                it.Storage = storage;
            }
            if (storage == null) return;
            var data = new DataObject();
            data.Set(DataFormats.Files, new[] { storage });
            _shelfDragging = true;
            var result = await DragDrop.DoDragDrop(e, data, DragDropEffects.Copy | DragDropEffects.Move | DragDropEffects.Link);
            Dbg($"shelf drag result {result}");
        }
        catch (Exception ex) { Dbg("shelf drag: " + ex.Message); }
        finally
        {
            _shelfDragging = false;
            // Kalau file dipindahkan ke tempat lain, letaknya di rak sudah tidak berlaku.
            if (!System.IO.File.Exists(it.Path) && !System.IO.Directory.Exists(it.Path)) RemoveFromShelf(it);
        }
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
        // Geser dua jari ke samping di touchpad (atau roda miring): ganti lagu.
        if (Math.Abs(e.Delta.X) > Math.Abs(e.Delta.Y) && Math.Abs(e.Delta.X) > 0.01)
        {
            e.Handled = true;
            OnSideScroll(e.Delta.X);
            return;
        }
        if (_src != null && e.KeyModifiers.HasFlag(KeyModifiers.Control) && Math.Abs(e.Delta.Y) >= 0.01)
        {
            // Ctrl + roda mouse: kecerahan layar.
            e.Handled = true;
            if (_src.Brightness < 0) return;
            int nb = Math.Clamp(_src.Brightness + Math.Sign(e.Delta.Y) * 5, 0, 100);
            _src.SetBrightness(nb);
            _wheelUntil = DateTime.Now.AddSeconds(1.4);
            ShowBrightness(nb);
            return;
        }
        if (_src != null && _media != null && e.KeyModifiers.HasFlag(KeyModifiers.Shift) && Math.Abs(e.Delta.Y) >= 0.01)
        {
            // Shift + roda mouse: maju atau mundur 10 detik.
            e.Handled = true;
            SeekBy(Math.Sign(e.Delta.Y) * 10);
            return;
        }
        // Panel terbuka: roda mengganti bulan di kalender, dan menggulir daftar di panel lain (bukan volume).
        if (_panel != PanelKind.None && Math.Abs(e.Delta.Y) >= 0.01)
        {
            if (_panel == PanelKind.Calendar) { e.Handled = true; ShiftCalendar(-Math.Sign(e.Delta.Y)); }
            return;
        }
        if (_src == null || !Settings.Current.WheelVolume || Math.Abs(e.Delta.Y) < 0.01) return;
        e.Handled = true;
        _wheelUntil = DateTime.Now.AddSeconds(1.4);
        _src.ChangeVolume(Math.Sign(e.Delta.Y) * Settings.Current.WheelStep / 100.0);
    }
    private DateTime _wheelUntil;

    // ================= Menu cepat (klik kanan) =================
    /// <summary>Dipanggil untuk tindakan menu yang diurus aplikasi: "settings", "hide", "dnd1h", "dndoff".</summary>
    public Action<string>? MenuAction { get; set; }

    private void ShowQuickMenu()
    {
        var items = new List<object>();
        MenuItem Item(string text, Action act, string? gesture = null)
        {
            var mi = new MenuItem { Header = text };
            if (gesture != null) mi.InputGesture = KeyGesture.Parse(Hotkey.Fix(gesture));
            mi.Click += (_, _) => act();
            return mi;
        }
        if (_media != null && _src != null)
        {
            items.Add(Item(_media.IsPlaying ? L.T("Jeda lagu", "Pause") : L.T("Putar lagu", "Play"), () => _ = _src.PlayPauseAsync()));
            items.Add(Item(L.T("Lagu berikutnya", "Next song"), () => SkipTrack(true)));
            items.Add(new Separator());
        }
        if (TimerRunning)
        {
            items.Add(Item(L.T("Tambah 5 menit", "Add 5 minutes"), () => ExtendTimer(5)));
            items.Add(Item(L.T("Batalkan timer", "Cancel timer"), CancelTimer));
        }
        else
        {
            items.Add(Item(L.T($"Mode fokus ({Settings.Current.FocusMinutes} menit)", $"Focus mode ({Settings.Current.FocusMinutes} minutes)"), StartFocus, "Ctrl+Alt+F"));
            items.Add(Item(L.T("Timer 5 menit", "5 minute timer"), () => StartTimer(5)));
        }
        items.Add(Item(L.T("Pusat Kontrol", "Control Center"), ToggleControl, "Ctrl+Alt+C"));
        items.Add(Item(L.T("Riwayat pemberitahuan", "Notice history"), ToggleHistory, "Ctrl+Alt+H"));
        items.Add(Item(L.T("Kalender", "Calendar"), () => TogglePanel(PanelKind.Calendar), "Ctrl+Alt+K"));
        items.Add(Item(L.T("Lagu hari ini", "Songs today"), () => TogglePanel(PanelKind.Songs), "Ctrl+Alt+L"));
        if (WorldClocks().Count > 0) items.Add(Item(L.T("Jam dunia", "World clocks"), () => TogglePanel(PanelKind.Clocks)));
        if (StopwatchActive) items.Add(Item(L.T("Lap stopwatch", "Stopwatch lap"), () => { AddLap(); TogglePanel(PanelKind.Laps); }));
        items.Add(Item(L.T("Ambil warna di layar", "Pick a color on screen"), () => MenuAction?.Invoke("pick"), "Ctrl+Alt+P"));
        if (!TimerRunning && !StopwatchActive) items.Add(Item(L.T("Stopwatch", "Stopwatch"), StartStopwatch));
        items.Add(Item(L.T("Peluncur", "Launcher"), () => MenuAction?.Invoke("launcher"), "Ctrl+Alt+R"));
        items.Add(Item(L.T("Riwayat salinan", "Clipboard history"), ToggleClipHistory, "Ctrl+Alt+V"));
        if (Settings.Current.NotesEnabled) items.Add(Item(L.T("Catatan cepat", "Quick notes"), () => MenuAction?.Invoke("notes"), "Ctrl+Alt+N"));
        items.Add(Item(Settings.Current.QuietNow ? L.T("Matikan Jangan Ganggu", "Turn off Do Not Disturb") : L.T("Jangan Ganggu 1 jam", "Do Not Disturb for 1 hour"),
                       () => MenuAction?.Invoke(Settings.Current.QuietNow ? "dndoff" : "dnd1h")));
        if (OperatingSystem.IsWindows())
        {
            items.Add(new Separator());
            items.Add(Item(L.T("Ambil tangkapan layar", "Take a screenshot"), () => MenuAction?.Invoke("snip"), "Win+Shift+S"));
            items.Add(Item(SystemActions.IsDark() ? L.T("Ganti ke mode terang", "Switch to light mode") : L.T("Ganti ke mode gelap", "Switch to dark mode"),
                           () => MenuAction?.Invoke("theme")));
            items.Add(Item(L.T("Kunci layar", "Lock screen"), () => MenuAction?.Invoke("lock"), "Win+L"));
        }
        items.Add(new Separator());
        items.Add(Item(L.T("Pengaturan…", "Settings…"), () => MenuAction?.Invoke("settings")));
        items.Add(Item(L.T("Sembunyikan ByteIsland", "Hide ByteIsland"), () => MenuAction?.Invoke("hide"), "Ctrl+Alt+B"));
        var menu = new ContextMenu
        {
            ItemsSource = items, Placement = PlacementMode.Pointer, VerticalOffset = 6,
            Background = new SolidColorBrush(Color.FromArgb(246, 24, 24, 27)), BorderBrush = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)),
            BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(5), FontSize = 13,
        };
        // Selama menu terbuka, pulau tetap kecil supaya menu tidak menumpuk di atas pulau yang membesar.
        _menuOpen = true;
        _hover = false;
        Apply();
        menu.Closed += (_, _) =>
        {
            _menuOpen = false;
            _suppressHover = _pointerInside;
            _suppressSince = DateTime.Now;
        };
        menu.Open(PillHost);
    }

    private bool _menuOpen;

    // ================= Riwayat salinan =================
    private readonly List<(string Text, DateTime At)> _clips = new();
    private static int ClipMax => Settings.Current.ClipCount;
    private bool _clipOpen, _clipHadPointer;
    private DateTime _clipOpenedAt, _clipCopiedAt, _clipLeftAt;
    private double _clipH = 120;

    private void AddClip(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        _clips.RemoveAll(c => c.Text == text);
        _clips.Insert(0, (text, DateTime.Now));
        if (_clips.Count > ClipMax) _clips.RemoveRange(ClipMax, _clips.Count - ClipMax);
        SaveClipsIfKept();
        if (_clipOpen) { RebuildClipRows(); Apply(); }
    }

    /// <summary>Buka atau tutup riwayat salinan (Ctrl+Alt+V atau menu tray).</summary>
    public void PreviewOpenClip() { if (!_clipOpen) ToggleClipHistory(); else { RebuildClipRows(); Apply(); } }

    public void ToggleClipHistory()
    {
        if (_clipOpen) { CloseClipHistory(); return; }
        if (_notesOpen) CloseNotes();
        if (_ccOpen) CloseControl();
        if (_histOpen) CloseHistory();
        if (_panel != PanelKind.None) ClosePanel();
        _clipOpen = true;
        _clipHadPointer = _pointerInside;
        _clipLeftAt = DateTime.MaxValue;
        _clipOpenedAt = DateTime.Now;
        _popup = Popup.None;
        RebuildClipRows();
        Apply();
    }

    private void CloseClipHistory()
    {
        if (!_clipOpen) return;
        _clipOpen = false;
        _hover = false;
        _suppressHover = _pointerInside;
        _suppressSince = DateTime.Now;
        Apply();
    }

    private static readonly IBrush ClipRowHover = new SolidColorBrush(Color.FromArgb(22, 255, 255, 255));

    private void RebuildClipRows()
    {
        ClipRows.Children.Clear();
        ClipTitle.Text = L.T("Riwayat salinan", "Clipboard history");
        ClipClear.Content = L.T("Bersihkan", "Clear");
        ClipClear.IsVisible = Settings.Current.ClipHistory && _clips.Count > 0;
        if (Settings.Current.ClipHistory && (_clips.Count + Settings.Current.ClipPins.Count) > 0)
            ToolTip.SetTip(ClipTitle, L.T("Klik kanan salinan untuk menyematkan atau mengubah hurufnya", "Right-click a copy to pin it or change its case"));
        double h = 44 + 10;
        if (!Settings.Current.ClipHistory || (_clips.Count == 0 && Settings.Current.ClipPins.Count == 0))
        {
            var g = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(8, 2, 6, 4) };
            g.Children.Add(new TextBlock
            {
                Text = !Settings.Current.ClipHistory
                    ? L.T("Nyalakan supaya teks yang kamu salin bisa diambil lagi. Hanya disimpan selama ByteIsland berjalan.", "Turn it on to get back text you copied. It's only kept while ByteIsland runs.")
                    : L.T("Belum ada teks. Salin sesuatu dengan Ctrl+C, lalu buka lagi dengan Ctrl+Alt+V.", "Nothing yet. Copy some text with Ctrl+C, then open this with Ctrl+Alt+V."),
                TextWrapping = TextWrapping.Wrap, FontSize = 12, Foreground = new SolidColorBrush(Color.FromArgb(170, 255, 255, 255)),
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
            });
            if (!Settings.Current.ClipHistory)
            {
                var on = new Button { Content = L.T("Nyalakan", "Turn on"), Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center };
                on.Classes.Add("chip");
                on.Click += (_, _) => { Settings.Current.ClipHistory = true; Settings.Save(); RebuildClipRows(); Apply(); };
                Grid.SetColumn(on, 1);
                g.Children.Add(on);
            }
            ClipRows.Children.Add(g);
            _clipH = h + 58;
            return;
        }
        // Salinan yang disematkan selalu di atas, lalu sisanya.
        var shown = Settings.Current.ClipPins.Select(p => (Text: p, At: DateTime.MinValue)).ToList();
        shown.AddRange(_clips.Where(c => !Settings.Current.ClipPins.Contains(c.Text)));
        foreach (var (text, at) in shown)
        {
            bool pinned = at == DateTime.MinValue;
            string one = string.Join(" ", text.Split(new[] { '\r', '\n', '\t' }, StringSplitOptions.RemoveEmptyEntries)).Trim();
            if (one.Length > 120) one = one[..120];
            var g = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
            bool link = Uri.TryCreate(text.Trim(), UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp) && !text.Trim().Contains(' ');
            var txt = new TextBlock { Text = one, FontSize = 12.5, TextTrimming = TextTrimming.CharacterEllipsis, MaxLines = 1, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center };
            if (link) txt.Foreground = new SolidColorBrush(Color.FromRgb(147, 197, 253));
            g.Children.Add(txt);
            var ago = new TextBlock { Text = pinned ? L.T("disematkan", "pinned") : Ago(at), FontSize = 11, Margin = new Thickness(10, 0, 0, 0), Foreground = new SolidColorBrush(Color.FromArgb(120, 255, 255, 255)), VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center };
            Grid.SetColumn(ago, 1);
            g.Children.Add(ago);
            var b = new Button
            {
                Content = g, Padding = new Thickness(9, 7), CornerRadius = new CornerRadius(10), Background = Brushes.Transparent,
                BorderThickness = new Thickness(0), HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch,
                HorizontalContentAlignment = Avalonia.Layout.HorizontalAlignment.Stretch, Cursor = new Cursor(StandardCursorType.Hand), Height = 34,
            };
            b.Classes.Add("cliprow");
            var t = text;
            b.Click += (_, _) => CopyBack(t);
            // Klik kanan: sematkan, ubah huruf, rapikan spasi, hitung kata.
            b.PointerReleased += (_, e) => { if (e.InitialPressMouseButton == MouseButton.Right) { e.Handled = true; ShowClipMenu(t, b); } };
            if (pinned) ago.Foreground = new SolidColorBrush(Violet);
            Avalonia.Automation.AutomationProperties.SetName(b, L.T("Salin lagi: ", "Copy again: ") + one);
            // Tombol kecil di kanan: buka tautan, dan hapus satu baris.
            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto") };
            row.Children.Add(b);
            if (link)
            {
                var open = new Button { Content = L.T("Buka", "Open"), Margin = new Thickness(4, 0, 0, 0), VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center };
                open.Classes.Add("chip");
                var u = uri!.AbsoluteUri;
                open.Click += (_, _) => { try { OpenFile(u); } catch { } CloseClipHistory(); };
                Grid.SetColumn(open, 1);
                row.Children.Add(open);
            }
            var del = new Button { Padding = new Thickness(7), Margin = new Thickness(2, 0, 0, 0), VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center };
            del.Classes.Add("icon");
            del.Content = new Avalonia.Controls.Shapes.Path
            {
                Data = StreamGeometry.Parse("M6,6 L18,18 M18,6 L6,18"), Stroke = new SolidColorBrush(Color.FromArgb(150, 255, 255, 255)),
                StrokeThickness = 2.2, StrokeLineCap = PenLineCap.Round, Width = 9, Height = 9, Stretch = Stretch.Uniform,
            };
            Avalonia.Automation.AutomationProperties.SetName(del, L.T("Hapus dari riwayat", "Remove from history"));
            ToolTip.SetTip(del, L.T("Hapus", "Remove"));
            del.Click += (_, _) =>
            {
                _clips.RemoveAll(c => c.Text == t);
                if (Settings.Current.ClipPins.Remove(t)) Settings.SaveQuiet();
                SaveClipsIfKept();
                RebuildClipRows(); Apply();
            };
            Grid.SetColumn(del, 2);
            row.Children.Add(del);
            ClipRows.Children.Add(row);
            h += 36;
        }
        _clipH = h;
    }

    private static string Ago(DateTime at)
    {
        var d = DateTime.Now - at;
        if (d.TotalSeconds < 60) return L.T("baru saja", "just now");
        if (d.TotalMinutes < 60) return L.T($"{(int)d.TotalMinutes} mnt lalu", $"{(int)d.TotalMinutes} min ago");
        return L.T($"{(int)d.TotalHours} jam lalu", $"{(int)d.TotalHours} h ago");
    }

    private async void CopyBack(string text)
    {
        _clipCopiedAt = DateTime.Now;
        try
        {
            var cb = TopLevel.GetTopLevel(this)?.Clipboard;
            if (cb != null) await cb.SetTextAsync(text);
        }
        catch (Exception ex) { Dbg("copy back: " + ex.Message); }
        AddClip(text);
        CloseClipHistory();
        SetActIcon(ClipFill, ClipStroke, Mint);
        SetActText(L.T("Disalin lagi", "Copied again"), L.T("Tempel dengan Ctrl+V", "Paste with Ctrl+V"), Mint);
        _wheelUntil = DateTime.Now.AddSeconds(1.8);
        Pop(Popup.Activity, 1.8);
    }

    // ================= Pemakaian komputer, hitung mundur, pengingat =================
    private DateTime _lastStats, _eyeSince = DateTime.Now, _waterSince = DateTime.Now;
    private bool _eyeOn, _waterOn;

    /// <summary>Isi baris tambahan di pulau terbuka (tanpa lagu): pemakaian komputer dan hitung mundur.</summary>
    private void UpdateExtras(bool readStats)
    {
        bool stats = Settings.Current.ShowStats && _src != null;
        if (stats && (readStats || (DateTime.Now - _lastStats).TotalSeconds > 1.4))
        {
            _lastStats = DateTime.Now;
            if (SharedStats() is { } st)
            {
                CpuText.Text = $"{Math.Round(st.Cpu):0}%"; RamText.Text = $"{Math.Round(st.RamPct):0}%";
                CpuText.Foreground = st.Cpu > 85 ? new SolidColorBrush(Red) : Brushes.White;
                NetText.Text = NetMeter.Fmt(st.Down, L.Culture) + (Settings.Current.ShowUpload ? "  ↑" + NetMeter.Fmt(st.Up, L.Culture) : "")
                               + (Settings.Current.ShowPing && _pingMs >= 0 ? $"  {_pingMs} ms" : "")
                               + (Settings.Current.ShowDisk && DiskFreeText() is { } df ? "  " + df : "");
                RamText.Foreground = st.RamPct > 90 ? new SolidColorBrush(Red) : Brushes.White;
                ToolTip.SetTip(StatsChip, L.T($"Prosesor {st.Cpu:0}% · Memori {st.RamUsedGb:0.0} dari {st.RamTotalGb:0} GB\nUnduh {NetMeter.Fmt(st.Down, L.Culture)} · Unggah {NetMeter.Fmt(st.Up, L.Culture)}", $"Processor {st.Cpu:0}% · Memory {st.RamUsedGb:0.0} of {st.RamTotalGb:0} GB\nDownload {NetMeter.Fmt(st.Down, L.Culture)} · Upload {NetMeter.Fmt(st.Up, L.Culture)}"));
            }
            else stats = false;
        }
        StatsChip.IsVisible = stats;
        bool count = Settings.Current.CountdownActive;
        InfoCount.IsVisible = count;
        if (count)
        {
            var name = Settings.Current.CountdownName!.Trim();
            int days = (Settings.Current.CountdownDate!.Value.Date - DateTime.Today).Days;
            CountText.Text = days switch
            {
                0 => L.T($"Hari ini: {name}", $"Today: {name}"),
                1 => L.T($"Besok: {name}", $"Tomorrow: {name}"),
                _ => L.T($"{days} hari lagi: {name}", $"{days} days: {name}"),
            };
            ToolTip.SetTip(InfoCount, Settings.Current.CountdownDate.Value.ToString(L.En ? "dddd, MMMM d, yyyy" : "dddd, d MMMM yyyy", L.Culture));
        }
        InfoExtras.IsVisible = true;
        UpdateForecast();
        UpdateDownloadLine();
        UpdateWeatherMore();
        UpdatePrayerLine(DateTime.Now);
        var zone = SecondClockText(DateTime.Now);
        InfoZone.IsVisible = zone.Length > 0;
        ZoneText.Text = zone;
        int lines = (InfoWx.IsVisible ? 1 : 0) + (count ? 1 : 0) + (InfoZone.IsVisible ? 1 : 0) + (InfoDl.IsVisible ? 1 : 0)
                    + (InfoPrayer.IsVisible ? 1 : 0);
        double extraPx = InfoWxMore.IsVisible ? 16 * _wxMoreLines : 0;
        InfoHeader.Height = 110 + Math.Max(0, lines - 1) * 19 + extraPx;
        // Dengan baris tambahan, keterangan baterai naik sejajar jam supaya tidak menimpa tulisan di kiri.
        bool tall = lines > 0;
        var va = tall ? Avalonia.Layout.VerticalAlignment.Top : Avalonia.Layout.VerticalAlignment.Center;
        InfoBatteryPanel.VerticalAlignment = va;
        InfoHint.VerticalAlignment = va;
        InfoBatteryPanel.Margin = InfoHint.Margin = new Thickness(0, tall ? (InfoHeader.Height - extraPx - (64 + lines * 21)) / 2 + 8 : 0, 26, 0);
    }

    private DateTime _lastCalmCheck;

    private void OnHalfSecond(DateTime now)
    {
        // Ikut efek animasi Windows dan Penghemat baterai (dicek tiap 10 detik).
        if ((now - _lastCalmCheck).TotalSeconds >= 10)
        {
            _lastCalmCheck = now;
            bool calm = Settings.Current.FollowWindowsMotion && WinLook.PreferCalm();
            if (calm != Calm) { Calm = calm; EqBars.Calm = calm; RollingText.Enabled = !calm && AnimationsEnabled; }
        }
        CheckDisk(now);
        CheckRain(now);
        // Pemakaian komputer diperbarui selama pulau terbuka tanpa lagu.
        if (_hover && _media == null && _active == InfoLayer && Settings.Current.ShowStats
            && (now - _lastStats).TotalSeconds >= 1.5)
        {
            bool before = InfoExtras.IsVisible;
            UpdateExtras(true);
            if (before != InfoExtras.IsVisible) Apply();
        }

        TickControl(now);
        TickHistory(now);
        TickPanel(now);
        TickKeyOpen(now);
        TickV4(now);
        CheckLongPress(now);
        SaveTimer2IfDue(now);
        if (now.Second != _v3Sec) { _v3Sec = now.Second; CheckRhythm(now); CheckPrayer(now); CheckUv(now); if (_active == InfoLayer && now.Second % 15 == 0) UpdatePrayerLine(now); }

        // Riwayat salinan menutup sendiri setelah kursor pergi, atau kalau tidak disentuh sama sekali.
        if (_clipOpen)
        {
            // Selama menu klik kanan terbuka, riwayat salinan tetap terbuka.
            if (_pointerInside || _clipMenuOpen) { _clipHadPointer = true; _clipLeftAt = DateTime.MaxValue; }
            else if (_clipHadPointer && _clipLeftAt == DateTime.MaxValue) _clipLeftAt = now;
            if ((_clipHadPointer && !_pointerInside && (now - _clipLeftAt).TotalSeconds > 0.6)
                || (!_clipHadPointer && (now - _clipOpenedAt).TotalSeconds > 8))
                CloseClipHistory();
        }

        // Hitung mundur: sapa sekali di pagi hari acara.
        var s = Settings.Current;
        if (s.CountdownActive && s.CountdownDate!.Value.Date == now.Date && s.LastCountdownNotice.Date != now.Date
            && now.Hour >= 7 && !Quiet && !NoticeShowing && !_hover)
        {
            s.LastCountdownNotice = now;
            Settings.Save();
            ShowNotice(L.T($"Hari ini: {s.CountdownName!.Trim()}", $"Today: {s.CountdownName!.Trim()}"), L.T("Hari yang kamu tunggu sudah tiba", "The day you were waiting for is here"),
                       Gold, FlagStroke, null, null, null, null, 6);
            StartGlow(Gold);
        }

        // Pengingat: hanya dihitung selama komputer dipakai. Diam lebih dari 5 menit = istirahat.
        if (s.EyeReminder != _eyeOn) { _eyeOn = s.EyeReminder; _eyeSince = now; }
        if (s.WaterReminder != _waterOn) { _waterOn = s.WaterReminder; _waterSince = now; }
        if (!_eyeOn && !_waterOn) return;
        double idle = _src?.IdleSeconds ?? 0;
        if (idle > 300) { _eyeSince = now; _waterSince = now; return; }
        bool free = !Quiet && !NoticeShowing && !_hover && !_clipOpen && _popup == Popup.None;
        if (_eyeOn && (now - _eyeSince).TotalMinutes >= s.EyeMinutes)
        {
            if (free) { _eyeSince = now; StartEyeBreak(); return; }
        }
        if (_waterOn && (now - _waterSince).TotalMinutes >= 60)
        {
            if (free) { _waterSince = now; ShowWaterReminder(9); }
        }
    }

    private static readonly Color Gold = Color.FromRgb(251, 191, 36);
    private const string FlagStroke = "M5,21 V4 M5,4 H17 L15,8 L17,12 H5";
    private const string EyeStroke = "M2.5,12 C5,7 8.5,5 12,5 C15.5,5 19,7 21.5,12 C19,17 15.5,19 12,19 C8.5,19 5,17 2.5,12 Z M12,9 A3,3 0 1 1 11.99,9 Z";
    private const string DropStroke = "M12,3 C12,3 5.5,10.5 5.5,14.5 A6.5,6.5 0 0 0 18.5,14.5 C18.5,10.5 12,3 12,3 Z M9,15 A3,3 0 0 0 12,18";

    /// <summary>Untuk pratinjau.</summary>
    public void PreviewEye() => ShowNotice(L.T("Istirahatkan matamu", "Rest your eyes"), L.T("Lihat benda jauh selama 20 detik", "Look far away for 20 seconds"), Teal, null, EyeStroke, null, L.T("Oke", "OK"), () => { }, 60);
    public void PreviewWater() => ShowNotice(L.T("Waktunya minum air", "Time for some water"), L.T("Segelas air bikin tetap segar", "A glass of water keeps you fresh"), Blue, null, DropStroke, null, L.T("Oke", "OK"), () => { }, 60);
    public void PreviewAddClip(string t, int minutesAgo) { AddClip(t); _clips[0] = (t, DateTime.Now.AddMinutes(-minutesAgo)); }
    public void PreviewCopied() => CopyBackPreview();
    private void CopyBackPreview()
    {
        SetActIcon(ClipFill, ClipStroke, Mint);
        SetActText(L.T("Disalin lagi", "Copied again"), L.T("Tempel dengan Ctrl+V", "Paste with Ctrl+V"), Mint);
        Pop(Popup.Activity, 60);
    }

    // ================= Cuaca =================
    private WeatherNow? _weather;
    public TimeSpan? WeatherAge => _weather == null ? null : DateTime.Now - _weather.At;

    /// <summary>Cuaca terbaru dari kota yang dipilih (null kalau belum ada atau dimatikan).</summary>
    public void SetWeather(WeatherNow? w)
    {
        _weather = w;
        if (w != null) CheckRain(DateTime.Now);
        UpdateWeatherView();
        Apply();
    }

    private void UpdateWeatherView()
    {
        var w = _weather;
        bool on = w != null && Settings.Current.WeatherReady;
        InfoWx.IsVisible = on;
        if (!on || w == null) { WxCompact.IsVisible = false; return; }
        string t = $"{Math.Round(w.Temp):0}°";
        WxCompactTemp.Text = t;
        WxCompactIcon.Kind = InfoWxIcon.Kind = w.Kind;
        WxCompactIcon.IsDay = InfoWxIcon.IsDay = w.IsDay;
        string place = (Settings.Current.WeatherPlace ?? "").Split(',')[0].Trim();
        InfoWxText.Text = $"{t} {WeatherService.Label(w.Kind, w.IsDay)} · {place}";
        string tip = $"{place}: {WeatherService.Label(w.Kind, w.IsDay)}, {t}\n" +
                     L.T($"Tertinggi {Math.Round(w.Max):0}°, terendah {Math.Round(w.Min):0}°", $"High {Math.Round(w.Max):0}°, low {Math.Round(w.Min):0}°")
                     + (w.RainChance >= 30 ? L.T($"\nKemungkinan hujan {w.RainChance}%", $"\n{w.RainChance}% chance of rain") : "")
                     + (Settings.Current.AirQuality && w.Aqi >= 0 ? L.T($"\nUdara {WeatherService.AqiLabel(w.Aqi)}", $"\nAir {WeatherService.AqiLabel(w.Aqi)}") : "");
        ToolTip.SetTip(WxCompact, tip);
        ToolTip.SetTip(InfoWx, tip);
    }

    // ================= Geser untuk ganti lagu =================
    private Point? _swDown;
    private bool _swiping;
    private double _swDx;
    private double _hAcc;
    private DateTime _hLast, _lastSkip;
    private const double SwipeCommit = 44;

    private bool CanSwipe => _media != null && _src != null && Settings.Current.SwipeTracks && !_dropping && !_notesOpen && !_clipOpen && !_ccOpen && !_histOpen && _panel == PanelKind.None
                             && !(_popup == Popup.Notice && _noticeAction != null);

    /// <summary>Tekanan di area yang punya gerakan sendiri (garis waktu, rak, tombol) tidak dipakai untuk menggeser.</summary>
    private bool InOwnGestureArea(object? source)
    {
        for (var v = source as Visual; v != null && v != PillHost; v = v.GetVisualParent())
            if (v == MediaBar || v == VolPanel || v == ShelfStripMedia || v == ShelfStripInfo || v == NoteLayer || v == ClipLayer || v == ControlLayer || v == HistLayer || v == PanelLayer || v == LauncherLayer || v is Button || v is TextBox) return true;
        return false;
    }

    private void OnSwipePressed(object? sender, PointerPressedEventArgs e)
    {
        _swDown = null;
        if (!CanSwipe || !e.GetCurrentPoint(PillHost).Properties.IsLeftButtonPressed || InOwnGestureArea(e.Source)) return;
        _swDown = e.GetPosition(PillHost);
        _swDx = 0;
    }

    private void OnSwipeMoved(object? sender, PointerEventArgs e)
    {
        if (_swDown is not { } d) return;
        if (!e.GetCurrentPoint(PillHost).Properties.IsLeftButtonPressed) { EndSwipe(false); return; }
        var p = e.GetPosition(PillHost);
        double dx = p.X - d.X, dy = p.Y - d.Y;
        if (!_swiping)
        {
            if (Math.Abs(dx) < 8 || Math.Abs(dx) < Math.Abs(dy) * 1.4) return;
            _swiping = true;
            e.Pointer.Capture(PillHost);
        }
        _swDx = dx;
        // Makin jauh makin berat, seperti karet.
        double a = Math.Abs(dx), shown = a <= 30 ? a : 30 + (a - 30) * 0.35;
        _swipe.Snap(Math.Sign(dx) * Math.Min(shown, 64));
        ApplyFrame();
        e.Handled = true;
    }

    private void OnSwipeReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (_swiping) e.Handled = true;
        EndSwipe(true);
        if (e.Pointer.Captured == PillHost) e.Pointer.Capture(null);
    }

    private void EndSwipe(bool commit)
    {
        if (_swDown == null && !_swiping) return;
        bool was = _swiping;
        _swDown = null;
        _swiping = false;
        if (!was) return;
        if (commit && Math.Abs(_swDx) >= SwipeCommit) SkipTrack(_swDx < 0);
        _swipe.Set(0, 0.42 * MotionScale, 0.72);
        Kick();
    }

    private void OnSideScroll(double dx)
    {
        if (!CanSwipe) return;
        var now = DateTime.Now;
        if ((now - _hLast).TotalMilliseconds > 350) _hAcc = 0;
        _hLast = now;
        _hAcc += dx;
        if (Math.Abs(_hAcc) < 1.1 || (now - _lastSkip).TotalMilliseconds < 800) return;
        // Jari bergerak ke kiri: lagu berikutnya, sama seperti menyeret pulau ke kiri.
        bool next = _hAcc < 0;
        _hAcc = 0;
        SkipTrack(next);
        _swipe.Snap(next ? -26 : 26);
        _swipe.Set(0, 0.42 * MotionScale, 0.72);
        Kick();
    }

    private async void SkipTrack(bool next)
    {
        if (_src == null || _media == null) return;
        _lastSkip = DateTime.Now;
        StartGlow(_accent);
        try { if (next) await _src.NextAsync(); else await _src.PreviousAsync(); }
        catch (Exception ex) { Dbg("skip: " + ex.Message); }
    }

    private static string Fmt(TimeSpan t)
    {
        if (t < TimeSpan.Zero) t = TimeSpan.Zero;
        return t.TotalHours >= 1 ? t.ToString(@"h\:mm\:ss") : $"{(int)t.TotalMinutes}:{t.Seconds:00}";
    }

    private void UpdateClock()
    {
        var now = DateTime.Now;
        var hm = ClockText(now, Settings.Current.ShowSeconds);
        string compact = hm;
        if (Settings.Current.CompactDate && _media == null)
        {
            var dd = now.ToString(L.En ? "ddd d" : "ddd d", L.Culture).Replace(".", "");
            compact = (dd.Length > 0 ? char.ToUpper(dd[0]) + dd[1..] : dd) + "  " + hm;
        }
        string old = CompactClock.Text ?? "";
        CompactClock.Text = TimerRunning ? FmtTimer(TimerRemaining) : StopwatchActive ? FmtStopwatch(StopwatchElapsed) : compact;
        CompactClock.Foreground = TimerRunning ? new SolidColorBrush(TimerColor) : StopwatchActive ? new SolidColorBrush(SwBlue) : Brushes.White;
        // Lebar pulau kecil ikut panjang tulisan jam (detik, AM/PM, tanggal).
        if (old.Length != CompactClock.Text.Length && _active == CompactLayer) Apply();
        InfoTime.Text = ClockText(now, false);
        var d = now.ToString(L.En ? "dddd, MMMM d" : "dddd, d MMMM", L.Culture);
        // Dengan pasaran atau Hijriah, bulan disingkat supaya tidak menabrak tulisan baterai.
        if (Settings.Current.Pasaran || Settings.Current.HijriDate)
        {
            var full = DateExtras(now, d);
            ToolTip.SetTip(InfoDate, full.Length > 0 ? char.ToUpper(full[0]) + full[1..] : full);
            d = now.ToString(L.En ? "ddd, MMM d" : "ddd, d MMM", L.Culture).Replace(".", "");
        }
        else ToolTip.SetTip(InfoDate, null);
        d = DateExtras(now, d);
        InfoDate.Text = d.Length > 0 ? char.ToUpper(d[0]) + d[1..] : d;
        if (InfoZone.IsVisible) ZoneText.Text = SecondClockText(now);
        UpdateCompactProgress();
        if (_hover && _media != null) UpdateTimeline();
    }

    /// <summary>Jam dalam format pilihan: 24 jam (14:05) atau 12 jam (2:05 PM), dengan atau tanpa detik.</summary>
    private static string ClockText(DateTime t, bool seconds)
    {
        bool h12 = Settings.Current.Use12h;
        string f = h12 ? (seconds ? "h:mm:ss tt" : "h:mm tt") : (seconds ? "HH:mm:ss" : "HH:mm");
        return t.ToString(f, CultureInfo.InvariantCulture);
    }

    /// <summary>Garis waktu dan cahaya lembut di belakang sampul mengikuti warna lagu.</summary>
    private void ApplyAccent()
    {
        var a = UserAccent ?? (Settings.Current.AccentFromArt ? _accent : Color.FromRgb(235, 235, 245));
        // Campur dengan putih supaya tetap terang dan mudah dibaca.
        var bar = Color.FromRgb((byte)((a.R + 255 * 2) / 3), (byte)((a.G + 255 * 2) / 3), (byte)((a.B + 255 * 2) / 3));
        MediaBar.FillBrush = new SolidColorBrush(bar);
        VolBar.FillBrush = new SolidColorBrush(Color.FromArgb(220, 255, 255, 255));
        _accentLight = bar;
        if (_media != null) UpdateShuffleRepeat(_media);
        bool hasArt = _media?.Thumbnail != null;
        // Cahaya lembut warna sampul di belakang kontrol musik.
        MediaAmbient.Opacity = Settings.Current.AmbientArt && hasArt && Settings.Current.AccentFromArt ? 1 : 0;
        MediaAmbient.Background = new RadialGradientBrush
        {
            Center = new RelativePoint(0.12, 0.05, RelativeUnit.Relative),
            GradientOrigin = new RelativePoint(0.12, 0.05, RelativeUnit.Relative),
            RadiusX = new RelativeScalar(0.95, RelativeUnit.Relative),
            RadiusY = new RelativeScalar(1.1, RelativeUnit.Relative),
            GradientStops =
            {
                new GradientStop(Color.FromArgb(92, a.R, a.G, a.B), 0),
                new GradientStop(Color.FromArgb(34, a.R, a.G, a.B), 0.5),
                new GradientStop(Color.FromArgb(0, a.R, a.G, a.B), 1),
            },
        };
        CompactProgFill.Background = new SolidColorBrush(Color.FromArgb(225, bar.R, bar.G, bar.B));
        MediaArtGlow.BoxShadow = hasArt
            ? new BoxShadows(new BoxShadow { OffsetY = 5, Blur = 22, Spread = -2, Color = Color.FromArgb(110, a.R, a.G, a.B) })
            : default;
        // Warna pulau dan garis tepi berwarna. Tanpa lagu, garis tepi memakai ungu Byte.
        Color? edge = null;
        if (Settings.Current.EdgeWindows)
            edge = WinLook.Accent() ?? Color.FromRgb(0xB6, 0x9C, 0xFB);
        else if (Settings.Current.ColorEdge)
            edge = _media != null && Settings.Current.AccentFromArt ? _accent : Color.FromRgb(0xB6, 0x9C, 0xFB);
        PillSurface.Theme = Settings.Current.EffectiveTheme;
        PillSurface.FillOpacity = Settings.Current.IslandOpacity / 100.0;
        PillSurface.Sheen = Settings.Current.GlassSheen;
        PillSurface.Custom = (HexOr(Settings.Current.CustomA, PillSurface.Custom.a), HexOr(Settings.Current.CustomB, PillSurface.Custom.b), HexOr(Settings.Current.CustomEdge, PillSurface.Custom.edge));
        PillSurface.Shadow = Settings.Current.IslandShadow;
        PillSurface.SoftCorners = Settings.Current.Corner == "soft";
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
    private bool CompactShowsLyrics => (!ClockBusy || BubbleTakesTimer) && CompactShowsLyricsRaw;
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
        UpdateTimer2Label();
        TimerFocus.Content = L.T("Fokus", "Focus");
        ToolTip.SetTip(TimerFocus, L.T($"Fokus {Settings.Current.FocusMinutes} menit, lalu istirahat {Settings.Current.BreakMinutes} menit",
                                       $"Focus for {Settings.Current.FocusMinutes} minutes, then a {Settings.Current.BreakMinutes} minute break"));
        ShelfDropTitle.Text = L.T("Lepaskan untuk menyimpan di rak", "Drop to keep it on the shelf");
        ShelfDropSub.Text = L.T("File tetap di tempatnya, ByteIsland hanya mengingatnya", "Files stay put, ByteIsland only remembers where");
        ToolTip.SetTip(ShelfClearMedia, L.T("Kosongkan rak", "Clear shelf"));
        ToolTip.SetTip(ShelfClearInfo, L.T("Kosongkan rak", "Clear shelf"));
        UpdateMicView();
        TimerCancel.Content = L.T("Batal", "Cancel");
        TimerPlus5.Content = L.T("+5 mnt", "+5 min");
        ToolTip.SetTip(TimerPlus5, L.T("Tambah 5 menit", "Add 5 minutes"));
        ToolTip.SetTip(Timer5, L.T("Putar roda mouse di sini untuk mengubah menit", "Scroll here to change the minutes"));
        ToolTip.SetTip(SwStart, "Stopwatch");
        SwReset.Content = L.T("Selesai", "Done");
        CcBtnText.Text = L.T("Kontrol", "Controls");
        ToolTip.SetTip(CcBtn, L.T("Pusat Kontrol (Ctrl+Alt+C)", "Control Center (Ctrl+Alt+C)"));
        // Nama tombol untuk pembaca layar (Narrator).
        foreach (var (c, id, en) in new (Control, string, string)[]
                 {
                     (BtnPrev, "Lagu sebelumnya", "Previous song"), (BtnPlay, "Putar atau jeda", "Play or pause"),
                     (BtnNext, "Lagu berikutnya", "Next song"), (BtnLyrics, "Tampilkan lirik", "Show lyrics"),
                     (MicBtnMedia, "Bisukan mikrofon", "Mute microphone"), (MicBtnInfo, "Bisukan mikrofon", "Mute microphone"),
                     (ShelfClearMedia, "Kosongkan rak", "Clear shelf"), (ShelfClearInfo, "Kosongkan rak", "Clear shelf"),
                     (Timer5, "Timer, putar roda mouse untuk mengubah menit", "Timer, scroll to change the minutes"), (Timer15, "Timer kedua, putar roda mouse untuk mengubah menit", "Second timer, scroll to change the minutes"),
                     (SwStart, "Mulai stopwatch", "Start stopwatch"), (SwPause, "Jeda stopwatch", "Pause stopwatch"), (SwReset, "Selesaikan stopwatch", "Stop stopwatch"),
                     (BtnShuffle, "Acak", "Shuffle"), (BtnRepeat, "Ulang", "Repeat"), (VolBar, "Volume", "Volume"),
                     (NoteInput, "Tulis catatan", "Write a note"), (CcBtn, "Buka Pusat Kontrol", "Open Control Center"),
                     (TimerFocus, "Mulai mode fokus", "Start focus mode"), (TimerPlus5, "Tambah 5 menit", "Add 5 minutes"),
                     (TimerCancel, "Batalkan timer", "Cancel timer"), (ClipClear, "Bersihkan riwayat salinan", "Clear clipboard history"),
                     (MediaBar, "Posisi lagu", "Song position"),
                 })
            Avalonia.Automation.AutomationProperties.SetName(c, L.T(id, en));
        UpdateTimerView();
        UpdateClock();
        UpdateBatteryGlyphs();
        if (_media != null) UpdateMediaSourceLabel();
        UpdateLyricsView();
    }

    private void OnSettingsChanged()
    {
        ApplyLanguage();
        if (!Settings.Current.ClipHistory && _clips.Count > 0) { _clips.Clear(); SaveClipsIfKept(); }
        if (Settings.Current.ClipKeep != (Settings.Current.ClipSaved.Count > 0) && _clips.Count > 0 || !Settings.Current.ClipKeep && Settings.Current.ClipSaved.Count > 0) SaveClipsIfKept();
        if (_clipOpen) RebuildClipRows();
        UpdateExtras(false);
        UpdateWeatherView();
        UpdateLyricsButton();
        UpdateMicView();
        if (!Settings.Current.ShelfEnabled && _shelf.Count > 0) ClearShelf();
        ToolTip.SetTip(TimerFocus, L.T($"Fokus {Settings.Current.FocusMinutes} menit, lalu istirahat {Settings.Current.BreakMinutes} menit",
                                       $"Focus for {Settings.Current.FocusMinutes} minutes, then a {Settings.Current.BreakMinutes} minute break"));
        CamDot.IsVisible = Settings.Current.PrivacyIndicator && _privacy.Camera;
        DndMoon.IsVisible = Quiet;
        _accent = UserAccent ?? _artAccent;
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
        int i = l.IndexAt(m.CurrentPosition + LyricShift);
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
    public void PreviewSwipe(double dx) { _swipe.Snap(dx); ApplyFrame(); }
    public void PreviewEndPopup() { _popup = Popup.None; Apply(); }

    public void PreviewTopCovered(bool on) { _topCovered = on; Apply(); }
    public void PreviewGlow(double p, Color c) { _glowColor = c; _glowP = p; ApplyFrame(); }
    public void PreviewDrop(bool on) { _dropping = on; _dragSeen = DateTime.Now; _dragLeft = false; Apply(); }
    public void PreviewMicNotice(PrivacyInfo p) => OnPrivacy(p);
    /// <summary>Untuk pratinjau: lompatkan timer supaya tinggal beberapa detik.</summary>
    public void PreviewTimerLeft(double seconds) { if (_timerEnd != null) { _timerEnd = DateTime.Now.AddSeconds(seconds); _timerLastShown = -1; TickTimer(DateTime.Now); UpdateTimerView(); UpdateClock(); } }
    public void PreviewTick() => OnTick();
}
