# PRD: Fitur Standar Game

Pelengkap [PRD.md](jalan-raya.md). Dokumen itu mengatur cara bermain, dokumen ini mengatur semua yang ada **di sekitar** permainan: menu, login, achievement, pengaturan, privasi, dan operasional.

| | |
|---|---|
| Versi | 0.1, 23 Desember 2026 |
| Prioritas | **MVP** = wajib sebelum uji tertutup, **1.0** = wajib sebelum rilis publik, **Nanti** = setelah rilis |

---

## Yang sudah ada di game (24 Desember 2026)

Semua berjalan tanpa internet, tersimpan di perangkat. Fitur online sudah ada di kode tapi belum aktif: perlu pendaftaran Firebase dan server ([online.md](online.md)).

| Fitur | Isi sekarang | Belum |
|---|---|---|
| Achievement | 20 prestasi berhadiah koin, disesuaikan dengan isi game saat ini (daftar di `Domain/Progress/Achievements.cs`, bukan tabel di bagian 4) | Sambungan ke Play Games / Game Center |
| Misi harian | 3 dari 10 misi, berganti tiap tanggal di perangkat, koin langsung masuk | - |
| Garasi | 5 warna truk, 3 klakson, 2 supir (Pak Budi, Bu Sari), 4 peningkatan, Surat Tugas Darurat (3 kali bebas tilang) | Mobil baru yang dibeli |
| Peringkat | 5 waktu tercepat per level dan total bintang, waktu yang mustahil ditolak; peringkat online (Android) | Mengaktifkan server |
| Pemain | Tamu dengan nama sendiri; login Google, keluar, dan hapus akun (Android) | Cloud save |
| Kabar | Pengumuman dari panel game dan notifikasi (Android) | Mengaktifkan server |

Harga: warna 300, klakson 400 dan 500, supir 700, tangki 800, turbo 1.200, bemper 1.500, ban hujan 1.500, surat 400.

## 1. Prinsip

1. **Main dulu, login belakangan.** Pemain baru sudah menyetir dalam 60 detik setelah membuka game, tanpa membuat akun.
2. **Semua fitur inti jalan offline.** Tanpa internet, pemain tetap bisa main, menyimpan, dan membuka achievement.
3. **Progres tidak boleh hilang.** Jika ada konflik, pemain yang memilih, bukan game.
4. **Data sesedikit mungkin.** Tidak meminta nama, nomor HP, lokasi, atau kontak.

## 2. Peta layar

```
Splash ─→ Persetujuan & usia (sekali) ─→ Misi 1 / tutorial (sekali)
                                                  │
                                                  ▼
                       ┌──────────────── MENU UTAMA ────────────────┐
                       │          │           │          │          │
                   Pilih map   Garasi   Achievement  Peringkat  Pengaturan
                       │                                            │
                   Pilih misi                              Suara · Kontrol · Grafis
                       │                                   Akun · Privasi · Bantuan
                   Mengemudi ⇄ Jeda
                       │
                     Hasil ─→ Ulangi / Misi berikutnya / Menu
```

```
┌──────────────────────────────────────────────────────────┐
│ [Foto] Sopir Baru      ★ 12     Koin 1.250          [⚙]  │
│                                                          │
│                    (mobil di garasi)                     │
│                                                          │
│ [Achievement 4/20]                      ┌──────────────┐ │
│ [Peringkat]  [Garasi]                   │    ANTAR!    │ │
│                                         └──────────────┘ │
└──────────────────────────────────────────────────────────┘
```

Tombol **Antar!** langsung membuka misi berikutnya yang belum selesai.

## 3. Login dan simpan progres

Google memisahkan dua hal yang sering dianggap sama:

| | Play Games | Masuk dengan Google |
|---|---|---|
| Fungsi | Achievement dan peringkat | Menyimpan progres antar perangkat |
| Cara masuk | Otomatis saat game dibuka, tanpa tombol | Pemain menekan tombol |
| Wajib? | Tidak | Tidak |
| Prioritas | **MVP** | **1.0** |

Play Games v2 [tidak boleh dipakai sebagai login utama](https://developer.android.com/games/pgs/migration_overview), dan game baru tidak bisa lagi terbit dengan versi lama (v1).

### Jenis pemain
- **Tamu** (default): progres di perangkat ini saja.
- **Tersambung**: progres tersimpan di cloud. Android memakai Google. iOS memakai Google dan Apple, karena Apple [mewajibkan pilihan login setara yang menjaga privasi](https://developer.apple.com/app-store/review/guidelines/) jika ada login Google.

Ajakan menyambungkan akun muncul sekali, setelah pemain mengumpulkan 9 bintang: *"Simpan progresmu supaya tidak hilang saat ganti HP?"* Bisa ditolak, dan selalu tersedia di Pengaturan.

### Jika progres di HP dan cloud berbeda
Game menampilkan keduanya dan pemain memilih. Google juga [menyarankan cara ini](https://developer.android.com/games/pgs/savedgames).

```
┌──────────────── Pilih progres ────────────────┐
│   HP INI                     CLOUD            │
│   ★ 12 · 1.250 koin          ★ 34 · 8.900 koin│
│   Hari ini, 07.12            Kemarin, 19.40   │
│   [Pakai yang ini]           [Pakai yang ini] │
└───────────────────────────────────────────────┘
```

Progres yang tidak dipilih disimpan sebagai cadangan selama 30 hari.

### Keluar dan hapus akun
- **Keluar**: progres terakhir tetap ada di perangkat.
- **Hapus akun**: menghapus akun dan data cloud, dengan konfirmasi dua langkah.
- Google Play [mewajibkan](https://support.google.com/googleplay/android-developer/answer/13327111) jalur hapus akun **di dalam game dan lewat halaman web**. Apple mewajibkannya di dalam aplikasi.

## 4. Achievement

Syarat dari [Google](https://developer.android.com/games/pgs/quality): minimal 10 yang terlihat, minimal 4 bisa diraih dalam satu jam pertama, nama dan ikon unik, dan semuanya bisa dicapai. Google juga menyarankan tidak lebih dari satu dalam 5 menit pertama.

Daftar ini sama dengan `Achievements.cs`. Setiap prestasi meminta hal yang berbeda, supaya satu perjalanan bagus tidak membuka separuh daftar. Kolom terakhir adalah perkiraan perjalanan ke berapa prestasi itu terbuka, dari simulasi 1.500 pemain dengan rata-rata dari satu save asli (8 pengantaran).

| Nama | Syarat | Koin | Pemain biasa | Anak, Mode Mudah |
|---|---|---|---|---|
| Hari Pertama | Antar 1 kali | 50 | 1 | 1 |
| Garasi Baru | Beli sesuatu di garasi | 50 | 1 | 1 |
| Bintang Tiga | Raih ★★★ | 100 | 3 | 2 |
| Penakluk Badai | Tembus badai, tidak ada yang tumpah | 150 | 3 | 2 |
| Jalan Rusak? Aman! | 10 detik di atas 60 km/jam di jalan rusak, tidak ada yang tumpah | 100 | 3 | 7 |
| Kolektor Warna | Punya semua warna truk | 300 | 4 | 4 |
| Siap, Pak! | Menepi saat dikejar polisi | 50 | 5 | 31 |
| Keliling Sukamaju | Selesaikan kelima level | 300 | 5 | 5 |
| Rapi Jali | 3 kali tanpa tumpah | 100 | 6 | 3 |
| Nyaris! | 15 kali salip mepet | 100 | 6 | 30 |
| Sapu Bersih | 350 koin dalam satu perjalanan | 150 | 6 | 14 |
| Tepat Waktu | 5 kali tiba sebelum target | 100 | 9 | 13 |
| Dapur Berjalan | Antar 10 kali | 150 | 10 | 10 |
| Menit Terakhir | Tepat waktu dengan sisa paling banyak 3 menit game | 100 | 10 | 10 |
| Teman Lampu Merah | Berhenti di 10 lampu merah | 100 | 16 | 9 |
| Montir Andalan | Pasang semua peningkatan | 500 | 18 | 19 |
| Kenyang Semua | Antar 2.000 ompreng | 300 | 24 | 22 |
| Langganan Bintang | ★★★ di kelima level | 500 | 44 | 23 |
| Pahlawan Gizi | Antar 50 kali | 500 | 50 | 50 |
| Warga Teladan | 5 kali berturut-turut tanpa menerobos lampu merah | 200 | Hanya kalau tertib | 5 |

Id prestasi tersimpan di save dan tidak boleh diganti. Kalau syarat dinaikkan, yang sudah diraih tetap milik pemain.

**Misi harian:** tiga per hari, satu dari tiap kelompok, supaya tidak selesai sekaligus oleh hal yang sama: **Antar** (antar 2 kali, tepat waktu 2 kali, 150 ompreng, atau antar saat hujan), **Hati-hati** (tanpa tumpah, ★★★, atau 2 lampu merah), dan **Di jalan** (300 koin, 3 salip mepet, atau 5 turbo).

**Aturan teknis**
- Game mencatat achievement sendiri, lalu mengirimnya ke Play Games (Android) atau Game Center (iOS). Tamu, pemain offline, dan PC tetap mendapatkannya.
- Yang diraih saat offline dikirim ketika internet kembali.
- Kemajuan bertahap dikirim di akhir misi, bukan setiap kejadian.
- Notifikasi muncul di layar hasil, bukan saat menyetir.

## 5. Pengaturan

Perubahan langsung terasa tanpa tombol "Simpan". Pengaturan juga bisa dibuka dari menu jeda.

### Suara
| Pengaturan | Default |
|---|---|
| Volume utama | 100% |
| Musik dan radio | 70% |
| Mesin dan jalan | 80% |
| Efek (klakson, ompreng, tabrakan) | 100% |
| Suara menu | 80% |
| Bisukan semua | Mati |

Musik game berhenti jika pemain sedang memutar musik dari aplikasi lain. Semua suara berhenti saat ada telepon.

### Kontrol
| Pengaturan | Pilihan | Default |
|---|---|---|
| Setir | Tombol, setir virtual, miringkan HP | Tombol |
| Kepekaan setir | 50-150% | 100% |
| Ukuran dan transparansi tombol | 80-140%, 20-100% | 100%, 60% |
| Tukar sisi kiri dan kanan | Ya, tidak | Tidak |
| Gas otomatis | Ya, tidak | Tidak |
| Bantuan rem dan anti-selip | Ya, tidak | Ya |
| Getaran | Mati, lemah, kuat | Kuat |
| Tombol keyboard (PC) | Bisa diganti | W A S D |

### Grafis
| Pengaturan | Pilihan | Default |
|---|---|---|
| Kualitas | Hemat, seimbang, tinggi | Dipilih sesuai kemampuan HP |
| Batas FPS | 30, 60 | Sesuai kualitas |
| Guncangan kamera | Ya, tidak | Ya |
| Layar penuh dan resolusi (PC) | - | Layar penuh |

### Lainnya
- **Bahasa**: Inggris (default) dan Indonesia, dipilih di Pengaturan dari layar awal. Semua teks ada di `Domain/Localization/Strings.cs`. Papan nama dan tulisan di dunia game tetap bahasa Indonesia karena latarnya Indonesia.
- **Satuan**: km/jam, mph.
- **Notifikasi**: mati sampai pemain mengizinkan.
- **Akun**: sambungkan, keluar, hapus akun.
- **Privasi**: ubah persetujuan iklan dan analitik, kebijakan privasi.
- **Bantuan**: cara main, ulangi tutorial, hubungi kami, versi game.
- **Tentang**: kredit, lisensi pihak ketiga, dan keterangan bahwa game ini bukan produk resmi pemerintah.
- **Reset progres**: dengan konfirmasi dua langkah.

## 6. Jeda dan gangguan

| Kejadian | Yang terjadi |
|---|---|
| Tombol jeda atau tombol Back | Menu jeda: Lanjut, Ulangi, Pengaturan, Keluar misi |
| Telepon masuk atau pindah aplikasi | Otomatis jeda |
| Kembali ke game | Hitung mundur 3 detik sebelum mobil bergerak |
| Aplikasi ditutup saat misi | Misi dianggap batal tanpa penalti |
| Tombol Back di menu utama | Konfirmasi keluar |
| Gamepad terputus | Otomatis jeda |

## 7. Tutorial

Tutorial adalah misi 1 itu sendiri, tanpa layar teks panjang.

1. Panah menunjuk tombol **Gas**. Mobil mulai berjalan.
2. Tikungan pertama mengenalkan setir.
3. Polisi tidur mengenalkan ompreng yang bisa tumpah.
4. Lampu merah mengenalkan Bonus Tertib.
5. Garis kuning di depan sekolah mengenalkan cara berhenti.

Setiap petunjuk hilang begitu dilakukan. Tutorial bisa dilewati dan diulang.

## 8. Alasan untuk kembali bermain

| Fitur | Isi | Prioritas |
|---|---|---|
| **Pesanan harian** | 3 misi acak, ganti setiap pukul 00.00 waktu perangkat | 1.0 |
| **Hadiah harian** | Koin bertambah selama 7 hari. Terlewat sehari tidak mengulang dari awal | 1.0 |
| **Peringkat** | Waktu terbaik per misi, dan total ★ | 1.0 |
| **Statistik** | Total ompreng, jarak, pelanggaran, rekor | 1.0 |
| **Notifikasi** | Maksimal 1 per hari, tidak pada pukul 21.00-07.00 | 1.0 |
| **Bagikan hasil** | Gambar hasil misi untuk media sosial | Nanti |
| **Event musiman** | Ramadan, 17 Agustus, libur sekolah | Nanti |

Peringkat menolak waktu yang mustahil, yaitu lebih cepat dari kecepatan maksimum mobil di rute itu.

## 9. Iklan dan pembelian

| Jenis | Aturan |
|---|---|
| Iklan berhadiah | Dipilih sendiri oleh pemain: gandakan koin, atau isi bensin saat habis. Maksimal 8 per hari |
| Iklan sela | Tidak ada di 1.0 |
| Tanpa iklan | Sekali beli. Hadiah iklan langsung diberikan tanpa menonton |
| Paket koin | Tidak ada di 1.0, supaya ekonomi terbukti seimbang dulu |
| Pulihkan pembelian | Wajib ada di Pengaturan |

**Tidak akan dipakai**: loot box, sistem energi yang menghalangi bermain, iklan saat menyetir, dan hitung mundur palsu.

## 10. Privasi, usia, dan aturan

| Kebutuhan | Keputusan | Prioritas |
|---|---|---|
| Kebijakan privasi | Ada di game dan halaman toko | MVP |
| Formulir Data safety di Play Console | Sesuai data yang benar-benar dikirim SDK | MVP |
| Layar usia netral | Tanggal lahir tidak diisi otomatis dan tidak mengarahkan jawaban | 1.0 |
| Pemain di bawah umur | Tanpa iklan personal dan tanpa analitik iklan | 1.0 |
| Persetujuan iklan | Ditanya sebelum iklan pertama, bisa diubah kapan saja | 1.0 |
| Rating usia | Isi kuesioner IARC di Play Console | MVP |

**Risiko: game bertema sekolah bisa dianggap menarik bagi anak.** Jika target usia mencakup anak, Google [mewajibkan](https://support.google.com/googleplay/android-developer/answer/12918983) iklan untuk anak memakai SDK yang tersertifikasi, dan [layar usia netral](https://support.google.com/googleplay/android-developer/answer/9285070) untuk audiens campuran. Pilih SDK iklan yang memenuhi syarat ini sejak awal.

**IGRS (rating game Indonesia) sedang tidak pasti.** Komdigi [menunda penerapannya pada April 2026](https://katadata.co.id/amp/digital/teknologi/69e2365827af3/komdigi-tunda-sementara-igrs-sampai-investigasi-dugaan-data-bocor-selesai) dan [menargetkan aktif lagi pada 2026](https://www.metrotvnews.com/read/k8oCQjr0-kemkomdigi-pastikan-reaktivasi-igrs-rampung-2026). Cek statusnya lagi sebelum rilis.

## 11. Operasional

Bagian yang tidak terlihat pemain, tetapi membedakan game produksi dari prototipe.

| Fitur | Untuk apa | Prioritas |
|---|---|---|
| Pelaporan crash | Mengetahui HP mana yang bermasalah | MVP |
| Analitik dasar | Mengukur metrik di PRD bagian 13 | MVP |
| Migrasi save | Update tidak merusak progres lama | MVP |
| Pengaturan jarak jauh | Mengubah harga dan kesulitan tanpa update | 1.0 |
| Ajakan update | Memberi tahu versi baru, memaksa hanya jika versi lama rusak | 1.0 |
| Permintaan rating | Setelah ★★★ ketiga, bukan setelah gagal | 1.0 |
| Lapor masalah | Email berisi versi game dan tipe HP, tanpa data pribadi | 1.0 |

**Kejadian analitik minimum**: `tutorial_langkah`, `misi_mulai`, `misi_selesai` (bintang, ompreng, waktu), `misi_gagal` (alasan, posisi), `mobil_beli`, `upgrade_beli`, `iklan_ditonton`. Kejadian `misi_gagal` paling berharga karena menunjukkan bagian jalan yang terlalu sulit.

**Uji tertutup**: akun developer pribadi yang dibuat setelah 13 November 2023 [wajib punya 12 penguji selama 14 hari berturut-turut](https://support.google.com/googleplay/android-developer/answer/14151465) sebelum boleh rilis. Cek jenis akunmu, lalu kumpulkan penguji sejak awal. Mereka juga menjadi sumber data HP asli, yang saat ini belum kita punya.

## 12. Daftar suara

| Kelompok | Isi | Prioritas |
|---|---|---|
| Mobil | Mesin mengikuti kecepatan, rem, selip, klakson | MVP |
| Jalan | Suara ban berbeda untuk tiap permukaan, lubang | MVP |
| Ompreng | Beradu pelan, beradu keras, jatuh | MVP |
| Suasana | Burung pagi, pasar, lalu lintas, siswa bersorak | MVP |
| Menu dan hasil | Tombol, bintang, gagal, achievement | MVP |
| Musik | 1 lagu menu, 2 lagu mengemudi | MVP |
| Polisi | Sirene, peluit | MVP |
| Radio | Beberapa saluran dan penyiar | 1.0 |

**Suara ompreng adalah yang terpenting**: pemain harus bisa mendengar bahwa ia terlalu kasar tanpa melihat meter. Semua audio harus orisinal atau berlisensi komersial, dan bukti lisensinya disimpan.

## 13. Kriteria selesai

| ID | Fitur | Selesai jika | Prioritas |
|---|---|---|---|
| S-01 | Menu utama | Dari ikon sampai menyetir maksimal 3 ketukan | MVP |
| S-02 | Jeda | Semua kejadian di bagian 6 lulus, dan jam misi berhenti | MVP |
| S-03 | Pengaturan | Semua nilai tetap ada setelah game ditutup paksa | MVP |
| S-04 | Suara | Setiap volume bekerja sendiri, dan tidak ada suara setelah game ditutup | MVP |
| S-05 | Achievement | 20 achievement terbuka sesuai syarat, termasuk saat offline | MVP |
| S-06 | Play Games | Masuk otomatis. Jika gagal, game tetap normal tanpa pesan error | MVP |
| S-07 | Crash dan analitik | Crash uji muncul di dashboard | MVP |
| S-08 | Tutorial | Sama dengan F-12 di PRD utama | MVP |
| S-09 | Login Google | Progres pulih setelah pasang ulang di perangkat lain | 1.0 |
| S-10 | Konflik progres | Tidak ada progres yang hilang tanpa pilihan pemain | 1.0 |
| S-11 | Hapus akun | Data cloud terhapus lewat game dan lewat web | 1.0 |
| S-12 | Iklan dan pembelian | Hadiah diberikan tepat sekali, dan pembelian bisa dipulihkan | 1.0 |
| S-13 | Persetujuan | Tidak ada SDK iklan yang aktif sebelum persetujuan | 1.0 |
| S-14 | Peringkat | Waktu mustahil ditolak | 1.0 |

## 14. Penempatan di kode

Mengikuti ARCHITECTURE.md. Setiap layanan luar disembunyikan di balik interface, sehingga SDK bisa diganti dan PC tetap berjalan tanpa layanan Google.

| Fitur | Domain | Data atau platform | Presentation |
|---|---|---|---|
| Achievement | `AchievementTracker` | `IAchievementPlatform` → Play Games, Game Center, kosong (PC) | `AchievementsViewModel` |
| Pengaturan | `GameSettings` | `ISettingsRepository` → JSON | `SettingsViewModel` |
| Akun | `PlayerAccount` | `IAccountService` | `AccountViewModel` |
| Cloud save | `ProgressConflict` | `ICloudSave` | `ConflictViewModel` |
| Iklan | `RewardOffer` | `IRewardedAds` | - |

## 15. Urutan pengerjaan

| Langkah | Isi | Alasan |
|---|---|---|
| 1 | Suara, menu jeda, pengaturan | Paling cepat membuat prototipe terasa seperti game, tanpa layanan luar |
| 2 | Menu utama, tutorial, achievement lokal | Pemain baru bisa main tanpa penjelasan |
| 3 | Play Games, crash, analitik | Butuh akun Play Console. Diperlukan untuk uji tertutup |
| 4 | Login Google, cloud save, hapus akun | Butuh backend dan halaman web |
| 5 | Peringkat, pesanan harian, iklan, pembelian | Hanya berguna jika permainannya sudah terbukti disukai |

Lampu merah, polisi, bensin, dan koin dari PRD utama dikerjakan di antara langkah 1 dan 2, karena beberapa achievement bergantung padanya.

## 16. Keputusan yang masih terbuka

| # | Pertanyaan | Saran | Catatan |
|---|---|---|---|
| 1 | Backend akun dan cloud save? | Unity Authentication + Cloud Save | Dirancang untuk Android, iOS, dan PC sekaligus. Bandingkan harga dan dukungan PC dengan Firebase sebelum langkah 4 |
| 2 | Akun Play Console pribadi atau organisasi? | Organisasi, jika studionya berbadan hukum | Aturan 12 penguji ditujukan untuk akun pribadi |
| 3 | Target usia resmi? | 13 tahun ke atas | Menentukan aturan iklan dan data |
| 4 | Sumber musik dan suara? | Pustaka berlisensi untuk MVP, komponis untuk 1.0 | Perlu anggaran |
