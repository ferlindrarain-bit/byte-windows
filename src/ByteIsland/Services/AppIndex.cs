using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace ByteIsland.Services;

/// <summary>Satu hasil di peluncur: aplikasi, folder, atau tindakan.</summary>
public sealed record LaunchItem(string Name, string Target, string Kind, string? IconPath = null)
{
    /// <summary>Kata-kata nama dalam huruf kecil, untuk pencarian.</summary>
    public string Lower { get; } = Name.ToLowerInvariant();
}

/// <summary>
/// Daftar aplikasi untuk peluncur (7.0): pintasan di menu Start (untuk semua pengguna dan untuk kamu),
/// plus beberapa aplikasi bawaan Windows. Dibaca di utas latar, disimpan di memori 10 menit.
/// Tidak ada yang dikirim ke mana pun.
/// </summary>
public static class AppIndex
{
    private static List<LaunchItem> _apps = new();
    private static DateTime _builtAt = DateTime.MinValue;
    private static Task? _building;
    private static readonly object Gate = new();

    /// <summary>Untuk pratinjau: isi daftar dengan contoh, tanpa membaca menu Start.</summary>
    public static void UseSample(IEnumerable<LaunchItem> items) { lock (Gate) { _apps = items.ToList(); _builtAt = DateTime.MaxValue; } }

    public static IReadOnlyList<LaunchItem> Apps { get { lock (Gate) return _apps; } }
    public static bool Ready => _builtAt != DateTime.MinValue;

    /// <summary>Mulai membaca ulang kalau daftar belum ada atau sudah lebih dari 10 menit.</summary>
    public static Task Refresh()
    {
        lock (Gate)
        {
            if (_builtAt == DateTime.MaxValue) return Task.CompletedTask;
            if (_building != null) return _building;
            if ((DateTime.UtcNow - _builtAt).TotalMinutes < 10) return Task.CompletedTask;
            return _building = Task.Run(Build);
        }
    }

    private static void Build()
    {
        var list = new List<LaunchItem>();
        try
        {
            if (OperatingSystem.IsWindows())
            {
                var roots = new[]
                {
                    Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu),
                    Environment.GetFolderPath(Environment.SpecialFolder.StartMenu),
                };
                var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var root in roots.Where(r => r.Length > 0 && Directory.Exists(r)))
                {
                    foreach (var f in SafeFiles(Path.Combine(root, "Programs")))
                    {
                        var ext = Path.GetExtension(f).ToLowerInvariant();
                        if (ext is not (".lnk" or ".url" or ".appref-ms")) continue;
                        var name = Path.GetFileNameWithoutExtension(f);
                        if (Skip(name) || !seen.Add(name)) continue;
                        list.Add(new LaunchItem(name, f, "app", f));
                    }
                }
                // Aplikasi bawaan Windows yang tidak selalu punya pintasan di menu Start.
                void Builtin(string id, string en, string target) { var n = L.T(id, en); if (seen.Add(n)) list.Add(new LaunchItem(n, target, "app")); }
                Builtin("Pengaturan Windows", "Windows Settings", "ms-settings:");
                Builtin("Kalkulator", "Calculator", "calculator:");
                Builtin("Pengelola Tugas", "Task Manager", "taskmgr.exe");
                Builtin("File Explorer", "File Explorer", "explorer.exe");
                Builtin("Panel Kontrol", "Control Panel", "control.exe");
                Builtin("Notepad", "Notepad", "notepad.exe");
                Builtin("Microsoft Store", "Microsoft Store", "ms-windows-store:");
            }
        }
        catch { }
        list.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase));
        lock (Gate) { _apps = list; _builtAt = DateTime.UtcNow; _building = null; }
    }

    private static bool Skip(string name)
    {
        var n = name.ToLowerInvariant();
        return n.Contains("uninstall") || n.Contains("hapus instalasi") || n.Contains("readme") || n.Contains("read me")
            || n.Contains("release notes") || n.Contains("license") || n.Contains("lisensi") || n.EndsWith(" help") || n.Contains("website");
    }

    /// <summary>Semua file di folder dan sub-folder, melewati folder yang tidak boleh dibuka.</summary>
    private static IEnumerable<string> SafeFiles(string dir, int depth = 0)
    {
        if (depth > 4 || !Directory.Exists(dir)) yield break;
        string[] files, subs;
        try { files = Directory.GetFiles(dir); subs = Directory.GetDirectories(dir); }
        catch { yield break; }
        foreach (var f in files) yield return f;
        foreach (var d in subs) foreach (var f in SafeFiles(d, depth + 1)) yield return f;
    }

    /// <summary>
    /// Nilai kecocokan: 0 tidak cocok. Nama yang diawali kata yang diketik paling atas,
    /// lalu kata di tengah nama, lalu huruf depan tiap kata (misalnya "vsc" untuk Visual Studio Code).
    /// </summary>
    public static int Score(string lowerName, string q)
    {
        if (q.Length == 0) return 0;
        if (lowerName == q) return 100;
        if (lowerName.StartsWith(q, StringComparison.Ordinal)) return 80;
        var words = lowerName.Split(new[] { ' ', '-', '_', '.', '(' }, StringSplitOptions.RemoveEmptyEntries);
        if (words.Any(w => w.StartsWith(q, StringComparison.Ordinal))) return 60;
        if (q.Length >= 2 && string.Concat(words.Select(w => w[0])).StartsWith(q, StringComparison.Ordinal)) return 50;
        if (q.Length >= 2 && lowerName.Contains(q, StringComparison.Ordinal)) return 30;
        return 0;
    }

    /// <summary>Folder penting pengguna untuk dibuka cepat.</summary>
    public static List<LaunchItem> Folders()
    {
        var list = new List<LaunchItem>();
        void Add(string id, string en, string? path)
        {
            if (!string.IsNullOrEmpty(path) && Directory.Exists(path)) list.Add(new LaunchItem(L.T(id, en), path, "folder", path));
        }
        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        Add("Desktop", "Desktop", Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory));
        Add("Dokumen", "Documents", Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments));
        Add("Unduhan", "Downloads", string.IsNullOrEmpty(home) ? null : Path.Combine(home, "Downloads"));
        Add("Gambar", "Pictures", Environment.GetFolderPath(Environment.SpecialFolder.MyPictures));
        Add("Musik", "Music", Environment.GetFolderPath(Environment.SpecialFolder.MyMusic));
        Add("Video", "Videos", Environment.GetFolderPath(Environment.SpecialFolder.MyVideos));
        return list;
    }

    /// <summary>Buka aplikasi, file, folder, atau alamat seperti ms-settings:.</summary>
    public static bool Launch(string target)
    {
        try
        {
            if (OperatingSystem.IsWindows())
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(target) { UseShellExecute = true });
            else
                System.Diagnostics.Process.Start("xdg-open", target);
            return true;
        }
        catch { return false; }
    }

    /// <summary>Pencarian file bawaan Windows (File Explorer), di folder pengguna.</summary>
    public static string FileSearchUri(string q)
    {
        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return "search-ms:query=" + Uri.EscapeDataString(q) + "&crumb=location:" + Uri.EscapeDataString(home);
    }
}
