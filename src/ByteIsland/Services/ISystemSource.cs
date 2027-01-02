using System;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;

namespace ByteIsland.Services;

/// <summary>Satu pemutar yang punya sesi media di Windows (7.0).</summary>
public sealed record MediaSourceInfo(string AppId, string Name, bool Playing);

public sealed class MediaInfo
{
    public string Title { get; init; } = "";
    public string Artist { get; init; } = "";
    public string Album { get; init; } = "";
    public string AppName { get; init; } = "";
    public Bitmap? Thumbnail { get; init; }
    public bool IsPlaying { get; init; }
    public TimeSpan Position { get; init; }
    public TimeSpan Duration { get; init; }
    /// <summary>Waktu saat Position dicatat, untuk menghitung posisi sekarang.</summary>
    public DateTimeOffset PositionUpdatedAt { get; init; } = DateTimeOffset.Now;
    public bool CanSkip { get; init; } = true;
    /// <summary>Kode aplikasi pemutar (AUMID), untuk membuka aplikasinya.</summary>
    public string AppId { get; init; } = "";
    /// <summary>Acak: null kalau aplikasi tidak mendukung.</summary>
    public bool? Shuffle { get; init; }
    /// <summary>Ulang: null kalau tidak didukung, 0 mati, 1 satu lagu, 2 semua.</summary>
    public int? Repeat { get; init; }

    public TimeSpan CurrentPosition
    {
        get
        {
            var p = Position;
            if (IsPlaying) p += DateTimeOffset.Now - PositionUpdatedAt;
            if (Duration > TimeSpan.Zero && p > Duration) p = Duration;
            return p < TimeSpan.Zero ? TimeSpan.Zero : p;
        }
    }

    /// <summary>True kalau ini lagu yang sama (judul dan artis sama).</summary>
    public bool SameTrack(MediaInfo? other) =>
        other != null && other.Title == Title && other.Artist == Artist;
}

/// <summary>SecondsLeft: perkiraan sisa waktu baterai dalam detik, atau -1 kalau tidak diketahui.</summary>
public readonly record struct BatteryInfo(bool HasBattery, int Percent, bool Charging, bool PluggedIn, int SecondsLeft = -1);

/// <summary>Sumber info sistem: media, volume, kecerahan, baterai, Caps Lock.</summary>
/// <summary>Apakah mikrofon dan kamera sedang dipakai, dan oleh aplikasi apa.</summary>
public sealed record PrivacyInfo(bool Mic, string MicApp, bool Camera, string CameraApp)
{
    public static readonly PrivacyInfo None = new(false, "", false, "");
}

/// <summary>Jenis isi yang baru disalin.</summary>
public enum ClipKind { Text, Image, Files }

/// <summary>
/// Sesuatu baru disalin. Count = jumlah karakter (teks) atau jumlah file.
/// Text hanya terisi kalau Riwayat salinan dinyalakan, dan hanya disimpan di memori selama Byte berjalan.
/// </summary>
public readonly record struct ClipInfo(ClipKind Kind, int Count, string? Text = null);

/// <summary>Pemakaian komputer saat ini: prosesor (0..100) dan memori.</summary>
public readonly record struct SystemStats(double Cpu, double RamPct, double RamUsedGb, double RamTotalGb, double Down = 0, double Up = 0);

/// <summary>File baru selesai masuk ke folder Unduhan atau Tangkapan layar.</summary>
public sealed record FileNotice(string Path, string Name, long Size, int Count, bool Screenshot);

/// <summary>Perangkat Bluetooth (earphone, mouse, dan lainnya) baru tersambung atau terputus.</summary>
public sealed record DeviceInfo(string Name, bool Connected, DeviceKind Kind);

/// <summary>Flashdisk atau drive lepasan dicolok (Added) atau dilepas.</summary>
public sealed record DriveNotice(string Root, string Label, bool Added, long FreeBytes, long TotalBytes);

/// <summary>Jenis perangkat, untuk memilih ikon.</summary>
public enum DeviceKind { Audio, Input, Phone, Other }

public interface ISystemSource : IDisposable
{
    /// <summary>Media yang sedang aktif berubah. Null kalau tidak ada media.</summary>
    event Action<MediaInfo?>? MediaChanged;
    /// <summary>Volume berubah: level 0..1, dan apakah dibisukan.</summary>
    event Action<double, bool>? VolumeChanged;
    /// <summary>Kecerahan layar berubah: 0..100.</summary>
    event Action<int>? BrightnessChanged;
    event Action<BatteryInfo>? BatteryChanged;
    event Action<bool>? CapsLockChanged;
    /// <summary>Ada aplikasi layar penuh di layar utama (true) atau tidak (false).</summary>
    event Action<bool>? FullscreenChanged;
    /// <summary>
    /// Jendela aktif menutupi bagian atas layar di bawah pulau (misalnya browser penuh dengan banyak tab).
    /// </summary>
    event Action<bool>? TopCoveredChanged;
    /// <summary>Mikrofon atau kamera mulai/berhenti dipakai. Nama aplikasi bisa kosong.</summary>
    event Action<PrivacyInfo>? PrivacyChanged;
    /// <summary>Komputer tersambung ke internet (true) atau terputus (false).</summary>
    event Action<bool>? InternetChanged;
    /// <summary>Sesuatu baru saja disalin (hanya jenis dan jumlahnya, bukan isinya).</summary>
    event Action<ClipInfo>? ClipboardChanged;
    /// <summary>Perangkat suara utama berganti (nama perangkatnya). Juga dipanggil sekali di awal.</summary>
    event Action<string>? OutputDeviceChanged;
    /// <summary>Tersambung ke jaringan Wi-Fi lain (namanya).</summary>
    event Action<string>? NetworkNameChanged;
    /// <summary>Bisukan atau bunyikan lagi suara komputer.</summary>
    void ToggleSpeakerMute();
    bool SpeakerMuted { get; }
    /// <summary>Unduhan selesai atau tangkapan layar baru tersimpan.</summary>
    event Action<FileNotice>? FileArrived;
    /// <summary>Perangkat Bluetooth tersambung atau terputus.</summary>
    event Action<DeviceInfo>? DeviceChanged;
    /// <summary>Flashdisk dicolok atau dilepas.</summary>
    event Action<DriveNotice>? DriveChanged;
    /// <summary>Num Lock dinyalakan atau dimatikan.</summary>
    event Action<bool>? NumLockChanged;
    /// <summary>Scroll Lock dinyalakan atau dimatikan (baru di 5.0).</summary>
    event Action<bool>? ScrollLockChanged;
    /// <summary>Mikrofon dibisukan (true) atau aktif lagi (false), dari Byte atau dari aplikasi lain.</summary>
    event Action<bool>? MicMuteChanged;

    MediaInfo? CurrentMedia { get; }
    /// <summary>Semua pemutar yang punya sesi media sekarang (7.0).</summary>
    System.Collections.Generic.IReadOnlyList<MediaSourceInfo> MediaSources => Array.Empty<MediaSourceInfo>();
    /// <summary>Pemutar yang dipilih pengguna, null kalau otomatis.</summary>
    string? PickedMediaApp => null;
    /// <summary>Pilih pemutar yang ditampilkan. Null: otomatis (yang sedang berputar).</summary>
    void PickMediaSource(string? appId) { }
    event Action? MediaSourcesChanged { add { } remove { } }
    /// <summary>Windows sedang dalam mode presentasi (7.0). Pulau diam seperti Jangan Ganggu.</summary>
    bool PresentationMode => false;
    event Action<bool>? PresentationChanged { add { } remove { } }
    /// <summary>Apakah mikrofon bawaan sedang dibisukan.</summary>
    bool MicMuted { get; }
    /// <summary>True kalau ada mikrofon yang bisa dibisukan.</summary>
    bool MicAvailable { get; }
    /// <summary>Bisukan atau aktifkan mikrofon bawaan (untuk semua aplikasi).</summary>
    void SetMicMuted(bool muted);
    BatteryInfo Battery { get; }
    /// <summary>Pemakaian prosesor dan memori. Null kalau tidak bisa dibaca.</summary>
    SystemStats? ReadStats();
    /// <summary>Berapa detik sejak tetikus atau papan ketik terakhir dipakai.</summary>
    double IdleSeconds { get; }
    /// <summary>Nama jaringan yang sedang dipakai (misalnya nama Wi-Fi), atau null.</summary>
    string? NetworkName { get; }

    void Start();
    Task PlayPauseAsync();
    Task NextAsync();
    Task PreviousAsync();
    /// <summary>Lompat ke posisi tertentu di lagu yang sedang diputar.</summary>
    Task SeekAsync(TimeSpan position);
    /// <summary>Naikkan atau turunkan volume (misalnya +0,04 = 4%).</summary>
    void ChangeVolume(double delta);
    /// <summary>Atur volume ke tingkat tertentu (0..1).</summary>
    void SetVolume(double level);
    Task ToggleShuffleAsync();
    /// <summary>Ulang: mati, lalu semua, lalu satu lagu.</summary>
    Task CycleRepeatAsync();
    /// <summary>Tingkat suara mikrofon 0..1 saat dipakai, atau -1 kalau tidak diketahui.</summary>
    double MicLevel { get; }
    /// <summary>Volume saat ini (0..1), 0 kalau dibisukan.</summary>
    double Volume { get; }
    /// <summary>Kecerahan layar bawaan 0..100, atau -1 kalau tidak bisa diatur (misalnya monitor luar).</summary>
    int Brightness { get; }
    /// <summary>Atur kecerahan layar bawaan (0..100).</summary>
    void SetBrightness(int value);
    /// <summary>Nama bahasa papan ketik berubah (misalnya "English (United States)").</summary>
    event Action<string>? KeyboardLayoutChanged;
    /// <summary>Penghemat baterai menyala (true) atau mati.</summary>
    event Action<bool>? BatterySaverChanged;
}
