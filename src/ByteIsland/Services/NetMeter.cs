using System;
using System.Net.NetworkInformation;

namespace ByteIsland.Services;

/// <summary>Kecepatan internet saat ini (byte per detik), dihitung dari jumlah data semua kartu jaringan.</summary>
public sealed class NetMeter
{
    private long _lastRx = -1, _lastTx = -1;
    private DateTime _lastAt;
    public double Down { get; private set; }
    public double Up { get; private set; }

    public void Sample()
    {
        try
        {
            long rx = 0, tx = 0;
            foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != OperationalStatus.Up || ni.NetworkInterfaceType is NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel) continue;
                var st = ni.GetIPStatistics();
                rx += st.BytesReceived;
                tx += st.BytesSent;
            }
            var now = DateTime.UtcNow;
            if (_lastRx >= 0)
            {
                double dt = Math.Max(0.2, (now - _lastAt).TotalSeconds);
                Down = Math.Max(0, (rx - _lastRx) / dt);
                Up = Math.Max(0, (tx - _lastTx) / dt);
            }
            _lastRx = rx; _lastTx = tx; _lastAt = now;
        }
        catch { Down = Up = 0; }
    }

    /// <summary>Tulisan pendek, misalnya "1,2 MB/s" atau "340 KB/s".</summary>
    public static string Fmt(double bps, System.Globalization.CultureInfo c)
    {
        if (bps >= 1024 * 1024) return (bps / 1048576).ToString(bps >= 10 * 1048576 ? "0" : "0.0", c) + " MB/s";
        if (bps >= 1024) return (bps / 1024).ToString("0", c) + " KB/s";
        return "0 KB/s";
    }
}
