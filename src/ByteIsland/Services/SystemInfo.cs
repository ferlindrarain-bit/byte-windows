using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace ByteIsland.Services;

/// <summary>Keterangan perangkat untuk pemantau sistem (7.0). Semua dibaca dari komputer ini saja.</summary>
public sealed record HardwareInfo(string? Cpu, string? Gpu, string? Os, double RamTotalGb);

/// <summary>Satu drive: huruf, nama, sisa dan total ruang.</summary>
public sealed record DriveSpace(string Letter, string Label, double FreeGb, double TotalGb);

public static class SystemInfo
{
    private static HardwareInfo? _hw;
    private static Task? _reading;

    /// <summary>Untuk pratinjau: keterangan contoh, tanpa membaca perangkat.</summary>
    public static void UseSample(HardwareInfo hw, List<DriveSpace>? drives = null) { _hw = hw; _sampleDrives = drives; }
    private static List<DriveSpace>? _sampleDrives;

    /// <summary>Keterangan perangkat. Null selama masih dibaca (sekali saja, di utas latar).</summary>
    public static HardwareInfo? Hardware
    {
        get
        {
            if (_hw != null) return _hw;
            _reading ??= Task.Run(() => { try { _hw = Read(); } catch { _hw = new HardwareInfo(null, null, null, 0); } });
            return null;
        }
    }

    /// <summary>Sudah berapa lama komputer menyala sejak terakhir dinyalakan atau dimulai ulang.</summary>
    public static TimeSpan Uptime => TimeSpan.FromMilliseconds(Environment.TickCount64);

    public static string UptimeText(TimeSpan t)
    {
        if (t.TotalDays >= 1) return L.T($"{(int)t.TotalDays} hari {t.Hours} jam", $"{(int)t.TotalDays} d {t.Hours} h");
        if (t.TotalHours >= 1) return L.T($"{(int)t.TotalHours} jam {t.Minutes} menit", $"{(int)t.TotalHours} h {t.Minutes} min");
        return L.T($"{t.Minutes} menit", $"{t.Minutes} min");
    }

    /// <summary>Drive tetap (bukan flashdisk atau jaringan) yang siap dibaca.</summary>
    public static List<DriveSpace> Drives()
    {
        if (_sampleDrives != null) return _sampleDrives;
        var list = new List<DriveSpace>();
        try
        {
            foreach (var d in DriveInfo.GetDrives())
            {
                try
                {
                    if (d.DriveType != DriveType.Fixed || !d.IsReady || d.TotalSize <= 0) continue;
                    if (!OperatingSystem.IsWindows() && d.Name != "/") continue;
                    string letter = OperatingSystem.IsWindows() ? d.Name.TrimEnd('\\') : d.Name;
                    list.Add(new DriveSpace(letter, d.VolumeLabel ?? "", d.AvailableFreeSpace / 1073741824.0, d.TotalSize / 1073741824.0));
                }
                catch { }
            }
        }
        catch { }
        return list.Take(4).ToList();
    }

    private static HardwareInfo Read()
    {
        string? cpu = null, gpu = null, os = null;
        double ram = 0;
#if WINDOWS
        try
        {
            using var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0");
            cpu = (k?.GetValue("ProcessorNameString") as string)?.Trim();
        }
        catch { }
        try
        {
            using var s = new System.Management.ManagementObjectSearcher("SELECT Name, AdapterRAM FROM Win32_VideoController");
            var names = new List<string>();
            foreach (System.Management.ManagementObject o in s.Get())
                using (o) { var n = (o["Name"] as string)?.Trim(); if (!string.IsNullOrEmpty(n) && !n.Contains("Basic Display", StringComparison.OrdinalIgnoreCase) && !n.Contains("Remote", StringComparison.OrdinalIgnoreCase)) names.Add(n); }
            gpu = names.Count == 0 ? null : string.Join(" + ", names.Distinct());
        }
        catch { }
        try
        {
            using var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion");
            int build = int.TryParse(k?.GetValue("CurrentBuildNumber") as string, out var b) ? b : Environment.OSVersion.Version.Build;
            string name = build >= 22000 ? "Windows 11" : "Windows 10";
            string? ver = k?.GetValue("DisplayVersion") as string;
            os = ver != null ? $"{name} {ver}" : name;
        }
        catch { os = "Windows"; }
        try
        {
            var ms = new Native.MEMORYSTATUSEX { dwLength = (uint)System.Runtime.InteropServices.Marshal.SizeOf<Native.MEMORYSTATUSEX>() };
            if (Native.GlobalMemoryStatusEx(ref ms)) ram = ms.ullTotalPhys / 1073741824.0;
        }
        catch { }
#else
        try
        {
            var line = File.ReadLines("/proc/cpuinfo").FirstOrDefault(l => l.StartsWith("model name", StringComparison.Ordinal));
            cpu = line?.Split(':', 2)[1].Trim();
        }
        catch { }
        os = Environment.OSVersion.VersionString;
        ram = GC.GetGCMemoryInfo().TotalAvailableMemoryBytes / 1073741824.0;
#endif
        return new HardwareInfo(cpu, gpu, os, ram);
    }
}
