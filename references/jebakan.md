# Masalah yang pernah terjadi

| Gejala | Penyebab sebenarnya | Penyelesaian |
|---|---|---|
| Air jadi garis-garis atau pita putih setelah beberapa menit | geseran tekstur `waktu * laju`, laju berbeda per titik | geser seragam, simpan waktu tempuh di uv. Tambahkan argumen seperti `--clock 300` (menambah nilai waktu di shader) dan potret pada menit ke-5 dan ke-20 |
| Benda buatan kode tampak melayang atau berlubang | urutan segitiga terbalik | periksa normal, potret dari dekat |
| Bloom dan warna akhir tidak menyala | data pascaproses renderer URP kosong | diisi di `ProjectSetup` |
| Shader magenta atau benda hilang di build | shader tidak dirujuk aset | taruh di `Resources` |
| Layar gelap di emulator | jalur Vulkan | OpenGL ES 3 dulu |
| Emulator 2 fps | gambar perangkat lunak | `-gpu host` |
| Papan loncat tidak terpicu saat boost | pemain sedang memantul di udara | kotak pemicu lebih tinggi, jangan syaratkan menyentuh air |
| Papan atau koin jarang sekali | penempatan ikut keadaan autopilot | taruh berdasarkan jarak |
| Pemain tak pernah terbentur saat diuji | autopilot sedang boost, jadi kebal | taruh rintangan uji sebelum boost pertama |
| Foto tidak menampilkan benda yang dicari | posisi di JSON direntangkan saat dimuat | hitung posisi sebenarnya |
| Kabut terpotong garis lurus | gumpalan menembus permukaan air | perkecil, pindahkan ke depan |
| Simpanan gagal di Android | SELinux menolak `link` | tulis sementara, salin, hapus, ganti nama |
| Pengguna melihat versi lama atau versi uji | pemasangan gagal diam-diam | cek `lastUpdateTime` |
| `PlayerInput` rancu saat kompilasi | bentrok dengan Input System | pakai nama lain (kerangka: `ControlInput`) |
| Foto kosong tanpa pesan | aplikasi Mac menerima folder relatif | beri alamat lengkap (sudah ditangani `shot`) |
| Build Android gagal dengan "Gradle build daemon has been stopped: stop command received" | Gradle dihentikan dari luar, biasanya oleh proyek Android lain di Mac yang sama | bukan salah proyek; ulangi `tools/unity.sh android`, hasil kompilasinya masih tersimpan. Jangan menjalankan `gradle --stop` sendiri |
| Gerak terasa beda di HP 30 fps dan 120 fps | `Lerp(x, tujuan, k*dt)` | `1 - exp(-k*dt)`, `Rumus.Damp` |
| Kendaraan tidak sanggup mengikuti tikungan yang radiusnya sudah benar | tikungan dibuat dengan Bezier, jari-jari terkecilnya `R·cos(θ/2)` | busur sejati, `Rumus.Rounded` |
| Mobil merayap di tanjakan walau rem penuh | sifat `WheelCollider` | gaya penahan saat hampir diam, lihat kendaraan.md |
| Garis pucat, duri, celah, atau lekukan palsu di model | macam-macam | tabel di model3d.md |
| Benda lenyap mendadak tanpa pesan | NaN dari `Sqrt` negatif, `Acos` di luar -1..1, atau bagi nol | jepit isinya |
| Foto pertama setelah scene dibuka tidak punya bayangan | peta bayangan belum siap | gambar dua kali, simpan yang kedua |
| Mobil lalu lintas saling menembus | benda kinematik tidak saling bertabrakan | `Footprint`, lihat jalan-raya.md |
| Dua mobil saling menunggu selamanya | semua pihak sopan, tidak ada yang mengalah | tabel kebuntuan di jalan-raya.md |
| Koin terlewat saat kencang | jarak dicek di `Update` | cek di `FixedUpdate`, atau jarak ke garis gerak |
| Mode mudah menerobos lampu hanya saat hujan | jarak rem dihitung dengan daya rem kering | kalikan `a` dengan daya rem cuaca |
| Bantuan setir jadi kacau setelah setir disetel | autopilot memakai batas sudut lama | satu fungsi batas untuk pemain dan autopilot |
| Rujukan aset kosong setelah membuat scene lewat skrip | aset dimuat sebelum `NewScene`/`OpenScene` | muat setelah scene dibuka |
| Skrip Editor mengubah benda yang salah | dicari dengan nama umum (`First(t => t.name == "Visual")`) | cari dari induknya |
| Rahang atau sendi berputar terus | putaran ditambahkan tiap bingkai | hitung dari putaran awal |
| Tes "lulus" padahal kode rusak | hasil tes lama terbaca | hapus dulu (`tools/unity.sh test` sudah) |
| Tangkapan layar Mac kosong | game berhenti saat jendela tidak di depan | `runInBackground = true` (sudah di kerangka) |
| Teks tidak terlihat di layar UI Toolkit | tertutup elemen yang ditulis setelahnya, atau kalah aturan USS | urutkan UXML, periksa kekhususan aturan |
| Pencapaian baru kosong untuk pemain lama | hitungannya mulai dari nol | hitung ulang dari catatan lama saat simpanan dibuka |
| Tanah putih polos di Android, normal di Mac | shader Terrain bawaan URP di OpenGL ES (sebab pastinya belum dibuktikan) | shader tanah sendiri, 5 tekstur (`~/ojek-simulator`, `NarikGround.shader`) |
| Orang berdiri merentangkan tangan di build | nama yang diberikan ke `AddClip` berbeda dari nama aset klip, jadi Unity membuat salinan yang tidak ikut tersimpan | `AddClip(klip, klip.name)`, dan catat galat bila klip tidak ditemukan |
| Rok, kerudung, atau visor hilang | penyederhanaan memakan bagian tipis, atau pemanggang membuang bahan tembus | bandingkan luas dan daftar bagian (visual.md) |
| Pinggiran rambut atau kerudung kelabu | muka belakang helai tipis menerima cahaya terbalik | balik normalnya, samakan warna teksturnya |
| Motor atau mobil terkunci di pagar | laju putar sebanding laju, jadi nol saat diam | izinkan putaran kecil saat gas ditekan |
| "Kembali ke jalan" berulang tanpa hasil | ditaruh lagi di titik yang terhalang | cari titik kosong di sepanjang lajur |
| Lalu lintas macet lagi walau ada batas waktu | hitungan menunggu kembali nol tiap mobil maju sedikit | kurangi pelan, bukan dinolkan |
| Kejadian sama terjadi dua kali di satu sesi | dua sumber (jadwal dan lubang jalan) tidak saling tahu | satu penanda per sesi untuk semua sumber |
| Mode santai menabrak dari belakang | gas otomatis tidak melihat kendaraan depan | kurangi laju memakai celah ke kendaraan searah |
| Setelan proyek berbeda di salinan build | skrip build menulis `ProjectSettings` di salinan | salin balik sebelum salinan dihapus |
| Ukuran build di log ratusan MB | itu ukuran sebelum dimampatkan | lihat ukuran berkas APK |

## Salah tafsir yang pernah terjadi

- "Pendulum listrik oranye" ternyata **bola penanda di kabel**. Untuk benda yang tidak lazim, cari gambarnya dulu atau tanyakan.
- "Koin lebih banyak kalau berhasil loncat" ternyata koin **yang sudah terpasang** seperti di Sonic, bukan yang muncul mendadak.
- "Percikan air sangat real" dikerjakan terlalu kuat, lalu dikurangi terlalu jauh sampai tidak terlihat. Untuk efek layar, mulai dari sedang dan tunjukkan fotonya.
- "Air terjun kacau" diperbaiki di tempat yang salah karena garis yang dimaksud ada di bibirnya. Lihat kotak merah di gambarnya.

- "Pakai pattern yang common" berarti pola yang lazim di Unity, bukan struktur `commonMain` KMP.
- "Gap 32px padding 16px" pernah tertukar. Gap = jarak antar kotak, padding = ruang di dalam kotak; ulangi pemahamanmu di laporan.
- "Setirnya liar" dijawab dengan mengecilkan sudut, lalu jadi kaku. Cari rumusnya, jangan memindahkan angka ke ujung lain.
- "Jangan dikasih tahu gini" tentang pesan polisi: pemain diberi tahu keadaannya, bukan rumus di baliknya.
- "Emulator unity" berarti Device Simulator di Editor, bukan emulator Android (perangkat.md).
- "Saat berhenti kami harus turun" adalah salah ketik "kaki": kaki menapak ke jalan, bukan orangnya turun dari motor. Pesan pengguna diketik cepat; baca bersama kalimat sekitarnya.
- "Cek semua serpihan" berarti seluruh model, dalam dan luar, bukan satu gambar yang dikirim.
- Lensa lampu dibuat bening sesuai permintaan, tetapi lubang badan di belakangnya jadi terlihat. Setelah membuat sesuatu tembus pandang, periksa apa yang ada di baliknya.

## Alat di Mac

- **Jangan pernah `pkill` atau `killall`.** Satu pola yang salah pernah menutup belasan aplikasi pengguna (Slack, browser, catatan, terminal, emulator). Simpan PID proses yang kamu jalankan sendiri (`$!`) dan hentikan hanya PID itu.
- Perintah latar belakang yang dibatalkan hook tidak pernah mulai. Pastikan benar-benar jalan sebelum menunggu.
- zsh tidak memecah variabel tanpa kutip. Untuk daftar argumen pakai skrip bash.
- `timeout` tidak ada; `sed -i` butuh `''`.
- Nama berkas di dalam APK bisa hanya berbeda huruf besar-kecil dan saling menimpa di disk Mac. Baca dengan `unzip -p`.
- `rm -rf $VAR/*` berbahaya bila variabelnya kosong; pakai `"${VAR:?}"`.
- Hook Serena kadang membatalkan satu perintah ("Too many consecutive ..."). Seluruh perintah itu tidak dijalankan, jadi ulangi.
