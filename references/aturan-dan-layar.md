# Aturan, ekonomi, dan layar

Pelajaran dari Antar Ompreng yang berlaku untuk game apa pun dengan beberapa aturan sekaligus, koin, dan menu. Kode acuan di `acuan/jalan-raya/`: aturan di `Domain/`, layar di `Presentation/` dan `UI/`.

Isi: [Aturan yang bertemu](#aturan-yang-bertemu) · [Satu peringatan](#satu-peringatan-saja) · [Peluang](#peluang-dan-nilai-harapan) · [Koin dan garasi](#koin-dan-garasi) · [Pencapaian dan misi harian](#pencapaian-dan-misi-harian) · [Simpanan](#simpanan) · [HUD dan tombol](#hud-dan-tombol) · [Bahasa](#bahasa) · [Fitur online](#fitur-online) · [Arsitektur](#arsitektur)

## Aturan yang bertemu

Pengguna meminta: "analisa flow game, pastikan tidak overlap aturan satu dan yang lain". Kerjakan sejak PRD: tulis semua aturan di baris dan kolom tabel, lalu jawab tiap pertemuan yang mungkin. Contoh lengkap ada di `acuan/prd/jalan-raya.md`, "Kalau dua aturan bertemu".

Prinsip yang dipakai:
1. **Satu kejadian dihukum satu kali.** Bensin tidak berkurang selama dikejar polisi, jadi tidak kena tilang dan derek sekaligus.
2. **Yang tidak bisa dihindari bukan pelanggaran.** Bensin habis lalu menggelinding lewat lampu merah tidak dihitung.
3. **Pengaman tidak menghapus catatan.** Surat bebas denda menghapus denda dan waktu, tetapi bintangnya tetap paling banyak dua.
4. **Mulai ulang bukan jalan pintas.** Pelanggaran tetap memutus rekor walau level diulang.
5. **Keadaan yang masih berjalan diselesaikan saat level berakhir.** Tiba saat dikejar = denda biasa, disebut di layar hasil.
6. **Batas lunak boleh mundur, batas keras tidak.** Cuaca memundurkan target, bukan batas gagal.

Tiap baris tabel jadi satu tes.

## Satu peringatan saja

Peringatan yang bertumpuk tidak dibaca. Pilih satu lewat fungsi murni (`NoticeBoard.Choose`) yang bisa dites: yang butuh tindakan **sekarang**, lalu kabar baru, lalu saran. Urutan di Antar Ompreng: dikejar, bensin habis, lampu merah selagi melaju, kabar (cuaca, bonus, tumpah), lampu merah saat sudah berhenti, genangan, polisi tidur, tikungan, bensin menipis. Perhatikan lampu merah muncul dua kali: begitu pemain berhenti, kabar lain boleh menggantikannya.

Isi pesannya apa yang bisa dilakukan, bukan rumusnya.

## Peluang dan nilai harapan

- Untuk pilihan berisiko, hitung `peluang × akibat` kedua sisi sebelum memasang angka. Selisih sekitar 20 % membuat pilihan terasa sungguhan; lebih dari dua kali lipat berarti hanya ada satu pilihan yang masuk akal.
- Kejadian acak sebanyak n kali: peluang terjadi paling sedikit sekali `1 - (1-p)ⁿ`. Inilah yang dirasakan pemain, bukan p. Pengguna mengeluh "kebanyakan", periksa n dulu, baru p.
- Acak kecil di nilai yang sudah sebanding dengan kejadiannya (benturan keras tumpah lebih banyak) terasa adil. Acak yang mengalahkan keterampilan tidak.
- Dadu dimasukkan sebagai `Func<int>` supaya tes bisa menentukan hasilnya.
- Hal yang harus sama di semua HP pada hari yang sama (misi harian) memakai `Rumus.StableHash` atas tanggal, bukan `GetHashCode` atau `System.Random` yang hasilnya boleh berbeda antar versi.
- Rem darurat: kejadian yang menunggu syarat (jalan kosong, mobil di dekat pemain) selalu punya batas waktu dan hasil pengganti. Kalau tidak, permainan tertahan tanpa sebab yang terlihat.

## Koin dan garasi

- Koin tanpa kegunaan langsung ditanyakan pengguna. Sediakan tempat memakainya sejak koin pertama ada.
- Garasi Antar Ompreng: cat 300 (4 warna), klakson 400-500, sopir lain 700, peningkatan 800-1.500 (tangki, turbo, bumper, ban hujan), surat bebas denda 400 untuk 3 kali. Belanja sekali seumur hidup totalnya 7.800; semua pencapaian memberi 3.900. Jadi separuhnya harus datang dari bermain. Hitung dua angka ini setiap menambah barang.
- Lama mengumpulkan = harga / pendapatan bersih per level. Sasaran awal yang wajar: barang pertama dalam 2-3 permainan, yang termahal 10-15. Ini usulan, belum diuji ke pemain.
- Peningkatan memperlunak satu kesulitan tertentu, bukan membuat semuanya mudah. Ban hujan mengembalikan **sebagian** cengkeraman (`Lerp(cengkeraman, 1, bantuan)`).
- Sebelum membeli ada konfirmasi. Barang gratis selalu ada sebagai pilihan awal.

## Pencapaian dan misi harian

- Versi pertama membuka sekitar lima pencapaian di perjalanan pertama. Terlalu murah. Susunan yang diterima, 20 buah: 4 di awal, 9 soal keterampilan dan keberanian (dalam 15 permainan), 7 jangka panjang.
- Setiap pencapaian memakai ukuran berbeda atau target yang jauh berbeda. Tesnya: permainan pertama yang sempurna membuka **tepat dua**.
- Beri hadiah juga untuk kenakalan yang berhasil (nyaris menabrak, tiba di menit terakhir), dihitung hanya bila sampai.
- Misi harian tiga: satu soal sampai, satu soal mengemudi baik, satu soal kegiatan di jalan. Dengan begitu dua misi tidak selesai oleh hal yang sama.
- Hitungan dari permainan yang gagal tetap masuk bila kejadiannya sungguh terjadi.

## Simpanan

- ID barang, misi, dan pencapaian tersimpan, jadi **tidak pernah berubah**. Target misi berubah = ID baru (`red_lights_2`).
- Menaikkan target pencapaian tidak mencabut milik pemain lama. Pencapaian baru dihitung dari catatan lama saat simpanan dibuka.
- Selalu ada tes yang membuka simpanan versi lama.
- Rekor yang mustahil (waktu lebih cepat dari laju tertinggi) ditolak sebelum disimpan atau dikirim.

## HUD dan tombol

Acuan 1920 × 1080, UI Toolkit.

| Hal | Nilai akhir | Yang dikeluhkan |
|---|---|---|
| Ruang kiri-kanan tulisan di tombol | minimal 32 px, lebar mengikuti tulisan, seragam sehalaman | "text ke ujung button terlalu mepet" |
| Kartu pilihan level | jarak antar kartu 32 px, ruang dalam 16 px | dua angka itu pernah tertukar |
| Isi HUD | yang sudah ada di dashboard tidak diulang; di atas cukup waktu dan jarak | "yang atas mubazir ngga?" |
| Tombol setir, gas, rem | gambar dari Blender, ikut bergerak saat dipakai dari keyboard | |

- Untuk tiap angka di layar tanyakan: keputusan apa yang berubah karenanya? Tidak ada = hapus.
- **Tidak ada tulisan yang saling menimpa.** Label tambahan (misalnya "Takut ngebut") punya baris sendiri, tidak ditumpangkan ke judul. Perekam di kerangka memeriksanya di tiap foto (`Gameplay/TextOverlap.cs`, UI Toolkit dan uGUI) dan mencatat `CAPTURE TUMPANG`. Ia mengukur huruf, bukan kotak label, dan tidak menghitung tulisan yang tertutup panel buram. Uji dengan isi terpanjang: nama tempat, harga jutaan, dan bahasa yang lebih panjang.
- Yang menutupi tombol atau spidometer tidak tertangkap pemeriksaan itu; lihat fotonya.
- `SafeAreaPadding` untuk poni HP. Potret di 16:9 dan 20:9.
- Di UI Toolkit, aturan USS yang lebih spesifik menang diam-diam, dan elemen yang ditulis lebih akhir di UXML menutupi yang sebelumnya (teks terjemahan pernah hilang di balik bilah film).
- Mengetik nama di kolom teks tidak boleh memicu pintasan keyboard.

## Bahasa

- **Bahasa awal Inggris**, Indonesia bisa dipilih di pengaturan (keputusan Antar Ompreng; game lain tanyakan pasarnya). Game selalu menyediakan keduanya.
- Satu tabel (`Strings`: kunci, Inggris, Indonesia) dan `Loc.T("kunci")`. Tidak ada tulisan langsung di kode atau UXML. Hindari `const` atau `static readonly` untuk teks karena nilainya terkunci di bahasa pertama.
- Tes: tiap kunci punya kedua bahasa dengan lubang `{0}` yang sama, dan tiap kunci di layar ada di tabel.
- Potret tiap layar di kedua bahasa; panjang tulisannya berbeda.

## Fitur online

Urutan nilainya: bermain penuh tanpa akun dan tanpa sinyal lebih dulu, lalu pengumuman, masuk akun opsional, papan peringkat paling akhir.

- Semua lewat antarmuka (`IOnlineService`) dengan versi kosong. Tanpa berkas konfigurasi, tombolnya hilang dan build tetap jadi.
- Masuk akun wajib disertai hapus akun. Yang dikirim ke server harus sama dengan formulir keamanan data.
- Daftar level ada di dua sisi (game dan server); menambah level berarti mengubah keduanya.
- Rancangan yang sudah jalan ada di `acuan/prd/online.md`, kodenya di `acuan/jalan-raya/Data/Online/`. Kunci dan rahasia tidak disalin ke proyek lain.

## Arsitektur

Pengguna terbiasa dengan Kotlin Multiplatform dan MVVM. "Pakai pattern yang common" berarti **pola yang lazim di Unity**, bukan menyalin KMP. Jelaskan dengan padanannya:

| Unity | Padanan |
|---|---|
| `Domain` (C# murni, tanpa `UnityEngine`) | use case dan entity |
| `Presentation`: UI Toolkit + ViewModel | layar + ViewModel |
| `Gameplay`: MonoBehaviour | bagian platform |
| `Data`: repository JSON | repository |
| `App/AppBootstrap` | modul Koin |
| `PlatformFactory` (satu-satunya `#if UNITY_ANDROID`) | expect/actual |

Presentation dan Gameplay tidak saling mengenal; hanya App yang menyambungkan. Batasnya dijaga berkas `.asmdef`, jadi pelanggaran gagal dikompilasi. Untuk game kecil bergerak maju, susunan di gameplay.md lebih ringkas dan tetap boleh.
