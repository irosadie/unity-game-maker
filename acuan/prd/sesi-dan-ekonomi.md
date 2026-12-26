# PRD: NARIK, Simulator Ojek Online

| | |
|---|---|
| Versi | 1.1, vertical slice sudah dibuat |
| Tanggal | 26 Desember 2026 |
| Platform | Android dulu. iOS dipertimbangkan setelah rilis stabil |
| Engine | Unity 6.3 LTS (`6000.3.30f1`, sudah terpasang), URP, C# |
| Durasi sekali main | 3 sampai 7 menit, target rata-rata 5 sampai 5,5 menit |
| Nama | "NARIK" masih nama kerja, belum dicek mereknya |

## 1. Ringkasan

NARIK adalah game simulasi 3D tentang satu hari kerja driver ojek online. Satu sesi adalah satu **shift**: ambil 2 sampai 3 order, hadapi satu masalah besar di jalan, lalu pulang membawa uang. Uangnya dipakai untuk bensin, servis, upgrade motor, dan cicilan. Ceritanya tamat di hari ke-30.

**Janji ke pemain:** lima menit yang terasa seperti narik beneran. Macet, hujan badai, ban bocor, dan pelanggan aneh, tapi selalu ada keputusan yang bisa kamu ambil.

### Keputusan utama di PRD ini

| Keputusan | Pilihan | Alasan |
|---|---|---|
| Panjang sesi | Order berhenti ditawarkan di detik 225, sesi mustahil lewat 7 menit | Diuji lewat simulasi, lihat bab 5 |
| Insiden | Maksimal 1 besar dan 2 kecil per shift | Realistis tanpa terasa menghukum |
| Bensin dan kondisi motor | Terbawa antar-shift | Membuat servis dan isi bensin jadi keputusan, bukan gangguan acak |
| Jalan | Berbasis spline, bukan grid | Tikungan dan perbukitan adalah permintaan utama |
| MVP | 3 peta yang matang, bukan 6 peta setengah jadi | Kualitas peta adalah pembeda utama |
| Koneksi | Bisa dimainkan offline penuh | Cocok untuk dimainkan di jalan, hemat kuota |
| Monetisasi | Iklan berhadiah yang dipilih pemain. Tanpa iklan paksa | Sesi pendek rusak kalau dipotong iklan |

### Status per 26 Desember 2026

| Bagian | Status |
|---|---|
| Peta 2, Perbukitan | Bisa dimainkan penuh: 31 ruas, 8,58 km, tanjakan maks. 17%. Untuk sementara terbuka sejak hari 1 |
| Peta 1 dan Peta 3 | Belum dibuat |
| Kamera drone dan mata driver | Selesai, bisa diganti kapan saja saat jalan |
| Alur daftar, markas, shift, rekap, cicilan | Selesai dan sudah diuji. Layar tamat hari ke-30 sudah ada, belum dimainkan sampai sana |
| Order makanan, penumpang, paket | Selesai |
| Badai, banjir, longsor, pohon tumbang, kecelakaan | Selesai |
| Bensin habis, ban bocor, mogok, servis | Selesai. Ban bocor maksimal sekali per shift |
| Jarak ke penjual bensin | Terjauh 338 m. Target 200 m belum tercapai |
| Iklan, analitik, dan rilis toko | Belum dibuat |
| Pengujian di HP asli | Belum. Baru emulator Android 14 dan build Mac |

## 2. Peluang dan pesaing

Pasarnya terbukti ada. **Ojol The Game** (CodeXplore) dilaporkan diunduh 5 sampai 10 juta kali, dan sumbernya berbeda-beda soal angka pastinya. Fitur yang tercantum di App Store: ambil order, upgrade motor dan HP, rating pelanggan, leaderboard mingguan, dan Squad. Ada iklan dan pembelian dalam aplikasi. Ada juga **Ojol Life** dari Maleo.

Celah yang kita ambil adalah hipotesis dan perlu divalidasi dengan memainkan kedua game itu serta membaca ulasan Play Store-nya:

1. **Medan yang berpengaruh.** Tanjakan, turunan, dan tikungan mengubah cara berkendara.
2. **Cuaca dan kerusakan sebagai mekanik.** Badai, banjir, bocor, dan mogok punya tanda peringatan, pilihan, dan akibat.
3. **Sesi yang selesai.** Tiap shift punya awal, puncak, dan akhir di bawah 7 menit.
4. **Cerita yang tamat.** Ada tujuan 30 hari, bukan hanya mengumpulkan koin tanpa ujung.

## 3. Pemain sasaran

| Persona | Situasi main | Yang dicari |
|---|---|---|
| **Dimas, 19**, mahasiswa | HP Rp2 jutaan, main di sela kelas | Tantangan cepat, motor keren, lucu-lucuan |
| **Rina, 27**, karyawan | Main di kereta, satu sesi per perjalanan | Cepat mulai, bisa ditinggal, tidak butuh internet |
| **Pak Joko, 38**, driver ojol | Main sambil menunggu order | Detail yang benar: titik jemput meleset, kang parkir, kembalian |

Usia sasaran **13 tahun ke atas**. Game ini tidak diarahkan ke anak-anak.

## 4. Pilar desain

Setiap fitur harus mendukung minimal satu pilar. Kalau tidak, fitur itu dicoret.

1. **Masuk akal.** Masalah di game terasa pernah terjadi di jalan.
2. **Selalu ada pilihan.** Setiap insiden punya minimal dua jalan keluar dengan harga berbeda.
3. **Enak dikendarai.** Motor harus menyenangkan bahkan tanpa order.
4. **Hormat ke waktu pemain.** Cepat mulai, cepat selesai, aman kalau terputus.

**Tidak dibuat:** multiplayer, kota terbuka raksasa, darah atau cedera grafis, hadiah uang nyata, judi atau gacha, merek ojol asli, dan replika peta kota yang presisi.

## 5. Struktur sesi 3 sampai 7 menit

| Tahap | Waktu | Isi |
|---|---|---|
| Muat peta | maks. 8 dtk | Tips dan ramalan cuaca |
| Briefing | maks. 8 dtk, bisa dilewati | Misi hari ini, kondisi motor, tombol "Gas!" |
| Shift aktif | 2 sampai 5 menit | 2 sampai 3 order dan insiden |
| Rekap | ±25 dtk | Pendapatan, rating, misi, tombol "Shift berikutnya" |

**Aturan yang menjaga durasi:**

- `S-1` Order baru berhenti ditawarkan setelah detik shift ke-225.
- `S-2` Dispatcher memilih jarak berdasarkan sisa waktu. Order terakhir otomatis lebih pendek.
- `S-3` Insiden besar tidak boleh muncul setelah detik ke-180 atau saat sisa tenggat di bawah 40 detik.
- `S-4` Tiap order punya tenggat. Lewat tenggat rating turun, lewat 30 detik lagi pelanggan membatalkan. Pemain yang diam pun tidak bisa memperpanjang sesi.
- `S-5` Setelah satu order selesai, tombol **Pulang** aktif. Ini jalan keluar untuk sesi singkat.
- `S-6` Tutorial adalah shift khusus sekitar 4 menit dengan 2 order.

**Hasil simulasi** (20.000 shift per baris, `tools/sim_keseimbangan.py`):

| Peta | Pemula, median | Mahir, median | Terlama | Order per shift |
|---|---|---|---|---|
| Pinggiran | 5:00 | 5:32 | 6:22 | 2,3 sampai 2,8 |
| Perbukitan | 5:04 | 5:30 | 6:24 | 2,1 sampai 2,6 |
| Metropolitan | 5:23 | 4:59 | 6:38 | 2,0 sampai 2,3 |

Simulasi ini memakai asumsi kecepatan rata-rata dan tidak memodelkan pemain yang tersesat atau diam. Angkanya wajib diuji ulang dengan data playtest.

## 6. Alur A sampai Z

```mermaid
flowchart TD
  A[Buka game] --> B{Ada simpanan?}
  B -- Belum --> C[Daftar mitra: nama, jaket, plat]
  C --> D[Shift tutorial]
  B -- Ada --> E[Markas]
  B -- Shift terputus --> P[Tawarkan lanjut shift]
  D --> E
  E --> F[Cek motor: bensin, servis, upgrade]
  E --> G[Pilih peta dan waktu]
  F --> G
  G --> H[Briefing: cuaca dan misi]
  H --> I[Keliling, cari order]
  I --> J{Tawaran order}
  J -- Tolak atau habis waktu --> I
  J -- Terima --> K[Jemput penumpang, makanan, atau paket]
  K --> L[Antar: macet, cuaca, insiden]
  L -- Sampai --> M[Serah terima dan bayar]
  L -- Batal atau gagal --> N[Kena penalti]
  M --> O{Masih ada waktu?}
  N --> O
  O -- Ya --> I
  O -- Tidak atau Pulang --> Q[Rekap shift]
  P --> I
  Q --> R{Hari cicilan?}
  R -- Ya --> S[Bayar atau minta keringanan]
  R -- Tidak --> T{Hari ke-30?}
  S --> T
  T -- Belum --> E
  T -- Sudah --> U[Tamat, lalu mode bebas]
```

## 7. Sistem order

### 7.1 Keliling mencari order

- Peta kecil menampilkan **zona ramai** (pasar, stasiun, sekolah, pusat kuliner) yang berubah menurut jam.
- Di dalam zona, order muncul tiap 3 sampai 5 detik dan tarif naik 10 sampai 25%. Di luar zona 5 sampai 8 detik.
- Kalau 12 detik tidak ada order, sistem wajib memberi satu tawaran. Pemain tidak boleh menganggur.

### 7.2 Kartu tawaran

Isi kartu: jenis order, jarak jemput dan antar, pendapatan bersih, kondisi lalu lintas di rute, dan catatan pelanggan. Waktu memilih 8 detik. Menolak boleh, tapi rasio terima di bawah 60% menurunkan kualitas tawaran.

### 7.3 Tiga jenis order

| Jenis | Saat jemput | Saat di jalan | Saat tiba |
|---|---|---|---|
| **Penumpang** | Balas chat, cari orang yang melambai, pasang helm | Bar **kenyamanan**: turun karena rem mendadak, lubang, dan ngebut | Bayar tunai atau saldo |
| **Makanan** | Antre, lalu **cocokkan pesanan** dengan struk | Bar **isi pesanan**: kuah tumpah kalau miring atau terguncang | Ikuti catatan: ketuk, titip satpam, atau gantung di pagar |
| **Paket** | Cek kemasan, boleh minta paket mencurigakan dibuka | Dokumen dikejar waktu, barang pecah belah harus halus | Serah terima dengan kode |

### 7.4 Tipe pelanggan

| Tipe | Sifat | Akibat di permainan |
|---|---|---|
| Buru-buru | "Bang, saya telat interview!" | Tenggat 20% lebih pendek, tip besar kalau tepat waktu |
| Takut ngebut | "Pelan-pelan ya, saya gampang kagetan" | Tidak suka di atas 40 km/jam, kenyamanan 1,7 kali lebih sensitif |
| Bawa belanjaan | Barang banyak | Tarikan turun 15%, makin terasa di tanjakan |
| Suka ngobrol | Mengajak curhat | Pilihan jawaban memengaruhi tip |
| Pelajar | Tarif kecil, minta lewat gang | Jalan tikus dihitung sebagai bonus |
| Kue ulang tahun | Pesanan paling rapuh | Tarif naik 30%, guncangan 2 kali lebih merusak |

### 7.5 Interaksi singkat, masing-masing maks. 10 detik

- **Cocokkan pesanan:** pilih 1 dari 3 kantong yang isinya sesuai struk.
- **Kembalian:** ketuk pecahan uang sampai pas. Kurang berarti rating turun, lebih berarti kamu rugi.
- **Kang parkir:** muncul tiba-tiba saat mau berangkat. Bayar Rp2.000 atau pergi diiringi peluit.

Tarif selalu ditampilkan sebagai kelipatan Rp500 supaya hitungan kembaliannya masuk akal.

### 7.6 Rating dan bayaran

```
tarif  = (6.000 + 2.700 × km aplikasi) × faktor peta × faktor tipe
rating = 5 − telat − kenyamanan atau isi − kesalahan interaksi − pelanggaran
```

Satu meter dunia ditampilkan sebagai 5 meter di aplikasi. Rute 500 meter terbaca 2,5 km, jadi tarifnya terasa wajar walau perjalanannya sekitar satu menit.

Rating akun adalah rata-rata 20 order terakhir. Di bawah 4,2 tawaran bagus berkurang. Di bawah 3,8 selama 3 shift, pemain masuk **shift pembinaan** untuk memulihkan akun. Tidak ada akun yang hangus permanen.

## 8. Berkendara

### 8.1 Kontrol

Orientasi **landscape**. Jempol kiri membelokkan, jempol kanan gas dan rem. Tombol kecil: klakson dan aksi (jemput, isi bensin, tambal).

| Mode | Untuk siapa | Cara kerja |
|---|---|---|
| **Santai** (bawaan) | Pemain baru | Gas otomatis, pemain fokus belok dan mengerem |
| Manual | Pemain mahir | Gas dan rem penuh, bonus XP 10% |
| Miringkan HP | Opsional | Belok dengan sensor gerak, sensitivitas bisa diatur |

Ukuran tombol minimal 48 dp, posisi bisa digeser, dan ada mode kidal.

### 8.2 Rasa berkendara

- Lalu lintas berjalan di **kiri**. Motor bisa menyelip di antara mobil dan lewat gang.
- Model arcade-realistis: kemiringan badan mengikuti kecepatan dan radius tikungan, gerak suspensi terlihat.
- Hampir menyerempet mobil memberi efek dan bonus kecil "Selip mulus". Kontak nyata tetap merugikan.
- Tabrakan ringan hanya oleng. Tabrakan keras membuat motor jatuh, pemain bangkit dalam 3 detik. Tidak ada darah.
- Tersangkut lebih dari 4 detik memunculkan tombol **Kembali ke jalan**.

| Kondisi | Cengkeraman | Akibat |
|---|---|---|
| Aspal kering | 100% | Normal |
| Basah | 78% | Jarak rem lebih panjang |
| Badai atau genangan | 62% | Ban bisa selip saat rem keras |
| Pasir atau kerikil | 65% | Tikungan melebar |

### 8.3 Tanjakan dan turunan

- **Nanjak:** kecepatan turun sesuai tenaga motor dan beban. Motor lemah dengan penumpang bisa tinggal 15 km/jam di tanjakan 14%.
- **Turun:** motor melaju sendiri. Menahan rem lebih dari 6 detik memanaskan rem, tenaganya turun sampai 40%, dan muncul asap. Solusinya mengerem putus-putus atau berhenti sebentar.
- **Tikungan jepit:** ada rambu dan garis kecepatan aman di jalan. Terlalu kencang berarti melebar ke jalur lawan.

### 8.4 Kamera

Kamera belakang yang mengikuti jalan sebagai bawaan, ditambah sudut pandang helm. Di tikungan kamera melihat ke arah keluar tikungan. Guncangan kamera bisa dimatikan.

## 9. Peta

### 9.1 Aturan pembangunan jalan

Semua jalan memakai **spline**. Satu data spline menghasilkan bentuk jalan, jalur lalu lintas, rute GPS, dan peta kecil, sehingga keempatnya tidak pernah berbeda.

| Elemen | Batas |
|---|---|
| Lurus tanpa variasi | Maks. 120 m |
| Tikungan biasa | Radius 30 m atau lebih, aman di ±40 km/jam |
| Tikungan tajam | Radius 18 sampai 30 m, wajib ada rambu |
| Tikungan jepit | Radius 12 m, aman di ±25 km/jam, wajib rambu dan cermin |
| Tanjakan umum | Sampai 10% |
| Tanjakan ekstrem | 14%, panjang maks. 80 m |
| Lebar jalan | Gang 3 sampai 4 m, lokal 7 m, arteri 14 m |
| Total jalan per peta | 4 sampai 5 km |
| Rute alternatif | Minimal 2 untuk setiap pasangan zona |

Aturan terakhir penting: kalau banjir atau kecelakaan menutup satu jalan, tujuan harus tetap bisa dicapai. Ini diperiksa otomatis di editor.

### 9.2 Peta MVP

#### Peta 1: Kampung Pinggiran, tarif ×1,0, terbuka dari awal
- **Suasana:** perumahan, sawah, warung, dan rel kereta. Terinspirasi pinggiran Bekasi.
- **Bentuk:** hampir datar. Jalan sawah berkelok panjang, gang bercabang, satu jalan raya.
- **Tantangan khas:** palang kereta, polisi tidur, ayam menyeberang, dan jalan ditutup hajatan.
- **Momen ingatan:** palang mulai turun, dan kamu memilih menunggu 15 detik atau memutar lewat gang.
- **Pelajaran:** kontrol dasar, jalan tikus, membaca GPS.

#### Peta 2: Perbukitan, tarif ×1,25, terbuka di level 3
- **Suasana:** kebun teh, vila, warung jagung bakar, dan kabut. Terinspirasi Lembang.
- **Bentuk:** beda tinggi 60 m, jalan utama melingkari bukit, 5 tikungan jepit, satu jalan pintas curam.
- **Tantangan khas:** rem panas, kabut, tanah longsor kecil, truk sayur yang merayap di tanjakan.
- **Momen ingatan:** turun gunung saat badai dengan pesanan bakso yang penuh kuah.
- **Pelajaran:** momentum, mengerem putus-putus, memilih motor yang kuat.

#### Peta 3: Metropolitan, tarif ×1,5, terbuka di level 6
- **Suasana:** gedung tinggi, jalan layang, kampung di balik perkantoran. Terinspirasi Jakarta.
- **Bentuk:** arteri melengkung, jembatan layang, bundaran, putaran balik, dan gang padat.
- **Tantangan khas:** macet berlapis, kamera tilang, banjir di underpass, bus yang memotong jalur.
- **Momen ingatan:** menyelip di antara dua lajur macet sementara hitung mundur interview penumpang berjalan.
- **Pelajaran:** membaca lalu lintas dan memilih rute.

### 9.3 Peta setelah rilis

| Urutan | Peta | Pembeda |
|---|---|---|
| 4 | Pesisir (inspirasi Bali) | Jalan tebing berkelok, pasir di aspal, turis, angin laut |
| 5 | Kota Sungai (inspirasi Pekanbaru) | Jembatan panjang, panas terik, kabut asap |
| 6 | Kota Tua (inspirasi Yogyakarta) | Becak, andong, gang bata, acara budaya |

### 9.4 Variasi supaya tidak bosan

Tiap peta punya 4 waktu (pagi, siang, sore, malam), 5 cuaca, dan 6 sampai 8 lokasi kejadian yang diacak. Titik jemput dan antar minimal 25 per peta.

## 10. Lalu lintas dan kemacetan

| Tingkat | Warna GPS | Kecepatan mobil | Celah untuk motor |
|---|---|---|---|
| Lancar | Hijau | 35 sampai 50 km/jam | Lebar |
| Padat | Kuning | 15 sampai 30 km/jam | Sedang |
| Macet | Merah | 0 sampai 12 km/jam | Sempit, selalu minimal 1,1 m di satu sisi |

- Penyebab macet harus **terlihat**: lampu merah, angkot ngetem, galian, kecelakaan, atau banjir.
- GPS menawarkan **rute utama** dan **jalan tikus** dengan perkiraan waktu masing-masing.
- Kendaraan: mobil keluarga, angkot, bus, truk, bajaj, motor lain. Masing-masing punya kebiasaan yang bisa dipelajari, misalnya angkot berhenti mendadak setelah lampu seinnya berkedip.
- Lampu merah bergiliran per arah. **Belok kiri langsung** boleh kalau ada rambunya.
- Melanggar lampu, melawan arah, atau naik trotoar tercatat sebagai pelanggaran. Tilang hanya terjadi di lokasi berkamera atau ada petugas, dan kamera selalu punya rambu peringatan.
- Dua kendaraan yang macet saling mengunci lebih dari 8 detik di luar pandangan pemain akan dipindahkan.

## 11. Cuaca dan hujan badai

| Cuaca | Jarak pandang | Akibat |
|---|---|---|
| Cerah | 100% | Normal |
| Terik | 100% | Stamina turun lebih cepat di siang hari |
| Gerimis | 85% | Jalan mulai licin |
| **Hujan badai** | 55% | Licin, angin samping, petir, genangan |
| Kabut | 45% | Lampu wajib, mobil baru terlihat dari dekat |

### Jalannya badai (±75 detik)

1. **Tanda, 10 detik.** Langit menggelap, angin menggoyang pohon, pesan masuk di grup driver.
2. **Pilihan.** Berhenti memakai jas hujan (4 detik), berteduh di halte, atau terus jalan.
3. **Puncak, 45 detik.** Angin mendorong motor ke satu arah selama 1 sampai 2 detik, didahului dedaunan yang terbang searah. Petir menerangi jalan. Genangan membesar di titik rendah.
4. **Akibat.** Satu jalan bisa tertutup pohon tumbang atau banjir. GPS menghitung ulang rute.
5. **Reda, 20 detik.** Jalan masih basah, dan order makanan naik 20%.

**Genangan** punya kedalaman yang bisa dibaca dari tiang ukur dan mobil di depan:

| Kedalaman | Pelan (di bawah 15 km/jam) | Kencang |
|---|---|---|
| Semata kaki | Aman | Cipratan, kenyamanan turun |
| Selutut | Peluang mogok 15% | Peluang mogok 70% |
| Di atas lutut | Ditutup, harus memutar | Ditutup |

Efek kilat bisa dikurangi di pengaturan untuk pemain yang sensitif cahaya.

## 12. Bensin, kerusakan, dan servis

Empat kondisi motor terbawa dari shift ke shift: **bensin, ban, mesin, rem**.

### 12.1 Bensin

- Satu shift memakai sekitar 22 sampai 28% tangki, jadi isi ulang tiap 3 shift. Tanjakan dan gas penuh lebih boros.
- Peringatan di 20% (ikon kuning) dan 8% (motor mulai tersendat). Briefing juga memperingatkan kalau bensin tidak cukup.
- **SPBU:** tahan tombol untuk mengisi. Berhenti tepat di nominal bulat memberi bonus kecil. Penuh dari kosong Rp30.000.
- **Bensin botolan di warung:** lebih mahal 25%, tapi dekat dan cepat.

**Kalau bensin habis di jalan:**

| Pilihan | Waktu | Biaya |
|---|---|---|
| Dorong motor ke penjual terdekat | 10 sampai 25 dtk, tergantung jarak | Harga bensin eceran |
| Telepon teman driver | 15 dtk | Rp15.000, dapat 15% bensin |
| Tonton iklan (maks. 1 per shift) | Panjang iklan, jam shift berhenti | Gratis, dapat 15% bensin |

Peta wajib punya penjual bensin dalam jarak 200 m dari titik mana pun.

### 12.2 Ban bocor

- Penyebab: menghantam lubang dengan kencang, paku, atau ban aus. Lubang selalu terlihat dari jarak minimal 25 m di siang hari.
- Tanda: setir menarik ke satu sisi, suara berdecit, kecepatan maksimal 20 km/jam.

| Pilihan | Waktu | Biaya | Akibat |
|---|---|---|---|
| **Tambal sendiri** (butuh alat) | 12 sampai 18 dtk, permainan ketuk tepat waktu | Rp4.000 | Paling cepat kalau terampil |
| Tukang tambal ban | 20 dtk ditambah perjalanan | Rp12.000 | Hasil pasti |
| Paksa jalan | 0 | Rp35.000 nanti | Velg rusak, kenyamanan anjlok |

### 12.3 Mogok dan kerusakan lain

| Masalah | Penyebab | Penyelesaian |
|---|---|---|
| Mogok banjir | Menerjang genangan | Keringkan busi: geser 3 langkah, 10 sampai 15 dtk |
| Rem panas | Turunan panjang | Berhenti 5 dtk atau rem putus-putus |
| Mesin panas | Gas penuh di tanjakan | Kurangi gas, tenaga turun sementara |
| V-belt atau rantai lemah | Lama tidak diservis | Tarikan turun 20%, wajib ke bengkel |

### 12.4 Servis

- Kondisi motor turun 6 sampai 12 poin per shift, ditambah kerusakan akibat tabrakan.
- **Servis ringan** Rp600 per poin. Di bawah 45 peluang insiden mesin naik dua kali lipat, di bawah 25 motor tidak boleh dipakai.
- **Tidak ada jalan buntu:** kalau uang tidak cukup, bengkel memberi utang sampai Rp50.000 yang dipotong 25% dari pendapatan shift berikutnya.
- Servis hanya butuh dua ketukan dari Markas, dan ada tombol "Rawat semua".

## 13. Direktur insiden

Satu sistem mengatur semua kejadian supaya shift terasa hidup tanpa menumpuk kesialan.

- `I-1` Maksimal **1 insiden besar** dan **2 kecil** per shift.
- `I-2` Jeda antar-insiden minimal 35 detik. Tidak ada insiden di 20 detik pertama.
- `I-3` Setiap insiden punya tanda minimal 1,5 detik sebelum berdampak.
- `I-4` Insiden besar yang sama tidak muncul dua shift berturut-turut.
- `I-5` Peluang insiden besar 22% di peta 1 dan 32% di peta 2 dan 3.
- `I-6` Setelah dua shift buruk berturut-turut, peluang insiden besar dipotong separuh. Pemain tidak diberi tahu.
- `I-7` Bensin habis dan akibat motor tidak dirawat **bukan** insiden acak. Itu hasil keputusan pemain dan tidak memakai jatah.

| Besar | Kecil |
|---|---|
| Ban bocor, mogok banjir, pohon tumbang, kecelakaan yang menutup jalan, longsor kecil, hajatan menutup jalan | Kucing atau ayam lewat, angkot ngetem, galian, razia surat, titik jemput meleset, pelanggan ganti tujuan |

## 14. Ekonomi, progres, dan cerita

### 14.1 Cerita 30 hari

Motormu dibeli kredit. Lunasi dalam 30 hari sambil membantu keluarga. Satu shift sama dengan satu hari, jadi tamat dalam sekitar 2,5 sampai 3 jam bermain.

| Hari | Cicilan | Kejadian |
|---|---|---|
| 7 | Rp120.000 | Teman lama mengajak masuk komunitas driver |
| 14 | Rp180.000 | Adik mengabari lolos kuliah |
| 21 | Rp240.000 | Badai besar, shift khusus evakuasi |
| 28 | Rp300.000 | Cicilan terakhir |
| 30 | - | Akhir cerita: BPKB diterima, lalu mode bebas |

**Kalau tidak sanggup membayar:** cicilan pertama yang gagal bisa ditunda 3 hari dengan denda 10%. Gagal lagi, motor diganti motor pinjaman yang lebih lemah sampai tunggakan lunas. Cerita punya tiga akhir: lunas tepat waktu, lunas terlambat, dan lunas dengan tabungan.

### 14.2 Hasil simulasi ekonomi

Dimulai dengan Rp50.000, sudah dikurangi cicilan, belum dikurangi upgrade:

| Pemain | Saldo hari 7 | Hari 14 | Hari 30 | Biaya per shift | Pernah gagal cicil |
|---|---|---|---|---|---|
| Pemula | Rp110 ribu | Rp131 ribu | Rp172 ribu | Rp13.600 | 11% |
| Sedang | Rp168 ribu | Rp237 ribu | Rp328 ribu | Rp13.900 | 0% |
| Mahir | Rp219 ribu | Rp336 ribu | Rp537 ribu | Rp14.700 | 0% |

Artinya pemain sedang bisa membeli satu motor baru dan beberapa upgrade sebelum tamat, dengan risiko nyata kalau boros. Upgrade belum dimodelkan, jadi angka ini batas atas belanja.

### 14.3 Belanja

| Motor | Harga | Karakter |
|---|---|---|
| Bebek warisan | Gratis | Irit dan bandel |
| Matic 110 | Rp150.000 | Lincah di macet |
| Maxi 155 | Rp280.000 | Nyaman, rating penumpang lebih mudah |
| Sport 150 | Rp450.000 | Kencang dan kuat nanjak, kurang nyaman |

| Upgrade | Harga per tingkat (3 tingkat) | Efek per tingkat |
|---|---|---|
| Mesin | Rp35, 50, 70 ribu | Tarikan +8% |
| Rem | Rp25, 40, 55 ribu | Pengereman +10%, lebih tahan panas |
| Ban | Rp25, 40, 55 ribu | Cengkeraman basah +6%, peluang bocor −20% |
| Suspensi | Rp30, 45, 60 ribu | Guncangan −12% |

Perlengkapan sekali beli: jas hujan penumpang (Rp25.000), tas thermal (Rp40.000), alat tambal (Rp20.000), jaket angin (Rp30.000).

### 14.4 Level, misi, dan stamina

- XP dari order, rating, dan misi. Peta 2 terbuka di level 3 (target hari ke-9), Peta 3 di level 6 (target hari ke-19).
- Satu misi utama per shift dengan bonus Rp15.000, misalnya "Antar bakso tanpa tumpah" atau "Pulang tanpa pelanggaran".
- **Stamina** dipulihkan otomatis tiap shift. Di dalam shift ia turun lebih cepat saat terik dan hujan. Kalau rendah, tepi layar menggelap sampai pemain berhenti sebentar di warung. Stamina **bukan** pembatas jumlah main.

## 15. Layar dan tampilan

| Layar | Isi wajib |
|---|---|
| Judul | Motor pemain di suasana kota, tombol Main |
| Daftar mitra | Nama, warna jaket, plat nomor. Selesai di bawah 30 detik |
| Markas | Motor 3D, saldo, hari ke-berapa, cicilan berikutnya, tombol Narik |
| Garasi | Bensin, ban, mesin, rem, "Rawat semua", upgrade, motor |
| Pilih shift | Peta, waktu, ramalan cuaca, perkiraan pendapatan |
| HUD | Petunjuk arah, sisa waktu, bar pelanggan, kecepatan, bensin, peta kecil |
| Kartu order | Tawaran dan hitung mundur |
| Interaksi | Chat, cocokkan pesanan, kembalian, tambal, keringkan busi |
| Jeda | Lanjut, pengaturan, akhiri shift |
| Rekap | Pendapatan, biaya, rating, misi, shift berikutnya |
| Cicilan dan akhir cerita | Bayar, tunda, dan adegan penutup |
| Pengaturan | Kontrol, grafis, suara, bahasa, aksesibilitas, hapus data |

**Aturan HUD:** peringatan hanya muncul saat relevan. Tidak lebih dari 5 elemen terlihat saat berkendara normal. Area tengah layar selalu kosong.

**Aksesibilitas:** teks bisa diperbesar, bar tidak hanya dibedakan oleh warna, getar dan guncangan bisa dimatikan, takarir untuk semua suara penting.

## 16. Seni dan suara

- **Gaya:** 3D realistis. Di HP murah dijaga dengan LOD, kompresi tekstur, dan batas kendaraan per kelas. Daftar aset ada di `docs/ASET.md`.
- **Identitas:** jalanan Indonesia. Spanduk pecel lele, kabel semrawut, toren oranye, gerobak, warung, dan pos ronda.
- **Warna merek:** biru angkot, kuning, dan putih. Sengaja menghindari hijau supaya tidak mirip merek ojol yang ada.
- **Merek:** semua nama aplikasi, motor, toko, dan restoran fiktif.
- **Suara:** mesin berbeda per motor, hujan yang berubah saat berteduh, klakson, peluit kang parkir, dan bel palang kereta.
- **Musik:** lo-fi dengan sentuhan dangdut dan gamelan, bisa dimatikan. Semua aset harus berlisensi atau dibuat sendiri, dan dicatat di `docs/LISENSI.md`.

## 17. Teknis

### 17.1 Pengaturan proyek

| Hal | Keputusan |
|---|---|
| Render | URP Forward+, Vulkan utama, OpenGL ES 3.0 cadangan |
| Build | IL2CPP, ARM64, Android App Bundle |
| API target | 36 |
| API minimum | 26 (Android 8.0). Unity 6.3 sendiri mendukung mulai API 25 |
| Halaman memori 16 KB | Wajib lolos. Semua plugin native diperiksa sebelum dipakai |
| Paket Unity | Input System, Cinemachine, Splines, Addressables, Localization, Test Framework |
| Tidak dipakai | DOTS. Jumlah kendaraan masih cukup dengan object pooling dan Burst |

Toolchain di Mac ini sudah siap: modul Android, SDK 36, NDK 27.2, dan OpenJDK bawaan Unity.

### 17.2 Target performa

| | Rendah | Menengah |
|---|---|---|
| Contoh kelas | RAM 3 GB, GPU Adreno 610 | RAM 6 GB, GPU Mali-G68 atau lebih baik |
| Frame rate | 30 fps stabil | 60 fps |
| Resolusi render | 70% | 85 sampai 100% |
| Segitiga di layar | 150 ribu | 350 ribu |
| Kendaraan aktif | 25 | 45 |
| Bayangan | Motor pemain saja | Semua, jarak 40 m |
| Memori total | Di bawah 700 MB | Di bawah 1,1 GB |

Berlaku untuk keduanya: ukuran unduhan di bawah **150 MB**, buka game sampai Markas di bawah 10 detik, muat peta di bawah 8 detik, dan tidak turun di bawah 80% target fps setelah 15 menit main (uji panas).

### 17.3 Arsitektur

```
Assets/_Narik/
  Scripts/
    Core/       GameState, SaveService, EventBus, TimeScale
    Vehicle/    BikeController, BikeStats, SurfaceProbe, Wear
    Roads/      RoadNetwork (spline), LaneGraph, RoutePlanner, RoadMeshBuilder
    Traffic/    TrafficSpawner, VehicleAgent, TrafficLight, Congestion
    Orders/     Dispatcher, OrderFlow, Customer, Rating, Fare
    World/      WeatherSystem, StormSequence, FloodZone, IncidentDirector
    Economy/    Wallet, Installment, Garage, Shop
    UI/         HUD, Phone, MiniGames, Screens
  Data/         ScriptableObject: peta, motor, pelanggan, insiden, dialog
  Maps/  Art/  Audio/
  Tests/        EditMode, PlayMode
```

- **Logika inti dipisah dari Unity.** Tarif, rating, ekonomi, dan dispatcher adalah C# murni agar bisa diuji tanpa membuka scene.
- **Semua angka di ScriptableObject.** Mengubah tarif tidak perlu mengubah kode.
- **Fisika motor:** satu Rigidbody dengan kemudi kinematis dan raycast ke jalan, bukan simulasi dua roda. Lebih stabil di HP murah.
- **Lalu lintas:** kendaraan mengikuti jalur spline dan hanya aktif dalam radius ±180 m. Yang jauh memakai logika sederhana.
- **Benih acak per shift disimpan**, sehingga bug bisa diulang persis.

### 17.4 Simpanan data

- File JSON lokal dengan nomor versi, checksum, dan satu cadangan. Ditulis ke file sementara lalu ditukar.
- Disimpan saat order selesai, kembali ke Markas, dan aplikasi masuk latar belakang.
- **Telepon masuk atau aplikasi ditutup sistem:** shift bisa dilanjutkan dari order terakhir dalam 24 jam. Setelah itu shift ditutup dan pendapatan yang sudah didapat tetap masuk.
- Tidak ada login di MVP. Cadangan awan lewat Google Play Games masuk versi berikutnya.

### 17.5 Analitik

Hanya setelah persetujuan pemain, tanpa nama atau lokasi. Kejadian yang dicatat: `tutorial_langkah`, `shift_mulai`, `shift_selesai` (durasi, order, alasan berhenti), `order_hasil`, `insiden` (jenis, pilihan, hasil), `isi_bensin`, `servis`, `beli`, `cicilan`, `iklan`, `fps_rendah`.

## 18. Monetisasi dan aturan toko

**MVP**
- Iklan berhadiah pilihan pemain, maksimal 1 di dalam shift (bensin darurat) dan 1 di rekap (tip digandakan).
- Tidak ada iklan yang muncul sendiri. Game tetap bisa tamat tanpa menonton satu iklan pun.

**Setelah rilis:** paket "Dukung NARIK" sekali beli (tanpa tawaran iklan dan bonus jaket) serta kosmetik motor. Tidak menjual bensin, uang game, atau keunggulan.

**Kewajiban sebelum rilis**

| Hal | Status per Desember 2026 |
|---|---|
| Target API 36 | Wajib untuk aplikasi baru sejak 31 Agustus 2026 |
| Dukungan 16 KB | Wajib untuk aplikasi yang menarget Android 15 ke atas |
| Uji tertutup | Akun developer **pribadi** yang dibuat setelah 13 November 2023 butuh minimal 12 penguji selama 14 hari berturut-turut |
| Rating IGRS | Ditangguhkan Komdigi pada April 2026, dan reaktivasinya dilaporkan ditargetkan selesai 2026. **Cek statusnya lagi sebelum rilis** |
| Lainnya | Kebijakan privasi, formulir Data Safety, kuesioner rating konten, dan persetujuan iklan |

## 19. Cakupan dan kriteria terima

**P0** wajib ada di MVP. **P1** masuk MVP kalau P0 sudah stabil. **P2** setelah rilis.

| ID | Fitur | Prioritas | Diterima kalau |
|---|---|---|---|
| F-01 | Kontrol dan fisika motor | P0 | 8 dari 10 penguji baru menyelesaikan satu putaran tanpa bantuan |
| F-02 | Jaringan jalan spline | P0 | Bentuk jalan, jalur mobil, GPS, dan peta kecil berasal dari satu data |
| F-03 | Tanjakan, turunan, tikungan jepit | P0 | Motor lemah dan kuat berbeda waktu minimal 15% di tanjakan yang sama |
| F-04 | Lalu lintas dan kemacetan | P0 | 10 menit simulasi tanpa kemacetan yang mengunci permanen |
| F-05 | Order penumpang dan makanan | P0 | Bisa dijalankan dari tawaran sampai bayaran, termasuk batal dan telat |
| F-06 | Durasi sesi | P0 | 95% shift playtest berada di 3 sampai 7 menit, tidak ada yang lewat 7:30 |
| F-07 | Bensin dan SPBU | P0 | Habis bensin selalu punya jalan keluar, termasuk saat saldo Rp0 |
| F-08 | Ban bocor dan tambal | P0 | Ketiga pilihan berfungsi dan akibatnya sesuai tabel 12.2 |
| F-09 | Servis dan kondisi motor | P0 | Terbawa antar-shift dan bertahan setelah aplikasi ditutup |
| F-10 | Hujan badai dan genangan | P0 | Kelima tahap berjalan, fps tetap sesuai target |
| F-11 | Direktur insiden | P0 | 1.000 shift otomatis tidak melanggar `I-1` sampai `I-5` |
| F-12 | Ekonomi dan cicilan | P0 | Tidak ada keadaan di mana pemain tidak bisa main lagi |
| F-13 | Peta 1, 2, dan 3 | P0 | Setiap pasangan titik tetap terhubung saat satu jalan ditutup |
| F-14 | Simpan dan lanjutkan | P0 | Aplikasi dimatikan paksa 50 kali tanpa data rusak |
| F-15 | Tutorial | P0 | 85% penguji baru menyelesaikannya |
| F-16 | Cerita 30 hari dan akhir | P0 | Bisa ditamatkan dari awal tanpa alat bantu |
| F-17 | Order paket | P1 | Tiga jenis paket dengan sifat berbeda |
| F-18 | Mogok, rem panas, mesin panas | P1 | Penyebab dan solusinya dipahami tanpa membaca teks panjang |
| F-19 | Razia dan kamera tilang | P1 | Selalu ada peringatan sebelum denda |
| F-20 | Iklan berhadiah | P1 | Gagal memuat iklan tidak menghambat permainan |
| F-21 | Bahasa Inggris | P1 | Semua teks lewat tabel lokalisasi |
| F-22 | Peta 4 sampai 6 | P2 | Mengikuti aturan bab 9 |
| F-23 | Papan skor, simpan awan, iOS | P2 | Ditentukan setelah data rilis |

## 20. Tahapan

Tahap berikutnya hanya dimulai kalau syarat tahap sebelumnya lolos.

| Tahap | Hasil | Syarat lolos |
|---|---|---|
| **1. Rasa motor** | Motor, satu lintasan berkelok dan berbukit, kontrol sentuh, tanpa seni | Penguji mau mengulang tanpa disuruh. 30 fps di HP kelas rendah |
| **2. Satu order utuh** | Jalan spline, lalu lintas, GPS, 1 penumpang dan 1 makanan, rekap | Pemain baru paham tanpa penjelasan. Sesi di rentang waktu |
| **3. Potongan matang** | Peta 2 dengan kualitas akhir, badai, bocor, bensin, servis | Kelihatan dan terasa seperti game jadi. Ukuran dan memori sesuai target |
| **4. Isi lengkap** | 3 peta, ekonomi, cerita, semua P0 | Bisa ditamatkan. Semua kriteria P0 lolos |
| **5. Uji tertutup** | P1, penyeimbangan, perbaikan | Bebas crash minimal 99,5%, uji 14 hari Google Play selesai |
| **6. Rilis** | Indonesia dulu | Daftar periksa bab 18 selesai |

Peta 2 sengaja dikerjakan duluan karena paling berat secara teknis (tinggi, tikungan, badai) dan paling menunjukkan pembeda game ini.

## 21. Pengujian

- **EditMode:** tarif, rating, bensin, cicilan, dispatcher, dan migrasi simpanan.
- **PlayMode dengan bot:** pengemudi otomatis mengikuti GPS dan menjalankan 1.000 shift. Mencatat durasi, order buntu, kemacetan terkunci, dan saldo.
- **Validasi peta di editor:** radius, kemiringan, rute alternatif, dan jarak ke penjual bensin sesuai bab 9 dan 12.
- **Perangkat nyata:** minimal 1 HP kelas rendah dan 1 kelas menengah. Emulator hanya untuk cek fungsi, bukan performa.
- **Gangguan:** telepon masuk, layar mati, pindah aplikasi, baterai rendah, tanpa internet, memori penuh.

### Target awal setelah rilis

Ini sasaran internal untuk dievaluasi, bukan angka patokan industri.

| Ukuran | Target |
|---|---|
| Tutorial selesai | 85% |
| Retensi hari 1 / hari 7 | 35% / 12% |
| Shift per sesi buka aplikasi | 2 atau lebih |
| Pemain yang mencapai hari 7 cerita | 30% |
| Bebas crash | 99,5% |

## 22. Risiko

| Risiko | Dampak | Penanganan |
|---|---|---|
| Kontrol sentuh terasa kaku | Pemain pergi di menit pertama | Dibuktikan paling awal di Tahap 1 |
| Badai dan lalu lintas berat di HP murah | Fps jatuh | Hujan berbasis shader, batas kendaraan per kelas, uji mulai Tahap 1 |
| Membuat 3 peta memakan waktu lama | Rilis mundur | Kit modular dan alat jalan spline. Peta 3 bisa dipindah ke pembaruan pertama |
| Insiden terasa tidak adil | Ulasan buruk | Tanda 1,5 detik, selalu ada pilihan, aturan `I-1` sampai `I-6` |
| Dianggap meniru merek ojol | Penghapusan dari toko | Merek, warna, dan istilah fiktif. Cek nama sebelum rilis |
| Dianggap mendorong ugal-ugalan | Citra dan rating usia | Pelanggaran selalu merugikan, tanpa konten kekerasan |
| Aturan IGRS berubah | Rilis tertahan | Pantau sejak Tahap 4 |

## 23. Yang perlu kamu putuskan

Kalau tidak ada jawaban, pengembangan memakai rekomendasi di kolom kanan.

| No | Pertanyaan | Rekomendasi |
|---|---|---|
| 1 | Orientasi layar landscape atau portrait? | **Landscape**, pandangan jalan lebih lega untuk tikungan |
| 2 | Gaya visual | **Diputuskan 26 Desember 2026: realistis** |
| 3 | Boleh membeli aset dari Unity Asset Store? | **Boleh** untuk kendaraan dan bangunan umum, sedangkan ciri khas Indonesia dibuat sendiri |
| 4 | Rilis dengan akun pribadi atau organisasi? | **Organisasi** kalau ada badan usaha. Cek dulu apakah aturan 12 penguji berlaku |
| 5 | Nama final dan package ID? | Pakai "NARIK" sementara. Package ID tidak bisa diganti setelah terbit |

## Keputusan final

- **Motor pemain harus detail dari dekat** (revisi 26 Des 2026, "motor kurang detail"). Dibuat dari model LOD0 ditambah `tools/detail_motor.py`: striping dan tulisan bodi, speedometer berjarum, HP ojol di holder setang, saklar dan kabel rem, pelat depan sama dengan belakang (AB 1234 XY), lis velg merah, pelindung knalpot. Bebek sekitar 106 ribu segitiga, Maxi 120 ribu (sebelumnya sekitar 28 ribu untuk Bebek). Kelancaran di HP Android belum diukur. Motor lalu lintas tidak ikut diubah.

## Lampiran A: contoh teks

- **Grup driver:** "Awas jalan bawah banjir, motor kecil jangan maksa." / "Jalan Melati ditutup, ada hajatan. Dangdutan full."
- **Penumpang telat:** "Aduh, HRD-nya udah nelepon..."
- **Penumpang takut:** "Saya merem aja deh."
- **Pelanggan makanan:** "Taruh di pagar aja, bayi lagi tidur. Jangan bel ya."
- **Kang parkir:** "Terus, terus... hop! Dua ribu, Bang."
- **Bengkel:** "Ini terakhir servis zaman kapan, Bang?"

Bahasa santai, tidak menghina kelompok mana pun, tanpa umpatan.

## Lampiran B: sumber

- Pesaing: [Ojol The Game di App Store](https://apps.apple.com/app/id1629023470), [AppBrain CodeXplore](https://www.appbrain.com/dev/CodeXplore/), [IDN Times](https://www.idntimes.com/tech/games/viral-game-simulator-ojol-the-game-c1c2-01-w78xc-0678t9), [Apptopia Ojol Life](https://apptopia.com/google-play/app/com.maleo.ojollife/about)
- Target API: [Google Play Console](https://support.google.com/googleplay/android-developer/answer/11926878?hl=en)
- Uji tertutup: [Google Play Console](https://support.google.com/googleplay/android-developer/answer/14151465?hl=en)
- Unity 6.3 di Android: [Dokumentasi Unity](https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/android/introducing/requirements-and-compatibility)
- Halaman 16 KB: [Unity Discussions](https://discussions.unity.com/t/info-unity-engine-support-for-16-kb-memory-page-sizes-android-15/1589588)
- IGRS: [Penangguhan, Katadata](https://katadata.co.id/amp/digital/teknologi/69e2365827af3/komdigi-tunda-sementara-igrs-sampai-investigasi-dugaan-data-bocor-selesai), [Rencana reaktivasi, Metro TV](https://www.metrotvnews.com/read/k8oCQjr0-kemkomdigi-pastikan-reaktivasi-igrs-rampung-2026)
