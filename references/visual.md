# Visual

Isi: [Urutan kerja](#urutan-kerja) · [Aset CC0](#aset-cc0) · [Tumbuhan dan hamparan](#tumbuhan-dan-hamparan) · [Air](#air) · [Air terjun](#air-terjun) · [Lensa basah](#lensa-basah) · [Warna](#warna-dan-kontras) · [Dunia realistis](#dunia-realistis) · [Anggaran](#anggaran) · [Peta kode](#peta-kode-acuan)

## Urutan kerja

Pilih suasana (waktu, cuaca, warna langit), lalu kerjakan: langit dan kabut, air atau tanah, tepi jalur, tumbuhan, landmark, baru detail. Kabut menyembunyikan ujung dunia dan membuat jauh-dekat terasa. Langit, laut, dan kabut memakai fungsi warna cakrawala yang sama supaya tidak ada garis sambungan.

Karakter boleh bergaya kartun halus; batu, kayu, tanah, dan air dibuat realistis. Campuran itu yang disetujui untuk Sluncur. Bila game-nya diminta realistis (Antar Ompreng), orangnya juga harus realistis: lihat [Dunia realistis](#dunia-realistis).

## Aset CC0

1. Cari dan pastikan lisensinya di halaman aset itu sendiri. Yang pernah dipakai: [Poly Haven](https://polyhaven.com) (semua CC0) dan satu balon udara dari mint.gg (CC0). Marketplace seperti CGTrader dan TurboSquid memakai lisensi sendiri atau "editorial"; jangan dipakai tanpa membaca syaratnya dan izin pengguna.
2. Poly Haven punya API publik: `https://api.polyhaven.com/assets?type=models` untuk daftar, `https://api.polyhaven.com/files/NAMA` untuk alamat berkas. Ambil glTF dan tekstur 1K (warna dan normal OpenGL).
3. Sederhanakan dengan Blender tanpa jendela (`/Applications/Blender.app/Contents/MacOS/Blender --background --factory-startup --disable-autoexec --python skrip.py -- masuk keluar`): gabungkan titik kembar, sesuaikan ukuran dengan kotak tabrakan, kurangi segitiga, ekspor OBJ (`up_axis='Y'`, `forward_axis='NEGATIVE_Z'`). Patokan: rintangan dekat 2.400-3.600 segitiga, hiasan tepi 600-900 dengan versi jauh 160-260.
4. Hasil scan biasanya terlalu gelap dan kecokelatan di samping warna game. Beri pengaturan terang, netralkan warna, lumut, dan garis basah di shader (`World/Shaders/Scan.shader`).
5. Catat nama, sumber, dan lisensi di `SUMBER.md` di folder aset.

**Aset bernuansa Indonesia:** [Asia 3D Assets](https://github.com/PandhuWibowo/asia-3d-assets) (glTF, CC BY 4.0, wajib kredit) berisi motor bebek dan maxi, angkot, bus, pikap, MPV, becak, pengendara, penumpang, warung, ruko, rumah kampung, joglo, masjid, SPBU, minimarket, sawah. Dipakai di NARIK; unduh dari alamat itu (sekitar 500 MB), katalog dan jumlah segitiganya di `acuan/motor/ASET.md`, cara menyiapkannya di `acuan/motor/tools/siapkan_aset.py`. Repo itu baru (Desember 2026) dan dibuat satu orang, jadi asal-usulnya belum teruji: simpan salinan dan sebutkan ini sebelum rilis.

- Baca lewat paket `com.unity.cloud.gltfast`, lalu panggang jadi mesh dan prefab sendiri. Lihat jumlah segitiga per tingkat: MPV 200 ribu / 70 ribu / 24 ribu, bebek 72 / 25 / 9 ribu. Kendaraan pemain tingkat 1, lalu lintas tingkat 2.
- Sederhanakan **per bagian** dan bandingkan luas permukaannya sebelum dan sesudah; di bawah 92 % ulangi dengan tepi dipertahankan. Rok, kerudung, dan ikat pinggang pernah hilang tanpa pesan.
- Setelah memanggang, bandingkan daftar bagian dengan aslinya. Bagian tembus pandang gampang terbuang: visor helm pernah hilang begitu.
- Ganti warna yang mengingatkan ke merek (jaket hijau ojek online).

Untuk benda yang dilihat dari dekat (mobil, kabin, senjata) dan untuk memeriksa lubang serta serpihan, baca [model3d.md](model3d.md).

Tidak ada aset CC0 yang cocok? Buat dengan kode, tetapi beri lekuk, ketebalan, variasi warna, dan ukuran wajar. Potret dari dekat sebelum dianggap selesai.

## Tumbuhan dan hamparan

- Gambar dengan `Graphics.RenderMeshInstanced`, dua sampai tiga tingkat detail, dan jarak tampil terbatas. Dunia Sluncur memuat 25-77 ribu tumbuhan dengan cara ini.
- Hamparan (contoh: `Core/LotusPlan.cs`): tebar dari yang besar ke yang kecil, tolak yang menyentuh jalur, makin ke tepi makin jarang supaya tidak tampak seperti lingkaran potongan. Tata letaknya di Core supaya jalur bebasnya bisa dites.
- Hiasan yang bisa dilindas menyibak dan tenggelam lewat shader (posisi pemain dikirim sebagai nilai global), tanpa tabrakan.
- Pohon mulai beberapa meter dari tepi air supaya tidak menutupi kamera.

## Air

Buram, bukan tembus pandang, supaya murah di HP; kedalaman dibaca dari peta yang dibuat per level. Lapisannya: gradasi dalam-dangkal, tiga lapis riak, pantulan langit dan tepi hutan, kilau matahari, buih di tepi dan arus deras.

Geseran tekstur arus harus **sama di semua titik**. `waktu * laju` dengan laju yang berbeda per titik tampak bagus di detik pertama, lalu berubah jadi garis-garis setelah beberapa menit. Simpan panjang arus sebagai waktu tempuh di uv, lalu geser seragam.

## Air terjun

Butuh lima putaran sampai diterima. Yang akhirnya berhasil:
1. Bibir digeser tidak rata ke hulu (teluk sampai sekitar 16 m di sungai lebar) dan mesh airnya rapat di situ (97 kolom per potongan).
2. Batu diletakkan di bibir, di bawah bibir, dan di kolam bawah, dengan tata letak deterministik.
3. Air dihitung mengelilingi batu itu: garis arus menyimpang, buih di depan dan belakang batu, tirai menipis di bawah batu sampai dindingnya terlihat, dan menebal di celah.
4. Uap dan cipratan kecil di titik jatuh. Gumpalan kabut besar terpotong lurus oleh permukaan air, jadi pakai yang kecil.

Semua itu hanya tampilan; fisika dan titik jatuh pemain tidak berubah.

## Lensa basah

Aturan kapan dan berapa banyak ada di keputusan-final.md. Teknisnya: ambil `_CameraOpaqueTexture`, biaskan lewat bentuk tetes yang tidak beraturan, kabut sebagai gambar yang diburamkan (bukan warna putih), jejak yang meluncur turun. Nyalakan salinan layar kamera hanya selama efeknya aktif karena mahal di HP. Hormati opsi "Kurangi gerakan".

## Warna dan kontras

Pengolahan akhir yang disetujui (sudah dipasang `ProjectSetup` di kerangka): ACES, kontras +22, kejenuhan +22, pencahayaan +0,28, bloom 0,3-0,5, vinyet 0,2. Nilai itu disetel untuk cahaya Sluncur; ukur lagi di game baru. Untuk dunia realistis angkanya jauh lebih tenang, lihat [Dunia realistis](#dunia-realistis).

`swift ~/.claude/skills/unity-game-maker/scripts/kontras.swift foto.png` memberi angka. Hasil yang disetujui pengguna:

| Ukuran | Patokan |
|---|---|
| Rentang gelap-terang p5-p95 seluruh gambar | 140-180 |
| Hitam total / putih total | 0 % / paling banyak 1 % |
| Terang tengah bagian air yang gelap | 62 ke atas (di bawah 57 terasa terlalu gelap) |
| Kejenuhan hijau daun dari dekat | sekitar 85 %, bukan 99 % |

Kalau gambar terasa kurang, biasanya satu warna yang salah (air terlalu gelap, hijau menyala), bukan kontras seluruh layar. Menaikkan kontras global membuat air jadi hitam dan jalur sulit dilihat. Setelah mengubah, ukur lagi di foto yang sama: perubahan kecil di shader bisa nyaris tak terlihat karena pengolahan akhir (peredaman 18 % pernah hanya menghasilkan 3 %).

## Dunia realistis

Dari Antar Ompreng: desa, sawah, pasar, jalan, kendaraan, dan orang. Semuanya dari skrip di `acuan/blender/dunia/`, jadi bisa dibuat ulang; yang diperbaiki skripnya, bukan FBX-nya.

- **Kendaraan dan bangunan**: Blender tanpa jendela dengan pustaka kecil sendiri (`kit.py`: loft, tabung, bubut, potong). Tekstur, langit, dan sebagian tumbuhan dari Poly Haven (`fetch.py`).
- **Orang**: Microsoft Rocketbox (lisensi MIT; teks lisensinya ikut dikirim). Badan dan gerakannya terpisah, tulang dicocokkan lewat nama, sehingga satu gerakan dipakai semua orang (`people.py`, `acuan/jalan-raya/Editor/CharacterBuilder.cs`).
- **Dunia ditaruh kode di sepanjang jalan** (`acuan/jalan-raya/Gameplay/World/`): lahan dibagi menjadi sawah, kampung, kebun, pasar. Suasana berganti tiap 200-300 m supaya tidak monoton.
- **Pengolahan akhir**: ACES, pencahayaan +0,42, kontras +7, kejenuhan -4, bloom 0,28 (ambang 1,15), vinyet 0,16. Kontras dan kejenuhan +22 milik Sluncur membuat dunia nyata tampak seperti plastik.
- **Mobile URP**: skala gambar 0,9, MSAA 4x, HDR, bayangan 75 m dengan dua tingkat 2048, tanpa salinan kedalaman dan layar. Bayangan sudut (SSAO) tidak dipakai: terlalu kuat tampak seperti jelaga di badan mobil. Bila memanggang bayangan sudut ke warna titik, jepit paling gelap 0,22.
- **Pengaturan impor menurut nama berkas** (`acuan/jalan-raya/Editor/ArtImporter.cs`): ASTC 6x6, normal 5x5, tekstur ubin 1024 di HP, daun dan rambut `mipMapsPreserveCoverage` dengan ambang 0,4 supaya tidak menipis di kejauhan.
- **Cuaca dan basah** lewat nilai shader global. Mengubah bahan satu per satu lambat dan meninggalkan sisa di Editor.
- Setiap orang di mobil lain, warga, dan plang menambah kesan hidup lebih banyak daripada menambah segitiga.

Ukuran akhir: karakter 64 MB, kendaraan 46, tekstur 45, alam 7,4; APK sekitar 116 MB. Di emulator 25-38 fps dan sekitar 419 MB memori. **Belum pernah diukur di HP.**

## Anggaran

Sekitar 125-175 draw call dan 200-480 ribu segitiga di layar. Bayangan 130 m dengan dua tingkat, MSAA 4x. Ruang Kemudi memakai 60 m dan MSAA 2x karena kabinnya dilihat dari dekat; cara menghitung kehalusan bayangan ada di matematika.md. APK Sluncur 52 MB. Periksa angka dengan pencatat seperti `WorldStats` di `World/WorldFactory.cs`.

## Peta kode acuan

Di `acuan/meluncur/`:

| Kebutuhan | Berkas |
|---|---|
| Suasana dan warna per dunia | `World/WorldLook.cs` |
| Langit, kabut, cahaya bersama | `World/Shaders/AcuanWorld.hlsl`, `Sky.shader` |
| Air, air terjun, arus mengelilingi batu | `World/Shaders/Water.shader`, `World/GroundBuilder.cs`, `World/Effects.cs`, `World/FallStream.cs` |
| Tumbuhan berjumlah besar | `World/Vegetation.cs`, `World/Flora.cs` |
| Aset scan | `World/Shaders/Scan.shader`, `World/Editor/ScanBaker.cs`, `World/Resources/World/Scan/SUMBER.md` |
| Teratai dan hamparan | `World/Editor/LotusBaker.cs`, `World/Shaders/Lotus.shader`, `Core/LotusPlan.cs`, `Gameplay/LotusGarden.cs` |
| Portal dan bola kabel | `Gameplay/Resources/AcuanPortal.shader`, `Gameplay/CourseView.PowerLine.cs` |
| Lensa basah | `Feedback/Vfx/LensWater.cs`, `Feedback/Resources/Feedback/Shaders/FxLensWater.shader` |
