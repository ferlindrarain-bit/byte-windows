using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace ByteIsland.Services;

/// <summary>
/// Tombol pintas global: Ctrl+Alt+B (sembunyikan), Ctrl+Alt+M (bisukan mikrofon), Ctrl+Alt+V (riwayat salinan), Ctrl+Alt+F (fokus), dan Ctrl+Alt+N (catatan). Didengarkan di utas sendiri supaya tidak mengganggu tampilan.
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
    public static Action? OnOpen, OnPick, OnHistory, OnStopwatch, OnTimer, OnCalendar, OnSongs, OnActivities, OnMonitor;

    public static void Start(Action onPressed, Action? onMic = null, Action? onClip = null, Action? onFocus = null, Action? onNote = null, Action? onControl = null)
    {
#if WINDOWS
        var ready = new ManualResetEventSlim();
        var t = new Thread(() =>
        {
            const uint MOD_ALT = 1, MOD_CONTROL = 2, MOD_NOREPEAT = 0x4000, VK_B = 0x42, VK_M = 0x4D, VK_V = 0x56, VK_F = 0x46, VK_N = 0x4E, VK_C = 0x43, WM_HOTKEY = 0x0312;
            Registered = RegisterHotKey(IntPtr.Zero, 1, MOD_CONTROL | MOD_ALT | MOD_NOREPEAT, VK_B);
            if (onMic != null) MicRegistered = RegisterHotKey(IntPtr.Zero, 2, MOD_CONTROL | MOD_ALT | MOD_NOREPEAT, VK_M);
            if (onClip != null) ClipRegistered = RegisterHotKey(IntPtr.Zero, 3, MOD_CONTROL | MOD_ALT | MOD_NOREPEAT, VK_V);
            if (onFocus != null) FocusRegistered = RegisterHotKey(IntPtr.Zero, 4, MOD_CONTROL | MOD_ALT | MOD_NOREPEAT, VK_F);
            if (onNote != null) NoteRegistered = RegisterHotKey(IntPtr.Zero, 5, MOD_CONTROL | MOD_ALT | MOD_NOREPEAT, VK_N);
            if (onControl != null) ControlRegistered = RegisterHotKey(IntPtr.Zero, 6, MOD_CONTROL | MOD_ALT | MOD_NOREPEAT, VK_C);
            // Baru di 3.0: Ctrl+Alt+Spasi (buka pulau), Ctrl+Alt+P (pengambil warna), Ctrl+Alt+H (riwayat pemberitahuan).
            if (OnOpen != null) OpenRegistered = RegisterHotKey(IntPtr.Zero, 7, MOD_CONTROL | MOD_ALT | MOD_NOREPEAT, 0x20);
            if (OnPick != null) PickRegistered = RegisterHotKey(IntPtr.Zero, 8, MOD_CONTROL | MOD_ALT | MOD_NOREPEAT, 0x50);
            if (OnHistory != null) HistoryRegistered = RegisterHotKey(IntPtr.Zero, 9, MOD_CONTROL | MOD_ALT | MOD_NOREPEAT, 0x48);
            // Baru di 4.0: Ctrl+Alt+S (stopwatch) dan Ctrl+Alt+T (timer cepat).
            if (OnStopwatch != null) RegisterHotKey(IntPtr.Zero, 10, MOD_CONTROL | MOD_ALT | MOD_NOREPEAT, 0x53);
            if (OnTimer != null) RegisterHotKey(IntPtr.Zero, 11, MOD_CONTROL | MOD_ALT | MOD_NOREPEAT, 0x54);
            // Baru di 5.0: Ctrl+Alt+K (kalender) dan Ctrl+Alt+L (lagu hari ini).
            if (OnCalendar != null) RegisterHotKey(IntPtr.Zero, 12, MOD_CONTROL | MOD_ALT | MOD_NOREPEAT, 0x4B);
            if (OnSongs != null) RegisterHotKey(IntPtr.Zero, 13, MOD_CONTROL | MOD_ALT | MOD_NOREPEAT, 0x4C);
            // Baru di 6.0: Ctrl+Alt+A (daftar aktivitas) dan Ctrl+Alt+G (pemantau sistem).
            if (OnActivities != null) RegisterHotKey(IntPtr.Zero, 14, MOD_CONTROL | MOD_ALT | MOD_NOREPEAT, 0x41);
            if (OnMonitor != null) RegisterHotKey(IntPtr.Zero, 15, MOD_CONTROL | MOD_ALT | MOD_NOREPEAT, 0x47);
            ready.Set();
            if (!Registered && !MicRegistered && !ClipRegistered && !FocusRegistered && !NoteRegistered && !ControlRegistered && !OpenRegistered && !PickRegistered && !HistoryRegistered) return;
            while (GetMessage(out var msg, IntPtr.Zero, 0, 0) > 0)
            {
                if (msg.message != WM_HOTKEY) continue;
                if (msg.wParam == (UIntPtr)2) onMic?.Invoke();
                else if (msg.wParam == (UIntPtr)3) onClip?.Invoke();
                else if (msg.wParam == (UIntPtr)4) onFocus?.Invoke();
                else if (msg.wParam == (UIntPtr)5) onNote?.Invoke();
                else if (msg.wParam == (UIntPtr)6) onControl?.Invoke();
                else if (msg.wParam == (UIntPtr)7) OnOpen?.Invoke();
                else if (msg.wParam == (UIntPtr)8) OnPick?.Invoke();
                else if (msg.wParam == (UIntPtr)9) OnHistory?.Invoke();
                else if (msg.wParam == (UIntPtr)10) OnStopwatch?.Invoke();
                else if (msg.wParam == (UIntPtr)11) OnTimer?.Invoke();
                else if (msg.wParam == (UIntPtr)12) OnCalendar?.Invoke();
                else if (msg.wParam == (UIntPtr)13) OnSongs?.Invoke();
                else if (msg.wParam == (UIntPtr)14) OnActivities?.Invoke();
                else if (msg.wParam == (UIntPtr)15) OnMonitor?.Invoke();
                else onPressed();
            }
        }) { IsBackground = true, Name = "ByteIsland.Hotkey" };
        t.Start();
        ready.Wait(1000);
#endif
    }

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
