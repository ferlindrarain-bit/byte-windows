using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace ByteIsland.Services;

/// <summary>
/// Tombol pintas global: Ctrl+Alt+B (sembunyikan), Ctrl+Alt+M (bisukan mikrofon), dan Ctrl+Alt+V (riwayat salinan). Didengarkan di utas sendiri supaya tidak mengganggu tampilan.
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

    public static void Start(Action onPressed, Action? onMic = null, Action? onClip = null, Action? onFocus = null)
    {
#if WINDOWS
        var ready = new ManualResetEventSlim();
        var t = new Thread(() =>
        {
            const uint MOD_ALT = 1, MOD_CONTROL = 2, MOD_NOREPEAT = 0x4000, VK_B = 0x42, VK_M = 0x4D, VK_V = 0x56, VK_F = 0x46, WM_HOTKEY = 0x0312;
            Registered = RegisterHotKey(IntPtr.Zero, 1, MOD_CONTROL | MOD_ALT | MOD_NOREPEAT, VK_B);
            if (onMic != null) MicRegistered = RegisterHotKey(IntPtr.Zero, 2, MOD_CONTROL | MOD_ALT | MOD_NOREPEAT, VK_M);
            if (onClip != null) ClipRegistered = RegisterHotKey(IntPtr.Zero, 3, MOD_CONTROL | MOD_ALT | MOD_NOREPEAT, VK_V);
            if (onFocus != null) FocusRegistered = RegisterHotKey(IntPtr.Zero, 4, MOD_CONTROL | MOD_ALT | MOD_NOREPEAT, VK_F);
            ready.Set();
            if (!Registered && !MicRegistered && !ClipRegistered && !FocusRegistered) return;
            while (GetMessage(out var msg, IntPtr.Zero, 0, 0) > 0)
            {
                if (msg.message != WM_HOTKEY) continue;
                if (msg.wParam == (UIntPtr)2) onMic?.Invoke();
                else if (msg.wParam == (UIntPtr)3) onClip?.Invoke();
                else if (msg.wParam == (UIntPtr)4) onFocus?.Invoke();
                else onPressed();
            }
        }) { IsBackground = true, Name = "Byte.Hotkey" };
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
