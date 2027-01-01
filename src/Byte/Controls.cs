using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace ByteIsland;

/// <summary>Batang equalizer kecil yang bergerak saat media diputar.</summary>
public sealed class EqBars : Control
{
    public static bool AnimationsEnabled { get; set; } = true;
    /// <summary>Gerak lebih tenang (efek animasi Windows mati atau Penghemat baterai aktif): batang bergerak lebih jarang.</summary>
    public static bool Calm { get; set; }

    public static readonly StyledProperty<double> BarHeightProperty =
        AvaloniaProperty.Register<EqBars, double>(nameof(BarHeight), 16);
    public static readonly StyledProperty<bool> IsPlayingProperty =
        AvaloniaProperty.Register<EqBars, bool>(nameof(IsPlaying), true);
    public static readonly StyledProperty<Color> ColorProperty =
        AvaloniaProperty.Register<EqBars, Color>(nameof(Color), Color.FromRgb(120, 230, 160));

    public double BarHeight { get => GetValue(BarHeightProperty); set => SetValue(BarHeightProperty, value); }
    public bool IsPlaying { get => GetValue(IsPlayingProperty); set => SetValue(IsPlayingProperty, value); }
    public Color Color { get => GetValue(ColorProperty); set => SetValue(ColorProperty, value); }

    private const int Count = 4;
    private readonly double[] _h = { 0.5, 0.8, 0.4, 0.7 };
    // Tiap batang punya irama sendiri (gabungan dua gelombang), jadi geraknya mengalir, tidak loncat-loncat.
    private static readonly double[] W1 = { 7.1, 9.3, 8.2, 10.4 }, W2 = { 13.7, 11.9, 16.3, 14.6 };
    private static readonly double[] P1 = { 0.0, 1.7, 3.1, 4.4 }, P2 = { 2.2, 0.6, 5.0, 3.6 };
    private readonly System.Diagnostics.Stopwatch _clock = System.Diagnostics.Stopwatch.StartNew();
    private DispatcherTimer? _timer;

    static EqBars()
    {
        AffectsMeasure<EqBars>(BarHeightProperty);
        AffectsRender<EqBars>(IsPlayingProperty, ColorProperty);
    }

    protected override Size MeasureOverride(Size availableSize) => new(Count * 3 + (Count - 1) * 2.5, BarHeight);

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (!AnimationsEnabled) return;
        _timer = new DispatcherTimer(TimeSpan.FromMilliseconds(16), DispatcherPriority.Background, (_, _) => Tick());
        _timer.Start();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _timer?.Stop();
        _timer = null;
    }

    // Hemat tenaga: saat tidak terlihat atau diam, periksa jarang-jarang saja.
    private void SetRate(bool fast)
    {
        if (_timer == null) return;
        var iv = TimeSpan.FromMilliseconds(fast ? (Calm ? 66 : 16) : 250);
        if (_timer.Interval != iv) _timer.Interval = iv;
    }

    private void Tick()
    {
        if (!IsEffectivelyVisible || Opacity <= 0.01) { SetRate(false); return; }
        // Jangan gambar ulang kalau lapisan induknya transparan.
        foreach (var a in this.GetVisualAncestors())
            if (a is Visual v && v.Opacity <= 0.01) { SetRate(false); return; }
        bool idle = !IsPlaying && Math.Abs(_h[0] - 0.2) < 0.002 && Math.Abs(_h[1] - 0.2) < 0.002
                    && Math.Abs(_h[2] - 0.2) < 0.002 && Math.Abs(_h[3] - 0.2) < 0.002;
        SetRate(!idle);
        if (idle) return;
        double t = _clock.Elapsed.TotalSeconds;
        bool live = false;
        if (IsPlaying && Settings.Current.EqFollowsSound)
        {
            Services.AudioMeter.Want();
            live = Services.AudioMeter.Fresh;
        }
        double lv = live ? Services.AudioMeter.Left : 0, rv = live ? Services.AudioMeter.Right : 0, kick = live ? Services.AudioMeter.Kick : 0;
        bool changed = false;
        for (int i = 0; i < Count; i++)
        {
            double goal;
            if (!IsPlaying) goal = 0.2;
            else if (live)
            {
                // Batang kiri mengikuti suara kiri, batang kanan suara kanan. Gelombang kecil membuat tiap batang beda.
                double lvl = i < 2 ? lv : rv;
                double wobble = 0.78 + 0.22 * Math.Sin(t * W2[i] + P2[i]);
                double punch = kick * (i is 1 or 2 ? 0.45 : 0.28);
                goal = Math.Clamp(0.14 + 0.86 * (lvl * wobble + punch), 0.14, 1);
            }
            else goal = 0.58 + 0.24 * Math.Sin(t * W1[i] + P1[i]) + 0.16 * Math.Sin(t * W2[i] + P2[i]);
            // Naik cepat mengikuti hentakan, turun lebih pelan supaya tidak berkedip.
            double k = live ? (goal > _h[i] ? 0.55 : 0.16) : 0.22;
            double nh = _h[i] + (goal - _h[i]) * k;
            if (Math.Abs(nh - _h[i]) > 0.001) { _h[i] = nh; changed = true; }
        }
        if (changed) InvalidateVisual();
    }

    public override void Render(DrawingContext ctx)
    {
        var brush = new SolidColorBrush(Color);
        double h = Bounds.Height, x = 0;
        for (int i = 0; i < Count; i++)
        {
            double f = IsPlaying || AnimationsEnabled ? _h[i] : 0.2;
            double bh = Math.Max(3, f * h);
            var r = new Rect(x, (h - bh) / 2, 3, bh);
            ctx.DrawRectangle(brush, null, new RoundedRect(r, 1.5));
            x += 5.5;
        }
    }
}

/// <summary>Ikon baterai kecil yang digambar sendiri.</summary>
public sealed class BatteryGlyph : Control
{
    public static readonly StyledProperty<int> PercentProperty =
        AvaloniaProperty.Register<BatteryGlyph, int>(nameof(Percent), 100);
    public static readonly StyledProperty<bool> ChargingProperty =
        AvaloniaProperty.Register<BatteryGlyph, bool>(nameof(Charging));
    public static readonly StyledProperty<double> ScaleProperty =
        AvaloniaProperty.Register<BatteryGlyph, double>(nameof(Scale), 1.0);

    public int Percent { get => GetValue(PercentProperty); set => SetValue(PercentProperty, value); }
    public bool Charging { get => GetValue(ChargingProperty); set => SetValue(ChargingProperty, value); }
    public double Scale { get => GetValue(ScaleProperty); set => SetValue(ScaleProperty, value); }

    static BatteryGlyph()
    {
        AffectsMeasure<BatteryGlyph>(ScaleProperty);
        AffectsRender<BatteryGlyph>(PercentProperty, ChargingProperty, ScaleProperty);
    }

    public static readonly Color Green = Color.FromRgb(74, 222, 128);
    public static readonly Color Red = Color.FromRgb(255, 92, 92);
    public static readonly Color Amber = Color.FromRgb(251, 191, 36);
    /// <summary>Batas baterai lemah (dari Pengaturan) dan apakah ikonnya berwarna.</summary>
    public static int LowAt = 20;
    public static bool Colored = true;

    protected override Size MeasureOverride(Size availableSize) => new(27 * Scale, 13 * Scale);

    public override void Render(DrawingContext ctx)
    {
        double s = Scale;
        var outline = new Pen(new SolidColorBrush(Color.FromArgb(150, 255, 255, 255)), 1.2 * s);
        var body = new Rect(0.6 * s, 0.6 * s, 23.4 * s, 11.8 * s);
        ctx.DrawRectangle(null, outline, new RoundedRect(body, 3.4 * s));
        ctx.DrawRectangle(new SolidColorBrush(Color.FromArgb(150, 255, 255, 255)), null,
            new RoundedRect(new Rect(25 * s, 4.2 * s, 1.8 * s, 4.6 * s), 0.9 * s));

        int p = Math.Clamp(Percent, 0, 100);
        var color = !Colored ? Colors.White : Charging ? Green : p <= LowAt ? Red : p <= LowAt + 10 ? Amber : Colors.White;
        double fw = Math.Max(1.5 * s, (body.Width - 3.2 * s) * p / 100.0);
        ctx.DrawRectangle(new SolidColorBrush(color), null,
            new RoundedRect(new Rect(body.X + 1.6 * s, body.Y + 1.6 * s, fw, body.Height - 3.2 * s), 2 * s));

        if (Charging)
        {
            // Petir kecil di tengah.
            var g = StreamGeometry.Parse("M13,1 L7,7 H11 L10,12 L16,5.5 H12 Z");
            using (ctx.PushTransform(Matrix.CreateScale(s, s)))
            {
                ctx.DrawGeometry(Brushes.White, new Pen(Brushes.Black, 0.8), g);
            }
        }
    }
}

/// <summary>Gerakan seperti pegas: sedikit melewati target, lalu kembali.</summary>
public sealed class SpringEasing : Avalonia.Animation.Easings.Easing
{
    public override double Ease(double t)
    {
        if (t >= 1) return 1;
        return 1 - Math.Exp(-8.5 * t) * Math.Cos(10.5 * t);
    }
}

/// <summary>Pegas yang lebih tenang untuk tombol: memantul tipis sekali, lalu diam.</summary>
public sealed class SoftSpringEasing : Avalonia.Animation.Easings.Easing
{
    public override double Ease(double t)
    {
        if (t >= 1) return 1;
        return 1 - Math.Exp(-7.5 * t) * Math.Cos(7.2 * t);
    }
}

/// <summary>
/// Latar pulau yang digambar sendiri. Ukuran dan sudutnya diubah tiap bingkai tanpa menyusun
/// ulang tata letak, jadi gerakannya ringan.
/// </summary>
public sealed class PillSurface : Control, Avalonia.Rendering.ICustomHitTest
{
    private Rect _rect;
    private double _radius;
    private static readonly IBrush Black = Brushes.Black;
    private static readonly IPen Edge = new ImmutablePen(new ImmutableSolidColorBrush(Color.FromArgb(0x16, 255, 255, 255)), 1);
    private static readonly IPen StrongEdge = new ImmutablePen(new ImmutableSolidColorBrush(Color.FromArgb(0x70, 255, 255, 255)), 1.4);
    /// <summary>Garis tepi lebih terang (Pengaturan, Tampilan: tepi kontras tinggi).</summary>
    public static bool HighContrast;
    private IBrush _fill = Black;
    private IPen? _accentEdge;

    /// <summary>Warna-warna pulau yang bisa dipilih di Pengaturan.</summary>
    public static Color FillFor(string? name) => name switch
    {
        "graphite" => Color.FromRgb(0x1D, 0x1D, 0x21),
        "midnight" => Color.FromRgb(0x0B, 0x16, 0x33),
        "plum" => Color.FromRgb(0x1F, 0x10, 0x36),
        "forest" => Color.FromRgb(0x0B, 0x24, 0x1A),
        "wine" => Color.FromRgb(0x2E, 0x0E, 0x16),
        _ => Colors.Black,
    };

    /// <summary>Warna isi pulau, dan garis tepi berwarna (null = tanpa garis berwarna).</summary>
    /// <summary>Gaya pulau (5.0): none, neon, pastel, mono, dusk, ocean.</summary>
    public static string Theme = "none";
    /// <summary>Bayangan lembut di bawah pulau (5.0).</summary>
    public static bool Shadow = true;
    /// <summary>Sudut lembut: pulau besar sedikit lebih kotak (5.0).</summary>
    public static bool SoftCorners;
    private IPen? _themeEdge;

    /// <summary>Dua warna gelap untuk isi pulau dan warna garis tepinya, per gaya.</summary>
    public static (Color a, Color b, Color edge)? ThemeColors(string? theme) => theme switch
    {
        // ---- 6.0 ----
        "glass" => (Color.FromRgb(0x24, 0x26, 0x2E), Color.FromRgb(0x08, 0x09, 0x0D), Color.FromRgb(0xFF, 0xFF, 0xFF)),
        "minimal" => (Colors.Black, Colors.Black, Colors.Black),
        "amoled" => (Colors.Black, Colors.Black, Colors.Black),
        "cyberpunk" => (Color.FromRgb(0x0B, 0x08, 0x14), Color.FromRgb(0x1C, 0x06, 0x1E), Color.FromRgb(0xFC, 0xEE, 0x0A)),
        "custom" => (Custom.a, Custom.b, Custom.edge),
        "neon" => (Color.FromRgb(0x05, 0x05, 0x0A), Color.FromRgb(0x10, 0x06, 0x1E), Color.FromRgb(0x5E, 0xE7, 0xFF)),
        "pastel" => (Color.FromRgb(0x24, 0x1F, 0x30), Color.FromRgb(0x1C, 0x26, 0x2C), Color.FromRgb(0xF5, 0xC2, 0xE7)),
        "mono" => (Color.FromRgb(0x00, 0x00, 0x00), Color.FromRgb(0x00, 0x00, 0x00), Color.FromRgb(0xE5, 0xE5, 0xE5)),
        "dusk" => (Color.FromRgb(0x1E, 0x0F, 0x2E), Color.FromRgb(0x33, 0x16, 0x12), Color.FromRgb(0xFB, 0xA9, 0x74)),
        "ocean" => (Color.FromRgb(0x06, 0x14, 0x2A), Color.FromRgb(0x04, 0x26, 0x2A), Color.FromRgb(0x67, 0xE8, 0xF9)),
        _ => null,
    };

    /// <summary>Warna gaya kustom (6.0): isi atas, isi bawah, tepi.</summary>
    public static (Color a, Color b, Color edge) Custom = (Color.FromRgb(0x14, 0x10, 0x24), Color.FromRgb(0x06, 0x14, 0x1C), Color.FromRgb(0x8B, 0x5C, 0xF6));
    /// <summary>Kekuatan isi pulau, 0,6 sampai 1 (6.0). Di bawah 1, desktop terlihat samar di balik pulau.</summary>
    public static double FillOpacity = 1;
    /// <summary>Kilau kaca di bagian atas pulau (6.0).</summary>
    public static bool Sheen;
    private IPen? _glowEdge;
    private static readonly IBrush SheenBrush = new LinearGradientBrush
    {
        StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative), EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
        GradientStops = { new GradientStop(Color.FromArgb(0x2A, 255, 255, 255), 0), new GradientStop(Color.FromArgb(0x0A, 255, 255, 255), 0.42), new GradientStop(Color.FromArgb(0, 255, 255, 255), 0.62) },
    }.ToImmutable();
    private static readonly IPen SheenLine = new ImmutablePen(new LinearGradientBrush
    {
        StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative), EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
        GradientStops = { new GradientStop(Color.FromArgb(0x55, 255, 255, 255), 0), new GradientStop(Color.FromArgb(0x08, 255, 255, 255), 0.5), new GradientStop(Color.FromArgb(0x18, 255, 255, 255), 1) },
    }.ToImmutable(), 1);

    private string _theme = "none";
    private bool NoEdgeTheme => _theme is "minimal" or "amoled";
    private bool ThemeHasGlow => _theme is "neon" or "cyberpunk";

    /// <summary>Gaya pulau ini; tanpa nilai memakai gaya yang sedang dipakai (untuk pratinjau gaya di Pengaturan).</summary>
    public void SetLook(Color fill, Color? edge, string? theme = null)
    {
        string Theme = theme ?? PillSurface.Theme;
        _theme = Theme;
        var tc = ThemeColors(Theme);
        byte edgeA = Theme switch { "mono" => 0x80, "glass" => 0x30, "custom" => 0xC0, _ => 0xB0 };
        _themeEdge = tc is { } t && !NoEdgeTheme ? new ImmutablePen(Theme == "cyberpunk"
                ? new LinearGradientBrush
                {
                    StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative), EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
                    GradientStops = { new GradientStop(Color.FromRgb(0xFC, 0xEE, 0x0A), 0), new GradientStop(Color.FromRgb(0xFF, 0x2A, 0x6D), 0.6), new GradientStop(Color.FromRgb(0x05, 0xD9, 0xE8), 1) },
                }.ToImmutable()
                : new ImmutableSolidColorBrush(Color.FromArgb(edgeA, t.edge.R, t.edge.G, t.edge.B)), Theme == "glass" ? 1 : 1.3) : null;
        _glowEdge = tc is { } tg && ThemeHasGlow ? new ImmutablePen(new ImmutableSolidColorBrush(Color.FromArgb(0x40, Theme == "cyberpunk" ? (byte)0xFF : tg.edge.R, Theme == "cyberpunk" ? (byte)0x2A : tg.edge.G, Theme == "cyberpunk" ? (byte)0x6D : tg.edge.B)), 4) : null;
        byte al = (byte)Math.Round(255 * Math.Clamp(FillOpacity, 0.5, 1));
        if (Theme == "glass" && FillOpacity >= 0.999) al = 0xE6;
        if (Theme == "amoled") al = 255;
        Color A(Color c) => Color.FromArgb(al, c.R, c.G, c.B);
        _fill = tc is { } th
            ? new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative), EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
                GradientStops = { new GradientStop(A(th.a), 0), new GradientStop(A(th.b), 1) },
            }.ToImmutable()
            : fill == Colors.Black && al == 255 ? Black : new ImmutableSolidColorBrush(A(fill));
        _accentEdge = edge is { } e
            ? new ImmutablePen(new ImmutableSolidColorBrush(Color.FromArgb(0xD8, (byte)((e.R * 4 + 255) / 5), (byte)((e.G * 4 + 255) / 5), (byte)((e.B * 4 + 255) / 5))), 1.7)
            : null;
        InvalidateVisual();
    }

    public Rect PillRect => _rect;
    public double Radius => _radius;

    public void SetShape(Rect rect, double radius)
    {
        if (rect == _rect && radius == _radius) return;
        _rect = rect;
        _radius = radius;
        InvalidateVisual();
    }

    private double _glow = -1;
    private Color _glowColor = Color.FromRgb(74, 222, 128);

    /// <summary>
    /// Kilau cahaya yang berputar di tepi pulau (misalnya saat pengisi daya dicolok).
    /// 0..1 = kemajuan kilau, di bawah 0 = mati.
    /// </summary>
    /// <summary>Kekuatan kilau dari Pengaturan: lembut, normal, atau terang.</summary>
    public static double GlowScale = 1.0;

    public void SetGlow(double progress, Color color)
    {
        if (progress == _glow && color == _glowColor) return;
        _glow = progress;
        _glowColor = color;
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        if (_rect.Width <= 0 || _rect.Height <= 0) return;
        var rr = new RoundedRect(_rect, _radius);
        // Garis tipis saat menyingkir selalu hitam, supaya tidak mencolok.
        bool thin = _rect.Height <= 10;
        if (Shadow && !thin && _theme != "amoled")
            context.DrawRectangle(null, null, rr, new BoxShadows(new BoxShadow { OffsetY = 6, Blur = 18, Spread = -4, Color = Color.FromArgb(120, 0, 0, 0) }));
        // Neon dan cyberpunk: pendar tipis di luar tepi.
        if (_glowEdge != null && !thin)
            context.DrawRectangle(null, _glowEdge, new RoundedRect(_rect.Inflate(1.2), _radius + 1.2));
        context.DrawRectangle(thin ? Black : _fill, null, rr);
        if (!thin && (Sheen || _theme == "glass") && _rect.Height > 14)
        {
            // Kilau kaca: pantulan cahaya di bagian atas, dipotong mengikuti bentuk pulau.
            using (context.PushClip(rr))
            using (context.PushTransform(Matrix.CreateTranslation(0, 0)))
                context.DrawRectangle(SheenBrush, null, new Rect(_rect.X, _rect.Y, _rect.Width, Math.Min(_rect.Height, 46)));
            context.DrawRectangle(null, SheenLine, new RoundedRect(_rect.Deflate(0.5), Math.Max(0, _radius - 0.5)));
        }
        if (!thin && !(NoEdgeTheme && _accentEdge == null))
            context.DrawRectangle(null, _accentEdge ?? _themeEdge ?? (HighContrast ? StrongEdge : Edge), new RoundedRect(_rect.Deflate(_accentEdge != null ? 0.9 : 0.6), Math.Max(0, _radius - (_accentEdge != null ? 0.9 : 0.6))));
        if (_glow >= 0 && _glow <= 1 && _rect.Height > 10) DrawGlow(context);
        if (_bubble.Width > 1 && !thin)
        {
            var br = new RoundedRect(_bubble, _bubble.Width / 2);
            if (Shadow)
                context.DrawRectangle(null, null, br, new BoxShadows(new BoxShadow { OffsetY = 4, Blur = 12, Spread = -3, Color = Color.FromArgb(110, 0, 0, 0) }));
            context.DrawRectangle(_fill, null, br);
            context.DrawRectangle(null, _themeEdge ?? (HighContrast ? StrongEdge : Edge), new RoundedRect(_bubble.Deflate(0.6), _bubble.Width / 2 - 0.6));
        }
    }

    private void DrawGlow(DrawingContext context)
    {
        double p = _glow;
        // Muncul cepat, lalu memudar pelan.
        double fade = p < 0.15 ? p / 0.15 : 1 - Math.Pow((p - 0.15) / 0.85, 1.6);
        fade = Math.Clamp(fade, 0, 1);
        var c = _glowColor;
        Color A(double a) => Color.FromArgb((byte)Math.Round(255 * Math.Clamp(a * fade * GlowScale, 0, 1)), c.R, c.G, c.B);
        // Dua kilau berlawanan yang berputar mengelilingi pulau.
        var brush = new ConicGradientBrush
        {
            Center = new RelativePoint(_rect.Center, RelativeUnit.Absolute),
            Angle = -90 + EaseOut(p) * 420,
            GradientStops =
            {
                new GradientStop(A(0), 0), new GradientStop(A(1), 0.14), new GradientStop(A(0), 0.3),
                new GradientStop(A(0), 0.5), new GradientStop(A(0.85), 0.64), new GradientStop(A(0), 0.8),
                new GradientStop(A(0), 1),
            },
        };
        var inner = _rect.Deflate(1.1);
        // Cahaya lembut yang melebar ke dalam, lalu garis terang di atasnya.
        // Lebar cahaya mengikuti tinggi pulau, supaya pulau kecil tidak tertutup cahaya.
        double wide = Math.Min(10, _rect.Height * 0.14), mid = Math.Min(5, _rect.Height * 0.09);
        using (context.PushOpacity(0.28))
            context.DrawRectangle(null, new Pen(brush, wide), new RoundedRect(_rect.Deflate(wide / 2), Math.Max(0, _radius - wide / 2)));
        using (context.PushOpacity(0.5))
            context.DrawRectangle(null, new Pen(brush, mid), new RoundedRect(_rect.Deflate(mid / 2), Math.Max(0, _radius - mid / 2)));
        context.DrawRectangle(null, new Pen(brush, 2.4), new RoundedRect(inner, Math.Max(0, _radius - 1.1)));
        // Garis tepi tipis yang ikut menyala, supaya bentuk pulau terlihat jelas.
        var soft = new Pen(new SolidColorBrush(A(0.22)), 1);
        context.DrawRectangle(null, soft, new RoundedRect(_rect.Deflate(0.5), Math.Max(0, _radius - 0.5)));
    }

    private static double EaseOut(double t) => 1 - Math.Pow(1 - Math.Clamp(t, 0, 1), 2.2);

    public bool HitTest(Point point) => _rect.Contains(point) || _bubble.Contains(point);

    // ---- Byte 6.0: gelembung aktivitas kedua ----
    private Rect _bubble;
    public Rect BubbleRect => _bubble;
    public void SetBubble(Rect r) { if (r == _bubble) return; _bubble = r; InvalidateVisual(); }
}

/// <summary>Isi gelembung aktivitas: ikon dan cincin kemajuan. Latarnya digambar oleh PillSurface.</summary>
public sealed class BubbleView : Control, Avalonia.Rendering.ICustomHitTest
{
    private Rect _area;
    public Rect Area { get => _area; set { if (value == _area) return; _area = value; InvalidateVisual(); } }
    private Geometry? _icon;
    private string? _iconData;
    private bool _iconFill;
    private Color _tint = Colors.White;
    private double _progress = -1;
    private string? _badge;
    private string? _lastSet;

    public void Set(string iconData, bool fill, Color tint, double progress, string? badge)
    {
        if (iconData != _iconData) { _iconData = iconData; _icon = StreamGeometry.Parse(iconData); }
        // Cincin hanya digambar ulang kalau berubah cukup jauh (hemat CPU).
        if (fill == _iconFill && tint == _tint && badge == _badge && Math.Abs(progress - _progress) < 0.004 && iconData == _lastSet) return;
        _lastSet = iconData;
        _iconFill = fill; _tint = tint; _progress = progress; _badge = badge;
        InvalidateVisual();
    }

    public bool HitTest(Point p) => _area.Width > 4 && _area.Contains(p);

    public override void Render(DrawingContext ctx)
    {
        if (_area.Width < 6 || _icon == null) return;
        double k = _area.Width / 34.0;
        var c = _area.Center;
        var tint = new ImmutableSolidColorBrush(_tint);
        if (_progress >= 0)
        {
            double rr = 14.2 * k;
            ctx.DrawEllipse(null, new ImmutablePen(new ImmutableSolidColorBrush(Color.FromArgb(50, _tint.R, _tint.G, _tint.B)), 2.6 * k), c, rr, rr);
            double p = Math.Clamp(_progress, 0, 1);
            if (p > 0.001)
            {
                var g = new StreamGeometry();
                using (var gc = g.Open())
                {
                    double a0 = -Math.PI / 2, a1 = a0 + p * Math.PI * 2 * 0.9999;
                    gc.BeginFigure(new Point(c.X + rr * Math.Cos(a0), c.Y + rr * Math.Sin(a0)), false);
                    gc.ArcTo(new Point(c.X + rr * Math.Cos(a1), c.Y + rr * Math.Sin(a1)), new Size(rr, rr), 0, p > 0.5, SweepDirection.Clockwise);
                }
                ctx.DrawGeometry(null, new ImmutablePen(tint, 2.6 * k, lineCap: PenLineCap.Round), g);
            }
        }
        double s = (_progress >= 0 ? 13 : 16) * k;
        var b = _icon.Bounds;
        if (b.Width > 0 && b.Height > 0)
        {
            double sc = s / Math.Max(b.Width, b.Height);
            using (ctx.PushTransform(Matrix.CreateTranslation(-b.Center.X, -b.Center.Y) * Matrix.CreateScale(sc, sc) * Matrix.CreateTranslation(c.X, c.Y)))
            {
                if (_iconFill) ctx.DrawGeometry(tint, null, _icon);
                else ctx.DrawGeometry(null, new ImmutablePen(tint, 2.2 / sc * k, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round), _icon);
            }
        }
        if (_badge != null)
        {
            var ft = new FormattedText(_badge, System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(FontFamily.Default, FontStyle.Normal, FontWeight.Bold), 9 * k, Brushes.White);
            var br = new Rect(_area.Right - ft.Width - 5 * k, _area.Top, ft.Width + 7 * k, 13 * k);
            ctx.DrawRectangle(new ImmutableSolidColorBrush(Color.FromRgb(239, 68, 68)), null, new RoundedRect(br, 6.5 * k));
            ctx.DrawText(ft, new Point(br.X + 3.5 * k, br.Y + (br.Height - ft.Height) / 2));
        }
    }
}

/// <summary>Batang kemajuan yang digambar sendiri (tanpa menyusun ulang tata letak saat berubah).</summary>
public sealed class FillBar : Control, Avalonia.Rendering.ICustomHitTest
{
    public bool HitTest(Point point) => new Rect(Bounds.Size).Contains(point);

    private double _value;
    private IBrush _fill = Brushes.White;
    private static readonly IBrush Track = new ImmutableSolidColorBrush(Color.FromArgb(0x33, 255, 255, 255));

    public double BarHeight { get; set; } = 6;

    public double Value
    {
        get => _value;
        set { value = Math.Clamp(double.IsNaN(value) ? 0 : value, 0, 1); if (Math.Abs(value - _value) < 0.0002) return; _value = value; InvalidateVisual(); }
    }

    public IBrush FillBrush
    {
        get => _fill;
        set { if (ReferenceEquals(value, _fill)) return; _fill = value; InvalidateVisual(); }
    }

    protected override Size MeasureOverride(Size availableSize) => new(0, BarHeight);

    public override void Render(DrawingContext context)
    {
        double w = Bounds.Width, h = BarHeight;
        if (w <= 0) return;
        var track = new Rect(0, (Bounds.Height - h) / 2, w, h);
        var rr = new RoundedRect(track, h / 2);
        context.DrawRectangle(Track, null, rr);
        if (_value <= 0) return;
        using (context.PushClip(rr))
        {
            double fw = _value * w;
            context.DrawRectangle(_fill, null, new RoundedRect(new Rect(-h, track.Y, fw + h, h), h / 2));
        }
    }
}

/// <summary>Ikon cuaca kecil berwarna (matahari, bulan, awan, hujan, salju, petir, kabut).</summary>
public sealed class WeatherIcon : Control
{
    public static readonly StyledProperty<Services.WeatherKind> KindProperty =
        AvaloniaProperty.Register<WeatherIcon, Services.WeatherKind>(nameof(Kind));
    public static readonly StyledProperty<bool> IsDayProperty =
        AvaloniaProperty.Register<WeatherIcon, bool>(nameof(IsDay), true);
    public static readonly StyledProperty<double> SizeProperty =
        AvaloniaProperty.Register<WeatherIcon, double>(nameof(Size), 16);

    public Services.WeatherKind Kind { get => GetValue(KindProperty); set => SetValue(KindProperty, value); }
    public bool IsDay { get => GetValue(IsDayProperty); set => SetValue(IsDayProperty, value); }
    public double Size { get => GetValue(SizeProperty); set => SetValue(SizeProperty, value); }

    static WeatherIcon()
    {
        AffectsMeasure<WeatherIcon>(SizeProperty);
        AffectsRender<WeatherIcon>(KindProperty, IsDayProperty, SizeProperty);
    }

    private static readonly IBrush Sun = new ImmutableSolidColorBrush(Color.FromRgb(255, 204, 64));
    private static readonly IBrush Moon = new ImmutableSolidColorBrush(Color.FromRgb(199, 210, 254));
    private static readonly IBrush CloudFill = new ImmutableSolidColorBrush(Color.FromRgb(226, 232, 240));
    private static readonly IBrush CloudDark = new ImmutableSolidColorBrush(Color.FromRgb(148, 163, 184));
    private static readonly IBrush Drop = new ImmutableSolidColorBrush(Color.FromRgb(100, 210, 255));
    private static readonly IBrush Bolt = new ImmutableSolidColorBrush(Color.FromRgb(255, 214, 10));

    private static readonly Geometry CloudGeo = StreamGeometry.Parse(
        "M7,19 A4.5,4.5 0 0 1 6.6,10.02 A6,6 0 0 1 18.2,9.2 A4.9,4.9 0 0 1 18,19 Z");
    private static readonly Geometry SmallCloudGeo = StreamGeometry.Parse(
        "M8.5,20 A3.6,3.6 0 0 1 8.2,12.8 A4.8,4.8 0 0 1 17.5,12.2 A3.9,3.9 0 0 1 17.4,20 Z");
    private static readonly Geometry MoonGeo = StreamGeometry.Parse(
        "M12.5,3 A8.5,8.5 0 1 0 21,13 A6.6,6.6 0 0 1 12.5,3 Z");
    private static readonly Geometry BoltGeo = StreamGeometry.Parse("M13,14 L9.5,19.5 H12 L10.5,23.5 L15.5,17.5 H13 L14.5,14 Z");

    protected override Size MeasureOverride(Size availableSize) => new(Size, Size);

    public override void Render(DrawingContext ctx)
    {
        double s = Size / 24.0;
        using var _ = ctx.PushTransform(Matrix.CreateScale(s, s));
        var k = Kind;
        bool day = IsDay;
        void SunAt(double cx, double cy, double r, bool rays)
        {
            if (!day) { using (ctx.PushTransform(Matrix.CreateTranslation(cx - 12, cy - 12))) ctx.DrawGeometry(Moon, null, MoonGeo); return; }
            ctx.DrawEllipse(Sun, null, new Point(cx, cy), r, r);
            if (!rays) return;
            var pen = new Pen(Sun, 2, lineCap: PenLineCap.Round);
            for (int i = 0; i < 8; i++)
            {
                double a = i * Math.PI / 4;
                ctx.DrawLine(pen, new Point(cx + Math.Cos(a) * (r + 2.6), cy + Math.Sin(a) * (r + 2.6)),
                                  new Point(cx + Math.Cos(a) * (r + 4.6), cy + Math.Sin(a) * (r + 4.6)));
            }
        }
        switch (k)
        {
            case Services.WeatherKind.Clear:
                SunAt(12, 12, 5, true);
                break;
            case Services.WeatherKind.PartCloud:
                using (ctx.PushTransform(Matrix.CreateScale(0.7, 0.7) * Matrix.CreateTranslation(1, 0))) SunAt(12, 12, 5, true);
                ctx.DrawGeometry(CloudFill, null, SmallCloudGeo);
                break;
            case Services.WeatherKind.Cloud:
                using (ctx.PushTransform(Matrix.CreateTranslation(0, -1))) ctx.DrawGeometry(CloudFill, null, CloudGeo);
                break;
            case Services.WeatherKind.Fog:
            {
                using (ctx.PushTransform(Matrix.CreateScale(0.85, 0.85) * Matrix.CreateTranslation(1.8, -2.5))) ctx.DrawGeometry(CloudDark, null, CloudGeo);
                var pen = new Pen(CloudFill, 2, lineCap: PenLineCap.Round);
                ctx.DrawLine(pen, new Point(4, 17), new Point(20, 17));
                ctx.DrawLine(pen, new Point(6.5, 21), new Point(17.5, 21));
                break;
            }
            default:
            {
                // Awan di atas, lalu hujan, salju, atau petir di bawahnya.
                using (ctx.PushTransform(Matrix.CreateScale(0.92, 0.92) * Matrix.CreateTranslation(1, -4.5)))
                    ctx.DrawGeometry(k == Services.WeatherKind.Storm ? CloudDark : CloudFill, null, CloudGeo);
                if (k == Services.WeatherKind.Storm) { ctx.DrawGeometry(Bolt, null, BoltGeo); break; }
                if (k == Services.WeatherKind.Snow)
                {
                    foreach (var (x, y) in new[] { (7.5, 18.5), (12.0, 21.5), (16.5, 18.5) }) ctx.DrawEllipse(Brushes.White, null, new Point(x, y), 1.5, 1.5);
                    break;
                }
                var dp = new Pen(Drop, k == Services.WeatherKind.Drizzle ? 1.6 : 2, lineCap: PenLineCap.Round);
                var xs = k == Services.WeatherKind.Drizzle ? new[] { 8.5, 15.0 } : new[] { 7.0, 12.0, 17.0 };
                foreach (var x in xs) ctx.DrawLine(dp, new Point(x + 0.8, 16.5), new Point(x - 0.8, 21.5));
                break;
            }
        }
    }
}

/// <summary>Tiga batang kecil oranye yang naik turun mengikuti suara mikrofon saat dipakai.</summary>
public sealed class MicLevelBars : Control
{
    /// <summary>Sumber tingkat suara mikrofon (0..1, atau -1 kalau tidak diketahui).</summary>
    public static Func<double>? LevelSource { get; set; }
    private static readonly IBrush Fill = new ImmutableSolidColorBrush(Color.FromRgb(0xFF, 0x9F, 0x0A));
    private readonly double[] _h = { 2.5, 2.5, 2.5 };
    private readonly System.Diagnostics.Stopwatch _clock = System.Diagnostics.Stopwatch.StartNew();
    private DispatcherTimer? _timer;

    protected override Size MeasureOverride(Size availableSize) => new(11, 12);

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (!EqBars.AnimationsEnabled) return;
        _timer = new DispatcherTimer(TimeSpan.FromMilliseconds(33), DispatcherPriority.Background, (_, _) => Tick());
        _timer.Start();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _timer?.Stop();
        _timer = null;
    }

    private void Tick()
    {
        if (_timer == null) return;
        bool vis = IsEffectivelyVisible;
        var iv = TimeSpan.FromMilliseconds(vis ? 33 : 300);
        if (_timer.Interval != iv) _timer.Interval = iv;
        if (!vis) return;
        Services.AudioMeter.WantMic();
        Step(LevelSource?.Invoke() ?? -1);
    }

    /// <summary>Hitung tinggi batang untuk tingkat suara ini (juga dipakai pratinjau).</summary>
    public void Step(double level)
    {
        double t = _clock.Elapsed.TotalSeconds;
        if (level < 0) level = 0;
        double[] shape = { 0.7 + 0.3 * Math.Sin(t * 9.1), 1, 0.65 + 0.35 * Math.Sin(t * 7.3 + 1.3) };
        bool changed = false;
        for (int i = 0; i < 3; i++)
        {
            double target = 2.5 + 9.5 * Math.Clamp(level, 0, 1) * shape[i];
            double nh = _h[i] + (target - _h[i]) * (target > _h[i] ? 0.6 : 0.25);
            if (Math.Abs(nh - _h[i]) > 0.05) { _h[i] = nh; changed = true; }
        }
        if (changed) InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        for (int i = 0; i < 3; i++)
        {
            double h = Math.Clamp(_h[i], 2.5, 12);
            var r = new Rect(i * 4, (12 - h) / 2, 2.6, h);
            context.DrawRectangle(Fill, null, new RoundedRect(r, 1.3));
        }
    }
}

/// <summary>
/// Teks yang angkanya bergulir saat berubah, seperti jam di ponsel: bagian yang sama tetap diam,
/// bagian yang berubah naik keluar dan yang baru naik masuk.
/// </summary>
public sealed class RollingText : Control
{
    public static readonly StyledProperty<string?> TextProperty =
        AvaloniaProperty.Register<RollingText, string?>(nameof(Text));
    public static readonly StyledProperty<double> FontSizeProperty =
        Avalonia.Controls.Documents.TextElement.FontSizeProperty.AddOwner<RollingText>();
    public static readonly StyledProperty<FontWeight> FontWeightProperty =
        Avalonia.Controls.Documents.TextElement.FontWeightProperty.AddOwner<RollingText>();
    public static readonly StyledProperty<FontFamily> FontFamilyProperty =
        Avalonia.Controls.Documents.TextElement.FontFamilyProperty.AddOwner<RollingText>();
    public static readonly StyledProperty<IBrush?> ForegroundProperty =
        Avalonia.Controls.Documents.TextElement.ForegroundProperty.AddOwner<RollingText>();
    public static readonly StyledProperty<double> LetterSpacingProperty =
        AvaloniaProperty.Register<RollingText, double>(nameof(LetterSpacing));

    /// <summary>Matikan semua guliran (misalnya saat animasi Windows dimatikan).</summary>
    public static bool Enabled { get; set; } = true;

    static RollingText()
    {
        AffectsMeasure<RollingText>(TextProperty, FontSizeProperty, FontWeightProperty, FontFamilyProperty, LetterSpacingProperty);
        AffectsRender<RollingText>(ForegroundProperty);
    }

    public string? Text { get => GetValue(TextProperty); set => SetValue(TextProperty, value); }
    public double FontSize { get => GetValue(FontSizeProperty); set => SetValue(FontSizeProperty, value); }
    public FontWeight FontWeight { get => GetValue(FontWeightProperty); set => SetValue(FontWeightProperty, value); }
    public FontFamily FontFamily { get => GetValue(FontFamilyProperty); set => SetValue(FontFamilyProperty, value); }
    public IBrush? Foreground { get => GetValue(ForegroundProperty); set => SetValue(ForegroundProperty, value); }
    public double LetterSpacing { get => GetValue(LetterSpacingProperty); set => SetValue(LetterSpacingProperty, value); }

    private string _old = "";
    private int _common;
    private double _p = 1;
    private DateTime _changedAt = DateTime.MinValue;
    private TimeSpan _lastT = TimeSpan.Zero;
    private bool _running;
    private const double Duration = 0.46;

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property != TextProperty) return;
        var oldS = change.GetOldValue<string?>() ?? "";
        var newS = change.GetNewValue<string?>() ?? "";
        var now = DateTime.Now;
        // Berubah terlalu cepat (misalnya stopwatch), panjangnya beda jauh, atau belum tampil: langsung ganti.
        bool quick = (now - _changedAt).TotalSeconds < 0.7;
        _changedAt = now;
        if (!Enabled || quick || oldS.Length == 0 || newS.Length == 0 || Math.Abs(oldS.Length - newS.Length) > 1 || !IsEffectivelyVisible || VisualRoot == null)
        {
            _p = 1;
            return;
        }
        int c = 0;
        while (c < oldS.Length && c < newS.Length && oldS[c] == newS[c]) c++;
        if (c == oldS.Length && c == newS.Length) return;
        // Pemisah seperti ":" dan "." ikut diam kalau letaknya sama.
        _old = oldS;
        _common = c;
        _p = 0;
        _lastT = TimeSpan.Zero;
        if (!_running)
        {
            _running = true;
            TopLevel.GetTopLevel(this)?.RequestAnimationFrame(Frame);
        }
    }

    private void Frame(TimeSpan t)
    {
        double dt = _lastT == TimeSpan.Zero ? 1.0 / 60 : Math.Clamp((t - _lastT).TotalSeconds, 0.001, 0.05);
        _lastT = t;
        _p = Math.Min(1, _p + dt / Duration);
        InvalidateVisual();
        if (_p < 1) TopLevel.GetTopLevel(this)?.RequestAnimationFrame(Frame);
        else _running = false;
    }

    private Avalonia.Media.TextFormatting.TextLayout Layout(string s) =>
        new(s, new Typeface(FontFamily, FontStyle.Normal, FontWeight), Tnum, FontSize, Foreground ?? Brushes.White,
            letterSpacing: LetterSpacing);

    // Angka selebar sama, supaya jam dan persen tidak bergeser saat angkanya berganti.
    private static readonly FontFeatureCollection Tnum = new() { FontFeature.Parse("tnum") };

    protected override Size MeasureOverride(Size availableSize)
    {
        var l = Layout(Text ?? "");
        return new Size(Math.Ceiling(l.WidthIncludingTrailingWhitespace), Math.Ceiling(l.Height));
    }

    public override void Render(DrawingContext ctx)
    {
        var text = Text ?? "";
        if (text.Length == 0) return;
        if (_p >= 1)
        {
            Layout(text).Draw(ctx, new Point(0, 0));
            return;
        }
        double h = Bounds.Height;
        string prefix = text[.._common];
        double px = prefix.Length > 0 ? Layout(prefix).WidthIncludingTrailingWhitespace : 0;
        if (prefix.Length > 0) Layout(prefix).Draw(ctx, new Point(0, 0));
        // Gerak keluar cepat, masuk dengan sedikit memantul.
        double pOut = Math.Clamp(_p / 0.7, 0, 1);
        double eOut = 1 - Math.Pow(1 - pOut, 3);
        double pIn = Math.Clamp((_p - 0.08) / 0.92, 0, 1);
        double eIn = pIn >= 1 ? 1 : 1 - Math.Exp(-7 * pIn) * Math.Cos(8.5 * pIn);
        double dist = h * 0.62;
        using (ctx.PushClip(new Rect(px - 2, -h * 0.15, Bounds.Width + 40, h * 1.3)))
        {
            string oldSuffix = _old.Length > _common ? _old[_common..] : "";
            if (oldSuffix.Length > 0 && eOut < 1)
                using (ctx.PushOpacity(1 - eOut))
                    Layout(oldSuffix).Draw(ctx, new Point(px, -eOut * dist));
            string newSuffix = text[_common..];
            if (newSuffix.Length > 0)
                using (ctx.PushOpacity(Math.Clamp(pIn * 1.6, 0, 1)))
                    Layout(newSuffix).Draw(ctx, new Point(px, (1 - eIn) * dist));
        }
    }
}
