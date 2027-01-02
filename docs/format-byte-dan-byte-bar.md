# Format pertukaran ByteIsland dan Byte Bar (versi 1)

Dokumen ini untuk Byte Bar (aplikasi taskbar) dan siapa pun yang ingin memakai gaya dan aktivitas ByteIsland (dulu bernama Byte). Kolom "app" berisi "ByteIsland" sejak 6.0.2, sebelumnya "Byte". ByteIsland 6.0 sudah menulis dan membaca semua file di bawah ini. ByteIsland tetap jalan sendiri tanpa Byte Bar, dan Byte Bar sebaiknya juga tetap jalan kalau file-file ini tidak ada.

Semua file UTF-8, JSON, dan ditulis atomik: tulis ke `nama.tmp` dulu, lalu ganti nama. Pembaca sebaiknya membuka file dengan berbagi baca dan tulis, mengabaikan kolom yang tidak dikenal, dan mengabaikan file yang rusak.

## 1. Dari ByteIsland ke Byte Bar: `%APPDATA%\ByteShared\`

Bisa dimatikan di Pengaturan ByteIsland, Aktivitas, "Berbagi dengan Byte Bar".

### `theme.json` (gaya pulau)

Ditulis saat gaya berubah, termasuk saat gaya malam berganti otomatis.

```json
{
  "format": 1,
  "app": "ByteIsland",
  "version": "7.0.0",
  "theme": "glass",
  "fill": "#24262E",
  "fill2": "#08090D",
  "edge": "#FFFFFF",
  "accent": "#EB7041",
  "opacity": 0.88,
  "sheen": true,
  "corner": "round",
  "language": "id"
}
```

| Kolom | Arti |
|---|---|
| `theme` | `none` (Klasik), `minimal`, `glass`, `neon`, `cyberpunk`, `amoled`, `pastel`, `mono`, `dusk`, `ocean`, atau `custom`. |
| `fill`, `fill2` | Gradasi isi pulau, dari kiri atas ke kanan bawah. Sama kalau isinya polos. |
| `edge` | Warna garis tepi, atau `null` kalau tanpa tepi. |
| `accent` | Warna aksen saat ini (dari sampul lagu kalau ada). |
| `opacity` | 0,6 sampai 1. |
| `sheen` | Kilau kaca di bagian atas. |
| `corner` | `round` atau `soft`. |
| `language` | `id` atau `en`. |

### `live-activities.json` (yang sedang berjalan di ByteIsland)

Ditulis saat daftar berubah, paling sering tiap 10 detik kalau hanya kemajuannya yang bergerak, dan paling lambat tiap 30 detik walaupun tidak ada yang berubah.

```json
{
  "format": 1,
  "app": "ByteIsland",
  "updated": "2027-01-01T09:12:49+07:00",
  "activities": [
    { "id": "timer", "title": "Masak mie", "subtitle": "9:41 lagi dari 15 menit", "progress": 0.35, "color": "#FF9F0A", "priority": 3 },
    { "id": "media", "title": "Senja di Pelabuhan", "subtitle": "Orkes Angin Selatan", "progress": 0.68, "color": "#EB7041", "priority": 2 }
  ]
}
```

`progress` bernilai `null` kalau tidak ada kemajuan. `id` yang dikenal: `timer`, `stopwatch`, `media`, `sleep`, `download`, `mic`, `camera`, `quiet`, `cal:<angka>` (acara kalender), dan `ext:<id>` (aktivitas dari aplikasi lain). Kalau `updated` lebih tua dari 1 menit, anggap ByteIsland tidak berjalan.

### `state.json` (keadaan bersama, baru di 7.0)

Ditulis setiap kali berubah. Byte Bar bisa memakainya supaya ikut diam saat Jangan Ganggu, dan menampilkan tombol pintas ByteIsland dengan huruf yang benar. Byte Bar 3.1.0 belum membaca file ini.

```json
{
  "format": 1,
  "app": "ByteIsland",
  "version": "7.0.0",
  "quiet": false,
  "focus": true,
  "shortcuts": { "hide": "Ctrl+Alt+B", "activities": "Ctrl+Alt+A", "launcher": "Ctrl+Alt+R" }
}
```

- `quiet`: Jangan Ganggu sedang berlaku (manual, terjadwal, kamera menyala, atau mode presentasi).
- `focus`: timer fokus sedang berjalan.
- `shortcuts`: semua tombol pintas ByteIsland dengan huruf yang dipilih pengguna. Isinya lebih banyak dari contoh di atas.

## 2. Dari Byte Bar ke ByteIsland: `%APPDATA%\ByteIsland\activities\` dan `%APPDATA%\ByteIsland\notices\`

Byte Bar bisa menampilkan aktivitas dan pemberitahuan di pulau dengan menaruh file di dua folder ini. Sebelum versi 6.0.2 aplikasi pulau bernama Byte, dan folder lama `%APPDATA%\Byte\activities\` dan `%APPDATA%\Byte\notices\` tetap dibaca, jadi Byte Bar 3.1.0 tetap tersambung tanpa perubahan. Supaya Byte Bar 3.1.0 tahu pulau terpasang, ByteIsland membuat folder `%APPDATA%\Byte` itu kalau belum ada (hanya saat berbagi dengan Byte Bar dan API menyala). Formatnya ada di `byteisland-api.md`. Pakai `"source": "Byte Bar"` supaya pengguna tahu asalnya, dan `id` dengan awalan `bytebar-` supaya tidak bentrok.

Contoh aktivitas dari Byte Bar:

```json
{ "id": "bytebar-upload", "title": "Mengunggah foto", "progress": 0.6, "icon": "upload", "color": "#60A5FA", "source": "Byte Bar" }
```

Contoh pemberitahuan dari Byte Bar:

```json
{ "title": "Pintasan disimpan", "subtitle": "Ctrl+Shift+T", "icon": "check", "source": "Byte Bar" }
```

## 3. Aturan bersama

- Tidak ada jaringan dan tidak ada kode yang dijalankan. Hanya file di folder pengguna.
- Alamat tombol hanya `https://` atau `http://`, dan hanya dibuka saat pengguna mengekliknya.
- Kolom yang tidak dikenal diabaikan. Kalau format berubah, `format` dinaikkan dan kolom lama tetap ditulis selama satu versi.
- Pengaturan masing-masing aplikasi tetap disimpan di foldernya sendiri. ByteIsland tidak membaca pengaturan Byte Bar, dan sebaliknya.
