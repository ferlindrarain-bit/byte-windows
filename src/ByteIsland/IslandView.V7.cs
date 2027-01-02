using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using ByteIsland.Services;

namespace ByteIsland;

/// <summary>ByteIsland 7.0: pilihan pemutar saat ada beberapa aplikasi musik atau video sekaligus.</summary>
public partial class IslandView
{
    /// <summary>Pulau tetap terbuka walau kursor keluar, misalnya selama menu kecil dari pulau terbuka.</summary>
    private bool _holdOpen;

    private void AttachV7(ISystemSource src)
    {
        src.MediaSourcesChanged += () => { UpdateMediaSourceLabel(); };
        MediaApp.PointerPressed += (_, e) =>
        {
            if (!e.GetCurrentPoint(MediaApp).Properties.IsLeftButtonPressed || _src!.MediaSources.Count < 2) return;
            e.Handled = true;
            ShowMediaSourceMenu();
        };
        AttachV7b(src);
    }

    /// <summary>Nama pemutar di pulau terbuka. Kalau ada beberapa pemutar, namanya bisa diklik untuk memilih.</summary>
    private void UpdateMediaSourceLabel()
    {
        var m = _media;
        string name = m == null || string.IsNullOrEmpty(m.AppName) ? L.T("Sedang diputar", "Now playing") : m.AppName;
        int n = _src!.MediaSources.Count;
        if (n >= 2)
        {
            MediaApp.Text = name + L.T($"  ·  {n} pemutar ▾", $"  ·  {n} players ▾");
            MediaApp.IsVisible = true;
            MediaApp.Cursor = new Cursor(StandardCursorType.Hand);
            ToolTip.SetTip(MediaApp, L.T("Pilih pemutar yang ditampilkan", "Choose which player to show"));
        }
        else
        {
            MediaApp.Text = name;
            MediaApp.IsVisible = Settings.Current.ShowAppName;
            MediaApp.Cursor = Cursor.Default;
            ToolTip.SetTip(MediaApp, null);
        }
    }

    private void ShowMediaSourceMenu()
    {
        var items = new List<object>();
        var picked = _src!.PickedMediaApp;
        MenuItem Item(string header, bool check, Action act)
        {
            var mi = new MenuItem { Header = header, Icon = check ? new TextBlock { Text = "✓", Foreground = new SolidColorBrush(_accent) } : null };
            mi.Click += (_, _) => act();
            return mi;
        }
        items.Add(Item(L.T("Otomatis: yang sedang diputar", "Automatic: whatever is playing"), picked == null, () => _src!.PickMediaSource(null)));
        items.Add(new Separator());
        foreach (var s in _src!.MediaSources)
        {
            string label = s.Name + (s.Playing ? L.T(" · sedang diputar", " · playing") : L.T(" · dijeda", " · paused"));
            string id = s.AppId;
            items.Add(Item(label, picked == id, () => _src!.PickMediaSource(id)));
        }
        var menu = new ContextMenu
        {
            ItemsSource = items, Placement = PlacementMode.Pointer,
            Background = new SolidColorBrush(Color.FromArgb(246, 24, 24, 27)), BorderBrush = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)),
            BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(5), FontSize = 13,
        };
        _holdOpen = true;
        menu.Closed += (_, _) => { _holdOpen = false; _pointerChangedAt = DateTime.Now; };
        menu.Open(MediaApp);
    }

    /// <summary>Pratinjau: dua pemutar sekaligus.</summary>
    public void PreviewMediaSources()
    {
        if (_src is DemoSource d)
            d.SetDemoSources(new MediaSourceInfo("Spotify.exe", "Spotify", true), new MediaSourceInfo("Chrome", "Chrome", false));
        _hover = true; Apply();
    }
}
