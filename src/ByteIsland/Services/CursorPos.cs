using System;
using System.Runtime.InteropServices;
using Avalonia;

namespace ByteIsland.Services;

/// <summary>Posisi kursor di layar (piksel fisik).</summary>
internal static class CursorPos
{
    public static bool TryGet(out PixelPoint p)
    {
        p = default;
        try
        {
#if WINDOWS
            if (!Native.GetCursorPos(out var c)) return false;
            p = new PixelPoint(c.X, c.Y);
            return true;
#else
            if (!OperatingSystem.IsLinux()) return false;
            if (_display == IntPtr.Zero) _display = XOpenDisplay(IntPtr.Zero);
            if (_display == IntPtr.Zero) return false;
            var root = XDefaultRootWindow(_display);
            if (!XQueryPointer(_display, root, out _, out _, out int x, out int y, out _, out _, out _)) return false;
            p = new PixelPoint(x, y);
            return true;
#endif
        }
        catch { return false; }
    }

#if !WINDOWS
    private static IntPtr _display;
    [DllImport("libX11.so.6")] private static extern IntPtr XOpenDisplay(IntPtr name);
    [DllImport("libX11.so.6")] private static extern IntPtr XDefaultRootWindow(IntPtr d);
    [DllImport("libX11.so.6")]
    private static extern bool XQueryPointer(IntPtr d, IntPtr w, out IntPtr root, out IntPtr child,
        out int rootX, out int rootY, out int winX, out int winY, out uint mask);
#endif
}
