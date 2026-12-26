# Acuan bawaan skill

Kode, skrip, dan PRD yang sudah pernah jalan, disalin dan dibersihkan supaya skill ini tidak bergantung pada folder proyek mana pun. Nama kelas dan shader diberi awalan netral `Acuan`.

**Cara memakai:** cari kebutuhannya di peta kode pada berkas `references/`, buka berkas itu saja, lalu ambil bagian yang cocok ke proyek baru dan ganti `Acuan` dengan nama ruang proyeknya. Jangan membaca satu folder sekaligus (lebih dari 40 ribu baris), jangan menyalin seluruh folder ke dalam game, dan jangan mengubah isi folder ini ketika sedang membuat game.

| Folder | Isi | Petanya |
|---|---|---|
| `meluncur/` | game kasual bergerak maju: gerak, jalur, rintangan, air, tumbuhan, efek, suara, layar, simpanan, tokoh dari rumus | gameplay.md, visual.md |
| `simulator/` | mengemudi serius: mesin, kopling, parkir, lalu lintas, spion, pelatih | kendaraan.md |
| `jalan-raya/` | mengemudi santai: mode mudah, polisi, cuaca, sawah, garasi, misi harian, MVVM + UI Toolkit, online | jalan-raya.md, aturan-dan-layar.md |
| `motor/` | motor di peta bercabang: GPS, order, kejadian acak, bot, simulasi keseimbangan | motor-dan-kota.md |
| `blender/kendaraan/` | menata, menyederhanakan, dan memanggang model mobil, kabin, orang, dan HUD | model3d.md |
| `blender/dunia/` | mobil, bangunan, alam, dan orang; `kit.py` pustakanya, `fetch.py` mengambil dari Poly Haven | visual.md |
| `audio/` | musik dan efek suara dari rumus; mulai dari `make.py` | SKILL.md tahap 5 |
| `prd/` | lima PRD lengkap dan rancangan online | prd.md |

## Yang perlu diketahui

- Tiap folder C# lolos kompilasi sebagai satu kesatuan di Unity 6000.3, dan semua shadernya lolos impor. Itu bukan berarti bisa langsung dimainkan: scene, prefab, model, tekstur, suara, dan huruf tidak ikut.
- Paket di luar kerangka: `motor/Editor/AssetBaker*.cs` memakai glTFast (`com.unity.cloud.gltfast`) dan UnityMeshSimplifier (MIT).
- `meluncur/Gameplay/Resources/AcuanTargetRing.shader` memuat `Assets/Acuan/World/Shaders/AcuanWorld.hlsl` dengan alamat lengkap; sesuaikan setelah dipindah. `Sculpt.cs` juga menulis hasilnya ke `Assets/Acuan/Characters/`.
- Skrip `blender/kendaraan/` membaca folder proyek dari variabel `PROYEK` (bawaannya folder kerja sekarang). Kunci seperti `open_blend("538a771b")` menunjuk model BlenderKit yang tidak ikut; pakai sebagai contoh langkah, bukan untuk dijalankan apa adanya. Skrip `blender/dunia/` menganggap dirinya berada satu tingkat di bawah folder proyek.
- Alamat server, ID aplikasi, dan ID produk di sini contoh. Kunci dan rahasia tidak pernah ada di folder ini, dan jangan ditambahkan.
- Model tokoh asli tidak ikut. Cara membuatnya ditunjukkan `meluncur/Characters/Editor/ContohTokoh.cs`, makhluk bulat sederhana dengan lima tulang; animasinya perlu nama tulang yang diminta `TokohView.Motion.cs`.
- Angka di PRD sebagian sudah dikalahkan revisi. Yang berlaku: keputusan-final.md.

## Memperbarui

Kalau sebuah game baru menghasilkan cara yang lebih baik dan sudah disetujui pengguna, tawarkan mengganti berkas di sini. Bersihkan dulu nama proyek, alamat folder, dan ID-nya, lalu pastikan masih lolos kompilasi. Ganti yang lama, jangan menumpuk dua versi.
