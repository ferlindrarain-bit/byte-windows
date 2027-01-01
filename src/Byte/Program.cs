using System;
using System.Threading;
using Avalonia;

namespace ByteIsland;

internal static class Program
{
    private static Mutex? _mutex;

    [STAThread]
    public static void Main(string[] args)
    {
        // API baris perintah (6.0): tulis file aktivitas atau pemberitahuan, lalu langsung keluar.
        if (Services.ActivityApi.IsCli(args)) { Environment.ExitCode = Services.ActivityApi.RunCli(args); return; }

        // Hanya boleh satu Byte yang berjalan.
        _mutex = new Mutex(true, "Byte.SingleInstance.7d2f", out bool isNew);
        if (!isNew)
        {
            // Setelah pembaruan, Byte lama masih menutup diri sebentar: tunggu dulu.
            if (Array.IndexOf(args, Services.Updater.UpdatedArg) < 0) return;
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
            Services.CrashLog.Write("Byte berhenti", ex);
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
