# Game motor dan peta bebas

Hasil dari NARIK (simulator ojek online, Android mendatar, Unity 6.3, URP): naik motor di peta berbukit yang jalannya bercabang, terima order, jemput, antar, 3-7 menit sekali main. Kode acuan: `acuan/motor/`. Setir tombol untuk mobil, polisi, dan cuaca ada di [jalan-raya.md](jalan-raya.md). Rumus bertanda **R** ada di kerangka (`Core/Rumus.cs`, `Core/RoadGraph.cs`) beserta tesnya.

Isi: [Yang diminta](#yang-diminta-pengguna) · [Gerak motor](#gerak-motor) · [Orang di atas motor](#orang-di-atas-motor) · [Dua kamera](#dua-kamera) · [Jaringan jalan dan GPS](#jaringan-jalan-dan-gps) · [Tanah berbukit](#tanah-berbukit) · [Lalu lintas](#lalu-lintas-di-jalan-bercabang) · [Sesi pas waktu](#sesi-yang-pasti-pas-waktunya) · [Kejadian](#kejadian-acak-yang-adil) · [Uang](#uang-tanpa-jalan-buntu) · [Bot](#bot-dan-skenario) · [Peta kode](#peta-kode)

## Yang diminta pengguna

- Unity, Android dulu, sekali main 3-7 menit. Peta berkelok dan berbukit, hujan badai, bensin habis, ban bocor, servis, macet.
- Realistis, dengan dua pandangan: **drone** dan **mata driver**, bisa diganti saat jalan.
- **Motor bisa mundur, dengan kaki.** Saat berhenti atau pelan tanpa gas, kaki turun menapak. Versi pertama tidak punya keduanya dan langsung diminta.
- Tulisan di layar tidak boleh saling menimpa (kartu tawaran pernah begitu).
- Sepatu dan helm harus detail: tali, jahitan, sol berlapis, visor bening. Motor juga: alur ban, cakram, tekstur jok, logam, kaca lampu beralur dengan reflektor. Kerjakan sejak versi pertama; memakai Blender dibolehkan.

## Gerak motor

Kinematik: posisi dihitung sendiri, tanah dibaca dua sinar ke bawah (depan dan belakang, jarak 1,24 m). Tidak memakai `WheelCollider`; motor fisika penuh gampang jatuh dan sulit disetel.

**Belok** (**R** `BikeTurnRate`): `ω = min(v / R, a / v)`, R = putaran terkecil 2,1 m, a = tarikan samping 6,6 m/dtk² × cengkeraman. Keduanya bertemu di `√(a·R)` = 13 km/jam.

| Laju | 10 | 20 | 40 | 60 km/jam |
|---|---|---|---|---|
| Laju putar | 76°/dtk | 68 | 34 | 23 |
| Jari-jari | 2,1 m | 4,7 | 19 | 42 |
| Rebah | 20° | 34° | 34° | 34° |

- **Rebah** (**R** `LeanDegrees`): `atan(v·ω/g)`. Dihitung dari laju putar yang benar-benar terjadi, bukan dari jempol; kalau dari jempol, motor rebah di tempat.
- Laju putar mengejar sasaran `7,5 - 0,13·v` per detik, jadi makin kencang makin berat. Rebah 9 per detik.
- Tenaga: `a = min(4,3, P/v) - 0,14 - hambatan·v²`, hambatan = `P/v_maks³` supaya laju tertinggi pas tanpa pembatas. Tanjakan `9,8·sin θ × 1,45`: dilebihkan supaya terasa berat.
- Turunan panjang memanaskan rem. Panas naik menurut `rem × laju × kecuraman`, dan daya rem bisa tinggal 40 %. Ini membuat turunan jadi tantangan, bukan hadiah.
- Basah: cengkeraman 0,64. Luar aspal 0,68. Ban bocor 0,7 dan melawan di atas 20 km/jam.

**Bantuan jalan** (mode Santai): incar `0,75·v` meter di depan (3-11 m) sepanjang garis GPS, bobot `0,82 × (1 - |setir|)`. Setelah 0,6 detik tanpa setir, pelan-pelan kembali ke lajur kiri. Tanpa disentuh motor tetap di jalan 97 % waktu, tetapi **tidak** belok sendiri di persimpangan.

**Mentok harus bisa lepas.** Di bawah 1,2 m/dtk dengan gas ditekan, izinkan berputar 0,57 rad/dtk (kaki turun). Tanpa ini motor yang menempel pagar terkunci karena `v / R` = 0.

**Mundur**: berhenti dulu, baru 1,15 m/dtk. Setir dibalik (`ω = -setir·v·0,47`), periksa tanah di belakang (beda tinggi di bawah 0,55 m), dan penumpang tidak boleh dijemput selagi mundur.

**Tombol "Kembali ke jalan"** muncul setelah 3 detik gas tanpa gerak. Taruh motor di titik **kosong** pertama di sepanjang lajur, bukan di titik terdekat: versi pertama menaruhnya di tempat yang sama dan pemain terjebak berulang.

## Orang di atas motor

- Pose duduk dasar dari Rocketbox, lalu dua ruas lengan dan kaki dihitung (hukum cosinus): tangan ke gagang **yang ikut berputar dengan setang**, kaki ke pijakan. Pose rekaman saja membuat tangan lepas saat belok.
- Kaki turun: sinar ke tanah di samping motor, telapak rata mengikuti kemiringan jalan, badan turun 4,5 cm. Bobotnya 0..1 menurut laju (penuh di bawah 0,2 m/dtk, nol di atas 2,1) dan digeser 7 per detik supaya tidak melompat.
- Mundur: langkah 0,64 m, tiap kaki menapak 62 % dari langkahnya lalu diangkat 12 cm, kiri dan kanan selisih setengah.
- Di mata driver, kepala dan visor disembunyikan dengan `ShadowsOnly` supaya bayangannya tetap ada.
- Kepala menoleh ke arah belok sampai 17° sebelum motor ikut berputar.
- Penumpang memakai jalur yang sama dengan sasaran tangan dan kaki sendiri.
- Orang yang dilihat pemain dari dekat setiap detik (driver) tidak disederhanakan. Penumpang dan warga boleh.

## Dua kamera

| | Drone | Mata driver |
|---|---|---|
| Letak | 11,5 m + 0,17·v di belakang, naik 36° | jok + 0,69 m ke atas, 0,15 m ke depan |
| Sudut pandang | 50° + 0,28·v | 82° + 0,22·v |
| Rebah | tidak ikut | 55 % dari rebah motor |
| Arah | menyusul 1,9 per detik + 0,07·v, menatap 0,24·v ke depan | tunduk 17°, tanjakan ikut 55 % |
| Batas dekat | 0,3 m | 0,1 m |

- Pindah kamera 0,38 detik dengan `SmoothStep`. Potong langsung hanya saat motor dipindah.
- Drone menembakkan bola 0,35 m dari motor ke kamera supaya tidak masuk bangunan atau bukit.
- Mata driver sengaja tidak ikut rebah penuh supaya cakrawala tidak terlalu miring. Angka 55 % belum dinilai pengguna di HP; sediakan "Kurangi guncangan" di pengaturan.
- HUD dipasang ulang tiap ganti kamera. Di mata driver, spidometer pindah supaya tidak menutupi setang.

## Jaringan jalan dan GPS

Satu data (**R** `RoadGraph`) dibaca oleh mesh jalan, tanah, bangunan, lalu lintas, GPS, dan peta mini. Peta Perbukitan: 20 simpul, 31 ruas, 8,58 km di 1 × 1 km, tanjakan paling curam 17 %.

- Peta ditulis tangan sebagai daftar simpul dan titik lewat, lalu dimuluskan `Through` (**R**, Catmull-Rom sentripetal). Titik dibuat berjarak sama 2 m, jadi posisi cukup satu pembagian.
- Tiga kelas: raya (lebar 9 m, 11 m/dtk), lokal (7 m, 9 m/dtk), gang (3,5 m, 5,5 m/dtk, tanpa mobil). Gang sebagai jalan pintas yang sempit dan berpolisi tidur memberi pilihan rute sungguhan.
- `Nearest` memakai petak 24 m. Memeriksa seluruh peta tiap langkah untuk puluhan kendaraan terlalu berat.
- Rute = Dijkstra atas **detik** (panjang / laju, ditambah macet dan 1,5 detik per simpang), bukan meter. Jalan yang ditutup dilewati. Bila tidak ada jalan lain, abaikan penutupan supaya pemain tidak buntu.
- Garis GPS digeser ke lajur kiri, dihaluskan dua kali, digambar 125 m ke depan. Hitung ulang setelah 1,1 detik berada lebih dari 17 m dari garis; langsung menghitung ulang membuat garis berkedip di simpang.
- Belokan yang diumumkan hanya di simpul bercabang tiga ke atas dan berubah lebih dari 28°. Tikungan biasa bukan belokan.
- Titik jemput: lingkaran selebar jalan (`2 × setengah lebar + 1,8`, minimal 6,2 m), berhasil bila laju di bawah 1,1 m/dtk selama 0,22 detik. Jadi pemain tidak perlu parkir presisi.

## Tanah berbukit

Tinggi tanah mengikuti jalan, bukan sebaliknya:
1. Rata-rata tinggi semua titik jalan berbobot `1/(d² + 30)²`, ditambah riak acak yang baru muncul 14 m dari jalan.
2. Potong di bawah badan jalan (12-42 cm lebih rendah), menyambung halus sampai 8 m dari tepi. Tanpa ini rumput menembus aspal di tanjakan.
3. Ratakan tapak tiap bangunan ke tinggi jalan di depannya.
4. Bangunan ditaruh menghadap jalan, ditolak bila lingkarannya menyentuh jalan lain atau bangunan lain. Pintu, titik berhenti, nama, dan jenisnya masuk ke data yang sama, jadi order mengambil tempat yang benar-benar ada.
5. Genangan ditaruh di titik terendah ruas, dan jalannya diturunkan 0,55 m di situ.

Fungsi validasi dijalankan tiap kali peta dibangun: tanjakan paling curam 17,5 %, jari-jari tikungan minimal 8 m, jarak ke penjual bensin, dan **semua tujuan tetap terhubung saat satu ruas mana pun ditutup**. Yang terakhir itu yang membuat longsor aman dari jalan buntu. Target 200 m ke penjual bensin belum tercapai (terjauh 338 m).

Bahan tanah memakai shader sendiri (`Shaders/AcuanGround.shader`: satu peta campuran + empat warna) karena shader Terrain bawaan URP tampil **putih** di OpenGL ES pada emulator.

## Lalu lintas di jalan bercabang

- Jaga jarak (**R** `FollowAcceleration`, IDM): satu rumus untuk mobil depan, garis stop, rintangan, dan pemain. Ambil celah terkecil. Celah tetapnya `(1,5 + 1,15·v) / √(1 - (v/v₀)⁴)`: 9 m pada 25 km/jam. Mobil 1,5 m/dtk², motor 2,4, rem 2,6.
- Kendaraan muncul 62-190 m dari pemain, dihapus di atas 215 m, 14-24 sekaligus. Motor berada di daftar lajurnya sendiri supaya bisa menyelip di kiri mobil.
- Lampu: arah berhadapan hijau bersama, 7 + 1,5 + 1 detik semua merah, satu putaran paling lama sekitar 20 detik. Sesi pendek tidak tahan lampu 60 detik.
- Simpang tanpa lampu: yang masuk duluan memegang simpang selama kira-kira waktu melintasnya.

Setiap "tunggu giliran" harus punya batas waktu; tanpa itu lalu lintas pasti macet total. Yang terjadi di NARIK:

| Kebuntuan | Jalan keluar |
|---|---|
| Mobil dan pemain sama-sama merasa yang lain di depan | setelah 1,6 detik mobil merayap 1,7 m/dtk selama 4 detik; sentuhan pelan itu tidak dihitung tabrakan |
| Dua arah bergantian di jalan setengah tertutup | abaikan giliran setelah 11 detik |
| Simpang dipegang mobil yang tidak bergerak | abaikan setelah 9 detik, keluaran penuh diabaikan setelah 14 |
| Mobil diam 40 detik, jauh atau di belakang pemain | hapus |

Hitungan menunggu harus **berkurang pelan** ketika mobil bergerak sedikit, bukan kembali ke nol. Mobil yang maju 10 cm lalu berhenti akan mengulang hitungan selamanya. Simpan juga alasan berhenti (`why`, `by`) di tiap mobil; tanpa itu mencari biang macet hanya menebak.

## Sesi yang pasti pas waktunya

"3-7 menit" dijamin hitungan, bukan harapan:
- Order baru berhenti ditawarkan di detik 225. Batas keras 379, ditambah layar pembuka dan hasil 41 detik = 7 menit.
- Panjang rute paling jauh = `(379 - waktu - 60) × laju rata-rata × 0,8`. Di bawah 170 m tidak ada tawaran lagi.
- Batas antar = `(panjang / laju × 1,25 + 14) × kesabaran pelanggan`. Laju diambil dari rata-rata pemain, bukan angka tetap.
- Hitung sebarannya dengan simulasi kecil sebelum menulis game (`acuan/motor/tools/sim_keseimbangan.py`, 20 ribu sesi per peta). Hasilnya 4:26 sampai 6:38. Permainan bot sungguhan 3:45-5:26 di luar layar pembuka dan hasil.

Simpanan sesi: waktu dan uang shift disimpan, order yang sedang diantar tidak. Lebih baik simpan juga ordernya, karena pemain HP sering terpotong telepon.

## Kejadian acak yang adil

Dijadwalkan di awal sesi oleh fungsi murni (`IncidentDirector`), bukan dadu tiap detik:
- Paling banyak satu besar (ban bocor, longsor, kecelakaan, pohon tumbang) dan dua kecil. Jarak minimal 35 detik, tidak sebelum detik 20, yang besar tidak setelah detik 180.
- Tidak sama dengan yang besar di sesi sebelumnya. Peluang dipotong setengah setelah dua sesi buruk. Tidak ada di sesi pertama.
- Tiap kejadian punya tanda, pilihan, dan akibat. Bensin habis: telepon teman (bayar) atau dorong ke penjual terdekat.
- Ban bocor paling banyak sekali per sesi, dari sumber mana pun.
- Jalan hanya ditutup bila tidak ada jalan lain dalam 17 m; kalau tidak, longsor ikut menutup jalan sebelah.

## Uang tanpa jalan buntu

- Kebutuhan (bensin, servis) boleh berutang sampai batas kecil, dilunasi 25 % dari pendapatan berikutnya. Bila tetap tidak mampu, perbaikan darurat gratis yang hanya cukup untuk jalan.
- Cicilan boleh ditunda 3 hari dengan denda 10 %. Gagal lagi berarti memakai motor pinjaman, bukan tamat.
- Simulasikan seluruh karier untuk pemain lemah, sedang, dan mahir. NARIK: 11 % pemain lemah pernah gagal cicil, pemain sedang 0 %.

## Bot dan skenario

`Scripts/Game/Bot.cs` memainkan game sungguhan di build Mac pengembangan dan memotret berkala. Argumen untuk memaksa keadaan menghemat berjam-jam: `-scale` (waktu dipercepat), `-big BanBocor`, `-storm`, `-fuel 26`, `-habis`, `-bike maxi`, `-kidal`, `-hari N`, `-uang N`, `-keep` (lanjut dari simpanan), `-lepas` (tangan lepas). `tools/skenario.sh` menjalankan empat sekaligus dalam semenit.

- Bot mencatat `MACET` beserta alasan mobil di depannya. Sebagian besar bug lalu lintas ditemukan dari situ.
- Matikan game di tengah jalan lalu buka lagi: satu-satunya cara menguji simpanan yang terputus.
- Bot tidak menguji rasa. Mode manual, sentuhan, dan mundur dicoba sendiri di emulator.
- Setelah diuji bot, pakai simpanan terpisah. Kemajuan pengguna tidak boleh berubah.

## Peta kode

Di `acuan/motor/`:

| Kebutuhan | Berkas |
|---|---|
| Motor | `Scripts/Game/Bike.cs`, tes `Tests/BikeTests.cs` |
| Duduk, kaki, langkah mundur | `Scripts/Game/RiderRig.cs` |
| Dua kamera | `Scripts/Game/CameraRig.cs` |
| Data jalan, GPS | `Scripts/Game/MapData.cs`, `Nav.cs` (versi rapi dan teruji: `Core/RoadGraph.cs` di kerangka; di sana sisi **kanan** positif, di NARIK kiri) |
| Membangun peta, tanah, bangunan | `Editor/MapBuilder.cs` |
| Lalu lintas | `Scripts/Game/Traffic.cs` |
| Order, kejadian, bensin, ban | `Scripts/Game/Shift.cs`, `Scripts/Core/Balance.cs` |
| Badai, siang-malam | `Scripts/Game/Weather.cs` |
| Suara dari kode tanpa berkas | `Scripts/Game/Sfx.cs` |
| Perlengkapan rider, detail motor | `Editor/RiderGearBaker.cs`, `Editor/AssetBaker.Motor.cs` |
| Simulasi keseimbangan, katalog dan lisensi aset | `tools/sim_keseimbangan.py`, `ASET.md`, `LISENSI.md` |
| PRD | `acuan/prd/sesi-dan-ekonomi.md` |
