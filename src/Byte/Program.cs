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
            throw;
        }
    }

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
