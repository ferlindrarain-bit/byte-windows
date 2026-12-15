# Byte untuk Windows (versi 1.1.0)

Byte adalah pulau hitam kecil di tengah atas layar, mirip gaya dynamic island di ponsel.
Pulaunya membesar dengan animasi halus saat ada sesuatu yang perlu kamu lihat, lalu mengecil lagi.

## Yang ditampilkan

- **Saat diam:** jam dan baterai. Kalau ada musik atau video yang diputar, sampulnya dan batang equalizer kecil ikut tampil.
- **Saat kursor di atas pulau (atau diklik):** pulau terbuka. Ada judul lagu, artis, sampul, waktu putar, dan tombol sebelumnya, putar/jeda, berikutnya. Kalau tidak ada media, yang tampil jam besar, tanggal, baterai (dengan perkiraan sisa waktunya saat tidak dicolok), dan tombol timer.
- **Lirik lagu:** saat lagu diputar, baris lirik yang sedang dinyanyikan berjalan di pulau. Saat pulau terbuka, tampil baris sebelumnya, baris sekarang dan baris berikutnya. Kalau liriknya tidak berwaktu, lirik lengkap tampil dan bisa digulir. Lirik bisa dinyalakan atau dimatikan dengan tombol garis-garis di kanan atas pulau yang terbuka, atau dari menu tray.
- **Geser posisi lagu:** saat pulau terbuka, klik atau seret garis waktu untuk lompat ke bagian lagu itu. Warna garis waktu dan cahaya di belakang sampul mengikuti warna sampul lagu.
- **Atur volume:** putar roda tetikus di atas pulau untuk menaikkan atau menurunkan volume.
- **Lagu baru mulai:** judul dan artis muncul sebentar.
- **Volume diubah:** bar volume muncul sebentar.
- **Kecerahan diubah:** bar kecerahan muncul sebentar (hanya di laptop, layar bawaan).
- **Charger dicolok atau dicabut, dan baterai lemah (20% dan 10%).**
- **Caps Lock dinyalakan atau dimatikan.**
- **Mikrofon atau kamera mulai dipakai:** muncul pemberitahuan dengan nama aplikasinya, lalu titik kecil tetap tampil di pulau selama masih dipakai (oranye untuk mikrofon, hijau untuk kamera).
- **Timer:** pilih 5, 15 atau 25 menit saat pulau terbuka tanpa musik, atau pilih lama lain dari menu tray (Timer). Hitungan mundurnya tampil di pulau berwarna oranye. Saat waktu habis, pulau memberi tahu dan Windows berbunyi sekali.
- **Internet terputus atau tersambung lagi:** muncul pemberitahuan singkat.
- **Tombol pintas Ctrl+Alt+B:** menyembunyikan atau menampilkan Byte dari mana saja.

Media dibaca dari kontrol media Windows, jadi bisa dipakai untuk Spotify, YouTube di Chrome atau Edge, Media Player, dan aplikasi lain yang muncul di panel media Windows.

**Menyingkir otomatis:** kalau jendela yang sedang dipakai (misalnya browser dengan banyak tab) menutupi bagian atas layar di bawah Byte, pulau mengecil jadi garis tipis berwarna hitam supaya tidak menghalangi tab. Arahkan kursor ke garis itu sebentar untuk membukanya. Pemberitahuan seperti volume atau lagu baru tetap muncul.

Byte otomatis bersembunyi saat ada aplikasi layar penuh (game, video layar penuh), lalu muncul lagi setelahnya. Area di sekitar pulau tetap bisa diklik seperti biasa.

## Cara menjalankan

1. Salin `Byte.exe` ke folder yang tetap, misalnya `Dokumen\Byte`. Tidak perlu instal apa pun.
2. Klik dua kali `Byte.exe`.
3. Kalau muncul layar biru "Windows protected your PC", klik **More info** lalu **Run anyway**. Ini muncul karena aplikasinya belum ditandatangani secara digital, bukan karena ada virus.
4. Byte muncul di tengah atas layar, dan ikon Byte muncul di area ikon dekat jam (tray). Kalau tidak terlihat, klik panah kecil `^` di dekat jam.
5. Saat pertama kali dijalankan, pulau menyapa "Halo, Byte sudah aktif" dan jendela sambutan terbuka. Di situ ada cara memakai Byte dan tombol untuk mengaturnya.

Butuh Windows 10 (versi 1809 ke atas) atau Windows 11, 64-bit.

## Jendela Pengaturan

Klik kanan ikon Byte di tray, lalu pilih **Pengaturan…**. Semua perubahan langsung tersimpan dan langsung terlihat di pulau.

- **Beranda:** sambutan, cara memakai, tombol "Coba sapaan pulau", dan sakelar cepat.
- **Umum:** Mulai bersama Windows, gaya gerak (Lembut, Normal, Cepat), menyingkir saat atas layar tertutup, dan ukur kehalusan gerak.
- **Tampilan:** ukuran pulau (Kecil, Normal, Besar), jarak pulau dari atas layar (0 sampai 40 piksel), dan warna yang mengikuti sampul lagu.
- **Fitur:** nyalakan atau matikan lirik, roda mouse untuk volume, pemberitahuan volume/kecerahan/Caps Lock, baterai, internet, tanda mikrofon dan kamera, dan bunyi saat timer habis.
- **Tentang:** daftar pintasan, tombol untuk membuka folder pengaturan, dan tombol untuk mengembalikan pengaturan awal.

## Menu di ikon tray

Klik kanan ikon Byte di tray:

- **Pengaturan…:** membuka jendela Pengaturan.
- **Sembunyikan Byte:** menyembunyikan atau menampilkan lagi. Klik kiri pada ikon atau tombol Ctrl+Alt+B juga melakukan hal yang sama.
- **Tampilkan lirik lagu:** menyalakan atau mematikan lirik.
- **Timer:** mulai timer 1 sampai 60 menit, atau batalkan timer yang sedang berjalan.
- **Mulai bersama Windows:** centang supaya Byte ikut menyala setiap kali kamu masuk ke Windows.
- **Keluar:** menutup Byte.

Pilihan "Ukur kehalusan gerak" sekarang ada di Pengaturan > Umum. Kalau dinyalakan, arahkan kursor ke ikon Byte di tray setelah pulau bergerak untuk melihat berapa gambar per detik yang berhasil digambar. Angka sekitar 60 (atau lebih) berarti lancar.

Kalau nanti `Byte.exe` dipindah ke folder lain, cukup jalankan sekali dari folder baru, maka pengaturan "Mulai bersama Windows" ikut menyesuaikan.

## Catatan

- Lirik diambil dari layanan lirik gratis LRCLIB (lrclib.net). Untuk mencarinya, Byte mengirim judul lagu, artis, album dan durasi ke sana, jadi butuh internet. Kalau tidak mau, matikan lirik dari menu tray atau Pengaturan > Fitur. Tidak semua lagu punya lirik di sana.
- Pengaturan disimpan di `%APPDATA%\Byte\settings.json`. Kalau terjadi galat, catatannya ada di `%APPDATA%\Byte\log.txt`.
- Pop-up volume bawaan Windows tetap muncul juga. Byte tidak mematikannya.
- Kecerahan hanya terbaca di laptop. Monitor eksternal biasanya tidak mengirim info kecerahan.
- Untuk menghapus Byte: hilangkan centang "Mulai bersama Windows", pilih Keluar, lalu hapus `Byte.exe`.

## Untuk yang ingin mengubah kodenya

Kode sumber ada di `Byte-source.zip` (C#, .NET 8, Avalonia UI).

```
cd src/Byte
dotnet publish -c Release -f net8.0-windows10.0.19041.0 -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true
```

Isi folder:

- `src/Byte/IslandView.axaml` dan `.axaml.cs`: tampilan dan animasi pulau.
- `src/Byte/IslandWindow.cs`: jendela transparan, posisi dan ukuran di layar, area yang bisa diklik.
- `src/Byte/SettingsWindow.axaml` dan `.axaml.cs`: jendela Pengaturan dan sambutan.
- `src/Byte/Settings.cs`: semua pilihan yang disimpan.
- `src/Byte/Services/WindowsSource.cs`: membaca media, volume, kecerahan, baterai, Caps Lock, layar penuh, jendela yang menutupi atas layar.
- `src/Byte/Services/LyricsService.cs`: mencari dan membaca lirik.
- `src/Byte/Services/Hotkey.cs`: tombol pintas Ctrl+Alt+B.
- `src/Byte/Services/CrashLog.cs`: mencatat galat ke file.
- `src/Byte.Preview`: alat untuk membuat gambar pratinjau setiap keadaan pulau.
