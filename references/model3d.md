# Model 3D: dari Blender ke Unity tanpa serpihan

Untuk benda yang dilihat dari dekat: mobil, kabin, senjata, karakter, tombol HUD. Pengguna memeriksa dengan memperbesar layar, dan putaran revisi Ruang Kemudi sebagian besar soal ini ("lampu bening", "detailkan", "cek semua serpihan"). Contoh lengkap: `acuan/blender/kendaraan/` (`lib.py`, `car_ext.py`, `car_int.py`).

Isi: [Alur](#alur) · [Memeriksa](#memeriksa) · [Gejala dan sebab](#gejala-dan-sebab) · [Sumbu dan ukuran](#sumbu-dan-ukuran) · [Kaca](#kaca) · [HUD dari 3D](#hud-dari-3d) · [Lisensi](#lisensi)

## Alur

1. Semua lewat skrip Blender tanpa jendela, jadi hasilnya bisa diulang. Perbaiki skripnya, jangan FBX-nya. Satu proses Blender sekali jalan.
2. Buka model asli, terapkan modifier, buang bagian yang tak terlihat, satukan bahan, sederhanakan, ekspor FBX + JSON bahan. Importer di Unity membuat bahan dari JSON itu.
3. Buat ulang scene, potret, bandingkan dengan foto sebelumnya di posisi yang sama.
4. Simpan salinan skrip sebelum perubahan besar.

Bagian yang rusak parah (rangka jendela bekas potongan, pilar robek) **dibangun ulang**, bukan ditambal. Tambalan di atas potongan bergerigi selalu tampak dari satu sudut.

Mobil Ruang Kemudi: badan 117 ribu dan kabin 88 ribu segitiga. Itu lancar di emulator dengan GPU Mac tetapi belum diukur di HP; untuk mobil lalu lintas pakai jauh lebih sedikit.

## Memeriksa

**Di Blender**, 10 detik per model:
```
/Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup --disable-autoexec \
  -P ~/.claude/skills/unity-game-maker/scripts/cek_mesh.py -- Model.fbx Captures/mesh [--dari x,y,z] [--sembunyi Nama]
```
Warna rata tanpa cahaya. Magenta terang = bolong di Unity (hanya ada sisi belakang). Mencetak jumlah piksel bolong, pulau 1-2 muka, dan tepi terbuka. `--dari` untuk melihat dari dalam. Tepi terbuka tidak selalu salah; piksel bolong di tempat yang terlihat pemain selalu salah. Garis satu piksel di sambungan dua benda biasanya wajar bila benda pasangannya ada di berkas lain.

**Di Unity**, sapuan foto (contoh `acuan/simulator/Editor/PhotoBooth.cs`): mobil dipindah ke tempat kosong dengan latar magenta, lalu dipotret dari mata pemain di semua arah yang bisa ditoleh (5 arah × 3 tinggi), dari luar berkeliling (8 × 2), dan dari dekat di tiap roda dan bumper. Magenta yang bukan lewat jendela = lubang.

**Di game**, dari tiap kamera, lalu perbesar potongannya. Beberapa cacat hanya muncul di sini karena cahaya, MSAA, dan resolusinya berbeda: garis putus-putus di bumper lolos dari sapuan dan baru ketahuan di kamera belakang.

Untuk memisahkan penyebab, ubah **satu** hal lalu potret lagi di tempat yang sama:

| Uji | Bila cacatnya hilang |
|---|---|
| Warna rata tanpa cahaya | bentuknya utuh; sebabnya normal, bayangan, atau pantulan |
| Tanpa bayangan | gerigi bayangan |
| Tanpa MSAA | kilap di tepi tipis |
| Nilai warna pikselnya | magenta = tembus latar; kebiruan pucat = pantulan langit |

## Gejala dan sebab

| Gejala | Sebab | Penyelesaian |
|---|---|---|
| Garis pucat putus-putus di tepi bumper | sisi setebal beberapa milimeter dari modifier `SOLIDIFY` memantulkan langit | lewati `SOLIDIFY` untuk bagian yang belakangnya tak pernah terlihat |
| Lekukan palsu berbentuk V di pintu | normal disalin (`DATA_TRANSFER`) dari model asli setelah disederhanakan | hapus normal kustom, haluskan menurut sudut 30°, `WEIGHTED_NORMAL` dengan `keep_sharp` |
| Permukaan bolong dari satu sisi | muka terbalik; Blender menampilkannya, Unity tidak | `recalc_face_normals`, atau `flip_normals` untuk bagian dalam lampu. Skala minus juga membalik muka |
| Duri hitam di dekat roda, batang melintang di velg | benda lain (lantai kabin, dinding kaki) menembus badan | persempit benda dalam supaya tidak pernah mencapai lengkung roda |
| Pita cat merah dan gerigi di bingkai jendela dari dalam | kulit luar terlihat dari mata pengemudi | tembakkan sinar dari mata ke tiap muka; yang terlihat dari dalam diberi bahan gelap. Uji sudut muka juga, bukan tengahnya saja |
| Pelek pecah setelah disederhanakan | mesh ganda bertumpuk | salin dari pelek yang utuh |
| Tulisan pelat berbayang kotak | huruf diberi tebal | huruf datar, 0,5 mm di depan pelat |
| Lampu berkedip bintik | dua lapis terlalu rapat | jarak 4-10 mm, atau jauhkan batas dekat kamera (rumus di matematika.md) |
| Bayangan kotak-kotak dari dekat | satu titik peta bayangan beberapa cm | perpendek jarak bayangan |
| Hiasan tipis tampak bergerigi di game | lebarnya di bawah satu piksel | tebalkan atau buang |

Memperbaiki satu bagian sering membuka yang lain (lantai dipersempit, muncul celah di kaki). Karena itu jalankan sapuan penuh setelah **setiap** perbaikan, bukan hanya foto bagian yang diperbaiki.

## Sumbu dan ukuran

- Blender Z ke atas dan bertangan kanan, Unity Y ke atas dan bertangan kiri. Dengan ekspor `axis_forward='-Z', axis_up='Y', bake_space_transform=True`: **Blender (x, y, z) → Unity (-x, z, -y)**. Mobil yang menghadap -Y di Blender menghadap +Z di Unity, dan sisi kanan mobil ada di -X Blender.
- Tulis pemetaan ini di awal skrip. Salah tanda x membuat setir pindah sisi.
- Ukur dari model, jangan menebak: tembakkan sinar untuk mendapat kulit terluar, dan batasi bagian dalam beberapa milimeter di belakangnya.
- Bukaan berbentuk bebas (jendela, kaca depan): ambil lingkar tepinya dari mesh kaca, lalu bangun bingkai mengikuti lingkar itu. Memilih titik satu per satu dengan koordinat gampang salah ambil.
- Muka hasil `DECIMATE` tidak lagi segi empat; jangan mengandalkan urutan titik setelahnya.

- FBX yang diimpor bisa membawa putaran 180° dan sendi yang bergeser bila sumbunya dipanggang. Saat menggerakkan roda, setir, atau wiper, simpan putaran awal anaknya lalu kalikan; jangan menimpanya dengan putaran baru.
- Urutan submesh berbeda antar model orang. Pasang bahan menurut **nama**, bukan urutan. Setelah operasi potong (boolean) periksa slot bahan kosong.
- Mesh tanpa warna titik tampak hitam di shader yang mengalikannya. Isi putih saat ekspor.

## Kaca

- Lensa lampu harus **bening**: bahan tembus dengan alpha sekitar 0,1, pantulan tetap utuh, dan di belakangnya ada rumah lampu gelap, reflektor, serta lensa proyektor. Lensa bening tanpa isi di belakangnya langsung memperlihatkan lubang badan.
- Kaca jendela dilihat dari luar boleh gelap; dari kabin disembunyikan lewat lapisan kamera supaya jalan tetap jelas.

## HUD dari 3D

Tombol, setir, pedal, dan tuas dirender di Blender (latar tembus, cahaya sama untuk semua) menjadi sprite, lalu disusun dengan uGUI. Hasilnya menyatu dengan kabin. Contoh: `acuan/blender/kendaraan/hud_sprites.py`, `hud_post.py`, `acuan/simulator/Presentation/HudKit.cs`. Pastikan area sentuh lebih besar dari gambarnya dan tombol bisa ditahan bersamaan (rem + tuas).

## Lisensi

- Poly Haven CC0. BlendKit "Royalty Free" boleh di dalam game komersial, tetapi berkas aslinya **tidak boleh dibagikan**: jangan masuk repo publik atau diserahkan ke klien.
- Lisensi model tidak mencakup merek dan desain industri. Buang logo dan nama. Bodi mobil nyata yang masih bisa dikenali perlu disebutkan ke pengguna sebelum rilis komersial.
- Catat setiap aset: nama, pembuat, alamat, lisensi, dipakai untuk apa.
