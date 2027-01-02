using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Threading.Tasks;

namespace ByteIsland.Services;

/// <summary>
/// Pembaruan sekali klik: unduh zip dari rilis Byte di GitHub, ambil Byte.exe di dalamnya,
/// tukar dengan Byte.exe yang sedang berjalan, lalu jalankan versi baru.
/// Kalau ada langkah yang gagal, Byte lama tetap utuh dan halaman unduhan dibuka sebagai gantinya.
/// </summary>
public static class Updater
{
    public const string UpdatedArg = "--updated";
    private const long MaxZip = 200L * 1024 * 1024;

    /// <summary>Bisa memperbarui diri sendiri? (hanya Byte.exe di Windows, bukan saat dijalankan lewat dotnet)</summary>
    public static bool Supported =>
        OperatingSystem.IsWindows() && Environment.ProcessPath is { } p &&
        (string.Equals(Path.GetFileName(p), "ByteIsland.exe", StringComparison.OrdinalIgnoreCase) ||
         // Nama lama sebelum berganti nama jadi ByteIsland.
         string.Equals(Path.GetFileName(p), "Byte.exe", StringComparison.OrdinalIgnoreCase));

    public enum Outcome { Restarting, NoFile, Failed }

    /// <summary>Unduh dan pasang. progress: 0..1 selama mengunduh. Mengembalikan Restarting kalau Byte baru sudah dijalankan.</summary>
    private static long _lastTotal;

    public static async Task<Outcome> InstallAsync(string zipUrl, string version, Action<double> progress, string? sha256 = null)
    {
        if (!Supported || string.IsNullOrEmpty(zipUrl) || !zipUrl.StartsWith(UpdateChecker.DownloadPrefix, StringComparison.OrdinalIgnoreCase))
            return Outcome.NoFile;
        string exe = Environment.ProcessPath!;
        string dir = Path.GetDirectoryName(exe)!;
        string tmpDir = Path.Combine(Path.GetTempPath(), "ByteIsland-update");
        string zipPath = Path.Combine(tmpDir, "ByteIsland-" + version + ".zip");
        string newExe = Path.Combine(dir, "ByteIsland.new.exe");
        string oldExe = Path.Combine(dir, "ByteIsland.old.exe");
        try
        {
            Directory.CreateDirectory(tmpDir);
            using (var http = new HttpClient { Timeout = TimeSpan.FromMinutes(10) })
            {
                http.DefaultRequestHeaders.UserAgent.ParseAdd("ByteIsland-updater");
                using var resp = await http.GetAsync(zipUrl, HttpCompletionOption.ResponseHeadersRead);
                if (!resp.IsSuccessStatusCode) return Outcome.Failed;
                long total = resp.Content.Headers.ContentLength ?? 0;
                _lastTotal = total;
                if (total > MaxZip) return Outcome.Failed;
                await using var src = await resp.Content.ReadAsStreamAsync();
                await using var dst = File.Create(zipPath);
                var buf = new byte[81920];
                long done = 0;
                int n;
                double last = -1;
                while ((n = await src.ReadAsync(buf)) > 0)
                {
                    await dst.WriteAsync(buf.AsMemory(0, n));
                    done += n;
                    if (done > MaxZip) return Outcome.Failed;
                    if (total > 0)
                    {
                        double p = (double)done / total;
                        if (p - last >= 0.01) { last = p; progress(p); }
                    }
                }
            }

            // Unduhan yang terputus di tengah jalan tidak dipakai.
            long got = new FileInfo(zipPath).Length;
            if (_lastTotal > 0 && got != _lastTotal) { TryDelete(zipPath); return Outcome.Failed; }
            if (got < 1_000_000) { TryDelete(zipPath); return Outcome.Failed; }
            // Sidik SHA-256 dari GitHub harus sama persis, kalau tersedia.
            if (sha256 != null)
            {
                string actual;
                await using (var fs = File.OpenRead(zipPath))
                    actual = Convert.ToHexString(await System.Security.Cryptography.SHA256.HashDataAsync(fs)).ToLowerInvariant();
                if (actual != sha256) { TryDelete(zipPath); return Outcome.Failed; }
            }

            // Rilis yang hanya berisi Byte.exe (tanpa zip) juga bisa dipakai.
            bool plainExe = zipUrl.EndsWith("/" + UpdateChecker.ExeName, StringComparison.OrdinalIgnoreCase) || zipUrl.EndsWith("/Byte.exe", StringComparison.OrdinalIgnoreCase);
            if (plainExe)
            {
                File.Copy(zipPath, newExe, overwrite: true);
                TryDelete(zipPath);
            }
            else

            // Ambil Byte.exe dari zip, letakkan di samping Byte.exe yang lama (supaya bisa ditukar di disk yang sama).
            using (var zip = ZipFile.OpenRead(zipPath))
            {
                var entry = zip.GetEntry("ByteIsland.exe") ?? zip.GetEntry("Byte.exe");
                if (entry == null || entry.Length < 1_000_000 || entry.Length > MaxZip) return Outcome.Failed;
                entry.ExtractToFile(newExe, overwrite: true);
            }
            if (!LooksLikeExe(newExe) || !IsVersion(newExe, version)) { TryDelete(newExe); return Outcome.Failed; }

            // Windows mengizinkan file yang sedang berjalan diganti namanya, tapi tidak dihapus.
            TryDelete(oldExe);
            File.Move(exe, oldExe);
            try { File.Move(newExe, exe); }
            catch
            {
                File.Move(oldExe, exe);
                throw;
            }
            Process.Start(new ProcessStartInfo(exe, UpdatedArg) { UseShellExecute = false, WorkingDirectory = dir });
            return Outcome.Restarting;
        }
        catch (Exception ex)
        {
            CrashLog.Write("Pembaruan gagal", ex);
            TryDelete(newExe);
            return Outcome.Failed;
        }
        finally { TryDelete(zipPath); }
    }

    /// <summary>
    /// Setelah pembaruan (dipanggil saat versi baru mulai): versi sebelumnya disimpan sebagai
    /// ByteIsland.prev.exe, supaya bisa kembali ke sana dari Pengaturan kalau versi baru bermasalah (7.0).
    /// Hanya satu versi sebelumnya yang disimpan.
    /// </summary>
    public static void CleanUp()
    {
        if (!Supported) return;
        string dir = Path.GetDirectoryName(Environment.ProcessPath!)!;
        string old = Path.Combine(dir, "ByteIsland.old.exe");
        string prev = Path.Combine(dir, "ByteIsland.prev.exe");
        string legacy = Path.Combine(dir, "Byte.old.exe");
        if (File.Exists(legacy) && !File.Exists(old))
        {
            try { File.Move(legacy, prev, overwrite: true); } catch { TryDelete(legacy); }
        }
        if (!File.Exists(old)) return;
        // Versi lama mungkin masih menutup diri sebentar, jadi coba beberapa kali.
        Task.Run(async () =>
        {
            for (int i = 0; i < 10 && File.Exists(old); i++)
            {
                try { File.Move(old, prev, overwrite: true); } catch { }
                await Task.Delay(1500);
            }
        });
    }

    private static string? PrevPath =>
        Supported ? Path.Combine(Path.GetDirectoryName(Environment.ProcessPath!)!, "ByteIsland.prev.exe") : null;

    /// <summary>Nomor versi sebelumnya yang masih tersimpan, atau null kalau tidak ada.</summary>
    public static string? PreviousVersion
    {
        get
        {
            var p = PrevPath;
            if (p == null || !File.Exists(p) || !LooksLikeExe(p)) return null;
            try
            {
                var v = (FileVersionInfo.GetVersionInfo(p).ProductVersion ?? "").Split('+')[0].Trim();
                return v.Length > 0 ? v : "?";
            }
            catch { return "?"; }
        }
    }

    /// <summary>
    /// Kembali ke versi sebelumnya: versi sekarang disimpan sebagai ByteIsland.old.exe (jadi bisa maju lagi lewat
    /// pembaruan), versi sebelumnya dipasang, lalu dijalankan. True kalau versi sebelumnya sudah dijalankan.
    /// </summary>
    public static bool RollBack()
    {
        var prev = PrevPath;
        if (prev == null || !File.Exists(prev) || !LooksLikeExe(prev)) return false;
        string exe = Environment.ProcessPath!;
        string dir = Path.GetDirectoryName(exe)!;
        string old = Path.Combine(dir, "ByteIsland.old.exe");
        try
        {
            TryDelete(old);
            File.Move(exe, old);
            try { File.Move(prev, exe); }
            catch { File.Move(old, exe); throw; }
            Process.Start(new ProcessStartInfo(exe, UpdatedArg) { UseShellExecute = false, WorkingDirectory = dir });
            return true;
        }
        catch (Exception ex)
        {
            CrashLog.Write("Kembali ke versi sebelumnya gagal", ex);
            return false;
        }
    }

    private static bool LooksLikeExe(string path)
    {
        try
        {
            using var f = File.OpenRead(path);
            return f.ReadByte() == 'M' && f.ReadByte() == 'Z';
        }
        catch { return false; }
    }

    /// <summary>Pastikan file yang diunduh memang Byte versi yang dimaksud.</summary>
    public static bool IsVersion(string path, string version)
    {
        if (!Version.TryParse(UpdateChecker.Pad(version), out var want)) return false;
        try
        {
            var fv = (FileVersionInfo.GetVersionInfo(path).ProductVersion ?? "").Split('+')[0].Trim();
            if (Version.TryParse(UpdateChecker.Pad(fv), out var got) && fv.Length > 0)
            {
                // Byte memakai nomor 1.x.y. Nomor lain berarti yang terbaca bukan versi Byte (misalnya versi .NET).
                if (got.Major == want.Major && got.Minor == want.Minor && got.Build == want.Build) return true;
                if (got.Major == 1) return false;
            }
        }
        catch { }
        // Cadangan: cari tulisan versi ("1.6.0.0") di dalam file.
        return ContainsUtf16(path, $"{want.Major}.{want.Minor}.{Math.Max(0, want.Build)}.0");
    }

    private static bool ContainsUtf16(string path, string text)
    {
        try
        {
            var pat = System.Text.Encoding.Unicode.GetBytes(text);
            using var f = File.OpenRead(path);
            var buf = new byte[1 << 20];
            int keep = 0, n;
            while ((n = f.Read(buf, keep, buf.Length - keep)) > 0)
            {
                int len = keep + n;
                if (buf.AsSpan(0, len).IndexOf(pat) >= 0) return true;
                keep = Math.Min(pat.Length - 1, len);
                Array.Copy(buf, len - keep, buf, 0, keep);
            }
        }
        catch { }
        return false;
    }

    private static void TryDelete(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); } catch { }
    }
}
