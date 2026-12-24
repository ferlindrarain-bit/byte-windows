using System;
using System.IO;
using System.Text.Json;

namespace ByteIsland;

/// <summary>Pengaturan yang disimpan di %APPDATA%\Byte\settings.json.</summary>
public sealed class Settings
{
    public bool LyricsEnabled { get; set; } = true;
    public bool AutoHide { get; set; } = true;
    /// <summary>"smart": menyingkir hanya kalau ada isi di belakang pulau. "always": setiap jendela yang menempel di atas.</summary>
    public string CoverMode { get; set; } = "smart";
    /// <summary>Sapaan "Hello" saat HP tersambung lewat Bluetooth.</summary>
    public bool PhoneHello { get; set; } = true;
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

    // ---- Baru di 1.2 ----
    public bool DownloadNotice { get; set; } = true;
    public bool ScreenshotNotice { get; set; } = true;
    public bool ClipboardNotice { get; set; } = true;
    public bool DeviceNotice { get; set; } = true;
    /// <summary>Batang equalizer mengikuti keras-pelannya suara yang sebenarnya.</summary>
    public bool EqFollowsSound { get; set; } = true;
    /// <summary>Warna pulau: black, graphite, midnight, plum.</summary>
    public string? IslandColor { get; set; } = "black";
    /// <summary>Garis tepi tipis berwarna mengikuti lagu.</summary>
    public bool ColorEdge { get; set; }
    public bool ChargingGlow { get; set; } = true;
    public bool CheckUpdates { get; set; } = true;
    public DateTime LastUpdateCheck { get; set; }
    /// <summary>Layar tempat pulau tampil: 0 = layar utama, 1 dan seterusnya = urutan layar.</summary>
    public int Monitor { get; set; }
    /// <summary>Jangan Ganggu aktif sampai waktu ini (waktu lokal). Null = mati.</summary>
    public DateTime? DndUntil { get; set; }

    // ---- Baru di 1.3 ----
    /// <summary>Bahasa tampilan: "auto", "id" atau "en".</summary>
    public string? Language { get; set; }

    // ---- Baru di 1.5 ----
    /// <summary>Rak file: seret file ke pulau untuk disimpan sementara.</summary>
    public bool ShelfEnabled { get; set; } = true;
    /// <summary>Tombol bisukan mikrofon di pulau dan pada pemberitahuan mikrofon.</summary>
    public bool MicControls { get; set; } = true;
    /// <summary>Lama sesi fokus dan istirahat, dalam menit (25+5, 45+10, atau 50+10).</summary>
    public int FocusMinutes { get; set; } = 25;
    public int BreakMinutes { get; set; } = 5;
    /// <summary>Jangan Ganggu otomatis selama sesi fokus.</summary>
    public bool FocusDnd { get; set; } = true;

    // ---- Baru di 1.6 ----
    /// <summary>Geser pulau ke kiri atau kanan untuk ganti lagu.</summary>
    public bool SwipeTracks { get; set; } = true;
    /// <summary>Cuaca di pulau. Hanya jalan kalau kota sudah dipilih.</summary>
    public bool WeatherEnabled { get; set; } = true;
    /// <summary>Nama kota yang dipilih, seperti yang ditampilkan (misalnya "Bandung, Indonesia").</summary>
    public string? WeatherPlace { get; set; }
    public double WeatherLat { get; set; }
    public double WeatherLon { get; set; }
    /// <summary>Satuan suhu: "c" atau "f".</summary>
    public string? WeatherUnit { get; set; } = "c";

    // ---- Baru di 1.7 ----
    /// <summary>Riwayat salinan: teks yang disalin disimpan di memori selama Byte berjalan. Mati dari awal.</summary>
    public bool ClipHistory { get; set; }
    /// <summary>Pemakaian prosesor dan memori saat pulau terbuka.</summary>
    public bool ShowStats { get; set; } = true;
    /// <summary>Hitung mundur ke satu acara, misalnya "Libur akhir tahun".</summary>
    public string? CountdownName { get; set; }
    public DateTime? CountdownDate { get; set; }
    public DateTime LastCountdownNotice { get; set; }
    /// <summary>Pengingat istirahatkan mata (tiap 20 menit) dan minum air (tiap jam).</summary>
    public bool EyeReminder { get; set; }
    public bool WaterReminder { get; set; }

    // ---- Baru di 1.8 ----
    public bool DriveNotice { get; set; } = true;
    public bool DiskNotice { get; set; } = true;
    public DateTime LastDiskNotice { get; set; }
    public bool RainAlert { get; set; } = true;
    public bool ShowSeconds { get; set; }
    /// <summary>Format jam: "24" atau "12".</summary>
    public string? ClockFormat { get; set; } = "24";
    /// <summary>Tanggal pendek di samping jam saat pulau kecil.</summary>
    public bool CompactDate { get; set; }
    /// <summary>Ikuti pengaturan "efek animasi" Windows dan mode hemat baterai.</summary>
    public bool FollowWindowsMotion { get; set; } = true;
    /// <summary>Garis tepi berwarna memakai warna aksen Windows (bukan warna lagu).</summary>
    public bool EdgeWindows { get; set; }

    // ---- Baru di 2.0 ----
    /// <summary>Jeda sebelum pulau terbuka saat kursor di atasnya, dalam milidetik (0, 300, atau 600).</summary>
    public int HoverDelay { get; set; }
    /// <summary>Lama timer yang bisa diatur dengan roda mouse (1 sampai 180 menit).</summary>
    public int TimerMinutes { get; set; } = 5;
    /// <summary>Zona waktu jam kedua (kode IANA, misalnya Asia/Tokyo), atau kosong.</summary>
    public string? SecondZone { get; set; }
    public string? SecondZoneName { get; set; }
    /// <summary>Jangan Ganggu otomatis setiap hari dari jam DndFrom sampai DndTo.</summary>
    public bool DndSchedule { get; set; }
    public int DndFrom { get; set; } = 22;
    public int DndTo { get; set; } = 7;
    public bool KeyboardNotice { get; set; } = true;
    public bool SaverNotice { get; set; } = true;
    public bool MicMeter { get; set; } = true;
    public bool CompactProgress { get; set; } = true;
    public bool AmbientArt { get; set; } = true;
    public bool KaraokeLyrics { get; set; } = true;
    public bool NotesEnabled { get; set; } = true;
    // ---- Baru di 2.1 ----
    public bool HourlyForecast { get; set; } = true;
    /// <summary>Jangan Ganggu otomatis selama kamera dipakai (misalnya saat rapat video).</summary>
    public bool CameraDnd { get; set; }
    public bool DownloadProgress { get; set; } = true;
    /// <summary>Aplikasi dan folder favorit di Pusat Kontrol (paling banyak 6).</summary>
    public System.Collections.Generic.List<string> Pins { get; set; } = new();
    /// <summary>Versi Byte terakhir yang dijalankan, untuk kabar "apa yang baru".</summary>
    public string? LastVersion { get; set; }

    // ---- Baru di 3.0 ----
    public bool PrayerTimes { get; set; }
    public bool PrayerReminder { get; set; } = true;
    public bool SunTimes { get; set; } = true;
    public bool WeatherDetails { get; set; } = true;
    public bool UvAlert { get; set; } = true;
    public DateTime LastUvAlert { get; set; }
    public bool HourChime { get; set; }
    public bool StretchReminder { get; set; }
    public int Timer2Minutes { get; set; } = 15;
    public string Accent { get; set; } = "auto";
    public int OffsetX { get; set; }
    public int LowBattery { get; set; } = 20;
    public bool StartHidden { get; set; }
    public System.Collections.Generic.List<string> HideApps { get; set; } = new();
    public int ClipCount { get; set; } = 6;
    public bool MorningGreeting { get; set; } = true;
    public DateTime LastGreeting { get; set; }
    public string NoticeLength { get; set; } = "normal";
    public System.Collections.Generic.Dictionary<string, int> FocusLog { get; set; } = new();
    public bool LongPressControl { get; set; } = true;

    /// <summary>Jangan Ganggu terjadwal dimatikan sampai waktu ini (dari menu).</summary>
    public DateTime? DndOffUntil { get; set; }

    /// <summary>Akhir jadwal Jangan Ganggu yang sedang berlaku.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public DateTime ScheduleEnd
    {
        get
        {
            var t = DateTime.Today.AddHours(DndTo);
            return t > DateTime.Now ? t : t.AddDays(1);
        }
    }

    /// <summary>Jangan Ganggu sedang berlaku, manual atau terjadwal.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool QuietNow => DndActive || DndScheduledNow;

    /// <summary>Jangan Ganggu terjadwal sedang berlaku sekarang.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool DndScheduledNow
    {
        get
        {
            if (!DndSchedule || DndFrom == DndTo) return false;
            if (DndOffUntil is { } off && off > DateTime.Now) return false;
            int h = DateTime.Now.Hour;
            return DndFrom < DndTo ? h >= DndFrom && h < DndTo : h >= DndFrom || h < DndTo;
        }
    }

    [System.Text.Json.Serialization.JsonIgnore]
    public bool CountdownActive => !string.IsNullOrWhiteSpace(CountdownName) && CountdownDate is { } d && d.Date >= DateTime.Today;

    [System.Text.Json.Serialization.JsonIgnore]
    public bool WeatherReady => WeatherEnabled && !string.IsNullOrEmpty(WeatherPlace)
                                && Math.Abs(WeatherLat) <= 90 && Math.Abs(WeatherLon) <= 180;

    /// <summary>Pengali lama pemberitahuan tampil.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public double NoticeScale => NoticeLength switch { "short" => 0.7, "long" => 1.5, _ => 1.0 };

    [System.Text.Json.Serialization.JsonIgnore]
    public bool DndActive => DndUntil is { } u && u > DateTime.Now;

    [System.Text.Json.Serialization.JsonIgnore]
    public double Scale => Size switch { "Kecil" => 0.88, "Besar" => 1.16, _ => 1.0 };

    public static Settings Current { get; private set; } = new();
    public static event Action? Changed;

    public static string Folder =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData, Environment.SpecialFolderOption.DoNotVerify), "Byte");
    private static string FilePath => Path.Combine(Folder, "settings.json");

    /// <summary>Kembali ke pengaturan awal (belum disimpan).</summary>
    public static void Reset() => Current = new Settings { Language = Current.Language, FirstRunDone = Current.FirstRunDone };

    public static void Load()
    {
        try
        {
            if (File.Exists(FilePath))
                Current = JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new Settings();
            Current.TopGap = Math.Clamp(Current.TopGap, 0, 40);
            if (Current.Monitor < 0 || Current.Monitor > 8) Current.Monitor = 0;
            // Pengguna lama sudah terbiasa dengan bahasa Indonesia; pengguna baru mengikuti bahasa Windows.
            if (Current.Language is not ("auto" or "id" or "en"))
                Current.Language = Current.FirstRunDone ? "id" : "auto";
            if ((Current.FocusMinutes, Current.BreakMinutes) is not ((25, 5) or (45, 10) or (50, 10)))
                (Current.FocusMinutes, Current.BreakMinutes) = (25, 5);
            if (Current.CountdownName is { Length: > 40 } cn) Current.CountdownName = cn[..40];
            if (Current.ClockFormat is not ("24" or "12")) Current.ClockFormat = "24";
            if (Current.WeatherUnit is not ("c" or "f")) Current.WeatherUnit = "c";
            if (Current.HoverDelay is not (0 or 300 or 600 or -1)) Current.HoverDelay = 0;
            if (Current.CoverMode is not ("smart" or "always")) Current.CoverMode = "smart";
            Current.Pins ??= new();
            if (Current.Pins.Count > 8) Current.Pins = Current.Pins.GetRange(0, 8);
            Current.HideApps ??= new();
            Current.FocusLog ??= new();
            if (Current.Accent is not ("auto" or "violet" or "blue" or "green" or "orange" or "pink")) Current.Accent = "auto";
            if (Current.LowBattery is not (10 or 15 or 20 or 30)) Current.LowBattery = 20;
            if (Current.ClipCount is not (6 or 8 or 10)) Current.ClipCount = 6;
            if (Current.NoticeLength is not ("short" or "normal" or "long")) Current.NoticeLength = "normal";
            if (Current.OffsetX is not (-240 or -120 or 0 or 120 or 240)) Current.OffsetX = 0;
            Current.Timer2Minutes = Math.Clamp(Current.Timer2Minutes, 1, 180);
            Current.TimerMinutes = Math.Clamp(Current.TimerMinutes, 1, 180);
            Current.DndFrom = Math.Clamp(Current.DndFrom, 0, 23);
            Current.DndTo = Math.Clamp(Current.DndTo, 0, 23);
            if (Current.IslandColor is not ("black" or "graphite" or "midnight" or "plum")) Current.IslandColor = "black";
        }
        catch { Current = new Settings(); }
    }

    /// <summary>Pulihkan pengaturan dari cadangan. Mengembalikan false kalau isinya bukan pengaturan Byte.</summary>
    public static bool Import(string json)
    {
        try
        {
            using (var doc = JsonDocument.Parse(json))
                if (doc.RootElement.ValueKind != JsonValueKind.Object || !doc.RootElement.TryGetProperty("FirstRunDone", out _)) return false;
            var s = JsonSerializer.Deserialize<Settings>(json);
            if (s == null) return false;
            var keepDnd = Current.DndUntil;
            Directory.CreateDirectory(Folder);
            File.WriteAllText(FilePath, json);
            Load();
            Current.DndUntil = keepDnd;
            Save();
            return true;
        }
        catch { return false; }
    }

    /// <summary>Isi pengaturan saat ini, untuk dicadangkan.</summary>
    public static string Export() => JsonSerializer.Serialize(Current, new JsonSerializerOptions { WriteIndented = true });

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
