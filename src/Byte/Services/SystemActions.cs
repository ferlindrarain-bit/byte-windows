using System;
using System.Diagnostics;

namespace ByteIsland.Services;

/// <summary>Tindakan cepat dari menu pulau: mode gelap, kunci layar, tangkapan layar, buka aplikasi musik.</summary>
public static class SystemActions
{
    /// <summary>True kalau Windows sedang memakai mode gelap untuk aplikasi.</summary>
    public static bool IsDark()
    {
#if WINDOWS
        try
        {
            using var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return k?.GetValue("AppsUseLightTheme") is int v && v == 0;
        }
        catch { }
#endif
        return true;
    }

    /// <summary>Ganti Windows antara mode gelap dan terang (aplikasi dan taskbar).</summary>
    public static void ToggleDarkMode()
    {
#if WINDOWS
        try
        {
            int light = IsDark() ? 1 : 0;
            using var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            k.SetValue("AppsUseLightTheme", light, Microsoft.Win32.RegistryValueKind.DWord);
            k.SetValue("SystemUsesLightTheme", light, Microsoft.Win32.RegistryValueKind.DWord);
            // Beri tahu aplikasi lain supaya ikut berganti.
            Native.SendMessageTimeout(new IntPtr(0xFFFF), 0x001A, IntPtr.Zero, "ImmersiveColorSet", 2, 300, out _);
        }
        catch (Exception ex) { CrashLog.Write("Mode gelap", ex); }
#endif
    }

    /// <summary>Jalankan program bawaan Windows (Pengelola Tugas, panel suara). Hanya nama tetap dari kode Byte.</summary>
    public static void Run(string exe, string? args = null)
    {
        if (!OperatingSystem.IsWindows()) return;
        try { Process.Start(new ProcessStartInfo(exe, args ?? "") { UseShellExecute = true }); }
        catch (Exception ex) { CrashLog.Write("Jalankan " + exe, ex); }
    }

    public static void LockScreen()
    {
#if WINDOWS
        try { Native.LockWorkStation(); } catch { }
#endif
    }

    /// <summary>Buka alat tangkapan layar Windows (sama dengan Win+Shift+S).</summary>
    public static void Snip()
    {
#if WINDOWS
        try { Process.Start(new ProcessStartInfo("ms-screenclip:") { UseShellExecute = true }); } catch { }
#endif
    }

    /// <summary>
    /// Bawa aplikasi pemutar musik ke depan. Aplikasi dari Store dibuka lewat kodenya,
    /// aplikasi biasa lewat jendela utamanya. Kalau tidak ketemu, tidak terjadi apa-apa.
    /// </summary>
    public static bool OpenPlayer(string appId)
    {
#if WINDOWS
        if (string.IsNullOrWhiteSpace(appId)) return false;
        try
        {
            if (appId.Contains('!') && !appId.Contains('\\') && !appId.Contains('/'))
            {
                Process.Start(new ProcessStartInfo("explorer.exe", "shell:AppsFolder\\" + appId) { UseShellExecute = false });
                return true;
            }
            string name = appId;
            int slash = name.LastIndexOfAny(new[] { '\\', '/' });
            if (slash >= 0) name = name[(slash + 1)..];
            if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) name = name[..^4];
            foreach (var p in Process.GetProcessesByName(name))
            {
                try
                {
                    var h = p.MainWindowHandle;
                    if (h == IntPtr.Zero) continue;
                    if (Native.IsIconic(h)) Native.ShowWindow(h, 9 /*SW_RESTORE*/);
                    Native.SetForegroundWindow(h);
                    return true;
                }
                finally { p.Dispose(); }
            }
        }
        catch { }
#endif
        return false;
    }
}
