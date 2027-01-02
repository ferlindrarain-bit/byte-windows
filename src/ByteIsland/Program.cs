using System;
using System.Threading;
using Avalonia;

namespace ByteIsland;

internal static class Program
{
    private static Mutex? _mutex;

#if WINDOWS
    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    private static extern int MessageBoxW(IntPtr hWnd, string text, string caption, uint type);
#endif

    // Sejak 6.0.2 namanya ByteIsland. Kalau yang masih berjalan ternyata Byte lama,
    // beri tahu supaya ByteIsland tidak tampak diam saja.
    private static void TellOldByteRunning()
    {
#if WINDOWS
        try
        {
            var old = System.Diagnostics.Process.GetProcessesByName("Byte");
            if (old.Length == 0) return;
            foreach (var p in old) p.Dispose();
            bool id = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "id";
            MessageBoxW(IntPtr.Zero,
                id ? "Byte versi lama masih berjalan. Keluar dari Byte lewat ikonnya di dekat jam, lalu buka ByteIsland lagi. Pengaturanmu akan ikut pindah."
                   : "The old Byte app is still running. Quit Byte from its icon near the clock, then open ByteIsland again. Your settings will move over.",
                "ByteIsland", 0x40 /* MB_ICONINFORMATION */);
        }
        catch { }
#endif
    }

    [STAThread]
    public static void Main(string[] args)
    {
        // API baris perintah (6.0): tulis file aktivitas atau pemberitahuan, lalu langsung keluar.
        if (Services.ActivityApi.IsCli(args)) { Environment.ExitCode = Services.ActivityApi.RunCli(args); return; }

        // Hanya boleh satu ByteIsland (atau Byte lama) yang berjalan.
        _mutex = new Mutex(true, "Byte.SingleInstance.7d2f", out bool isNew);
        if (!isNew)
        {
            // Setelah pembaruan, Byte lama masih menutup diri sebentar: tunggu dulu.
            if (Array.IndexOf(args, Services.Updater.UpdatedArg) < 0) { TellOldByteRunning(); return; }
            try { if (!_mutex.WaitOne(TimeSpan.FromSeconds(20))) return; }
            catch (AbandonedMutexException) { }
        }

        Services.CrashLog.Install();
        try
        {
            BuildAvaloniaApp().StartWithClassicDesktopLifetime(args, Avalonia.Controls.ShutdownMode.OnExplicitShutdown);
        }
        catch (Exception ex)
        {
            Services.CrashLog.Write("ByteIsland berhenti", ex);
            TryRestart(args);
            throw;
        }
    }

    /// <summary>
    /// Setelah berhenti karena galat, Byte dijalankan ulang sekali. Kalau galat terjadi kurang dari satu menit
    /// setelah mulai, atau ini sudah hasil mulai ulang, Byte tidak dijalankan lagi supaya tidak berulang-ulang.
    /// </summary>
    private static void TryRestart(string[] args)
    {
        try
        {
            if (Array.IndexOf(args, RestartedArg) >= 0) return;
            if ((DateTime.Now - System.Diagnostics.Process.GetCurrentProcess().StartTime).TotalSeconds < 60) return;
            var exe = Environment.ProcessPath;
            if (string.IsNullOrEmpty(exe) || !exe.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) return;
            try { _mutex?.ReleaseMutex(); } catch { }
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(exe, RestartedArg) { UseShellExecute = false });
        }
        catch { }
    }

    public const string RestartedArg = "--restarted";

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UsePlatformDetect()
            // Windows: pakai penggabung gambar milik sistem (paling halus untuk jendela transparan),
            // dengan cadangan kalau tidak tersedia.
            .With(new Win32PlatformOptions
            {
                CompositionMode = new[]
                {
                    Win32CompositionMode.WinUIComposition,
                    Win32CompositionMode.DirectComposition,
                    Win32CompositionMode.RedirectionSurface,
                },
                RenderingMode = new[] { Win32RenderingMode.AngleEgl, Win32RenderingMode.Software },
            })
            .WithInterFont()
            .LogToTrace();
}
