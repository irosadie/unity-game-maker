# Keputusan final pengguna

Hasil revisi langsung dari pengguna saat membuat Sluncur, Ruang Kemudi (simulator mengemudi), Antar Ompreng (truk antar makanan), dan NARIK (ojek online), Desember 2026. Tabel rasa main, level, dan rintangan berasal dari Sluncur dan berlaku untuk game kasual bergerak maju; untuk simulator, ikuti [Simulator dan realisme](#simulator-dan-realisme) dan kendaraan.md bila keduanya berbeda; untuk mengemudi santai di jalan, ikuti [Mengemudi di jalan](#mengemudi-di-jalan) dan jalan-raya.md; untuk motor dan peta bebas, [Motor dan ojek](#motor-dan-ojek) dan motor-dan-kota.md. Perlakukan sebagai standar awal game baru. Kolom "yang ditolak" penting: itu kesalahan yang sudah pernah dibuat, jadi jangan diulang.

Isi: [Rasa main](#rasa-main) · [Level](#level) · [Rintangan dan nyawa](#rintangan-dan-nyawa) · [Koin](#koin-dan-hadiah) · [Visual](#visual) · [Efek air di kamera](#efek-air-di-kamera) · [Simulator dan realisme](#simulator-dan-realisme) · [Mengemudi di jalan](#mengemudi-di-jalan) · [Motor dan ojek](#motor-dan-ojek) · [Berlaku di semua game](#berlaku-di-semua-game) · [Cara kerja](#cara-kerja) · [Usulan yang belum diputuskan](#belum-diputuskan)

## Rasa main

| Keputusan | Nilai akhir | Yang ditolak |
|---|---|---|
| Harus "ugal-ugalan", tidak membosankan | jelajah 17 m/dtk, tahan jari sampai 36, menukik 44, boost 48 | Versi pertama yang kalem: jelajah 12, tanpa boost, tanpa rintangan. Kata pengguna "membosankan" |
| Ada boost | tombol di kanan bawah, 4 detik saat penuh, mulai dari energi 50 %, minimal 25 %; diisi koin, pendaratan mulus, dan menghancurkan rintangan. Selama boost kebal dan menembus rintangan | Boost tanpa batas |
| Meluncur bebas, tetapi tetap mengikuti jalur ke misi | jalur lebar, pemain memilih lajur | Rel kaku |
| Sistem membantu belok | jalur berkelok diikuti otomatis, pemain hanya memilih lajur. Pemain yang tidak menyentuh layar tetap berada di dalam 75 % lebar jalur | Pemain harus melawan setiap tikungan |
| Satu jempol | tahan = kencang/menukik, lepas = naik, geser = belok (relatif, dari mana saja) | |
| Terbang memakai paralayang | mengembang otomatis bila akan lama di udara | Tombol khusus |
| Karakter utama menggemaskan dan hidup | bereaksi pada setiap kejadian, tetap lucu dari belakang | |
| Combo terasa memuaskan | diminta untuk video promo: angka combo membesar lalu memantul tiap naik. Terapkan juga di HUD, dengan nada koin yang naik (pentatonik) | |

## Level

- **Panjang.** Dua kali pengguna minta lebih panjang; hasil akhirnya 8,5-14 km per level atau 6,5-14 menit (level pertama 4-6,5 km, paling lama 6 menit). Jangan mulai dari level 1-2 menit.
- **Berkelok.** Lengkung besar 22 m tiap 280 m, ditambah lengkung kecil 4 m tiap 170 m. Lurus hanya di awal, akhir, dan menjelang pemandangan utama supaya terlihat.
- **Banyak isinya.** Ruas panjang dipecah tiap sekitar 440 m oleh air terjun atau perubahan lebar.
- **30 level, 3 dunia** dengan suasana berbeda jelas (pagi hutan, awan siang, senja). Terbuka satu per satu. Mode "buka semua" hanya sementara untuk melihat-lihat, lalu dikembalikan.
- Selalu ada **jalur yang bisa dilewati**, termasuk di hiasan. Hamparan teratai punya jalur utama 11 m dan dua jalur samping 7 m; daun yang terlindas menyibak, tidak menghalangi.

## Rintangan dan nyawa

| Keputusan | Nilai akhir |
|---|---|
| Sebagian rintangan padat (batu, kayu, bola kabel): terbentur, nyawa berkurang | berhenti sejenak 0,9 detik |
| Sebagian lunak (teratai, balon udara): hanya memperlambat | sisa laju 55 % |
| Nyawa 6; habis = gagal, dengan layar gagal yang lucu ("Aduh, kebentur!") | 6 hati di HUD |
| Terbentur = bintang berputar di atas kepala dan benjol dengan plester | bintang 2,8 detik, benjol 9 detik, membesar bila terbentur lagi |
| Papan `>>>` membuat pemain meloncat | tiap 220-320 m, panah kuning menyala; tetap terpicu walau pemain sedang melompat rendah |
| Lingkaran turbo tampil seperti portal HD | pusaran biru-ungu dengan cincin luar berputar, tiap 230-340 m |
| Rintangan udara: **bola penanda oranye di kabel**, seperti di kabel listrik dekat bandara | jarak minimal 700 m, sekitar 4 per level; tiang tidak terlihat |
| Balon udara memakai model sungguhan | |

Yang ditolak: peti kayu melayang ("aneh, ada kotak melayang"), bandul listrik yang berayun (salah tafsir), tiang listrik terlihat, bola terlalu sering, garis merah di batu dan kayu.

**Pelajaran:** benda di udara harus punya alasan ada di sana.

## Koin dan hadiah

Pengguna mau **seperti cincin di Sonic**: koin sudah terpasang sejak awal, membentuk lengkung mengikuti lintasan lompatan di atas papan `>>>` dan berderet setelah portal. Berhasil meloncat atau masuk portal = koin di situ tersedot otomatis.

- Papan loncat: 7 baris x 3 lajur mengikuti busur lompatan. Portal: 8 baris x 3 lajur.
- Koin biasa tetap ada di jalur, berkelompok tujuh lalu jeda.
- Koin hadiah hanya mengisi energi boost seperempatnya, supaya pemain tidak kebal terus.

Yang ditolak: koin bonus yang **muncul tiba-tiba** setelah pemain berhasil. Hadiah harus terlihat dari jauh supaya pemain ingin mengejarnya.

## Visual

- **Realistis dan HD, kontras enak.** Batu, kayu, dan tunggul memakai foto-scan CC0, bukan bentuk prosedural. Prosedural untuk batu ditolak walau sudah dihaluskan.
- **Cari aset di internet** kalau bikinan sendiri kurang bagus; utamakan CC0.
- **Tidak ada benda raksasa yang datar.** Bunga teratai 56 m yang tampak seperti kertas diganti hamparan 340-450 rumpun ukuran wajar (bunga besar 3-4 m), merah muda dan putih, dengan kuncup.
- **Air terjun** tidak boleh punya bibir berupa garis lurus, gigi kotak, atau pita putih rata. Bibirnya berlekuk, ada bebatuan, dan air benar-benar terbelah mengelilingi batu, tirai menipis di bawah batu, cipratan di titik jatuh.
- **Warna akhir:** kontras tidak dinaikkan maupun diturunkan lagi. Air dekat kamera tidak boleh terlalu gelap, hijau daun diredam supaya bunga dan koin menonjol. Patokan terukur ada di visual.md.

## Efek air di kamera

Lima putaran revisi, jadi ikuti persis:

- Hanya pada **momen tertentu**: 1,2 detik setelah level mulai, terbang rendah melewati bibir air terjun, dan jatuh keras ke air. Tidak saat mendarat biasa, melompat, atau boost. Layar tidak boleh basah terus.
- Terlihat seperti **lensa sungguhan kena air**: bercak kabut bulat dan tidak bulat, tetes yang membiaskan gambar, aliran yang meluncur turun. Lama 3-4 detik.
- **Jumlahnya acak tiap kali:** 35 % sedikit, 40 % sedang, 25 % banyak.
- Hasil akhir sudah dikurangi 35 % jumlahnya dan 22 % ukuran tetesnya dari versi sebelumnya. Yang besar di tepi dan atas; area karakter tetap bersih.

Yang ditolak, berurutan: basah penuh terus-menerus, terlalu ekstrem sampai mengganggu, terlalu tipis sampai "ngga nemu", lalu kabut yang mirip asap putih berbintik.

## Simulator dan realisme

Dari Ruang Kemudi. Di sini pengguna mau **sungguhan**, bukan ugal-ugalan.

| Keputusan | Yang ditolak atau dikeluhkan |
|---|---|
| Fisika "se-real mungkin": mesin bisa mati, kopling punya titik gigit | |
| Tampilan layar realistis memakai aset Blender | panel dan tombol datar buatan awal ("cacat dari UI dan UX") |
| Kontrol senyaman mungkin: kopling kiri, rem dan gas kanan, miring atau setir layar | |
| Aset pihak ketiga boleh, **asalkan lisensinya membolehkan** | |
| Lensa lampu mobil **bening**, bagian dalamnya terlihat | lensa buram kelabu |
| Bagian yang dekat mata (pilar kabin) harus detail: sambungan, bahan, tulisan, sekrup | permukaan polos |
| Tidak ada serpihan, gerigi, atau bagian tembus pandang dari sudut mana pun, dalam dan luar | "cek semua serpihan": diperiksa menyeluruh, bukan hanya yang ditandai |
| Logika dan alur ikut diperiksa rinci, bukan hanya gambarnya | |

**Pelajaran:** ketika pengguna menandai satu cacat, cari cacat sejenis di seluruh model sebelum melapor. Caranya ada di model3d.md.

## Mengemudi di jalan

Dari Antar Ompreng. Angka dan rumusnya ada di jalan-raya.md.

| Keputusan | Yang ditolak atau dikeluhkan |
|---|---|
| **Sangat realistis**, termasuk orangnya; bukan kartun | purwarupa kotak: "kaya game anak SMP, anak gue yang TK aja ngga suka lihat grafiknya" |
| Mudah untuk anak kecil, menantang untuk orang dewasa; tanpa disentuh tetap sampai dengan ★ | |
| Setir menurut kemampuan ban | "sangat liar", lalu "kaku bro, susah" |
| Tampilan dashboard, setir dari Blender yang ikut berputar | |
| Melanggar itu seru: kabur dari polisi, turbo, dadu tersembunyi | rumus dan peluang ditampilkan ke pemain |
| Lampu merah jarang, 1-4 per level | terlalu banyak, diminta kurang 60 % |
| Cuaca berganti, air terlihat seperti air | cipratan kasar |
| Tiap level punya peta sendiri, 2,8-3,5 km | satu peta dipakai ulang; terlalu pendek |
| Mobil tidak pernah saling menembus, sein sesuai arah | |
| Adegan tilang seperti film, bisa dilewati | |

## Motor dan ojek

Dari NARIK. Angka dan rumusnya ada di motor-dan-kota.md.

| Keputusan | Yang ditolak atau dikeluhkan |
|---|---|
| Unity, bukan versi web | purwarupa web yang sudah dimulai dihentikan |
| Sekali main 3-7 menit | |
| Peta berkelok dan berbukit; hujan badai, bensin habis, ban bocor, servis, macet | |
| Realistis; aset 3D dicari dulu sebelum mulai membangun | |
| Dua kamera: drone dan mata driver | |
| Motor bisa mundur dengan kaki, dan kaki turun saat berhenti | motor hanya bisa maju, kaki selalu di pijakan |
| Sepatu, helm, dan motor detail dari dekat; Blender boleh dipakai | sepatu polos, visor helm hilang, motor kurang nyata |
| Tidak ada tulisan yang saling menimpa | label menutupi judul dan tarif di kartu tawaran |

**Pelajaran:** pengguna selalu memperbesar benda yang paling sering dilihat (kendaraan, tangan, kaki, helm pemain). Detailkan itu lebih dulu daripada bangunan jauh.

## Berlaku di semua game

- **Gerak dasar kendaraan lengkap sejak awal**: maju, rem, berhenti, **mundur**, dan tubuh pengendara yang ikut bereaksi. Kekurangannya langsung terasa di menit pertama.

- **Gaya gambar ditanyakan atau dibaca dari permintaan sejak awal**, karena dua game memakai jawaban berbeda: karakter kartun halus di Sluncur, orang sungguhan di Antar Ompreng. Kalau pengguna menyebut "realistis", jangan memakai karakter kartun.
- **Jangan minta pengguna menilai game dari kotak abu-abu.** Kotak abu-abu untuk pemeriksaanmu sendiri. Yang ditunjukkan ke pengguna sudah berwujud, walau baru satu ruas.
- **Senyap saat memeriksa.** Foto, tes, dan emulator tanpa suara di Mac. Caranya di perangkat.md.
- Aturan permainan tidak boleh bertabrakan, dan peringatan tampil satu per satu (aturan-dan-layar.md).
- Koin punya kegunaan sejak pertama ada. Permainan pertama tidak membuka banyak pencapaian sekaligus.
- Tulisan tombol tidak mepet: ruang kiri-kanan minimal 32 px pada acuan 1080.
- Nama, logo, dan lambang lembaga atau merek sungguhan tidak dipakai; buat parodi sendiri (rilis.md).
- Pembukaan memakai logo studio pengguna, bukan logo Unity.

## Cara kerja

- Pakai **Unity**, dan kerjakan **sampai selesai**, bukan contoh setengah jadi.
- Pengguna ingin melihat di **mesin Mac**: jendela game atau emulator berjendela, bukan emulator tersembunyi dan bukan panel perangkat T3 Code.
- Pengguna **tidak punya HP Android** (Desember 2026). Uji di emulator, dan jangan menjadikan "coba di HP" langkah yang harus ia lakukan sendiri.
- Setelah selesai, pasang APK terbaru ke emulator tanpa diminta, asalkan ia tidak sedang bermain.
- Video promo: pakai dunia tercantik, potret 9:16, dan angka combo yang memuaskan. Lihat rilis.md.
- Pengguna sering menerima saran yang disertai alasan dan gambar ("saya ikut saran kamu"), jadi beri rekomendasi yang jelas, bukan daftar pilihan tanpa pendapat.
- Commit dan push setelah pengguna bilang cocok.

## Belum diputuskan

Pernah diajukan tetapi pengguna belum menjawab. Jangan dianggap keputusan:

- Bonus "bertahan di udara 517 detik" di level 10 terlalu lama; usul menurunkannya.
- Target jumlah koin menjadi terlalu mudah sejak ada koin hadiah.
- Pertanyaan izin data disembunyikan sampai ada server.
- Nama paket, ikon, kunci rilis, dan jenis akun Play Console.
