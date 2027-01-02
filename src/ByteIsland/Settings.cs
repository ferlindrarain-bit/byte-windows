using System.Linq;
using System.Collections.Generic;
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

    // ---------------- Byte 4.0 ----------------
    public int SleepMinutes { get; set; } = 30;
    public string LyricSize { get; set; } = "normal";
    public double LyricOffset { get; set; }
    public bool TrackNotice { get; set; } = true;
    public bool PauseOnLock { get; set; }
    public int WheelStep { get; set; } = 4;
    public bool ShowTotalTime { get; set; }
    public Dictionary<string, int> MusicLog { get; set; } = new();
    public bool HijriDate { get; set; }
    public bool Pasaran { get; set; }
    public bool AlarmOn { get; set; }
    public int AlarmHour { get; set; } = 5;
    public int AlarmMinute { get; set; } = 30;
    public bool AlarmWeekdays { get; set; }
    public DateTime LastAlarm { get; set; }
    public Dictionary<string, int> ScreenLog { get; set; } = new();
    public bool BedtimeOn { get; set; }
    public int BedtimeHour { get; set; } = 23;
    public DateTime LastBedtime { get; set; }
    /// <summary>Ringkasan fokus minggu lalu, tiap Senin pagi.</summary>
    public bool WeeklySummary { get; set; } = true;
    public DateTime LastWeekly { get; set; }
    /// <summary>Garis tepi terang supaya pulau jelas di latar putih.</summary>
    public bool HighContrast { get; set; }
    /// <summary>Animasi kecil saat Byte dibuka.</summary>
    public bool StartupAnim { get; set; } = true;
    public int ChargeLimit { get; set; }
    public bool AudioDeviceNotice { get; set; } = true;
    public bool WifiNotice { get; set; } = true;
    public int HistCount { get; set; } = 10;
    public bool NoticeSound { get; set; }
    public bool CapsBadge { get; set; } = true;
    public bool CameraNotice { get; set; }
    public int EyeMinutes { get; set; } = 20;
    public List<string> CcTileKeys { get; set; } = new();
    public double IdleOpacity { get; set; } = 1.0;
    public bool DimWhenAway { get; set; }
    public string GlowLevel { get; set; } = "normal";
    public bool CompactPercent { get; set; }
    public string CompactLeft { get; set; } = "auto";
    public bool ColorBattery { get; set; } = true;
    public bool BigNoticeText { get; set; }
    public bool HotkeysOn { get; set; } = true;
    public string? SkipVersion { get; set; }
    public DateTime? TimerEndsAt { get; set; }
    public string? TimerKindSaved { get; set; }
    public DateTime? StopwatchStartedAt { get; set; }
    public int WaterToday { get; set; }
    public DateTime WaterDay { get; set; }

    // ---------------- Byte 5.0 ----------------
    public bool SongLogOn { get; set; } = true;
    public List<string> SongLog { get; set; } = new();
    public DateTime SongDay { get; set; }
    public Dictionary<string, int> ArtistWeek { get; set; } = new();
    public DateTime ArtistWeekStart { get; set; }
    public bool PauseOnUnplug { get; set; } = true;
    public bool LoudWarn { get; set; } = true;
    public bool ShowAlbum { get; set; } = true;
    public bool ShowAppName { get; set; } = true;
    public List<string> WorldZones { get; set; } = new();
    public List<string> Countdowns { get; set; } = new();
    public int FocusGoal { get; set; }
    public bool LongBreak { get; set; } = true;
    public bool PrayerCompact { get; set; } = true;
    public bool HolidayNotice { get; set; } = true;
    public DateTime LastHolidayNotice { get; set; }
    public DateTime LastMultiCountdown { get; set; }
    public DateTime LastFocusGoal { get; set; }
    public string? TimerLabelSaved { get; set; }
    public bool RamadanCountdown { get; set; } = true;
    public bool ReturnSummary { get; set; } = true;
    public bool HeatAlert { get; set; } = true;
    public DateTime LastHeatAlert { get; set; }
    public bool RamAlert { get; set; }
    public bool CpuAlert { get; set; }
    public bool ScrollLockNotice { get; set; } = true;
    public bool AirQuality { get; set; } = true;
    public bool ThreeDay { get; set; } = true;
    public bool MoonPhase { get; set; } = true;
    public bool GoldenHour { get; set; }
    public bool ShowUpload { get; set; } = true;
    public bool ShowPing { get; set; }
    public bool ShowDisk { get; set; }
    public List<string> ClipPins { get; set; } = new();
    public bool ClipKeep { get; set; }
    public List<string> ClipSaved { get; set; } = new();
    public string NoteSort { get; set; } = "new";
    public string Theme { get; set; } = "none";
    // ---- Byte 6.0 ----
    /// <summary>Gelembung kecil di samping pulau untuk aktivitas kedua.</summary>
    public bool ActivityBubble { get; set; } = true;
    /// <summary>Aktivitas buatan sendiri (nama, ikon, warna, lama).</summary>
    public List<CustomAct> CustomActs { get; set; } = new();
    /// <summary>Terima aktivitas dan pemberitahuan dari aplikasi lain (folder activities dan notices).</summary>
    public bool ExternalApi { get; set; } = true;
    /// <summary>Tulis gaya dan daftar aktivitas ke folder ByteShared untuk Byte Bar.</summary>
    public bool ShareWithByteBar { get; set; } = true;
    /// <summary>Tautan kalender iCal (ICS) pribadi. Hanya disimpan di komputer ini.</summary>
    public string? IcsUrl { get; set; }
    /// <summary>Berapa menit sebelum acara pulau mengingatkan (0 = tidak).</summary>
    public int IcsRemind { get; set; } = 10;
    /// <summary>Urutan antrean pemberitahuan: "priority" (penting dulu) atau "fifo" (sesuai urutan datang).</summary>
    public string QueueOrder { get; set; } = "priority";
    /// <summary>File WAV untuk suara pemberitahuan (kosong = suara Windows).</summary>
    public string? ChimeFile { get; set; }
    /// <summary>Kekuatan isi pulau 60..100 (%).</summary>
    public int IslandOpacity { get; set; } = 100;
    /// <summary>Kilau kaca di semua gaya.</summary>
    public bool GlassSheen { get; set; }
    public string CustomA { get; set; } = "#141024";
    public string CustomB { get; set; } = "#06141C";
    public string CustomEdge { get; set; } = "#8B5CF6";
    /// <summary>Gaya lain di malam hari (18.00 sampai 06.00).</summary>
    public bool AutoTheme { get; set; }
    public string NightTheme { get; set; } = "amoled";
    public int NightFrom { get; set; } = 18;
    public int NightTo { get; set; } = 6;

    // ---- ByteIsland 7.0 ----
    /// <summary>Yang terakhir dibuka dari peluncur (paling baru di depan).</summary>
    public List<string> RecentLaunch { get; set; } = new();
    /// <summary>Huruf tombol pintas yang diubah pengguna: nama tindakan ke huruf (Ctrl+Alt+huruf). Kosong = bawaan.</summary>
    public Dictionary<string, string> HotkeyKeys { get; set; } = new();
    /// <summary>Aturan pemberitahuan per sumber (aplikasi lain): "show", "quiet" (hanya riwayat), atau "hide".</summary>
    public Dictionary<string, string> SourceRules { get; set; } = new();
    /// <summary>Sumber pemberitahuan dari aplikasi lain yang pernah terlihat, supaya bisa diberi aturan.</summary>
    public List<string> SeenSources { get; set; } = new();
    /// <summary>Jeda pembaruan pemantau sistem dalam detik: 1, 2, atau 5.</summary>
    public int MonitorInterval { get; set; } = 1;
    /// <summary>Klik tengah pada pulau: "auto" (putar/jeda, atau catatan tanpa lagu), "mute", "launcher", "activities", "none".</summary>
    public string MiddleClick { get; set; } = "auto";
    /// <summary>Saat mode presentasi Windows atau rapat layar penuh, pulau diam seperti Jangan Ganggu.</summary>
    public bool QuietInPresentation { get; set; } = true;
    /// <summary>Aktivitas yang disematkan supaya selalu tampil duluan (kode aktivitas), kosong kalau tidak ada.</summary>
    public string? PinnedActivity { get; set; }
    /// <summary>Catat aktivitas yang selesai (timer, unduhan, aktivitas sendiri) untuk dilihat lagi hari itu.</summary>
    public bool ActivityLog { get; set; } = true;

    /// <summary>Gaya yang berlaku sekarang, dengan gaya malam kalau dinyalakan.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string EffectiveTheme
    {
        get
        {
            if (!AutoTheme || NightFrom == NightTo) return Theme;
            int h = DateTime.Now.Hour;
            bool night = NightFrom > NightTo ? h >= NightFrom || h < NightTo : h >= NightFrom && h < NightTo;
            return night ? NightTheme : Theme;
        }
    }
    public string Corner { get; set; } = "round";
    public string CompactWidth { get; set; } = "normal";
    public bool IslandShadow { get; set; } = true;
    public bool Tips { get; set; } = true;
    public int TipIndex { get; set; }
    public List<string> CalcLog { get; set; } = new();
    public bool PinControl { get; set; }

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

    /// <summary>Jam 12 jam: dipilih sendiri, atau "Otomatis" mengikuti format jam Windows.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool Use12h => ClockFormat == "12" || (ClockFormat == "auto" && System.Globalization.CultureInfo.CurrentCulture.DateTimeFormat.ShortTimePattern.Contains('h'));

    [System.Text.Json.Serialization.JsonIgnore]
    public bool DndActive => DndUntil is { } u && u > DateTime.Now;

    [System.Text.Json.Serialization.JsonIgnore]
    public double Scale => Size switch { "Kecil" => 0.88, "Besar" => 1.16, "Sangat besar" => 1.32, _ => 1.0 };

    public static Settings Current { get; private set; } = new();
    public static event Action? Changed;

    public static string Folder =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData, Environment.SpecialFolderOption.DoNotVerify), "ByteIsland");
    private static string FilePath => Path.Combine(Folder, "settings.json");
    private static string BackupPath => Path.Combine(Folder, "settings.bak.json");

    /// <summary>Baca pengaturan dari satu file. Null kalau file tidak ada atau rusak.</summary>
    private static Settings? ReadFrom(string path)
    {
        try { return File.Exists(path) ? JsonSerializer.Deserialize<Settings>(File.ReadAllText(path)) : null; }
        catch { return null; }
    }

    /// <summary>Kembali ke pengaturan awal (belum disimpan).</summary>
    public static void Reset() => Current = new Settings { Language = Current.Language, FirstRunDone = Current.FirstRunDone };

    /// <summary>Folder pengaturan sebelum berganti nama jadi ByteIsland (6.0).</summary>
    public static string LegacyFolder =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData, Environment.SpecialFolderOption.DoNotVerify), "Byte");

    /// <summary>
    /// Pemakai lama: salin isi folder Byte ke folder ByteIsland sekali saja, supaya pengaturan, catatan, dan
    /// riwayat tetap ada. Folder lama tidak dihapus, jadi versi lama tetap bisa dipakai kalau perlu.
    /// </summary>
    /// <summary>True kalau pengaturan baru saja disalin dari folder Byte lama saat aplikasi ini dibuka.</summary>
    public static bool MigratedFromByte { get; private set; }

    private static void MigrateLegacyFolder()
    {
        try
        {
            if (File.Exists(FilePath) || !File.Exists(Path.Combine(LegacyFolder, "settings.json"))) return;
            Directory.CreateDirectory(Folder);
            foreach (var f in Directory.GetFiles(LegacyFolder))
            {
                var name = Path.GetFileName(f);
                if (name.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase)) continue;
                File.Copy(f, Path.Combine(Folder, name), overwrite: false);
            }
            MigratedFromByte = File.Exists(FilePath);
        }
        catch { }
    }

    public static void Load()
    {
        MigrateLegacyFolder();
        try
        {
            Current = ReadFrom(FilePath) ?? ReadFrom(BackupPath) ?? new Settings();
            Current.TopGap = Math.Clamp(Current.TopGap, 0, 40);
            if (Current.Monitor < 0 || Current.Monitor > 8) Current.Monitor = 0;
            // Pengguna lama sudah terbiasa dengan bahasa Indonesia; pengguna baru mengikuti bahasa Windows.
            if (Current.Language is not ("auto" or "id" or "en"))
                Current.Language = Current.FirstRunDone ? "id" : "auto";
            if ((Current.FocusMinutes, Current.BreakMinutes) is not ((15, 3) or (25, 5) or (45, 10) or (50, 10) or (60, 10) or (90, 15)))
                (Current.FocusMinutes, Current.BreakMinutes) = (25, 5);
            if (Current.CountdownName is { Length: > 40 } cn) Current.CountdownName = cn[..40];
            if (Current.ClockFormat is not ("24" or "12" or "auto")) Current.ClockFormat = "24";
            if (Current.WeatherUnit is not ("c" or "f")) Current.WeatherUnit = "c";
            if (Current.HoverDelay is not (0 or 300 or 600 or -1)) Current.HoverDelay = 0;
            if (Current.CoverMode is not ("smart" or "always")) Current.CoverMode = "smart";
            Current.Pins ??= new();
            if (Current.Pins.Count > 8) Current.Pins = Current.Pins.GetRange(0, 8);
            Current.HideApps ??= new();
            Current.FocusLog ??= new();
            if (Current.Accent is not ("auto" or "violet" or "blue" or "green" or "orange" or "pink" or "red" or "yellow" or "teal")) Current.Accent = "auto";
            if (Current.LowBattery is not (10 or 15 or 20 or 30)) Current.LowBattery = 20;
            if (Current.ClipCount is not (6 or 8 or 10 or 20)) Current.ClipCount = 6;
            if (Current.NoticeLength is not ("short" or "normal" or "long")) Current.NoticeLength = "normal";
            // Sejak 6.0 pulau bisa diseret ke mana saja (Ctrl + seret), jadi letaknya tidak lagi terbatas 5 pilihan.
            Current.OffsetX = Math.Clamp(Current.OffsetX, -2000, 2000);
            Current.Timer2Minutes = Math.Clamp(Current.Timer2Minutes, 1, 180);
            Current.TimerMinutes = Math.Clamp(Current.TimerMinutes, 1, 180);
            Current.DndFrom = Math.Clamp(Current.DndFrom, 0, 23);
            Current.DndTo = Math.Clamp(Current.DndTo, 0, 23);
            if (Current.IslandColor is not ("black" or "graphite" or "midnight" or "plum" or "forest" or "wine")) Current.IslandColor = "black";
            if (Current.Size is not ("Kecil" or "Normal" or "Besar" or "Sangat besar")) Current.Size = "Normal";
            if (Current.SleepMinutes is not (15 or 30 or 45 or 60 or 90)) Current.SleepMinutes = 30;
            if (Current.LyricSize is not ("small" or "normal" or "large")) Current.LyricSize = "normal";
            Current.LyricOffset = Math.Clamp(Math.Round(Current.LyricOffset * 2) / 2, -2, 2);
            if (Current.WheelStep is not (2 or 4 or 10)) Current.WheelStep = 4;
            Current.MusicLog ??= new(); Current.ScreenLog ??= new(); Current.CcTileKeys ??= new();
            Current.AlarmHour = Math.Clamp(Current.AlarmHour, 0, 23);
            Current.AlarmMinute = Math.Clamp(Current.AlarmMinute, 0, 59);
            Current.BedtimeHour = Math.Clamp(Current.BedtimeHour, 0, 23);
            if (Current.ChargeLimit is not (0 or 80 or 90 or 100)) Current.ChargeLimit = 0;
            if (Current.HistCount is not (10 or 20)) Current.HistCount = 10;
            if (Current.EyeMinutes is not (20 or 30 or 45)) Current.EyeMinutes = 20;
            if (Current.IdleOpacity is not (1.0 or 0.9 or 0.8)) Current.IdleOpacity = 1.0;
            if (Current.GlowLevel is not ("soft" or "normal" or "bright")) Current.GlowLevel = "normal";
            if (Current.CompactLeft is not ("auto" or "weather" or "date" or "none")) Current.CompactLeft = "auto";
            Current.SongLog ??= new(); Current.ArtistWeek ??= new(); Current.WorldZones ??= new(); Current.Countdowns ??= new();
            Current.ClipPins ??= new(); Current.ClipSaved ??= new(); Current.CalcLog ??= new();
            if (Current.SongLog.Count > 30) Current.SongLog = Current.SongLog.GetRange(0, 30);
            if (Current.WorldZones.Count > 3) Current.WorldZones = Current.WorldZones.GetRange(0, 3);
            // Hitung mundur yang sudah lewat lebih dari seminggu dibuang, supaya tempatnya bisa dipakai lagi.
            Current.Countdowns = Current.Countdowns.Where(c => c.Split('|', 2) is { Length: 2 } p && DateTime.TryParseExact(p[0], "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var d) && d >= DateTime.Today.AddDays(-7)).ToList();
            if (Current.Countdowns.Count > 3) Current.Countdowns = Current.Countdowns.GetRange(0, 3);
            if (Current.ClipPins.Count > 5) Current.ClipPins = Current.ClipPins.GetRange(0, 5);
            if (Current.ClipSaved.Count > 20) Current.ClipSaved = Current.ClipSaved.GetRange(0, 20);
            if (Current.CalcLog.Count > 5) Current.CalcLog = Current.CalcLog.GetRange(0, 5);
            if (Current.FocusGoal is not (0 or 60 or 120 or 180 or 240)) Current.FocusGoal = 0;
            if (Current.NoteSort is not ("new" or "old" or "az")) Current.NoteSort = "new";
            if (Current.Theme is not ("none" or "neon" or "pastel" or "mono" or "dusk" or "ocean")) Current.Theme = "none";
            if (Current.Corner is not ("round" or "soft")) Current.Corner = "round";
            if (Current.CompactWidth is not ("narrow" or "normal" or "wide")) Current.CompactWidth = "normal";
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

    private static DateTime _lastBackup = DateTime.MinValue;
    private static System.Threading.Timer? _saveSoon;

    /// <summary>Untuk penggeser: perubahan langsung terasa, tapi file baru ditulis setelah penggeser berhenti sebentar.</summary>
    public static void SaveSoon()
    {
        Changed?.Invoke();
        _saveSoon?.Dispose();
        _saveSoon = new System.Threading.Timer(_ => { try { Avalonia.Threading.Dispatcher.UIThread.Post(Save); } catch { } }, null, 400, System.Threading.Timeout.Infinite);
    }

    public static void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            // Ditulis ke file sementara dulu lalu ditukar, supaya pengaturan tidak rusak kalau listrik padam saat menyimpan.
            // File lama yang masih utuh disimpan sebagai cadangan.
            string json = JsonSerializer.Serialize(Current, new JsonSerializerOptions { WriteIndented = true });
            string tmp = FilePath + ".tmp";
            File.WriteAllText(tmp, json);
            if (File.Exists(FilePath))
            {
                if ((DateTime.Now - _lastBackup).TotalMinutes > 2 && ReadFrom(FilePath) != null)
                {
                    File.Copy(FilePath, BackupPath, overwrite: true);
                    _lastBackup = DateTime.Now;
                }
                File.Replace(tmp, FilePath, null);
            }
            else File.Move(tmp, FilePath);
        }
        catch { }
        if (!_quiet) Changed?.Invoke();
    }

    private static bool _quiet;

    /// <summary>Simpan tanpa memberi tahu tampilan (untuk angka harian yang tidak mengubah tampilan).</summary>
    public static void SaveQuiet()
    {
        _quiet = true;
        try { Save(); } finally { _quiet = false; }
    }
}

/// <summary>Aktivitas buatan sendiri (6.0).</summary>
public sealed class CustomAct
{
    public string Name { get; set; } = "";
    public string Icon { get; set; } = "star";
    public string Color { get; set; } = "#A78BFA";
    public int Minutes { get; set; } = 30;
}
