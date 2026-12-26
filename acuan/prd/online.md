# Rancangan fitur online

Versi umum dari yang pernah dibuat dan berjalan. Kodenya: `../jalan-raya/Domain/Online/`, `../jalan-raya/Data/Online/`, `../jalan-raya/Platform/`. Alamat server dan ID di sana contoh, bukan sungguhan.

**Aturan dasar:** semua fitur inti jalan tanpa internet dan tanpa login. Tanpa berkas konfigurasi, build tetap jadi dan tombol online hilang.

| Fitur | Di game | Di server |
|---|---|---|
| Sesi pemain | otomatis, juga untuk tamu | pemain online, riwayat sesi |
| Pengumuman | menu Kabar | tulis dan kirim pengumuman |
| Login (opsional) | dari halaman Peringkat | akun |
| Peringkat per level | halaman Peringkat | papan waktu, bisa menghapus yang curang |
| Hapus akun | wajib ada bila ada login | hapus data akun |

## Susunan

- Layar hanya mengenal `IOnlineService`. Ada versi kosong untuk tanpa konfigurasi dan versi sungguhan.
- `IHttpTransport` dan `IOnlineIdentity` dipisah supaya alurnya bisa dites tanpa jaringan.
- Setiap permintaan membawa bukti bahwa pengirimnya aplikasi asli (App Check / Play Integrity) dan kunci instalasi acak.

## Yang mudah terlewat

- Aplikasi pengembangan dan rilis memakai ID berbeda, dan **keduanya** didaftarkan di server.
- Emulator tidak lolos Play Integrity: pakai penyedia debug hanya di build pengembangan, dan daftarkan tokennya. Token berganti setelah pasang ulang.
- Sidik jari (SHA) yang didaftarkan ada tiga: kunci debug, kunci rilis, dan **Play App Signing** setelah unggahan pertama. Yang terakhir terlupa = login gagal hanya di aplikasi dari Play Store.
- Daftar level ada di game dan di server; level baru ditambahkan di keduanya.
- Waktu dikirim HP pemain, jadi server hanya bisa menolak yang mustahil untuk panjang rutenya. Sediakan cara menghapus yang curang.
- Berkas konfigurasi, kunci, dan `.env` tidak masuk git dan tidak disalin ke proyek lain.

## Data yang dikirim

Tulis daftarnya sebelum rilis dan samakan dengan kebijakan privasi serta formulir keamanan data: untuk semua pemain (ID instalasi acak, waktu buka-tutup, versi, status jaringan, alamat push bila diizinkan), untuk yang login (nama, email, foto), dan yang terlihat pemain lain (hanya nama yang diketik sendiri).
