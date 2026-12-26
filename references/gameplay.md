# Gameplay, arsitektur, dan tes

Isi: [Susunan](#susunan-modul) · [Simulasi](#simulasi-murni) · [Bantuan belok](#bantuan-belok) · [Level](#level-dari-data) · [Rintangan dan koin](#menaruh-rintangan-dan-koin) · [Kamera](#kamera) · [Tes](#tes) · [Membagi kerja](#membagi-kerja) · [Peta kode acuan](#peta-kode-acuan)

## Susunan modul

Satu scene; semua isi dibangun saat berjalan dari data. Alasannya: semua bisa dibuat, dites, dan dipotret dari baris perintah tanpa membuka Editor, dan tidak ada scene besar yang rusak saat digabung.

| Assembly | Isi | Bergantung pada |
|---|---|---|
| Core | simulasi, data level, kejadian, kontrak antar modul | - |
| Gameplay | alur game, input, kamera, koin, perekam | Core |
| Characters / World / Feedback | karakter, dunia, suara dan efek | Core |
| Meta | simpanan, ekonomi, bahasa, iklan/toko | Core |
| UI | semua layar | Core, Meta |

- Modul mendaftar ke `Modules` lewat `[RuntimeInitializeOnLoadMethod(BeforeSceneLoad)]` dan bicara lewat `GameEvents`. Sediakan pengganti sederhana bila sebuah modul belum ada, supaya game selalu bisa dijalankan.
- Kosongkan semua variabel statis di `SubsystemRegistration`; kalau tidak, sisa sesi sebelumnya terbawa di Editor.
- Shader dan material yang dimuat dengan nama harus berada di folder `Resources`, kalau tidak ia hilang di build walau tampil di Editor.
- Untuk game berlayar banyak dan rencana lintas platform, pengguna lebih suka Domain murni + MVVM: lihat bagian Arsitektur di [aturan-dan-layar.md](aturan-dan-layar.md).
- Satuan meter dan detik, +Z ke tujuan. Komentar Bahasa Indonesia, nama simbol Bahasa Inggris.

## Simulasi murni

Rumus lompatan, tikungan, rem, dan penghalusan ada di [matematika.md](matematika.md); fungsinya sudah siap di `Core/Rumus.cs`.

`Motor` tidak mengenal GameObject dan maju dengan langkah tetap 1/120 detik. Keuntungannya besar:
- ribuan detik permainan bisa dites dalam hitungan detik,
- lintasan bisa diramal (untuk menaruh koin di busur lompatan yang benar-benar dilalui),
- autopilot memainkan level apa pun untuk tes, foto, dan video.

Semua angka rasa ada di ScriptableObject `Tuning`. Nilai final Sluncur ada di `acuan/meluncur/Settings/GlideTuning.asset`; yang terpenting: belok 68 derajat/dtk, respons kemudi 9, gravitasi 14, sudut menukik 48, mengayun naik 42, dorongan papan loncat 15, lompat ombak 6,5.

Beri kelonggaran waktu pada input (sekitar 0,15 detik) dan ingat lompatan yang ditekan sedikit terlalu awal (0,3 detik). Pemain merasa "jago", bukan "telat".

Peta yang jalannya bercabang tidak memakai `Route` satu arah, tetapi `Core/RoadGraph.cs` (tempat terdekat, lajur, rute tercepat, jalan ditutup). Cara memakainya ada di [motor-dan-kota.md](motor-dan-kota.md).

## Bantuan belok

Jalur diikuti dengan putaran umpan-maju: `(arah jalur di z+3 - arah di z-1) / 4 * laju * cos(yaw)`, dijumlahkan dengan kemudi pemain. `cos(yaw)` ada karena belokannya dihitung per meter z; tanpa itu pemain terlempar lebih jauh di jalur yang serong. Karena itu tikungan terasa mengalir dan pemain hanya memilih lajur. Saat tidak disentuh, tambahkan pelurusan lembut. Batasi selisih arah sekitar 35-55 derajat supaya pemain tidak bisa berbalik. Semua posisi benda dihitung **relatif terhadap garis tengah**, kalau tidak jaraknya kacau di tikungan. Sudah ada di `Motor.cs` kerangka.

## Level dari data

Satu JSON per level: potongan jalur (tenang, sungai, air terjun, danau) dengan panjang, lebar, belokan, ombak, turun; lalu titik penting (sasaran, landmark, koleksi) dalam `z` dan `offset` -1..1 terhadap lebar. Bentuk jalur dihitung deterministik dari data dan `seed`, sehingga fisika, gambar, dan tes melihat jalur yang sama.

Memperpanjang semua level sekaligus dilakukan saat memuat (`MissionStretch.cs`), bukan dengan menulis ulang 30 berkas. Kalau itu dilakukan, **target jumlah ikut berubah** (koin x3, pendaratan x2), dan posisi `z` di JSON tidak lagi sama dengan posisi di game. Hitung posisi sebenarnya sebelum memotret.

## Menaruh rintangan dan koin

Urutan perencana (`CoursePlanner`): portal di lintasan autopilot, papan loncat, bola kabel, lalu rintangan air. Aturannya:
- tidak ada rintangan 45 m di sekitar titik penting, 25-45 m di sekitar portal dan papan, dan di bibir serta kaki air terjun;
- tidak pernah menutup jejak koin;
- papan loncat ditaruh tanpa peduli autopilot sedang terbang atau tidak. Dulu ikut autopilot dan papan pertama baru muncul di 3,4 km;
- kotak pemicu papan dibuat tinggi (sekitar 4 m) supaya pemain yang sedang memantul tetap terpicu.

Koin hadiah (`RewardFish.cs`): letakkan `Motor` 2 m sebelum papan atau portal, jalankan ke depan, dan tebar koin di lintasannya. Saat pemicu berhasil, koin kelompok itu ditandai dan tersedot otomatis ketika pemain mendekat.

## Kamera

Jarak ikut 7 m, sudut pandang 60 melebar sampai 75 pada laju tertinggi, miring paling banyak 8 derajat, dan opsi "Kurangi gerakan" mematikan keduanya. Kalau daun atau benda menutupi karakter di tepi, **mundurkan bendanya**, jangan menjepit kamera: penjepitan pernah mendorong karakter keluar layar.

## Tes

Tes berlaku untuk semua level, sehingga level baru otomatis ikut diperiksa. Yang paling berguna:

| Tes | Menangkap |
|---|---|
| Autopilot menyelesaikan setiap level dalam rentang waktu wajar | level mustahil atau kepanjangan |
| Pemain tanpa sentuhan tetap di dalam 75 % lebar jalur | bantuan belok rusak |
| Pemain yang menghindar bertahan (paling banyak 3 benturan) | rintangan tidak adil |
| Target tambahan bisa dicapai pemain mahir, dan tidak tercapai oleh pemain pasif | target mustahil atau terlalu mudah |
| Setiap papan dan portal punya minimal 9 koin | hadiah kosong |
| Hadiah rata-rata per dunia sesuai rencana ekonomi | ekonomi bergeser |
| Jalur terbuka benar-benar bebas hiasan | pemain terhalang |
| Simpanan rusak bisa dipulihkan dari cadangan | kehilangan progres |
| Simulasi ribuan sesi (Python atau tes): lama sesi dan saldo pemain lemah, sedang, mahir | sesi kepanjangan, ekonomi buntu |

Tes yang dijalankan bersamaan: EditMode di proyek utama, PlayMode di salinan proyek (`cp -c -R`, lalu `rsync` folder `Assets`, `Packages`, `ProjectSettings` sebelum tiap kali jalan). Build Android dan Windows bisa jalan berbarengan di dua salinan yang sama.

Kalau tes gagal karena keputusan baru pengguna (misalnya level jadi 3x lebih panjang), ubah batas tesnya dan sebutkan di laporan. Kalau gagal karena sebab lain, perbaiki game-nya.

Salinan untuk jalan paralel: pertama `cp -c -R proyek salinan`, berikutnya `rsync -a --delete --exclude Library --exclude Temp --exclude Builds --exclude Logs proyek/ salinan/`. Hapus berkas hasil tes lama sebelum menjalankan; kalau kode gagal dikompilasi, hasil kemarin terbaca sebagai lulus.

PlayMode dipakai untuk hal yang hanya ada di scene: fisika roda, tombol di layar, urutan adegan. Sopir otomatis mengisi antarmuka input yang sama dengan pemain. Contoh 40-an tes ada di `acuan/jalan-raya/Tests/PlayMode/PrototypeDriveTests.cs`.

## Membagi kerja

Hanya bila pengguna meminta agen paralel. Tulis dulu Core dan kontrak antar modul sampai bisa dijalankan dengan pengganti sederhana, baru bagi per modul: Karakter, Dunia, Meta+UI, Suara+Efek, Level. Tiap agen bekerja di **salinan proyeknya sendiri** (`cp -c -R` di Mac nyaris tanpa ruang tambahan) karena satu proyek tidak bisa dibuka dua Unity. Kamu yang menggabungkan, menjalankan tes, dan memotret hasil gabungannya.

## Peta kode acuan

Di `acuan/meluncur/`:

| Kebutuhan | Berkas |
|---|---|
| Gerak lengkap: selancar, terbang, boost, tabrakan, nyawa | `Core/GlideMotor.cs`, `Core/GlideTuning.cs` |
| Bentuk jalur, memperpanjang level | `Core/RouteProfile.cs`, `Core/MissionStretch.cs` |
| Rintangan, papan, portal, koin hadiah | `Core/Course.cs`, `Core/RewardFish.cs`, `Gameplay/CourseView.cs`, `Gameplay/PickupField.cs` |
| Autopilot, koin biasa | `Core/RoutePilot.cs` |
| Satu jempol untuk menahan dan menggeser | `Core/GestureReader.cs` |
| Bintang dan benjol saat terbentur | `Characters/TokohView.Bonk.cs` |
| Karakter dari rumus (SDF) tanpa aset luar | `Core/Art/SdfMesher.cs`, `Characters/Editor/Sculpt.cs`, contoh pendek `Characters/Editor/ContohTokoh.cs` |
| Simpanan aman, ekonomi, iklan/toko yang aman untuk rilis | `Meta/SaveStore.cs`, `Meta/Economy.cs`, `Meta/Monetization.cs` |
| Layar dan komponen UI, dua bahasa | `UI/Kit.cs`, `UI/Widgets.cs`, `UI/Str.cs`, `UI/Screens/` |
| Suara, musik berlapis, efek | `Feedback/`, dan pembuatnya `acuan/audio/` |
| Tes isi level | `Tests/EditMode/MissionSim.cs`, `MissionAudit.cs`, contoh level `Core/Resources/Missions/` |
