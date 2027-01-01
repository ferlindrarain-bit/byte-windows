using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace ByteIsland.Services;

/// <summary>
/// Mengawasi satu folder (Unduhan atau Tangkapan layar) dan memberi tahu saat file baru
/// benar-benar selesai ditulis. File sementara milik browser diabaikan, dan beberapa file
/// yang selesai hampir bersamaan digabung menjadi satu pemberitahuan.
/// </summary>
public sealed class FolderWatcher : IDisposable
{
    private static readonly HashSet<string> TempExt = new(StringComparer.OrdinalIgnoreCase)
    {
        ".crdownload", ".part", ".partial", ".download", ".opdownload", ".tmp", ".temp", ".!ut", ".aria2", ".ini", ".lnk",
    };
    private static readonly HashSet<string> ImageExt = new(StringComparer.OrdinalIgnoreCase) { ".png", ".jpg", ".jpeg" };

    private sealed class Pending
    {
        public DateTime First, StableSince;
        public long LastSize = -1;
    }

    private readonly FileSystemWatcher _w;
    private readonly bool _screenshot;
    private readonly object _lock = new();
    private readonly Dictionary<string, Pending> _pending = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, DateTime> _recent = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<(string path, long size)> _batch = new();
    private DateTime _batchLast;
    private readonly Timer _timer;
    private bool _disposed;

    public event Action<FileNotice>? Arrived;
    public string Folder { get; }

    private FolderWatcher(string folder, bool screenshot)
    {
        Folder = folder;
        _screenshot = screenshot;
        _w = new FileSystemWatcher(folder)
        {
            IncludeSubdirectories = false,
            NotifyFilter = NotifyFilters.FileName | NotifyFilters.Size | NotifyFilters.LastWrite,
            InternalBufferSize = 32 * 1024,
        };
        _w.Created += (_, e) => Track(e.FullPath);
        _w.Renamed += (_, e) =>
        {
            // Di Unduhan: hanya file sementara browser yang berganti nama menjadi file jadi.
            // (Aplikasi seperti Word juga menyimpan lewat ganti nama; itu bukan unduhan.)
            if (_screenshot || FromBrowserTemp(e.OldName)) Track(e.FullPath);
        };
        _w.EnableRaisingEvents = true;
        _timer = new Timer(_ => Check(), null, 300, 300);
    }

    /// <summary>Mulai mengawasi kalau foldernya ada. Null kalau tidak bisa.</summary>
    public static FolderWatcher? TryStart(string? folder, bool screenshot)
    {
        try
        {
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder)) return null;
            return new FolderWatcher(folder, screenshot);
        }
        catch { return null; }
    }

    private static bool FromBrowserTemp(string? oldName)
    {
        if (string.IsNullOrEmpty(oldName)) return false;
        var n = Path.GetFileName(oldName);
        var ext = Path.GetExtension(n);
        return n.StartsWith("Unconfirmed ", StringComparison.OrdinalIgnoreCase) ||
               ext.Equals(".crdownload", StringComparison.OrdinalIgnoreCase) || ext.Equals(".part", StringComparison.OrdinalIgnoreCase) ||
               ext.Equals(".partial", StringComparison.OrdinalIgnoreCase) || ext.Equals(".download", StringComparison.OrdinalIgnoreCase) ||
               ext.Equals(".opdownload", StringComparison.OrdinalIgnoreCase);
    }

    private bool Ignored(string path)
    {
        var name = Path.GetFileName(path);
        if (string.IsNullOrEmpty(name) || name.StartsWith('.') || name.StartsWith("~$") ||
            name.StartsWith("Unconfirmed ", StringComparison.OrdinalIgnoreCase)) return true;
        var ext = Path.GetExtension(name);
        if (TempExt.Contains(ext)) return true;
        if (_screenshot && !ImageExt.Contains(ext)) return true;
        return false;
    }

    private void Track(string path)
    {
        if (_disposed || Ignored(path)) return;
        lock (_lock)
        {
            if (_recent.TryGetValue(path, out var t) && (DateTime.Now - t).TotalSeconds < 30) return;
            if (_pending.ContainsKey(path)) return;
            if (_pending.Count > 200) return;
            var now = DateTime.Now;
            _pending[path] = new Pending { First = now, StableSince = now };
        }
    }

    private void Check()
    {
        if (_disposed) return;
        var now = DateTime.Now;
        List<string>? done = null, drop = null;
        lock (_lock)
        {
            foreach (var (path, p) in _pending)
            {
                try
                {
                    if (Directory.Exists(path) || !File.Exists(path)) { (drop ??= new()).Add(path); continue; }
                    // Firefox menulis ke "nama.part" dulu; tunggu sampai itu hilang.
                    if (File.Exists(path + ".part") || File.Exists(path + ".crdownload"))
                    {
                        p.StableSince = now;
                        continue;
                    }
                    var fi = new FileInfo(path);
                    if ((fi.Attributes & (FileAttributes.Hidden | FileAttributes.System)) != 0) { (drop ??= new()).Add(path); continue; }
                    long size = fi.Length;
                    if (size != p.LastSize) { p.LastSize = size; p.StableSince = now; continue; }
                    if (size <= 0)
                    {
                        if ((now - p.First).TotalHours > 3) (drop ??= new()).Add(path);
                        continue;
                    }
                    if ((now - p.StableSince).TotalMilliseconds < (_screenshot ? 400 : 800)) continue;
                    // File yang dipindah atau disalin dari tempat lain biasanya punya waktu ubah lama.
                    if ((now - fi.LastWriteTime).TotalMinutes > 15) { (drop ??= new()).Add(path); continue; }
                    if (!CanOpen(path)) continue;
                    (done ??= new()).Add(path);
                }
                catch { (drop ??= new()).Add(path); }
            }
            if (drop != null) foreach (var d in drop) _pending.Remove(d);
            if (done != null)
                foreach (var d in done)
                {
                    _pending.Remove(d);
                    _recent[d] = now;
                    long size = 0;
                    try { size = new FileInfo(d).Length; } catch { }
                    _batch.Add((d, size));
                    _batchLast = now;
                }

            if (_recent.Count > 100)
            {
                var old = new List<string>();
                foreach (var (k, v) in _recent) if ((now - v).TotalMinutes > 2) old.Add(k);
                foreach (var k in old) _recent.Remove(k);
            }

            if (_batch.Count == 0 || (now - _batchLast).TotalMilliseconds < 450) return;
            var last = _batch[^1];
            var n = new FileNotice(last.path, Path.GetFileName(last.path), last.size, _batch.Count, _screenshot);
            _batch.Clear();
            try { Arrived?.Invoke(n); } catch { }
        }
    }

    private static bool CanOpen(string path)
    {
        try
        {
            using var f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            return true;
        }
        catch { return false; }
    }

    public void Dispose()
    {
        _disposed = true;
        try { _w.EnableRaisingEvents = false; _w.Dispose(); } catch { }
        try { _timer.Dispose(); } catch { }
    }

    // ---------------- Lokasi folder ----------------

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHGetKnownFolderPath(ref Guid id, uint flags, IntPtr token, out IntPtr path);

    private static string? KnownFolder(Guid id)
    {
        if (!OperatingSystem.IsWindows()) return null;
        try
        {
            if (SHGetKnownFolderPath(ref id, 0, IntPtr.Zero, out var p) != 0) return null;
            try { return Marshal.PtrToStringUni(p); }
            finally { Marshal.FreeCoTaskMem(p); }
        }
        catch { return null; }
    }

    private static string Home => Environment.GetFolderPath(Environment.SpecialFolder.UserProfile, Environment.SpecialFolderOption.DoNotVerify);

    public static string DownloadsFolder =>
        KnownFolder(new Guid("374DE290-123F-4565-9164-39C4925E467B")) ?? Path.Combine(Home, "Downloads");

    public static string ScreenshotsFolder
    {
        get
        {
            var k = KnownFolder(new Guid("B7BEDE81-DF94-4682-A7D8-57A52620B86F"));
            if (k != null) return k;
            var pics = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures, Environment.SpecialFolderOption.DoNotVerify);
            if (string.IsNullOrEmpty(pics)) pics = Path.Combine(Home, "Pictures");
            return Path.Combine(pics, "Screenshots");
        }
    }
}
