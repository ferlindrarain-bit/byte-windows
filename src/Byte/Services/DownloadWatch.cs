using System;
using System.IO;
using System.Threading;

namespace ByteIsland.Services;

/// <summary>Unduhan yang sedang berjalan: jumlah file, ukuran yang sudah masuk, dan kecepatannya.</summary>
public sealed record DownloadActivity(int Count, long Bytes, double Speed, string Name);

/// <summary>
/// Mengawasi file unduhan yang belum selesai di folder Unduhan (misalnya .crdownload dari Chrome dan Edge,
/// .part dari Firefox). Hanya nama dan ukuran file yang dibaca, isinya tidak pernah dibuka.
/// </summary>
public sealed class DownloadWatch : IDisposable
{
    private static readonly string[] Partial = { ".crdownload", ".part", ".partial", ".download", ".opdownload" };
    private readonly string _folder;
    private readonly Timer _timer;
    private long _lastBytes = -1;
    private DateTime _lastAt;
    private double _speed;
    private bool _active;
    // Ukuran tiap file pada pemeriksaan sebelumnya, untuk tahu mana yang masih bertambah.
    private System.Collections.Generic.Dictionary<string, (long Size, DateTime Grew)> _seen = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Dipanggil di utas latar. Null artinya tidak ada unduhan yang berjalan.</summary>
    public event Action<DownloadActivity?>? Changed;

    private DownloadWatch(string folder)
    {
        _folder = folder;
        _timer = new Timer(_ => Tick(), null, 1500, 1000);
    }

    public static DownloadWatch? TryStart(string folder)
    {
        try { return Directory.Exists(folder) ? new DownloadWatch(folder) : null; }
        catch { return null; }
    }

    private void Tick()
    {
        try
        {
            int count = 0;
            long bytes = 0;
            string name = "";
            DateTime newest = DateTime.MinValue;
            var now = DateTime.Now;
            var seen = new System.Collections.Generic.Dictionary<string, (long Size, DateTime Grew)>(StringComparer.OrdinalIgnoreCase);
            foreach (var f in new DirectoryInfo(_folder).EnumerateFiles())
            {
                var ext = f.Extension.ToLowerInvariant();
                if (Array.IndexOf(Partial, ext) < 0) continue;
                // Data dari daftar folder bisa tertinggal untuk file yang sedang ditulis, jadi baca ulang dari filenya.
                try { f.Refresh(); } catch { continue; }
                long size = f.Length;
                // Kapan file ini terakhir bertambah: dari ukurannya, atau dari waktu tulisnya.
                var grew = f.LastWriteTime;
                if (_seen.TryGetValue(f.FullName, out var prev))
                    grew = size != prev.Size ? now : (prev.Grew > grew ? prev.Grew : grew);
                seen[f.FullName] = (size, grew);
                // Hanya yang masih bertambah dalam 20 detik terakhir (unduhan yang dijeda tidak ikut).
                if ((now - grew).TotalSeconds > 20) continue;
                count++;
                bytes += size;
                if (grew > newest)
                {
                    newest = grew;
                    name = Path.GetFileNameWithoutExtension(f.Name);
                }
            }
            _seen = seen;
            if (count == 0)
            {
                _lastBytes = -1; _speed = 0;
                if (_active) { _active = false; Changed?.Invoke(null); }
                return;
            }
            if (_lastBytes >= 0)
            {
                double dt = (now - _lastAt).TotalSeconds;
                double inst = dt > 0 ? Math.Max(0, bytes - _lastBytes) / dt : 0;
                _speed = _speed <= 0 ? inst : _speed * 0.6 + inst * 0.4;
            }
            _lastBytes = bytes; _lastAt = now;
            // Nama sementara Chrome ("Unconfirmed 12345") tidak berguna untuk ditampilkan.
            if (name.StartsWith("Unconfirmed", StringComparison.OrdinalIgnoreCase) || name.StartsWith(".com.google.Chrome", StringComparison.OrdinalIgnoreCase)) name = "";
            _active = true;
            Changed?.Invoke(new DownloadActivity(count, bytes, _speed, name));
        }
        catch { }
    }

    /// <summary>Berhenti memeriksa sementara (misalnya saat pulau tersembunyi), lalu lanjut lagi.</summary>
    public void SetPaused(bool paused)
    {
        try { _timer.Change(paused ? Timeout.Infinite : 1000, paused ? Timeout.Infinite : 1000); } catch { }
        if (paused && _active) { _active = false; _lastBytes = -1; Changed?.Invoke(null); }
    }

        public void Dispose() => _timer.Dispose();
}
