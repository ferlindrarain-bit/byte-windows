using System;
using System.Linq;
using Avalonia;
using Avalonia.Input;
using Avalonia.Threading;

namespace ByteIsland;

/// <summary>Byte 6.0: Ctrl + seret untuk memindahkan pulau, dan pemulihan setelah tidur atau layar berubah.</summary>
public partial class IslandView
{
    private PixelPoint? _moveFrom;
    private bool _moved;
    /// <summary>Pulau diseret: geser (piksel layar) dari posisi awal. Diisi jendela.</summary>
    public Action<PixelPoint, bool>? MoveBy;

    private void OnMovePressed(object? sender, PointerPressedEventArgs e)
    {
        var pt = e.GetCurrentPoint(PillHost);
        if (!pt.Properties.IsLeftButtonPressed || (e.KeyModifiers & KeyModifiers.Control) == 0 || MoveBy == null) return;
        if (!HitRect.Contains(e.GetPosition(PillHost))) return;
        _moveFrom = PillHost.PointToScreen(e.GetPosition(PillHost));
        _moved = false;
        _pressAt = DateTime.MinValue;
        e.Pointer.Capture(PillHost);
        e.Handled = true;
    }

    private void OnMoveMoved(object? sender, PointerEventArgs e)
    {
        if (_moveFrom is not { } from) return;
        var now = PillHost.PointToScreen(e.GetPosition(PillHost));
        var d = new PixelPoint(now.X - from.X, now.Y - from.Y);
        if (!_moved && Math.Abs(d.X) + Math.Abs(d.Y) < 4) { e.Handled = true; return; }
        _moved = true;
        MoveBy?.Invoke(d, false);
        e.Handled = true;
    }

    private void OnMoveReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (_moveFrom is not { } from) return;
        var now = PillHost.PointToScreen(e.GetPosition(PillHost));
        _moveFrom = null;
        if (e.Pointer.Captured == PillHost) e.Pointer.Capture(null);
        if (_moved) MoveBy?.Invoke(new PixelPoint(now.X - from.X, now.Y - from.Y), true);
        e.Handled = true;
    }

    // ---------------- Setelah tidur ----------------
    private DateTime _lastHalf = DateTime.Now;
    /// <summary>Komputer bangun dari tidur (jeda antar detak lebih dari 20 detik). Diisi jendela.</summary>
    public event Action? Resumed;

    private void CheckResume(DateTime now)
    {
        var gap = now - _lastHalf;
        _lastHalf = now;
        if (gap.TotalSeconds < 20) return;
        // Setelah tidur: paksa baca ulang cuaca, kalender, dan letak pulau. Antrean lama sudah basi.
        _queue.Clear();
        UpdateQueueBadge();
        _icsNextLoad = DateTime.MinValue;
        _statsCacheAt = DateTime.MinValue;
        Resumed?.Invoke();
        Apply();
    }
}

public partial class IslandView
{
    // ---- Untuk uji otomatis dan pratinjau ----
    public void DemoPanel6(string which) => TogglePanel(which == "monitor" ? PanelKind.Monitor : PanelKind.Activities);
    public string DemoV6Text() =>
        $"popup={_popup} notice={NoticeTitle.Text} queued={_queue.Count} queue=[{string.Join(",", _queue.Select(q => q.Title))}]\n" +
        $"bubble={_bubbleAct?.Title ?? "-"} bubbleRect={Surface.BubbleRect} pill={Surface.PillRect}\n" +
        $"panel={_panel} acts=[{string.Join(" | ", CurrentActivities().Select(a => a.Id + ":" + a.Title + ":" + a.Sub))}]\n" +
        $"theme={PillSurface.Theme} offset={Settings.Current.OffsetX} gap={Settings.Current.TopGap} events={ByteIsland.Services.IcsCalendar.Events.Count} icsErr={ByteIsland.Services.IcsCalendar.LastError}";
}
