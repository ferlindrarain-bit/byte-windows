# API aktivitas ByteIsland 6.0

Aplikasi atau skrip di komputer yang sama bisa menampilkan aktivitas dan pemberitahuan di pulau ByteIsland. Caranya cukup dengan menaruh file JSON kecil di folder ByteIsland, atau memanggil `ByteIsland.exe` dari baris perintah. Tidak ada jaringan, port, atau kode yang dijalankan: ByteIsland hanya membaca file teks di folder pengguna.

Bisa dimatikan di Pengaturan, Aktivitas, "Terima dari aplikasi lain".

## Folder

| Folder | Isi |
|---|---|
| `%APPDATA%\ByteIsland\activities\` | Satu file per aktivitas, misalnya `build.json`. Aktivitas tampil selama filenya ada, atau sampai waktu `expires`. |
| `%APPDATA%\ByteIsland\notices\` | Pemberitahuan sekali tampil. ByteIsland membaca filenya, menampilkannya, lalu menghapusnya. |

Sebelum versi 6.0.1 aplikasi ini bernama Byte. Folder lama `%APPDATA%\Byte\activities\` dan `%APPDATA%\Byte\notices\` tetap dibaca, jadi aplikasi atau skrip yang sudah menulis ke sana tidak perlu diubah.

ByteIsland memeriksa kedua folder tiap 2 detik. Tulis file ke nama sementara dulu lalu ganti namanya (misalnya `build.json.tmp` ke `build.json`), supaya ByteIsland tidak membaca file setengah jadi. File lebih dari 16 KB diabaikan. Paling banyak 12 aktivitas dan 5 pemberitahuan sekali baca.

## Aktivitas

```json
{
  "id": "build",
  "title": "Build proyek",
  "subtitle": "Mengompilasi",
  "progress": 0.42,
  "icon": "code",
  "color": "#5EEAD4",
  "priority": 1,
  "source": "Skripku",
  "actionLabel": "Buka",
  "actionUrl": "https://example.com/build/42"
}
```

| Kolom | Wajib | Arti |
|---|---|---|
| `title` | ya | Judul, paling panjang 60 huruf. |
| `id` | tidak | Huruf, angka, `-`, `_`, atau `.`, paling panjang 40. Bawaannya nama file. |
| `subtitle` | tidak | Keterangan, paling panjang 90 huruf. |
| `progress` | tidak | 0 sampai 1 (atau 0 sampai 100). Tampil sebagai cincin di gelembung dan di daftar aktivitas. |
| `started`, `expires` | tidak | Waktu ISO 8601, misalnya `2027-01-01T14:00:00+07:00`. Kalau `progress` kosong, cincinnya dihitung dari dua waktu ini, dan sisa waktunya ditampilkan. Setelah `expires`, aktivitas hilang dan filenya dihapus. |
| `seconds` | tidak | Pengganti `expires`: sekian detik sejak `started` (atau sejak file ditulis). |
| `notifyEnd` | tidak | `true` supaya pulau memberi tahu saat waktunya habis. |
| `icon` | tidak | Salah satu: `bell timer download upload music check alert code cloud game heart star chat mail phone flag book food sport work home car`. |
| `glyph` | tidak | Jalur SVG sendiri (ruang 24x24), hanya huruf perintah jalur dan angka, paling panjang 800. |
| `color` | tidak | `#RRGGBB`. |
| `priority` | tidak | 0 biasa, 1 penting (bawaan), 2 mendesak. |
| `source` | tidak | Nama aplikasimu, tampil di keterangan. |
| `actionLabel`, `actionUrl` | tidak | Tombol di daftar aktivitas. Hanya alamat `https://` atau `http://`, dan hanya dibuka saat pengguna mengekliknya. |

Setiap aktivitas di daftar juga punya tombol **Selesai**, yang menghapus filenya.

## Pemberitahuan

```json
{ "title": "Cadangan selesai", "subtitle": "128 file", "icon": "check", "color": "#34D399", "seconds": 5, "priority": 1 }
```

Kolomnya sama dengan aktivitas (`title`, `subtitle`, `icon`, `glyph`, `color`, `priority`, `source`, `actionLabel`, `actionUrl`), ditambah `seconds` (2 sampai 30) untuk lama tampil. Pemberitahuan masuk antrean bersama pemberitahuan ByteIsland lainnya.

## Baris perintah

```
ByteIsland.exe --activity build --title "Build proyek" --sub "Mengompilasi" --progress 0.4 --icon code --color #5EEAD4
ByteIsland.exe --activity masak --title "Masak mie" --seconds 300 --icon food --notify-end
ByteIsland.exe --end build
ByteIsland.exe --notify "Cadangan selesai" "128 file" --icon check
```

Perintah ini hanya menulis file di folder di atas lalu langsung selesai, jadi bisa dipanggil walaupun ByteIsland sedang berjalan. Kode keluar: 0 berhasil, 1 gagal menulis, 2 perintah tidak lengkap atau `id` tidak valid.

## Contoh PowerShell

```powershell
$dir = "$env:APPDATA\ByteIsland\activities"; New-Item -ItemType Directory -Force $dir | Out-Null
@{ id = "render"; title = "Render video"; progress = 0.25; icon = "cloud" } | ConvertTo-Json | Set-Content "$dir\render.json.tmp"
Move-Item -Force "$dir\render.json.tmp" "$dir\render.json"
# selesai:
Remove-Item "$dir\render.json"
```

---

# ByteIsland 6.0 activity API (English)

Apps and scripts on the same computer can show activities and notices on the ByteIsland island by dropping a small JSON file into ByteIsland's folder, or by calling `ByteIsland.exe`. There is no network, no port, and no code is run: ByteIsland only reads text files in the user's folder. It can be turned off in Settings, Activities, "Accept from other apps".

- `%APPDATA%\ByteIsland\activities\<id>.json`: an activity, shown while the file exists or until `expires`.
- `%APPDATA%\ByteIsland\notices\<anything>.json`: a one-time notice. ByteIsland shows it, then deletes the file.

Fields are the same as in the tables above. Command line: `ByteIsland.exe --activity ID --title ... [--sub ...] [--progress 0..1] [--icon name] [--color #RRGGBB] [--seconds N] [--priority 0..2] [--notify-end]`, `ByteIsland.exe --end ID`, `ByteIsland.exe --notify "Title" ["Subtitle"]`.
