using System;
using System.Runtime.InteropServices;
using Avalonia.Media;

namespace ByteIsland.Services;

/// <summary>Pengaturan tampilan Windows yang diikuti Byte: warna aksen, efek animasi, dan hemat baterai.</summary>
public static class WinLook
{
    /// <summary>Warna aksen Windows (Pengaturan, Personalisasi, Warna). Null kalau tidak terbaca.</summary>
    public static Color? Accent()
    {
        if (!OperatingSystem.IsWindows()) return null;
        try
        {
            using var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\DWM");
            if (k?.GetValue("AccentColor") is int v)
            {
                // Disimpan sebagai ABGR.
                byte r = (byte)(v & 0xFF), g = (byte)((v >> 8) & 0xFF), b = (byte)((v >> 16) & 0xFF);
                return Color.FromRgb(r, g, b);
            }
        }
        catch { }
        return null;
    }

    /// <summary>True kalau "Efek animasi" Windows dimatikan, atau Penghemat baterai sedang aktif.</summary>
    public static bool PreferCalm()
    {
        if (!OperatingSystem.IsWindows()) return Environment.GetEnvironmentVariable("BYTE_DEMO_CALM") == "1";
        try
        {
            bool anim = true;
            if (SystemParametersInfo(0x1042 /*SPI_GETCLIENTAREAANIMATION*/, 0, ref anim, 0) && !anim) return true;
            if (GetSystemPowerStatus(out var s) && (s.SystemStatusFlag & 1) != 0) return true;
        }
        catch { }
        return false;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PowerStatus
    {
        public byte ACLineStatus, BatteryFlag, BatteryLifePercent, SystemStatusFlag;
        public int BatteryLifeTime, BatteryFullLifeTime;
    }

    [DllImport("kernel32.dll")]
    private static extern bool GetSystemPowerStatus(out PowerStatus s);

    [DllImport("user32.dll")]
    private static extern bool SystemParametersInfo(uint action, uint param, ref bool value, uint winIni);
}
