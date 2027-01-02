using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace ByteIsland.Services;

/// <summary>
/// Tombol pintas global Ctrl+Alt+huruf (daftarnya di Actions). Didengarkan di utas sendiri supaya tidak mengganggu tampilan.
/// </summary>
public static class Hotkey
{
    /// <summary>True kalau tombol pintas berhasil dipasang (tidak dipakai aplikasi lain).</summary>
    public static bool Registered { get; private set; }
    /// <summary>True kalau Ctrl+Alt+M berhasil dipasang.</summary>
    public static bool MicRegistered { get; private set; }
    /// <summary>True kalau Ctrl+Alt+V (riwayat salinan) berhasil dipasang.</summary>
    public static bool ClipRegistered { get; private set; }
    /// <summary>True kalau Ctrl+Alt+F (mode fokus) berhasil dipasang.</summary>
    public static bool FocusRegistered { get; private set; }
    /// <summary>True kalau Ctrl+Alt+N (catatan cepat) berhasil dipasang.</summary>
    public static bool NoteRegistered { get; private set; }
    /// <summary>True kalau Ctrl+Alt+C (Pusat Kontrol) berhasil dipasang.</summary>
    public static bool ControlRegistered { get; private set; }
    public static bool OpenRegistered { get; private set; }
    public static bool PickRegistered { get; private set; }
    public static bool HistoryRegistered { get; private set; }
    /// <summary>Tindakan tombol pintas baru, diisi sebelum Start.</summary>
    public static Action? OnOpen, OnPick, OnHistory, OnStopwatch, OnTimer, OnCalendar, OnSongs, OnActivities, OnMonitor, OnLauncher;

    /// <summary>
    /// Semua tombol pintas: kode, nama tindakan (untuk pengaturan), dan huruf bawaan. Selalu Ctrl+Alt+huruf.
    /// Sejak 7.0 hurufnya bisa diganti di Pengaturan.
    /// </summary>
    public static readonly (int Id, string Key, char Default, string NameId, string NameEn)[] Actions =
    {
        (1, "hide", 'B', "Sembunyikan atau tampilkan", "Hide or show"),
        (2, "mic", 'M', "Bisukan mikrofon", "Mute microphone"),
        (3, "clip", 'V', "Riwayat salinan", "Clipboard history"),
        (4, "focus", 'F', "Mode fokus", "Focus mode"),
        (5, "notes", 'N', "Catatan cepat", "Quick notes"),
        (6, "control", 'C', "Pusat Kontrol", "Control Center"),
        (7, "open", ' ', "Buka pulau", "Open the island"),
        (8, "pick", 'P', "Ambil warna di layar", "Pick a color"),
        (9, "history", 'H', "Riwayat pemberitahuan", "Notification history"),
        (10, "stopwatch", 'S', "Stopwatch", "Stopwatch"),
        (11, "timer", 'T', "Timer cepat", "Quick timer"),
        (12, "calendar", 'K', "Kalender", "Calendar"),
        (13, "songs", 'L', "Lagu hari ini", "Songs today"),
        (14, "activities", 'A', "Daftar aktivitas", "Activities"),
        (15, "monitor", 'G', "Pemantau sistem", "System monitor"),
        (16, "launcher", 'R', "Peluncur", "Launcher"),
    };

    /// <summary>Tombol pintas yang gagal dipasang karena dipakai aplikasi lain.</summary>
    public static readonly System.Collections.Concurrent.ConcurrentDictionary<string, bool> Failed = new();

    /// <summary>Huruf yang berlaku untuk tindakan ini (pilihan pengguna, atau bawaan).</summary>
    public static char KeyFor(string key)
    {
        var a = Array.Find(Actions, x => x.Key == key);
        if (a.Key == null) return '?';
        if (Settings.Current.HotkeyKeys.TryGetValue(key, out var v) && v.Length == 1 && (char.IsAsciiLetterUpper(v[0]) || char.IsAsciiDigit(v[0]))) return v[0];
        return a.Default;
    }

    /// <summary>Tulisan tombol pintas, misalnya "Ctrl+Alt+A".</summary>
    public static string Text(string key, bool spaced = false)
    {
        char c = KeyFor(key);
        string k = c == ' ' ? (L.En ? "Space" : "Spasi") : c.ToString();
        return spaced ? "Ctrl + Alt + " + k : "Ctrl+Alt+" + k;
    }

    /// <summary>
    /// Ganti tulisan tombol pintas bawaan di sebuah teks dengan huruf yang dipilih pengguna,
    /// supaya menu dan petunjuk tetap benar setelah huruf diganti.
    /// </summary>
    public static string Fix(string s)
    {
        if (Settings.Current.HotkeyKeys.Count == 0 || s.IndexOf("Alt", StringComparison.Ordinal) < 0) return s;
        return System.Text.RegularExpressions.Regex.Replace(s, @"Ctrl(\s?\+\s?)Alt(\s?\+\s?)([A-Z])\b", m =>
        {
            char d = m.Groups[3].Value[0];
            var a = Array.Find(Actions, x => x.Default == d);
            if (a.Key == null) return m.Value;
            return "Ctrl" + m.Groups[1].Value + "Alt" + m.Groups[2].Value + KeyFor(a.Key);
        });
    }

#if WINDOWS
    private static uint _threadId;
    private static Action?[] _handlers = new Action?[17];
#endif

    /// <summary>Pasang ulang semua tombol pintas setelah hurufnya diganti.</summary>
    public static void Reapply()
    {
#if WINDOWS
        if (_threadId != 0) PostThreadMessage(_threadId, 0x8000 + 7, UIntPtr.Zero, IntPtr.Zero);
#endif
    }

    public static void Start(Action onPressed, Action? onMic = null, Action? onClip = null, Action? onFocus = null, Action? onNote = null, Action? onControl = null)
    {
#if WINDOWS
        _handlers = new[] { null, onPressed, onMic, onClip, onFocus, onNote, onControl, OnOpen, OnPick, OnHistory, OnStopwatch, OnTimer, OnCalendar, OnSongs, OnActivities, OnMonitor, OnLauncher };
        var ready = new ManualResetEventSlim();
        var t = new Thread(() =>
        {
            const uint WM_HOTKEY = 0x0312, WM_REAPPLY = 0x8000 + 7;
            _threadId = GetCurrentThreadId();
            RegisterAll();
            ready.Set();
            while (GetMessage(out var msg, IntPtr.Zero, 0, 0) > 0)
            {
                if (msg.message == WM_REAPPLY) { RegisterAll(); continue; }
                if (msg.message != WM_HOTKEY) continue;
                int id = (int)msg.wParam;
                if (id > 0 && id < _handlers.Length) _handlers[id]?.Invoke();
            }
        }) { IsBackground = true, Name = "ByteIsland.Hotkey" };
        t.Start();
        ready.Wait(1000);
#endif
    }

#if WINDOWS
    private static void RegisterAll()
    {
        const uint MOD_ALT = 1, MOD_CONTROL = 2, MOD_NOREPEAT = 0x4000;
        foreach (var a in Actions)
        {
            UnregisterHotKey(IntPtr.Zero, a.Id);
            Failed.TryRemove(a.Key, out _);
            if (_handlers[a.Id] == null) continue;
            char c = KeyFor(a.Key);
            // Huruf yang sama untuk dua tindakan: yang kedua tidak dipasang.
            bool dup = Array.Exists(Actions, x => x.Id < a.Id && _handlers[x.Id] != null && KeyFor(x.Key) == c);
            bool ok = !dup && RegisterHotKey(IntPtr.Zero, a.Id, MOD_CONTROL | MOD_ALT | MOD_NOREPEAT, c == ' ' ? 0x20u : c);
            if (!ok) Failed[a.Key] = true;
            switch (a.Id)
            {
                case 1: Registered = ok; break;
                case 2: MicRegistered = ok; break;
                case 3: ClipRegistered = ok; break;
                case 4: FocusRegistered = ok; break;
                case 5: NoteRegistered = ok; break;
                case 6: ControlRegistered = ok; break;
                case 7: OpenRegistered = ok; break;
                case 8: PickRegistered = ok; break;
                case 9: HistoryRegistered = ok; break;
            }
        }
    }

    [DllImport("user32.dll")] private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
    [DllImport("user32.dll")] private static extern bool PostThreadMessage(uint idThread, uint msg, UIntPtr wParam, IntPtr lParam);
    [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();
#endif

#if WINDOWS
    [StructLayout(LayoutKind.Sequential)]
    private struct MSG
    {
        public IntPtr hwnd;
        public uint message;
        public UIntPtr wParam;
        public IntPtr lParam;
        public uint time;
        public int ptX, ptY;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll")]
    private static extern int GetMessage(out MSG lpMsg, IntPtr hWnd, uint wMsgFilterMin, uint wMsgFilterMax);
#endif
}
