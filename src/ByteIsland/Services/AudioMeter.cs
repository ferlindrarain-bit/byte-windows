using System;
using System.Threading;

namespace ByteIsland.Services;

/// <summary>
/// Keras-pelannya suara yang sedang keluar dari speaker, untuk menggerakkan batang equalizer.
/// Hanya tingkat suaranya yang dibaca (angka 0..1), bukan isi suaranya.
/// </summary>
public static class AudioMeter
{
    private static long _wantedUntil, _updated;
    private static double _left, _right, _kick;

    /// <summary>Dipanggil batang equalizer selama tampil, supaya pembaca suara hanya bekerja saat perlu.</summary>
    public static void Want() => Interlocked.Exchange(ref _wantedUntil, Environment.TickCount64 + 600);

    public static bool Wanted => Environment.TickCount64 < Interlocked.Read(ref _wantedUntil);

    private static long _micWantedUntil;
    /// <summary>Dipanggil batang mikrofon selama tampil.</summary>
    public static void WantMic() => Interlocked.Exchange(ref _micWantedUntil, Environment.TickCount64 + 800);
    public static bool MicWanted => Environment.TickCount64 < Interlocked.Read(ref _micWantedUntil);

    /// <summary>Ada data baru dalam 250 ms terakhir.</summary>
    public static bool Fresh => Environment.TickCount64 - Interlocked.Read(ref _updated) < 250;

    public static double Left => Volatile.Read(ref _left);
    public static double Right => Volatile.Read(ref _right);
    /// <summary>Hentakan: seberapa tiba-tiba suara mengeras (misalnya pukulan drum), 0..1.</summary>
    public static double Kick => Volatile.Read(ref _kick);

    // Penguatan otomatis, supaya batang tetap hidup walau volume komputer pelan.
    private static double _peakRef = 0.3, _slow;

    /// <summary>Masukkan puncak suara mentah (0..1) kiri dan kanan.</summary>
    public static void Push(double l, double r)
    {
        double m = Math.Max(l, r);
        _peakRef = Math.Max(m, _peakRef * 0.995);
        double g = 1 / Math.Max(0.04, _peakRef);
        double nl = Math.Clamp(Math.Pow(l * g, 1.25), 0, 1), nr = Math.Clamp(Math.Pow(r * g, 1.25), 0, 1);
        double nm = Math.Max(nl, nr);
        double kick = Math.Clamp((nm - _slow) * 2.2, 0, 1);
        _slow += (nm - _slow) * 0.12;
        Volatile.Write(ref _left, nl);
        Volatile.Write(ref _right, nr);
        Volatile.Write(ref _kick, kick);
        Interlocked.Exchange(ref _updated, Environment.TickCount64);
    }

    public static void Silence()
    {
        Volatile.Write(ref _left, 0);
        Volatile.Write(ref _right, 0);
        Volatile.Write(ref _kick, 0);
    }
}
