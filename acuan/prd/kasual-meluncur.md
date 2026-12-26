# PRD: Sluncur (judul kerja)

**Game meluncur santai: seekor kucing gembul berselancar di air, membuka paralayang saat terbang, dan bebas meluncur mengikuti jalur menuju misinya.**

| | |
|---|---|
| Versi | 1.0 (draf untuk direview) |
| Tanggal | 25 Desember 2026 |
| Platform | Android dan iOS, layar potret, satu jempol |
| Genre | Casual arcade, 3D orang ketiga, tanpa game over |
| Status | Menunggu 5 keputusan di [bagian 18](#18-keputusan-yang-masih-terbuka) |

---

## 1. Ringkasan

Pemain mengendalikan **Moci**, kucing kurir yang mengantar paket lewat sungai, danau, dan langit. Di air ia berdiri di papan selancar. Begitu terlempar dari ombak atau air terjun, **paralayang bertelinga kucing** mengembang dan ia melayang. Setiap misi punya tujuan yang jelas, tetapi cara mencapainya bebas: jalur adalah koridor lebar yang memandu, bukan rel.

Yang dijual adalah **rasa meluncurnya**: menukik, melesat, mengayun naik, mendarat mulus di air, lalu mengulanginya. Kalau 60 detik pertama tidak terasa enak tanpa skor, tanpa hadiah, dan tanpa grafis final, game ini belum layak diteruskan. Karena itu tahap pertama pengembangan hanya menguji hal tersebut.

### Tiga pilar

Setiap usulan fitur diuji dengan tiga pilar ini. Fitur yang melanggar salah satunya ditolak.

1. **Mengalir.** Gerakan tidak pernah berhenti mendadak. Kesalahan mengurangi kecepatan, tidak mengulang dari awal.
2. **Bebas tapi terarah.** Pemain selalu tahu harus ke mana, dan selalu boleh memilih lewat mana.
3. **Kucingnya hidup.** Moci bereaksi terhadap semua kejadian, dan tetap menggemaskan walau kamera melihatnya dari belakang.

---

## 2. Referensi dan pembeda

### Yang terlihat di screenshot

Empat screenshot berasal dari iklan Instagram `timesurferevolution`. Itu **video iklan**, jadi belum tentu sama dengan gameplay aslinya.

| Momen di iklan | Yang membuatnya memuaskan | Diterapkan di Sluncur |
|---|---|---|
| Melaju di sungai dengan jejak buih panjang | Kecepatan terlihat dari buih dan garis air | Jejak buih yang panjang dan lebarnya mengikuti kecepatan |
| Melayang di bawah bunga raksasa | Skala: karakter kecil, dunia megah | Satu landmark raksasa di setiap misi |
| Miring tajam di atas tikungan sungai | Gerak membelok terasa di seluruh badan | Papan, badan, ekor, dan kamera ikut miring |
| Hening di danau berkabut | Jeda tenang setelah tegang | Setiap misi ditutup dengan zona tenang |

### Game sejenis

- **Surf Evolution** (App Store): diluncurkan dengan ketapel, mengejar jarak terjauh, lalu meningkatkan papan, ketapel, dan pendapatan [[6]](#sumber). Kaitannya dengan akun iklan di atas tidak terkonfirmasi.
- **Time Surfer** (Kumobius): kontrol satu sentuhan di atas bukit, dengan mekanik memutar balik waktu [[7]](#sumber).

Keduanya mengejar jarak atau bertahan selama mungkin. Celah untuk Sluncur adalah **perjalanan dengan tujuan**: setiap luncuran punya awal, puncak, dan akhir yang hangat.

### Yang sengaja dibuat berbeda

Mekanik meluncur boleh menjadi inspirasi, tetapi aset dan identitas harus orisinal. Karakter bergaya patung hula, papan merah, bunga raksasa terbalik, serta nama dan logo game referensi **tidak ditiru**.

| Aspek | Referensi (dari iklan) | Sluncur |
|---|---|---|
| Karakter | Manusia bergaya mainan | Kucing gembul dengan ekspresi dan tingkah kucing |
| Terbang | Melompat bersama papan; ikon akunnya menampilkan gantole | Paralayang berkanopi telinga kucing yang bisa dikemudikan |
| Tujuan | Tidak terlihat di iklan | Misi dengan tujuan dan penerima yang jelas |
| Dunia | Hutan hujan | Alam Nusantara yang digayakan |

---

## 3. Target pemain

| Segmen | Kebutuhan | Dampak ke desain |
|---|---|---|
| **Pencari santai** (utama, 18–35 tahun) | Melepas penat 3–10 menit | Tanpa hukuman, tanpa batas waktu, tanpa energi |
| **Pencinta kucing** (utama) | Karakter lucu untuk dikoleksi dan dibagikan | Kostum, tingkah kucing, momen foto |
| **Pengejar kemahiran** (sekunder) | Alasan untuk mengulang | Target opsional, jalur rahasia, rantai kombo |

**Situasi bermain:** satu tangan, sering tanpa suara, sinyal tidak stabil. Akibatnya game wajib bisa dimainkan offline, dan semua umpan balik penting harus terbaca tanpa audio.

---

## 4. Tujuan dan batasan

### Tujuan

- Pemain baru meluncur dalam 5 detik setelah game terbuka, tanpa melewati menu.
- Pemain memahami kontrol tanpa membaca paragraf tutorial.
- Pemain ingin memutar satu misi lagi karena rasanya enak, bukan karena takut ketinggalan hadiah.

### Bukan tujuan versi 1.0

Multiplayer, pertarungan atau musuh, open world tanpa batas, papan peringkat real-time, gacha atau loot box berbayar, sistem energi, dan editor level.

---

## 5. Alur permainan

```
DETIK      Tahan (menukik) → Lepas (mengayun naik) → Belok → Mendarat mulus
              ↑_______________________________________________|

MISI       Terima paket → Meluncur bebas ikuti jalur → Capai tujuan → Reaksi lucu → Hadiah
(1,5–2,5 menit)

SESI       2–4 misi → Tingkatkan alat atau beli kostum → Buka misi atau dunia baru
(5–10 menit)
```

---

## 6. Kontrol

Satu aturan berlaku di air dan di udara, sehingga pemain hanya belajar sekali:

> **Tahan = turun dan kencang. Lepas = naik dan melayang. Geser = belok.**

| Input | Di air (selancar) | Di udara (paralayang) |
|---|---|---|
| **Tahan** | Menekan papan, melaju lebih cepat di turunan ombak | Menukik, kecepatan bertambah |
| **Lepas** | Melompat bila tepat di puncak ombak | Mengayun naik, lalu melayang pelan |
| **Geser kiri/kanan** | Papan menikung | Paralayang membelok dan miring |
| **Tanpa sentuhan** | Terus meluncur mengikuti arus | Terus melayang stabil |

**Aturan paralayang**

- Mengembang otomatis bila perkiraan waktu di udara lebih dari 1,2 detik. Lompatan kecil tidak membukanya.
- Mengembang dalam 0,35 detik dengan bunyi "fwoomp", lalu terlipat otomatis saat menyentuh air.
- Tidak ada tombol khusus paralayang.

**Kriteria penerimaan**

- Respons visual muncul paling lambat 2 frame setelah input pada 60 fps.
- Geseran bersifat relatif, jadi jempol boleh mulai dari mana saja.
- Input lompat ditoleransi ±0,15 detik dari puncak ombak.

---

## 7. Model gerak

Ini model arcade, bukan simulasi. Semua angka adalah **titik awal untuk tuning**, disimpan sebagai data agar bisa diubah tanpa mengubah kode.

### 7.1 Paralayang

| Parameter | Nilai awal |
|---|---|
| Kecepatan melayang normal | 14 m/dtk |
| Laju turun saat melayang | 1,2 m/dtk (maju sekitar 11,7 m per 1 m turun) |
| Kecepatan maksimum menukik | 32 m/dtk |
| Sudut tukik maksimum | 35° |
| Gravitasi permainan (`g`) | 14 m/dtk² |
| Efisiensi ayunan naik (`η`) | 0,7 |
| Kecepatan belok maksimum | 55°/dtk |
| Dorongan angin naik | +4 m/dtk vertikal |

**Ayunan naik** mengubah kecepatan menjadi ketinggian:

```
kenaikan = η × (v_awal² − v_melayang²) / (2 × g)
contoh   = 0,7 × (30² − 14²) / 28 ≈ 17,6 m
```

Tanpa kehilangan energi, tukikan dari 14 ke 30 m/dtk memakan sekitar 25,1 m. Jadi satu siklus tukik dan ayun kehilangan sekitar 7,5 m. Pemain bisa terbang jauh bila mahir, tetapi tetap perlu angin naik, ombak, atau air terjun untuk menambah ketinggian. Inilah yang membuat rute menarik.

### 7.2 Selancar

| Parameter | Nilai awal |
|---|---|
| Kecepatan jelajah mengikuti arus | 12 m/dtk |
| Kecepatan maksimum di air | 28 m/dtk |
| Kecepatan minimum | 5 m/dtk (tidak pernah berhenti sebelum tujuan) |

### 7.3 Pendaratan

| Sudut datang | Hasil | Kecepatan tersisa |
|---|---|---|
| < 20° | **Mulus**: buih tipis memanjang, nada harmonis, kombo +1 | 95% |
| 20–45° | **Cukup**: cipratan sedang | 80% |
| > 45° | **Byur**: cipratan besar, Moci basah kuyup lalu mengibaskan bulu | 50% |

"Byur" harus **lucu**, bukan terasa sebagai kegagalan. Moci tetap di papan dan kendali kembali ke pemain dalam 0,6 detik.

### 7.4 Kamera

- Jarak ikut 7 m dan sudut pandang 60°, melebar halus sampai 75° pada kecepatan maksimum.
- Kamera miring maksimum 8° saat berbelok. Opsi "Kurangi gerakan" mematikan miring dan pelebaran sudut.
- Kamera menarik mundur 0,8 detik saat landmark raksasa pertama kali terlihat, tanpa mengambil kendali pemain.
- Moci selalu berada di sepertiga tengah layar dan tidak tertutup jempol.

---

## 8. Jalur bebas dan misi

### 8.1 Cara jalur bekerja

Jalur adalah **koridor lebar** di sekitar garis tengah sungai atau lembah, bukan rel.

| Elemen | Aturan |
|---|---|
| Lebar koridor | 40 m di sungai sempit, sampai 120 m di danau dan langit |
| Percabangan | Minimal 1 per misi. Semua cabang bertemu kembali dan mencapai tujuan |
| Variasi cabang | Rute air (stabil), rute langit (perlu teknik), rute rahasia (berisi koleksi) |
| Tepi koridor | Angin samping membelokkan pemain perlahan. Tidak ada dinding tak terlihat yang menghentikan gerak |
| Tersangkut | Bila pemain hampir tidak maju selama 3 detik, ombak mendorongnya kembali ke jalur |

**Panduan arah, dari yang paling halus:**

1. Komposisi alam: landmark tujuan, cahaya, dan arah arus.
2. Jejak ikan emas melayang yang membentuk lintasan enak untuk diikuti.
3. Setelah 4 detik menjauh dari tujuan, kunang-kunang terbang ke arah yang benar.
4. Setelah 8 detik, penanda arah kecil muncul di tepi layar.

### 8.2 Jenis misi

| Misi | Tujuan | Momen puncak | Prioritas |
|---|---|---|---|
| **Antar Paket** | Bawa paket ke penerima di ujung jalur | Reaksi penerima saat membuka paket | P0 |
| **Mendarat Tepat** | Terbang lalu mendarat di sasaran bunga teratai | Riak air membentuk lingkaran sempurna | P0 |
| **Jemput Anak Kucing** | Temukan 3 anak kucing dan antar pulang | Mereka berbaris di papan dan ikut miring | P0 |
| **Ikuti Pemandu** | Terbang dekat burung, naga angin, atau ikan pari | Terbang beriringan, musik mengembang | P1 |
| **Foto Alam** | Lewat dekat landmark, foto terambil otomatis | Album foto yang bisa dibagikan | P1 |

### 8.3 Struktur satu misi

Panjang jalur 1,6–2,7 km. Pada kecepatan rata-rata 18 m/dtk, durasinya 90–150 detik. Misi pertama sengaja lebih pendek, sekitar 60 detik.

| Fase | Porsi | Isi |
|---|---|---|
| Berangkat | 10% | Penerima dan tujuan diperlihatkan, langsung meluncur |
| Mengalir | 30% | Ombak kecil dan tikungan lebar untuk membangun ritme |
| Terbang | 35% | Lompatan besar, paralayang mengembang, landmark raksasa |
| Puncak | 15% | Tukikan terpanjang atau celah sempit |
| Tenang | 10% | Air datar, musik menipis, tiba di tujuan |

### 8.4 Penilaian

Setiap misi memberi sampai 3 **jejak kaki**:

1. Mencapai tujuan. Selalu didapat, karena misi tidak bisa gagal.
2. Menyelesaikan tantangan opsional, misalnya "5 pendaratan mulus".
3. Menemukan koleksi di rute rahasia.

Dunia berikutnya terbuka dengan 15 dari 30 jejak kaki. Pemain yang hanya mencapai tujuan mendapat 10, sehingga perlu 5 jejak tambahan dari tantangan mana pun yang disukainya.

---

## 9. Karakter: Moci

### Konsep

Kucing oranye-putih gembul, kira-kira 2,5 kepala tingginya, membawa tas kurir kecil. Ia pemberani di udara, tetapi **tidak suka basah**. Kontras ini menjadi sumber humornya.

### Menggemaskan dari belakang

Kamera hampir selalu melihat punggung Moci, jadi kelucuannya tidak boleh bergantung pada wajah.

| Bagian | Perilaku |
|---|---|
| **Telinga** | Terlipat ke belakang saat kencang, tegak saat ada anak kucing atau rahasia di dekatnya |
| **Ekor** | Menjadi kemudi: melawan arah belokan, mengembang saat kaget |
| **Pantat** | Bergoyang sebelum lompatan besar, seperti kucing hendak menerkam |
| **Pipi dan bulu** | Bergetar tertiup angin saat menukik |
| **Telapak kaki** | Bantalan merah muda terlihat saat bergantung di paralayang |
| **Menoleh** | Menengok ke kamera setiap 15–25 detik saat situasi tenang |

### Daftar animasi P0

Meluncur netral, belok kiri/kanan, menekan papan, ancang-ancang, melompat, membuka paralayang, bergantung, menukik, mengayun naik, mendarat mulus, mendarat byur, mengibaskan bulu, menoleh, menyerahkan paket, selebrasi, dan *loaf* (duduk seperti roti saat air tenang).

### Paralayang

Siluet kanopinya punya **dua telinga kucing**. Bentuk ini menjadi ciri khas game: dipakai di ikon aplikasi, logo, dan iklan, serta mudah dikenali pada ukuran kecil.

### Kustomisasi

Corak bulu, papan, kanopi paralayang, topi, dan jejak buih. Semua hanya mengubah tampilan, tidak memengaruhi kemampuan.

---

## 10. Spesifikasi rasa memuaskan

Bagian ini setara pentingnya dengan mekanik. Tiap kejadian harus memiliki umpan balik lengkap sebelum dianggap selesai.

| Kejadian | Visual | Suara | Getar |
|---|---|---|---|
| Meluncur kencang | Buih memanjang, garis air, cipratan di sisi papan | Desir air naik mengikuti kecepatan | Tidak ada |
| Lepas landas | Tirai air pecah menjadi butiran | Suara air menghilang, tersisa angin | Ringan |
| Paralayang mengembang | Kanopi memantul sekali, debu cahaya | "Fwoomp" lembut | Sedang |
| Menukik | Garis angin, bulu tertarik ke belakang | Angin meninggi, musik teredam | Naik perlahan |
| Mengayun naik | Jejak spiral dari ujung kanopi | Musik kembali penuh | Ringan |
| Mengambil ikan | Ikan berputar masuk ke tas | Nada naik satu tangga nada per ikan | Sangat ringan |
| Mendarat mulus | Dua sayap buih simetris, riak panjang | Akor harmonis | Lembut, memanjang |
| Byur | Mahkota air besar, tetes di lensa | "Byur" dan "mrrp!" | Tegas sekali |
| Tiba di tujuan | Gerak melambat 0,5 detik, kelopak beterbangan | Melodi penutup | Pola dua ketuk |

**Aturan audio**

- Nada ikan memakai tangga nada pentatonik agar urutan apa pun terdengar harmonis.
- Musik berlapis: dasar, ritme, melodi. Lapisan bertambah mengikuti kecepatan dan kombo.
- Warna suara memadukan kalimba, suling, dan bilah kayu dengan nada lo-fi yang tenang.

**Aturan kombo:** pendaratan mulus, ikan berurutan, dan melintas dekat objek menambah rantai. Kombo memperkaya musik dan efek, dan memberi bonus ikan maksimum 50%. Byur mengurangi rantai separuh, tidak menghapusnya.

---

## 11. Dunia dan konten

| Dunia | Suasana | Elemen khas | Landmark raksasa | Rilis |
|---|---|---|---|---|
| **1. Sungai Pagi** | Hutan hujan berkabut, cahaya pagi | Akar bakau, jeram kecil, enggang | Pohon purba berongga | 1.0 |
| **2. Danau Awan** | Tebing karst di atas lautan awan | Angin naik, gua, air terjun ke langit | Air terjun terbalik | 1.0 |
| **3. Teluk Senja** | Laut keemasan, ombak panjang | Kapal pinisi, lumba-lumba, mercusuar | Paus yang melompat | 1.0 |
| **4. Sawah Tangga** | Terasering hijau, layang-layang | Meluncur antar petak air | Layang-layang naga | Setelah rilis |
| **5. Laut Bintang** | Malam, plankton bercahaya | Jejak menyala saat disentuh | Ubur-ubur langit | Setelah rilis |

**Isi versi 1.0:** 3 dunia × 10 misi = **30 misi**. Satu dunia memakai sekitar 12 potongan medan yang disusun ulang, dengan minimal satu bagian unik per misi.

### Arah visual

- **3D bergaya**, bukan fotorealistis: bentuk membulat, tekstur dilukis, cahaya lembut.
- Kabut memberi kedalaman sekaligus menyembunyikan batas jarak pandang.
- Dunia memakai warna redup dan alami. Moci dan benda interaktif memakai warna hangat, sehingga mata selalu menemukan kucingnya.
- Tidak ada teks di dalam dunia permainan.

---

## 12. Progres dan ekonomi

Hanya ada **satu mata uang**: ikan.

### Peningkatan alat

| Alat | Efek dari level 0 ke 10 |
|---|---|
| Papan | Kecepatan jelajah +15% |
| Kanopi | Laju turun 1,2 menjadi 0,9 m/dtk |
| Ayunan | Efisiensi naik 0,70 menjadi 0,80 |
| Magnet | Jangkauan mengambil ikan 2 menjadi 5 m |

- Biaya level ke-n: `50 × 1,25^(n−1)` ikan. Satu alat sampai level 10 sekitar 1.660 ikan, keempatnya sekitar 6.650 ikan.
- Pendapatan rata-rata per misi: 120 (dunia 1), 160 (dunia 2), 200 (dunia 3). Menamatkan 30 misi sekali memberi sekitar 4.800 ikan, atau 72% dari seluruh peningkatan.
- **Semua misi harus bisa diselesaikan tanpa peningkatan apa pun.** Peningkatan membuat terbang lebih enak, bukan menjadi syarat maju.

### Alasan kembali

- **Surat Harian (P1):** satu misi dengan aturan unik per hari. Melewatkannya tidak menghapus apa pun.
- **Album Anak Kucing (P0):** setiap anak kucing punya nama dan tingkah, lalu tinggal di dermaga.
- **Meluncur Bebas (P1):** jelajahi dunia yang sudah selesai tanpa misi dan tanpa HUD.

---

## 13. Monetisasi

Prinsipnya: iklan tidak pernah memutus aliran. Interupsi merusak satu-satunya hal yang dijual game ini.

| Sumber | Aturan | Prioritas |
|---|---|---|
| **Iklan berhadiah** | Atas pilihan pemain: gandakan ikan setelah misi, atau coba kostum untuk satu misi. Maksimum 6 per hari | P0 |
| **Paket kostum** | Harga tetap, isi terlihat sebelum membeli | P0 |
| **Dukung Moci** (sekali beli) | Menghapus semua iklan sela, bonus ganda selalu aktif, satu set kostum | P0 |
| **Iklan sela** | Hanya diuji A/B saat soft launch: setelah misi ke-6, maksimum 1 per 3 misi, tidak pernah di tengah misi | P1 |

Harga awal untuk diuji: Dukung Moci Rp49.000, paket kostum Rp19.000–Rp39.000.

**Dilarang:** loot box berbayar, hitung mundur palsu, tombol tutup yang disamarkan, dan iklan pada sesi pertama.

---

## 14. Alur layar dan UX

```
Buka pertama:  Logo (≤ 2 dtk) → langsung meluncur (misi 1) → Hasil → Dermaga
Buka berikut:  Dermaga → Peta misi → Misi → Hasil → Misi berikutnya / Dermaga
```

| Layar | Isi |
|---|---|
| **Dermaga** (beranda) | Moci bersantai bersama anak kucing. Satu tombol utama: "Meluncur" |
| **Peta** | Sungai dari atas, misi sebagai perhentian, jejak kaki yang sudah didapat |
| **Dalam misi** | Jumlah ikan, tujuan kecil di atas, tombol jeda. HUD memudar setelah 3 detik tanpa perubahan |
| **Hasil** | Reaksi penerima, jejak kaki, ikan, "Misi berikutnya". Bisa dilewati setelah 1 detik |
| **Lemari** | Pratinjau kostum dari depan dan belakang |
| **Pengaturan** | Suara, musik, getar, kurangi gerakan, sensitivitas, bahasa, privasi |

### 60 detik pertama

| Waktu | Yang terjadi | Yang dipelajari |
|---|---|---|
| 0–5 dtk | Moci sudah meluncur, ikan berjejer ke samping | Geser untuk belok |
| 5–15 dtk | Turunan ombak, ikon jempol menahan | Tahan untuk kencang |
| 15–20 dtk | Puncak ombak, ikon jempol terangkat | Lepas untuk melompat |
| 20–45 dtk | Air terjun, paralayang mengembang, dunia terbuka lebar | Tahan dan lepas di udara |
| 45–60 dtk | Air tenang, mendarat, paket diterima | Tujuan permainan |

Petunjuk hanya muncul bila pemain belum melakukan gerakannya dalam 2 detik.

### Aksesibilitas

- Opsi "Kurangi gerakan", sensitivitas belok, dan matikan getar.
- Opsi "ketuk untuk mengunci" sebagai pengganti menahan jari.
- Informasi tidak pernah hanya dibedakan oleh warna.
- Area sentuh minimum 48 × 48 dp, kontras teks minimum 4,5:1.
- Bahasa saat rilis: Indonesia dan Inggris.

---

## 15. Kebutuhan fungsional

**P0** wajib untuk rilis 1.0, **P1** diinginkan, **P2** setelah rilis.

| ID | Kebutuhan | Prioritas | Kriteria penerimaan |
|---|---|---|---|
| F-01 | Gerak selancar dan paralayang | P0 | Perpindahan air ke udara dan sebaliknya tanpa jeda atau lompatan posisi |
| F-02 | Kontrol satu jempol | P0 | 8 dari 10 penguji baru membelok, menukik, dan mengayun tanpa bantuan lisan |
| F-03 | Koridor jalur bebas | P0 | Pemain tidak bisa tersangkut lebih dari 3 detik di titik mana pun |
| F-04 | Percabangan jalur | P0 | Semua cabang di 30 misi mencapai tujuan |
| F-05 | Panduan arah bertingkat | P0 | 9 dari 10 penguji mencapai tujuan tanpa bertanya arah |
| F-06 | Tiga jenis misi P0 | P0 | Misi baru dibuat dari data, tanpa mengubah kode |
| F-07 | Animasi dan reaksi Moci | P0 | Semua animasi P0 terpasang dan berpindah halus |
| F-08 | Umpan balik visual, suara, getar | P0 | Semua baris tabel bagian 10 terpenuhi |
| F-09 | Simpanan lokal | P0 | Progres tidak hilang bila aplikasi ditutup paksa di tengah misi |
| F-10 | Bermain offline | P0 | Semua misi bisa dimainkan dalam mode pesawat |
| F-11 | Peningkatan dan kostum | P0 | Pembelian ikan tercatat tepat satu kali |
| F-12 | Iklan berhadiah dan pembelian | P0 | Hadiah diterima, dan pembelian bisa dipulihkan di perangkat baru |
| F-13 | Analitik dan laporan crash | P0 | Event bagian 17 terkirim, termasuk antrean saat offline |
| F-14 | Persetujuan privasi | P0 | Tidak ada pelacakan sebelum pemain memilih |
| F-15 | Album Anak Kucing dan Dermaga | P0 | Anak kucing yang ditemukan muncul di dermaga dan tetap ada setelah game dibuka ulang |
| F-16 | Aksesibilitas dan dua bahasa | P0 | Semua opsi bagian 14 berfungsi, tidak ada teks terpotong di layar 360 dp |
| F-17 | Surat Harian | P1 | Berganti sesuai tanggal lokal dan berjalan offline |
| F-18 | Meluncur Bebas | P1 | Bisa keluar kapan saja tanpa kehilangan ikan |
| F-19 | Mode foto dan bagikan | P1 | Gambar potret tersimpan tanpa HUD |
| F-20 | Simpanan cloud | P1 | Konflik diselesaikan tanpa menghapus progres tertinggi |
| F-21 | Misi Ikuti Pemandu dan Foto Alam | P1 | Memakai format data misi yang sama dengan F-06 |
| F-22 | Dunia 4 dan 5 | P2 | Diunduh terpisah dari paket awal |

---

## 16. Kebutuhan teknis

### Rekomendasi: Unity 6 LTS dengan URP

Alasannya: kinerja 3D dan shader air di ponsel kelas menengah, getar haptik, serta SDK iklan dan pembelian yang matang. Prototipe juga dibuat di Unity supaya hasil tuning gerak langsung terpakai.

Alternatifnya Three.js dengan Capacitor. Pilih ini bila game harus bisa dimainkan dari tautan web, dengan risiko kinerja lebih rendah di Android murah.

### Komponen utama

| Komponen | Tanggung jawab |
|---|---|
| `GlideController` | State gerak: `Surf`, `Launch`, `Glide`, `Dive`, `Swoop`, `Land` |
| `RouteSystem` | Spline, lebar koridor, cabang, angin pengembali |
| `ChunkStreamer` | Memuat potongan medan di depan dan melepas yang di belakang |
| `MissionRunner` | Membaca data misi, memeriksa tujuan, menghitung hadiah |
| `FeedbackBus` | Menerima kejadian lalu memicu visual, suara, getar, dan kamera |
| `CatAnimator` | Animasi dasar ditambah gerak prosedural telinga, ekor, dan bulu |
| `SaveService` | Simpanan lokal berversi dengan penulisan atomik |

Contoh data misi:

```json
{
  "id": "w1_m03",
  "type": "delivery",
  "world": "sungai_pagi",
  "chunks": ["start_a", "bend_wide", "falls_big", "ancient_tree", "calm_end"],
  "recipient": "berang_tua",
  "optionalGoal": { "type": "smooth_landing", "count": 5 },
  "secretId": "kitten_oyen",
  "baseReward": 120
}
```

### Anggaran kinerja

Perangkat acuan bawah: Android dengan RAM 4 GB dan GPU setara Adreno 610.

| Metrik | Target |
|---|---|
| Frame rate | 60 fps di kelas menengah, minimal stabil 30 fps di perangkat acuan bawah |
| Draw call | ≤ 150 |
| Segitiga di layar | ≤ 200 ribu (Moci ≤ 12 ribu) |
| Memori | ≤ 900 MB |
| Ukuran unduhan awal | ≤ 150 MB |
| Waktu sampai bisa bermain | ≤ 5 detik di kelas menengah |
| Sesi bebas crash | ≥ 99,5% |
| Suhu | Tidak turun di bawah 30 fps setelah 20 menit bermain |

### Kepatuhan

| Kewajiban | Ketentuan |
|---|---|
| **Target API Google Play** | Aplikasi baru dan pembaruan wajib menargetkan Android 16 (API 36), berlaku sejak 31 Agustus 2026 [[1]](#sumber) |
| **Halaman memori 16 KB** | Wajib untuk aplikasi yang menargetkan Android 15 ke atas. Mulai 1 Februari 2027, pembaruan yang tidak mendukungnya tidak bisa dirilis [[2]](#sumber). Periksa juga setiap SDK iklan dan plugin native |
| **Pelacakan iklan di iOS** | Minta izin App Tracking Transparency sebelum melacak. Game berjalan normal bila ditolak |
| **Data pribadi** | Tanpa akun pada 1.0, data minimum, tersedia permintaan penghapusan |
| **Anak dan rating usia** | Isi kuesioner rating di setiap store. Aturan Indonesia (UU PDP, PP Tunas, rating IGRS) dan aturan anak di negara tujuan **belum diverifikasi untuk PRD ini** dan perlu dicek ahli hukum sebelum soft launch |

---

## 17. Metrik keberhasilan

**Metrik utama:** misi selesai per pemain aktif per hari. Angka ini naik hanya bila pemain menikmati gerakannya dan ingin melanjutkan.

| Metrik | Batas minimum lanjut | Target | Acuan pasar 2026 |
|---|---|---|---|
| Retensi D1 | 25% | ≥ 30% | Median sekitar 22% [[4]](#sumber), kuartil atas sedikit di atas 30% [[3]](#sumber) |
| Retensi D7 | 5% | ≥ 7% | Median sedikit di bawah 4%, kuartil atas 6–7% [[3]](#sumber) |
| Retensi D30 | 1% | ≥ 1,8% | Median 0,69–0,79%, kuartil atas 1,6–1,8% [[3]](#sumber) |
| Panjang sesi rata-rata | 4 menit | ≥ 5 menit | Kuartil atas sekitar 5,2 menit [[3]](#sumber) |
| Waktu main per hari | 12 menit | ≥ 22 menit | Kuartil atas 22–24 menit [[3]](#sumber) |
| Misi pertama selesai | 85% | ≥ 92% | Target internal |
| Misi diulang secara sukarela | 10% | ≥ 20% | Target internal |
| Pemain yang menonton iklan berhadiah per hari | 20% | ≥ 35% | Target internal |

Acuan pasar mencakup **semua genre game mobile**, karena angka khusus game meluncur tidak ditemukan. Biaya akuisisi rata-rata global dilaporkan US$0,56 per instalasi, naik 30% dalam setahun [[5]](#sumber). Uji biaya akuisisi sejak Tahap 2 dengan video gameplay asli sebelum membuat 30 misi.

### Event analitik P0

| Event | Properti utama |
|---|---|
| `tutorial_step` | langkah, waktu, petunjuk muncul atau tidak |
| `mission_start` | id misi, percobaan ke-, level alat |
| `mission_complete` | durasi, jejak kaki, cabang yang dipilih, porsi waktu di udara |
| `mission_quit` | posisi di jalur (%), alasan terakhir yang tercatat |
| `landing` | jenis pendaratan, kecepatan (diringkas per misi) |
| `guide_shown` | id misi, tingkat panduan, posisi |
| `upgrade_buy`, `cosmetic_equip` | item, level, harga |
| `ad_reward`, `iap_purchase` | penempatan, produk, hasil |
| `performance_sample` | fps rata-rata, model perangkat, id misi |

`mission_quit` dan `guide_shown` dipetakan ke posisi jalur untuk menemukan bagian yang membosankan atau membingungkan.

---

## 18. Keputusan yang masih terbuka

| # | Pertanyaan | Rekomendasi | Diperlukan sebelum |
|---|---|---|---|
| 1 | Unity atau web (Three.js)? | Unity 6 LTS | Tahap 1 |
| 2 | Siapa yang mengerjakan, dan berapa orang? | Tentukan dulu; jadwal bertanggal baru bisa disusun setelah ini | Tahap 1 |
| 3 | Apakah anak di bawah 13 tahun termasuk target? | Tidak, tetapi siapkan alur ramah anak karena visualnya menarik bagi mereka | Tahap 2 |
| 4 | Nama final game dan karakter? | "Sluncur" dan "Moci" sebagai nama kerja; periksa merek dagang dan ketersediaan di store | Tahap 3 |
| 5 | Aset dibuat sendiri, dibeli, atau dipesan? | Moci dan paralayang dipesan khusus; lingkungan boleh memakai aset berlisensi yang disesuaikan | Tahap 2 |

---

## 19. Tahapan pengembangan

Tahap berikutnya hanya dimulai bila syarat lulus terpenuhi.

| Tahap | Isi | Syarat lulus |
|---|---|---|
| **1. Uji rasa** | Medan kotak abu-abu, kapsul bertelinga, gerak air dan udara, kamera | 7 dari 10 penguji meminta main lagi tanpa ditawari |
| **2. Potongan vertikal** | Dunia 1 dengan 3 misi, Moci final, air, suara, dan getar | F-01 sampai F-05 lulus, 30 fps stabil di perangkat acuan bawah |
| **3. Alpha** | Dunia 1 lengkap (10 misi), ekonomi, dermaga, simpanan | Pemain menamatkan dunia 1 tanpa bug penghalang |
| **4. Beta** | 30 misi, monetisasi, analitik, dua bahasa | Semua P0 lulus, bebas crash ≥ 99,5% |
| **5. Soft launch** | Rilis terbatas, uji A/B, tuning | Metrik bagian 17 tercapai |
| **6. Rilis global** | Peluncuran penuh, lalu dunia 4 dan 5 | – |

**Bila Tahap 1 gagal,** ulangi tuning gerak atau hentikan proyek. Grafis dan konten tidak akan menyelamatkan gerakan yang tidak enak.

### Urutan pemangkasan

Bila waktu atau dana kurang, potong dari atas: iklan sela, Surat Harian, simpanan cloud, mode foto, dunia 3, lalu pohon peningkatan. **Jangan memotong** rasa gerak, umpan balik bagian 10, atau animasi Moci.

---

## 20. Risiko

| Risiko | Dampak | Mitigasi |
|---|---|---|
| Gerakan terasa biasa saja | Fatal | Tahap 1 khusus menguji rasa sebelum membuat aset |
| Jalur bebas membuat pemain tersesat | Tinggi | Panduan bertingkat, peta panas `guide_shown` |
| Tanpa game over terasa hambar | Tinggi | Tantangan opsional, rute rahasia, kombo; dipantau lewat tingkat pengulangan misi |
| Air dan kabut berat di ponsel murah | Tinggi | Uji di perangkat acuan sejak Tahap 2, sediakan tiga tingkat kualitas |
| Mual karena gerak kamera | Sedang | Batas miring 8°, opsi "Kurangi gerakan" |
| Konten habis terlalu cepat | Sedang | Potongan medan modular, Surat Harian, Meluncur Bebas |
| Terlalu mirip game referensi | Sedang | Identitas orisinal di bagian 2, tinjauan aset sebelum rilis |
| Iklan tidak sesuai isi game | Sedang | Semua materi iklan direkam dari gameplay asli |

---

## Sumber

Diakses 25 Desember 2026.

1. [Android Developers: persyaratan target API Google Play](https://developer.android.com/google/play/requirements/target-sdk)
2. [Android Developers: dukungan ukuran halaman 16 KB](https://developer.android.com/guide/practices/page-sizes)
3. [GameDev Reports: ringkasan benchmark GameAnalytics 2026](https://gamedevreports.substack.com/p/gameanalytics-mobile-and-pc-game) (16.262 game mobile)
4. [Game Growth Advisor: benchmark KPI game mobile 2026](https://gamegrowthadvisor.com/blog/2026-03-17-mobile-game-kpis-benchmarks-2026/)
5. [GameDev Reports: ringkasan Adjust Gaming App Insights 2026](https://gamedevreports.substack.com/p/adjust-gaming-app-insights-report)
6. [App Store: Surf Evolution](https://apps.apple.com/ca/app/surf-evolution/id6759137551)
7. [AppSpy: ulasan Time Surfer](https://www.appspy.com/review/6631/time-surfer)

Sumber 3, 4, dan 5 adalah ringkasan pihak ketiga, bukan laporan aslinya. Angka tanpa sumber di dokumen ini adalah usulan desain yang perlu diuji.
