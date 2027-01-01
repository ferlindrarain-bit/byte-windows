using System;
using System.Diagnostics;
using System.Runtime;
using Avalonia.Threading;

namespace ByteIsland.Services;

/// <summary>
/// Merapikan memori saat Byte sedang diam: setelah dua menit tanpa disentuh,
/// sampah dibersihkan sekali dan heap dipadatkan. Tidak berjalan saat kamu memakai pulau.
/// </summary>
public static class MemoryTidy
{
    private static DateTime _lastActive = DateTime.Now;
    private static DateTime _lastTidy = DateTime.MinValue;
    private static bool _tidiedSinceActive;
    private static DispatcherTimer? _timer;

    /// <summary>Dipanggil saat kursor ada di atas pulau atau pulau sedang terbuka.</summary>
    public static void Touch()
    {
        _lastActive = DateTime.Now;
        _tidiedSinceActive = false;
    }

    public static void Start()
    {
        if (_timer != null) return;
        _timer = new DispatcherTimer(TimeSpan.FromSeconds(30), DispatcherPriority.Background, (_, _) => Check());
        _timer.Start();
    }

    private static void Check()
    {
        var now = DateTime.Now;
        if (_tidiedSinceActive) return;
        if (now - _lastActive < TimeSpan.FromMinutes(2)) return;
        if (now - _lastTidy < TimeSpan.FromMinutes(10)) return;
        _tidiedSinceActive = true;
        _lastTidy = now;
        try
        {
            GCSettings.LargeObjectHeapCompactionMode = GCLargeObjectHeapCompactionMode.CompactOnce;
            GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: true);
            GC.WaitForPendingFinalizers();
        }
        catch { }
    }

    /// <summary>Memori pribadi Byte dalam MB, atau 0 kalau tidak bisa dibaca.</summary>
    public static int UsedMb()
    {
        try
        {
            using var p = Process.GetCurrentProcess();
            return (int)Math.Round(p.PrivateMemorySize64 / 1048576.0);
        }
        catch { return 0; }
    }
}
