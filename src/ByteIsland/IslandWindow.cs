using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using ByteIsland.Services;

namespace ByteIsland;

/// <summary>Jendela transparan di tengah atas layar yang berisi pulau.</summary>
public sealed class IslandWindow : Window
{
    private const double WinW = 460, WinH = 640;
    private readonly IslandView _view;
    private readonly LayoutTransformControl _scaler;
    private double _scale = 1;
    private readonly DispatcherTimer _topmostTimer;
    public IntPtr Handle { get; private set; }
    public IslandView View => _view;

    public IslandWindow(ISystemSource src)
    {
        Title = "ByteIsland";
        SystemDecorations = SystemDecorations.None;
        Background = Brushes.Transparent;
        TransparencyLevelHint = new[] { WindowTransparencyLevel.Transparent };
        Topmost = true;
        ShowInTaskbar = false;
        ShowActivated = false;
        CanResize = false;
        _scale = Settings.Current.Scale;
        Width = WinW * _scale;
        Height = WinH * _scale;
        WindowStartupLocation = WindowStartupLocation.Manual;

        _view = new IslandView { Width = WinW, Height = WinH };
        _scaler = new LayoutTransformControl
        {
            Child = _view,
            LayoutTransform = new ScaleTransform(_scale, _scale),
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top,
        };
        Content = _scaler;
        Settings.Changed += () => Dispatcher.UIThread.Post(ApplyLayoutSettings);
        _view.Attach(src);
        _view.PillGeometryChanged += () => { if (!_view.IsMoving) UpdateRegion(); };
        _view.Settled += () => { UpdateRegion(); FineTimer(false); };
        _view.AnimationStarted += () => FineTimer(true);
        _view.TargetChanged += OnTargetChanged;
        _view.RestChanged += UpdateSense;
        _view.CursorInsidePill = CursorInsidePill;
        _view.MoveBy = OnDragMove;
        // 6.0: setelah tidur, letakkan ulang pulau (layar bisa berubah saat komputer tidur).
        _view.Resumed += () => { PlaceOnScreen(); UpdateRegion(); KeepOnTop(); };

        _view.NotesClosed += () => AllowKeyboard(false);
        _view.LauncherClosed += () => AllowKeyboard(false);
        Deactivated += (_, _) => { if (_keyboard) { _view.CloseNotes(); _view.CloseLauncher(); } };
        Opened += (_, _) => { PlaceOnScreen(); ApplyNativeStyle(); UpdateRegion(); };
        ScalingChanged += (_, _) => { PlaceOnScreen(); UpdateRegion(); };
        Screens.Changed += (_, _) => PlaceOnScreen();

        _topmostTimer = new DispatcherTimer(TimeSpan.FromSeconds(3), DispatcherPriority.Background, (_, _) => KeepOnTop());
        _topmostTimer.Start();
    }

    public void ShowIsland()
    {
        Show();
        ApplyNativeStyle();
        PlaceOnScreen();
        UpdateRegion();
    }

    private int _dragOffset0 = int.MinValue;
    private double _dragGap0;

    /// <summary>Ctrl + seret (6.0): geser kiri-kanan dan atas-bawah, lalu simpan sebagai letak pulau.</summary>
    private void OnDragMove(PixelPoint d, bool done)
    {
        var list = OrderedScreens(Screens);
        var screen = list.Count == 0 ? Screens.ScreenFromWindow(this) : list[Math.Clamp(_monitor, 0, list.Count - 1)];
        if (screen == null) return;
        double s = screen.Scaling;
        if (_dragOffset0 == int.MinValue) { _dragOffset0 = _offset; _dragGap0 = _gap; }
        double half = screen.Bounds.Width / s / 2 - 180 * _scale;
        _offset = (int)Math.Round(Math.Clamp(_dragOffset0 + d.X / s, -half, half));
        _gap = Math.Round(Math.Clamp(_dragGap0 + d.Y / s, 0, 40));
        PlaceOnScreen();
        if (!done) return;
        _dragOffset0 = int.MinValue;
        // Dekat tengah: langsung ke tengah, supaya mudah kembali.
        if (Math.Abs(_offset) < 24) { _offset = 0; PlaceOnScreen(); }
        Settings.Current.OffsetX = _offset;
        Settings.Current.TopGap = _gap;
        Settings.Save();
        UpdateRegion();
    }

    private double _gap = Settings.Current.TopGap;
    private int _monitor = Settings.Current.Monitor;
    private int _offset = Settings.Current.OffsetX;

    /// <summary>Daftar layar: layar utama dulu, lalu layar lain dari kiri ke kanan.</summary>
    public static System.Collections.Generic.List<Avalonia.Platform.Screen> OrderedScreens(Avalonia.Controls.Screens screens)
    {
        var list = new System.Collections.Generic.List<Avalonia.Platform.Screen>();
        var primary = screens.Primary;
        if (primary != null) list.Add(primary);
        var rest = new System.Collections.Generic.List<Avalonia.Platform.Screen>();
        foreach (var sc in screens.All) if (!sc.Equals(primary)) rest.Add(sc);
        rest.Sort((a, b) => a.Bounds.X != b.Bounds.X ? a.Bounds.X.CompareTo(b.Bounds.X) : a.Bounds.Y.CompareTo(b.Bounds.Y));
        list.AddRange(rest);
        return list;
    }

    /// <summary>Ukuran dan jarak dari atas diambil dari pengaturan, langsung berlaku.</summary>
    private void ApplyLayoutSettings()
    {
        double sc = Settings.Current.Scale, gap = Settings.Current.TopGap;
        int mon = Settings.Current.Monitor, off = Settings.Current.OffsetX;
        if (Math.Abs(sc - _scale) < 0.001 && Math.Abs(gap - _gap) < 0.01 && mon == _monitor && off == _offset) return;
        _scale = sc; _gap = gap; _monitor = mon; _offset = off;
        _scaler.LayoutTransform = new ScaleTransform(sc, sc);
        Width = WinW * sc;
        Height = WinH * sc;
        PlaceOnScreen();
        Dispatcher.UIThread.Post(UpdateRegion, DispatcherPriority.Background);
    }

    private void PlaceOnScreen()
    {
        var list = OrderedScreens(Screens);
        var screen = list.Count == 0 ? Screens.ScreenFromWindow(this)
            : list[Math.Clamp(_monitor, 0, list.Count - 1)];
        if (screen == null) return;
        var b = screen.Bounds;
        double s = screen.Scaling;
        // Posisi pulau bisa digeser ke kiri atau kanan dari tengah (Pengaturan, Tampilan).
        int shift = (int)Math.Round(_offset * s);
        Position = new PixelPoint(b.X + shift + (int)Math.Round((b.Width - WinW * _scale * s) / 2), b.Y + (int)Math.Round(_gap * s));
        _posX = Position.X; _posY = Position.Y; _monTop = b.Y;
        UpdateSense();
        int mid = b.X + shift + b.Width / 2, half = (int)Math.Round(175 * s * _scale);
        _spanL = mid - half; _spanR = mid + half;
    }

    private void ApplyNativeStyle()
    {
#if WINDOWS
        Handle = TryGetPlatformHandle()?.Handle ?? IntPtr.Zero;
        if (Handle == IntPtr.Zero) return;
        long ex = Native.GetWindowLongPtr(Handle, Native.GWL_EXSTYLE).ToInt64();
        ex |= Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE | Native.WS_EX_TOPMOST;
        ex &= ~Native.WS_EX_APPWINDOW;
        Native.SetWindowLongPtr(Handle, Native.GWL_EXSTYLE, new IntPtr(ex));
        Native.SetWindowPos(Handle, Native.HWND_TOPMOST, 0, 0, 0, 0,
            Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE | Native.SWP_FRAMECHANGED);
#endif
    }

    private bool _keyboard;

    /// <summary>Catatan cepat: buka atau tutup, dan izinkan papan ketik selama terbuka.</summary>
    /// <summary>Buka catatan dengan teks awal, misalnya "=" untuk kalkulator.</summary>
    public void OpenNotesWith(string text)
    {
        AllowKeyboard(true);
        _view.OpenNotesWith(text);
    }

    /// <summary>Peluncur (7.0): jendela boleh menerima papan ketik selama terbuka.</summary>
    public void ToggleLauncher()
    {
        if (_view.LauncherOpen) { _view.CloseLauncher(); return; }
        AllowKeyboard(true);
        _view.OpenLauncher();
    }

    public void ToggleNotes()
    {
        if (_view.NotesOpen) { _view.CloseNotes(); return; }
        AllowKeyboard(true);
        _view.OpenNotes();
    }

    /// <summary>
    /// Pulau biasanya tidak pernah mengambil fokus. Selama catatan terbuka, jendela boleh aktif
    /// supaya bisa diketik, lalu kembali seperti semula.
    /// </summary>
    private void AllowKeyboard(bool on)
    {
        if (_keyboard == on) return;
        _keyboard = on;
#if WINDOWS
        if (Handle != IntPtr.Zero)
        {
            long ex = Native.GetWindowLongPtr(Handle, Native.GWL_EXSTYLE).ToInt64();
            ex = on ? ex & ~Native.WS_EX_NOACTIVATE : ex | Native.WS_EX_NOACTIVATE;
            Native.SetWindowLongPtr(Handle, Native.GWL_EXSTYLE, new IntPtr(ex));
            if (on) Native.SetForegroundWindow(Handle);
        }
#endif
        if (on) Activate();
    }

    /// <summary>Rentang X layar (piksel) tempat pulau berada, dibaca dari utas lain.</summary>
    public (int left, int right) ScreenSpan => (_spanL, _spanR);

    /// <summary>Kotak pulau yang terlihat, dalam piksel layar, plus atas layar. Dipakai untuk melihat apa yang ada di sekitarnya.</summary>
    /// Selalu kotak pulau kecil saat diam, bukan ukuran pulau saat ini: kalau pulau mengecil karena menyingkir,
    /// tempat yang dilihat tetap sama, jadi pulau tidak muncul dan hilang bergantian.
    public (int left, int top, int right, int bottom, int screenTop) RegionScreen
    {
        get
        {
            int cx = _posX + _senseCx, l = _senseL, r = _senseR;
            if (_senseCx <= 0 || l <= 0) return (_posX + _rx1, _posY + _ry1, _posX + _rx2, _posY + _ry2, _monTop);
            return (cx - l, _posY + _senseTop, cx + r, _posY + _senseTop + _senseH, _monTop);
        }
    }
    private volatile int _posX, _posY, _monTop, _rx1, _ry1, _rx2, _ry2;
    private volatile int _senseCx, _senseL, _senseR, _senseTop, _senseH;

    /// <summary>Hitung ulang kotak pulau kecil saat diam, dalam piksel relatif terhadap jendela.</summary>
    private void UpdateSense()
    {
        double s = RenderScaling;
        if (s <= 0 || Bounds.Width <= 0) return;
        double half = (_view.RestW / 2 + 2) * _scale;
        // Gelembung aktivitas ada di kanan pulau; ikut dihitung supaya tidak terbaca sebagai isi aplikasi.
        double bub = _view.BubbleExtent * _scale;
        var top = _view.TranslatePoint(new Point(0, _view.PillRect.Top), this)?.Y ?? 0;
        _senseL = (int)Math.Ceiling(half * s);
        _senseR = (int)Math.Ceiling((half + bub) * s);
        _senseTop = (int)Math.Floor(Math.Max(0, top - 2) * s);
        _senseH = (int)Math.Ceiling((IslandView.RestH + 4) * _scale * s);
        _senseCx = (int)Math.Round(Bounds.Width / 2 * s);
    }
    private volatile int _spanL, _spanR;

    private bool? CursorInsidePill(double slackDip)
    {
        if (!IsVisible || !CursorPos.TryGet(out var c)) return null;
        var r = _view.PillRect;
        if (r.Width <= 0) return null;
        var tl = _view.PointToScreen(r.TopLeft);
        double s = RenderScaling * _scale;
        int w = (int)Math.Ceiling(r.Width * s), h = (int)Math.Ceiling(r.Height * s);
        int slack = (int)Math.Ceiling(slackDip * s);
        return c.X >= tl.X - slack && c.X <= tl.X + w + slack && c.Y >= tl.Y - slack && c.Y <= tl.Y + h + slack;
    }

    private void KeepOnTop()
    {
#if WINDOWS
        // Tidak diatur saat pulau sedang bergerak, supaya tidak ada sentakan.
        if (Handle != IntPtr.Zero && IsVisible && !_view.IsMoving)
            Native.SetWindowPos(Handle, Native.HWND_TOPMOST, 0, 0, 0, 0,
                Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);
#endif
    }

#if WINDOWS
    private (int, int, int, int, int) _lastRegion;
#endif
    /// <summary>
    /// Saat ukuran pulau mulai berubah: pasang area klik sekali untuk gabungan ukuran sekarang dan
    /// tujuan (plus ruang untuk pantulan kecil). Setelah gerakan berhenti, area dirapikan lagi.
    /// Area jendela tidak diatur ulang di setiap bingkai, supaya animasinya tidak tersendat.
    /// </summary>
    private void OnTargetChanged(double w, double h, double r)
    {
#if WINDOWS
        var cur = _view.PillRect.Size;
        double uw = (Math.Max(cur.Width, w) * 1.05 + 6 + _view.BubbleExtent * 2) * _scale, uh = (Math.Max(cur.Height, h) * 1.06 + 6) * _scale;
        // Tanpa menggambar ulang paksa, supaya awal gerakan tidak tersendat.
        SetRegion((Bounds.Width - uw) / 2, 0, uw, uh, false);
#endif
    }

    /// <summary>
    /// Hanya area pulau yang bisa diklik; di luar itu klik tembus ke jendela di belakangnya.
    /// </summary>
    private void UpdateRegion()
    {
#if WINDOWS
        if (Handle == IntPtr.Zero) return;
        var r = _view.HitRect;
        if (r.Width <= 0) return;
        var p = _view.TranslatePoint(r.TopLeft, this);
        if (p == null) return;
        var size = r.Size * _scale;
        SetRegion(p.Value.X - 2, p.Value.Y - 2, size.Width + 4, size.Height + 4);
#endif
    }

    // Kotak biasa (bukan sudut bulat): tepi pulau tetap halus karena tidak ikut terpotong.
    /// <summary>
    /// Selama pulau bergerak, minta Windows memakai pewaktu yang lebih teliti (1 ms), supaya jarak
    /// antar bingkai rata dan gerakan tidak patah-patah. Dikembalikan setelah gerakan selesai.
    /// </summary>
#if WINDOWS
    private bool _fineTimer;
#endif
    private void FineTimer(bool on)
    {
#if WINDOWS
        if (on == _fineTimer) return;
        _fineTimer = on;
        try { if (on) Native.timeBeginPeriod(1); else Native.timeEndPeriod(1); } catch { }
#endif
    }

    private void SetRegion(double x, double y, double w, double h, bool redraw = true)
    {
#if WINDOWS
        if (Handle == IntPtr.Zero) return;
        double s = RenderScaling;
        int x1 = (int)Math.Floor(x * s);
        int y1 = (int)Math.Floor(Math.Max(0, y) * s);
        int x2 = (int)Math.Ceiling((x + w) * s) + 1;
        int y2 = (int)Math.Ceiling((y + h) * s) + 1;
        var key = (x1, y1, x2, y2, 0);
        if (key == _lastRegion) return;
        _lastRegion = key;
        _rx1 = x1; _ry1 = y1; _rx2 = x2; _ry2 = y2;
        var rgn = Native.CreateRectRgn(x1, y1, x2, y2);
        if (Native.SetWindowRgn(Handle, rgn, redraw) == 0) Native.DeleteObject(rgn);
#endif
    }
}
