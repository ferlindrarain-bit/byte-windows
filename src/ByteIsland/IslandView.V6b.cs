using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using ByteIsland.Services;

namespace ByteIsland;

/// <summary>Garis kecil riwayat angka (pemantau sistem 6.0).</summary>
public sealed class Sparkline : Control
{
    private double[] _v = Array.Empty<double>();
    private double _max = 100;
    private Color _c = Colors.White;
    public void Set(IEnumerable<double> values, double max, Color c) { _v = values.ToArray(); _max = Math.Max(0.0001, max); _c = c; InvalidateVisual(); }

    public override void Render(DrawingContext ctx)
    {
        var b = Bounds;
        if (_v.Length < 2 || b.Width < 4) return;
        const int slots = 60;
        double step = b.Width / (slots - 1), h = b.Height - 2;
        int start = slots - _v.Length;
        var line = new StreamGeometry();
        var area = new StreamGeometry();
        Point P(int i) => new((start + i) * step, 1 + h - Math.Clamp(_v[i] / _max, 0, 1) * h);
        using (var g = line.Open())
        {
            g.BeginFigure(P(0), false);
            for (int i = 1; i < _v.Length; i++) g.LineTo(P(i));
        }
        using (var g = area.Open())
        {
            g.BeginFigure(new Point(start * step, b.Height), true);
            for (int i = 0; i < _v.Length; i++) g.LineTo(P(i));
            g.LineTo(new Point((start + _v.Length - 1) * step, b.Height));
        }
        var fill = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative), EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
            GradientStops = { new GradientStop(Color.FromArgb(90, _c.R, _c.G, _c.B), 0), new GradientStop(Color.FromArgb(0, _c.R, _c.G, _c.B), 1) },
        };
        ctx.DrawGeometry(fill, null, area);
        ctx.DrawGeometry(null, new ImmutablePen(new ImmutableSolidColorBrush(_c), 1.6, lineJoin: PenLineJoin.Round), line);
    }
}

public partial class IslandView
{
    // ---------------- Angka pemakaian bersama ----------------
    // Dulu dua bagian Byte membaca angka prosesor sendiri-sendiri, sehingga selisih waktunya saling
    // mengacaukan. Sekarang semua memakai satu bacaan yang sama, paling sering sekali tiap 0,9 detik.
    private SystemStats? _statsCache;
    private DateTime _statsCacheAt = DateTime.MinValue;

    private SystemStats? SharedStats()
    {
        if (_src == null) return null;
        if ((DateTime.Now - _statsCacheAt).TotalSeconds < 0.9) return _statsCache;
        _statsCacheAt = DateTime.Now;
        _statsCache = _src.ReadStats();
        if (_statsCache is { } st) RecordStats(st);
        return _statsCache;
    }

    // ---------------- Pemantau sistem ----------------
    private const int HistLen = 60;
    private readonly Queue<double> _hCpu = new(), _hRam = new(), _hGpu = new(), _hDisk = new(), _hDown = new(), _hUp = new();
    private PerfCounters? _perf;
    private ExtraStats? _extra;
    private DateTime _perfUsedAt = DateTime.MinValue;
    private const string GaugeStroke = "M4,17 A8,8 0 1 1 20,17 M12,13 L16,8.5";

    private static void Push(Queue<double> q, double v) { q.Enqueue(v); while (q.Count > HistLen) q.Dequeue(); }

    private void RecordStats(SystemStats st)
    {
        Push(_hCpu, st.Cpu); Push(_hRam, st.RamPct); Push(_hDown, st.Down); Push(_hUp, st.Up);
    }

    private void TickMonitor(DateTime now)
    {
        if (_panel == PanelKind.Monitor)
        {
            // 7.0: jeda baca bisa diatur (1, 2, atau 5 detik) supaya lebih hemat.
            if ((now - _monReadAt).TotalSeconds < Math.Max(1, Settings.Current.MonitorInterval) - 0.15) return;
            _monReadAt = now;
            SharedStats();
            _perf ??= new PerfCounters();
            _perfUsedAt = now;
            var x = _perf.Read();
            _extra = x;
            if (x.Gpu is { } g) Push(_hGpu, g);
            if (x.Disk is { } d) Push(_hDisk, d);
        }
        else
        {
            // Riwayat prosesor, memori, dan jaringan tetap dicatat pelan (tiap 3 detik, murah), supaya grafiknya
            // sudah terisi saat pemantau dibuka. Kartu grafis dan disk hanya dibaca saat pemantau terbuka.
            if (now.Second % 3 == 0 && now.Millisecond < 500 && !App.PreviewMode) SharedStats();
            // Penghitung kinerja dilepas 30 detik setelah pemantau ditutup, supaya tidak memakan memori.
            if (_perf != null && (now - _perfUsedAt).TotalSeconds > 30) { _perf.Dispose(); _perf = null; }
        }
    }

    private double BuildMonitor()
    {
        PanelHeader(L.T("Pemantau sistem", "System monitor"), GaugeStroke, Mint);
        // 7.0: tab Info berisi keterangan perangkat, baterai, drive, dan lama menyala.
        Named(PanelChip(_monInfo ? L.T("Grafik", "Graphs") : L.T("Info", "Info"), () => { _monInfo = !_monInfo; RebuildPanel(); Apply(); }),
              _monInfo ? L.T("Kembali ke grafik", "Back to graphs") : L.T("Keterangan perangkat", "Device details"));
        Named(PanelChip(L.T("Pengelola Tugas", "Task Manager"), () => MenuAction?.Invoke("taskmgr")), L.T("Buka Pengelola Tugas Windows", "Open Windows Task Manager"));
        if (_monInfo) return BuildMonitorInfo();
        var st = _statsCache;
        var x = _extra;
        double h = 0;
        var ci = L.Culture;
        void Line(string name, string value, string? sub, Queue<double> hist, double max, Color c, bool warn = false)
        {
            var g = new Grid { ColumnDefinitions = new ColumnDefinitions("84,*,118"), Height = 40, Margin = new Thickness(8, 0) };
            var left = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            left.Children.Add(Dim(name, 11.5, 170));
            left.Children.Add(new TextBlock { Text = value, FontSize = 15, FontWeight = FontWeight.SemiBold, FontFeatures = TnumFeatures, Foreground = warn ? new SolidColorBrush(Red) : Brushes.White });
            g.Children.Add(left);
            var sp = new Sparkline { Height = 28, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 10, 0) };
            sp.Set(hist, max, c);
            Grid.SetColumn(sp, 1);
            g.Children.Add(sp);
            if (sub != null)
            {
                var sb = Dim(sub, 11, 140);
                sb.HorizontalAlignment = HorizontalAlignment.Right;
                sb.TextAlignment = TextAlignment.Right;
                Grid.SetColumn(sb, 2);
                g.Children.Add(sb);
            }
            PanelBody.Children.Add(g);
            h += 40;
        }
        if (st is { } s)
        {
            Line(L.T("Prosesor", "Processor"), $"{s.Cpu:0}%", L.T($"{Environment.ProcessorCount} inti", $"{Environment.ProcessorCount} cores"), _hCpu, 100, Color.FromRgb(96, 165, 250), s.Cpu > 90);
            Line(L.T("Memori", "Memory"), $"{s.RamPct:0}%", L.T($"{s.RamUsedGb.ToString("0.0", ci)} dari {s.RamTotalGb:0} GB", $"{s.RamUsedGb.ToString("0.0", ci)} of {s.RamTotalGb:0} GB"), _hRam, 100, Color.FromRgb(167, 139, 250), s.RamPct > 90);
        }
        if (x?.Gpu is { } gp)
            Line(L.T("Kartu grafis", "Graphics"), $"{gp:0}%", x.Value.GpuMemGb is { } gm ? L.T($"{gm.ToString("0.0", ci)} GB memori", $"{gm.ToString("0.0", ci)} GB memory") : null, _hGpu, 100, Mint);
        else
            Line(L.T("Kartu grafis", "Graphics"), "–", L.T("Tidak terbaca", "Not available"), _hGpu, 100, Mint);
        if (x is { } e)
            Line(L.T("Disk", "Disk"), e.Disk is { } dk ? $"{dk:0}%" : "–", e.DiskTotalGb > 0 ? L.T($"Sisa {e.DiskFreeGb:0} dari {e.DiskTotalGb:0} GB", $"{e.DiskFreeGb:0} of {e.DiskTotalGb:0} GB free") : null, _hDisk, 100, Color.FromRgb(251, 191, 36), e.DiskTotalGb > 0 && e.DiskFreeGb / e.DiskTotalGb < 0.05);
        if (st is { } n)
        {
            double netMax = Math.Max(64 * 1024, _hDown.Concat(_hUp).DefaultIfEmpty(0).Max());
            Line(L.T("Jaringan", "Network"), "↓ " + NetMeter.Fmt(n.Down, ci), "↑ " + NetMeter.Fmt(n.Up, ci), _hDown, netMax, Color.FromRgb(94, 234, 212));
        }
        if (st == null)
        {
            var t = Dim(L.T("Pemakaian komputer tidak bisa dibaca saat ini.", "Usage can't be read right now."), 12, 170);
            t.Margin = new Thickness(8, 2);
            PanelBody.Children.Add(t);
            h += 26;
        }
        var foot = Dim(L.T("Grafik menunjukkan beberapa menit terakhir. Suhu prosesor tidak tampil karena Windows memerlukan hak admin.",
                           "Graphs show the last few minutes. Processor temperature isn't shown because Windows doesn't provide it without admin rights."), 10.5, 110);
        foot.TextWrapping = TextWrapping.Wrap; foot.MaxLines = L.En ? 3 : 2; foot.TextTrimming = TextTrimming.CharacterEllipsis; foot.Margin = new Thickness(8, 4, 8, 0);
        PanelBody.Children.Add(foot);
        return h + (L.En ? 58 : 46);
    }

    /// <summary>Pratinjau: isi riwayat dengan angka contoh.</summary>
    public void PreviewMonitor()
    {
        var r = new Random(7);
        _hCpu.Clear(); _hRam.Clear(); _hGpu.Clear(); _hDisk.Clear(); _hDown.Clear(); _hUp.Clear();
        for (int i = 0; i < HistLen; i++)
        {
            Push(_hCpu, 22 + 14 * Math.Sin(i / 5.0) + r.Next(8)); Push(_hRam, 57 + 3 * Math.Sin(i / 17.0));
            Push(_hGpu, 35 + 25 * Math.Sin(i / 7.0 + 1) + r.Next(10)); Push(_hDisk, Math.Max(0, 8 + 20 * Math.Sin(i / 4.0) + r.Next(6)));
            Push(_hDown, 1.2e6 + 8e5 * Math.Sin(i / 3.0) + r.Next(200000)); Push(_hUp, 9e4);
        }
        _statsCache = new SystemStats(31, 58, 9.3, 16, 1.6e6, 9e4);
        _statsCacheAt = DateTime.Now.AddHours(1);
        _extra = new ExtraStats(47, 12, 1.8, 212, 476);
        if (_panel != PanelKind.Monitor) TogglePanel(PanelKind.Monitor); else { RebuildPanel(); Apply(); }
    }

}
