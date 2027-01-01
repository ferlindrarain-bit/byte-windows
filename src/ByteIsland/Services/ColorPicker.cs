using System;

namespace ByteIsland.Services;

/// <summary>Membaca warna piksel di bawah kursor (untuk pengambil warna Ctrl+Alt+P).</summary>
public static class ColorPicker
{
    /// <summary>Warna di bawah kursor sebagai (R, G, B), atau null kalau tidak bisa dibaca.</summary>
    public static (byte R, byte G, byte B)? AtCursor()
    {
#if !WINDOWS
        return (124, 92, 246);
#else
        try
        {
            if (!Native.GetCursorPos(out var p)) return null;
            IntPtr dc = Native.GetDC(IntPtr.Zero);
            if (dc == IntPtr.Zero) return null;
            try
            {
                uint c = Native.GetPixel(dc, p.X, p.Y);
                if (c == 0xFFFFFFFF) return null;
                return ((byte)(c & 0xFF), (byte)((c >> 8) & 0xFF), (byte)((c >> 16) & 0xFF));
            }
            finally { Native.ReleaseDC(IntPtr.Zero, dc); }
        }
        catch { return null; }
#endif
    }
}
