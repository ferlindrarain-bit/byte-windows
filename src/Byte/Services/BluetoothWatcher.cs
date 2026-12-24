#if WINDOWS
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Windows.Devices.Bluetooth;
using Windows.Devices.Enumeration;

namespace ByteIsland.Services;

/// <summary>
/// Mengawasi perangkat Bluetooth yang sudah dipasangkan dan memberi tahu saat tersambung atau terputus.
/// Keadaan awal saat Byte dibuka tidak diumumkan. Perubahan yang bolak-balik cepat ditunggu dulu sebentar.
/// </summary>
internal sealed class BluetoothWatcher : IDisposable
{
    private const string ConnectedKey = "System.Devices.Aep.IsConnected";
    private const string CodMajorKey = "System.Devices.Aep.Bluetooth.Cod.Major";
    private const string LeCategoryKey = "System.Devices.Aep.Bluetooth.Le.Appearance.Category";
    private static readonly TimeSpan Settle = TimeSpan.FromMilliseconds(1500);

    private sealed class Dev
    {
        public string Name = "";
        public DeviceKind Kind = DeviceKind.Other;
        public bool Current, Announced;
        public int Version;
    }

    private readonly object _lock = new();
    private readonly Dictionary<string, Dev> _devs = new();
    private readonly Dictionary<string, DateTime> _recentByName = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<DeviceWatcher> _watchers = new();
    private int _pendingEnum;
    private bool _disposed;

    public event Action<DeviceInfo>? Changed;

    public static BluetoothWatcher? TryStart()
    {
        try
        {
            var w = new BluetoothWatcher();
            w.Add(BluetoothDevice.GetDeviceSelectorFromPairingState(true));
            w.Add(BluetoothLEDevice.GetDeviceSelectorFromPairingState(true));
            return w._watchers.Count > 0 ? w : null;
        }
        catch { return null; }
    }

    private void Add(string aqs)
    {
        try
        {
            var props = new[] { ConnectedKey, CodMajorKey, LeCategoryKey };
            var w = DeviceInformation.CreateWatcher(aqs, props, DeviceInformationKind.AssociationEndpoint);
            bool enumerated = false;
            w.Added += (_, info) => OnAdded(info, enumerated);
            w.Updated += (_, upd) => OnUpdated(upd, enumerated);
            w.Removed += (_, upd) => { lock (_lock) _devs.Remove(upd.Id); };
            w.EnumerationCompleted += (_, _) => { enumerated = true; Interlocked.Decrement(ref _pendingEnum); };
            Interlocked.Increment(ref _pendingEnum);
            w.Start();
            _watchers.Add(w);
        }
        catch { }
    }

    private void OnAdded(DeviceInformation info, bool live)
    {
        bool connected = Bool(info.Properties, ConnectedKey) ?? false;
        lock (_lock)
        {
            var d = new Dev
            {
                Name = info.Name ?? "",
                Kind = KindOf(info.Name, info.Properties),
                Current = connected,
                // Perangkat yang sudah ada saat Byte dibuka dianggap sudah diumumkan.
                Announced = connected,
            };
            _devs[info.Id] = d;
            if (live && connected) { d.Announced = false; Schedule(info.Id, d); }
        }
    }

    private void OnUpdated(DeviceInformationUpdate upd, bool live)
    {
        lock (_lock)
        {
            if (!_devs.TryGetValue(upd.Id, out var d)) return;
            if (Bool(upd.Properties, ConnectedKey) is not { } connected) return;
            if (connected == d.Current) return;
            d.Current = connected;
            if (!live) { d.Announced = connected; return; }
            Schedule(upd.Id, d);
        }
    }

    private void Schedule(string id, Dev d)
    {
        int ver = ++d.Version;
        _ = Task.Delay(Settle).ContinueWith(_ =>
        {
            DeviceInfo? note = null;
            lock (_lock)
            {
                if (_disposed || d.Version != ver || d.Current == d.Announced) return;
                d.Announced = d.Current;
                // Perangkat dua mode (Bluetooth biasa dan LE) bisa muncul dua kali dengan nama sama.
                string key = d.Name + (d.Current ? "+" : "-");
                if (_recentByName.TryGetValue(key, out var t) && DateTime.Now - t < TimeSpan.FromSeconds(4)) return;
                _recentByName[key] = DateTime.Now;
                note = new DeviceInfo(d.Name, d.Current, d.Kind);
            }
            if (note != null) Changed?.Invoke(note);
        }, TaskScheduler.Default);
    }

    private static bool? Bool(IReadOnlyDictionary<string, object> p, string key)
    {
        try { return p.TryGetValue(key, out var v) && v is bool b ? b : null; } catch { return null; }
    }

    private static DeviceKind KindOf(string? name, IReadOnlyDictionary<string, object> p)
    {
        try
        {
            // Kelas perangkat Bluetooth: 4 = audio/video, 5 = periferal (mouse, keyboard).
            if (p.TryGetValue(CodMajorKey, out var m) && m != null)
            {
                uint major = Convert.ToUInt32(m);
                if (major == 2) return DeviceKind.Phone;
                if (major == 4) return DeviceKind.Audio;
                if (major == 5) return DeviceKind.Input;
            }
            // Tampilan BLE: 1 = telepon; 15 = HID (mouse, keyboard); 33, 34, 37, 39, 41 = perangkat audio dan alat bantu dengar.
            if (p.TryGetValue(LeCategoryKey, out var c) && c != null)
            {
                uint cat = Convert.ToUInt32(c);
                if (cat == 1) return DeviceKind.Phone;
                if (cat == 15) return DeviceKind.Input;
                if (cat is 33 or 34 or 37 or 39 or 41) return DeviceKind.Audio;
            }
        }
        catch { }
        if (LooksLikeAudio(name)) return DeviceKind.Audio;
        return LooksLikePhone(name) ? DeviceKind.Phone : DeviceKind.Other;
    }

    /// <summary>Cadangan kalau kelas perangkat tidak terbaca: nama yang biasa dipakai HP.</summary>
    internal static bool LooksLikePhone(string? name)
    {
        if (string.IsNullOrEmpty(name)) return false;
        string n = name.ToLowerInvariant();
        foreach (var no in new[] { "watch", "band", "tab", "pad", "tv", "car", "keyboard", "mouse" })
            if (n.Contains(no)) return false;
        foreach (var k in new[] { "iphone", "galaxy", "redmi", "poco", "xiaomi", "oppo", "vivo", "realme", "pixel", "infinix",
                                  "tecno", "itel", "oneplus", "nokia", "motorola", "moto ", "huawei", "honor", "asus rog phone", "phone" })
            if (n.Contains(k)) return true;
        return false;
    }

    internal static bool LooksLikeAudio(string? name)
    {
        if (string.IsNullOrEmpty(name)) return false;
        string n = name.ToLowerInvariant();
        foreach (var k in new[] { "buds", "pods", "headphone", "headset", "earphone", "earbud", "speaker", "tws", "jbl",
                                  "wh-", "wf-", "beats", "soundcore", "audio", "bose", "freebuds", "airdots", "redmi buds" })
            if (n.Contains(k)) return true;
        return false;
    }

    public void Dispose()
    {
        lock (_lock) _disposed = true;
        foreach (var w in _watchers)
        {
            try { if (w.Status is DeviceWatcherStatus.Started or DeviceWatcherStatus.EnumerationCompleted) w.Stop(); } catch { }
        }
        _watchers.Clear();
    }
}
#endif
