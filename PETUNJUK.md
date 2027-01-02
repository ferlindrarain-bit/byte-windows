# ByteIsland untuk Windows (versi 7.0.0)

ByteIsland adalah pulau hitam kecil di tengah atas layar, mirip gaya dynamic island di ponsel.
Pulaunya membesar dengan animasi halus saat ada sesuatu yang perlu kamu lihat, lalu mengecil lagi.

## Yang ditampilkan

- **Saat diam:** jam dan baterai. Kalau ada musik atau video yang diputar, sampulnya dan batang equalizer kecil ikut tampil.
- **Beberapa aktivitas sekaligus (baru di 6.0):** pemberitahuan yang datang bersamaan antre dan tampil bergantian. Tanda "+2" berarti masih ada 2 yang menunggu. Alarm, timer selesai, waktu salat, dan pengingat selalu didahulukan. Saat ada aktivitas kedua, misalnya pengatur waktu tidur, atau timer sambil lirik tampil, gelembung kecil muncul di kanan pulau dengan cincin sisa waktu. Klik gelembung, atau tekan **Ctrl + Alt + A**, untuk daftar semua aktivitas dengan tombolnya. Gelembung bisa dimatikan di Pengaturan, Studio.
- **Studio (baru di 6.0):** di Pengaturan, Studio, pilih gaya Klasik, Hitam minimal, Kaca, Neon, Cyberpunk, AMOLED, Pastel, Mono, Senja, Laut, atau Kustom (tiga warna pilihanmu). Atur kepekatan pulau, kilau kaca, bayangan, sudut, dan lebar, dengan pratinjau langsung di atas halaman. Gaya malam mengganti gaya sendiri di malam hari. Ada lima preset sekali klik, dan gaya bisa diekspor ke file kecil untuk dibagikan. Kaca di ByteIsland bening, tidak buram.
- **Pemantau sistem (baru di 6.0):** tekan **Ctrl + Alt + G**, atau tombol Pemantau di Pusat Kontrol. Grafik prosesor, memori, kartu grafis, kesibukan disk, dan jaringan untuk beberapa menit terakhir. Kartu grafis dan disk dibaca dari penghitung kinerja Windows, tanpa hak admin. Suhu prosesor tidak ditampilkan karena Windows tidak memberikannya tanpa hak admin.
- **Kalender iCal (baru di 6.0):** di Pengaturan, Aktivitas, tempel tautan iCal. Di Google Kalender: Setelan, pilih kalendermu, lalu salin "Alamat rahasia dalam format iCal". Di Outlook: Kalender, Bagikan, Publikasikan, lalu salin tautan ICS. Acara tampil sebagai titik di kalender (Ctrl+Alt+K), dan pulau mengingatkan 10 menit sebelumnya (bisa diubah) dengan tombol Gabung kalau ada tautan rapat. Kalender diperbarui tiap 30 menit.
- **Aktivitas buatan sendiri (baru di 6.0):** di Pengaturan, Aktivitas, tambah aktivitas seperti Masak 15 menit atau Belajar 45 menit. Mulai dari daftar aktivitas (Ctrl+Alt+A). Pulau menampilkan sisa waktunya dan memberi tahu saat selesai.
- **Untuk aplikasi lain (baru di 6.0):** aplikasi atau skrip bisa menampilkan aktivitas dan pemberitahuan di pulau dengan menaruh file JSON kecil di `%APPDATA%\ByteIsland\activities` atau `%APPDATA%\ByteIsland\notices`, atau dengan `ByteIsland.exe --activity`, `--end`, dan `--notify`. Petunjuknya ada di `docs/byteisland-api.md`. ByteIsland juga menulis gaya dan daftar aktivitasnya ke `%APPDATA%\ByteShared` untuk Byte Bar.
- **Pindah pulau dan suara (baru di 6.0):** tahan **Ctrl** lalu seret pulau ke kiri, kanan, atau sedikit ke bawah. Dekat tengah, pulau kembali pas di tengah. Suara pemberitahuan bisa diganti dengan file WAV pilihanmu di Pengaturan, Aktivitas.
- **Kalender (baru di 5.0):** tekan **Ctrl + Alt + K**, atau tombol Kalender di Pusat Kontrol. Hari libur nasional merah, Minggu merah, dan nomor minggu di kanan. Putar roda mouse atau klik ‹ › untuk ganti bulan, klik tanggal untuk menyalinnya. Di bawahnya ada hari libur bulan itu, hitung mundur Ramadan, hitung mundurmu, dan fase bulan. Hari raya Islam dan Imlek adalah perkiraan.
- **Lagu hari ini (baru di 5.0):** tekan **Ctrl + Alt + L**. Klik lagu untuk menyalin judul dan penyanyinya. Tahan **Shift** sambil memutar roda mouse di atas pulau untuk maju atau mundur 10 detik. Klik baris lirik untuk menyalinnya.
- **Jam dunia dan hitung mundur (baru di 5.0):** pilih sampai 3 kota dan sampai 3 acara di Pengaturan, Ekstra. Klik kota untuk menyalin jamnya.
- **Cara cepat di catatan (baru di 5.0):** **!15 Masak mie** memulai timer 15 menit bernama (atau **!1j Rapat** untuk 1 jam), **@tiap 08.00 Minum obat** mengingatkan setiap hari, **@besok 08.00 Bawa laptop** mengingatkan besok, dan **?kopi** mencari catatan. Kalkulator kini mengenal =17 agustus, =30 hari lagi, =80 ke 100, =255 ke hex, =10 mod 3, =dadu, dan =koin.
- **Salinan disematkan (baru di 5.0):** klik kanan salinan di riwayat untuk menyematkannya (sampai 5), mengubah hurufnya, merapikan spasi, menggabungkannya, membuka tautan, atau mencarinya di web.
- **Gaya pulau (baru di 5.0):** sejak 6.0 pilihan gaya ada di Pengaturan, Studio.
- **Alarm dan waktu tidur (baru di 4.0):** di Pengaturan, Lainnya, nyalakan Alarm harian lalu pilih jam dan menitnya. Alarm berbunyi dan pulau menyala, termasuk saat Jangan Ganggu. Klik **Tunda 5 mnt** untuk menunda. Ada juga pengingat tidur sekali tiap malam, dan pengatur waktu tidur yang menjeda lagu setelah 15 sampai 90 menit (mulai dari menu tray, Lagu, atau tombol Mulai di Pengaturan, Lainnya). ByteIsland harus menyala dan komputer tidak dalam mode tidur supaya alarm berbunyi.
- **Pengingat di catatan (baru di 4.0):** di catatan cepat, ketik **@15 Telepon Ibu** untuk diingatkan 15 menit lagi, atau **@14.30 Rapat** untuk jam tertentu. Klik kanan catatan untuk menyematkannya di atas. Kalau terhapus, klik tulisan "klik untuk urungkan" dalam 6 detik.
- **Kalkulator lebih pintar (baru di 4.0):** =20% dari 1.250.000, =akar 81, =5 km ke mil, =10 kg ke lb, =100 f ke c, =2 jam ke menit, =3 gb ke mb, dan **ans** untuk hasil sebelumnya. Titik dipakai sebagai pemisah ribuan dan koma sebagai desimal.
- **Pusat Kontrol pilihanmu (baru di 4.0):** di Pengaturan, Lainnya, klik nama tombol untuk menambah atau menghapusnya, sampai 16 tombol. Tombol baru: Tetap menyala (layar tidak mati sendiri), Bisukan suara, Wi-Fi, Bluetooth, Lampu malam, Kalkulator, Ambil warna, dan Tempat sampah. Saat lagu diputar, ada kontrol lagu mini. Klik kanan tombol untuk langsung membuka halaman pilihan.
- **Tanggal dan waktu (baru di 4.0):** tanggal Hijriah dan pasaran Jawa bisa dinyalakan di Pengaturan, Lainnya. Waktu Imsak tampil saat kursor diarahkan ke jadwal sholat, dan saat Ramadan langsung di pulau. Tiap Senin pagi pulau menampilkan lama fokus dan waktu layar minggu lalu. Timer dan stopwatch tetap jalan walau ByteIsland dibuka ulang.
- **Pemberitahuan baru (baru di 4.0):** saat suara pindah perangkat, saat Wi-Fi berganti, saat baterai tinggal 5 persen, saat baterai sampai batas isi daya yang kamu pilih, dan saat kamu menyalin kode warna atau tautan. Semuanya bisa dimatikan di Pengaturan, Lainnya.
- **Hello dari HP (baru di 3.1):** saat HP-mu tersambung ke laptop lewat Bluetooth, pulau menyapa "Hello" dengan nama HP-nya. HP harus sudah dipasangkan (pair) dengan laptop dan benar-benar tersambung, misalnya lewat Phone Link, tethering Bluetooth, atau kirim file. Sekadar dipasangkan saja belum dihitung tersambung. Paling banyak sekali tiap 10 menit untuk HP yang sama. Bisa dimatikan di Pengaturan, Fitur, "Sapaan Hello dari HP".
- **Kapan pulau menyingkir (baru di 3.1):** dengan pilihan Pintar (bawaan), pulau hanya mengecil jadi garis tipis kalau di sampingnya ada tab, tulisan, atau tombol, misalnya tab Chrome. Kalau jendela di belakangnya hanya berupa latar polos, pulau tetap tampil. ByteIsland hanya membaca warna dua jalur kecil di kiri dan kanan pulau untuk memutuskannya, tidak menyimpan gambar apa pun. Pilih Selalu di Pengaturan, Umum, "Kapan menyingkir" untuk cara lama.
- **Jadwal sholat (baru di 3.0):** nyalakan di Pengaturan, Fitur, "Jadwal sholat". Waktu sholat berikutnya tampil saat pulau terbuka, dengan pengingat 10 menit sebelumnya dan saat waktunya tiba. Waktu dihitung di komputermu dengan cara Kemenag (Subuh 20°, Isya 18°, ditambah 2 menit kehati-hatian) dari kota yang dipilih di bagian Cuaca, jadi tidak perlu internet. Jadwal lengkap hari ini tampil di halaman yang sama. Kalau berbeda satu dua menit dengan jadwal masjid setempat, itu wajar.
- **Cuaca lengkap (baru di 3.0):** saat pulau terbuka, di bawah cuaca tampil suhu yang terasa, kelembapan, angin, dan jam matahari terbit atau terbenam. Saat sinar UV sangat tinggi (8 ke atas) antara pukul 9 dan 15, pulau mengingatkan sekali sehari.
- **Riwayat pemberitahuan (baru di 3.0):** tekan **Ctrl+Alt+H**, klik Riwayat di Pusat Kontrol, atau pilih dari menu tray. Isinya 10 pemberitahuan terakhir dengan jamnya, hanya di memori.
- **Hitung cepat dan catatan dicentang (baru di 3.0):** di catatan cepat, ketik tanda = lalu hitungannya, misalnya =1250*12+3500 atau =15%*80000. Hasilnya tampil di atas, dan Enter menyalinnya. Klik lingkaran di samping catatan untuk mencentangnya.
- **Pengambil warna (baru di 3.0):** tekan **Ctrl+Alt+P**, warna di bawah kursor tersalin sebagai kode HEX, misalnya #7C5CF6.
- **Cara baru membuka pulau (baru di 3.0):** **Ctrl+Alt+Spasi** membuka pulau tanpa mouse dan menutup sendiri setelah 6 detik. Tekan dan tahan pulau sebentar untuk Pusat Kontrol. Kalau pulau terlalu sering terbuka saat kursor lewat, pilih "Klik" di Pengaturan, Umum, "Buka saat kursor di atas pulau".
- **Pengingat baru (baru di 3.0):** sapaan pagi dengan cuaca hari ini, tanda setiap jam, dan ajakan peregangan setelah satu jam memakai komputer tanpa jeda. Dua yang terakhir mati dari awal.
- **Pilihan baru (baru di 3.0):** warna aksen, letak pulau (kiri, tengah, kanan), mulai dalam keadaan tersembunyi, lama pemberitahuan, batas baterai lemah, jumlah salinan yang diingat, lama timer kedua, dan catatan fokus 7 hari. Di bagian paling bawah halaman Fitur, tulis nama aplikasi (misalnya obs64 atau POWERPNT) supaya ByteIsland bersembunyi saat aplikasi itu dipakai.
- **Efek yang lebih hidup (baru di 2.2):** pulau melebar dulu lalu memanjang seperti cairan, isinya masuk baris demi baris, angka jam, timer, dan persen baterai bergulir saat berubah, ikon pemberitahuan memantul kecil saat muncul, pulau sedikit mengecil saat ditekan lalu membal kembali, dan kilau tepi saat mengisi daya lebih bercahaya. Kalau animasi Windows dimatikan atau Penghemat baterai menyala (dan "Ikuti pengaturan animasi Windows" aktif), efek ini ikut tenang.
- **Pusat Kontrol (baru di 2.1):** tekan **Ctrl+Alt+C** dari mana saja, klik **Kontrol** di pulau yang terbuka, atau pilih dari menu klik kanan. Isinya tombol cepat (Senyap, Mode gelap, Bisukan mic, Fokus, Stopwatch, Catatan, Tangkapan, Kunci layar), penggeser volume dan kecerahan, dan aplikasi favorit. Senyap menyalakan Jangan Ganggu selama 1 jam. Penggeser kecerahan hanya muncul di laptop atau layar yang kecerahannya bisa diatur Windows. Pusat Kontrol menutup sendiri saat kursor pergi.
- **Aplikasi favorit (baru di 2.1):** buka Pusat Kontrol, lalu seret aplikasi, pintasan, file, atau folder ke dalamnya. Paling banyak 8 (sejak 3.0). Klik untuk membuka, klik kanan untuk melepas.
- **Unduhan yang sedang berjalan (baru di 2.1):** selama file masih diunduh di Chrome, Edge, atau Firefox ke folder Unduhan, kecepatan unduhnya tampil di pulau kecil, dan kecepatan, ukuran, serta nama filenya tampil saat pulau terbuka. ByteIsland hanya membaca nama dan ukuran file, tidak pernah isinya. Bisa dimatikan di Pengaturan, Fitur, "Unduhan yang sedang berjalan".
- **Cuaca per jam (baru di 2.1):** saat cuaca sudah diatur, lima jam ke depan tampil saat pulau terbuka. Bisa dimatikan di Pengaturan, Fitur, "Cuaca per jam".
- **Senyap saat kamera menyala (baru di 2.1):** nyalakan di Pengaturan, Umum, Jangan Ganggu, "Saat kamera menyala". Pemberitahuan kecil ditahan selama rapat video, lalu kembali seperti biasa.
- **Lebih ringan (baru di 2.1):** saat ByteIsland tidak dipakai beberapa menit, memorinya dirapikan sendiri. Pemakaian memorinya terlihat di Pengaturan, Tentang.
- **Acak, ulang, dan volume (baru di 2.0):** saat pulau terbuka dengan lagu, tombol acak ada di kiri dan tombol ulang di kanan (kalau aplikasi musiknya mendukung, misalnya Spotify). Tekan ulang sekali untuk mengulang semua, sekali lagi untuk mengulang satu lagu (ada angka 1 kecil), dan sekali lagi untuk mematikan. Di pojok kanan bawah ada penggeser volume.
- **Klik dua kali (baru di 2.0):** klik dua kali pulau saat lagu diputar untuk membuka aplikasi musiknya.
- **Lirik karaoke (baru di 2.0):** baris lirik yang sedang dinyanyikan terisi warna dari kiri ke kanan. Bisa dimatikan di Pengaturan, Fitur, "Lirik karaoke".
- **Garis lagu (baru di 2.0):** garis tipis di bawah pulau kecil menunjukkan seberapa jauh lagu sudah diputar.
- **Stopwatch (baru di 2.0):** buka pulau tanpa lagu dan klik tombol stopwatch (ikon jam kecil) di samping tombol timer, atau pilih dari menu klik kanan. Tombol **Jeda** dan **Selesai** ada di pulau yang terbuka.
- **Timer bebas (baru di 2.0):** putar roda mouse di atas tombol timer pertama untuk mengubah lamanya, dari 1 sampai 180 menit. Saat waktu habis, tekan **+5 mnt** untuk menunda 5 menit.
- **Catatan cepat (baru di 2.0):** tekan **Ctrl+Alt+N** dari mana saja (atau pilih dari menu klik kanan). Tulis, lalu tekan Enter. Catatan tersimpan di folder ByteIsland di komputermu. Klik catatan untuk menyalinnya, tanda silang untuk menghapusnya, Esc untuk menutup. Kalau tulisan belum masuk, klik dulu kotaknya.
- **Jam kedua (baru di 2.0):** di Pengaturan, Tampilan, Jam, pilih kota di "Jam kedua". Jamnya tampil di bawah tanggal saat pulau terbuka.
- **Jangan Ganggu terjadwal (baru di 2.0):** di Pengaturan, Umum, Jangan Ganggu, nyalakan "Jangan Ganggu terjadwal" dan pilih jamnya, misalnya 22.00 sampai 07.00.
- **Level suara mikrofon (baru di 2.0):** saat mikrofon dipakai, batang oranye kecil di pulau bergerak mengikuti suaramu. Hanya kerasnya suara yang dibaca.
- **Bahasa keyboard dan Penghemat baterai (baru di 2.0):** pulau memberi tahu saat bahasa keyboard diganti (misalnya Win+Spasi) dan saat Penghemat baterai menyala atau mati.
- **Menu klik kanan (baru di 2.0):** sekarang juga ada stopwatch, catatan cepat, ambil tangkapan layar, ganti mode gelap atau terang, dan kunci layar.
- **Jeda buka pulau (baru di 2.0):** di Pengaturan, Umum, Gerak, pilih "0,3 dtk" atau "0,6 dtk" kalau pulau terlalu mudah terbuka saat kursor lewat.
- **Cari di Pengaturan (baru di 2.0):** ketik di kotak "Cari pengaturan" di kiri atas jendela Pengaturan.
- **Menu cepat (baru di 1.8):** klik kanan pulau untuk menu berisi putar/jeda dan lagu berikutnya, timer 5 menit atau mode fokus, riwayat salinan, Jangan Ganggu 1 jam, Pengaturan, dan Sembunyikan. Saat timer berjalan, menu menawarkan **Tambah 5 menit** dan **Batalkan timer**. Tombol **+5 mnt** juga ada di pulau yang terbuka.
- **Klik tengah (baru di 1.8):** klik tombol tengah atau roda mouse di atas pulau untuk memutar atau menjeda lagu.
- **Flashdisk (baru di 1.8):** saat flashdisk dicolok, pulau menampilkan nama dan sisa ruangnya. Klik **Buka** untuk melihat isinya. Saat dicabut juga diberi tahu sebentar. Bisa dimatikan di Pengaturan, Fitur, Pemberitahuan.
- **Penyimpanan hampir penuh (baru di 1.8):** paling banyak sekali sehari, saat drive C tinggal kurang dari 5 GB atau 5%. Tombol **Bersihkan** membuka pengaturan penyimpanan Windows.
- **Baterai penuh dan Num Lock (baru di 1.8):** pulau memberi tahu saat baterai sudah 100% sambil dicas, dan saat Num Lock dinyalakan atau dimatikan.
- **Peringatan hujan (baru di 1.8):** kalau cuaca sudah diatur dan kemungkinan hujan dalam dua jam 60% atau lebih, pulau mengingatkan untuk siapkan payung. Paling sering tiap 4 jam. Bisa dimatikan di Pengaturan, Fitur, Cuaca.
- **Jam (baru di 1.8):** di Pengaturan, Tampilan, Jam: pilih 24 atau 12 jam, tampilkan detik, dan tampilkan hari serta tanggal di pulau kecil.
- **Warna aksen Windows (baru di 1.8):** nyalakan "Garis tepi pakai warna Windows" di Pengaturan, Tampilan, Warna, supaya garis tepi pulau memakai warna aksen yang kamu pilih di Windows.
- **Ikut pengaturan Windows (baru di 1.8):** saat animasi Windows dimatikan atau Penghemat baterai menyala, gerak pulau jadi lebih tenang dan cahayanya mati. Bisa dimatikan di Pengaturan, Umum, Gerak.
- **Kecepatan internet (baru di 1.8):** kecepatan unduh tampil di samping CPU dan RAM saat pulau terbuka tanpa lagu.
- **Cadangkan pengaturan (baru di 1.8):** di Pengaturan, Tentang, tekan **Cadangkan** untuk menyimpan semua pilihanmu ke satu file, lalu **Pulihkan** di komputer lain atau setelah pasang ulang.
- **Narrator (baru di 1.8):** semua tombol di pulau punya nama yang dibacakan pembaca layar Windows.
- **Riwayat salinan (baru di 1.7):** nyalakan dulu di Pengaturan, Fitur, "Riwayat salinan" (mati dari awal). Setelah itu tekan **Ctrl+Alt+V** dari mana saja, atau pilih dari menu tray, untuk melihat 6 teks terakhir yang kamu salin. Klik salah satunya untuk menyalinnya lagi, lalu tempel dengan Ctrl+V. Teksnya hanya disimpan di memori dan hilang saat ByteIsland ditutup. Isi dari pengelola kata sandi tidak pernah ikut. Tombol **Bersihkan** menghapus semuanya. Sejak 1.8, tautan bisa dibuka dengan tombol **Buka**, dan tiap baris bisa dihapus dengan tanda silang.
- **Hitung mundur (baru di 1.7):** di Pengaturan, Fitur, isi nama acara (misalnya "Liburan") dan pilih tanggalnya, lalu tekan **Simpan**. Saat pulau terbuka tanpa lagu, tampil "5 hari lagi: Liburan". Pada hari itu, pulau menyapa sekali di pagi hari.
- **Pemakaian komputer (baru di 1.7):** saat pulau terbuka tanpa lagu, pemakaian prosesor (CPU) dan memori (RAM) tampil dan diperbarui tiap 1,5 detik. Angkanya merah kalau sangat tinggi. Bisa dimatikan di Pengaturan, Fitur.
- **Pengingat (baru di 1.7):** nyalakan "Istirahatkan mata" (tiap 20 menit, lihat benda jauh selama 20 detik) dan "Minum air" (tiap jam) di Pengaturan, Fitur, bagian Pengingat. Waktunya hanya dihitung saat kamu memakai komputer: kalau kamu pergi lebih dari 5 menit, hitungan mulai dari awal. Tidak muncul saat Jangan Ganggu atau mode fokus.
- **Geser untuk ganti lagu:** saat lagu diputar, tekan pulau lalu seret ke kiri untuk lagu berikutnya, atau ke kanan untuk lagu sebelumnya. Tanda panah kecil muncul selama digeser. Di touchpad, geser dua jari ke samping di atas pulau juga bisa. Bisa dimatikan di Pengaturan, Fitur, "Geser untuk ganti lagu".
- **Cuaca:** buka Pengaturan, Fitur, bagian Cuaca. Ketik nama kotamu, tekan **Cari**, lalu klik kota yang benar. Setelah itu suhu dan ikon cuaca tampil di samping jam saat tidak ada lagu, dan saat pulau terbuka tampil juga keadaan cuaca dan nama kotanya. Arahkan kursor ke cuaca untuk melihat suhu tertinggi dan terendah hari ini. Cuaca diperbarui tiap 30 menit dari layanan gratis Open-Meteo. Satuan bisa °C atau °F.
- **Pembaruan sekali klik:** saat ada versi baru, pulau menampilkan tombol **Perbarui**. ByteIsland mengunduh versi baru dari halaman rilis ByteIsland di GitHub, menggantinya, lalu mulai ulang sendiri. Pengaturanmu tetap sama. Kalau tidak berhasil (misalnya ByteIsland disimpan di folder yang tidak boleh diubah), halaman unduhan dibuka di browser seperti dulu. Bisa juga lewat menu tray atau Pengaturan, Umum, Pembaruan.
- **Rak file (baru di 1.5):** seret file atau folder dari File Explorer atau desktop ke pulau. Pulau berubah menjadi kotak "Lepaskan untuk menyimpan di rak". Setelah dilepas, angka kecil di pulau menunjukkan jumlah file di rak. Buka pulau untuk melihat isinya: klik untuk membuka file, atau seret ke luar, misalnya ke email, chat, atau folder lain. File tidak dipindah atau disalin, ByteIsland hanya mengingat letaknya sampai ByteIsland ditutup. Tombol tempat sampah mengosongkan rak. Paling banyak 12 file. Bisa dimatikan di Pengaturan, Fitur, "Rak file".
- **Bisukan mikrofon (baru di 1.5):** saat aplikasi seperti Zoom, Meet, atau Teams mulai memakai mikrofon, pulau menampilkan tombol **Bisukan**. Klik untuk membisukan, atau tekan **Ctrl+Alt+M** dari mana saja. Selama bisu, tanda mikrofon merah tampil di pulau, dan tombol mikrofon ada di pulau yang terbuka untuk mengaktifkannya lagi. ByteIsland memakai pengaturan mikrofon Windows sendiri, jadi semua aplikasi ikut tidak mendengar. Juga ada di menu tray. Tombolnya bisa disembunyikan di Pengaturan, Fitur, "Tombol bisukan mikrofon".
- **Mode fokus (baru di 1.5):** klik **Fokus** di pulau yang terbuka (tanpa musik) atau pilih dari menu tray, Timer. Selama 25 menit hitungan mundur tampil hijau toska dan Jangan Ganggu menyala sendiri. Setelah itu pulau mengajak istirahat 5 menit, lalu memberi tahu saat istirahat selesai dan berapa sesi fokus sudah selesai hari ini, dengan tombol **Fokus lagi**. Lama sesi bisa diganti ke 45 + 10 atau 50 + 10 menit, dan Jangan Ganggu otomatis bisa dimatikan, di Pengaturan, Fitur, "Mode fokus".
- **Equalizer ikut irama (baru di 1.4):** batang equalizer kecil bergerak mengikuti suara yang benar-benar keluar dari speaker atau earphone, jadi naik saat dentuman dan turun saat lagu pelan. Kalau Windows tidak mengizinkan ByteIsland membaca level suara, batangnya kembali ke gerakan biasa. Bisa dimatikan di Pengaturan, Tampilan, "Equalizer mengikuti irama".
- **Warna pulau (baru di 1.4):** pilih hitam, grafit, biru malam, atau ungu tua di Pengaturan, Tampilan, Warna. Nyalakan "Garis tepi berwarna" untuk garis tipis di tepi pulau yang mengikuti warna sampul lagu. Saat menyingkir, garis tipisnya tetap hitam.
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
- **Timer:** pilih 5 atau 15 menit saat pulau terbuka tanpa musik, atau pilih lama lain dari menu tray (Timer). Hitungan mundurnya tampil di pulau berwarna oranye. Saat waktu habis, pulau memberi tahu dan Windows berbunyi sekali.
- **Internet terputus atau tersambung lagi:** muncul pemberitahuan singkat.
- **Earphone atau perangkat Bluetooth tersambung (baru di 1.3):** nama perangkatnya muncul sebentar di pulau, misalnya "Galaxy Buds2 Pro, Tersambung". Saat terputus juga diberi tahu. Hanya perangkat yang sudah dipasangkan di Pengaturan Bluetooth Windows. Bisa dimatikan di Pengaturan, bagian Fitur.
- **Bahasa Inggris (baru di 1.3):** semua tulisan di pulau, menu tray, dan Pengaturan bisa tampil dalam bahasa Inggris. Pilih di Pengaturan, bagian Umum, Bahasa: Otomatis (mengikuti bahasa Windows), Indonesia, atau English. Gantinya langsung, tanpa membuka ulang ByteIsland.
- **Unduhan selesai (baru di 1.2):** nama dan ukuran file muncul begitu unduhan dari Chrome, Edge, Firefox atau browser lain selesai. Klik pulau untuk melihat file itu di File Explorer. ByteIsland tidak pernah menjalankan file unduhan sendiri.
- **Tangkapan layar tersimpan (baru di 1.2):** setelah Win + PrtScn atau Snipping Tool menyimpan gambar, gambar kecilnya muncul di pulau. Klik untuk membukanya.
- **Teks atau file tersalin (baru di 1.2):** setelah Ctrl+C, pulau menampilkan "Teks tersalin" dan jumlah karakternya, atau jumlah file. Isinya tidak ditampilkan dan tidak disimpan. Salinan dari pengelola kata sandi yang menandai isinya sebagai rahasia diabaikan.
- **Kilau di tepi pulau (baru di 1.2):** cahaya berputar sekali saat charger dicolok (hijau), saat baterai lemah (merah), dan saat unduhan atau tangkapan layar selesai.
- **Jangan Ganggu (baru di 1.2):** menyembunyikan pemberitahuan kecil selama 1 jam, 3 jam, atau sampai pukul 07.00 besok. Bulan sabit ungu tampil di pulau selama aktif. Lagu, timer, dan baterai hampir habis (10%) tetap tampil.
- **Kabar versi baru (baru di 1.2):** paling banyak sekali sehari ByteIsland memeriksa halaman rilisnya di GitHub. Kalau ada versi baru, pulau memberi tahu dan menu tray menampilkan tombol unduh.
- **Tombol pintas Ctrl+Alt+B:** menyembunyikan atau menampilkan ByteIsland dari mana saja.
- **Tombol pintas Ctrl+Alt+M:** membisukan atau mengaktifkan mikrofon dari mana saja.
- **Tombol pintas Ctrl+Alt+V (baru di 1.7):** membuka riwayat salinan.
- **Tombol pintas Ctrl+Alt+F (baru di 1.8):** memulai atau menghentikan mode fokus.
- **Tombol pintas Ctrl+Alt+N (baru di 2.0):** membuka catatan cepat.
- **Tombol pintas Ctrl+Alt+C (baru di 2.1):** membuka Pusat Kontrol.
- **Tombol pintas Ctrl+Alt+Spasi (baru di 3.0):** membuka pulau tanpa mouse.
- **Tombol pintas Ctrl+Alt+P (baru di 3.0):** mengambil warna di bawah kursor.
- **Tombol pintas Ctrl+Alt+H (baru di 3.0):** membuka riwayat pemberitahuan.
- **Tombol pintas Ctrl+Alt+S (baru di 4.0):** memulai atau menghentikan stopwatch.
- **Tombol pintas Ctrl+Alt+T (baru di 4.0):** memulai timer dengan lama yang terakhir dipakai.
- **Klik tengah tanpa lagu (baru di 4.0):** membuka catatan cepat.

Media dibaca dari kontrol media Windows, jadi bisa dipakai untuk Spotify, YouTube di Chrome atau Edge, Media Player, dan aplikasi lain yang muncul di panel media Windows.

**Menyingkir otomatis:** kalau ada tab, tulisan, atau tombol di belakang ByteIsland (misalnya browser dengan banyak tab), pulau mengecil jadi garis tipis berwarna hitam supaya tidak menghalangi. Kalau di belakangnya hanya latar polos aplikasi, pulau tetap tampil. Arahkan kursor ke garis itu sebentar untuk membukanya. Pemberitahuan seperti volume atau lagu baru tetap muncul.

ByteIsland otomatis bersembunyi saat ada aplikasi layar penuh (game, video layar penuh), lalu muncul lagi setelahnya. Area di sekitar pulau tetap bisa diklik seperti biasa.

## Baru di 7.0

- **Peluncur (Ctrl+Alt+R):** ketik sebagian nama aplikasi atau folder, pilih dengan panah atas dan bawah, lalu Enter. Aplikasinya diambil dari pintasan di menu Start, ditambah Pengaturan Windows, Kalkulator, Pengelola Tugas, File Explorer, Panel Kontrol, Notepad, dan Microsoft Store. Saat kosong, peluncur menampilkan yang terakhir dibuka dan folder Desktop, Dokumen, Unduhan, Gambar, Musik, dan Video. Ketik =1250000*12 untuk menghitung, Enter menyalin hasilnya. Baris terakhir membuka pencarian file di File Explorer atau pencarian web. Esc menutup peluncur. Peluncur juga ada di Pusat Kontrol, menu klik kanan pulau, dan menu tray.
- **Pilih pemutar:** kalau ada beberapa aplikasi musik atau video sekaligus, pulau terbuka menulis "2 pemutar ▾" di samping nama pemutar. Klik untuk memilih. Pilihan Otomatis menampilkan yang sedang berputar.
- **Tab Info di pemantau sistem (Ctrl+Alt+G):** nama prosesor, memori, kartu grafis, versi Windows, lama komputer menyala, baterai dengan perkiraan sisa waktu, dan sisa ruang tiap drive internal. Angka pemantau bisa diperbarui tiap 1, 2, atau 5 detik (Pengaturan, Pintasan).
- **Pemberitahuan dari aplikasi lain:** di Pengaturan, Aktivitas, tiap aplikasi yang pernah mengirim pemberitahuan bisa diatur: tampil, riwayat saja, atau sembunyikan.
- **Riwayat pemberitahuan (Ctrl+Alt+H):** pemberitahuan dengan judul sama dikelompokkan, misalnya "3×". Klik jumlahnya untuk membuka kelompok. Klik kanan kelompok untuk menghapus semuanya.
- **Mode presentasi:** saat Windows dalam mode presentasi, misalnya PowerPoint sedang tayang, pemberitahuan kecil ditahan seperti Jangan Ganggu. Bisa dimatikan di Pengaturan, Pintasan.
- **Aktivitas selesai dan sematan (Ctrl+Alt+A):** timer, stopwatch, unduhan, dan aktivitasmu yang selesai tampil di bawah "Selesai hari ini". Klik lingkaran sebuah aktivitas untuk menyematkannya, supaya selalu tampil duluan dan mengisi gelembung.
- **Pintasan sendiri:** di Pengaturan, Pintasan, huruf tiap tombol pintas Ctrl+Alt bisa diganti. Kalau huruf itu sudah dipakai tindakan lain atau aplikasi lain, ByteIsland memberi tahu. Klik tengah pada pulau juga bisa diatur.
- **Pembaruan:** setelah "Periksa sekarang" menemukan versi baru, catatan rilisnya tampil di bawahnya. Setelah memperbarui, versi sebelumnya disimpan sebagai `ByteIsland.prev.exe` dan bisa dipakai lagi dari Pengaturan, Umum, Versi sebelumnya.

## Cara menjalankan

1. Salin `ByteIsland.exe` ke folder yang tetap, misalnya `Dokumen\ByteIsland`. Tidak perlu instal apa pun.
2. Klik dua kali `ByteIsland.exe`.
3. Kalau muncul layar biru "Windows protected your PC", klik **More info** lalu **Run anyway**. Ini muncul karena aplikasinya belum ditandatangani secara digital, bukan karena ada virus.
4. ByteIsland muncul di tengah atas layar, dan ikon ByteIsland muncul di area ikon dekat jam (tray). Kalau tidak terlihat, klik panah kecil `^` di dekat jam.
5. Saat pertama kali dijalankan, pulau menyapa "Halo, ByteIsland sudah aktif" dan jendela sambutan terbuka. Di situ ada cara memakai ByteIsland dan tombol untuk mengaturnya.

Butuh Windows 10 (versi 1809 ke atas) atau Windows 11, 64-bit.

## Jendela Pengaturan

Klik kanan ikon ByteIsland di tray, lalu pilih **Pengaturan…**. Semua perubahan langsung tersimpan dan langsung terlihat di pulau.

- **Beranda:** sambutan, cara memakai, tombol "Coba sapaan pulau", dan sakelar cepat.
- **Umum:** Bahasa, Mulai bersama Windows, gaya gerak (Lembut, Normal, Cepat), menyingkir saat atas layar tertutup, ukur kehalusan gerak, Jangan Ganggu, dan pemeriksaan versi baru (otomatis atau tombol "Periksa sekarang").
- **Tampilan:** ukuran pulau (Kecil, Normal, Besar), jarak pulau dari atas layar (0 sampai 40 piksel), layar tempat pulau tampil (untuk yang memakai dua monitor), dan warna yang mengikuti sampul lagu.
- **Studio (baru di 6.0):** gaya pulau dengan pratinjau langsung, warna kustom, kepekatan, kilau kaca, bayangan, sudut, lebar, gelembung aktivitas, gaya malam, preset, serta ekspor, impor, dan atur ulang gaya.
- **Aktivitas (baru di 6.0):** aktivitas buatan sendiri, tautan kalender iCal dan pengingatnya, urutan antrean pemberitahuan, suara pemberitahuan dari file WAV, dan sambungan ke aplikasi lain serta Byte Bar.
- **Fitur:** nyalakan atau matikan lirik, roda mouse untuk volume, geser untuk ganti lagu, cuaca (kota dan satuan suhu), riwayat salinan, hitung mundur, pemakaian komputer, pengingat mata dan minum, pemberitahuan volume/kecerahan/Caps Lock, baterai, internet, unduhan, tangkapan layar, teks tersalin, kilau di tepi pulau, tanda mikrofon dan kamera, tombol bisukan mikrofon, rak file, mode fokus (lama sesi dan Jangan Ganggu otomatis), dan bunyi saat timer habis.
- **Ekstra (baru di 5.0):** riwayat lagu, jeda saat earphone dilepas, jam dunia, hitung mundur, hari libur, target fokus, ramalan 3 hari, kualitas udara, peringatan panas, prosesor dan memori, tips harian, ping, sisa disk, dan simpan riwayat salinan.
- **Lainnya (baru di 4.0):** pengatur waktu tidur, ukuran dan waktu lirik, alarm, pengingat tidur, tanggal Hijriah dan pasaran, batas isi daya, pemberitahuan perangkat suara dan Wi-Fi, jumlah riwayat, bunyi pemberitahuan, tombol Pusat Kontrol, transparansi dan kilau pulau, persen baterai, tepi kontras tinggi, dan pintasan papan ketik.
- **Tentang:** tanggal rilis, tombol "Salin info ByteIsland", daftar pintasan, tombol untuk membuka folder pengaturan, dan tombol untuk mengembalikan pengaturan awal.

## Menu di ikon tray

Klik kanan ikon ByteIsland di tray:

- **Pengaturan…:** membuka jendela Pengaturan.
- **Sembunyikan ByteIsland:** menyembunyikan atau menampilkan lagi. Klik kiri pada ikon atau tombol Ctrl+Alt+B juga melakukan hal yang sama.
- **Tampilkan lirik lagu:** menyalakan atau mematikan lirik.
- **Timer:** mulai mode fokus, mulai timer 1 sampai 60 menit, atau batalkan timer yang sedang berjalan.
- **Lagu (baru di 4.0):** hentikan lagu setelah 15 sampai 90 menit, batalkan, atau salin judul lagu.
- **Bisukan mikrofon:** centang untuk membisukan semua mikrofon, hapus centang untuk mengaktifkannya lagi.
- **Riwayat salinan:** membuka daftar teks yang tadi kamu salin.
- **Kalender dan Lagu hari ini (baru di 5.0):** membuka kalender atau riwayat lagu hari ini.
- **Jangan ganggu:** selama 1 jam, 3 jam, sampai besok pagi, atau matikan.
- **Mulai bersama Windows:** centang supaya ByteIsland ikut menyala setiap kali kamu masuk ke Windows.
- **Perbarui ke ByteIsland versi baru:** hanya muncul kalau ada versi baru. ByteIsland memasangnya sendiri lalu mulai ulang. Sejak 4.0, file unduhannya dicocokkan dulu dengan sidik SHA-256 dari GitHub. "Lewati versi ini" menyembunyikannya sampai versi berikutnya.
- **Periksa pembaruan sekarang (baru di 4.0):** memeriksa versi baru saat itu juga.
- **Buka catatan sebagai teks (baru di 4.0):** semua catatan cepat dalam satu file teks.
- **Keluar:** menutup ByteIsland.

Pilihan "Ukur kehalusan gerak" sekarang ada di Pengaturan > Umum. Kalau dinyalakan, arahkan kursor ke ikon ByteIsland di tray setelah pulau bergerak untuk melihat berapa gambar per detik yang berhasil digambar. Angka sekitar 60 (atau lebih) berarti lancar.

Kalau nanti `ByteIsland.exe` dipindah ke folder lain, cukup jalankan sekali dari folder baru, maka pengaturan "Mulai bersama Windows" ikut menyesuaikan.

## Catatan

- Lirik diambil dari layanan lirik gratis LRCLIB (lrclib.net). Untuk mencarinya, ByteIsland mengirim judul lagu, artis, album dan durasi ke sana, jadi butuh internet. Kalau tidak mau, matikan lirik dari menu tray atau Pengaturan > Fitur. Tidak semua lagu punya lirik di sana.
- Untuk memeriksa versi baru, ByteIsland hanya membaca nomor versi terakhir dari halaman rilis ByteIsland di GitHub. Tidak ada data tentang kamu yang dikirim. Bisa dimatikan di Pengaturan > Umum.
- Cuaca dan kualitas udara diambil dari layanan gratis Open-Meteo (open-meteo.com). ByteIsland hanya mengirim nama kota yang kamu cari, lalu koordinat kota itu.
- Ping internet (Pengaturan, Ekstra) mati kecuali kamu menyalakannya. Kalau menyala, ByteIsland mengirim ping kecil ke 1.1.1.1 tiap 15 detik. Kalau tidak mau, jangan pilih kota, atau matikan Cuaca di Pengaturan > Fitur.
- Kalender iCal hanya dibaca dari tautan yang kamu tempel sendiri, tiap 30 menit. Tautannya hanya disimpan di komputermu dan tidak dikirim ke mana pun.
- API aktivitas hanya membaca file di folder `%APPDATA%\ByteIsland\activities` dan `%APPDATA%\ByteIsland\notices` di komputermu. Tidak ada jaringan dan tidak ada kode dari aplikasi lain yang dijalankan. Tombol dari aplikasi lain hanya membuka alamat web, dan hanya saat kamu mengekliknya. Bisa dimatikan di Pengaturan, Aktivitas.
- Pembaruan sekali klik hanya mengambil file dari halaman rilis ByteIsland sendiri di GitHub, dan memeriksa bahwa isinya memang ByteIsland versi yang dimaksud. ByteIsland lama sempat disimpan sebagai ByteIsland.old.exe lalu dihapus otomatis.
- Unduhan dibaca dari folder Unduhan milikmu, dan tangkapan layar dari folder Gambar > Tangkapan layar. File yang dipindah atau disalin dari tempat lain ke folder Unduhan tidak dianggap unduhan.
- Kalau memakai dua monitor, pulau hanya bersembunyi atau menyingkir karena jendela di layar tempat pulau berada.
- Peluncur hanya membaca daftar pintasan di menu Start komputermu. Daftar yang terakhir dibuka disimpan di pengaturanmu. Keterangan perangkat di pemantau dibaca dari Windows dan tidak dikirim ke mana pun.
- Pengaturan disimpan di `%APPDATA%\ByteIsland\settings.json`. Kalau terjadi galat, catatannya ada di `%APPDATA%\ByteIsland\log.txt`.
- Dulu aplikasi ini bernama Byte. Saat pertama dijalankan, ByteIsland menyalin pengaturan dari `%APPDATA%\Byte` kalau ada, tanpa menghapus folder itu. Byte dan ByteIsland tidak bisa berjalan bersamaan, jadi keluar dulu dari Byte.
- Pop-up volume bawaan Windows tetap muncul juga. ByteIsland tidak mematikannya.
- Kecerahan hanya terbaca di laptop. Monitor eksternal biasanya tidak mengirim info kecerahan.
- Untuk menghapus ByteIsland: hilangkan centang "Mulai bersama Windows", pilih Keluar, lalu hapus `ByteIsland.exe`.

## Untuk yang ingin mengubah kodenya

Kode sumber ada di `ByteIsland-source.zip` (C#, .NET 8, Avalonia UI).

```
cd src/ByteIsland
dotnet publish -c Release -f net8.0-windows10.0.19041.0 -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true
```

Isi folder:

- `src/ByteIsland/IslandView.axaml` dan `.axaml.cs`: tampilan dan animasi pulau.
- `src/ByteIsland/IslandWindow.cs`: jendela transparan, posisi dan ukuran di layar, area yang bisa diklik.
- `src/ByteIsland/SettingsWindow.axaml` dan `.axaml.cs`: jendela Pengaturan dan sambutan.
- `src/ByteIsland/Settings.cs`: semua pilihan yang disimpan.
- `src/ByteIsland/Services/WindowsSource.cs`: membaca media, volume, kecerahan, baterai, Caps Lock, layar penuh, jendela yang menutupi atas layar.
- `src/ByteIsland/Services/LyricsService.cs`: mencari dan membaca lirik.
- `src/ByteIsland/Services/FolderWatcher.cs`: mengawasi folder Unduhan dan Tangkapan layar.
- `src/ByteIsland/Services/UpdateChecker.cs`: memeriksa versi baru di GitHub.
- `src/ByteIsland/IslandView.Control.cs`: Pusat Kontrol, unduhan yang sedang berjalan, dan cuaca per jam.
- `src/ByteIsland/Services/DownloadWatch.cs`: membaca unduhan yang belum selesai di folder Unduhan.
- `src/ByteIsland/Services/Hotkey.cs`: tombol pintas Ctrl+Alt+B, M, V, F, N, dan C.
- `src/ByteIsland/Services/CrashLog.cs`: mencatat galat ke file.
- `src/ByteIsland.Preview`: alat untuk membuat gambar pratinjau setiap keadaan pulau.
