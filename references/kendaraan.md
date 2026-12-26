# Game mengemudi dan simulator

Hasil dari Ruang Kemudi (Android + Windows, Unity 6.3, URP). Kode acuan: `~/license-simulator/Assets/Driving/`; hanya baca. Rumus umum (rem, jalur, kamera) ada di [matematika.md](matematika.md). Untuk game mengemudi yang santai (kejar waktu, polisi, cuaca, mode mudah, setir tombol), pakai [jalan-raya.md](jalan-raya.md); di sana juga ada cara lalu lintas tidak saling menembus.

Isi: [Yang diminta pengguna](#yang-diminta-pengguna) · [Susunan](#susunan) · [Mesin sampai roda](#mesin-sampai-roda) · [Setir dan ban](#setir-dan-ban) · [Diam dan tanjakan](#diam-dan-tanjakan) · [Parkir](#parkir) · [Lalu lintas](#lalu-lintas) · [Kabin dan spion](#kabin-dan-spion) · [Tes](#tes) · [Peta kode](#peta-kode)

## Yang diminta pengguna

- Mobil **manual dan matic**, latihan parkir, jalan bebas (kota, desa, tanah, persimpangan, lampu merah), pandangan dashboard dan luar, ada pelatih bersuara.
- Sebelum mulai ada **pengenalan** seperti kursus: rem, gas, dan kopling untuk apa.
- **Dua cara menyetir di HP**: dimiringkan, dan setir di layar. Kopling di kiri, rem dan gas di kanan, memindah gigi harus nyaman.
- "Se-real mungkin, termasuk fisikanya", untuk klien, Android dan PC.
- Tampilan realistis: panel dan tombol dirender dari model 3D, bukan kotak datar.

## Susunan

- `DriverInput` (setir -1..1, gas, rem, kopling 0..1) adalah satu-satunya pintu masuk. Sentuhan, sensor, keyboard, gamepad, autopilot, dan tes mengisi struct yang sama.
- `Powertrain` tidak mengenal GameObject; `VehicleRig` menyambungkannya ke `WheelCollider`. Kode lain hanya lewat `IVehicle`.
- Bantuan tiga tingkat (Santai, Belajar, Nyata) mengubah kopling dan mati mesin, bukan gaya ban. Tes berjalan di Nyata.
- `StepPhysics(dt)` dipanggil dari `FixedUpdate`, sehingga tes bisa menjalankannya sendiri dengan `Physics.simulationMode = Script` dan `Physics.Simulate(0.01)`: satu menit di tanjakan selesai dalam sekejap.

## Mesin sampai roda

`WheelCollider` hanya memberi roda dan suspensi. Sisanya dihitung sendiri, dengan sublangkah 2,5 milidetik.

| Bagian | Rumus | Nilai awal hatchback 1.200 cc |
|---|---|---|
| Putaran roda ke mesin | `rpm = v/(2πr) × 60 × rasio × rasio akhir` | r 0,29; rasio 3,50/1,90/1,30/0,97/0,78, mundur 3,40; akhir 4,10. Gigi 5 di 100 km/jam = 2.925 rpm |
| Torsi roda | `torsi kopling × rasio × rasio akhir × 0,92` | puncak 113 Nm di 4.200 rpm |
| Putaran mesin | `ω += (langsam + gas - gesekan - beban)·dt/I` | I = 0,18 kg·m²; gesekan `8 + 0,055ω` |
| Langsam | `gesekan + 1,72·(ω_target - ω)`, dijepit 0-70 Nm | 800 rpm |
| Kopling | `jepit(6·(ω_mesin - ω_poros), ±kapasitas)`, kapasitas `185·injakan^2,35` | mulai menggigit di pedal 0,69-0,73 |
| Mati mesin | di bawah 450 rpm selama 0,04 dtk (Nyata) atau 0,12 dtk (Belajar) | |
| Matic | konverter: pompa `35·(ω/ω_langsam)²`, dikali `1 - rasio putaran`, penguatan torsi 1,72 turun ke 1 di rasio 0,82 | merayap 5-8 km/jam muncul sendiri |
| Angin | `F = ½ρ·CdA·v²` = 0,414·v² | CdA 0,68 m² |
| Gelinding | `Crr × beban × r`, melawan arah gerak | aspal 0,012, tanah 0,022, lumpur 0,049 |

- Pangkat 2,35 di kopling itulah yang membuat titik gigit terasa: sebagian besar gerakan pedal hanya menyalurkan sedikit torsi.
- Mati mesin tidak ditulis sebagai aturan ("lepas cepat = mati"). Ia muncul karena mesin diseret di bawah 450 rpm. Karena itu gigi 3 dari diam dan mengerem di gigi 2 ikut mati dengan benar tanpa kode khusus. Penyebabnya dicatat supaya pelatih bisa menjelaskan.
- Kekakuan kopling 6 dengan I 0,18: `6 × 0,0025 / 0,18 = 0,08`, aman. Kalau kekakuan dinaikkan, periksa lagi batas stabil (di bawah 1).
- Di dekat diam, `wheel.rpm` bergetar. Campur: 82 % dari laju mobil, 18 % dari putaran roda yang dijepit ±48 rpm.

## Setir dan ban

- **Ackermann** (**R** di kerangka): roda dalam lebih tajam. Setir 34° dengan sumbu 2,45 m dan jejak 1,39 m: dalam 39,8°, luar 29,5°, jari-jari poros belakang 3,63 m, roda depan luar 4,97 m.
- Batas sudut turun mengikuti laju: 34° di bawah 12 km/jam menuju 10° di 96 km/jam. Tanpa ini mobil terpelanting di layar sentuh. Untuk tombol mati-hidup pakai `SteerLimit` dari jalan-raya.md.
- Roda setir kabin berputar ±540° saat roda jalan ±34°.
- Cengkeraman per permukaan (dikalikan ke `stiffness`): aspal 1, beton 0,94, tanah 0,64, kerikil 0,59, rumput 0,55, lumpur 0,43. Baca `hit.collider` tiap roda, jadi dua roda di rumput terasa beda.
- ABS sederhana: bila slip memanjang lewat 0,34 pada laju di atas 2 m/dtk, kalikan rem dengan `0,39/slip` (minimal 0,32).
- Batang penstabil: selisih pendek-panjang suspensi kiri-kanan × 5.200 N depan, 3.700 N belakang. Tidak ada = mobil mudah terguling.
- Sein mati sendiri: setir pernah lebih dari 9° ke arah sein lalu kembali di bawah 3°.

## Diam dan tanjakan

`WheelCollider` merayap di tanjakan walau remnya penuh. Saat laju di bawah 0,13 m/dtk dan rem parkir aktif, beri gaya melawan `gravitasi sejajar jalan + 9 × kecepatan`, dibatasi `0,83 × beban × cengkeraman`. Hasilnya bergeser kurang dari 1 cm selama satu menit, dan tetap meluncur bila memang tidak kuat menahan.

Menahan 1.000 kg di tanjakan 15°: `m·g·sin 15°` = 2.539 N, 736 Nm di roda, 56 Nm di mesin pada gigi 1. Hitung ini sebelum menyetel torsi: kalau butuhnya lebih besar daripada torsi mesin, latihan tanjakan mustahil.

## Parkir

Rencana dibuat dari potongan lurus dan busur berjari-jari tetap di **poros belakang**, karena titik itulah yang tidak pernah bergeser ke samping.

- Jari-jari 4,15 m butuh roda 30,6°, jadi masih ada sisa dari 34° untuk koreksi. Jangan merencanakan di batas penuh.
- Parkir paralel dengan dua busur: geser samping `2R(1 - cos θ)`, maju-mundur `2R·sin θ`, jadi `θ = acos(1 - samping/(2R))`.
- Mundur masuk 90°: busur sepanjang `Rπ/2`, mulai R sebelum garis tengah petak.
- Laju menuju ujung potongan: `min(0,85, √(0,5·sisa) + 0,05)` m/dtk. Setir diputar saat berhenti supaya tiap langkah mudah dilihat murid.
- Rencana yang sama dipakai garis pandu, petunjuk suara, demo otomatis, dan tes. Kalau mobil bisa mengikutinya di tes, murid juga bisa.
- Petak lulus dinilai dari keempat sudut mobil di dalam petak dan arah mobil sejajar, bukan titik tengahnya.

## Lalu lintas

- Setiap mobil menghitung laju aman untuk tikungan, lampu, mendahulukan, dan benda di depan, lalu memakai yang terkecil.
- Indonesia **berjalan di kiri**. Pada persimpangan, arah timur-barat dan utara-selatan punya tanda terbalik; tes khusus menjaga ini karena mudah salah.
- Jangan menunggu selamanya: setelah 9 detik di mulut simpang, mobil jalan pelan. Tanpa itu satu mobil yang diparkir membuat kota macet.
- Uji beberapa menit tanpa tabrakan antar mobil (`StreetLifeFlowsWithoutCollisions`).

## Kabin dan spion

- Mata pengemudi di Ruang Kemudi: 69° tegak, menoleh ±107°, menunduk ±22°. Lapisan terpisah untuk kabin (tidak tampak di spion) dan kaca luar (tidak tampak dari kabin).
- Spion mahal: tiga kamera kecil (288×144 di HP) digambar **bergiliran**, satu per bingkai, tanpa MSAA dan HDR, jarak 82 m.
- Kepala ikut mengangguk hanya 52 % dan miring 34 % dari badan mobil. Penuh membuat mual.
- Dashboard di model harus benar-benar bergerak: jarum, tuas, pedal, setir, wiper, lampu.

## Tes

Bukti fisika benar adalah angka, bukan rasa. Semua lulus di Ruang Kemudi:

| Skenario | Harus |
|---|---|
| Gigi 1, kopling dilepas 0,2 dtk tanpa gas | mesin mati |
| Sama, dilepas 3 dtk | jalan stabil 5-7 km/jam |
| Gigi 3 dari diam; mengerem sampai berhenti di gigi 2 | mesin mati |
| Netral di tanjakan 15° | mundur |
| Titik gigit + 2.000 rpm di tanjakan | naik, mundur kurang dari 7,5 cm |
| Matic lepas rem | 5-8 km/jam |
| Rem 50 km/jam aspal; tanah | 10-14 m; minimal 1,3 × aspal |
| 0-100 km/jam manual | 11-15 dtk |
| Rem tangan 60 dtk di tanjakan | bergeser < 1 cm |
| 30, 60, 120 fps | selisih ≤ 3 % |
| Tiap petak parkir diikuti panduannya | masuk tanpa sentuhan |
| Rute berpandu penuh | selesai tanpa pelanggaran |

## Peta kode

| Kebutuhan | Berkas |
|---|---|
| Mesin, kopling, matic | `Vehicle/Powertrain.cs`, `Vehicle/VehicleSpec.cs` |
| Roda, rem, tanjakan, kabin bergerak | `Vehicle/VehicleRig.cs` |
| Sentuh, miring, keyboard, gamepad | `Controls/DriverControls.cs` |
| Panduan dan demo parkir | `World/ParkingPlan.cs` |
| Mobil lain, lampu, penyeberang | `World/TrafficAgent.cs`, `TrafficJunction.cs`, `CrosswalkWalker.cs` |
| Rute berpandu suara | `Session/RouteGuide.cs` |
| Spion dan kamera | `Presentation/DriveCamera.cs` |
| Suara mesin dari rumus | `Presentation/EngineSound.cs` |
| Laporan: satu kelebihan, tiga perbaikan, satu langkah berikutnya | `Session/DrivingReport.cs` |
| Tes | `Tests/Editor/VehiclePhysicsTests.cs`, `CourseTests.cs`, `Tests/PlayMode/JourneyTests.cs` |
