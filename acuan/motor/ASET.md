# Katalog aset 3D

Diunduh 26 Desember 2026 ke `ArtSource/` (±530 MB). Sudah diimpor dan dipakai di proyek Unity. Hasil olahannya dibuat ulang lewat `Acuan.EditorTools.AssetBaker.BakeAll`.
Format GLB/glTF, jadi Unity butuh paket `com.unity.cloud.gltfast`.


## Sudah diunduh

| Sumber | Isi | Lisensi |
|---|---|---|
| [Asia 3D Assets](https://github.com/PandhuWibowo/asia-3d-assets) | 3 motor, angkot, bus, pikap, MPV, becak, rider ojol (rigged), helm, tas antar, penumpang, warung, ruko, rumah, joglo, masjid, SPBU, minimarket, pos ronda, pohon, sawah | CC BY 4.0, wajib kredit |
| [Poly Haven](https://polyhaven.com) | Properti jalan (tiang listrik, lampu, barrier, kursi plastik, jerigen, ban), tekstur aspal/beton/genteng/seng/tanah, 4 langit HDRI | CC0 |

## Pemakaian di Android

Target PRD untuk HP kelas rendah: 150 ribu segitiga di layar.

| Aset | LOD0 | LOD1 | LOD2 | Pakai untuk |
|---|---|---|---|---|
| Motor bebek | 71.810 | 25.042 | 8.556 | Pemain LOD1, lalu lintas LOD2 |
| Maxi scooter | ±100.000 | ±35.000 | ±12.000 | Pemain LOD1, garasi LOD0 |
| MPV | 199.882 | 69.565 | 23.840 | Hanya LOD2 |
| Angkot | 32.460 | 14.002 | 3.168 | LOD1 dekat, LOD2 jauh |
| Bus | ±50.000 | ±29.000 | ±4.100 | LOD2 |
| Rider ojol | 30.032 | - | - | Pemain. Penumpang perlu disederhanakan |
| Bangunan | 400 sampai 40.000 | ada | ada | Aman |

**Hindari atau sederhanakan:** `modular_electricity_poles` (200 ribu, ambil per bagian), `modular_chainlink_fence` (89 ribu),
`fire_hydrant` (86 ribu), `potted_plant_02` (70 ribu), `concrete_road_barrier` (61 ribu, pakai versi `_02`).
Dua pohon Poly Haven (2 sampai 4 juta segitiga) sudah dihapus.

## Yang harus dikerjakan sebelum dipakai

Nomor 1 dan 2 selesai. Nomor 3 perlu dicek lagi sebelum rilis toko.

1. Ganti warna jaket, helm, dan tas. Aslinya hijau, padahal PRD menghindari warna merek ojol.
2. Cek ukuran tekstur di dalam GLB, kompres ASTC.
3. Periksa bentuk MPV dan maxi scooter. Tidak berlogo, tapi jangan sampai terlalu mirip produk asli.
4. Simpan salinan aset. Repo Asia 3D Assets baru dibuat 25 Desember 2026 oleh satu orang, jadi asal-usulnya belum teruji.

## Yang masih kurang

| Kebutuhan | Kandidat | Catatan |
|---|---|---|
| Mobil penumpang biasa untuk lalu lintas | [Generic passenger car pack](https://sketchfab.com/3d-models/none-20f9af9b8a404d5cb022ac6fe87f21f5), CC BY, ±69 ribu | Unduh manual, butuh login Sketchfab |
| Warung pecel lele | [Warung Pecel Lele](https://sketchfab.com/3d-models/none-4cec6999c88e4977b3d95965283ff3b4), CC BY, ±50 ribu | Unduh manual |
| Gerobak | [Gerobak Lumpia](https://sketchfab.com/3d-models/none-bca4551289cb456dbf2de4ed91e4acfc), CC BY, ±11 ribu | Unduh manual |
| Suara mesin, hujan, klakson | Tidak perlu aset | Dibuat lewat kode di `Sfx.cs` |
| Jalan, bukit, hujan badai | Tidak perlu aset | Dibuat di Unity dari spline dan shader |

## Berbayar, belum disarankan

| Aset | Harga | Alasan |
|---|---|---|
| [India City Kit](https://assetstore-fallback.unity.com/packages/3d/environments/urban/india-city-kit-modular-street-environment-people-motorbikes-389988) | $79,99 | 1,9 GB, nuansa India, halaman mencantumkan "Created with AI" |
| [TFS Traffic Cars Pack #01](https://assetstore.unity.com/packages/3d/vehicles/tfs-traffic-cars-pack-01-290136) | $8,50 | Kata kuncinya "lowpoly", tidak cocok gaya realistis |
| [Motorbikes Pack](https://assetstore.unity.com/packages/3d/vehicles/land/motorbikes-pack-87150) | $40 | Low-poly, terakhir diperbarui 2017 |
