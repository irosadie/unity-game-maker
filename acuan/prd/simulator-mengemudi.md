# PRD: Simulator Belajar Mengemudi Mobil

| | |
|---|---|
| Status | Draf 2, 26 Desember 2026. Aturan aset dan merek di [bagian 11](#11-grafis-dan-suara) diperbarui |
| Platform | Android dan PC (Windows) |
| Engine | Unity 6.3 LTS (6000.3), URP |
| Bahasa rilis pertama | Indonesia |
| Nama produk | Belum ditentukan (nama kerja: *license-simulator*) |

**Cara membaca.** Prioritas: **P0** wajib ada di rilis 1.0, **P1** menyusul setelah 1.0, **P2** ide lanjutan. Tanda **[Asumsi]** berarti keputusan sementara yang saya ambil karena belum ditentukan. Semuanya dikumpulkan di [bagian 15](#15-keputusan-yang-masih-terbuka).

---

## 1. Ringkasan

Simulator mengemudi untuk orang yang sedang belajar mobil, dengan setir kanan, lalu lintas kiri, dan jalan khas Indonesia. Pengguna memilih mobil manual atau matic, dikenalkan dulu pada fungsi setiap kontrol, lalu berlatih parkir atau jalan bebas dengan pelatih virtual yang menegur dan menjelaskan kesalahan.

Tiga hal yang menentukan berhasil tidaknya produk ini:

1. **Kopling terasa benar.** Mesin bergetar di titik gigit, mati kalau kopling dilepas terlalu cepat, dan mobil mundur di tanjakan kalau terlambat.
2. **Nyaman dengan dua jempol.** Menyetir, menginjak kopling, dan memindah gigi di layar HP harus bisa dilakukan tanpa akrobat jari.
3. **Pelatih menjelaskan sebabnya.** Bukan sekadar "Salah!", tetapi "Mesin mati karena kopling dilepas terlalu cepat. Tahan sebentar saat mobil mulai bergetar."

### Tujuan

- Pengguna baru paham fungsi kontrol mobil dan bisa menjalankan mobil manual tanpa mesin mati.
- Pengguna bisa parkir seri dan paralel dengan mengandalkan spion.
- Pengguna terbiasa membaca persimpangan, lampu merah, dan motor di sekitarnya.

### Bukan tujuan

- Bukan game balap, tanpa modifikasi mobil atau kerusakan sinematik.
- Bukan pengganti kursus mengemudi atau ujian resmi. Hal ini wajib ditulis di layar awal dan di halaman toko.
- Tidak ada multiplayer, iOS, macOS, atau VR di 1.0.

### Pengguna sasaran [Asumsi]

| Pengguna | Kebutuhan |
|---|---|
| **Pemula, 17 tahun ke atas, belum pernah menyetir** | Mengerti fungsi pedal dan gigi tanpa malu atau takut |
| **Sedang kursus atau akan ujian SIM A** | Mengulang kopling, tanjakan, dan parkir di rumah |
| **Punya SIM tetapi lama tidak menyetir, atau hanya bisa matic** | Mengembalikan kepercayaan diri, belajar manual |

---

## 2. Cakupan rilis

| Fitur | P0 (rilis 1.0) | P1 | P2 |
|---|---|---|---|
| Mobil | 1 hatchback, versi manual 5 percepatan dan matic | MPV 7 penumpang | SUV, pikap |
| Intro kontrol | Lengkap, versi manual dan matic | | |
| Pelatih | Suara dan teks Indonesia | Pilihan karakter suara | Bahasa daerah, Inggris |
| Parkir | 8 latihan | Basement dan ramp | Editor tempat parkir |
| Jalan bebas | Kota, desa, jalan raya, jalan tanah | Tol, pegunungan | Kota sungguhan |
| Persimpangan | Berlampu, tanpa lampu, bundaran | Perlintasan kereta | |
| Kamera | Dashboard, luar mobil, atas | Kap mesin, putar ulang | Mode foto |
| Kontrol Android | Miring, setir layar, atur tata letak | Gamepad Bluetooth | |
| Kontrol PC | Keyboard dan mouse, gamepad | Setir USB dan force feedback | |
| Cuaca | Siang cerah | Malam, hujan | Kabut |
| Simulasi ujian SIM A | | Ya, lihat [bagian 8](#8-simulasi-ujian-sim-a-p1) | |

Simulasi ujian SIM A tidak ada dalam permintaan awal. Saya mengusulkannya karena nama proyeknya *license-simulator* dan sebagian besar bahannya sudah tersedia dari latihan parkir.

---

## 3. Alur pengguna

```mermaid
flowchart TD
    A[Buka aplikasi] --> B[Pilih manual atau matic]
    B --> C[Pilih cara menyetir: miring atau setir layar]
    C --> D[Intro kontrol, bisa dilewati]
    D --> E[Persiapan: spion, sabuk, nyalakan mesin]
    E --> F[Latihan pertama: jalan dan berhenti di lapangan kosong]
    F --> G[Menu utama]
    G --> H[Latihan parkir]
    G --> I[Jalan bebas]
    G --> J[Ulangi intro]
    H --> K[Rapor dan saran latihan]
    I --> K
    K --> G
```

| ID | Kebutuhan | Prioritas |
|---|---|---|
| ALUR-1 | Dari pertama membuka aplikasi sampai mobil bergerak maksimal 5 menit dengan intro lengkap, dan 60 detik bila intro dilewati | P0 |
| ALUR-2 | Tidak perlu akun atau internet untuk berlatih setelah konten terunduh | P0 |
| ALUR-3 | Semua mode terbuka sejak awal. Pelatih hanya menyarankan urutan, tidak mengunci | P0 |
| ALUR-4 | Transmisi, cara menyetir, dan tingkat bantuan bisa diganti dari menu jeda | P0 |

---

## 4. Intro sebelum mengemudi

Pengguna duduk di kursi pengemudi. Pelatih mengenalkan kontrol satu per satu: bagian yang dibahas menyala, pengguna mencobanya, lalu animasi potongan menunjukkan apa yang terjadi di mesin atau roda.

| Urutan | Kontrol | Yang dijelaskan pelatih | Yang dilakukan pengguna | Manual | Matic |
|---|---|---|---|:-:|:-:|
| 1 | Setir | Mengarahkan roda depan. Pada kecepatan rendah perlu diputar lebih banyak | Putar penuh ke kiri dan kanan | ✓ | ✓ |
| 2 | Gas | Menambah tenaga mesin. Tekan perlahan | Naikkan putaran ke 2.000 rpm di posisi netral | ✓ | ✓ |
| 3 | Rem | Memperlambat dan menghentikan mobil. Injak bertahap | Tekan setengah, lalu penuh | ✓ | ✓ |
| 4 | Kopling | Memutus dan menyambung tenaga mesin ke roda. Diinjak saat memindah gigi dan sebelum berhenti | Lepas perlahan sampai menemukan **titik gigit** | ✓ | |
| 5 | Tuas gigi manual | Gigi rendah kuat tetapi lambat, gigi tinggi untuk melaju. R untuk mundur | Masukkan 1, 2, netral, R | ✓ | |
| 5 | Tuas matic | P parkir, R mundur, N netral, D jalan. Injak rem sebelum pindah dari P | P ke D, lalu ke R | | ✓ |
| 6 | Rem tangan | Menahan mobil saat parkir atau di tanjakan | Tarik dan lepas | ✓ | ✓ |
| 7 | Spion | Kiri, tengah, kanan, dan area yang tidak terlihat | Atur ketiganya | ✓ | ✓ |
| 8 | Sein, lampu, klakson, wiper | Memberi tahu pengguna jalan lain | Nyalakan sein kiri dan kanan | ✓ | ✓ |
| 9 | Panel | Speedometer, putaran mesin, lampu peringatan | Tunjuk jarum putaran mesin | ✓ | ✓ |

| ID | Kebutuhan | Prioritas |
|---|---|---|
| INTRO-1 | Setiap langkah maksimal 25 detik dan selesai karena pengguna melakukan aksi, bukan menekan "Lanjut" | P0 |
| INTRO-2 | Animasi potongan kopling menampilkan dua piringan yang mendekat, bergesekan, lalu menyatu mengikuti posisi pedal pengguna secara langsung | P0 |
| INTRO-3 | Setiap langkah dan seluruh intro bisa dilewati. Langkah tertentu bisa diputar ulang dari menu | P0 |
| INTRO-4 | Intro memakai tata letak kontrol yang dipilih pengguna, sehingga sekaligus melatih posisi jari | P0 |
| INTRO-5 | Persiapan sebelum jalan: atur spion, pasang sabuk, rem tangan aktif, gigi netral atau P, nyalakan mesin. Di sesi berikutnya bisa diringkas satu ketukan | P0 |

---

## 5. Kontrol

Ini bagian paling berisiko. Mobil manual butuh setir, tiga pedal, dan tuas gigi, sedangkan pengguna HP hanya punya dua jempol. Tata letak di bawah adalah rancangan awal yang **wajib diuji ke pengguna di Fase 0** sebelum konten dibuat.

### 5.1 Prinsip

- **Satu jempol tidak pernah harus menahan dua hal yang di dunia nyata dilakukan bersamaan.**
- Tuas gigi dipegang jempol kanan. Di mobil asli tugas ini milik tangan kiri, tetapi saat memindah gigi gas memang dilepas, jadi jempol kanan sedang bebas.
- Pedal bersifat analog. Kedalaman ditentukan jarak geser dari titik sentuh, bukan kekuatan tekan. Titik awal mengikuti jari, jadi pengguna tidak perlu melihat pedal.
- Ukuran dan jarak kontrol dihitung dalam milimeter sesuai kerapatan layar, bukan persentase layar.

### 5.2 Mode miring (Android)

HP dimiringkan seperti setir. Kopling di kiri, rem dan gas di kanan.

```
┌──────────────────────────────────────────────────────────────┐
│ [Sein ←]   [Spion kiri]  [Spion tengah]  [Spion kanan] [→ Sein]│
│                                                              │
│                     (pandangan jalan)          ┌───────────┐ │
│                                                │ 1   3   5 │ │
│                                                │ ├───┼───┤ │ │
│ ┌─────────┐                                    │ 2   4   R │ │
│ │         │                                    └───────────┘ │
│ │ KOPLING │   [Rem tangan]   [Kamera]      ┌───────┐ ┌─────┐ │
│ │         │                                │  REM  │ │ GAS │ │
│ │         │   [Tengahkan setir]            │       │ │     │ │
│ └─────────┘                                └───────┘ └─────┘ │
└──────────────────────────────────────────────────────────────┘
  jempol kiri                                      jempol kanan
```

| ID | Kebutuhan | Prioritas |
|---|---|---|
| MIRING-1 | Posisi memegang HP saat mulai menjadi posisi lurus. Tombol "Tengahkan setir" mengatur ulang kapan saja | P0 |
| MIRING-2 | Kurva tidak linear: halus di sekitar tengah, dan setir penuh tercapai pada kemiringan 50° (bisa diatur 30–70°) agar parkir tetap mungkin | P0 |
| MIRING-3 | Makin cepat mobil, makin kecil perubahan setir untuk kemiringan yang sama | P0 |
| MIRING-4 | Zona mati bawaan 1,5° dan penyaringan getaran tangan. Jeda tambahan dari penyaringan maksimal 30 ms | P0 |
| MIRING-5 | Pakai sensor gabungan. Bila giroskop tidak ada, pakai akselerometer dan beri tahu bahwa setir kurang halus | P0 |
| MIRING-6 | Rotasi layar otomatis dikunci selama mengemudi. Opsi menjaga cakrawala tetap datar | P0 |

### 5.3 Mode setir layar (Android)

Setir di kiri bawah, kopling tepat di sebelahnya, rem dan gas di kanan.

```
┌──────────────────────────────────────────────────────────────┐
│ [Sein ←]   [Spion kiri]  [Spion tengah]  [Spion kanan] [→ Sein]│
│                                                              │
│                     (pandangan jalan)          ┌───────────┐ │
│                                                │ 1   3   5 │ │
│    ╭───────╮   ┌───┐                           │ ├───┼───┤ │ │
│  ╭─┘       └─╮ │ K │                           │ 2   4   R │ │
│  │   SETIR   │ │ O │                           └───────────┘ │
│  │     ●     │ │ P │  [Rem tangan]         ┌───────┐ ┌─────┐ │
│  ╰─┐       ┌─╯ │ L │  [Kamera]             │  REM  │ │ GAS │ │
│    ╰───────╯   └───┘                       └───────┘ └─────┘ │
└──────────────────────────────────────────────────────────────┘
  jempol kiri: setir ⇄ kopling                    jempol kanan
```

Masalahnya, jempol kiri memegang setir **dan** kopling. Cara mengatasinya:

| ID | Kebutuhan | Prioritas |
|---|---|---|
| SETIR-1 | **Setir tidak langsung balik saat dilepas pada kecepatan rendah.** Di bawah 10 km/jam setir bertahan di posisinya. Di atas itu setir kembali perlahan mengikuti gaya dari roda, seperti mobil asli | P0 |
| SETIR-2 | **Kopling bisa bertahan.** Geser kopling ke samping untuk menguncinya di posisi saat itu, misalnya setengah kopling ketika parkir, lalu jempol kembali ke setir. Ketuk untuk melepas kunci | P0 |
| SETIR-3 | Setir bisa diputar lebih dari satu putaran dengan cara dilepas dan dipegang lagi. Pada kecepatan rendah, 1° geseran jari menghasilkan sekitar 3° putaran setir | P0 |
| SETIR-4 | Pilihan "genggam 4 jari": kopling pindah ke kiri atas untuk telunjuk, sehingga setir dan kopling bisa dipakai bersamaan | P0 |
| SETIR-5 | Pilihan cermin untuk pengguna kidal | P1 |

### 5.4 Memindah gigi

| ID | Kebutuhan | Prioritas |
|---|---|---|
| GIGI-1 | **Dua cara pada tuas yang sama:** ketuk langsung angkanya, atau seret kepala tuas mengikuti pola H. Tuas membesar saat disentuh | P0 |
| GIGI-2 | Tuas tertarik ke gigi terdekat (magnetis), ada getaran pendek dan bunyi saat masuk | P0 |
| GIGI-3 | Gigi masuk bila kopling diinjak minimal 80%. Kalau kurang, terdengar bunyi kasar, gigi tidak masuk, dan pelatih menjelaskan | P0 |
| GIGI-4 | R hanya bisa masuk di bawah 3 km/jam dan perlu ditahan 0,3 detik agar tidak salah pilih dari gigi 4 atau 5 | P0 |
| GIGI-5 | Gigi yang sedang aktif selalu terlihat besar di layar | P0 |
| GIGI-6 | Matic: tuas vertikal P-R-N-D-L. Pindah dari P butuh rem diinjak. P dan R ditolak saat mobil melaju | P0 |
| GIGI-7 | Alternatif tombol naik dan turun gigi | P1 |

### 5.5 Tingkat bantuan

| Tingkat | Kopling | Mesin mati | Cocok untuk |
|---|---|---|---|
| **Santai** | Otomatis, pengguna hanya memilih gigi | Tidak | Mengenal jalan dan setir dulu |
| **Belajar** (bawaan) | Diinjak sendiri. Titik gigit ditandai di pedal dan rentangnya lebih lebar | Ya, dengan toleransi | Sebagian besar pengguna |
| **Nyata** | Diinjak sendiri tanpa penanda | Ya, sesuai fisika | Persiapan ujian dan pengguna setir USB |

Bantuan hanya mengubah masukan pengguna dan rentang toleransi. Model fisika mobilnya tetap sama di semua tingkat, supaya kebiasaan yang terbentuk tidak salah.

### 5.6 PC

| Aksi | Keyboard | Gamepad | Setir USB (P1) |
|---|---|---|---|
| Setir | A / D, atau gerakan mouse | Stik kiri | Setir |
| Gas / rem | W / S | RT / LT | Pedal |
| Kopling | Shift kiri | LB (analog bila dipetakan ke stik) | Pedal kopling |
| Gigi | 1–5, R, N atau pola H dengan mouse | Tahan A lalu arahkan stik kanan | Tuas H atau paddle |
| Rem tangan | Spasi | B | Tombol |
| Sein | Q / E | D-pad kiri / kanan | Tombol |
| Nyalakan mesin | I | Y tahan | Tombol |
| Lihat kiri / kanan / belakang | Tombol panah | Stik kanan | Tombol |
| Kamera | C | Tombol View | Tombol |

- **PC-1 (P0):** Tombol keyboard tidak analog, jadi pedal bergerak bertahap: gas dan rem penuh dalam 0,6 detik, dan kopling kembali dalam 1,2 detik. Kecepatannya bisa diatur.
- **PC-2 (P0):** Semua tombol bisa dipetakan ulang.
- **PC-3 (P1):** Force feedback untuk setir populer, misalnya Logitech G29 dan G923. Input System Unity tidak menyediakannya langsung, sehingga butuh SDK pabrikan atau plugin.

### 5.7 Kenyamanan

| ID | Kebutuhan | Prioritas |
|---|---|---|
| NYAMAN-1 | Editor tata letak: geser, ubah ukuran, dan atur transparansi tiap kontrol. Simpan sampai 3 tata letak | P0 |
| NYAMAN-2 | Area sentuh pedal minimal 14 × 20 mm, tombol minimal 9 × 9 mm, dan tidak berada di area kamera depan atau navigasi gestur | P0 |
| NYAMAN-3 | Bisa memakai minimal 4 sentuhan bersamaan tanpa ada yang terputus | P0 |
| NYAMAN-4 | Waktu dari sentuhan sampai respons di layar maksimal 100 ms pada perangkat acuan | P0 |
| NYAMAN-5 | Getaran untuk titik gigit, gigi masuk, dan mesin hampir mati. Bisa dimatikan | P0 |

---

## 6. Kamera dan dashboard

| ID | Kebutuhan | Prioritas |
|---|---|---|
| KAMERA-1 | **Dashboard (bawaan):** dari mata pengemudi di kursi kanan, dengan setir, tuas, dan panel yang ikut bergerak | P0 |
| KAMERA-2 | **Luar mobil:** dari belakang, bisa diputar dengan jari atau mouse | P0 |
| KAMERA-3 | **Atas:** untuk latihan parkir, menampilkan jalur roda dan jarak ke rintangan. Tidak tersedia di simulasi ujian | P0 |
| KAMERA-4 | Tiga spion berfungsi sungguhan di mode dashboard. Ketuk spion untuk memperbesar | P0 |
| KAMERA-5 | Geser area tengah layar untuk menoleh. Lepas untuk kembali ke depan | P0 |
| KAMERA-6 | Lebar pandang bisa diatur 50–90°. Goyangan kepala bisa dimatikan untuk mencegah mual | P0 |
| PANEL-1 | Panel hidup: kecepatan, putaran mesin, bensin, suhu, sein, sabuk, rem tangan, dan lampu mesin | P0 |
| PANEL-2 | Karena panel sulit dibaca di layar kecil, kecepatan, gigi, dan putaran mesin juga tampil sebagai angka di layar. Bisa dimatikan | P0 |

---

## 7. Materi latihan

### 7.1 Dasar (P0)

Berlangsung di lapangan kosong, sebagai jembatan dari intro ke latihan lain.

1. Jalan dan berhenti halus.
2. Titik gigit: jalan pelan hanya dengan kopling (manual).
3. Pindah gigi 1-2-3 dan turun lagi (manual).
4. Belok dan mundur lurus.
5. Berhenti dan jalan lagi di tanjakan.

### 7.2 Latihan parkir (P0)

| No | Latihan | Kesulitan |
|---|---|---|
| 1 | Maju ke petak tegak lurus | Mudah |
| 2 | Mundur ke petak tegak lurus (parkir seri) | Mudah |
| 3 | Parkir serong | Mudah |
| 4 | Parkir paralel dengan ruang longgar | Sedang |
| 5 | Mundur di antara dua mobil | Sedang |
| 6 | Parkir paralel dengan ruang 1,5 × panjang mobil | Sulit |
| 7 | Garasi rumah di gang sempit | Sulit |
| 8 | Parkir di tanjakan | Sulit |

| ID | Kebutuhan | Prioritas |
|---|---|---|
| PARKIR-1 | Setiap latihan punya tiga tahap: **contoh** (pelatih memperagakan), **dipandu** (jalur dan titik putar setir ditampilkan), **mandiri** (tanpa bantuan) | P0 |
| PARKIR-2 | Penilaian memakai posisi akhir terhadap garis, kemiringan mobil, jumlah maju-mundur, sentuhan, dan pemakaian spion | P0 |
| PARKIR-3 | Lulus bila keempat roda di dalam petak, kemiringan maksimal 5°, dan tidak menyentuh rintangan | P0 |
| PARKIR-4 | Ulang dari titik awal tanpa layar pemuatan, maksimal 1 detik | P0 |
| PARKIR-5 | Rapor menampilkan jejak mobil dari atas dan titik terjadinya kesalahan | P0 |

### 7.3 Jalan bebas (P0)

Satu peta bersambung sekitar 2 × 2 km. Pengguna bisa memilih titik mulai di zona mana pun.

| Zona | Isi | Yang dilatih |
|---|---|---|
| **Perkotaan** | Jalan 2–4 lajur, lampu merah, zebra cross, angkot berhenti mendadak, motor menyelip | Jaga jarak, pindah lajur, macet dan setengah kopling |
| **Desa** | Jalan sempit tanpa marka, warung, pejalan kaki, ayam, simpang tanpa lampu | Berpapasan, mengalah, kecepatan rendah |
| **Jalan raya** | Dua arah antarkota, truk, tikungan, tanjakan | Gigi tinggi, menyalip aman, jaga kecepatan |
| **Jalan tanah** | Berlubang, bergelombang, berkerikil, bagian licin | Traksi, kecepatan, pilih jalur |

**Persimpangan:** simpang empat dan simpang tiga berlampu, simpang tanpa lampu, dan satu bundaran.

| ID | Kebutuhan | Prioritas |
|---|---|---|
| JALAN-1 | Dua pilihan: **bebas** tanpa tujuan, atau **rute** dengan petunjuk suara 10–15 menit | P0 |
| JALAN-2 | Kepadatan lalu lintas bisa dipilih: sepi, normal, ramai | P0 |
| JALAN-3 | Lampu merah punya siklus merah, hijau, kuning, dan sebagian dengan hitung mundur | P0 |
| JALAN-4 | Kendaraan lain mematuhi lampu, mengalah, mengerem bila terhalang, dan tidak muncul atau hilang dalam pandangan pengguna | P0 |
| JALAN-5 | Minimal 40% lalu lintas di kota berupa motor, dengan perilaku menyelip di sisi kiri dan kanan | P0 |
| JALAN-6 | Pejalan kaki menyeberang di zebra cross dan sesekali di luar zebra cross | P0 |
| JALAN-7 | Tabrakan menghentikan latihan dengan tenang: layar meredup, pelatih menjelaskan sebabnya, lalu ulang dari 10 detik sebelumnya. Tanpa darah atau korban | P0 |

### 7.4 Aturan lalu lintas yang dinilai

| Aturan | Dasar | Penilaian |
|---|---|---|
| Batas kecepatan: permukiman 30, perkotaan 50, antarkota 80 km/jam | PP 79/2013 Pasal 23 ayat (4) | Ditegur bila lebih dari 5 km/jam selama 3 detik |
| Belok kiri di simpang berlampu **tidak boleh langsung**, kecuali ada rambu atau lampu yang mengizinkan | UU 22/2009 Pasal 112 ayat (3) | Pelanggaran berat |
| Memberi isyarat sebelum berbelok atau berbalik arah | UU 22/2009 Pasal 112 ayat (1) | Sein minimal 3 detik sebelum belok (angka desain, bukan dari undang-undang) |
| Hak utama di simpang tanpa lampu dan di bundaran | UU 22/2009 Pasal 113 | Pelanggaran berat bila memaksa kendaraan lain mengerem |
| Sabuk pengaman untuk pengemudi | UU 22/2009 Pasal 106 ayat (6) | Diingatkan sebelum jalan |
| Berhenti di belakang garis saat merah | Rambu dan marka | Pelanggaran berat bila menerobos |

Undang-undang ini pernah diubah. Naskah terbaru perlu diperiksa ahli lalu lintas sebelum teks pelatih direkam.

---

## 8. Simulasi ujian SIM A (P1)

Materi yang diberitakan pada Juni 2026, merujuk Perpol 5/2021 dan video NTMC Korlantas:

- Berhenti dan jalan lagi di tanjakan tanpa mundur.
- Parkir seri dengan satu kali mundur, dan parkir paralel dengan dua kali mundur, tanpa menyentuh patok.
- Mundur lurus sejauh 50 meter.

Sumber lama tahun 2022 (Perkap 9/2012) juga memuat slalom 9 patok, jalur sempit 50 meter, dan tanjakan 15°. Aturan kelulusannya pun berbeda. Karena itu:

- **UJIAN-1:** Materi, ukuran lintasan, dan aturan lulus disimpan sebagai data yang bisa diperbarui tanpa merilis ulang aplikasi.
- **UJIAN-2:** Ukuran resmi dikonfirmasi ke Satpas atau aplikasi Digital Korlantas sebelum fitur ini dirilis.
- **UJIAN-3:** Tidak memakai logo Polri atau Korlantas, dan jelas ditulis sebagai simulasi tidak resmi.

---

## 9. Pelatih virtual

Pelatih duduk di kursi kiri dan berbicara dengan bahasa sehari-hari yang sabar. Sistemnya berbasis aturan dan rekaman suara, bukan AI generatif, supaya jawabannya konsisten, cepat, dan jalan tanpa internet.

| ID | Kebutuhan | Prioritas |
|---|---|---|
| PELATIH-1 | Setiap teguran memuat **apa yang terjadi, sebabnya, dan cara memperbaikinya** | P0 |
| PELATIH-2 | Tiga tingkat prioritas: bahaya (memotong ucapan lain), koreksi, dan pujian atau tips | P0 |
| PELATIH-3 | Peringatan bahaya terdengar maksimal 300 ms setelah kondisi terdeteksi | P0 |
| PELATIH-4 | Pesan yang sama tidak diulang dalam 20 detik, dan punya minimal 3 variasi kalimat | P0 |
| PELATIH-5 | Setelah kesalahan yang sama terjadi 3 kali, pelatih menawarkan latihan khusus | P0 |
| PELATIH-6 | Semua ucapan punya teks di layar | P0 |
| PELATIH-7 | Tingkat cerewet bisa dipilih: lengkap, seperlunya, hanya bahaya | P0 |
| PELATIH-8 | Rapor akhir berisi 1 hal yang sudah bagus, maksimal 3 hal yang perlu diperbaiki, dan 1 saran latihan berikutnya | P0 |

Contoh aturan:

| Yang terdeteksi | Ucapan pelatih |
|---|---|
| Mesin mati, kopling lepas dalam kurang dari 0,5 detik | "Mesinnya mati karena koplingnya dilepas terlalu cepat. Injak lagi, lalu lepas pelan sampai mobil terasa bergetar." |
| Mesin mati, gigi 3 dari posisi diam | "Kita masih di gigi tiga. Untuk mulai jalan, pakai gigi satu." |
| Mesin mati saat mengerem | "Sebelum mobil berhenti, injak kopling supaya mesin tidak ikut mati." |
| Mundur lebih dari 30 cm di tanjakan | "Mobilnya mundur. Tarik rem tangan dulu, cari titik gigit, baru lepas rem tangannya." |
| Putaran mesin di atas 3.500 rpm selama 3 detik | "Mesinnya sudah meraung. Naikkan ke gigi berikutnya." |
| Rem tangan masih aktif saat jalan | "Terasa berat? Rem tangannya belum dilepas." |
| Belok tanpa sein | "Tadi belum pakai sein. Nyalakan sebelum belok supaya motor di belakang tahu." |

---

## 10. Fisika kendaraan

### 10.1 Yang disimulasikan

| Bagian | Model | Prioritas |
|---|---|---|
| Mesin | Kurva torsi, inersia, gesekan dalam, pengatur putaran langsam, batas putaran, mati mesin, rem mesin | P0 |
| Kopling | Gesekan piringan. Torsi yang diteruskan bergantung pada posisi pedal, dengan slip dan titik gigit | P0 |
| Girboks manual | 5 maju dan 1 mundur, rasio tiap gigi, penolakan bila kopling kurang | P0 |
| Matic | Konverter torsi, perpindahan gigi otomatis, dan merayap saat rem dilepas | P0 |
| Diferensial | Terbuka, penggerak roda depan | P0 |
| Ban | Kurva slip memanjang dan menyamping, bergantung pada beban dan permukaan | P0 |
| Suspensi | Pegas, peredam, dan batang penstabil. Bodi mengangguk saat mengerem dan miring saat menikung | P0 |
| Rem | Pembagian depan-belakang, ABS, rem tangan di roda belakang | P0 |
| Setir | Geometri Ackermann, gaya balik setir, power steering | P0 |
| Hambatan | Udara, gelinding, dan kemiringan jalan | P0 |
| Permukaan | Gesekan dan kekasaran berbeda untuk aspal, beton, kerikil, tanah, dan lumpur | P0 |
| Kondisi basah | Gesekan aspal turun, genangan | P1 |

### 10.2 Nilai awal mobil acuan

Nilai wajar untuk hatchback 1.200 cc dan **bukan data merek tertentu**. Nilai ini akan disetel lewat uji di bawah.

| Parameter | Nilai awal |
|---|---|
| Massa dengan pengemudi | 1.000 kg, 60% di depan |
| Jarak sumbu roda | 2,45 m |
| Torsi maksimum | 113 Nm pada 4.200 rpm |
| Tenaga maksimum | 65 kW pada 6.000 rpm |
| Putaran langsam / mati mesin | 800 rpm / di bawah sekitar 450 rpm |
| Rasio gigi 1–5, R | 3,50 / 1,90 / 1,30 / 0,97 / 0,78, R 3,40 |
| Rasio akhir | 4,10 |
| Radius roda | 0,29 m |
| Setir mentok ke mentok | 3 putaran (±540°) |
| Radius putar | 4,7 m |
| Koefisien gesek | Aspal kering 0,90; aspal basah 0,60; tanah padat 0,60; kerikil 0,55; lumpur 0,30 |

### 10.3 Uji kelulusan fisika

Semua dijalankan otomatis di tingkat **Nyata** setiap ada perubahan pada mobil.

| ID | Skenario | Hasil yang diharapkan |
|---|---|---|
| FIS-1 | Gigi 1, tanpa gas, kopling dilepas penuh dalam kurang dari 0,3 detik | Mesin mati |
| FIS-2 | Gigi 1, tanpa gas, kopling dilepas selama 3 detik di jalan datar | Mobil jalan, stabil di 5–7 km/jam |
| FIS-3 | Gigi 3 dari diam, tanpa gas, kopling dilepas selama 1 detik | Mesin mati |
| FIS-4 | Mengerem sampai berhenti di gigi 2 tanpa kopling | Mesin mati |
| FIS-5 | Netral di tanjakan 15° tanpa rem | Mobil mundur |
| FIS-6 | Titik gigit dan gas 2.000 rpm di tanjakan 15°, rem tangan dilepas | Mobil naik tanpa mundur |
| FIS-7 | Matic, posisi D, rem dilepas di jalan datar | Merayap, stabil di 5–8 km/jam |
| FIS-8 | Rem penuh dari 50 km/jam di aspal kering | Berhenti dalam 10–14 m |
| FIS-9 | Rem penuh dari 50 km/jam di jalan tanah | Lebih jauh minimal 30% dari FIS-8 |
| FIS-10 | 0–100 km/jam, manual | 11–15 detik |
| FIS-11 | Gigi 5 pada 100 km/jam | 2.800–3.100 rpm |
| FIS-12 | Diparkir di tanjakan 15° dengan rem tangan selama 60 detik | Bergeser kurang dari 1 cm |
| FIS-13 | Semua skenario di atas pada 30, 60, dan 120 fps | Selisih hasil maksimal 3% |

Selain uji angka, minimal 3 instruktur atau pengemudi berpengalaman menilai rasa kopling, rem, dan setir. Target rata-rata 4 dari 5.

### 10.4 Pilihan teknologi fisika

`WheelCollider` bawaan Unity hanya mencakup roda dan suspensi. Mesin, kopling, girboks, dan konverter torsi harus dibuat sendiri atau dibeli.

| | Vehicle Physics Pro | NWH Vehicle Physics 2 | Buat sendiri |
|---|---|---|---|
| Mesin bisa mati | Ya | Ya | Dibuat |
| Kopling piringan analog | Ya, model khusus | Ya, berdasarkan kapasitas torsi | Dibuat |
| Konverter torsi matic | Ya | Tidak ada di v14 | Dibuat |
| Kode sumber | Dipastikan hanya di Enterprise | Lengkap | Milik sendiri |
| Biaya saat dicek | €590 + €190 per tahun | $60, sedang diskon $30 | Waktu tim |

**Rekomendasi: uji Vehicle Physics Pro lebih dulu.** Paket ini satu-satunya dari keduanya yang menyediakan konverter torsi, bagian yang membuat matic merayap secara alami. NWH menjadi cadangan bila kode sumber diperlukan atau performanya lebih baik di Android. Edisi gratis Vehicle Physics Pro hanya untuk desktop dan satu kendaraan, jadi uji di Android butuh lisensi berbayar.

Apa pun pilihannya, kode lain hanya boleh mengakses mobil lewat antarmuka sendiri (`IVehicle`), sehingga paketnya bisa diganti tanpa membongkar pelatih, UI, dan latihan.

---

## 11. Grafis dan suara

- **Gaya visual:** realistis, dengan prioritas pada kabin, jalan, rambu, marka, dan kendaraan. Bangunan jauh boleh sederhana.
- **Kekhasan Indonesia:** setir kanan, jalur kiri, rambu dan marka sesuai standar, warung, gapura, tiang listrik, angkot, gerobak, dan motor.
- **Aset pihak ketiga:** model, tekstur, dan langit siap pakai boleh digunakan, termasuk model yang dibuat berdasarkan mobil sungguhan, asalkan lisensinya mengizinkan pemakaian komersial di dalam aplikasi. Setiap aset dicatat di daftar lisensi beserta pembuat, sumber, dan jenis lisensinya. Aset tanpa lisensi yang jelas tidak dipakai.
- **Merek:** nama dan logo asli boleh tampil hanya bila lisensi atau izin pemegang mereknya mencakup hal itu. Lisensi model 3D biasanya tidak mencakup hak merek dan desain, jadi secara bawaan logo dihapus. Nama toko dan papan iklan tetap fiktif.
- **Suara (P0):** mesin berlapis sesuai putaran dan beban, bunyi gigi kasar, ban per permukaan, angin, sein, klakson, dan suasana tiap zona. Suara mesin sangat penting karena menjadi petunjuk utama untuk menemukan titik gigit.
- **Getaran mobil (P0):** setir dan kabin bergetar halus saat titik gigit dan sebelum mesin mati.

---

## 12. Kebutuhan teknis

### 12.1 Target perangkat dan performa

| | Android minimum | Android acuan | PC minimum | PC acuan |
|---|---|---|---|---|
| Sistem | Android 10 (API 29) | Android 13 ke atas | Windows 10 64-bit | Windows 11 |
| Memori | 4 GB | 8 GB | 8 GB | 16 GB |
| Kelas grafis | Adreno 610 atau setara | Adreno 7xx seri menengah | GTX 1050 atau setara | RTX 3060 atau setara |
| Target fps | 30 stabil | 60 | 60 pada 1080p | 60 ke atas pada 1440p |
| Kendaraan lalu lintas aktif | 12 | 20 | 30 | 40 |
| Spion | Bergantian, resolusi rendah | Bergantian | Penuh | Penuh |

| ID | Kebutuhan | Prioritas |
|---|---|---|
| TEK-1 | 95% frame memenuhi target fps selama 20 menit di zona kota, termasuk setelah HP panas | P0 |
| TEK-2 | Memori aplikasi maksimal 1,5 GB di Android minimum | P0 |
| TEK-3 | Unduhan awal Android maksimal 200 MB, total terpasang maksimal 1,5 GB. Zona lain diunduh lewat Play Asset Delivery | P0 |
| TEK-4 | Masuk latihan maksimal 15 detik di Android minimum dan 6 detik di PC acuan | P0 |
| TEK-5 | Sesi bebas crash minimal 99,5% dan ANR di bawah 0,47% | P0 |
| TEK-6 | Kualitas otomatis mengikuti perangkat dan turun bertahap saat suhu naik | P0 |
| TEK-7 | Panggilan masuk atau pindah aplikasi langsung menjeda latihan tanpa kehilangan kemajuan | P0 |

### 12.2 Syarat Google Play

- Target SDK **API 36 (Android 16)**, berlaku untuk aplikasi baru sejak 31 Agustus 2026.
- Build IL2CPP ARM64. Semua plugin native wajib mendukung **halaman memori 16 KB**. Ada laporan komunitas tentang penolakan pada 6000.3.0f1, jadi pakai patch 6000.3 terbaru dan periksa AAB sejak build pertama.
- Batas unduhan modul dasar tercatat berbeda di sumber yang saya periksa (200 MB dan 500 MB). Target 200 MB di TEK-3 aman untuk keduanya.
- Formulir Keamanan Data, rating konten, dan kebijakan privasi disiapkan sebelum pengujian tertutup.

### 12.3 Arsitektur

Satu proyek Unity untuk kedua platform. Perbedaan platform dibatasi pada masukan, kualitas grafis, dan layanan toko.

| Modul | Tanggung jawab | Catatan |
|---|---|---|
| `Vehicle` | Fisika mobil di balik `IVehicle` | Tidak tahu soal UI atau latihan |
| `Input` | Mengubah sentuhan, sensor, keyboard, dan gamepad menjadi satu `DriverInput` | Unity Input System |
| `Assist` | Tingkat Santai, Belajar, Nyata | Berada di antara `Input` dan `Vehicle` |
| `World` | Peta, permukaan, lampu lalu lintas, pemuatan zona | Addressables |
| `Traffic` | Kendaraan, motor, dan pejalan kaki | Fisika ringan, bukan simulasi penuh |
| `Lessons` | Tahap latihan, syarat lulus, penilaian | Data dalam ScriptableObject |
| `Instructor` | Aturan deteksi, antrean ucapan, rapor | Membaca kejadian, tidak mengubah mobil |
| `Telemetry` | Rekaman posisi dan masukan 60 detik terakhir | Dipakai rapor dan ulang dari 10 detik |
| `Platform` | Penyimpanan, analitik, laporan crash, toko | Satu antarmuka, implementasi per platform |

- **Langkah fisika:** tetap dan terpisah dari fps. Target awal 100 Hz di PC, dan 50 Hz dengan sublangkah untuk mesin dan kopling di Android.
- **Asal koordinat:** peta 2 × 2 km masih aman tanpa pergeseran titik asal.
- **Penyimpanan:** lokal, berversi, dan tahan gagal tulis. Sinkronisasi awan masuk P1.

### 12.4 Data dan privasi

- Tidak ada akun, lokasi, kontak, mikrofon, atau kamera di 1.0.
- Analitik bersifat anonim, meminta persetujuan, dan bisa dimatikan.
- Data gerak HP diolah di perangkat dan tidak dikirim.
- Kepatuhan pada UU 27/2022 tentang Pelindungan Data Pribadi ditinjau sebelum rilis.

### 12.5 Aksesibilitas

- Ukuran teks tiga tingkat dan kontras minimal 4,5:1.
- Informasi tidak hanya dibedakan dengan warna, termasuk penanda jalur parkir.
- Mode sepenuhnya tanpa gerakan HP, dan volume terpisah untuk pelatih, mesin, dan suasana.

### 12.6 Pengujian

- Uji otomatis: fisika (bagian 10.3), aturan pelatih, dan penilaian latihan pada setiap perubahan kode.
- Uji performa otomatis mingguan di minimal 5 HP Android dari kelas dan chipset berbeda.
- Build Android dan Windows otomatis dari CI, dengan jalur internal, uji tertutup, dan produksi. Rilis produksi bertahap 5%, 20%, 50%, 100%.

---

## 13. Ukuran keberhasilan

Target berikut hipotesis awal dan disesuaikan setelah uji tertutup.

| Ukuran | Target |
|---|---|
| Menyelesaikan intro | 75% pengguna baru |
| Menjalankan mobil manual tanpa mesin mati dalam 5 percobaan | 70% pengguna setelah latihan titik gigit |
| Penurunan mesin mati per 10 menit, sesi 1 ke sesi 5 | 50% |
| Lulus parkir seri tahap mandiri | 50% pengguna yang mencoba |
| Kembali pada hari ke-7 | 15% |
| Nilai kenyamanan kontrol dalam survei | 4 dari 5 |
| Rating toko | 4,3 |

---

## 14. Tahapan dan risiko

### 14.1 Tahapan

Tanggal belum dicantumkan karena bergantung pada jumlah orang dan anggaran aset. Fase baru dimulai setelah syarat fase sebelumnya terpenuhi.

| Fase | Hasil | Syarat lanjut |
|---|---|---|
| **0. Prototipe rasa** | Lapangan kosong, 1 mobil manual dan matic, mode miring dan setir layar | FIS-1 sampai FIS-7 lulus. Dari 8 pemula, minimal 6 bisa jalan dan pindah ke gigi 2 dalam 10 menit di tiap mode. Paket fisika dipilih |
| **1. Potongan vertikal** | Intro lengkap, 1 latihan parkir, 1 simpang berlampu, pelatih, kualitas visual akhir | 30 fps di Android minimum. Uji fisika lain lulus |
| **2. Alfa** | 8 latihan parkir, 4 zona, lalu lintas | Semua P0 bisa dimainkan dari awal sampai akhir |
| **3. Beta tertutup** | Penyetelan, performa, uji banyak perangkat | TEK-1 sampai TEK-7 terpenuhi, tidak ada bug kritis |
| **4. Rilis 1.0** | Google Play dan PC | Rilis bertahap tanpa kenaikan crash |
| **5. P1** | Ujian SIM A, setir USB, malam dan hujan, MPV | |

### 14.2 Risiko

| Risiko | Dampak | Penanganan |
|---|---|---|
| Kontrol manual tetap terasa rumit di HP | Pengguna berhenti di menit pertama | Uji di Fase 0 sebelum membuat konten. Siapkan tingkat Santai |
| Spion dan lalu lintas terlalu berat untuk HP murah | Patah-patah | Batas per kelas perangkat, spion bergantian, ukur sejak Fase 1 |
| Peta kota memakan waktu dan biaya terbesar | Rilis mundur | Pakai aset modular. Bila perlu, kecilkan peta, bukan kualitas kopling |
| Paket fisika tidak cocok atau berhenti dirawat | Tulis ulang | Batasi lewat `IVehicle` |
| Kebiasaan salah terbawa ke mobil asli | Keselamatan dan reputasi | Tinjauan instruktur berpengalaman, dan peringatan bahwa ini bukan pengganti kursus |
| Aturan lalu lintas atau ujian berubah | Materi keliru | Simpan sebagai data dan tinjau tiap 6 bulan |
| Desain bodi mobil asli dipersoalkan pemegang hak | Aset harus diganti atau rilis tertunda | Hapus logo, minta pendapat hukum sebelum rilis komersial, dan simpan mobil sebagai aset yang mudah diganti |
| Pengguna mual | Berhenti memakai | Cakrawala datar, lebar pandang, goyangan bisa dimatikan |

---

## 15. Keputusan yang masih terbuka

| No | Pertanyaan | Asumsi sementara | Dibutuhkan sebelum |
|---|---|---|---|
| 1 | Berapa orang di tim dan berapa anggaran aset? | Belum ada, jadi jadwal tidak dibuat | Fase 0 |
| 2 | Bagaimana cara menghasilkan uang: gratis dengan iklan, sekali beli, atau dijual ke tempat kursus? | Tidak ada iklan saat mengemudi, model belum dipilih | Fase 1 |
| 3 | PC didistribusikan lewat Steam, situs sendiri, atau keduanya? | Steam | Fase 2 |
| 4 | Apakah sasaran utamanya pemula umum atau peserta ujian SIM? | Pemula umum | Fase 1 |
| 5 | Apakah simulasi ujian SIM A perlu masuk 1.0? | P1 | Fase 1 |
| 6 | Suara pelatih direkam aktor atau suara sintetis berlisensi? | Sintetis untuk prototipe, aktor untuk rilis | Fase 1 |
| 7 | Siapa instruktur mengemudi yang meninjau materi? | Belum ada | Fase 1 |

---

## Keputusan final

- Mobil tidak boleh terlihat berserpihan, bergerigi, atau tembus pandang dari sudut mana pun, di dalam maupun di luar. Setelah model mobil berubah, jalankan `PhotoBooth.Sweep` (hasil di `Logs/Sapu`; warna magenta di dalam kabin yang bukan lewat jendela berarti ada lubang), lalu lihat juga di emulator.

## 16. Sumber

Diperiksa 25 Desember 2026.

- Ujian praktik SIM A: [detikOto, 29 Juni 2026](https://oto.detik.com/mobil/d-8551619/rahasia-lulus-ujian-praktik-sim-a) dan [detikOto, 29 Oktober 2022](https://oto.detik.com/mobil/d-6375684/simak-materi-ujian-praktik-sim-a-latihan-dulu-biar-enggak-ngulang). Keduanya berita, bukan naskah peraturan.
- Batas kecepatan: [PP 79/2013, JDIH Kemenkeu](https://jdih.kemenkeu.go.id/fullText/2013/79TAHUN2013PP.htm)
- Persimpangan dan sabuk: [UU 22/2009, Wikisource](https://id.wikisource.org/wiki/Undang-Undang_Republik_Indonesia_Nomor_22_Tahun_2009). Bukan salinan resmi.
- Android di Unity 6.3: [Dokumentasi Unity](https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/android/introducing/requirements-and-compatibility) dan [laporan 16 KB di forum](https://discussions.unity.com/t/unity-6000-3-0f1-google-play-rejects-aab-due-to-16-kb-memory-page-size-agp-8-5-already-in-use/1707589)
- Google Play: [target API](https://support.google.com/googleplay/android-developer/answer/11926878?hl=en) dan [batas ukuran](https://support.google.com/googleplay/android-developer/answer/9859372?hl=en)
- Paket fisika: [Vehicle Physics Pro, lisensi](https://vehiclephysics.com/about/licensing/), [kopling](https://vehiclephysics.com/blocks/clutch/), [NWH Vehicle Physics 2](https://assetstore.unity.com/packages/tools/physics/nwh-vehicle-physics-2-166252), dan [manualnya](https://nwhcoding.com/VehiclePhysics/manual/VehicleController.html)
- Angka mobil acuan, koefisien gesek, ukuran kontrol, dan target performa adalah nilai desain awal, bukan kutipan sumber.
