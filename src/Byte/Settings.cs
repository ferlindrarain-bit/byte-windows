using System;
using System.IO;
using System.Text.Json;

namespace ByteIsland;

/// <summary>Pengaturan yang disimpan di %APPDATA%\Byte\settings.json.</summary>
public sealed class Settings
{
    public bool LyricsEnabled { get; set; } = true;
    public bool AutoHide { get; set; } = true;
    /// <summary>Gaya gerak: "Lembut", "Normal" atau "Cepat".</summary>
    public string Motion { get; set; } = "Lembut";
    public bool MeasureSmoothness { get; set; }

    /// <summary>Ukuran pulau: "Kecil", "Normal" atau "Besar".</summary>
    public string Size { get; set; } = "Normal";
    /// <summary>Jarak pulau dari tepi atas layar, dalam piksel (0 sampai 40).</summary>
    public double TopGap { get; set; } = 6;
    public bool PrivacyIndicator { get; set; } = true;
    public bool InternetNotice { get; set; } = true;
    public bool BatteryNotice { get; set; } = true;
    public bool VolumePopup { get; set; } = true;
    public bool WheelVolume { get; set; } = true;
    public bool AccentFromArt { get; set; } = true;
    public bool TimerSound { get; set; } = true;
    public bool FirstRunDone { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    public double Scale => Size switch { "Kecil" => 0.88, "Besar" => 1.16, _ => 1.0 };

    public static Settings Current { get; private set; } = new();
    public static event Action? Changed;

    public static string Folder =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData, Environment.SpecialFolderOption.DoNotVerify), "Byte");
    private static string FilePath => Path.Combine(Folder, "settings.json");

    /// <summary>Kembali ke pengaturan awal (belum disimpan).</summary>
    public static void Reset() => Current = new Settings();

    public static void Load()
    {
        try
        {
            if (File.Exists(FilePath))
                Current = JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new Settings();
            Current.TopGap = Math.Clamp(Current.TopGap, 0, 40);
        }
        catch { Current = new Settings(); }
    }

    public static void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(Current, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch { }
        Changed?.Invoke();
    }
}
