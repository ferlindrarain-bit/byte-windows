# API aktivitas Byte 6.0

Aplikasi atau skrip di komputer yang sama bisa menampilkan aktivitas dan pemberitahuan di pulau Byte. Caranya cukup dengan menaruh file JSON kecil di folder Byte, atau memanggil `Byte.exe` dari baris perintah. Tidak ada jaringan, port, atau kode yang dijalankan: Byte hanya membaca file teks di folder pengguna.

Bisa dimatikan di Pengaturan, Aktivitas, "Terima dari aplikasi lain".

## Folder

| Folder | Isi |
|---|---|
| `%APPDATA%\Byte\activities\` | Satu file per aktivitas, misalnya `build.json`. Aktivitas tampil selama filenya ada, atau sampai waktu `expires`. |
| `%APPDATA%\Byte\notices\` | Pemberitahuan sekali tampil. Byte membaca filenya, menampilkannya, lalu menghapusnya. |

Byte memeriksa kedua folder tiap 2 detik. Tulis file ke nama sementara dulu lalu ganti namanya (misalnya `build.json.tmp` ke `build.json`), supaya Byte tidak membaca file setengah jadi. File lebih dari 16 KB diabaikan. Paling banyak 12 aktivitas dan 5 pemberitahuan sekali baca.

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

Kolomnya sama dengan aktivitas (`title`, `subtitle`, `icon`, `glyph`, `color`, `priority`, `source`, `actionLabel`, `actionUrl`), ditambah `seconds` (2 sampai 30) untuk lama tampil. Pemberitahuan masuk antrean bersama pemberitahuan Byte lainnya.

## Baris perintah

```
Byte.exe --activity build --title "Build proyek" --sub "Mengompilasi" --progress 0.4 --icon code --color #5EEAD4
Byte.exe --activity masak --title "Masak mie" --seconds 300 --icon food --notify-end
Byte.exe --end build
Byte.exe --notify "Cadangan selesai" "128 file" --icon check
```

Perintah ini hanya menulis file di folder di atas lalu langsung selesai, jadi bisa dipanggil walaupun Byte sedang berjalan. Kode keluar: 0 berhasil, 1 gagal menulis, 2 perintah tidak lengkap atau `id` tidak valid.

## Contoh PowerShell

```powershell
$dir = "$env:APPDATA\Byte\activities"; New-Item -ItemType Directory -Force $dir | Out-Null
@{ id = "render"; title = "Render video"; progress = 0.25; icon = "cloud" } | ConvertTo-Json | Set-Content "$dir\render.json.tmp"
Move-Item -Force "$dir\render.json.tmp" "$dir\render.json"
# selesai:
Remove-Item "$dir\render.json"
```

---

# Byte 6.0 activity API (English)

Apps and scripts on the same computer can show activities and notices on the Byte island by dropping a small JSON file into Byte's folder, or by calling `Byte.exe`. There is no network, no port, and no code is run: Byte only reads text files in the user's folder. It can be turned off in Settings, Activities, "Accept from other apps".

- `%APPDATA%\Byte\activities\<id>.json`: an activity, shown while the file exists or until `expires`.
- `%APPDATA%\Byte\notices\<anything>.json`: a one-time notice. Byte shows it, then deletes the file.

Fields are the same as in the tables above. Command line: `Byte.exe --activity ID --title ... [--sub ...] [--progress 0..1] [--icon name] [--color #RRGGBB] [--seconds N] [--priority 0..2] [--notify-end]`, `Byte.exe --end ID`, `Byte.exe --notify "Title" ["Subtitle"]`.
