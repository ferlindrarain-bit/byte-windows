using System;
using System.IO;
using System.Runtime.InteropServices;

namespace ByteIsland.Services;

/// <summary>Angka tambahan untuk pemantau sistem (6.0). Null untuk angka yang tidak bisa dibaca di komputer ini.</summary>
public readonly record struct ExtraStats(double? Gpu, double? Disk, double? GpuMemGb, double DiskFreeGb, double DiskTotalGb);

/// <summary>
/// Pemakaian kartu grafis dan kesibukan disk dari penghitung kinerja Windows (PDH), yang juga dipakai
/// Pengelola Tugas. Tidak perlu hak admin dan tidak perlu pustaka tambahan. Hanya dibaca saat pemantau
/// sistem terbuka.
/// </summary>
public sealed class PerfCounters : IDisposable
{
#if WINDOWS
    [StructLayout(LayoutKind.Explicit)]
    private struct PDH_FMT_COUNTERVALUE { [FieldOffset(0)] public uint CStatus; [FieldOffset(8)] public double Value; }
    [StructLayout(LayoutKind.Sequential)]
    private struct PDH_FMT_COUNTERVALUE_ITEM { public IntPtr Name; public PDH_FMT_COUNTERVALUE Value; }

    [DllImport("pdh.dll", CharSet = CharSet.Unicode)] private static extern uint PdhOpenQueryW(string? source, IntPtr user, out IntPtr query);
    [DllImport("pdh.dll", CharSet = CharSet.Unicode)] private static extern uint PdhAddEnglishCounterW(IntPtr query, string path, IntPtr user, out IntPtr counter);
    [DllImport("pdh.dll")] private static extern uint PdhCollectQueryData(IntPtr query);
    [DllImport("pdh.dll")] private static extern uint PdhCloseQuery(IntPtr query);
    [DllImport("pdh.dll")] private static extern uint PdhGetFormattedCounterValue(IntPtr counter, uint format, out uint type, out PDH_FMT_COUNTERVALUE value);
    [DllImport("pdh.dll", CharSet = CharSet.Unicode)] private static extern uint PdhGetFormattedCounterArrayW(IntPtr counter, uint format, ref uint bufferSize, out uint count, IntPtr buffer);

    private const uint PDH_FMT_DOUBLE = 0x200, PDH_FMT_NOCAP100 = 0x8000, PDH_MORE_DATA = 0x800007D2;
    private IntPtr _q, _gpu, _gpuMem, _disk;
    private bool _ok;
#endif

    public PerfCounters()
    {
#if WINDOWS
        try
        {
            if (PdhOpenQueryW(null, IntPtr.Zero, out _q) != 0) return;
            // Kartu grafis: jumlah pemakaian mesin 3D semua aplikasi, seperti kolom GPU di Pengelola Tugas.
            if (PdhAddEnglishCounterW(_q, @"\GPU Engine(*engtype_3D)\Utilization Percentage", IntPtr.Zero, out _gpu) != 0) _gpu = IntPtr.Zero;
            if (PdhAddEnglishCounterW(_q, @"\GPU Adapter Memory(*)\Dedicated Usage", IntPtr.Zero, out _gpuMem) != 0) _gpuMem = IntPtr.Zero;
            if (PdhAddEnglishCounterW(_q, @"\PhysicalDisk(_Total)\% Idle Time", IntPtr.Zero, out _disk) != 0) _disk = IntPtr.Zero;
            PdhCollectQueryData(_q);
            _ok = true;
        }
        catch { _ok = false; }
#endif
    }

    public ExtraStats Read()
    {
        double free = 0, total = 0;
        try
        {
            var root = Path.GetPathRoot(Environment.GetFolderPath(Environment.SpecialFolder.Windows));
            if (string.IsNullOrEmpty(root)) root = "/";
            var d = new DriveInfo(root);
            if (d.IsReady) { free = d.AvailableFreeSpace / 1073741824.0; total = d.TotalSize / 1073741824.0; }
        }
        catch { }
#if WINDOWS
        if (!_ok) return new ExtraStats(null, null, null, free, total);
        try
        {
            if (PdhCollectQueryData(_q) != 0) return new ExtraStats(null, null, null, free, total);
            double? gpu = _gpu != IntPtr.Zero ? Sum(_gpu) : null;
            double? mem = _gpuMem != IntPtr.Zero ? Sum(_gpuMem) : null;
            double? disk = null;
            if (_disk != IntPtr.Zero && PdhGetFormattedCounterValue(_disk, PDH_FMT_DOUBLE | PDH_FMT_NOCAP100, out _, out var v) == 0 && v.CStatus <= 1)
                disk = Math.Clamp(100 - v.Value, 0, 100);
            return new ExtraStats(gpu is { } g ? Math.Clamp(g, 0, 100) : null, disk, mem is { } m ? m / 1073741824.0 : null, free, total);
        }
        catch { return new ExtraStats(null, null, null, free, total); }
#else
        return new ExtraStats(null, null, null, free, total);
#endif
    }

#if WINDOWS
    private static double? Sum(IntPtr counter)
    {
        uint size = 0;
        uint r = PdhGetFormattedCounterArrayW(counter, PDH_FMT_DOUBLE | PDH_FMT_NOCAP100, ref size, out uint count, IntPtr.Zero);
        if (r != PDH_MORE_DATA || size == 0) return null;
        IntPtr buf = Marshal.AllocHGlobal((int)size);
        try
        {
            if (PdhGetFormattedCounterArrayW(counter, PDH_FMT_DOUBLE | PDH_FMT_NOCAP100, ref size, out count, buf) != 0) return null;
            double sum = 0;
            int step = Marshal.SizeOf<PDH_FMT_COUNTERVALUE_ITEM>();
            for (int i = 0; i < count; i++)
            {
                var item = Marshal.PtrToStructure<PDH_FMT_COUNTERVALUE_ITEM>(buf + i * step);
                if (item.Value.CStatus <= 1) sum += item.Value.Value;
            }
            return sum;
        }
        finally { Marshal.FreeHGlobal(buf); }
    }
#endif

    public void Dispose()
    {
#if WINDOWS
        if (_q != IntPtr.Zero) { PdhCloseQuery(_q); _q = IntPtr.Zero; }
        _ok = false;
#endif
    }
}
