# Matematika game

Rumus yang benar-benar dipakai di Sluncur, Ruang Kemudi (simulator mengemudi), dan Antar Ompreng (mengemudi di jalan), dan NARIK (motor), dengan jebakannya. Yang bertanda **R** sudah ada sebagai fungsi di `Core/Rumus.cs` pada kerangka, lengkap dengan tes di `RumusTests.cs`; pakai itu, jangan menulis ulang.

Isi: [Aturan](#aturan-main) · [Penghalusan](#penghalusan) · [Lompatan](#lompatan) · [Bentuk jalur](#bentuk-jalur) · [Belok dan mengikuti jalur](#belok-dan-mengikuti-jalur) · [Mengerem dan jarak aman](#mengerem-dan-jarak-aman) · [Input](#input) · [Kamera](#kamera) · [Tumpang tindih](#tumpang-tindih-di-jalan) · [Bayangan, kedalaman, kabut](#bayangan-kedalaman-kabut) · [Suara](#suara) · [Acak](#acak) · [Keseimbangan](#keseimbangan-angka) · [Memeriksa rumus](#memeriksa-rumus)

Mesin, kopling, ban, dan parkir ada di [kendaraan.md](kendaraan.md); setir tombol, lalu lintas, cuaca, dan polisi di [jalan-raya.md](jalan-raya.md); motor, jaringan jalan, dan GPS di [motor-dan-kota.md](motor-dan-kota.md).

## Aturan main

- Meter, detik, kilogram, newton. `km/jam = m/dtk × 3,6`, `rad/dtk = rpm × π/30`. Ubah satuan hanya di tepi (HUD, input), jangan di tengah rumus.
- `Mathf.Sin/Cos/Tan/Atan` memakai **radian**, `Quaternion.Euler`, `eulerAngles`, `Vector3.Angle`, dan `fieldOfView` memakai **derajat**. Beri akhiran `Degrees` pada nama yang berderajat.
- Unity bertangan kiri: +Y atas, +Z depan, +X kanan, yaw positif = ke kanan. Arah dari yaw = `(sin yaw, 0, cos yaw)`, jadi yaw = `Atan2(x, z)`, **bukan** `Atan2(z, x)`.
- Selisih sudut selalu lewat `Mathf.DeltaAngle`. Mengurangkan langsung membuat 359° ke 1° dihitung 358°.
- Sebelum `Sqrt`, `Acos`, dan pembagian, pikirkan nilai batasnya: jepit isi akar ke ≥ 0, isi `Acos` ke -1..1, dan beri jalur lain bila penyebut mendekati nol. Satu NaN menular ke posisi, lalu benda lenyap tanpa pesan.
- Angka `float` hanya teliti sekitar 7 digit. Untuk waktu shader dan jarak panjang, gulung nilainya (`Mathf.Repeat`) sebelum membesar.

## Penghalusan

`x = Lerp(x, tujuan, k*dt)` **salah**: hasilnya bergantung fps, dan bila `k*dt > 1` nilainya langsung melompat. Dengan k = 13 selama 0,1 detik, tertutup 82 % di 30 fps tetapi 75 % di 120 fps.

Yang benar (**R** `Damp`): `x = Lerp(x, tujuan, 1 - exp(-k*dt))`, sama di semua fps (73 % pada contoh tadi).

- Waktu tempuh: 63 % setelah `1/k` detik, 90 % setelah `2,3/k`, 95 % setelah `3/k`. Mau terasa selesai dalam 0,2 detik: k = 15.
- Patokan yang sudah enak: kemudi 9, miring badan 6, kamera menoleh 11, jarum rpm 12, tuas 16, sensor miring 1/0,019 ≈ 53.
- `MoveTowards(x, tujuan, laju*dt)` untuk yang lajunya tetap dan harus benar-benar sampai (pedal, setir, rem tangan). `Damp` tidak pernah tepat sampai, jadi jangan menguji `x == tujuan`.
- Fisika di langkah tetap; penghalusan tampilan boleh di `Update` asal memakai rumus di atas.
- Pegas atau gaya yang kaku perlu langkah kecil. Untuk `v += -c*v*dt/m`, syarat stabilnya `c*dt/m < 2`, dan supaya tidak bergetar `< 1`. Kalau lewat, bagi menjadi beberapa sublangkah.

## Lompatan

Dengan laju ke atas `v` dan gravitasi `g` (gravitasi game boleh lebih besar dari 9,81):

| Yang dicari | Rumus |
|---|---|
| Laju untuk tinggi `h` (**R** `JumpSpeed`) | `v = √(2gh)` |
| Tinggi puncak | `v²/(2g)` |
| Lama di udara (**R** `AirTime`) | `2v/g`; bila mendarat `d` lebih rendah: `(v + √(v² + 2gd))/g` |
| Jarak | laju datar × lama di udara |

Papan loncat Sluncur (v 15, g 14): puncak 8 m, 2,1 detik, 36 m pada laju jelajah dan 77 m saat ditahan. Ombak (v 6,5): 1,5 m, 0,9 detik. Hitungan ini tanpa paralayang.

Merancang dari rasa: tentukan dulu tinggi `h` dan waktu ke puncak `t`, lalu `g = 2h/t²` dan `v = 2h/t`. Ini jauh lebih cepat daripada menebak gravitasi.

Untuk koin di busur, jangan memakai rumus parabola bila gerak aslinya punya hambatan, layar terbang, atau gravitasi yang berubah. Jalankan `Motor` yang sama dan taruh koin di posisinya (`RewardFish.cs`).

Simulasi: `y += vy*dt - g*dt²/2` lalu `vy -= g*dt` tepat untuk gravitasi tetap. Menukar urutannya tanpa suku `dt²` membuat puncak sedikit berubah menurut fps.

## Bentuk jalur

Jalur sebagai fungsi `x = f(z)`:
- Arah: `yaw = atan(f'(z))`, dihitung dengan beda tengah `Atan2(f(z+1) - f(z-1), 2)`.
- Untuk `A sin(2πz/L)`: arah termiring `atan(2πA/L)`, kelengkungan terbesar `A(2π/L)²`. Lengkung Sluncur (A 22, L 280) = 26° dan 0,63°/m; ditambah riak (A 4, L 170) paling buruk 33° dan 0,95°/m.
- **Cek sebelum memperkecil L:** kelengkungan × laju harus di bawah kemampuan belok. 0,95°/m × 48 m/dtk = 45°/dtk, masih di bawah 68°/dtk. Karena L dikuadratkan, L setengahnya berarti belok empat kali lebih tajam.
- Memudarkan lengkung di awal dan akhir memakai `SmoothStep` (3u²-2u³). Bila percepatannya terasa menyentak, pakai `6u⁵-15u⁴+10u³` yang juga halus di turunan keduanya.
- Data per meter dibaca dengan Catmull-Rom, bukan garis lurus, supaya kemiringannya (dan gayanya) tidak patah-patah.

Jalan berkelok bebas lewat titik-titik (**R** `Through`, Catmull-Rom sentripetal): akar jarak dipakai sebagai waktu simpul, jadi titik yang rapat di samping titik yang jauh tidak membuat simpul. Versi biasa membuatnya. Jari-jarinya tidak dijamin; periksa dengan `CornerSpeed`.

Garis patah menjadi jalan (**R** `Rounded`, busur lingkaran sejati): potong tiap kaki sepanjang `R·tan(θ/2)`, θ = perubahan arah.

**Jebakan:** Bezier kuadrat dengan potongan yang sama bukan busur. Jari-jari terkecilnya `R·cos(θ/2)`: di belokan 90° hanya 71 % dari R, di 120° hanya 50 %. Kendaraan yang radius putarnya pas dengan R tidak akan bisa mengikutinya. `RoadMap.Rounded` di Ruang Kemudi masih memakai Bezier (aman di sana karena R 8,5 jauh di atas kemampuan mobil 3,6), jadi untuk game baru pakai yang di kerangka.

Bukit (**R** `Hill`): `y = h·sin²(πu)`, u = 0..1. Turunannya nol di kedua kaki, jadi menyambung ke tanah datar tanpa patah. Terjal terbesar `π·h/L`; `h·sin(πu)` biasa sama terjalnya tetapi patah di kakinya. Tentukan dulu tanjakan yang sanggup didaki (`m·g·sin θ` lawan torsi roda), baru h dan L.

Laju nyaman langsung dari titik jalan, tanpa menghitung jari-jari: arah berubah θ radian dalam d meter, maka `v = √(a·d/θ)`.

Titik berjarak sama (**R** `Evenly`) untuk tiang, garis pandu, dan koin. Posisi pemain di jalur: cari titik terdekat **hanya di jendela** sekitar posisi terakhir (misalnya 8 ke belakang, 40 ke depan). Mencari di seluruh jalur membuat kemajuan melompat ketika jalur melewati tempat yang sama dua kali.

Sisi jalur: proyeksikan selisih posisi ke vektor kanan jalan, `side = Dot(p - titik, kanan)`; positif = di kanan. Saat arah kendaraan dibalik, tandanya ikut dibalik.

## Belok dan mengikuti jalur

Umpan maju (bantuan belok): putar sebesar belokan jalur itu sendiri, lalu tambahkan kemudi pemain. Belokan yang diukur per meter z dikali **laju ke arah z** (`laju × cos yaw`), bukan laju penuh. Tanpa cos, pemain yang diam bergeser 0,75 m pada laju 48; dengan cos 0,30 m. Kerangka sudah memakai yang benar.

Kembali ke garis (**R** `FollowCurvature`), untuk autopilot, mobil lalu lintas, dan demo parkir:

`κ = κ_jalur - w²·side - 2w·arah·heading`, dengan `w = 4/jarak_pulih`

- `side` meter ke kanan, `heading` radian ke kanan, `arah` +1 maju dan -1 mundur. Lupa membalik tanda saat mundur membuat mobil makin menjauh.
- Hitungannya per meter, bukan per detik, jadi perilakunya sama di semua laju dan tidak perlu disetel ulang.
- Pengali `w²` dan `2w` adalah redaman kritis: kembali secepatnya tanpa meliuk. Bila mobil meliuk, suku `heading` terlalu kecil; bila lamban, `jarak_pulih` terlalu besar.
- Ruang Kemudi memakai 0,85 dan 1,7 (jarak pulih sekitar 4,3 m) dan memarkir 8 petak tanpa menyentuh apa pun.

Mengejar titik (**R** `AimCurvature`): busur dari poros belakang lewat titik `(x, z)` di ruang kendaraan punya `κ = 2x/(x² + z²)`, sudut roda `atan(L·κ)`. Lebih sederhana daripada `FollowCurvature` dan cukup untuk bantuan setir di jalan; jarak incar memanjang menurut laju (5,5 m + 0,13 × km/jam). Incar terlalu dekat = meliuk, terlalu jauh = memotong tikungan. Titik di belakang kendaraan ditangani terpisah: putar penuh ke arahnya.

Batas setir (**R** `SteerLimit`): percepatan samping `v²·κ` tidak boleh melewati kemampuan ban, jadi `sudut = atan(L·a/v²)`. Akibatnya waktu geser menyamping `√(2·jarak/a)` sama di semua laju. Ini yang menyembuhkan keluhan "liar" dan "kaku" sekaligus.

Motor (**R** `BikeTurnRate`): `ω = min(v/R_terkecil, a/v)`, bertemu di `√(a·R)`. Rebah (**R** `LeanDegrees`) `atan(v·ω/g)`, karena saat seimbang `g·sin φ = v·ω·cos φ`; rebah tetap sama di semua laju selama dibatasi ban.

Mengejar laju putar atau nilai lain lewat gaya: `percepatan = (ingin - sekarang)·k`, waktu tempuh sama dengan `Damp` berlaju k, dan syarat stabilnya `k·dt < 1`.

Laju mengikuti target memakai PI: `pedal = error·0,5 + integral`, integral **dijepit** (-0,5..0,6). Tanpa jepitan, integral menumpuk selama mobil ditahan lalu mobil melonjak.

## Mengerem dan jarak aman

- Jarak berhenti (**R** `StoppingDistance`): `v·t_reaksi + v²/(2a)`. Laju dua kali berarti jarak rem empat kali. 50 km/jam dengan a = 8 m/dtk²: 12 m.
- Laju aman pada jarak `d` (**R** `SafeSpeed`): `√(v_akhir² + 2ad)`. Satu rumus untuk garis stop, tikungan, mobil di depan (`v_akhir` = lajunya), dan penyeberang. Ambil **nilai terkecil** dari semuanya sebagai target; lalu lintas jadi mulus tanpa keadaan bercabang.
- Rencanakan dengan `a` lebih kecil dari kemampuan rem. Ruang Kemudi merencanakan 3,1-3,6 dan mampu 6,2, sehingga masih ada cadangan saat ada yang memotong jalan.
- Mengikuti mobil depan dengan mulus (**R** `FollowAcceleration`, IDM): `A·(1 - (v/v₀)⁴ - (s*/celah)²)`, `s* = s₀ + v·T + v·Δv/(2√(A·B))`. Garis stop dan rintangan = mobil depan berlaju 0. Berbeda dengan `SafeSpeed` yang memberi laju sasaran, ini memberi percepatan, jadi antrean bergerak bergelombang seperti lalu lintas sungguhan.
- Laju tikungan (**R** `CornerSpeed`): `√(R·a_samping)`. Nyaman 2-3 m/dtk², batas ban kering sekitar `0,9·g`.
- Lampu kuning: teruskan bila `jarak < v²/(2a)` karena sudah tidak bisa berhenti nyaman.
- Lampu dua arah: beri jeda semua-merah 2-3 detik di antara fase. Pejalan kaki hanya berangkat bila `sisa merah > lebar/laju + 1,5`.
- Lama lampu kuning minimal `t_reaksi + v/(2a)`. Pada 40 km/jam dan a = 3: 1,9 detik di luar waktu reaksi.
- Kalau daya rem berubah (hujan, tanah), kalikan `a` di **semua** rumus rencana. Jarak rem naik `1/faktor`: rem 0,7 berarti 1,43 kali.
- Melewati garis: bandingkan posisi langkah lalu dan sekarang (`sebelum < garis && sesudah >= garis`), pakai bumper depan, bukan pusat mobil. Abaikan perpindahan lebih dari 5 m dalam satu langkah (itu teleport saat diulang).

## Input

- Zona mati dan kurva (**R** `Curve`): `tanda × InverseLerp(mati, penuh, |x|)^p`. Setir miring: mati 1,5°, penuh 50°, p 1,34. Zona mati dengan `if (|x| < d) x = 0` membuat lonjakan di tepinya; `InverseLerp` tidak.
- Sudut miring HP dari gravitasi: `Atan2(-g.x, -g.y)`, lalu selisihkan dengan posisi awal saat tombol "Tengah". Bila HP hampir rebah, `(g.x, g.y)` mengecil dan sudutnya liar: tahan nilai terakhir bila `x²+y² < 4 %` dari total.
- Setir putar di layar: jumlahkan `DeltaAngle(sudut lalu, sudut kini)` tiap geseran, bagi 200. Jari boleh berputar lebih dari satu putaran dan setir tidak melompat saat disentuh.
- Mendeteksi tahan: kumpulkan `dt`, jangan menghitung bingkai.

## Kamera

`fieldOfView` di Unity adalah sudut **tegak**. Mendatarnya (**R** `HorizontalFov`): `2·atan(tan(v/2)·lebar/tinggi)`. Bukan perkalian biasa.

| | Tegak | Mendatar |
|---|---|---|
| Kabin, HP mendatar 20:9 | 69° | 114° |
| Ikut dari belakang, HP tegak 9:19,5 | 60° | 30° |

Di HP tegak, menikung terasa sempit karena mendatarnya cuma 30°. Kalau tampilan harus sama lebar di semua HP, tetapkan yang mendatar lalu hitung tegaknya (**R** `VerticalFov`).

Jarak supaya benda pas di layar (**R** `FramingDistance`): `ukuran/(2·isi·tan(fov/2))`. Untuk bola pembungkus pakai `r/sin(fov/2)` supaya tepinya tidak terpotong.

Melebarkan sudut pandang membuat terasa cepat, tetapi juga mengecilkan karakter sebesar `tan(fov₁/2)/tan(fov₂/2)`: 60 ke 75 membuatnya tinggal 75 %. Majukan kamera bila perlu.

## Tumpang tindih di jalan

Kotak p × l yang miring θ dibungkus kotak sejajar jalan: panjang `p·cos θ + l·sin θ`, lebar `l·cos θ + p·sin θ` (**R** `Footprint`). Pembungkus selalu lebih besar dari aslinya, jadi aman tetapi bisa menolak celah yang sebenarnya muat. Untuk celah sempit seperti parkir pakai sudut-sudut badannya.

Boleh bergerak bila tumpang tindihnya **tidak bertambah**. Memeriksa "tidak boleh bertumpuk" mengunci dua benda yang terlanjur menempel. Pemeriksaan per langkah aman bila `laju × dt` jauh lebih kecil dari panjang benda: 85 km/jam × 0,02 detik = 0,47 m.

## Bayangan, kedalaman, kabut

- **Bayangan bergerigi**: ukuran satu titik bayangan ≈ `2 × jari-jari bola pembungkus potongan / resolusi potongan`. Di Ruang Kemudi (2048, dua tingkat, jarak 60, sudut 69°) potongan pertama hanya 1024 titik untuk sekitar 50 m, jadi satu titik ≈ 5 cm: kelihatan kotak-kotak di pintu dari dekat. Memperpendek jarak bayangan lebih murah daripada menaikkan resolusi; membagi dua jaraknya membuat bayangan dua kali lebih halus.
- **Lapisan rapat berbintik (z-fighting)**: jarak terkecil yang terbedakan ≈ `z²/(dekat × 2²⁴)` pada kedalaman 24 bit. Dekat 1 mm, benda 7,6 m: 3,4 mm, jadi lampu yang ditempel 4 mm sudah berbintik. Geser batas dekat kamera, bukan benda.
- **Kabut** `ExponentialSquared`: yang tersisa `exp(-(kepadatan·jarak)²)`. 0,0019: 96 % di 100 m, 72 % di 300 m, 27 % di 600 m. Mau benda hilang (2 %) di jarak D: kepadatan = 2/D.

## Suara

- Mesin 4 silinder 4 langkah menyala `rpm/30` kali per detik. Rekaman 72 Hz = 2160 rpm, jadi `pitch = rpm/2160`.
- Nada naik n setengah nada: `pitch = 2^(n/12)`. Pentatonik untuk koin beruntun: n = 0, 2, 4, 7, 9, 12.
- Desibel ke gain: `10^(dB/20)`; setengah kencang di telinga kira-kira -10 dB, yaitu gain 0,32, bukan 0,5.
- Nada yang berubah frekuensinya dihitung dari **fase yang dijumlahkan**: untuk `f0 + kt`, fase = `2π(f0·t + k·t²/2)`. Memakai `sin(2π·f(t)·t)` membuat nadanya naik dua kali lebih cepat.

## Acak

- `System.Random(seed)` per sistem, bukan `UnityEngine.Random` bersama. Menambah satu hiasan tidak boleh menggeser letak rintangan.
- Pilihan berbobot: jumlahkan bobot, ambil `r × total`, kurangi satu per satu. Lensa basah: 35/40/25 %.
- Peluang per detik `p` pada langkah dt: `1 - (1-p)^dt`, bukan `p` tiap bingkai.
- Hiasan alami: tolak yang terlalu dekat dari yang sudah ada (jarak = jumlah jari-jari), taruh yang besar dulu.
- Sekali dari n kesempatan: `1 - (1-p)ⁿ`. Lampu 50 % sebanyak 4 buah = 94 % bertemu merah. Yang dirasakan pemain angka ini, bukan p.
- Dua dadu n sisi, menang bila ≥: `(n+1)/(2n)`; dadu 6 = 58 %. Menang hanya bila lebih besar: 42 %.
- Nilai harapan pilihan berisiko = Σ peluang × akibat. Kedua pilihan sebaiknya berselisih sekitar 20 %; lihat aturan-dan-layar.md.
- Sama di semua HP pada hari yang sama: **R** `StableHash` atas tanggal, lalu `% jumlah`.
- Titik merata di lingkaran: `r = R·√u`. Tanpa akar, semuanya menumpuk di tengah.

## Keseimbangan angka

Hitung ini setiap kali angka berubah, sebelum bermain:

| Hubungan | Contoh Sluncur |
|---|---|
| panjang level = laju rata-rata × lama | 8,5 km / 6,5 menit = 22 m/dtk, di antara jelajah 17 dan tahan 36 |
| jarak boost = laju × lama harus < jarak antar sumber boost | 48 × 4 = 192 m < portal tiap 230-340 m, jadi tidak kebal terus |
| waktu melihat rintangan = jarak tampak / laju ≥ 1,5 detik | pada 48 m/dtk harus terlihat dari 72 m |
| waktu menghindar = lebar geser / laju menyamping < waktu melihat | |
| pemasukan per level × jumlah level ≈ harga semua barang yang ingin terbeli | dites di tes ekonomi |
| persediaan di jalan = (panjang × pemakaian per meter - isi awal) / isi per ambilan, dibulatkan ke atas + 1 | bensin Antar Ompreng: (1,3 - 0,55)/0,2 = 3,75, jadi 5 jerigen |
| belanja sekali seumur hidup - semua hadiah sekali = yang harus didapat dari bermain | 7.800 - 3.900 koin |
| rute terjauh yang boleh ditawarkan = (batas sesi - waktu kini - cadangan) × laju × 0,8 | NARIK: sesi mustahil lewat 7 menit |
| panjang level × 3 berarti target koin ikut × 3 | pernah lupa |

## Memeriksa rumus

Rumus yang tampak benar sering salah tanda atau satuan. Untuk tiap rumus baru:
1. **Satuan** kiri dan kanan sama. `v²/a` harus meter.
2. **Kasus batas**: nol, lurus, diam, sangat besar, dan arah sebaliknya (kiri/kanan, maju/mundur).
3. **Dua cara**: bandingkan dengan simulasi langkah kecil, bukan dengan rumus itu sendiri. Contohnya semua tes di `RumusTests.cs`.
4. **30, 60, 120 fps** memberi hasil sama (selisih paling banyak 3 % untuk fisika Unity penuh).
5. Bila angka terasa ganjil, hitung ulang dengan Python satu baris sebelum menyetel. Menyetel angka di atas rumus yang salah hanya memindahkan masalah.
