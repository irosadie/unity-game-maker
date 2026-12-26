---
name: unity-game-maker
description: Membuat game Unity 6 mobile dari nol sampai siap unggah (PRD, kerangka proyek, gerak, level, visual HD, aset CC0, efek, tes, tangkapan layar otomatis, emulator/HP, APK/AAB, video promo, rilis Play Store), memakai alur, rumus teruji, dan keputusan final pengguna dari game Sluncur, Ruang Kemudi, Antar Ompreng, dan simulator ojek NARIK. Pakai skill ini setiap kali pengguna minta dibuatkan game, "bikin game", "buatkan PRD game", "pakai unity", game satisfying/casual/runner/surfing/meluncur, game mobil/motor/ojek/truk/balap/parkir/mengemudi/simulator, peta terbuka, prototipe game dari screenshot atau iklan, atau minta menambah level, rintangan, boost, koin, air, kamera, efek, HUD, fisika, model 3D Blender, memperbaiki model yang bolong atau berserpihan, build APK, menjalankan game di emulator, merekam gameplay untuk promosi, atau menyiapkan rilis game Unity, walaupun skill ini tidak disebut. Also use for any request to build, extend, polish, capture or ship a Unity mobile game.
---

# Unity Game Maker

Alur yang menghasilkan empat game, seluruhnya dari baris perintah: Sluncur (meluncur 3D, 30 level, tiga dunia), Ruang Kemudi (simulator mengemudi manual dan matic, Android + Windows), Antar Ompreng (mengantar makanan dengan truk di dunia realistis, lalu lintas, polisi, cuaca), dan NARIK (ojek online di peta berbukit yang jalannya bercabang, sesi 3-7 menit). Pengguna sudah mencoret-coret hasilnya lewat banyak putaran revisi. **Hasil revisi itu adalah standar awal game berikutnya**, bukan sesuatu yang perlu ditemukan ulang.

## Mulai dari sini

1. Baca [references/keputusan-final.md](references/keputusan-final.md). Isinya keputusan pengguna yang sudah final beserta angkanya. Terapkan sejak versi pertama supaya pengguna tidak perlu meminta hal yang sama dua kali. Permintaan baru di percakapan ini selalu menang atas isi berkas itu.
2. Tentukan posisi pekerjaan, lalu masuk ke tahap yang sesuai. Tidak semua permintaan mulai dari tahap 1.

| Permintaan | Mulai di |
|---|---|
| "Buatkan game / PRD ..." | Tahap 1 |
| Sudah ada PRD atau konsep, "aplikasikan" | Tahap 2 |
| Game sudah ada, minta fitur atau revisi | Putaran revisi (di bawah) |
| Simulator mengemudi: kopling, parkir, belajar | Tahap yang sesuai, ditambah [references/kendaraan.md](references/kendaraan.md) |
| Game mobil, truk, atau motor di jalan yang santai: antar barang, kejar waktu, polisi | Tahap yang sesuai, ditambah [references/jalan-raya.md](references/jalan-raya.md) |
| Game motor, ojek, peta bebas bercabang dengan GPS, order, sesi berdurasi tetap | Tahap yang sesuai, ditambah [references/motor-dan-kota.md](references/motor-dan-kota.md) |
| Koin, garasi, pencapaian, HUD, menu, bahasa, aturan yang bertabrakan | [references/aturan-dan-layar.md](references/aturan-dan-layar.md) |
| "Detailkan", "cek serpihan", model rusak atau bolong | [references/model3d.md](references/model3d.md) |
| "Buka di emulator", "coba di HP" | [references/perangkat.md](references/perangkat.md) |
| "Siap upload", "rekam buat promosi", "commit" | [references/rilis.md](references/rilis.md) |

Baca berkas referensi hanya saat tahapnya tiba:

| Berkas | Isi |
|---|---|
| [keputusan-final.md](references/keputusan-final.md) | Standar pengguna: rasa main, level, visual, efek, cara kerja |
| [prd.md](references/prd.md) | Kerangka PRD dan cara membaca screenshot referensi |
| [gameplay.md](references/gameplay.md) | Arsitektur, simulasi, level, rintangan, hadiah, autopilot, tes |
| [matematika.md](references/matematika.md) | Rumus gerak, lompatan, jalur, rem, input, kamera, bayangan, acak, keseimbangan, dan cara memeriksanya. Baca sebelum menulis atau menyetel gerak |
| [kendaraan.md](references/kendaraan.md) | Mesin, kopling, ban, parkir, lalu lintas, spion, tes fisika |
| [jalan-raya.md](references/jalan-raya.md) | Setir tombol yang pas, mode mudah, lalu lintas tanpa tembus, lampu, polisi, cuaca, bukit, peta mini, tes |
| [motor-dan-kota.md](references/motor-dan-kota.md) | Gerak motor, kaki dan tangan pengendara, kamera drone dan mata, jaringan jalan, GPS, tanah berbukit, lalu lintas bercabang, sesi pas waktu, kejadian acak, bot |
| [aturan-dan-layar.md](references/aturan-dan-layar.md) | Aturan yang bertemu, peluang, ekonomi, pencapaian, simpanan, HUD, dua bahasa, online, MVVM |
| [model3d.md](references/model3d.md) | Blender ke Unity, mencari lubang dan serpihan, kaca, HUD dari 3D, lisensi |
| [visual.md](references/visual.md) | Dunia, air, air terjun, aset CC0, efek kamera, warna, anggaran gambar |
| [perangkat.md](references/perangkat.md) | Emulator, HP, mengukur kelancaran |
| [rilis.md](references/rilis.md) | Git, cek APK, AAB, Play Store, video promo |
| [jebakan.md](references/jebakan.md) | Masalah yang pernah terjadi dan penyebab sebenarnya. Baca saat ada yang aneh |

**Kode acuan.** Bila `~/game-sluncur` ada, itu contoh lengkap yang bekerja (commit acuan `260d64b`; salinan di GitHub: repo private `game-sluncur` milik pengguna). Ambil dan sesuaikan bagian yang cocok alih-alih menulis dari nol; peta berkasnya ada di gameplay.md dan visual.md. Untuk kendaraan, alur Blender, dan HUD 3D, acuannya `~/license-simulator` (bukan repo git; petanya di kendaraan.md dan model3d.md). Untuk mengemudi di jalan, dunia realistis, MVVM dengan UI Toolkit, garasi, dan pencapaian, acuannya `~/mbg2` (bukan repo git; petanya di jalan-raya.md). Untuk motor, peta bebas, dan order, acuannya `~/ojek-simulator` (bukan repo git; petanya di motor-dan-kota.md). Hanya baca, jangan ubah proyek itu ketika sedang membuat game lain. Identitas Sluncur (kucing Moci, nama, dunia, cerita) tidak ikut disalin kecuali diminta: yang diwariskan adalah mutu dan cara kerjanya.

## Tahap

### 1. Konsep dan PRD
Pahami referensi (screenshot, iklan, nama game), lalu tulis `PRD.md` mengikuti prd.md. Pisahkan yang terlihat di gambar dari yang ditebak. Tiru rasanya, bukan aset, karakter, nama, atau logonya.

Kalau pengguna hanya minta PRD, berhenti di sini dan tunjukkan keputusan yang masih terbuka. Kalau pengguna minta game-nya, lanjut tanpa menunggu persetujuan untuk hal yang punya jawaban wajar; sebut pilihanmu di laporan.

### 2. Kerangka yang bisa jalan
```
~/.claude/skills/unity-game-maker/scripts/buat_proyek.sh FOLDER NamaRuang "Judul Game" com.nama.game [tegak|mendatar]
cd FOLDER && tools/unity.sh setup && tools/unity.sh test && tools/unity.sh mac && tools/unity.sh shot Captures/awal --times 1,4,8
```
Hasilnya game kotak abu-abu yang sudah bisa dimainkan: jalur berkelok, bantuan belok, boost, autopilot, tes, dan perekam. Perekam dan autopilot ada sejak hari pertama karena dari situlah semua pemeriksaan berikutnya berasal; tanpa itu kamu menebak-nebak tampilan. Kerangka ini cocok untuk game bergerak maju. Untuk genre lain, pertahankan pembagian modul, `tools/`, `Editor/`, dan `CaptureTool`, lalu ganti `Motor`, `Level`, dan `Autopilot`.

ID aplikasi tidak bisa diganti setelah unggahan pertama ke Play Store. Usulkan satu dan sebutkan hal itu ke pengguna.

### 3. Rasa main
Kerjakan gerak, kamera, boost, dan rintangan dengan kotak abu-abu sampai enak dan semua level bisa diselesaikan autopilot. Kotak abu-abu ini untuk pemeriksaanmu; jangan disodorkan ke pengguna untuk dinilai, karena yang ia nilai pasti tampilannya. Lihat gameplay.md. **Hitung dulu, baru setel:** turunkan angka dari rasa yang diinginkan lewat matematika.md, pakai fungsi di `Core/Rumus.cs`, dan cek tabel keseimbangannya setiap kali angka berubah. Grafis bagus tidak menolong gerak yang membosankan; kritik pertama pengguna justru soal ini.

### 4. Isi dan dunia
Level dari data JSON, dunia dari kode ditambah aset CC0. Lihat visual.md. Satu dunia dulu sampai bagus, baru gandakan.

### 5. Rasa memuaskan
Setiap kejadian penting (melompat, mendarat, mengambil koin, boost, tabrakan, selesai) punya gambar, suara, dan getar. Tabelnya ada di prd.md. Suara dan musik dibuat skrip sendiri, jadi bebas lisensi: contoh di `~/game-sluncur/tools/audio/`.

### 6. Tampilan layar, simpanan, ekonomi
HUD, peta level, hasil, gagal, jeda, pengaturan, dua bahasa (Indonesia dan Inggris). Simpanan ditulis aman (berkas sementara lalu ganti nama, plus cadangan). Iklan dan toko palsu hanya dikompilasi di build pengembangan; di build rilis tombolnya hilang sampai SDK asli dipasang.

### 7. Perangkat, lalu rilis
Emulator berjendela untuk memastikan jalan, HP sungguhan untuk menilai kelancaran (pengguna belum punya HP Android; pilihannya di perangkat.md). Lihat perangkat.md dan rilis.md.

## Putaran revisi

Sebagian besar umur proyek ada di sini. Pola yang terbukti:

1. **Tangkap maksudnya.** Pesan pengguna pendek dan santai, sering disertai gambar dengan tanda panah atau kotak merah. Buka gambarnya dan cari benda yang ditandai. Kalau ia menyebut game lain ("kaya koin di Sonic"), ikuti cara kerja game itu persis. Kalau permintaan punya dua tafsiran yang hasilnya jauh berbeda, tanyakan satu kalimat; selebihnya kerjakan.
2. **Lihat keadaan sekarang** dengan `tools/unity.sh shot` di tempat yang dikeluhkan. Temukan penyebab, bukan cuma gejalanya.
3. **Ubah** sekecil yang cukup. Bila ada aset atau kode yang digantikan, buang yang lama supaya proyek tidak menumpuk sisa.
4. **Build, tes, potret** (lihat Pemeriksaan). Buka fotonya dan nilai jujur: apakah pengguna akan mengeluhkan hal yang sama lagi? Kalau iya, ulangi sebelum melapor.
5. **Lapor** singkat dengan gambar sebelum/sesudah.
6. **Catat.** Permintaan revisi = keputusan final. Tulis ke bagian "Keputusan final" di `PRD.md` proyek (keputusan, angka, alasan) supaya tidak terbalik di putaran berikutnya. Kalau keputusannya berlaku untuk game mana pun, tawarkan menambahkannya ke keputusan-final.md skill ini.

Angka dari pengguna dipakai apa adanya ("kurangi 35 %" berarti dikali 0,65), dan hanya pada hal yang ia sebut. Pujian seperti "waktunya udah pas" berarti bagian itu dikunci.

Saat pengguna bertanya ("apa dihapus aja?", "kontras udah bagus?"), jawab dengan pendapat dan alasan, ukur bila bisa (`scripts/kontras.swift`), beri gambar perbandingan, lalu tunggu pilihannya sebelum mengubah game.

## Pemeriksaan

Sesudah perubahan apa pun yang terlihat atau terasa:

```
tools/unity.sh mac                               # build cepat, 10-30 detik setelah yang pertama
tools/unity.sh test &                            # boleh bersamaan dengan foto, karena foto memakai build
tools/unity.sh shot Captures/x/a --level w1_01 --from 800 --times 1,3 &
tools/unity.sh shot Captures/x/b --level w1_01 --cam 0,30,760,0,30 --times 1 &
wait
swift ~/.claude/skills/unity-game-maker/scripts/lembar.swift Captures/x/semua.png Captures/x/a/*.png Captures/x/b/*.png
```

- Buka lembar gambarnya. Kode yang lolos kompilasi belum berarti tampilannya benar.
- Baris `CAPTURE TUMPANG` di hasil `shot` = ada tulisan yang saling menimpa. Perbaiki sebelum melapor, lalu potret layar yang sama di 16:9, 20:9, dan mode kidal bila ada.
- Model baru atau berubah: jalankan `scripts/cek_mesh.py` lebih dulu (model3d.md), 10 detik, menemukan bagian yang akan bolong di Unity.
- Semua pemeriksaan senyap (perangkat.md). `shot` tidak bersuara kecuali diberi `--audio`.
- Aturan baru: periksa pertemuannya dengan aturan lain (aturan-dan-layar.md) dan tambahkan barisnya di PRD.
- Rumus baru: tambahkan tes yang membandingkannya dengan simulasi langkah kecil, bukan dengan dirinya sendiri.
- Potret dari sudut pemain **dan** sudut dekat. Banyak cacat hanya terlihat di salah satunya.
- Efek yang bergerak dipotret juga setelah waktu lama (lihat `--clock` di jebakan.md): ada bug yang baru muncul setelah beberapa menit.
- Satu proyek hanya bisa dibuka satu Unity. Jalankan build dan tes berurutan; yang paralel adalah fotonya, maksimal empat sekaligus.
- Kode sementara (log, pemicu paksa) dihapus dan build terakhir diulang sebelum melapor. APK uji pernah tertinggal di emulator dan membuat pengguna mengira game-nya rusak.

## Cara melapor

Bahasa Indonesia santai, singkat, tanpa istilah teknis yang tidak perlu. Kalimat pertama adalah hasilnya, lalu gambar, lalu yang berubah. Sebutkan apa yang diuji dan apa yang **belum**, terutama kelancaran di HP sungguhan, suara, dan rasa kontrol di tangan, karena itu tidak bisa dibuktikan dari Mac. Jangan menyebut sesuatu jadi kalau cuma mirip: pengguna akan bertanya ("airnya udah ngalir lewat batu?") dan jawabannya harus sama dengan laporan.

## Batas

- Commit dan push hanya bila diminta. Kata sandi kunci rilis tidak pernah masuk ke git, chat, atau log; satu-satunya tempat di proyek adalah folder `keystore/` yang diabaikan git, bila pengguna mau build tanpa mengetik (rilis.md).
- Jangan mengunduh aset sebelum lisensinya jelas; utamakan CC0 dan catat sumbernya di `SUMBER.md`.
- Hentikan hanya proses yang kamu jalankan sendiri, lewat PID-nya. Jangan pernah `pkill` atau `killall`.
- Jangan mengambil alih emulator yang sedang dipakai pekerjaan lain, dan jangan membuka kunci HP pengguna.
- Agen paralel hanya bila pengguna memintanya. Caranya ada di gameplay.md, bagian "Membagi kerja".
