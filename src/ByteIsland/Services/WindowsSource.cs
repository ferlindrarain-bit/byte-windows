#if WINDOWS
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Windows.Media.Control;

namespace ByteIsland.Services;

/// <summary>Membaca info sistem Windows yang asli.</summary>
public sealed class WindowsSource : ISystemSource
{
    public event Action<MediaInfo?>? MediaChanged;
    public event Action<double, bool>? VolumeChanged;
    public event Action<int>? BrightnessChanged;
    public event Action<BatteryInfo>? BatteryChanged;
    public event Action<bool>? CapsLockChanged;
    public event Action<bool>? NumLockChanged;
    public event Action<bool>? ScrollLockChanged;
    public event Action<string>? KeyboardLayoutChanged;
    public event Action<bool>? BatterySaverChanged;
    public event Action<DriveNotice>? DriveChanged;
    public event Action<bool>? FullscreenChanged;
    public event Action<bool>? TopCoveredChanged;
    public event Action<PrivacyInfo>? PrivacyChanged;
    public event Action<bool>? InternetChanged;
    public event Action<ClipInfo>? ClipboardChanged;
    public event Action<FileNotice>? FileArrived;
    public event Action<DeviceInfo>? DeviceChanged;
    public event Action<bool>? MicMuteChanged;
    public bool MicMuted { get; private set; }
    public bool MicAvailable { get; private set; }
    // 0 = tidak ada permintaan, 1 = bisukan, 2 = aktifkan. Diterapkan utas pemantau.
    private int _micRequest;
    public void SetMicMuted(bool muted) => Interlocked.Exchange(ref _micRequest, muted ? 1 : 2);
    private BluetoothWatcher? _bt;
    private FolderWatcher? _downloads, _shots;
    private uint _clipSeq, _clipSeen;
    private int _clipStable;
    private bool? _internet;
    private int _internetFlips;
    private INetworkListManager? _nlm;
    private PrivacyInfo _privacy = PrivacyInfo.None;

    public MediaInfo? CurrentMedia { get; private set; }
    public BatteryInfo Battery { get; private set; }

    // ---- Pemakaian komputer ----
    private long _lastIdle, _lastTotal;
    private readonly NetMeter _net = new();
    public SystemStats? ReadStats()
    {
        try
        {
            double cpu = 0;
            if (Native.GetSystemTimes(out long idle, out long kernel, out long user))
            {
                long total = kernel + user; // waktu kernel sudah termasuk waktu diam
                long dTotal = total - _lastTotal, dIdle = idle - _lastIdle;
                if (_lastTotal != 0 && dTotal > 0) cpu = Math.Clamp(100.0 * (dTotal - dIdle) / dTotal, 0, 100);
                _lastTotal = total; _lastIdle = idle;
            }
            var m = new Native.MEMORYSTATUSEX { dwLength = (uint)Marshal.SizeOf<Native.MEMORYSTATUSEX>() };
            if (!Native.GlobalMemoryStatusEx(ref m) || m.ullTotalPhys == 0) return null;
            double tot = m.ullTotalPhys / 1073741824.0, used = (m.ullTotalPhys - m.ullAvailPhys) / 1073741824.0;
            _net.Sample();
            return new SystemStats(cpu, 100.0 * used / tot, used, tot, _net.Down, _net.Up);
        }
        catch { return null; }
    }

    public double IdleSeconds
    {
        get
        {
            try
            {
                var li = new Native.LASTINPUTINFO { cbSize = (uint)Marshal.SizeOf<Native.LASTINPUTINFO>() };
                if (!Native.GetLastInputInfo(ref li)) return 0;
                return unchecked(Native.GetTickCount() - li.dwTime) / 1000.0;
            }
            catch { return 0; }
        }
    }

    public string? NetworkName
    {
        get
        {
            try
            {
                var p = Windows.Networking.Connectivity.NetworkInformation.GetInternetConnectionProfile();
                var n = p?.ProfileName;
                return string.IsNullOrWhiteSpace(n) ? null : n.Trim();
            }
            catch { return null; }
        }
    }

    /// <summary>Handle jendela Byte sendiri, supaya tidak dianggap aplikasi layar penuh.</summary>
    public IntPtr OwnWindow { get; set; }

    private readonly CancellationTokenSource _cts = new();
    private GlobalSystemMediaTransportControlsSessionManager? _manager;
    private GlobalSystemMediaTransportControlsSession? _session;
    private CancellationTokenSource? _refreshDebounce;
    private readonly SemaphoreSlim _refreshLock = new(1, 1);
    private ManagementEventWatcher? _brightnessWatcher;
    private DispatcherTimer? _capsTimer;
    private bool? _caps;
    private bool _fullscreen, _topCovered;

    /// <summary>Kotak pulau di layar (piksel fisik), diisi jendela. Dipakai untuk cek tumpang tindih.</summary>
    public Func<(int left, int right)>? IslandSpan { get; set; }
    /// <summary>Kotak pulau yang terlihat di layar, untuk melihat apakah ada isi di sampingnya.</summary>
    public Func<(int left, int top, int right, int bottom, int screenTop)>? IslandRegion { get; set; }
    private int _busyRun, _calmRun;
    private bool _smartCovered;

    public void Start()
    {
        Battery = ReadBattery();
        _ = StartMediaAsync();
        StartBrightness();

        _caps = IsCapsOn();
        _num = IsNumOn();
        _scroll = IsScrollOn();
        _drives = RemovableDrives();
        int capsTicks = 0;
        _capsTimer = new DispatcherTimer(TimeSpan.FromMilliseconds(200), DispatcherPriority.Background, (_, _) =>
        {
            var now = IsCapsOn();
            if (now != _caps) { _caps = now; CapsLockChanged?.Invoke(now); }
            var num = IsNumOn();
            if (num != _num) { _num = num; NumLockChanged?.Invoke(num); }
            var scr = IsScrollOn();
            if (scr != _scroll) { _scroll = scr; ScrollLockChanged?.Invoke(scr); }
            CheckKeyboard();
            // Flashdisk: periksa tiap 2 detik.
            if (++capsTicks % 10 == 0) CheckDrives();
        });
        _capsTimer.Start();

        _downloads = FolderWatcher.TryStart(FolderWatcher.DownloadsFolder, false);
        _shots = FolderWatcher.TryStart(FolderWatcher.ScreenshotsFolder, true);
        if (_downloads != null) _downloads.Arrived += n => Post(() => FileArrived?.Invoke(n));
        if (_shots != null) _shots.Arrived += n => Post(() => FileArrived?.Invoke(n));
        try { _clipSeq = _clipSeen = Native.GetClipboardSequenceNumber(); } catch { }
        _bt = BluetoothWatcher.TryStart();
        if (_bt != null) _bt.Changed += d => Post(() => DeviceChanged?.Invoke(d));

        var t = new Thread(PollLoop) { IsBackground = true, Name = "ByteIsland.Poll" };
        t.Start();
        var mic = new Thread(MicMeterLoop) { IsBackground = true, Name = "ByteIsland.MicMeter", Priority = ThreadPriority.BelowNormal };
        mic.Start();
        var mt = new Thread(MeterLoop) { IsBackground = true, Name = "ByteIsland.Meter", Priority = ThreadPriority.BelowNormal };
        mt.SetApartmentState(ApartmentState.MTA);
        mt.Start();
    }

    private static bool IsCapsOn() => (Native.GetKeyState(Native.VK_CAPITAL) & 1) != 0;
    private static bool IsNumOn() => (Native.GetKeyState(0x90 /*VK_NUMLOCK*/) & 1) != 0;
    private static bool IsScrollOn() => (Native.GetKeyState(0x91 /*VK_SCROLL*/) & 1) != 0;
    private bool _scroll;
    private bool _num;

    // ---- Flashdisk ----
    private System.Collections.Generic.Dictionary<string, DriveNotice> _drives = new();
    private bool _driveBusy;

    private static System.Collections.Generic.Dictionary<string, DriveNotice> RemovableDrives()
    {
        var d = new System.Collections.Generic.Dictionary<string, DriveNotice>(StringComparer.OrdinalIgnoreCase);
        try
        {
            foreach (var di in System.IO.DriveInfo.GetDrives())
            {
                if (di.DriveType != System.IO.DriveType.Removable || !di.IsReady) continue;
                string label = "";
                try { label = di.VolumeLabel; } catch { }
                d[di.Name] = new DriveNotice(di.Name, label, true, di.AvailableFreeSpace, di.TotalSize);
            }
        }
        catch { }
        return d;
    }

    private async void CheckDrives()
    {
        if (_driveBusy) return;
        _driveBusy = true;
        try
        {
            // Membaca drive bisa lambat (misalnya kartu memori yang rusak), jadi di utas lain.
            var now = await System.Threading.Tasks.Task.Run(RemovableDrives);
            foreach (var (k, v) in now)
                if (!_drives.ContainsKey(k)) DriveChanged?.Invoke(v);
            foreach (var (k, v) in _drives)
                if (!now.ContainsKey(k)) DriveChanged?.Invoke(v with { Added = false });
            _drives = now;
        }
        finally { _driveBusy = false; }
    }

    private void Post(Action a) => Dispatcher.UIThread.Post(a);

    // ---------------- Volume, baterai, layar penuh ----------------
    private void PollLoop()
    {
        IAudioEndpointVolume? vol = null;
        string? deviceId = null;
        float lastLevel = -1; bool lastMute = false;
        int tick = 0;
        var mics = new System.Collections.Generic.List<IAudioEndpointVolume>();
        bool? lastMic = null;

        while (!_cts.IsCancellationRequested)
        {
            try
            {
                // Volume: periksa perangkat audio bawaan tiap ~3 detik (bisa berganti, misal headset).
                if (vol == null || tick % 60 == 0)
                {
                    var (v, id) = OpenDefaultVolume();
                    if (id != deviceId || vol == null)
                    {
                        bool changed = id != deviceId && id != null;
                        vol = v; deviceId = id; lastLevel = -1;
                        if (changed && DefaultOutputName() is { } nm) { OutputName = nm; Post(() => OutputDeviceChanged?.Invoke(nm)); }
                    }
                }
                double pend, abs;
                lock (_volLock) { pend = _pendingVolume; _pendingVolume = 0; abs = _pendingAbs; _pendingAbs = -1; }
                if (vol != null && Interlocked.Exchange(ref _toggleMute, 0) == 1 && vol.GetMute(out bool m0) == 0)
                {
                    var ctx0 = Guid.Empty;
                    vol.SetMute(!m0, ref ctx0);
                }
                if (vol != null && abs >= 0)
                {
                    var ctx = Guid.Empty;
                    if (abs > 0 && vol.GetMute(out bool wasMuted) == 0 && wasMuted) vol.SetMute(false, ref ctx);
                    vol.SetMasterVolumeLevelScalar((float)abs, ref ctx);
                }
                if (vol != null && pend != 0 && vol.GetMasterVolumeLevelScalar(out float cur) == 0)
                {
                    var ctx = Guid.Empty;
                    float nl = (float)Math.Clamp(Math.Round((cur + pend) * 50) / 50, 0, 1);
                    if (pend > 0 && vol.GetMute(out bool wasMuted) == 0 && wasMuted) vol.SetMute(false, ref ctx);
                    vol.SetMasterVolumeLevelScalar(nl, ref ctx);
                    if (lastLevel < 0) lastLevel = cur;
                }
                if (vol != null && vol.GetMasterVolumeLevelScalar(out float level) == 0 && vol.GetMute(out bool mute) == 0)
                {
                    if (lastLevel >= 0 && (Math.Abs(level - lastLevel) > 0.004f || mute != lastMute))
                    {
                        double l = level; bool m = mute;
                        Post(() => VolumeChanged?.Invoke(l, m));
                    }
                    lastLevel = level; lastMute = mute; SpeakerMuted = mute;
                    Volume = mute ? 0 : level;
                }
            }
            catch { vol = null; }

            if (tick % 40 == 0)
            {
                try
                {
                    var b = ReadBattery();
                    if (b != Battery) { Battery = b; Post(() => BatteryChanged?.Invoke(b)); }
                    CheckSaver();
                }
                catch { }
            }

            if (tick % 20 == 7)
            {
                try
                {
                    // 7.0: mode presentasi Windows (misalnya PowerPoint yang sedang tayang di proyektor).
                    bool pres = Native.SHQueryUserNotificationState(out int st) == 0 && st == 4;
                    if (pres != PresentationMode) { PresentationMode = pres; Post(() => PresentationChanged?.Invoke(pres)); }
                }
                catch { }
            }

            if (tick % 5 == 0)
            {
                try
                {
                    var (fs, covered) = CheckForeground();
                    if (fs != _fullscreen) { _fullscreen = fs; Post(() => FullscreenChanged?.Invoke(fs)); }
                    covered = SteadyCovered(covered);
                    if (covered != _topCovered) { _topCovered = covered; Post(() => TopCoveredChanged?.Invoke(covered)); }
                }
                catch { }
            }

            if (tick % 100 == 30) { try { CheckNetworkName(); } catch { } }
            if (tick % 40 == 10)
            {
                try
                {
                    _nlm ??= (INetworkListManager)new NetworkListManagerCom();
                    if (_nlm.get_IsConnectedToInternet(out short on) == 0)
                    {
                        bool now = on != 0;
                        // Harus sama di dua pemeriksaan berturut-turut, supaya putus sesaat tidak dilaporkan.
                        if (!_internet.HasValue) _internet = now;
                        else if (now != _internet.Value)
                        {
                            if (++_internetFlips >= 2) { _internet = now; _internetFlips = 0; Post(() => InternetChanged?.Invoke(now)); }
                        }
                        else _internetFlips = 0;
                    }
                }
                catch { _nlm = null; }
            }

            if (tick % 20 == 0)
            {
                try
                {
                    var (mic, micApp) = CapabilityInUse("microphone");
                    var (cam, camApp) = CapabilityInUse("webcam");
                    var p = new PrivacyInfo(mic, micApp, cam, camApp);
                    if (p != _privacy) { _privacy = p; Post(() => PrivacyChanged?.Invoke(p)); }
                }
                catch { }
            }

            if (tick % 5 == 2) CheckClipboard();

            // Mikrofon: perangkat bawaan (umum dan komunikasi) dibuka ulang tiap ~3 detik.
            try
            {
                if (tick % 60 == 30 || (mics.Count == 0 && tick % 20 == 7))
                {
                    var fresh = OpenMicVolumes();
                    foreach (var old in mics) { try { Marshal.ReleaseComObject(old); } catch { } }
                    mics = fresh;
                    MicAvailable = mics.Count > 0;
                }
                int req = Interlocked.Exchange(ref _micRequest, 0);
                if (req != 0 && mics.Count > 0)
                {
                    var ctx = Guid.Empty;
                    foreach (var m in mics) m.SetMute(req == 1, ref ctx);
                }
                if (mics.Count > 0 && (req != 0 || tick % 10 == 5) && mics[0].GetMute(out bool micMuted) == 0)
                {
                    if (lastMic != micMuted)
                    {
                        bool first = lastMic == null;
                        lastMic = micMuted; MicMuted = micMuted;
                        // Keadaan awal juga dikirim, supaya tanda bisu langsung tampil.
                        if (!first || micMuted) Post(() => MicMuteChanged?.Invoke(micMuted));
                    }
                }
            }
            catch { mics.Clear(); MicAvailable = false; }

            tick++;
            Thread.Sleep(50);
        }
    }

    // ---------------- Papan klip ----------------
    private static uint _fmtExclude, _fmtHistory, _fmtIgnore;

    /// <summary>
    /// Nomor urut papan klip berubah setiap ada yang menyalin. Ditunggu sebentar sampai stabil
    /// (aplikasi sering menaruh beberapa format berturut-turut), lalu dibaca jenis dan panjangnya saja.
    /// </summary>
    private void CheckClipboard()
    {
        try
        {
            uint seq = Native.GetClipboardSequenceNumber();
            if (seq != _clipSeq) { _clipSeq = seq; _clipStable = 0; return; }
            if (seq == _clipSeen) return;
            if (++_clipStable < 1) return;
            _clipSeen = seq;
            var c = ReadClip();
            if (c is { } info) Post(() => ClipboardChanged?.Invoke(info));
        }
        catch { }
    }

    private static ClipInfo? ReadClip()
    {
        if (_fmtExclude == 0)
        {
            _fmtExclude = Native.RegisterClipboardFormat("ExcludeClipboardContentFromMonitorProcessing");
            _fmtHistory = Native.RegisterClipboardFormat("CanIncludeInClipboardHistory");
            _fmtIgnore = Native.RegisterClipboardFormat("Clipboard Viewer Ignore");
        }
        // Pengelola kata sandi menandai isinya supaya tidak diawasi. Itu dihormati.
        if (Native.IsClipboardFormatAvailable(_fmtExclude) || Native.IsClipboardFormatAvailable(_fmtIgnore)) return null;

        var owner = Native.GetClipboardOwner();
        if (owner != IntPtr.Zero)
        {
            Native.GetWindowThreadProcessId(owner, out uint pid);
            if (pid == (uint)Environment.ProcessId) return null;
        }

        bool opened = false;
        for (int i = 0; i < 4 && !opened; i++)
        {
            opened = Native.OpenClipboard(IntPtr.Zero);
            if (!opened) Thread.Sleep(15);
        }
        if (!opened) return null;
        try
        {
            if (Native.IsClipboardFormatAvailable(_fmtHistory))
            {
                var h = Native.GetClipboardData(_fmtHistory);
                var p = h == IntPtr.Zero ? IntPtr.Zero : Native.GlobalLock(h);
                if (p != IntPtr.Zero)
                {
                    int allow = Marshal.ReadInt32(p);
                    Native.GlobalUnlock(h);
                    if (allow == 0) return null;
                }
            }
            if (Native.IsClipboardFormatAvailable(15 /*CF_HDROP*/))
            {
                var h = Native.GetClipboardData(15);
                if (h != IntPtr.Zero)
                {
                    uint n = Native.DragQueryFile(h, 0xFFFFFFFF, null, 0);
                    if (n > 0) return new ClipInfo(ClipKind.Files, (int)n);
                }
            }
            if (Native.IsClipboardFormatAvailable(13 /*CF_UNICODETEXT*/))
            {
                var h = Native.GetClipboardData(13);
                var p = h == IntPtr.Zero ? IntPtr.Zero : Native.GlobalLock(h);
                if (p != IntPtr.Zero)
                {
                    try
                    {
                        // Paling banyak 2 juta karakter dihitung; teks sepanjang itu cukup ditulis "2.000.000+".
                        long max = Math.Min((long)Native.GlobalSize(h).ToUInt64() / 2, 2_000_000);
                        int count = 0;
                        for (long i = 0; i < max; i++)
                        {
                            char ch = (char)Marshal.ReadInt16(p, (int)(i * 2));
                            if (ch == '\0') break;
                            if (!char.IsLowSurrogate(ch)) count++;
                        }
                        if (count <= 0) return null;
                        // Riwayat salinan (kalau dinyalakan): simpan teksnya di memori saja, paling panjang 4000 karakter.
                        string? text = null;
                        if (Settings.Current.ClipHistory && count <= 4000)
                            text = Marshal.PtrToStringUni(p, (int)Math.Min(max, 4000));
                        return new ClipInfo(ClipKind.Text, count, text?.Split('\0')[0]);
                    }
                    finally { Native.GlobalUnlock(h); }
                }
            }
            if (Native.IsClipboardFormatAvailable(8 /*CF_DIB*/) || Native.IsClipboardFormatAvailable(2 /*CF_BITMAP*/))
                return new ClipInfo(ClipKind.Image, 1);
            return null;
        }
        finally { Native.CloseClipboard(); }
    }

    /// <summary>
    /// Membaca tingkat suara speaker (hanya angka puncak, bukan isi suaranya) untuk equalizer.
    /// Hanya berjalan selama batang equalizer sedang tampil.
    /// </summary>
    private void MeterLoop()
    {
        IAudioMeterInformation? meter = null;
        long reopenAt = 0;
        var peaks = new float[2];
        int failures = 0;
        while (!_cts.IsCancellationRequested)
        {
            if (!AudioMeter.Wanted)
            {
                if (meter != null) { try { Marshal.ReleaseComObject(meter); } catch { } meter = null; }
                AudioMeter.Silence();
                Thread.Sleep(250);
                continue;
            }
            try
            {
                long now = Environment.TickCount64;
                if (meter == null || now >= reopenAt)
                {
                    // Perangkat bawaan bisa berganti (misalnya earphone dicolok), jadi dibuka ulang sesekali.
                    if (meter != null) { try { Marshal.ReleaseComObject(meter); } catch { } meter = null; }
                    var en = (IMMDeviceEnumerator)new MMDeviceEnumeratorCom();
                    IMMDevice? dev = null;
                    try
                    {
                        if (en.GetDefaultAudioEndpoint(0, 1, out dev) == 0 && dev != null)
                        {
                            var iid = typeof(IAudioMeterInformation).GUID;
                            if (dev.Activate(ref iid, 23, IntPtr.Zero, out var o) == 0) meter = (IAudioMeterInformation)o;
                        }
                    }
                    finally
                    {
                        if (dev != null) { try { Marshal.ReleaseComObject(dev); } catch { } }
                        try { Marshal.ReleaseComObject(en); } catch { }
                    }
                    reopenAt = now + 3000;
                }
                if (meter != null)
                {
                    double l, r;
                    if (meter.GetMeteringChannelCount(out uint ch) == 0 && ch >= 2 && ch <= 32)
                    {
                        // Jumlah kanal harus persis sama (misalnya 6 untuk speaker 5.1); yang dipakai kiri dan kanan depan.
                        if (peaks.Length != ch) peaks = new float[ch];
                        if (meter.GetChannelsPeakValues(ch, peaks) == 0) { l = peaks[0]; r = peaks[1]; }
                        else if (meter.GetPeakValue(out float p2) == 0) { l = r = p2; }
                        else { l = r = 0; }
                    }
                    else if (meter.GetPeakValue(out float pk) == 0) { l = r = pk; }
                    else { l = r = 0; }
                    AudioMeter.Push(l, r);
                    failures = 0;
                }
            }
            catch
            {
                meter = null;
                // Kalau terus gagal, berhenti saja; batang kembali ke gerak biasa.
                if (++failures > 20) return;
                Thread.Sleep(500);
            }
            Thread.Sleep(30);
        }
    }

    // ---------------- Tingkat suara mikrofon ----------------
    private double _micLevel = -1;
    public double MicLevel => Volatile.Read(ref _micLevel);
    public double Volume { get; private set; } = -1;

    /// <summary>Hanya membaca seberapa keras suara masuk (sebuah angka), bukan isi suaranya.</summary>
    private void MicMeterLoop()
    {
        IAudioMeterInformation? meter = null;
        long reopenAt = 0;
        int failures = 0;
        double smooth = 0;
        while (!_cts.IsCancellationRequested)
        {
            bool want = AudioMeter.MicWanted && _privacy.Mic && !MicMuted;
            if (!want)
            {
                if (meter != null) { try { Marshal.ReleaseComObject(meter); } catch { } meter = null; }
                Volatile.Write(ref _micLevel, -1);
                smooth = 0;
                Thread.Sleep(300);
                continue;
            }
            try
            {
                long now = Environment.TickCount64;
                if (meter == null || now >= reopenAt)
                {
                    if (meter != null) { try { Marshal.ReleaseComObject(meter); } catch { } meter = null; }
                    var en = (IMMDeviceEnumerator)new MMDeviceEnumeratorCom();
                    IMMDevice? dev = null;
                    try
                    {
                        // Mikrofon untuk komunikasi (dipakai aplikasi rapat), atau yang umum kalau tidak ada.
                        if ((en.GetDefaultAudioEndpoint(1, 2, out dev) == 0 && dev != null) || (en.GetDefaultAudioEndpoint(1, 0, out dev) == 0 && dev != null))
                        {
                            var iid = typeof(IAudioMeterInformation).GUID;
                            if (dev.Activate(ref iid, 23, IntPtr.Zero, out var o) == 0) meter = (IAudioMeterInformation)o;
                        }
                    }
                    finally
                    {
                        if (dev != null) { try { Marshal.ReleaseComObject(dev); } catch { } }
                        try { Marshal.ReleaseComObject(en); } catch { }
                    }
                    reopenAt = now + 4000;
                }
                if (meter != null && meter.GetPeakValue(out float pk) == 0)
                {
                    double v = Math.Clamp(Math.Sqrt(pk) * 1.4, 0, 1);
                    smooth = v > smooth ? v : smooth * 0.82 + v * 0.18;
                    Volatile.Write(ref _micLevel, smooth);
                    failures = 0;
                }
            }
            catch
            {
                meter = null;
                if (++failures > 20) return;
                Thread.Sleep(500);
            }
            Thread.Sleep(40);
        }
    }

    public event Action<string>? OutputDeviceChanged;
    public event Action<string>? NetworkNameChanged;
    public string? OutputName { get; private set; }
    private int _toggleMute;
    public bool SpeakerMuted { get; private set; }
    public void ToggleSpeakerMute() => Interlocked.Exchange(ref _toggleMute, 1);

    /// <summary>Nama perangkat suara utama, misalnya "Headphone (Realtek Audio)".</summary>
    private static string? DefaultOutputName()
    {
        try
        {
            var en = (IMMDeviceEnumerator)new MMDeviceEnumeratorCom();
            if (en.GetDefaultAudioEndpoint(0, 1, out var dev) != 0 || dev == null) return null;
            if (dev.OpenPropertyStore(0 /*STGM_READ*/, out var ps) != 0 || ps == IntPtr.Zero) return null;
            var store = (IPropertyStore)Marshal.GetObjectForIUnknown(ps);
            try
            {
                var key = new PropertyKey { fmtid = new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"), pid = 14 };
                var pv = new PropVariant();
                if (store.GetValue(ref key, out pv) != 0) return null;
                try { return pv.vt == 31 /*VT_LPWSTR*/ ? Marshal.PtrToStringUni(pv.p) : null; }
                finally { Native.PropVariantClear(ref pv); }
            }
            finally { Marshal.ReleaseComObject(store); Marshal.Release(ps); }
        }
        catch { return null; }
    }

    private string? _lastNet;

    /// <summary>Nama Wi-Fi diperiksa sesekali; kalau berganti ke jaringan lain, pulau memberi tahu.</summary>
    private void CheckNetworkName()
    {
        var n = NetworkName;
        if (n == null) return;
        if (_lastNet != null && n != _lastNet) Post(() => NetworkNameChanged?.Invoke(n));
        _lastNet = n;
    }

    private static (IAudioEndpointVolume?, string?) OpenDefaultVolume()
    {
        var en = (IMMDeviceEnumerator)new MMDeviceEnumeratorCom();
        if (en.GetDefaultAudioEndpoint(0 /*eRender*/, 1 /*eMultimedia*/, out var dev) != 0 || dev == null)
            return (null, null);
        dev.GetId(out var id);
        var iid = typeof(IAudioEndpointVolume).GUID;
        if (dev.Activate(ref iid, 23 /*CLSCTX_ALL*/, IntPtr.Zero, out var o) != 0) return (null, id);
        return ((IAudioEndpointVolume)o, id);
    }

    /// <summary>Mikrofon bawaan untuk umum dan untuk komunikasi (bisa berbeda), tanpa duplikat.</summary>
    private static System.Collections.Generic.List<IAudioEndpointVolume> OpenMicVolumes()
    {
        var list = new System.Collections.Generic.List<IAudioEndpointVolume>();
        var ids = new System.Collections.Generic.HashSet<string>();
        var en = (IMMDeviceEnumerator)new MMDeviceEnumeratorCom();
        try
        {
            foreach (int role in new[] { 0 /*eConsole*/, 2 /*eCommunications*/ })
            {
                if (en.GetDefaultAudioEndpoint(1 /*eCapture*/, role, out var dev) != 0 || dev == null) continue;
                dev.GetId(out var id);
                if (id == null || !ids.Add(id)) continue;
                var iid = typeof(IAudioEndpointVolume).GUID;
                if (dev.Activate(ref iid, 23 /*CLSCTX_ALL*/, IntPtr.Zero, out var o) == 0 && o is IAudioEndpointVolume v)
                    list.Add(v);
            }
        }
        finally { try { Marshal.ReleaseComObject(en); } catch { } }
        return list;
    }

    /// <summary>
    /// Windows mencatat aplikasi yang memakai mikrofon atau kamera di registri. Kalau waktu mulai
    /// sudah tercatat tapi waktu berhenti masih 0, berarti sedang dipakai sekarang.
    /// </summary>
    private static (bool inUse, string app) CapabilityInUse(string capability)
    {
        using var root = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
            @"Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\" + capability);
        if (root == null) return (false, "");
        foreach (var name in root.GetSubKeyNames())
        {
            using var k = root.OpenSubKey(name);
            if (k == null) continue;
            if (name == "NonPackaged")
            {
                foreach (var sub in k.GetSubKeyNames())
                {
                    using var kk = k.OpenSubKey(sub);
                    if (kk != null && Active(kk)) return (true, NiceAppName(sub));
                }
            }
            else if (Active(k)) return (true, NiceAppName(name));
        }
        return (false, "");

        static bool Active(Microsoft.Win32.RegistryKey k)
        {
            long start = Convert.ToInt64(k.GetValue("LastUsedTimeStart") ?? 0L);
            long stop = Convert.ToInt64(k.GetValue("LastUsedTimeStop") ?? 0L);
            return start > 0 && stop == 0;
        }
    }

    private static string NiceAppName(string key)
    {
        // Contoh: "C:#Program Files#Zoom#bin#Zoom.exe" atau "Microsoft.WindowsCamera_8wekyb3d8bbwe".
        var s = key;
        int hash = s.LastIndexOf('#');
        if (hash >= 0) s = s[(hash + 1)..];
        if (s.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) s = s[..^4];
        int us = s.IndexOf('_');
        if (us > 0) s = s[..us];
        int dot = s.LastIndexOf('.');
        if (dot >= 0 && dot < s.Length - 1) s = s[(dot + 1)..];
        var lower = s.ToLowerInvariant();
        if (lower == "windowscamera") return "Kamera";
        if (lower.Contains("teams")) return "Teams";
        if (lower.Contains("zoom")) return "Zoom";
        if (lower.Contains("discord")) return "Discord";
        if (lower == "msedge") return "Edge";
        if (lower.Contains("chrome")) return "Chrome";
        if (lower.Contains("firefox")) return "Firefox";
        return s.Length > 0 ? char.ToUpper(s[0]) + s[1..] : s;
    }

    // ---------------- Bahasa papan ketik ----------------
    private IntPtr _kbWin, _kbLayout;

    /// <summary>
    /// Bahasa papan ketik jendela aktif. Hanya dilaporkan saat berganti di jendela yang sama,
    /// supaya pindah ke aplikasi lain tidak dianggap ganti bahasa.
    /// </summary>
    private void CheckKeyboard()
    {
        try
        {
            var fg = Native.GetForegroundWindow();
            if (fg == IntPtr.Zero) return;
            uint tid = Native.GetWindowThreadProcessId(fg, out _);
            var hkl = Native.GetKeyboardLayout(tid);
            if (hkl == IntPtr.Zero) return;
            bool changed = fg == _kbWin && hkl != _kbLayout && _kbLayout != IntPtr.Zero;
            _kbWin = fg; _kbLayout = hkl;
            if (!changed) return;
            int lang = (int)((long)hkl & 0xFFFF);
            string name;
            try { name = System.Globalization.CultureInfo.GetCultureInfo(lang).DisplayName; }
            catch { name = "0x" + lang.ToString("X4"); }
            KeyboardLayoutChanged?.Invoke(name);
        }
        catch { }
    }

    private bool? _saver;

    private void CheckSaver()
    {
        if (!Native.GetSystemPowerStatus(out var s)) return;
        bool on = (s.SystemStatusFlag & 1) != 0;
        if (_saver.HasValue && on != _saver.Value) Post(() => BatterySaverChanged?.Invoke(on));
        _saver = on;
    }

    private static BatteryInfo ReadBattery()
    {
        if (!Native.GetSystemPowerStatus(out var s)) return new BatteryInfo(false, 0, false, true);
        bool has = s.BatteryFlag != 255 && (s.BatteryFlag & 128) == 0;
        int pct = s.BatteryLifePercent == 255 ? 0 : s.BatteryLifePercent;
        bool plugged = s.ACLineStatus == 1;
        bool charging = (s.BatteryFlag & 8) != 0 || (plugged && pct < 100);
        // Perkiraan sisa waktu dibulatkan ke 5 menit supaya tidak berubah-ubah terus.
        int left = !plugged && s.BatteryLifeTime > 0 ? (int)Math.Round(s.BatteryLifeTime / 300.0) * 300 : -1;
        return new BatteryInfo(has, pct, has && charging, plugged, left);
    }

    // Penjaga terakhir: kalau keadaan menyingkir berganti terlalu sering, pulau tidak ikut berkedip.
    private readonly System.Collections.Generic.Queue<DateTime> _coverFlips = new();
    private DateTime _coverHoldUntil;
    private IntPtr _coverFg;
    private bool _lastRaw;

    /// <summary>
    /// Kalau pulau sudah 4 kali berganti antara tampil dan menyingkir dalam 20 detik untuk jendela yang sama,
    /// tahan pulau tetap menyingkir selama 30 detik, selama jendela itu masih menempel di atas layar. Lebih baik diam di pinggir daripada muncul dan hilang terus.
    /// </summary>
    private bool SteadyCovered(bool covered)
    {
        var now = DateTime.UtcNow;
        var fg = Native.GetForegroundWindow();
        if (fg != _coverFg) { _coverFg = fg; _coverFlips.Clear(); _coverHoldUntil = default; }
        if (now < _coverHoldUntil && _lastRaw) return true;
        if (covered == _topCovered) return covered;
        while (_coverFlips.Count > 0 && now - _coverFlips.Peek() > TimeSpan.FromSeconds(20)) _coverFlips.Dequeue();
        _coverFlips.Enqueue(now);
        if (_coverFlips.Count >= 4) { _coverFlips.Clear(); _coverHoldUntil = now.AddSeconds(30); return true; }
        return covered;
    }

    /// <summary>
    /// Cek jendela aktif: layar penuh (pulau disembunyikan), atau menutupi bagian atas layar
    /// di bawah pulau, misalnya browser yang dimaksimalkan dengan deretan tab (pulau menyingkir).
    /// </summary>
    private (bool fullscreen, bool topCovered) CheckForeground()
    {
        _lastRaw = false;
        var fg = Native.GetForegroundWindow();
        if (fg == IntPtr.Zero || fg == OwnWindow || fg == Native.GetShellWindow() || fg == Native.GetDesktopWindow())
            return (false, false);
        var cls = Native.ClassName(fg);
        if (cls is "Progman" or "WorkerW" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd"
            or "NotifyIconOverflowWindow" or "TopLevelWindowForOverflowXamlIsland" or "Windows.UI.Core.CoreWindow"
            or "XamlExplorerHostIslandWindow" or "ForegroundStaging")
            return (false, false);
        Native.GetWindowThreadProcessId(fg, out uint pid);
        if (pid == (uint)Environment.ProcessId) return (false, false);
        if (Native.IsIconic(fg) || !Native.IsWindowVisible(fg)) return (false, false);
        if (!Native.GetWindowRect(fg, out var r)) return (false, false);
        var mon = Native.MonitorFromWindow(fg, Native.MONITOR_DEFAULTTONEAREST);
        var mi = new Native.MONITORINFO { cbSize = Marshal.SizeOf<Native.MONITORINFO>() };
        if (!Native.GetMonitorInfo(mon, ref mi)) return (false, false);
        // Hanya jendela di layar tempat pulau berada yang diperhitungkan.
        var own = OwnWindow != IntPtr.Zero ? Native.MonitorFromWindow(OwnWindow, Native.MONITOR_DEFAULTTONEAREST) : IntPtr.Zero;
        if (own != IntPtr.Zero ? mon != own : (mi.dwFlags & Native.MONITORINFOF_PRIMARY) == 0) return (false, false);

        bool fs = r.Left <= mi.rcMonitor.Left && r.Top <= mi.rcMonitor.Top &&
                  r.Right >= mi.rcMonitor.Right && r.Bottom >= mi.rcMonitor.Bottom;
        // Jendela biasa yang dimaksimalkan (punya bilah judul) bukan layar penuh, walaupun tepinya sedikit
        // melewati layar, misalnya saat bilah tugas disembunyikan otomatis. Pulau cukup menyingkir, tidak hilang.
        if (fs && Native.IsZoomed(fg) && (Native.GetWindowLongPtr(fg, Native.GWL_STYLE).ToInt64() & Native.WS_CAPTION) == Native.WS_CAPTION)
            fs = false;

        // Jendela yang bagian atasnya menempel ke atas layar dan melewati posisi pulau.
        var span = IslandSpan?.Invoke() ?? ((mi.rcMonitor.Left + mi.rcMonitor.Right) / 2 - 120,
                                           (mi.rcMonitor.Left + mi.rcMonitor.Right) / 2 + 120);
        bool nearTop = r.Top <= mi.rcWork.Top + 12;
        bool overlaps = r.Left < span.right && r.Right > span.left;
        bool tall = r.Bottom - r.Top > 200;
        bool raw = !fs && nearTop && overlaps && tall;
        _lastRaw = raw;
        // Mode pintar: pulau hanya menyingkir kalau di bagian atas jendela itu ada tab, tulisan, atau tombol.
        // Kalau hanya latar polos aplikasi, pulau tetap tampil.
        if (raw && Settings.Current.CoverMode != "always" && IslandRegion != null)
        {
            double k = Math.Max(0.5, (span.right - span.left) / 350.0);
            var busy = BehindCheck.Busy(IslandRegion(), k);
            if (busy == null) return (fs, raw);
            if (busy.Value) { _calmRun = 0; if (++_busyRun >= 2) _smartCovered = true; }
            else { _busyRun = 0; if (++_calmRun >= 4) _smartCovered = false; }
            return (fs, _smartCovered);
        }
        _busyRun = _calmRun = 0;
        _smartCovered = false;
        return (fs, raw);
    }

    // ---------------- Kecerahan (laptop) ----------------
    // ---------------- Kecerahan ----------------
    public int Brightness { get; private set; } = -1;
    private int _pendingBrightness = -1;

    /// <summary>Baca kecerahan sekarang. -1 kalau layar ini tidak mendukung.</summary>
    private static int ReadBrightness()
    {
        try
        {
            using var s = new ManagementObjectSearcher(new ManagementScope(@"root\WMI"), new SelectQuery("WmiMonitorBrightness"));
            foreach (ManagementObject o in s.Get())
                using (o) return Convert.ToInt32(o["CurrentBrightness"]);
        }
        catch { }
        return -1;
    }

    public void SetBrightness(int value)
    {
        value = Math.Clamp(value, 0, 100);
        Brightness = value;
        // Diterapkan di utas latar, supaya penggeser tetap lancar.
        if (Interlocked.Exchange(ref _pendingBrightness, value) >= 0) return;
        Task.Run(() =>
        {
            while (true)
            {
                int v = Interlocked.Exchange(ref _pendingBrightness, -1);
                if (v < 0) return;
                try
                {
                    using var s = new ManagementObjectSearcher(new ManagementScope(@"root\WMI"), new SelectQuery("WmiMonitorBrightnessMethods"));
                    foreach (ManagementObject o in s.Get())
                        using (o) o.InvokeMethod("WmiSetBrightness", new object[] { (uint)1, (byte)v });
                }
                catch { }
                Thread.Sleep(60);
            }
        });
    }

    private void StartBrightness()
    {
        Task.Run(() => Brightness = ReadBrightness());
        try
        {
            var scope = new ManagementScope(@"root\WMI");
            var q = new EventQuery("SELECT * FROM WmiMonitorBrightnessEvent");
            _brightnessWatcher = new ManagementEventWatcher(scope, q);
            _brightnessWatcher.EventArrived += (_, e) =>
            {
                try
                {
                    int b = Convert.ToInt32(e.NewEvent.Properties["Brightness"].Value);
                    Brightness = b;
                    Post(() => BrightnessChanged?.Invoke(b));
                }
                catch { }
            };
            _brightnessWatcher.Start();
        }
        catch
        {
            // Monitor eksternal / PC desktop biasanya tidak mendukung ini. Tidak apa-apa.
            _brightnessWatcher = null;
        }
    }

    // ---------------- Media ----------------
    private async Task StartMediaAsync()
    {
        try
        {
            _manager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
            _manager.CurrentSessionChanged += (_, _) => AttachSession();
            _manager.SessionsChanged += (_, _) => AttachSession();
            AttachSession();
        }
        catch (Exception ex) { Debug.WriteLine(ex); }
    }

    // ---------------- Beberapa sesi media (7.0) ----------------
    // Windows bisa punya beberapa pemutar sekaligus (Spotify, YouTube di browser, VLC).
    // Pulau memilih yang sedang berputar, atau yang dipilih pengguna dari daftar.
    private readonly System.Collections.Generic.HashSet<GlobalSystemMediaTransportControlsSession> _watched = new();
    private string? _pickedApp;
    public event Action? MediaSourcesChanged;
    public bool PresentationMode { get; private set; }
    public event Action<bool>? PresentationChanged;
    public System.Collections.Generic.IReadOnlyList<MediaSourceInfo> MediaSources { get; private set; } = Array.Empty<MediaSourceInfo>();
    public string? PickedMediaApp => _pickedApp;

    public void PickMediaSource(string? appId)
    {
        _pickedApp = string.IsNullOrEmpty(appId) ? null : appId;
        AttachSession();
    }

    private void AttachSession()
    {
        GlobalSystemMediaTransportControlsSession? s = null;
        try
        {
            var all = _manager?.GetSessions()?.ToList() ?? new();
            // Pantau perubahan putar/jeda di semua sesi, bukan hanya yang tampil.
            foreach (var x in all)
                if (_watched.Add(x)) x.PlaybackInfoChanged += OnAnySessionPlayback;
            foreach (var x in _watched.Where(w => !all.Contains(w)).ToList())
            { x.PlaybackInfoChanged -= OnAnySessionPlayback; _watched.Remove(x); }

            static bool Playing(GlobalSystemMediaTransportControlsSession x)
            {
                try { return x.GetPlaybackInfo()?.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing; }
                catch { return false; }
            }
            var current = _manager?.GetCurrentSession();
            if (_pickedApp != null) s = all.FirstOrDefault(x => x.SourceAppUserModelId == _pickedApp);
            if (s == null)
            {
                if (_pickedApp != null) _pickedApp = null; // pemutar yang dipilih sudah ditutup
                // Yang sedang berputar didahulukan. Kalau Windows menganggap pemutar yang dijeda sebagai yang utama,
                // padahal pemutar lain sedang berputar, pulau menampilkan yang berputar.
                s = current != null && Playing(current) ? current : all.FirstOrDefault(Playing) ?? current;
            }
            var list = all.Select(x => new MediaSourceInfo(x.SourceAppUserModelId ?? "", FriendlyAppName(x.SourceAppUserModelId), Playing(x)))
                          .Where(m => m.AppId.Length > 0).GroupBy(m => m.AppId).Select(g => g.First()).ToList();
            bool changed = list.Count != MediaSources.Count || list.Where((m, i) => m != MediaSources[i]).Any();
            MediaSources = list;
            if (changed) Post(() => MediaSourcesChanged?.Invoke());
        }
        catch { s = _manager?.GetCurrentSession(); }

        if (!ReferenceEquals(s, _session))
        {
            if (_session != null)
            {
                _session.MediaPropertiesChanged -= OnSessionEvent;
                _session.PlaybackInfoChanged -= OnSessionEvent;
                _session.TimelinePropertiesChanged -= OnSessionEvent;
            }
            _session = s;
            if (_session != null)
            {
                _session.MediaPropertiesChanged += OnSessionEvent;
                _session.PlaybackInfoChanged += OnSessionEvent;
                _session.TimelinePropertiesChanged += OnSessionEvent;
            }
        }
        ScheduleRefresh();
    }

    private DateTime _lastAnyPlayback;
    private void OnAnySessionPlayback(GlobalSystemMediaTransportControlsSession sender, object args)
    {
        // Banyak aplikasi mengirim kabar ini berkali-kali dalam sedetik; cukup ditanggapi sekali.
        var now = DateTime.UtcNow;
        if ((now - _lastAnyPlayback).TotalMilliseconds < 300) { ScheduleAttach(); return; }
        _lastAnyPlayback = now;
        ScheduleAttach();
    }

    private CancellationTokenSource? _attachDebounce;
    private void ScheduleAttach()
    {
        _attachDebounce?.Cancel();
        var cts = _attachDebounce = new CancellationTokenSource();
        _ = Task.Run(async () =>
        {
            try { await Task.Delay(350, cts.Token); AttachSession(); }
            catch (OperationCanceledException) { }
            catch (Exception ex) { Debug.WriteLine(ex); }
        });
    }

    private void OnSessionEvent(GlobalSystemMediaTransportControlsSession sender, object args) => ScheduleRefresh();

    private void ScheduleRefresh()
    {
        _refreshDebounce?.Cancel();
        var cts = _refreshDebounce = new CancellationTokenSource();
        _ = Task.Run(async () =>
        {
            try { await Task.Delay(150, cts.Token); await RefreshMediaAsync(); }
            catch (OperationCanceledException) { }
            catch (Exception ex) { Debug.WriteLine(ex); }
        });
    }

    private async Task RefreshMediaAsync()
    {
        await _refreshLock.WaitAsync();
        try
        {
            var s = _session;
            MediaInfo? info = null;
            if (s != null)
            {
                var props = await s.TryGetMediaPropertiesAsync();
                var pb = s.GetPlaybackInfo();
                var tl = s.GetTimelineProperties();
                if (props != null && !string.IsNullOrWhiteSpace(props.Title))
                {
                    var prev = CurrentMedia;
                    Bitmap? thumb = null;
                    bool same = prev != null && prev.Title == props.Title && prev.Artist == props.Artist;
                    if (same && prev!.Thumbnail != null) thumb = prev.Thumbnail;
                    else if (props.Thumbnail != null)
                    {
                        try
                        {
                            using var ras = await props.Thumbnail.OpenReadAsync();
                            using var st = ras.AsStreamForRead();
                            var ms = new MemoryStream();
                            await st.CopyToAsync(ms);
                            ms.Position = 0;
                            thumb = Bitmap.DecodeToWidth(ms, 192);
                        }
                        catch { thumb = null; }
                    }

                    var dur = tl.EndTime - tl.StartTime;
                    var pos = tl.Position - tl.StartTime;
                    info = new MediaInfo
                    {
                        Title = props.Title,
                        Album = props.AlbumTitle ?? "",
                        Artist = string.IsNullOrWhiteSpace(props.Artist) ? props.AlbumArtist ?? "" : props.Artist,
                        AppName = FriendlyAppName(s.SourceAppUserModelId),
                        Thumbnail = thumb,
                        IsPlaying = pb?.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing,
                        Duration = dur > TimeSpan.Zero ? dur : TimeSpan.Zero,
                        Position = pos > TimeSpan.Zero ? pos : TimeSpan.Zero,
                        PositionUpdatedAt = tl.LastUpdatedTime.Year > 2000 ? tl.LastUpdatedTime : DateTimeOffset.Now,
                        CanSkip = pb?.Controls?.IsNextEnabled ?? true,
                        AppId = s.SourceAppUserModelId ?? "",
                        Shuffle = pb?.Controls?.IsShuffleEnabled == true ? pb.IsShuffleActive ?? false : null,
                        Repeat = pb?.Controls?.IsRepeatEnabled == true
                            ? pb.AutoRepeatMode switch
                            {
                                Windows.Media.MediaPlaybackAutoRepeatMode.Track => 1,
                                Windows.Media.MediaPlaybackAutoRepeatMode.List => 2,
                                _ => 0,
                            }
                            : null,
                    };
                }
            }
            CurrentMedia = info;
            Post(() => MediaChanged?.Invoke(info));
        }
        finally { _refreshLock.Release(); }
    }

    private static string FriendlyAppName(string? aumid)
    {
        if (string.IsNullOrEmpty(aumid)) return "";
        var s = aumid;
        int bang = s.LastIndexOf('!');
        if (bang >= 0) s = s[(bang + 1)..];
        if (s.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) s = s[..^4];
        var lower = s.ToLowerInvariant();
        if (lower.Contains("spotify")) return "Spotify";
        if (lower.Contains("chrome")) return "Chrome";
        if (lower.Contains("msedge") || lower == "microsoftedge") return "Edge";
        if (lower.Contains("firefox")) return "Firefox";
        if (lower.Contains("zunemusic") || lower.Contains("music")) return "Media Player";
        if (lower.Contains("vlc")) return "VLC";
        if (lower.Contains("youtube")) return "YouTube";
        return s.Length > 0 ? char.ToUpper(s[0]) + s[1..] : s;
    }

    public async Task PlayPauseAsync() { try { if (_session != null) await _session.TryTogglePlayPauseAsync(); } catch { } }
    public async Task NextAsync() { try { if (_session != null) await _session.TrySkipNextAsync(); } catch { } }
    public async Task PreviousAsync() { try { if (_session != null) await _session.TrySkipPreviousAsync(); } catch { } }

    public async Task ToggleShuffleAsync()
    {
        try
        {
            var s = _session;
            if (s == null) return;
            var pb = s.GetPlaybackInfo();
            await s.TryChangeShuffleActiveAsync(!(pb?.IsShuffleActive ?? false));
        }
        catch { }
    }

    public async Task CycleRepeatAsync()
    {
        try
        {
            var s = _session;
            if (s == null) return;
            var cur = s.GetPlaybackInfo()?.AutoRepeatMode ?? Windows.Media.MediaPlaybackAutoRepeatMode.None;
            var next = cur switch
            {
                Windows.Media.MediaPlaybackAutoRepeatMode.None => Windows.Media.MediaPlaybackAutoRepeatMode.List,
                Windows.Media.MediaPlaybackAutoRepeatMode.List => Windows.Media.MediaPlaybackAutoRepeatMode.Track,
                _ => Windows.Media.MediaPlaybackAutoRepeatMode.None,
            };
            await s.TryChangeAutoRepeatModeAsync(next);
        }
        catch { }
    }

    public async Task SeekAsync(TimeSpan position)
    {
        try
        {
            var s = _session;
            if (s == null) return;
            var tl = s.GetTimelineProperties();
            await s.TryChangePlaybackPositionAsync((tl.StartTime + position).Ticks);
        }
        catch { }
    }

    // Diterapkan oleh utas pemantau (pemilik objek volume) pada putaran berikutnya.
    private double _pendingVolume;
    private readonly object _volLock = new();
    public void ChangeVolume(double delta)
    {
        lock (_volLock) _pendingVolume += delta;
    }

    // Volume mutlak dari penggeser; -1 artinya tidak ada.
    private double _pendingAbs = -1;
    public void SetVolume(double level)
    {
        lock (_volLock) { _pendingAbs = Math.Clamp(level, 0, 1); _pendingVolume = 0; }
    }

    public void Dispose()
    {
        _cts.Cancel();
        _capsTimer?.Stop();
        _downloads?.Dispose();
        _shots?.Dispose();
        _bt?.Dispose();
        try { _brightnessWatcher?.Stop(); _brightnessWatcher?.Dispose(); } catch { }
    }
}
#endif
