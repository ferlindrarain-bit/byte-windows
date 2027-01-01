#if WINDOWS
using System;
using System.Runtime.InteropServices;

namespace ByteIsland.Services;

/// <summary>
/// Melihat apakah ada isi (tab, tulisan, tombol) di samping pulau, di bagian atas layar.
/// Hanya warna piksel di dua jalur kecil kiri dan kanan pulau yang dibaca, langsung dihitung, lalu dibuang.
/// Tidak ada gambar yang disimpan.
/// </summary>
internal static class BehindCheck
{
    /// <summary>Bagian dari jalur yang berisi tepi tajam (huruf, garis tab). Di atas angka ini dianggap ada isi.</summary>
    private const double BusyShare = 0.004;

    /// <summary>True kalau ada isi di samping pulau, false kalau hanya latar polos, null kalau tidak bisa dibaca.</summary>
    public static bool? Busy((int left, int top, int right, int bottom, int screenTop) island, double scale)
    {
        if (island.right <= island.left) return null;
        int w = (int)Math.Round(72 * scale);
        int gap = (int)Math.Round(8 * scale);
        int top = island.screenTop + Math.Max(3, (int)Math.Round(3 * scale));
        int bottom = Math.Max(island.bottom, island.screenTop + (int)Math.Round(40 * scale));
        int h = bottom - top;
        if (h < 8 || w < 8) return null;
        double l = Share(island.left - gap - w, top, w, h);
        double r = Share(island.right + gap, top, w, h);
        if (l < 0 && r < 0) return null;
        return Math.Max(l, r) > BusyShare;
    }

    /// <summary>Bagian piksel yang warnanya jauh berbeda dari tetangga kirinya. -1 kalau gagal.</summary>
    private static double Share(int x, int y, int w, int h)
    {
        IntPtr screen = IntPtr.Zero, mem = IntPtr.Zero, bmp = IntPtr.Zero, old = IntPtr.Zero;
        try
        {
            screen = Native.GetDC(IntPtr.Zero);
            if (screen == IntPtr.Zero) return -1;
            mem = Native.CreateCompatibleDC(screen);
            var bi = new Native.BITMAPINFOHEADER
            {
                biSize = (uint)Marshal.SizeOf<Native.BITMAPINFOHEADER>(), biWidth = w, biHeight = -h, biPlanes = 1, biBitCount = 32,
            };
            bmp = Native.CreateDIBSection(mem, ref bi, 0, out var bits, IntPtr.Zero, 0);
            if (bmp == IntPtr.Zero || bits == IntPtr.Zero) return -1;
            old = Native.SelectObject(mem, bmp);
            const uint SRCCOPY = 0x00CC0020;
            if (!Native.BitBlt(mem, 0, 0, w, h, screen, x, y, SRCCOPY)) return -1;
            var px = new int[w * h];
            Marshal.Copy(bits, px, 0, px.Length);
            int edges = 0;
            for (int row = 0; row < h; row++)
            {
                int i = row * w;
                int prev = Luma(px[i]);
                for (int col = 1; col < w; col++)
                {
                    int cur = Luma(px[i + col]);
                    if (Math.Abs(cur - prev) > 24) edges++;
                    prev = cur;
                }
            }
            return (double)edges / (w * h);
        }
        catch { return -1; }
        finally
        {
            if (old != IntPtr.Zero && mem != IntPtr.Zero) Native.SelectObject(mem, old);
            if (bmp != IntPtr.Zero) Native.DeleteObject(bmp);
            if (mem != IntPtr.Zero) Native.DeleteDC(mem);
            if (screen != IntPtr.Zero) Native.ReleaseDC(IntPtr.Zero, screen);
        }
    }

    private static int Luma(int bgra) => (((bgra >> 16) & 0xFF) * 77 + ((bgra >> 8) & 0xFF) * 150 + (bgra & 0xFF) * 29) >> 8;
}
#endif
