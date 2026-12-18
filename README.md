<p align="center"><img src="docs/img/icon.png" width="96" alt="Ikon Byte"></p>

<h1 align="center">Byte</h1>

<p align="center">Pulau kecil di tengah atas layar Windows yang menampilkan lagu, lirik, volume, baterai, timer, dan unduhan yang selesai.<br>
Pulaunya membesar dengan gerak yang halus saat ada yang perlu kamu lihat, lalu mengecil lagi. Equalizer-nya ikut irama lagu, dan warnanya bisa kamu pilih.</p>

<p align="center"><b><a href="../../releases/latest">Unduh Byte untuk Windows</a></b> · Gratis · Windows 10 dan 11, 64-bit · Tanpa instalasi</p>

<p align="center"><img src="docs/byte-demo.gif" width="640" alt="Byte bergerak: lagu dengan equalizer berirama, volume, unduhan selesai, tangkapan layar, dan pilihan warna"></p>

<p align="center"><a href="#english">English below</a></p>

## Fitur

| | |
|---|---|
| <img src="docs/img/30-warna-ungu-ringkas.png" width="240" alt=""> | **Equalizer ikut irama.** Batang kecil di samping sampul bergerak mengikuti suara yang benar-benar diputar: naik saat dentuman, turun saat lagu pelan. Baru di 1.4. |
| <img src="docs/img/29-warna-biru-malam.png" width="300" alt=""> | **Warna pulau.** Pilih hitam, grafit, biru malam, atau ungu tua, dengan garis tepi yang mengikuti warna sampul lagu. Baru di 1.4. |
| <img src="docs/img/11-ringkas-lirik.png" width="300" alt=""> | **Lagu dan lirik.** Sampul, judul, dan baris lirik yang sedang dinyanyikan. Klik atau seret garis waktu untuk lompat ke bagian lagu. |
| <img src="docs/img/5-volume.png" width="300" alt=""> | **Volume dan kecerahan.** Bar yang rapi muncul saat kamu mengubahnya. Putar roda mouse di atas pulau untuk mengatur volume. |
| <img src="docs/img/16-terbuka-timer.png" width="300" alt=""> | **Jam, baterai, dan timer.** Perkiraan sisa baterai dan timer 5, 15, atau 25 menit langsung dari pulau. |
| <img src="docs/img/7-mengisi-daya.png" width="300" alt=""> | **Pengisi daya.** Tahu saat pengisi daya terpasang, dicabut, atau saat baterai mulai lemah. |
| <img src="docs/img/14-mikrofon.png" width="300" alt=""> | **Mikrofon dan kamera.** Titik kecil menandai saat mikrofon atau kamera sedang dipakai, lengkap dengan nama aplikasinya. |
| <img src="docs/img/18-internet-putus.png" width="300" alt=""> | **Internet.** Pemberitahuan singkat saat internet terputus atau tersambung lagi. |
| <img src="docs/img/27-earphone.png" width="300" alt=""> | **Earphone dan Bluetooth.** Nama perangkat muncul saat earphone, speaker, atau mouse Bluetooth tersambung atau terputus. Baru di 1.3. |
| <img src="docs/img/20-unduhan.png" width="300" alt=""> | **Unduhan selesai.** Nama dan ukuran file muncul begitu unduhan rampung. Klik **Lihat** untuk membuka foldernya. Baru di 1.2. |
| <img src="docs/img/21-tangkapan-layar.png" width="300" alt=""> | **Tangkapan layar.** Gambar kecil hasil tangkapan layar, dengan tombol **Buka**. Baru di 1.2. |
| <img src="docs/img/22-tersalin.png" width="300" alt=""> | **Teks dan file tersalin.** Tanda singkat saat kamu menyalin, tanpa pernah menampilkan isinya. Baru di 1.2. |
| <img src="docs/img/23-jangan-ganggu.png" width="300" alt=""> | **Jangan Ganggu.** Diamkan pemberitahuan selama 1 jam, 3 jam, atau sampai besok pagi. Baru di 1.2. |

Byte juga menyingkir menjadi garis hitam tipis saat jendela atau tab browser memenuhi bagian atas layar, dan bersembunyi sendiri saat ada aplikasi layar penuh. Tekan **Ctrl + Alt + B** untuk menyembunyikan atau menampilkannya dari mana saja. Punya dua layar? Pilih layar tempat pulau muncul di Pengaturan. Tampilan Byte tersedia dalam bahasa Indonesia dan Inggris.

Judul lagu, artis, dan lirik pada gambar hanyalah contoh.

## Pengaturan

Klik kanan ikon Byte di dekat jam, lalu pilih **Pengaturan…**. Atur ukuran, warna, dan jarak pulau dari atas layar, gaya gerak, dan nyalakan atau matikan setiap pemberitahuan. Perubahan langsung terlihat.

<p align="center"><img src="docs/img/pengaturan-home.webp" width="420" alt="Jendela Pengaturan Byte, halaman Beranda"> <img src="docs/img/pengaturan-look.webp" width="420" alt="Jendela Pengaturan Byte, pilihan warna pulau"></p>

## Cara memasang

1. Unduh `Byte-windows-x64.zip` dari halaman [rilis](../../releases/latest).
2. Buka zip-nya, lalu pindahkan `Byte.exe` ke folder yang tetap, misalnya Dokumen.
3. Klik dua kali `Byte.exe`. Pulau langsung muncul di tengah atas layar dan menyapamu.

Windows mungkin menampilkan layar "Windows protected your PC" karena Byte belum ditandatangani secara digital. Pilih **More info**, lalu **Run anyway**.

Petunjuk lengkap ada di [PETUNJUK.md](PETUNJUK.md).

## Privasi

Byte tidak mengirim data tentang kamu. Untuk equalizer, Byte hanya membaca seberapa keras suara yang keluar (sebuah angka), bukan isi suaranya, dan tidak menyimpannya. Internet hanya dipakai untuk dua hal: mencari lirik lagu yang sedang diputar dari layanan lirik gratis LRCLIB (dengan mengirim judul, artis, album, dan durasi lagu), dan memeriksa versi baru di halaman rilis GitHub paling sering sekali sehari. Keduanya bisa dimatikan di Pengaturan. Isi yang kamu salin dan isi file unduhan tidak pernah dibaca atau dikirim.

## Membangun dari kode sumber

Butuh .NET 8 SDK.

```
cd src/Byte
dotnet publish -c Release -f net8.0-windows10.0.19041.0 -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true
```

Dibuat dengan C#, .NET 8, dan Avalonia UI.

## English

<a id="english"></a>

**Byte is a free Dynamic Island for Windows 10 and 11.** A small pill at the top centre of your screen shows what is playing, with synced lyrics, plus volume, brightness, battery, a quick timer, finished downloads, new screenshots and your earbuds connecting. It grows smoothly when there is something to see, then shrinks back. The little equalizer moves with the actual beat, and you can pick the island's color.

- **Download:** get `Byte-windows-x64.zip` from the [latest release](../../releases/latest), unzip it, and run `Byte.exe`. No installer is needed.
- **SmartScreen:** Byte is not code-signed yet, so Windows may show "Windows protected your PC". Choose **More info**, then **Run anyway**.
- **Gets out of the way:** it slims down to a thin line when a window or browser tab covers the top of the screen, and hides during full-screen apps. Press **Ctrl + Alt + B** to hide or show it.
- **English or Indonesian:** Byte follows your Windows language. To switch, right-click the Byte icon near the clock, open **Settings…** (**Pengaturan…** in Indonesian), and pick a language under General.
- **Colors:** black, graphite, midnight blue or deep purple, with an optional edge that follows the album art. New in 1.4.
- **Settings:** change the size, position, monitor and each notice.
- **Privacy:** Byte sends nothing about you. The equalizer only reads how loud the sound is (a number), never the sound itself. It only goes online to fetch lyrics from the free LRCLIB service and to check GitHub for a new version at most once a day. Both can be turned off. Copied content and downloaded files are never read or sent.

Feedback and ideas are welcome in [Issues](../../issues).
