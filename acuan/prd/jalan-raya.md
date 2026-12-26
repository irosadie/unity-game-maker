# PRD: Antar Ompreng (judul kerja)

Game simulator mengantar ompreng MBG ke sekolah, dibuat dengan Unity 6.

| | |
|---|---|
| Versi dokumen | 0.3, 23 Desember 2026 |
| Arsitektur | ARCHITECTURE.md |
| Fitur standar | [PRD_FITUR_STANDAR.md](fitur-standar.md): login, achievement, pengaturan, suara, privasi |
| Engine | Unity 6.3 LTS (`6000.3.30f1`, sudah terpasang di mesin ini), URP |
| Platform | **Android platform utama**, landscape. Pondasi iOS dan PC wajib ada sejak awal |
| Kelas proyek | Production grade |
| Mode | Single player, bisa dimainkan offline *(asumsi)* |
| Target pemain | 13 tahun ke atas, penggemar game simulator Indonesia *(asumsi)*. Mode Mudah harus bisa dimainkan anak kecil |

Semua yang bertanda *(asumsi)* dikumpulkan di [bagian 14](#14-keputusan-yang-masih-terbuka). Semua angka gameplay adalah nilai awal untuk di-tuning saat playtest.

---

## 1. Ringkasan

Pemain adalah sopir dapur MBG. Setiap pagi ia memuat ompreng, lalu mengantarnya ke sekolah melewati aspal mulus, aspal berlubang, jalan tanah, dan kemacetan kota. Ia harus tiba tepat waktu, dengan isi ompreng tetap utuh, tanpa kena tilang.

**Inti keseruannya adalah satu dilema: ngebut berisiko tabrakan yang menumpahkan ompreng, pelan membuat makanan terlambat.** Semua fitur lain (lubang, lampu merah, polisi, turbo) dibuat untuk memperkuat dilema ini.

### Pembeda
- **Muatan yang terasa hidup.** Di banyak game mengemudi, muatan hanya angka. Di sini setiap rem mendadak dan lubang terlihat akibatnya pada ompreng.
- **Jalanan Indonesia yang dikenal pemain**: polisi tidur, hajatan menutup jalan, pasar tumpah, angkot ngetem.
- **Mengemudi tertib itu menguntungkan**, bukan sekadar menghindari hukuman.

Pesaing langsung sudah ada: pencarian cepat menemukan "Mobil MBG Drive Truck Sim" (developer BONY) di Google Play. Gameplay dan ratingnya belum diperiksa. Mainkan game itu sebelum desain dikunci.

## 2. Tujuan dan batasan

### Tujuan
1. Satu misi selesai dalam 3-6 menit, cocok untuk main di HP.
2. Pemain baru paham cara main dalam misi pertama tanpa membaca teks panjang.
3. Lancar di HP Android kelas menengah ke bawah (lihat [bagian 11](#11-spesifikasi-teknis)).
4. Android dirilis lebih dulu, tetapi kode bersama tidak boleh bergantung pada Android, sehingga iOS dan PC bisa menyusul tanpa menulis ulang.

### Bukan tujuan versi 1.0
- Open world tanpa batas, multiplayer online, atau keluar dari mobil dan berjalan kaki.
- Simulasi mesin yang rinci (kopling, suhu mesin).
- Meniru lokasi, instansi, atau merek asli. "Jalan real" diartikan sebagai **permukaan dan suasana jalan yang realistis**, bukan peta kota sungguhan.

## 3. Alur permainan

```
Pilih misi → Muat ompreng → Mengemudi → Bongkar di sekolah → Hasil & bintang
     ↑                                                             │
     └──────── Upgrade / beli mobil / buka map ←── Koin ───────────┘
```

1. **Pilih misi**: pemain melihat sekolah tujuan, jumlah ompreng, target jam tiba, dan jenis jalan.
2. **Muat**: ompreng dimuat di dapur. Pada misi lanjutan pemain memilih jumlah muatan: makin banyak makin untung, tetapi mobil makin berat.
3. **Mengemudi**: ikuti GPS, atau ambil jalan pintas yang lebih pendek tetapi lebih rusak.
4. **Bongkar**: parkir di area sekolah, lalu ompreng dihitung dan siswa bereaksi.
5. **Hasil**: bintang, koin, denda, dan progres menuju mobil atau map berikutnya.

## 4. Mekanik inti

### 4.1 Kondisi ompreng
Setiap misi dimulai dengan muatan 100%. Ompreng bisa tumpah kalau kena benturan atau guncangan keras, dan ada unsur untung-untungan.

- Penyebab: tabrakan atau guncangan 40% ke atas (tabrakan sekitar 26 km/jam ke atas, 100% = 65 km/jam; polisi tidur dilibas di atas 28 km/jam, 100% = 70 km/jam) atau truk terguling. Saat itu dadu dilempar di belakang layar: keluar 4, 5, atau 6 berarti tumpah. Rem mendadak, tikungan, lubang, dan senggolan pelan tidak menumpahkan apa pun. Mode Mudah mengerem sendiri di polisi tidur.
- Model: hitung gaya G yang sudah dihaluskan di titik muatan. Di atas ambang `0,35 G`, kerusakan bertambah sebesar `(G − ambang) × faktor × waktu ÷ kualitas suspensi`.
- Banyaknya yang tumpah sebanding dengan kerasnya: 10% (benturan 40%) sampai 25% (benturan 100%), dibagi kualitas suspensi, supaya satu tabrakan tidak langsung menggagalkan misi.
- **Ompreng tidak disimulasikan satu per satu dengan fisika.** Muatan memakai satu nilai kondisi, ditambah animasi tumpukan yang bergeser. Ini lebih ringan di HP dan lebih mudah di-tuning.
- Umpan balik: meter muatan, bunyi ompreng beradu, dan getaran HP.

### 4.2 Waktu: dua jam yang berbeda
Aturan BGN membatasi konsumsi maksimal 4 jam setelah makanan matang ([ANTARA](https://megapolitan.antaranews.com/berita/544597/bgn-resmi-berlakukan-batas-waktu-konsumsi-mbg-maksimal-4-jam-setelah-makanan-matang)). Aturan nyata ini dipakai sebagai mekanik.

| Jam | Fungsi | Jika terlewat |
|---|---|---|
| **Target tiba** | Jadwal makan sekolah | Kehilangan bintang |
| **Batas aman** | 4 jam sejak matang, tercetak di label ompreng | Misi gagal, makanan tidak boleh dibagikan |

Skala waktu: 1 menit nyata = 9 menit di game. Jam antar mengikuti jadwal nyata MBG: pagi 08.00, siang 10.00, sore 15.00. Cuaca buruk memundurkan target sebanding dengan waktu yang hilang, tetapi batas aman tidak ikut mundur.

| Level | Masak | Berangkat | Target tiba | Batas aman |
|---|---|---|---|---|
| 1 | 05.00 | 07.30 | 08.00 | 09.00 |
| 2 | 05.00 | 07.15 | 08.00 | 09.00 |
| 3 | 07.00 | 09.15 | 10.00 | 11.00 |
| 4 | 07.00 | 09.20 | 10.00 | 11.00 |
| 5 | 12.00 | 14.10 | 15.00 | 16.00 |

### 4.3 Bintang

| Hasil | Syarat |
|---|---|
| Gagal | Lewat batas aman, atau ompreng layak di bawah 70% |
| ★ | Tiba sebelum batas aman, ompreng layak ≥ 70% |
| ★★ | Tiba sebelum target, ompreng layak ≥ 85% |
| ★★★ | Tiba sebelum target, ompreng layak ≥ 95%, tanpa pelanggaran |

### 4.4 Bensin
- Boros jika ngebut, memakai turbo, membawa muatan berat, atau melewati jalan tanah.
- Diisi lewat jeriken di jalan (+20%) atau berhenti di SPBU (penuh, bayar koin, makan waktu).
- Tangki penuh cukup untuk 3,5 km, tapi isi awalnya tidak penuh, jadi jerigen di jalan perlu diambil.
- Jika habis: mobil derek datang, pemain membayar koin dan kehilangan 60 detik. Misi tidak langsung gagal.

**Di prototipe:** berangkat dengan tangki 55%, ada 3 jeriken di rute, derek menagih 20 koin dan mengisi sampai 50%. Jalan rusak 1,3 kali lebih boros. Berat muatan belum dihitung dan SPBU belum ada.

### 4.5 Turbo
- Terisi dari pickup, dan sedikit dari mengemudi mulus.
- Kecepatan naik sekitar 35% selama 3 detik. Bensin 2 kali lebih boros, dan tabrakan saat turbo lebih keras sehingga ompreng lebih mungkin tumpah.
- Paling menguntungkan di aspal lurus dan berisiko di jalan rusak, jadi pemain harus memilih waktunya.

### 4.6 Lampu merah dan polisi

**Lampu merah** menyala maksimal 12 detik supaya menunggu tetap masuk akal. Berhenti dengan benar memberi **Bonus Tertib** (koin dan sedikit turbo).

| Pelanggaran | Tanpa pengawasan | Ada kamera ETLE | Ada polisi |
|---|---|---|---|
| Terobos lampu merah | Kehilangan syarat ★★★ | Denda otomatis | Dikejar, level 1 |
| Ngebut di zona sekolah | Kehilangan syarat ★★★ | Denda otomatis | Dikejar, level 1 |
| Menabrak kendaraan | Kehilangan syarat ★★★ | Denda otomatis | Dikejar, level 2 |
| Menabrak mobil polisi | - | - | Dikejar, level 3 |

**Saat dikejar**, hasilnya ditentukan kecepatan dan dadu:
- **Menepi** (rem sampai berhenti): denda normal, kehilangan 20 detik.
- **Turbo aktif di 100 km/jam ke atas**: pasti lolos.
- **Pernah 75 km/jam ke atas** saat polisi memutuskan (setelah 8 detik): untung-untungan seperti adu dadu (tidak ditampilkan), peluang lolos sekitar 6 dari 10.
- **Di bawah 75 km/jam**, atau sedang sial: tertangkap, denda 2 kali lipat dan kehilangan 60 detik.

| Level | Respons |
|---|---|
| 1 | Satu motor polisi, menyuruh menepi |
| 2 | Satu mobil patroli, mencoba menyalip dan menghadang |
| 3 | Dua mobil patroli dan penutupan jalan |

Kabur sengaja dibuat merugikan: manuver liar menumpahkan ompreng. Tidak ada mekanik suap.

**Di prototipe:** 1 sampai 4 penyeberangan berlampu per level (kuning 2 detik, merah 7 detik). Saat pemain mendekat, peluang lampunya jadi merah 50%, selain itu tetap hijau. Mode Mudah berhenti sendiri, kecuali pemain menahan Gas. Hanya pelanggaran lampu merah yang dikejar, oleh **satu mobil patroli** (bukan motor). Menepi berarti berhenti: denda 25 koin dan 20 detik. Tertangkap (lambat atau sial): 50 koin dan 60 detik. Mobil patroli mengejar sampai 125 km/jam, jadi ia tetap terlihat di belakang.

**Tilang (di prototipe):** setelah berhenti atau tertangkap, layar menjadi film pendek dengan bingkai hitam, musik, dan teks percakapan. Film dirender langsung di game (bukan video), jadi truk, muatan, tempat, dan cuacanya sama dengan yang sedang dimainkan:

1. Truk menyalakan sein kiri dan menepi sendiri ke bahu jalan, mobil patroli mengikuti lalu berhenti di belakangnya.
2. Pintu patroli terbuka, polisi turun dan berjalan menyusuri truk.
3. Dari dalam kabin: kaca turun, polisi memberi hormat dan menegur, sopir menjawab.
4. Polisi menulis surat tilang, lalu kartu tilang muncul: denda, koin yang berkurang, dan sisa waktu yang berkurang. Pemain menekan **Lanjut jalan**.

Film lengkap (sekitar 27 detik) hanya diputar pada tilang pertama sejak game dibuka; berikutnya versi pendek tanpa percakapan. Tombol **Lewati** (atau `Enter`/`Spasi`) langsung ke kartu. Selama film, jam pengantaran berhenti.

**Mobil tidak saling tembus:** setiap kendaraan punya tapak di jalan dan tidak bisa bergerak ke tapak kendaraan lain. Saat ada polisi, mobil lain menepi.

### Kalau dua aturan bertemu

Satu kejadian hanya dihukum satu kali, dan hanya satu peringatan yang tampil.

| Bertemu | Yang berlaku |
|---|---|
| Beberapa peringatan sekaligus | Dikejar polisi, bensin habis, lampu merah di depan (selama masih melaju), kabar baru (cuaca, bonus, tumpah), lalu saran: genangan, polisi tidur, tikungan, bensin menipis |
| Dikejar polisi, bensin menipis | Bensin tidak berkurang selama dikejar, jadi tidak kena tilang dan derek sekaligus |
| Bensin habis, truk menggelinding lewat lampu merah | Bukan pelanggaran, karena truk berhenti sendiri |
| Menerobos lampu lagi saat sedang dikejar | Tidak ada pengejaran kedua |
| Tiba di sekolah saat masih dikejar | Denda biasa 25 koin, disebut di layar hasil. Tidak dihitung menepi dan tidak memakai Surat Tugas |
| Surat Tugas dan bintang | Surat menghapus denda dan waktu, bukan pelanggarannya: bintang tetap paling banyak dua |
| Gagal karena tumpah atau telat | Rekor "tanpa menerobos lampu merah" tidak putus |
| Mulai ulang setelah menerobos | Rekor itu tetap putus |
| Cuaca buruk | Target tiba mundur, batas aman tidak |

### Mobil lain yang menepi

Sesekali mobil searah memasang sein lalu menepi ke kiri. Selang-seling, satu dibuat mendadak: memotong ke kanan jalan dengan sein yang kadang salah arah. Paling banyak 4 kali per perjalanan (2 di antaranya mendadak), jaraknya minimal 30 detik, dan tidak terjadi di dekat penyeberangan atau sekolah. Kalau waktunya tiba tapi tidak ada mobil di depan, satu mobil yang di luar pandangan dipindahkan ke depan, dan ia melambat sampai pemain cukup dekat.

### 4.7 Pickup

| Item | Efek | Rilis |
|---|---|---|
| Koin | Mata uang | MVP |
| Jeriken | Bensin +20% | MVP |
| Turbo | Mengisi 1 turbo | MVP |
| Kunci inggris | Memperbaiki mobil 25% | 1.0 |
| Tali pengikat | Kerusakan ompreng −50% selama 15 detik | 1.0 |
| Magnet | Menarik koin selama 10 detik | 1.0 |

Koin juga ditaruh di jalan pintas yang berisiko, bukan hanya di jalur utama.

## 5. Permukaan jalan

| Permukaan | Cengkeraman | Guncangan | Ciri |
|---|---|---|---|
| Aspal mulus | 1,00 | Rendah | Cepat, tetapi banyak lampu merah dan polisi |
| Beton | 0,95 | Rendah | Ada sambungan berirama |
| Aspal rusak | 0,85 | Tinggi | Lubang dan tambalan, bisa dihindari dengan setir |
| Paving/gang | 0,85 | Sedang | Sempit, banyak polisi tidur |
| Makadam/batu | 0,65 | Sangat tinggi | Jalan pintas yang licin dan berguncang |
| Tanah kering | 0,60 | Sedang | Berdebu, mudah selip |
| Tanah berlumpur | 0,40 | Sedang | Bisa terjebak, cocok untuk 4x4 |

Hujan mengurangi cengkeraman aspal menjadi 0,75 dan mengubah tanah kering menjadi lumpur. Lubang harus terlihat dari jarak yang cukup untuk bereaksi. Jika tidak, pemain merasa dicurangi.

### Cuaca

Pemain memilih di Pengaturan: **Otomatis** (bawaan, cuaca berubah sendiri di perjalanan), Cerah, Panas, Hujan, Badai, atau Kabut.

| Cuaca | Yang terlihat | Pengaruh di permainan |
|---|---|---|
| Cerah | Seperti biasa | - |
| Panas | Cahaya menyengat, langit pucat | Bensin 1,15 kali lebih boros (AC) |
| Hujan | Langit mendung, jalan basah, genangan, cipratan lumpur | Cengkeraman sekitar 0,67, pengereman 0,7, ada banjir dangkal |
| Badai | Hujan lebat, petir, angin, pohon bergoyang kencang | Cengkeraman sekitar 0,55, mobil terdorong angin, banjir |
| Kabut | Jarak pandang pendek | Mobil lain dan Mode Mudah lebih pelan |

**Di prototipe:** banjir ada di 5 titik rute. Menerobosnya cepat-cepat menahan mobil dan bisa menjatuhkan ompreng, Mode Mudah memelankan sendiri. Mode Otomatis mulai cerah, panas, atau kabut, berubah pertama kali setelah 22 detik, lalu tiap 30-45 detik, dan badai selalu didahului hujan. Jalan basah dalam 9 detik dan butuh 30 detik untuk kering.

## 6. Map

| # | Map | Suasana | Tantangan utama | Syarat buka | Rilis |
|---|---|---|---|---|---|
| 1 | **Kota Sukamaju** | Kota kecil, aspal mulus dan sebagian rusak | Lampu merah, polisi, angkot | Awal | MVP |
| 2 | **Desa Sumber Rejeki** | Sawah, jalan tanah, jembatan kayu | Lubang, lumpur, ternak | 15 ★ | MVP |
| 3 | **Metropolitan** | Gedung tinggi, jalan layang | Macet, ETLE, banjir | 35 ★ | 1.0 |
| 4 | **Pegunungan** | Tikungan tajam, tanjakan | Kabut, longsor, rem | 55 ★ | 1.0 |
| 5 | **Pesisir** | Kampung nelayan, penyeberangan | Rob, jadwal feri | 80 ★ | Pasca rilis |

- Setiap map berisi 10 misi (maksimal 30 ★), berukuran sekitar 2 × 2 km, dengan rute 2-4 km.
- Setiap rute punya minimal satu jalan alternatif yang benar-benar berbeda untung-ruginya.
- Semua nama tempat fiktif.

## 7. Mobil

| Mobil | Muatan | Kecepatan | Suspensi | Off-road | Harga (koin) | Rilis |
|---|---|---|---|---|---|---|
| **Si Engkel** (pikap tua) | 60 | ●●○○○ | ●●○○○ | ●●○○○ | Gratis | MVP |
| **Si Gesit** (blind van) | 80 | ●●●●○ | ●●●○○ | ●○○○○ | 1.500 | MVP |
| **Si Bontot** (van boks) | 120 | ●●●○○ | ●●●○○ | ●●○○○ | 3.500 | MVP |
| **Si Badak** (4x4) | 100 | ●●●○○ | ●●●●○ | ●●●●● | 6.500 | 1.0 |
| **Si Jumbo** (truk boks) | 200 | ●●○○○ | ●●●○○ | ●●○○○ | 10.000 | 1.0 |
| **Si Senyap** (van listrik) | 140 | ●●●●○ | ●●●●● | ●●○○○ | 14.000 | Pasca rilis |

**Level di prototipe** (mendahului tabel di atas): level 1 memakai pikap bak terbuka (60 ompreng). Setelah level 1 terkirim, level 2 terbuka: truk bak tertutup berlambang dan bertulisan SPPG (80 ompreng), di rute yang sama, dengan ompreng di dalam box.

- **Upgrade**, masing-masing 5 level: mesin, suspensi, ban, tangki, rak muatan.
- **Kosmetik**: warna, stiker bak truk, klakson, lampu. Tidak memengaruhi performa.
- Tidak memakai nama atau desain merek asli.

## 8. Ekonomi

```
Pendapatan = ompreng layak × tarif map × pengali bintang
             + koin di jalan + bonus − bensin − denda − perbaikan
```

Tarif per ompreng untuk Map 1-5: 2 / 2,5 / 3 / 3,5 / 4. Pengali bintang: ★ 1,0, ★★ 1,25, ★★★ 1,5.

Perkiraan jika pemain rata-rata dapat ★★, tanpa denda atau perbaikan, dan semua koin ditabung:

| Mobil dipakai | Map | Bersih per misi | Target beli | Kira-kira |
|---|---|---|---|---|
| Si Engkel | 1 | 160 | Si Gesit (1.500) | 10 misi |
| Si Gesit | 2 | 260 | Si Bontot (3.500) | 14 misi |
| Si Bontot | 3 | 455 | Si Badak (6.500) | 15 misi |
| Si Bontot | 3 | 455 | Si Jumbo (10.000) | 22 misi |
| Si Jumbo | 5 | 990 | Si Senyap (14.000) | 15 misi |

Perhitungan ini mengandaikan muatan penuh dan semua ompreng layak, jadi praktiknya sedikit lebih lama. Misi bisa diulang, dan **Pesanan Harian** (3 misi acak per hari) memberi sumber koin tambahan.

**Monetisasi** *(asumsi)*: gratis, dengan iklan berhadiah yang dipilih sendiri oleh pemain (misalnya menggandakan koin) dan pembelian "tanpa iklan". Tidak ada iklan saat mengemudi, tidak ada loot box.

## 9. Ide tambahan

Ini jawaban untuk "apa lagi ya?". Diurutkan berdasarkan dampak dibanding biaya pembuatan.

### Disarankan masuk MVP

| Ide | Kenapa bagus |
|---|---|
| **Ompreng bisa tumpah** (4.1) | Memberi arti pada jalan rusak. Tanpa ini, lubang hanya hiasan |
| **Batas aman 4 jam** (4.2) | Tekanan waktu yang berasal dari aturan nyata |
| **Bonus Tertib** (4.6) | Berhenti di lampu merah jadi strategi, bukan hukuman |
| **Reaksi siswa** saat makanan datang | Momen hangat yang murah dibuat |
| **Klakson** untuk mengusir ayam dan kambing | Lucu, mudah dibuat, khas Indonesia |

### Disarankan masuk 1.0

| Ide | Penjelasan |
|---|---|
| **Banyak sekolah dalam satu rute** | Pemain menentukan urutan antar. Variasi besar dari aset yang sama |
| **Ambil ompreng kosong** | Perjalanan pulang yang santai dan boleh ngebut |
| **Event jalanan** | Hajatan menutup jalan, pasar tumpah, palang kereta, truk mogok |
| **Lalu lintas berkarakter** | Angkot ngetem, motor sein kiri belok kanan, odong-odong |
| **Cuaca lanjutan** | Lubang tersembunyi di bawah genangan, jalan yang tertutup banjir |
| **Muatan khusus** | Sup (mudah tumpah), telur (mudah pecah), buah (tahan banting) |
| **Radio** | Dangdut koplo, pop, dan penyiar yang memberi info macet. Musik harus orisinal atau berlisensi |

### Pasca rilis

| Ide | Penjelasan |
|---|---|
| **Balapan ghost** | Lawan rekaman rute teman, tanpa server real-time |
| **Kelola dapur** | Tambah armada dan rekrut sopir |
| **Mode foto** | Bahan pemain untuk dibagikan di media sosial |
| **Event musiman** | Ramadan, 17 Agustus, musim hujan |

### Sebaiknya dihindari
- **Menabrak pejalan kaki.** Warga selalu melompat menghindar, dan pemain kehilangan syarat ★★★.
- **Lelucon tentang siswa keracunan.** Kasus nyatanya ada, jadi risikonya bagi reputasi besar.
- **Pesan politik**, baik mendukung maupun menyerang program.

## 10. Kontrol, kamera, dan tampilan

- **Dua mode**, dipilih di layar awal:
  - **Mudah** (tombol utama): gas otomatis, setir dibantu, mobil tidak keluar jalan dan menjaga jarak. Tanpa disentuh pun makanan sampai, tetapi hanya dapat ★. Untuk ★★★ pemain harus menyalip, memilih jalur, dan memakai turbo.
  - **Simulator**: gas, rem, dan setir dipegang penuh oleh pemain.
- **Kemudi**, dipilih di Pengaturan: tombol panah (bawaan), setir bulat, miringkan HP, atau tahan sisi kiri/kanan layar. Keempatnya sudah berfungsi.
- **Keyboard** (laptop/PC): `W`/`↑` gas, `S`/`↓` rem/mundur, `A`/`D` atau `←`/`→` setir (setir di layar ikut berputar), `Shift` kiri turbo, `H` klakson. Menu: `Enter` main/lanjut, `M` mode Simulator, `Esc`/`P` jeda, `R` ulang.
- **Kontrol**: tombol kiri-kanan (default), setir virtual, atau tilt. Ditambah gas, rem, turbo, dan klakson.
- **Kamera**: belakang mobil (default), kap mesin, dan interior (1.0).
- **Bantuan**: anti-selip dan rem otomatis ringan, menyala secara default untuk pemain baru.

```
┌──────────────────────────────────────────────────────────┐
│ [Peta mini]    Target 08.30 · Aman 10.00     Koin 1.250   │
│                                              Pelanggaran ●○○│
│                     ↑ 200 m, belok kanan                  │
│                                                          │
│ Ompreng ████████░░ 57/60                    45 km/jam    │
│ Bensin  █████░░░░░                                        │
│ [◄] [►]                  [Klakson] [Turbo] [Rem] [Gas]    │
└──────────────────────────────────────────────────────────┘
```

**Aksesibilitas**: status tidak hanya dibedakan lewat warna, getaran bisa dimatikan, ukuran tombol bisa diubah.

**Gaya visual**: realistis. Tekstur dari foto permukaan asli, cahaya pagi, bayangan, pantulan, sawah, dan perkampungan Indonesia. Ditulis ulang pada versi 0.3, karena gaya low-poly terlihat seperti game murahan.

## 11. Spesifikasi teknis

| Area | Pilihan |
|---|---|
| Pola | MVVM untuk UI, domain C# murni untuk aturan game, komponen Unity untuk gameplay. Detail di ARCHITECTURE.md |
| Render | URP dengan profil Mobile dan PC, baked lighting, LOD, GPU instancing |
| UI | UI Toolkit dengan data binding |
| Fisika mobil | Mulai dari `WheelCollider`. Jika kurang stabil di jalan rusak, ganti ke suspensi raycast. Diputuskan di fase prototipe |
| Jalan | Unity Splines dan prefab modular. Jenis permukaan dibaca dari material fisika |
| Lalu lintas | Graf jalur waypoint, kendaraan di-pool, hanya aktif di sekitar pemain |
| Polisi | State machine: Patroli → Mengejar → Menghadang → Mencari → Selesai |
| Data | ScriptableObject untuk mobil, misi, permukaan, dan ekonomi, supaya tuning tanpa mengubah kode |
| Aset map | Addressables, dimuat per map |
| Input dan kamera | Input System dan Cinemachine |
| Save | File JSON lokal dengan nomor versi dan cadangan |

### Target performa
- HP kelas bawah (RAM 4 GB): stabil 30 FPS. Kelas menengah: 60 FPS.
- Loading map maksimal 10 detik di HP kelas bawah.
- Unduhan awal maksimal 200 MB.
- Maksimal 25 kendaraan AI aktif bersamaan.

### Yang perlu diperhatikan
- **Dukungan Unity 6.3 LTS berakhir Desember 2027** ([Unity](https://unity.com/releases/unity-6/support)). Kunci versi selama produksi, lalu jadwalkan upgrade sebelum tanggal itu.
- **Google Play mewajibkan dukungan memori 16 KB** untuk aplikasi yang menargetkan Android 15 ke atas ([Android Developers](https://android-developers.googleblog.com/2025/05/prepare-play-apps-for-devices-with-16kb-page-size.html)). Periksa setiap plugin native, terutama SDK iklan.
- Syarat target API level terbaru **belum diverifikasi**. Cek di Play Console sebelum build rilis.

## 12. Kebutuhan dan kriteria selesai (MVP)

| ID | Kebutuhan | Selesai jika |
|---|---|---|
| F-01 | Mengemudi | Mobil bisa dikendalikan dengan sentuhan dan tidak terbalik di jalan normal |
| F-02 | Permukaan jalan | Minimal 4 permukaan terasa beda tanpa melihat layar info |
| F-03 | Kondisi ompreng | Rute sama, gaya halus menyisakan ≥ 95%, gaya ugal-ugalan < 70% |
| F-04 | Waktu | Target dan batas aman berjalan benar, dan berhenti saat game di-pause |
| F-05 | Bensin dan turbo | Konsumsi mengikuti aturan 4.4 dan 4.5, kehabisan bensin memanggil derek |
| F-06 | Lampu lalu lintas | Pelanggaran hanya tercatat jika melewati garis saat merah |
| F-07 | Polisi | Level 1 dan 2 berfungsi, menepi dan kabur bisa diselesaikan |
| F-08 | Lalu lintas AI | Mematuhi lampu dan tidak macet permanen selama 15 menit |
| F-09 | Misi | 20 misi di 2 map bisa ditamatkan |
| F-10 | Progres | 3 mobil dan upgrade bisa dibeli, map terbuka sesuai bintang |
| F-11 | Save | Progres tetap ada setelah aplikasi ditutup paksa |
| F-12 | Tutorial | 4 dari 5 penguji baru menamatkan misi 1 tanpa bantuan |
| F-13 | Performa | Memenuhi target bagian 11 di perangkat uji |
| F-14 | Lintas platform | Build Android, iOS, dan PC berhasil di setiap akhir tahap, dan `#if` platform hanya ada di `PlatformFactory` |
| F-15 | Kualitas | Aturan game punya tes otomatis, dan semua tes lulus sebelum build |

MVP juga mencakup semua kebutuhan **S-xx** berprioritas MVP di [PRD_FITUR_STANDAR.md](fitur-standar.md).

**Di luar MVP**: ETLE, polisi level 3, multi-sekolah, event jalanan, login Google, iklan, leaderboard.

## 13. Tahapan, metrik, dan risiko

### Tahapan
Durasi belum diisi karena ukuran tim belum diketahui. Setiap tahap harus lulus syaratnya sebelum lanjut.

| Tahap | Isi | Syarat lanjut |
|---|---|---|
| **0a. Pondasi** | Struktur folder, MVVM, save, tes, build | Android dan PC berjalan, iOS berhasil di-build |
| **0b. Prototipe** | 1 mobil, 1 jalan dengan 4 permukaan, meter ompreng, lalu lintas, grafis realistis | Penguji ingin mengulang rute tanpa disuruh |
| **1. Vertical slice** | 1 misi lengkap di Map 1 dengan kualitas akhir, lampu merah, polisi level 1 | 30 FPS di HP kelas bawah |
| **2. MVP** | Semua F-01 sampai F-15, dan S-xx berprioritas MVP | Lolos uji tertutup |
| **3. Rilis 1.0** | Map 3-4, 2 mobil baru, event jalanan, monetisasi | Crash-free ≥ 99,5% |
| **4. Pasca rilis** | Map 5, van listrik, ghost, event musiman | Berdasarkan data pemain |

Status 23 Desember 2026: 0a selesai untuk Android dan macOS, iOS belum di-build. Prototipe 0b sudah bisa dimainkan di emulator dengan grafis realistis, tinggal uji ke pemain.

| Sudah bisa dimainkan | Belum dibuat |
|---|---|
| 1 rute 1 km: dapur, kampung, makadam, sawah, jalan tanah, sekolah | Map dan misi lain |
| Lalu lintas dua arah, lubang, polisi tidur, mobil yang menepi dengan sein | Kamera ETLE, polisi level 2 dan 3 |
| Ompreng bergeser dan jatuh, bintang, koin, turbo | Garasi, upgrade, SPBU |
| Lampu merah, dikejar mobil patroli, bensin dan jeriken | Zona sekolah, motor |
| Mode Mudah dan Simulator, jeda, suara nyala/mati | Orang di jalan dan siswa di sekolah |
| Cuaca: otomatis atau pilih (cerah, panas, hujan, badai, kabut), jalan licin dan banjir dangkal | Wiper dan lampu depan saat hujan |

**Tahap 0b paling penting.** Jika menjaga ompreng di satu rute ini belum seru, map dan mobil tambahan tidak akan menolong.

### Metrik awal
Angka ini hipotesis, bukan hasil riset pasar:
- Penyelesaian misi 1 ≥ 85%.
- Kembali di hari ke-1 ≥ 35%, hari ke-7 ≥ 12%.
- Rata-rata ≥ 3 misi per sesi.
- 40-60% misi berakhir dengan ★★ (tanda kesulitan seimbang).

### Risiko

| Risiko | Penanganan |
|---|---|
| Mobil terasa aneh dikendarai | Diselesaikan di tahap 0b, sebelum membuat map |
| Dianggap produk resmi pemerintah | Dapur dan logo fiktif, disclaimer di layar awal dan halaman toko, tanpa logo BGN atau Polri |
| Isu MBG sensitif | Nada positif dan netral. "MBG" hanya dipakai di papan dan truk sebagai plesetan "Makan Bareng Gembira", tidak di nama aplikasi, ikon, atau judul toko |
| Play Store mengira ini aplikasi resmi pemerintah | Lambang dan nama di truk dan dapur adalah plesetan buatan sendiri (Satuan Pelayanan Perut Gembul, Makan Bareng Gembira; lambang mangkuk bertunas yang diangkat dua anak, `ArtSource/logo-dapur-grid/logo.svg`). Lambang dan nama lembaga asli tidak dipakai, termasuk di halaman toko. Deskripsi toko menyebut game fiksi yang tidak berafiliasi dengan instansi mana pun |
| Banyak pemain anak-anak | Tetapkan target usia, ikuti kebijakan keluarga Google Play, kumpulkan data seminimal mungkin |
| Fitur terus bertambah | Ide baru masuk bagian 9, bukan langsung ke MVP |
| Lalu lintas dan polisi berat di HP | Batas jumlah kendaraan, AI disederhanakan di kejauhan |

## 14. Keputusan yang masih terbuka

| # | Pertanyaan | Asumsi sekarang | Dampak jika berubah |
|---|---|---|---|
| 1 | Ukuran tim dan target rilis? | Belum diketahui | Jadwal dan jumlah map |
| 2 | Gaya visual? | **Sudah diputuskan: realistis** | - |
| 3 | Model bisnis? | Gratis dengan iklan berhadiah | Bagian 8 dan urusan kebijakan |
| 4 | Pakai kata "MBG" di judul? | Tidak di judul, boleh di deskripsi | Risiko merek dan pencarian di toko |
