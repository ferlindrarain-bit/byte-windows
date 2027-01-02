using System.Linq;
using System;
using System.IO;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using ByteIsland;
using ByteIsland.Services;

// Uji pemeriksa versi: cetak hasilnya saja.
if (args.Length > 0 && args[0] == "--update")
{
    var r = UpdateChecker.CheckAsync().GetAwaiter().GetResult();
    Console.WriteLine($"ok={r.Ok} newer={r.Newer} latest={r.Latest} url={r.Url}");
    return;
}

// Merender setiap keadaan pulau ke PNG, di atas latar contoh.
var outDir = args.Length > 0 ? args[0] : "previews";
Directory.CreateDirectory(outDir);

App.PreviewMode = true;
IslandView.AnimationsEnabled = false;
EqBars.AnimationsEnabled = false;
RollingText.Enabled = false;

AppBuilder.Configure<App>()
    .UseSkia()
    .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
    .WithInterFont()
    .SetupWithoutStarting();
Settings.Current.Language = Environment.GetEnvironmentVariable("BYTE_PREV_LANG") ?? "id";

// Lirik contoh untuk lagu demo (teks karangan sendiri), supaya pratinjau tidak butuh internet.
var demoLines = L.En ? new (double t, string text)[]
{
    (60, "Harbor lights begin to glow"), (66, "Southern wind brings the news"), (72, "Little waves are calling out"),
    (78, "On the pier I wait for you"), (84, "Sunset settles, soft and slow"), (90, "Orange light inside your eyes"),
    (96, "We go home before the night"),
} : new (double t, string text)[]
{
    (60, "Lampu kapal mulai menyala"), (66, "Angin selatan membawa kabar"), (72, "Ombak kecil memanggil nama"),
    (78, "Di dermaga aku menunggu"), (84, "Senja turun pelan-pelan"), (90, "Warna jingga di matamu"),
    (96, "Kita pulang sebelum malam"),
};
IslandView.LyricsProvider = m => System.Threading.Tasks.Task.FromResult<Lyrics?>(new Lyrics
{
    Synced = Array.ConvertAll(demoLines, l => new LyricLine { Time = TimeSpan.FromSeconds(l.t), Text = l.text }),
});

void Render(string name, Action<IslandView, DemoSource> setup, double h = 220, bool lyrics = false)
{
    var only = Environment.GetEnvironmentVariable("BYTE_PREV_ONLY");
    if (!string.IsNullOrEmpty(only) && !only.Split(',').Any(o => name.StartsWith(o))) return;
    Settings.Current.LyricsEnabled = lyrics;
    var src = new DemoSource();
    var view = new IslandView { Margin = new Thickness(0, 10, 0, 0) };
    var bg = new LinearGradientBrush
    {
        StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
        EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
        GradientStops = { new GradientStop(Color.Parse("#5B7FD6"), 0), new GradientStop(Color.Parse("#B98AD9"), 0.55), new GradientStop(Color.Parse("#F2B48C"), 1) },
    };
    var clr = Environment.GetEnvironmentVariable("BYTE_PREV_CLEAR");
    IBrush back = clr == "black" ? Brushes.Black : clr == "white" ? Brushes.White : bg;
    var win = new Window { Width = 520, Height = h, Background = back, Content = view, TransparencyLevelHint = new[] { WindowTransparencyLevel.Transparent } };
    win.Show();
    view.Attach(src);
    setup(view, src);
    Dispatcher.UIThread.RunJobs();
    System.Threading.Thread.Sleep(80);
    Dispatcher.UIThread.RunJobs();
    win.UpdateLayout();
    Dispatcher.UIThread.RunJobs();
    setup(view, src); // ulang setelah layout supaya lebar bar benar
    Dispatcher.UIThread.RunJobs();
    AvaloniaHeadlessPlatform.ForceRenderTimerTick();
    Dispatcher.UIThread.RunJobs();
    var frame = win.CaptureRenderedFrame();
    frame?.Save(Path.Combine(outDir, name + ".png"));
    win.Close();
    Console.WriteLine("ok " + name);
}

Render("1-ringkas", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); });
Render("2-ringkas-musik", (v, s) => { s.Start(); });
Render("3-terbuka-musik", (v, s) => { s.Start(); v.ForceExpanded(true); });
Render("4-terbuka-jam", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, true, true)); v.ForceExpanded(true); });
Render("5-volume", (v, s) => { s.RaiseVolume(0.62); });
Render("6-kecerahan", (v, s) => { s.RaiseBrightness(40); });
Render("7-mengisi-daya", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); s.RaiseBattery(new BatteryInfo(true, 76, true, true)); });
Render("8-capslock", (v, s) => { s.RaiseCaps(true); });
Render("9-baterai-lemah", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 25, false, false)); s.RaiseBattery(new BatteryInfo(true, 18, false, false)); });
Render("10-lagu-baru", (v, s) => { s.Start(); v.PreviewTrack(); });
Render("11-ringkas-lirik", (v, s) => { s.Start(); }, h: 310, lyrics: true);
Render("12-terbuka-lirik", (v, s) => { s.Start(); v.ForceExpanded(true); }, h: 310, lyrics: true);
Render("13-menyingkir", (v, s) => { s.Start(); v.PreviewTopCovered(true); });
Render("14-mikrofon", (v, s) => { s.Start(); s.RaisePrivacy(new PrivacyInfo(true, "Zoom", false, "")); });
Render("15-ringkas-tanda", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); s.RaisePrivacy(new PrivacyInfo(true, "Zoom", true, "Zoom")); v.PreviewEndPopup(); });
Render("16-terbuka-timer", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 64, false, false, 8100)); v.StartTimer(25); v.PreviewEndPopup(); v.ForceExpanded(true); });
Render("17-ringkas-timer", (v, s) => { s.Start(); v.StartTimer(15); v.PreviewEndPopup(); });
Render("18-internet-putus", (v, s) => { s.RaiseInternet(false); });
Render("19-sapaan", (v, s) => { v.ShowWelcome(); });
Render("20-unduhan", (v, s) => { s.RaiseFile(new FileNotice(L.T("/tmp/Laporan Keuangan Q4.pdf", "/tmp/Q4 Financial Report.pdf"), L.T("Laporan Keuangan Q4.pdf", "Q4 Financial Report.pdf"), 2_831_155, 1, false)); });
var shot = Environment.GetEnvironmentVariable("BYTE_PREV_SHOT");
if (shot != null && File.Exists(shot))
    Render("21-tangkapan-layar", (v, s) => { s.RaiseFile(new FileNotice(shot, Path.GetFileName(shot), new FileInfo(shot).Length, 1, true)); });
Render("22-tersalin", (v, s) => { s.RaiseClipboard(new ClipInfo(ClipKind.Text, 1284)); });
Render("23-jangan-ganggu", (v, s) => { v.ShowDnd(DateTime.Today.AddHours(15).AddMinutes(30) > DateTime.Now ? DateTime.Today.AddHours(15).AddMinutes(30) : DateTime.Now.AddHours(1)); });
Settings.Current.DndUntil = DateTime.Now.AddHours(1);
Render("24-ringkas-jangan-ganggu", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.PreviewEndPopup(); });
Settings.Current.DndUntil = null;
Render("25-kilau-mengisi", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); s.RaiseBattery(new BatteryInfo(true, 76, true, true)); v.PreviewGlow(0.32, BatteryGlyph.Green); });
Render("26-versi-baru", (v, s) => { v.ShowUpdate("1.8.0", true, () => { }); });
Render("27-earphone", (v, s) => { s.RaiseDevice(new DeviceInfo("Galaxy Buds2 Pro", true, DeviceKind.Audio)); });
Settings.Current.IslandColor = "midnight"; Settings.Current.ColorEdge = true;
Render("29-warna-biru-malam", (v, s) => { s.Start(); v.PreviewEndPopup(); v.ForceExpanded(true); });
Settings.Current.IslandColor = "plum";
Render("30-warna-ungu-ringkas", (v, s) => { s.Start(); v.PreviewEndPopup(); });
Settings.Current.IslandColor = "graphite"; Settings.Current.ColorEdge = false;
Render("31-warna-grafit", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 64, false, false, 8100)); v.PreviewEndPopup(); v.ForceExpanded(true); });
Settings.Current.IslandColor = "black";

// ---- Baru di 1.5: rak file, bisukan mikrofon, mode fokus ----
var shelfDir = Path.Combine(Path.GetTempPath(), "byte-rak-" + (L.En ? "en" : "id"));
Directory.CreateDirectory(shelfDir);
var shelfFiles = new System.Collections.Generic.List<string>();
foreach (var n in L.En ? new[] { "Beach trip.jpg", "Q4 Report.pdf", "Budget 2027.xlsx", "Pitch deck.pptx", "Final design.zip", "Notes.docx" }
                       : new[] { "Liburan pantai.jpg", "Laporan Q4.pdf", "Anggaran 2027.xlsx", "Presentasi.pptx", "Desain final.zip", "Catatan rapat.docx" })
{
    var f = Path.Combine(shelfDir, n);
    var photo = Environment.GetEnvironmentVariable("BYTE_PREV_PHOTO");
    if (n.EndsWith(".jpg") && photo != null && File.Exists(photo)) File.Copy(photo, f, true);
    else if (!File.Exists(f)) File.WriteAllText(f, "byte");
    shelfFiles.Add(f);
}
shelfFiles.Reverse(); // yang terakhir masuk tampil paling depan
Render("32-rak-seret", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.PreviewDrop(true); });
Render("33-rak-terbuka-musik", (v, s) => { s.Start(); v.ClearShelf(); v.AddToShelf(shelfFiles); v.PreviewEndPopup(); v.ForceExpanded(true); }, h: 300);
Render("34-rak-ringkas", (v, s) => { s.Start(); v.ClearShelf(); v.AddToShelf(shelfFiles.GetRange(2, 4)); v.PreviewEndPopup(); });
Render("35-rak-terbuka-jam", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 82, false, false, 15300)); v.ClearShelf(); v.AddToShelf(shelfFiles.GetRange(1, 4)); v.PreviewEndPopup(); v.ForceExpanded(true); }, h: 280);
Render("36-mikrofon-dibisukan", (v, s) => { s.Start(); s.RaisePrivacy(new PrivacyInfo(true, "Zoom", false, "")); if (!v.MicMuted) { v.PreviewEndPopup(); v.ToggleMic(); } });
Render("37-ringkas-mikrofon-bisu", (v, s) => { s.Start(); s.RaisePrivacy(new PrivacyInfo(true, "Zoom", false, "")); if (!v.MicMuted) v.ToggleMic(); v.PreviewEndPopup(); });
Render("38-terbuka-mikrofon", (v, s) => { s.Start(); s.RaisePrivacy(new PrivacyInfo(true, "Zoom", false, "")); if (!v.MicMuted) v.ToggleMic(); v.PreviewEndPopup(); v.ForceExpanded(true); });
Render("39-mikrofon-dipakai-bisu", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); s.SetMicMuted(true); s.RaisePrivacy(new PrivacyInfo(true, "Google Meet", false, "")); });
Render("40-fokus-mulai", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.StartFocus(); });
Settings.Current.DndUntil = null;
Render("41-terbuka-fokus", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false, 15300)); v.StartFocus(); v.PreviewTimerLeft(18 * 60 + 42); v.PreviewEndPopup(); v.ForceExpanded(true); });
Settings.Current.DndUntil = null;
Render("42-ringkas-fokus", (v, s) => { s.Start(); v.StartFocus(); v.PreviewTimerLeft(18 * 60 + 42); v.PreviewEndPopup(); });
Settings.Current.DndUntil = null;
Render("43-istirahat", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.StartFocus(); v.PreviewTimerLeft(-1); });
Settings.Current.DndUntil = null;
Render("44-istirahat-selesai", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.StartFocus(); v.PreviewTimerLeft(-1); v.PreviewTimerLeft(-1); });
Settings.Current.DndUntil = null;
Settings.Current.WeatherPlace = L.T("Bandung, Jawa Barat, Indonesia", "Seattle, Washington, United States");
Settings.Current.WeatherLat = -6.9; Settings.Current.WeatherLon = 107.6; Settings.Current.WeatherEnabled = true;
var wxNow = new WeatherNow(28, 31, 22, WeatherKind.PartCloud, true, DateTime.Now);
Render("45-cuaca-ringkas", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.SetWeather(wxNow); });
Render("46-cuaca-terbuka", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false, 15300)); v.SetWeather(wxNow); v.ForceExpanded(true); });
Render("47-geser-lagu", (v, s) => { s.Start(); v.ForceExpanded(true); v.PreviewSwipe(-34); });
Render("48-geser-ringkas", (v, s) => { s.Start(); v.PreviewSwipe(-22); });
Render("49-perbarui", (v, s) => { v.ShowUpdate("4.1.0", true, () => { }); });
Render("50-mengunduh", (v, s) => { v.ShowUpdateProgress("2.3.0", 0.46, false); });
Render("51-diperbarui", (v, s) => { v.ShowUpdated("7.0.0", () => { }); });
if (Environment.GetEnvironmentVariable("BYTE_PREV_WX") == "1")
    foreach (var (k, day) in new[] { (WeatherKind.Clear, true), (WeatherKind.Clear, false), (WeatherKind.PartCloud, true), (WeatherKind.PartCloud, false), (WeatherKind.Cloud, true), (WeatherKind.Fog, true), (WeatherKind.Drizzle, true), (WeatherKind.Rain, true), (WeatherKind.Storm, true), (WeatherKind.Snow, true) })
        Render($"wx-{k}-{(day ? "siang" : "malam")}", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false, 15300)); v.SetWeather(new WeatherNow(28, 31, 22, k, day, DateTime.Now)); v.ForceExpanded(true); });
Settings.Current.CountdownName = L.T("Libur akhir tahun", "Holiday break"); Settings.Current.CountdownDate = DateTime.Today.AddDays(5);
Render("52-terbuka-ekstra", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false, 15300)); v.SetWeather(wxNow); v.ForceExpanded(true); });
Settings.Current.ClipHistory = true;
Render("53-riwayat-salinan", (v, s) => {
    v.PreviewAddClip(L.T("Rapat tim dipindah ke Kamis jam 10", "Team meeting moved to Thursday at 10"), 42);
    v.PreviewAddClip("https://github.com/ferlindrarain-bit/ByteIsland", 18);
    v.PreviewAddClip(L.T("Jl. Merdeka No. 12, Bandung", "12 Harbor Street, Seattle"), 6);
    v.PreviewAddClip(L.T("Terima kasih, nanti aku kabari lagi ya", "Thanks, I'll get back to you soon"), 0);
    v.PreviewOpenClip(); });
Render("54-salinan-lagi", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.PreviewCopied(); });
Settings.Current.ClipHistory = false;
Render("55-riwayat-mati", (v, s) => { v.PreviewOpenClip(); });
Render("56-istirahat-mata", (v, s) => { v.PreviewEye(); });
Render("57-minum-air", (v, s) => { v.PreviewWater(); });
// 1.8
Render("58-flashdisk", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); s.RaiseDrive(new DriveNotice("E:\\", "SANDISK", true, 12_400_000_000, 32_000_000_000)); });
Render("59-baterai-penuh", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 99, true, true)); s.RaiseBattery(new BatteryInfo(true, 100, true, true)); });
Render("60-numlock", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.ShowNum(true); });
Render("61-disk-penuh", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.PreviewDisk(); });
Render("62-hujan", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.PreviewRain(); });
Settings.Current.ShowSeconds = true; Settings.Current.CompactDate = true;
Render("63-ringkas-detik-tanggal", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.SetWeather(wxNow); v.PreviewEndPopup(); });
Settings.Current.ShowSeconds = false; Settings.Current.CompactDate = false; Settings.Current.ClockFormat = "12";
Render("64-ringkas-12jam", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.PreviewEndPopup(); });
Settings.Current.ShowStats = true;
Render("65-terbuka-12jam-statistik", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false, 15300)); v.SetWeather(wxNow); v.ForceExpanded(true); }, h: 300);
Settings.Current.ClockFormat = "24";
Render("66-terbuka-statistik", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false, 15300)); v.SetWeather(wxNow); v.ForceExpanded(true); }, h: 300);
Settings.Current.ShowStats = false;
Settings.Current.ClipHistory = true;
Render("67-salinan-tautan", (v, s) => {
    v.PreviewAddClip(L.T("Rapat tim dipindah ke Kamis jam 10", "Team meeting moved to Thursday at 10"), 42);
    v.PreviewAddClip("https://github.com/ferlindrarain-bit/ByteIsland", 18);
    v.PreviewAddClip(L.T("Jl. Merdeka No. 12, Bandung", "12 Harbor Street, Seattle"), 6);
    v.PreviewOpenClip(); }, h: 300);
Settings.Current.ClipHistory = false;
Settings.Current.EdgeWindows = true;
Render("68-tepi-warna-windows", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.PreviewEndPopup(); });
Settings.Current.EdgeWindows = false;
// 2.0
Render("69-musik-acak-volume", (v, s) => { s.Start(); _ = s.ToggleShuffleAsync(); _ = s.CycleRepeatAsync(); _ = s.CycleRepeatAsync(); v.PreviewEndPopup(); v.ForceExpanded(true); }, h: 240);
Render("70-lirik-karaoke", (v, s) => { s.Start(); v.PreviewEndPopup(); v.ForceExpanded(true); v.PreviewKaraoke(0.55); }, h: 310, lyrics: true);
Render("71-ringkas-lirik-karaoke", (v, s) => { s.Start(); v.PreviewEndPopup(); v.PreviewKaraoke(0.6); }, h: 200, lyrics: true);
Render("72-ringkas-garis-lagu", (v, s) => { s.Start(); v.PreviewEndPopup(); });
Render("73-stopwatch", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false, 15300)); v.PreviewStopwatch(754); v.ForceExpanded(true); }, h: 260);
Render("74-ringkas-stopwatch", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.PreviewStopwatch(754); });
Render("75-catatan", (v, s) => { v.PreviewNotes(L.T("Beli kopi dan susu", "Buy coffee and milk"), L.T("Kirim revisi desain ke Dina sebelum Jumat", "Send the design changes to Dina before Friday"), L.T("Ide: tema pulau warna senja", "Idea: a sunset island theme")); }, h: 300);
Settings.Current.SecondZone = "Asia/Tokyo"; Settings.Current.SecondZoneName = "Tokyo";
Render("76-jam-kedua", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false, 15300)); v.ForceExpanded(true); }, h: 260);
Settings.Current.SecondZone = null; Settings.Current.SecondZoneName = null;
Render("77-level-mikrofon", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); s.RaisePrivacy(new PrivacyInfo(true, "Zoom", false, "")); v.PreviewEndPopup(); v.PreviewMicLevel(0.75); });
Render("78-bahasa-keyboard", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.ShowKeyboard("English (United States)"); });
Render("79-penghemat", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.ShowSaver(true); });
Render("80-waktu-habis", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.PreviewTimerDone(); });
// Byte 2.1
var pinDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "byte-prev-pins");
System.IO.Directory.CreateDirectory(System.IO.Path.Combine(pinDir, L.T("Proyek", "Projects")));
var pinFiles = new[] { "Spotify.exe", "Chrome.exe", "Figma.exe", "Code.exe" };
foreach (var f in pinFiles) System.IO.File.WriteAllText(System.IO.Path.Combine(pinDir, f), "");
Settings.Current.Pins = new System.Collections.Generic.List<string>();
Render("81-pusat-kontrol-kosong", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.PreviewControl(); }, h: 400);
Settings.Current.Pins = pinFiles.Select(f => System.IO.Path.Combine(pinDir, f)).Append(System.IO.Path.Combine(pinDir, L.T("Proyek", "Projects"))).ToList();
Render("82-pusat-kontrol", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.PreviewControl(); }, h: 400);
Settings.Current.Pins = new System.Collections.Generic.List<string>();
var wxHours = WeatherService.Demo();
Render("83-cuaca-per-jam", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false, 15300)); v.SetWeather(wxHours); v.ForceExpanded(true); }, h: 400);
var dlAct = new DownloadActivity(1, 734_003_200, 8_650_000, "Ubuntu-24.04-desktop-amd64.iso");
Render("84-unduhan-terbuka", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false, 15300)); v.SetWeather(wxHours); v.PreviewDownload(dlAct); v.ForceExpanded(true); }, h: 340);
Render("85-unduhan-ringkas", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.PreviewDownload(dlAct); });
// Byte 3.0
Render("86-riwayat", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.PreviewHistory(); }, h: 380);
Settings.Current.WeatherPlace = "Jakarta, Indonesia"; Settings.Current.WeatherLat = -6.2; Settings.Current.WeatherLon = 106.85;
Settings.Current.PrayerTimes = true; Settings.Current.WeatherDetails = true; Settings.Current.SunTimes = true;
var wx3 = WeatherService.Demo();
Render("87-terbuka-sholat-cuaca", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false, 15300)); v.SetWeather(wx3); v.ForceExpanded(true); }, h: 420);
Render("88-sholat-segera", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.PreviewPrayerSoon(DateTime.Today.AddHours(18).AddMinutes(9), "maghrib"); });
Render("89-uv", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.SetWeather(wx3); v.PreviewUv(9); });
Render("90-sapaan-pagi", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.SetWeather(wx3); v.PreviewGreeting(); });
Render("91-peregangan", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.PreviewStretch(); });
Render("92-warna", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.ShowPickedColor(Color.FromRgb(124, 92, 246)); });
Render("93-catatan-hitung", (v, s) => { v.PreviewNotesDone("=1250*12+3500", 0, L.T("Beli kopi dan susu", "Buy coffee and milk"), L.T("Kirim revisi desain ke Dina sebelum Jumat", "Send the design changes to Dina before Friday"), L.T("Ide: tema pulau warna senja", "Idea: a sunset island theme")); }, h: 340);
Render("94-mengisi-perkiraan", (v, s) => { v.SetWeather(wx3); v.PreviewCharging(64, 0.9); v.ForceExpanded(true); }, h: 420);
var pins8 = new[] { "Spotify.exe", "Chrome.exe", "Figma.exe", "Code.exe", "Discord.exe", "Word.exe", "Notion.exe" };
foreach (var f in pins8) System.IO.File.WriteAllText(System.IO.Path.Combine(pinDir, f), "");
Settings.Current.Pins = pins8.Select(f => System.IO.Path.Combine(pinDir, f)).Append(System.IO.Path.Combine(pinDir, L.T("Proyek", "Projects"))).ToList();
Render("95-pusat-kontrol-30", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.PreviewControl(); }, h: 520);
Settings.Current.Pins = new System.Collections.Generic.List<string>();
Settings.Current.PrayerTimes = false;
// Byte 4.0
Render("A01-tidur", (v, s) => { s.Start(); v.PreviewEndPopup(); v.PreviewSleep(30); });
Render("A02-batas-isi", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 80, true, true)); v.PreviewChargeLimit(80); });
Render("A03-baterai-kritis", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 5, false, false)); v.PreviewCritical(); });
Render("A04-perangkat-suara", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.PreviewOutput("Galaxy Buds2 Pro"); });
Render("A05-wifi", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.PreviewWifi("Rumah_5G"); });
Render("A06-salin-warna", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.PreviewSpecialClip("#7C5CF6"); });
Render("A07-salin-tautan", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.PreviewSpecialClip("https://www.tokopedia.com/promo/akhir-tahun"); });
Render("A08-alarm", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.PreviewAlarm(); });
Render("A09-tidur-malam", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.PreviewBedtime(); });
Render("A10-minum-hitung", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.PreviewWater4(4); });
Render("A11-mata-hitung", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.PreviewEyeCountdown(14); });
Render("A12-ringkasan-senin", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.PreviewWeekly(); });
Render("A13-catatan-4", (v, s) => { v.PreviewNotes4("=5 km ke mil", L.T("Parkir di lantai B2, nomor 14", "Parked on level B2, spot 14"), L.T("Telepon Ibu", "Call Mom"), L.T("Beli kopi dan susu", "Buy coffee and milk")); }, h: 360);
Render("A14-hitung-persen", (v, s) => { v.PreviewNotesDone(L.T("=20% dari 1.250.000", "=20% of 1,250,000"), -1, L.T("Beli kopi dan susu", "Buy coffee and milk")); }, h: 300);
Settings.Current.CompactPercent = true; Settings.Current.CompactLeft = "date";
Render("A15-ringkas-persen-tanggal", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); s.RaiseCaps(true); v.PreviewEndPopup(); });
Settings.Current.CompactPercent = false; Settings.Current.CompactLeft = "auto";
Settings.Current.HijriDate = true; Settings.Current.Pasaran = true;
Render("A16-terbuka-hijriah", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false, 15300)); v.SetWeather(wx3); v.ForceExpanded(true); }, h: 360);
Settings.Current.HijriDate = false; Settings.Current.Pasaran = false;
Settings.Current.CcTileKeys = IslandView.CcCatalog.Select(c => c.key).Where(k => k is not ("snip" or "lock" or "bin" or "history")).ToList();
Settings.Current.Pins = pins8.Select(f => System.IO.Path.Combine(pinDir, f)).ToList();
Render("A17-pusat-kontrol-40", (v, s) => { s.Start(); s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.PreviewOutput("Speaker (Realtek Audio)"); v.PreviewEndPopup(); v.PreviewControl(); }, h: 640);
Settings.Current.CcTileKeys = new System.Collections.Generic.List<string>();
Settings.Current.Pins = new System.Collections.Generic.List<string>();
Settings.Current.IslandColor = "forest"; Settings.Current.HighContrast = true;
Render("A18-hijau-hutan", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false, 15300)); v.SetWeather(wx3); v.ForceExpanded(true); }, h: 360);
Settings.Current.IslandColor = "wine";
Render("A19-merah-anggur", (v, s) => { s.Start(); v.PreviewEndPopup(); v.ForceExpanded(true); }, h: 260);
Settings.Current.IslandColor = "black"; Settings.Current.HighContrast = false;
// Byte 5.0
Settings.Current.Countdowns = new System.Collections.Generic.List<string> { $"{DateTime.Today.AddDays(24):yyyy-MM-dd}|" + L.T("Liburan ke Bali", "Bali trip") };
Settings.Current.WorldZones = new System.Collections.Generic.List<string> { "Asia/Tokyo|Tokyo", "Europe/London|London", "America/New_York|New York" };
Render("B01-kalender", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.PreviewPanel(IslandView.PanelKind.Calendar); }, h: 470);
Render("B02-lagu-hari-ini", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.PreviewSongs(); }, h: 420);
Render("B03-jam-dunia", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.PreviewPanel(IslandView.PanelKind.Clocks); }, h: 330);
Render("B04-lap", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.PreviewLaps(62.4, 58.9, 65.1, 60.3); }, h: 360);
Render("B05-salinan-sematan", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.PreviewClips5(new[] { "Jl. Kenanga No. 12, Bandung" }, L.T("Rapat tim jam 10 pagi", "Team meeting at 10 am"), "rain@contoh.id", L.T("Nomor resi JX2093114", "Tracking number JX2093114")); }, h: 360);
Render("B06-catatan-5", (v, s) => { v.PreviewNotes5("=17 agustus", L.T("Minum obat", "Take meds"), L.T("Bayar listrik", "Pay the power bill"), L.T("Beli kopi dan susu", "Buy coffee and milk"), L.T("Telepon Ibu", "Call Mom")); }, h: 380);
Render("B07-hitung-persen", (v, s) => { v.PreviewNotesDone(L.T("=80 ke 100", "=80 to 100"), -1, L.T("Beli kopi dan susu", "Buy coffee and milk")); }, h: 300);
Render("B08-hitung-hex", (v, s) => { v.PreviewNotesDone(L.T("=255 ke hex", "=255 to hex"), -1, L.T("Beli kopi dan susu", "Buy coffee and milk")); }, h: 300);
Render("B09-timer-bernama", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.PreviewNamedTimer(15, L.T("Masak mie", "Cook noodles"), 9 * 60 + 41); v.ForceExpanded(true); }, h: 260);
Render("B10-timer-ringkas", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.PreviewNamedTimer(15, L.T("Masak mie", "Cook noodles"), 9 * 60 + 41); });
Render("B11-libur-besok", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.PreviewHoliday(); });
Render("B12-target-fokus", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.PreviewFocusGoal(); });
Render("B13-kembali", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.PreviewReturn(); });
Render("B14-prosesor", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.PreviewCpu(); });
Render("B15-panas", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.PreviewHeat(); });
Render("B16-volume-keras", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.PreviewLoud(); });
Render("B17-earphone-lepas", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.PreviewUnplug(); });
Render("B18-tips", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.PreviewTip(); });
Render("B19-hari-acara", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.PreviewCountdownDay(L.T("Liburan ke Bali", "Bali trip")); });
Render("B20-scroll-lock", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.PreviewScroll(); });
Render("B21-cuaca-3-hari", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false, 15300)); v.SetWeather(wx3); v.PreviewDays(); v.ForceExpanded(true); }, h: 420);
Settings.Current.PrayerTimes = true;
Render("B22-salat-ringkas", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.PreviewPrayerCompact(DateTime.Now.AddMinutes(9), "asr"); });
Settings.Current.PrayerTimes = false;
Settings.Current.ShowUpload = true; Settings.Current.ShowPing = true; Settings.Current.ShowDisk = true; Settings.Current.ShowStats = true;
Settings.Current.CcTileKeys = new System.Collections.Generic.List<string> { "quiet", "mic", "focus", "stopwatch", "calendar", "songs", "clocks", "laps", "ip", "taskmgr", "sound", "pinpanel" };
Render("B23-pusat-kontrol-50", (v, s) => { s.Start(); s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.PreviewEndPopup(); v.PreviewControl(); }, h: 640);
Settings.Current.ShowPing = false;
Settings.Current.CcTileKeys = new System.Collections.Generic.List<string>();
foreach (var (th, nm) in new[] { ("neon", "B24-gaya-neon"), ("pastel", "B25-gaya-pastel"), ("dusk", "B26-gaya-senja"), ("ocean", "B27-gaya-laut"), ("mono", "B28-gaya-mono") })
{
    Settings.Current.Theme = th;
    Render(nm, (v, s) => { s.Start(); v.PreviewEndPopup(); v.ForceExpanded(true); }, h: 260);
}
Settings.Current.Theme = "none"; Settings.Current.Corner = "soft";
Render("B29-sudut-lembut", (v, s) => { s.Start(); v.PreviewEndPopup(); v.ForceExpanded(true); }, h: 260);
Settings.Current.Corner = "round"; Settings.Current.CompactWidth = "wide";
Render("B30-ringkas-lebar", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.PreviewEndPopup(); });
Settings.Current.CompactWidth = "normal";
// ---- Byte 6.0 ----
Render("C01-antrean", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.PreviewQueue(); });
Render("C02-gelembung-tidur", (v, s) => { s.Start(); v.PreviewSleep(30); v.PreviewEndPopup(); });
Render("C03-gelembung-lirik-timer", (v, s) => { s.Start(); v.PreviewNamedTimer(15, L.T("Masak mie", "Cook noodles"), 9 * 60 + 41); }, h: 310, lyrics: true);
Render("C04-daftar-aktivitas", (v, s) => { s.Start(); s.RaisePrivacy(new PrivacyInfo(false, "", true, "Zoom")); v.PreviewSleep(30); v.PreviewEndPopup(); v.PreviewNamedTimer(25, L.T("Tulis laporan", "Write the report"), 14 * 60 + 5); v.PreviewDownload(dlAct); v.PreviewActivities(); }, h: 460);
foreach (var (th, nm) in new[] { ("glass", "C05-gaya-kaca"), ("minimal", "C06-gaya-minimal"), ("amoled", "C07-gaya-amoled"), ("cyberpunk", "C08-gaya-cyberpunk"), ("custom", "C09-gaya-kustom") })
{
    Settings.Current.Theme = th;
    Render(nm, (v, s) => { s.Start(); v.PreviewEndPopup(); v.ForceExpanded(true); }, h: 260);
}
Settings.Current.Theme = "glass"; Settings.Current.IslandOpacity = 86;
Render("C10-kaca-gelembung", (v, s) => { s.Start(); v.PreviewSleep(30); v.PreviewEndPopup(); });
Settings.Current.Theme = "none"; Settings.Current.IslandOpacity = 100;
Render("C11-pemantau-sistem", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.PreviewMonitor(); }, h: 420);
Render("C12-kalender-acara", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.PreviewCalendarEvents(); v.PreviewPanel(IslandView.PanelKind.Calendar); }, h: 480);
Render("C13-aktivitas-kalender", (v, s) => { s.Start(); v.PreviewCalendarEvents(); v.PreviewEndPopup(); }, h: 220);
Settings.Current.CustomActs = new System.Collections.Generic.List<CustomAct> { new() { Name = L.T("Masak", "Cooking"), Icon = "food", Color = "#FB923C", Minutes = 15 }, new() { Name = L.T("Belajar", "Study"), Icon = "book", Color = "#60A5FA", Minutes = 45 } };
Render("C14-daftar-kalender", (v, s) => { s.Start(); v.PreviewCalendarEvents(); v.PreviewActivities(); }, h: 360);
// ByteIsland 7.0
Render("D01-pilih-pemutar", (v, s) => { s.Start(); v.PreviewMediaSources(); v.ForceExpanded(true); }, h: 240);
Render("D02-peluncur", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.PreviewLauncher(""); }, h: 300);
Render("D03-peluncur-cari", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.PreviewLauncher("co"); }, h: 360);
Render("D04-peluncur-hitung", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.PreviewLauncher("=1250000*12"); }, h: 300);
Render("D05-pemantau-info", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false, 9000)); v.PreviewMonitorInfo(); }, h: 470);
Render("D06-riwayat-kelompok", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.PreviewHistoryGrouped(); }, h: 320);
Render("D07-aktivitas-selesai", (v, s) => { s.Start(); v.PreviewActivityLog(); v.PreviewActivities(); }, h: 360);
Render("96-hello", (v, s) => { s.RaiseBattery(new BatteryInfo(true, 76, false, false)); v.PreviewHello("Galaxy S24"); });
Settings.Current.CountdownName = null; Settings.Current.CountdownDate = null;
Settings.Current.WeatherPlace = null;
Render("28-bluetooth-putus", (v, s) => { s.RaiseDevice(new DeviceInfo("Logitech MX Master 3", false, DeviceKind.Input)); });

// Jendela Pengaturan, tiap halaman.
foreach (var page in new[] { "home", "general", "look", "studio", "activities", "shortcuts", "features", "more", "extra", "about" })
{
    Settings.Current.LyricsEnabled = true;
    var sw = new SettingsWindow(page) { Width = 800, Height = Environment.GetEnvironmentVariable("BYTE_PREV_TALL") switch { "1" => 1500, "2" => 4400, _ => 560 } };
    sw.Show();
    for (int i = 0; i < 3; i++) { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); }
    sw.UpdateLayout();
    Dispatcher.UIThread.RunJobs();
    AvaloniaHeadlessPlatform.ForceRenderTimerTick();
    Dispatcher.UIThread.RunJobs();
    sw.CaptureRenderedFrame()?.Save(Path.Combine(outDir, "pengaturan-" + page + ".png"));
    sw.Close();
    Console.WriteLine("ok pengaturan-" + page);
}
{
    var sw = new SettingsWindow("general") { Width = 800, Height = Environment.GetEnvironmentVariable("BYTE_PREV_TALL") switch { "1" => 1500, "2" => 4400, _ => 560 } };
    sw.Show();
    sw.Search(L.T("baterai", "battery"));
    for (int i = 0; i < 4; i++) { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); }
    sw.UpdateLayout();
    Dispatcher.UIThread.RunJobs();
    AvaloniaHeadlessPlatform.ForceRenderTimerTick();
    Dispatcher.UIThread.RunJobs();
    sw.CaptureRenderedFrame()?.Save(Path.Combine(outDir, "pengaturan-cari.png"));
    sw.Close();
    Console.WriteLine("ok pengaturan-cari");
}

// Uji animasi: dari ringkas ke terbuka, ambil beberapa frame di tengah transisi.
if (args.Length > 1 && args[1] == "--anim")
{
    IslandView.AnimationsEnabled = true;
    Settings.Current.LyricsEnabled = false;
    var src = new DemoSource();
    var view = new IslandView { Margin = new Thickness(0, 10, 0, 0) };
    var win = new Window { Width = 520, Height = 220, Background = Brushes.SlateBlue, Content = view };
    win.Show();
    view.Attach(src);
    src.Start();
    for (int i = 0; i < 5; i++) { AvaloniaHeadlessPlatform.ForceRenderTimerTick(); Dispatcher.UIThread.RunJobs(); }
    view.ForceExpanded(true);
    var widths = new System.Collections.Generic.List<string>();
    for (int f = 0; f < 50; f++)
    {
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Dispatcher.UIThread.RunJobs();
        widths.Add($"{view.PillRect.Width:0}x{view.PillRect.Height:0}");
        if (f is 3 or 8 or 14) win.CaptureRenderedFrame()?.Save(Path.Combine(outDir, $"anim-{f:00}.png"));
    }
    Console.WriteLine(string.Join(" ", widths));
    src.RaiseVolume(0.3);
    view.ForceExpanded(false);
    for (int f = 0; f < 40; f++) { AvaloniaHeadlessPlatform.ForceRenderTimerTick(); Dispatcher.UIThread.RunJobs(); }
    Console.WriteLine($"after volume: {view.PillRect.Width:0}x{view.PillRect.Height:0}");
}


// Uji ganti bahasa saat aplikasi berjalan: pulau dan Pengaturan harus ikut berganti tanpa dibuka ulang.
if (args.Length > 1 && args[1] == "--lang-switch")
{
    Settings.Current.Language = "id";
    var src = new DemoSource();
    var view = new IslandView { Margin = new Thickness(0, 10, 0, 0) };
    var win = new Window { Width = 520, Height = 220, Background = Brushes.SlateBlue, Content = view };
    win.Show();
    view.Attach(src);
    src.Start();
    view.PreviewEndPopup();
    view.ForceExpanded(true);
    var sw = new SettingsWindow("general") { Width = 800, Height = 560 };
    sw.Show();
    void Tick() { for (int i = 0; i < 40; i++) { AvaloniaHeadlessPlatform.ForceRenderTimerTick(); Dispatcher.UIThread.RunJobs(); } }
    Tick();
    win.CaptureRenderedFrame()?.Save(Path.Combine(outDir, "ganti-1-id.png"));
    sw.CaptureRenderedFrame()?.Save(Path.Combine(outDir, "ganti-1-id-pengaturan.png"));
    Settings.Current.Language = "en";
    Settings.Save();
    Tick();
    win.CaptureRenderedFrame()?.Save(Path.Combine(outDir, "ganti-2-en.png"));
    sw.CaptureRenderedFrame()?.Save(Path.Combine(outDir, "ganti-2-en-pengaturan.png"));
    Console.WriteLine("lang-switch ok, title=" + sw.Title);
}

// Uji equalizer yang mengikuti suara: denyut buatan, ambil beberapa bingkai.
if (args.Length > 1 && args[1] == "--eq")
{
    IslandView.AnimationsEnabled = true;
    EqBars.AnimationsEnabled = true;
    var eq = new EqBars { BarHeight = 40, IsPlaying = true, Color = Color.FromRgb(120, 230, 160) };
    var win = new Window { Width = 60, Height = 60, Background = Brushes.Black, Content = new Border { Padding = new Thickness(10), Child = eq } };
    win.Show();
    var frames = new System.Collections.Generic.List<string>();
    for (int f = 0; f < 120; f++)
    {
        double t = f / 60.0;
        if (f % 2 == 0) DemoSource.PushDemoBeat(t);
        typeof(EqBars).GetMethod("Tick", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.Invoke(eq, null);
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Dispatcher.UIThread.RunJobs();
        System.Threading.Thread.Sleep(16);
        if (f % 4 == 0) win.CaptureRenderedFrame()?.Save(Path.Combine(outDir, $"eq-{f:000}.png"));
        var hh = (double[])typeof(EqBars).GetField("_h", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(eq)!;
        frames.Add($"{AudioMeter.Left:0.00}/{AudioMeter.Fresh}/{hh[0]:0.00},{hh[1]:0.00}");
    }
    Console.WriteLine(string.Join(" ", frames.GetRange(0, 40)));
}
