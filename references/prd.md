# Menulis PRD

Tujuannya satu dokumen yang bisa langsung dikerjakan. Bahasa Indonesia, tabel untuk angka, kalimat untuk alasan. Contoh lengkap: `~/game-sluncur/PRD.md` (588 baris) untuk game kasual, `~/license-simulator/docs/PRD.md` untuk simulator, `~/mbg2/PRD.md` untuk mengemudi di jalan, `~/ojek-simulator/docs/PRD.md` untuk sesi berdurasi tetap, kejadian acak, dan ekonomi 30 hari, dan `~/mbg2/PRD_FITUR_STANDAR.md` untuk daftar fitur wajar (akun, pencapaian, pengaturan, suara, privasi). Ingat, sebagian angka di sana sudah dikalahkan revisi; yang berlaku adalah keputusan-final.md.

## Membaca referensi

1. Buka setiap gambar. Catat per gambar: momen apa, dan **mengapa** momen itu memuaskan (kecepatan terlihat dari buih, skala dunia yang megah, badan yang miring di tikungan, jeda tenang).
2. Kenali asalnya. Screenshot iklan sering tidak sama dengan game aslinya; tulis itu sebagai catatan.
3. Buat tabel "yang membuatnya memuaskan" -> "bentuknya di game kita", lalu tabel "yang sengaja dibuat berbeda". Karakter, nama, logo, dan aset referensi tidak ditiru.
4. Cari game sejenis di web bila membantu, dan cantumkan sumbernya.

## Kerangka

1. **Ringkasan**: satu kalimat inti, tiga pilar. Usulan yang melanggar pilar ditolak.
2. **Referensi dan pembeda**
3. **Target pemain** dan situasi bermain (satu tangan, sering tanpa suara, sinyal buruk, jadi wajib bisa offline). Bila anak-anak termasuk sasaran, aturan iklan dan data anak ikut berlaku; putuskan di sini
4. **Tujuan dan bukan tujuan** versi 1.0
5. **Alur permainan**: lingkaran detik, level, dan sesi. Bila pengguna menyebut lama bermain, tulis aturan yang **menjaminnya** (kapan berhenti menawarkan, batas keras, rute terjauh) dan buktikan dengan simulasi kecil sebelum membuat game (motor-dan-kota.md)
6. **Kontrol**: satu aturan yang berlaku di mana-mana, dengan kriteria penerimaan
7. **Model gerak**: semua parameter dengan nilai awal, termasuk kamera. Untuk pilihan berisiko dan persediaan di jalan, tulis nilai harapan dan jumlah minimalnya. Turunkan dari rasa yang diinginkan (tinggi lompat, waktu ke puncak, jarak rem) memakai matematika.md, lalu tulis angka turunannya juga supaya yang mustahil langsung kelihatan. Untuk simulator, tambahkan tabel **uji kelulusan fisika** dengan rentang angka seperti di kendaraan.md
8. **Level dan misi**: jenis, struktur, penilaian
9. **Karakter**: sifat, daftar animasi, tampak belakang
10. **Rasa memuaskan** (tabel di bawah)
11. **Dunia dan arah visual**
12. **Progres dan ekonomi**
13. **Monetisasi**: iklan berhadiah atas pilihan pemain, paket kostum yang isinya terlihat. Tanpa loot box berbayar, hitung mundur palsu, tombol tutup yang disamarkan, atau iklan di sesi pertama
14. **Alur layar**, 60 detik pertama, aksesibilitas
15. **Kebutuhan fungsional**: P0 / P1 / P2, tiap baris bisa diuji
16. **Kebutuhan teknis**: anggaran kinerja dan kepatuhan toko (cek aturan terbaru di web, jangan dari ingatan)
17. **Kalau dua aturan bertemu**: tabel semua pertemuan yang mungkin, tiap baris jadi tes (aturan-dan-layar.md). Wajib begitu ada lebih dari tiga aturan yang bisa aktif bersamaan
18. **Metrik**
19. **Keputusan final**: diisi dari revisi pengguna, dan bagian ini menang atas bagian lain
20. **Keputusan terbuka**
21. **Tahapan, urutan pemangkasan, risiko**

## Tabel rasa memuaskan

Isi untuk setiap kejadian penting; sebuah kejadian belum selesai sebelum barisnya lengkap.

| Kejadian | Visual | Suara | Getar |
|---|---|---|---|
| Melaju kencang | buih memanjang, garis angin, sudut pandang melebar | desir naik mengikuti laju | - |
| Lepas landas | tirai air pecah jadi butiran | air hilang, tersisa angin | ringan |
| Boost / portal | sudut pandang melebar, kamera bergetar tipis, jejak cahaya | dorongan rendah | sedang |
| Ambil koin | koin terbang ke pemain | satu tangga nada naik per koin (pentatonik) | sangat ringan |
| Mendarat mulus | sayap buih simetris, riak | akor harmonis | lembut |
| Jatuh keras | mahkota air, tetes di lensa | "byur" | tegas |
| Terbentur | bintang berputar, benjol | "tuk" lucu | tegas |
| Selesai | gerak melambat, konfeti atau kelopak | melodi penutup | dua ketuk |

## Anggaran kinerja awal

60 fps di HP kelas menengah dan minimal 30 fps stabil di HP RAM 4 GB; unduhan di bawah 150 MB; mulai bermain dalam 5 detik. Sluncur akhirnya memakai sekitar 125-175 draw call dan 200-480 ribu segitiga. Angka itu lancar 60 fps di emulator dengan GPU Mac, tetapi **belum pernah diukur di HP sungguhan**, jadi jangan dijadikan bukti aman.
