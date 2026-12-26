# Game mengemudi di jalan: mudah, menantang, bukan simulator

Hasil dari Antar Ompreng (truk antar makanan, 5 level, Android mendatar, Unity 6.3, URP). Kode acuan: `~/mbg2/Assets/_Project/Scripts/` (bukan repo git, hanya baca). Untuk simulator dengan kopling, mesin mati, dan parkir, pakai [kendaraan.md](kendaraan.md). Rumus yang bertanda **R** ada di kerangka (`Core/Rumus.cs`, `Core/Footprint.cs`) beserta tesnya.

Isi: [Yang diminta](#yang-diminta-pengguna) · [Setir](#setir-tidak-liar-tidak-kaku) · [Gas dan rem](#gas-dan-rem) · [Mode mudah](#mode-mudah) · [Bentuk jalan](#bentuk-jalan) · [Lalu lintas](#lalu-lintas-yang-tidak-saling-menembus) · [Lampu merah](#lampu-merah) · [Polisi](#polisi) · [Cuaca](#cuaca) · [Muatan dan bensin](#muatan-dan-bensin) · [Kamera](#kamera) · [Peta mini](#peta-mini) · [Level](#level) · [Tes](#tes) · [Peta kode](#peta-kode)

## Yang diminta pengguna

- Sangat realistis, tetapi mudah: anak TK bisa jalan tanpa petunjuk, orang dewasa tetap tertantang. Dua mode: **Mudah** dan **Simulator**.
- Tidak disentuh sama sekali pun tetap sampai, hanya dapat ★. Bintang tiga menuntut keberanian menekan gas.
- Pilihan setir di pengaturan: tombol, setir bulat, miringkan HP, sentuh kiri-kanan. Setir di layar ikut berputar walau pemain memakai keyboard.
- Keyboard mengikuti kebiasaan: W/↑ gas, S/↓ rem lalu mundur, A/D dan ←/→ setir, Shift kiri turbo, H klakson, C kamera, Esc/P jeda. Panah untuk klakson atau turbo ditolak.
- "Pemain suka melanggar aturan": menerobos, kabur, dan ngebut harus seru dan ada risikonya, bukan sekadar dilarang.
- Jangan monoton: pemandangan atau suasana berganti tiap 200-300 m, ada tikungan tajam dan bukit.

## Setir: tidak liar, tidak kaku

Dua keluhan beruntun: "sangat liar", lalu setelah sudutnya dikecilkan "kaku, susah". Keduanya terjadi karena angkanya ditebak. Yang benar dihitung dari **tarikan samping** yang sanggup ditahan ban:

`sudut penuh = min(32°, atan(L · a / v²))` (**R** `SteerLimit`), L = jarak sumbu, a = 8,5 m/dtk² × jepit(cengkeraman, 0,65..1)

| Laju (L 2,6 m) | 20 | 30 | 40 | 60 | 85 km/jam |
|---|---|---|---|---|---|
| Sudut saat setir penuh | 32° | 18° | 10° | 4,5° | 2,3° |

Kenapa pas: percepatan samping `v² · κ` jadi tetap 8,5 di laju mana pun, sehingga geser 3 m selalu sekitar `√(2·3/8,5)` = 0,84 detik ditambah kelambatan. Hitungan dengan kelambatan setir dan badan memberi 1,05-1,07 detik pada 40 sampai 80 km/jam. Tombol yang hanya kenal mati-hidup jadi terasa sama di semua laju.

- Setir naik 5 per detik (penuh dalam 0,2 detik), kembali 8 per detik.
- **Bantuan putar badan.** Ban saja menjawab terlambat. Tambahkan torsi `(ω_ingin - ω_badan) × 8 × min(1, cengkeraman)` sebagai percepatan, dengan `ω_ingin = v/L · tan(sudut)` (**R** `TurnRate`). Selisihnya tertutup 63 % dalam 1/8 detik. Rumus yang sama menahan badan yang berputar berlebihan, jadi sekaligus anti-selip. Jangan diberikan saat keempat roda di udara.
- Stabil bila `8 × dt < 1`; pada langkah 0,02 detik nilainya 0,16.
- Cengkeraman terkecil 0,4. Lebih licin dari itu tidak bisa dikendalikan anak kecil.
- `ConfigureVehicleSubsteps(5, 12, 15)` menghilangkan getaran roda saat pelan. Pusat massa 0,45 m.
- **Autopilot dan mode mudah wajib memakai batas yang sama** (`SteerTowards`). Kalau tidak, bantuan meminta sudut yang tidak pernah diberikan dan mobil keluar jalur setiap angka setir disetel ulang.
- Batas 34° ke 10° di kendaraan.md cocok untuk setir analog di simulator: di sana ban memang boleh selip. Untuk tombol, 10° pada 96 km/jam berarti meminta 51 m/dtk², enam kali kemampuan ban.

## Gas dan rem

- Menekan gas naik 2 per detik, rem 1,6 per detik; **melepas selalu seketika**.
- Tenaga `700 Nm × (1 - (v/v_maks)²)` per roda penggerak, v_maks 85 km/jam: kuat di awal, habis dengan halus tanpa batas laju yang terasa menabrak tembok. Turbo ×1,7 torsi dan ×1,2 laju tertinggi.
- **Rem dan mundur satu tombol.** Tekanan yang dimulai saat melaju hanya menghentikan mobil; mundur butuh tekanan baru. Tanpa ini pemain mundur sendiri di lampu merah. Kunci mundur sama sekali saat menunggu lampu.
- Laju di bawah 2 km/jam tanpa pedal: rem 500 Nm per roda supaya diam di tanjakan.

## Mode mudah

Bantuan membungkus input pemain (`DrivingAssist : IDrivingInput`), jadi mobil tidak tahu siapa yang menyetir.

- Setir: incar titik `5,5 m + 0,13 × km/jam` di depan. Busur lewat titik itu punya kelengkungan `2x/(x² + z²)` (**R** `AimCurvature`), lalu jadi sudut lewat `atan(L·κ)`. Dekat = lincah tetapi berayun, jauh = halus tetapi memotong tikungan.
- Pemain menggeser **sasaran**, bukan roda: 3,2 m/dtk, sasaran paling jauh 1,5 m dari mobil. Tanpa batas itu, setelah tombol dilepas mobil masih terus bergeser. Tepi jalan dikurangi 1,1 m, jadi tidak mungkin keluar jalan.
- Laju = nilai **terkecil** dari: laju wajar permukaan × 0,85, cuaca, tikungan, lampu, mobil depan, polisi tidur, genangan, garis akhir. Semuanya `√(v_akhir² + 2·a·d)` (`SafeSpeed`) dengan `a` 1,8-2,6, dan `a` **dikali daya rem cuaca**. Lupa mengalikan = menerobos lampu hanya saat hujan.
- Perlambatan 0,85 itulah selisih antara "sampai" dan "bintang tiga".

## Bentuk jalan

- Jalan = daftar ruas `panjang, belokan, permukaan`, dipotong tiap 0,4 m; posisi apa pun ditulis sebagai (jarak sepanjang jalan, geser ke kanan). Semua benda lain memakai koordinat itu.
- Laju nyaman tikungan dari contoh tiap 8 m: `v² = a · 8/θ`, θ = selisih arah dalam radian, a = 3,2. Lihat 60 m ke depan dan gabungkan dengan jarak rem.
- **Bukit** (**R** `Hill`): `h · sin²(πu)`. Kaki bukit mendatar sehingga menyambung tanpa patah; terjal terbesar `π·h/panjang`: 5 m pada 240 m = 3,7°, 7 m pada 170 m = 7,4°. Tinggi hanya bergantung pada z, jadi jalan, sawah, rumah, dan pohon dibangun datar lalu diangkat fungsi yang sama dan tidak ada yang melayang. Syaratnya jalan tidak pernah berbalik arah.
- Mencari posisi pemain: jendela 30 m di sekitar jawaban terakhir, jarak dihitung mendatar supaya bukit tidak mengganggu.
- Rambu 18 m sebelum tikungan di atas 40°, 28 m sebelum polisi tidur.
- Variasi permukaan mengubah cengkeraman, getaran, debu, suara, dan laju wajar sekaligus: satu ScriptableObject per permukaan.

## Lalu lintas yang tidak saling menembus

Mobil lain kinematik, dan **benda kinematik tidak pernah saling bertabrakan** di Unity. Karena itu tiap mobil bertanya dulu sebelum bergerak:

- `Footprint` (**R**): kotak pembungkus di koordinat jalan, `setengah panjang = (p·cos + l·sin)/2`, `setengah lebar = (l·cos + p·sin)/2`. Mobil 4,2 × 1,75 m yang miring 38° memakan lebar 3,96 m, bukan 1,75. Tanpa memperhitungkan kemiringan, mobil yang memotong jalan ditembus dari samping.
- Aturannya "tolak bila tumpang tindih **bertambah**", bukan "tolak bila bertumpuk". Dengan yang kedua, dua mobil yang terlanjur menempel terkunci selamanya.
- Urutan gerak: menyamping, memutar, baru maju; masing-masing diperiksa sendiri. Pemain dan mobil polisi ikut dihitung.
- Laju samping paling besar `0,55 × laju maju`, dan arah hadap = `atan2(samping, max(maju, 2))`. Mobil jadi tidak bergeser seperti kepiting.
- Jaga jarak: `√(2 · 3,5 · (celah - 3))`.

**Kebuntuan** pasti muncul begitu mobil saling menghormati. Tiap kemungkinan butuh pihak yang mengalah:

| Kebuntuan | Jalan keluar |
|---|---|
| Pemain berhadapan dengan mobil dari depan | setelah 1,5 detik mobil itu mundur dan memberi jalan |
| Ada mobil di belakang yang mundur | ikut mundur |
| Mobil memotong jalan dan mobil depan saling menunggu | yang datang berhenti 10 m lebih awal |
| Mode mudah menunggu mobil yang juga menunggu | sama, karena pemain dianggap mobil biasa |

- Lampu sein **selalu** sesuai arah belok, juga pada mobil yang mendadak. Sein salah arah ditolak.
- Mobil belok mendadak: sesekali saja. Bergantian dengan yang wajar, jeda 18-35 detik, tidak dekat penyeberangan atau garis akhir. Kalau tidak ada mobil, yang di luar pandangan dipindah ke 100 m di depan.
- Diklakson = menepi ke kiri 6 detik. Sirene = semua menepi.
- Muncul di 170-230 m di depan, dihapus 45 m di belakang; mobil belakang yang mendadak muncul di spion lebih mengganggu daripada kosong.

## Lampu merah

- Lampu **tidak berputar sendiri**. Ia memutuskan sekali ketika pemain mendekat: 50 % merah. Peluang bertemu paling sedikit satu merah dari n lampu: `1 - 0,5ⁿ` (1 lampu 50 %, 2 = 75 %, 4 = 94 %). Pengguna meminta jumlahnya dikurangi 60 %; akhirnya 1-4 per level.
- Kuning 2 detik, merah 7 detik. Kuning minimal `v/(2a)`: dengan rem 3 m/dtk², 40 km/jam butuh 1,9 detik dan 60 km/jam 2,8. Terlalu dekat untuk berhenti (`jarak < v²/(2a)`) = boleh lewat.
- 1,5 detik terakhir merah ditahan selama pemain masih mengerem ke arah garis (paling lama 16 detik). Tanpa itu lampu berubah hijau tepat saat pemain berhenti, dan mengalah terasa sia-sia.

## Polisi

- Menerobos merah = dikejar. Turbo di atas 100 km/jam pasti lolos. Di atas 75 ada dadu: pemain lolos bila dadunya ≥ dadu polisi, yaitu `21/36` = 58 %; umumnya `(n+1)/(2n)` untuk n sisi. Di bawah itu tertangkap. Diputuskan setelah 8 detik tanpa mengerem; selagi mengerem hitungan itu berhenti, karena pemain sedang menepi.
- Menepi: 25 koin dan 20 detik. Tertangkap: 50 koin dan 60 detik.
- **Cek nilai harapannya.** Kabur memakan rata-rata `0,42 × 50` = 21 koin dan 25 detik, sedangkan menepi pasti 25 koin dan 20 detik. Hampir setara, jadi pilihannya soal nyali, bukan soal hitung-hitungan. Kalau salah satu jauh lebih murah, pilihan itu mati.
- **Dadu dan rumusnya tidak ditampilkan.** Pesannya cukup "Dikejar polisi! Menepi atau kabur". Menampilkan peluang dan batas km/jam ditolak.
- Adegan tilang seperti film: truk menepi dulu, mobil patroli parkir, polisi turun, berjalan, hormat, berbicara, menulis, surat tilang. Penuh sekitar 27 detik hanya sekali per sesi, berikutnya pendek, selalu ada "Lewati", dan jam permainan berhenti.

## Cuaca

Satu kelas murni (`WeatherModel`) berisi nilai 0..1 yang bergerak pelan; gambar, suara, ban, dan rem membacanya.

| Besaran | Rumus |
|---|---|
| Cengkeraman | `1 - 0,33·basah - 0,3·max(0, hujan - 0,6) - 0,03·panas`: hujan 0,67, badai 0,55 |
| Daya rem | `1 - 0,3·basah`: jarak rem ×1,43 |
| Laju wajar | hujan 0,88, badai 0,78, kabut 0,85 |
| Peralihan | hujan 6 detik, jalan basah 9, kering 30, genangan surut 35 |

- Urutan wajar: badai hanya dari hujan. Pergantian pertama di detik 22 supaya terlihat di perjalanan pendek, lalu tiap 30-45 detik. Pemain juga bisa memilih satu cuaca.
- Waktu yang hilang karena cuaca memundurkan **target**, bukan **batas gagal**.
- Tampilan lewat nilai shader global, bukan mengubah bahan. Cipratan harus tampak seperti air: butir halus tembus pandang yang memudar, bukan gumpalan putih kasar.

## Muatan dan bensin

- Tumpah hanya bila benturan ≥ 40 % kerasnya, lalu dadu 4-6 (50 %), hilang `25 % × kerasnya`. Benturan penuh rata-rata menghabiskan 12,5 %. Dua yang tumpah penuh = sisa 50 % = gagal (batas 70 %). Ambang 60 % pernah dicoba dan terasa "terlalu kuat".
- Bensin: `terpakai = meter/3500 × (1,3 jalan rusak) × (2 turbo)`. Jerigen yang harus tersedia: `(panjang × pengali / 3500 - isi awal) / 0,2`. Untuk 3,5 km yang seluruhnya rusak dengan isi awal 55 % itu 3,75, jadi minimal 4, lebih baik 5. Hitung ini setiap kali level diperpanjang.
- Habis bensin = derek datang (koin dan waktu), bukan gagal.

## Kamera

- Belakang 6,4 m, tinggi 2,9 m, menatap 7 m ke depan, sudut 52° + 13° saat kencang (`1 - exp(-3dt)`). Kendaraan berbadan kotak: jarak ×1,25 dan 1,1 m lebih tinggi.
- **Ikuti arah hadap saja**, bukan tunduk dan miringnya, dan haluskan tinggi tanah 0,2 detik. Polisi tidur mengguncang truk, bukan layar.
- Dashboard: batas dekat 0,05 m, sudut 52° + 35 % dari pelebaran. Spion digambar setengah laju dan hanya saat terlihat. Jarum, setir, dan wiper benar-benar bergerak.
- Setelah menaikkan kamera, periksa ia tidak menembus lengan lampu lalu lintas.

## Peta mini

Titik jalan diproyeksikan ke garis awal-akhir: `sepanjang = d·â`, `melintang = d·n̂`. Seluruh rute rebah dari kiri ke kanan dan muat di kotak pendek. Lebarnya diregangkan sampai 3 kali supaya tikungan terlihat. Gambar ulang hanya bila ada yang bergeser 3 m, bukan tiap bingkai.

## Level

Nilai akhir setelah dua kali diperpanjang (sekitar 1 km, lalu 2,1-2,6, lalu 2,8-3,5):

| | 1 Desa Sawah | 2 Kampung Pagi | 3 Kebun Pisang | 4 Pasar | 5 Jam Sibuk |
|---|---|---|---|---|---|
| Panjang (m) | 2.773 | 2.907 | 2.800 | 2.987 | 3.467 |
| Lampu | 1 | 2 | 1 | 4 | 4 |
| Mobil depan / searah | 2 / 2 | 4 / 2 | 3 / 1 | 7 / 4 | 8 / 5 |
| Belok tiap (dtk) | 32 | 30 | 35 | 22 | 18 |
| Jerigen / turbo | 3 / 8 | 8 / 8 | 4 / 6 | 4 / 6 | 5 / 8 |

Tiap level punya tempat, waktu, dan sumber kesulitan sendiri. Memperpanjang level berarti jam, bensin, turbo, koin, dan denda ikut dihitung ulang. Jam permainan 9 kali jam nyata: 3 km pada 40 km/jam = 4,5 menit = 40 menit di game.

## Tes

Aturan murni di EditMode; rasa mengemudi di PlayMode dengan sopir otomatis:

| Tes | Batas |
|---|---|
| Setir penuh pada 50 km/jam, cerah dan badai | > 3 m/dtk² dalam 0,3 detik; puncak 4,5-10; arah gerak dan hadap sejajar > 0,95 |
| Mode mudah tanpa disentuh, juga saat badai dan di level sulit | sampai |
| Mode mudah, tombol ditekan sembarangan | tetap di jalan |
| Berhenti sendiri di lampu merah: cerah, hujan, badai | di belakang garis |
| Sopir hati-hati | ★★★ |
| Tidak ada yang menembus apa pun saat polisi mengejar | tumpang tindih nol di setiap langkah |
| Berhadapan dengan mobil dari depan | lewat, tidak menunggu selamanya |
| Rem ditahan | berhenti; mundur hanya dengan tekanan baru |
| Jalan basah | jarak rem lebih panjang |

Menguji setir dengan mengisi `linearVelocity` langsung tidak andal karena roda belum berputar. Percepat dulu lewat gas.

## Peta kode

| Kebutuhan | Berkas |
|---|---|
| Setir, gas, rem, permukaan | `Gameplay/Vehicle/VehicleController.cs` |
| Mode mudah | `Gameplay/Input/DrivingAssist.cs` |
| Jalan, bukit, posisi | `Gameplay/Road/RoadTrack.cs`, `RoadCursor.cs`, `Footprint.cs` |
| Lalu lintas dan lampu | `Gameplay/Traffic/`, `Domain/Delivery/LightCycle.cs` |
| Polisi dan adegan tilang | `Domain/Delivery/PoliceChase.cs`, `Gameplay/Police/` |
| Cuaca | `Domain/Weather/WeatherModel.cs`, `Gameplay/World/WeatherSystem.cs`, `WaterSpray.cs` |
| Kamera dan dashboard | `Gameplay/Vehicle/FollowCamera.cs`, `CockpitView.cs` |
| Peta mini | `Domain/Delivery/RouteMap.cs`, `Presentation/Hud/MiniMap.cs` |
| Isi level | `Gameplay/Levels/LevelLayout.cs`, `ScriptableObjects/Levels/` |
| Tes | `Tests/PlayMode/PrototypeDriveTests.cs`, `Tests/EditMode/` |
