# Git, rilis, dan promosi

## Git

Commit dan push hanya bila diminta. Periksa dulu isi yang akan masuk: `Library/`, `Builds/`, `Captures/`, APK, AAB, dan keystore tidak boleh ikut (sudah ada di `.gitignore`). Bila proyek belum punya repo dan pengguna meminta push, buat repo **private** dengan nama folder proyek (`gh repo create NAMA --private --source=. --remote=origin --push`), lalu sebutkan nama dan sifat private-nya.

## "Udah siap upload?"

Jangan langsung mengiyakan. Jalankan `scripts/cek_apk.sh Builds/NAMA.apk`, buka gambar ikon yang dihasilkannya, lalu jawab apa yang sudah aman dan apa yang menghalangi. Di Sluncur, game-nya sudah bagus tetapi ikonnya masih logo Unity dan kuncinya masih debug.

| Syarat | Cara memenuhi |
|---|---|
| Ikon sendiri | `Assets/Game/Icon.png` 1024x1024, lalu `tools/unity.sh setup`. Itu ikon biasa; Android 8+ mengecilkannya di dalam bingkai, jadi untuk rilis buat juga ikon adaptif (gambar depan dan latar terpisah) dan lihat hasilnya di layar utama |
| Nama paket final | tidak bisa diganti setelah unggahan pertama; pastikan ke pengguna. Lihat "Nama paket" |
| Tidak meniru merek atau lembaga | lihat "Nama dan lambang sungguhan" |
| Lisensi yang wajib ikut | teks MIT, OFL, Apache, dan sejenisnya ada di dalam aplikasi atau halaman kredit. CC BY butuh tiga hal: nama pembuat, tautan ke karya dan lisensinya, dan keterangan "diubah". Cara NARIK: layar Kredit berisi ringkasan, tombol "Teks lisensi" membaca `Resources/lisensi.txt`. Cocokkan dengan `docs/LISENSI.md` tiap menambah aset |
| AAB dengan kunci sendiri | lihat "Kunci" |
| Target API, 64-bit, halaman 16 KB | diperiksa `cek_apk.sh`. Aturan Google berubah tiap tahun, jadi cek halaman resminya |
| Nomor versi naik tiap unggahan | `GAME_VERSION_CODE=2 tools/unity.sh aab` |
| Tidak ada iklan atau toko palsu | hanya dikompilasi di build pengembangan |
| Izin data sesuai kenyataan | jangan menanyakan izin untuk data yang tidak pernah dikirim |
| Kelengkapan toko | kebijakan privasi, formulir keamanan data, rating usia, target usia, deskripsi, ikon 512, gambar sampul 1024x500, screenshot |
| Sudah dicoba di HP | perangkat.md |

Akun Play Console **pribadi** yang dibuat setelah 13 November 2023 wajib uji tertutup dengan minimal 12 penguji selama 14 hari berturut-turut ([aturan Google](https://support.google.com/googleplay/android-developer/answer/14151465)). Tanyakan jenis akunnya sejak awal karena ini menambah sekitar dua sampai tiga minggu.

### Kunci

Kunci hilang berarti repot memperbarui aplikasi, jadi pengguna yang memegang dan mencadangkannya (berkas dan kata sandinya) di luar Mac ini. Kata sandi tidak pernah masuk git, chat, atau log. Ada dua cara:

**Otomatis** (dipakai di Antar Ompreng karena pengguna tidak mau mengetik kata sandi tiap build). Folder `keystore/` di proyek, sudah diabaikan git oleh kerangka, berisi berkas kunci dan `release.properties` (`storeFile`, `storePassword`, `keyAlias`, `keyPassword`). `tools/unity.sh aab` membacanya sendiri. Kunci foldernya (`chmod 700 keystore; chmod 600 keystore/*`), jangan pernah menampilkan isinya, dan ingatkan bahwa menyalin atau mengirim folder proyek ikut membawa kuncinya.

**Lewat variabel**, bila pengguna mau berkasnya di luar proyek. Minta kata sandi lewat kolom rahasia bila alatnya tersedia (`request_secret` dengan `delivery: "file"` di T3 Code), jangan lewat chat, dan jangan menuliskannya langsung di perintah:
```
export GAME_KEYSTORE=~/kunci/NAMA.keystore GAME_KEY_ALIAS=utama
export GAME_KEYSTORE_PASS="$(cat BERKAS_RAHASIA)"; export GAME_KEY_PASS="$GAME_KEYSTORE_PASS"
KT="$(ls -d /Applications/Unity/Hub/Editor/6000.*/PlaybackEngines/AndroidPlayer/OpenJDK/bin/keytool | tail -1)"
[ -e "$GAME_KEYSTORE" ] || "$KT" -genkeypair -keystore "$GAME_KEYSTORE" -storetype PKCS12 -alias "$GAME_KEY_ALIAS" \
  -keyalg RSA -keysize 2048 -validity 10000 -storepass:env GAME_KEYSTORE_PASS -dname "CN=NAMA STUDIO"
GAME_VERSION_CODE=1 tools/unity.sh aab
```
Kunci dibuat sekali saja; jangan pernah menimpa yang sudah ada. Berkas rahasia sekali pakai hanya terbaca di satu perintah, jadi jalankan semuanya dalam satu panggilan. `-validity 10000` berlaku sampai sekitar 2054. `aab` menolak berjalan bila ikon atau kunci belum ada.

### Nama paket

Usulkan 2-3 nama dan jelaskan: tidak bisa diganti, tampil di alamat Play Store, dan pengaruhnya ke peringkat pencarian kecil (judul dan deskripsi jauh lebih berpengaruh). Pilihan Antar Ompreng: domain milik pengguna dibalik + kata Inggris yang dicari orang, tanpa nama yang mungkin berubah.

### Nama dan lambang sungguhan

Truk Antar Ompreng semula memakai lambang lembaga pemerintah asli. Risikonya tinggi: Play Store menolak aplikasi yang terkesan resmi atau meniru ([peniruan identitas](https://support.google.com/googleplay/android-developer/answer/9888374)). Yang dipakai akhirnya: singkatan parodi dengan kepanjangan sendiri dan lambang buatan sendiri, tidak muncul di nama aplikasi, ikon, atau judul toko, dan deskripsi menyebut cerita fiksi yang tidak terkait lembaga mana pun. Berlaku juga untuk merek mobil, toko, dan seragam. Periksa tekstur di dalam build, bukan hanya layar yang terlihat.

### Pembukaan, ukuran, dan iklan

- Unity 6 Personal boleh mematikan layar pembuka Unity. Bawaannya hanya gambar diam; logo bergerak butuh layar pembuka sendiri.
- Layar unduh aset tidak diperlukan selama ukuran unduhan di bawah batas Play (200 MB untuk modul dasar; cek angka terbarunya). Di atas itu pakai paket aset yang ikut terpasang.
- Iklan hanya berhadiah dan atas pilihan pemain; tombolnya muncul bila iklannya **sudah termuat**. Pastikan status akun iklan pengguna aktif sebelum mengerjakan pemasangannya, dan jangan menyarankan akun kedua untuk mengakali penolakan.

iOS butuh Xcode dan akun Apple Developer; belum pernah dikerjakan dengan alur ini.

## Video promo

Yang disetujui: dunia tercantik, 9:16, sekitar 27 detik, 60 fps, dengan suara game dan angka combo yang memantul.

1. **Pilih tempat.** Potret beberapa level, sandingkan, pilih yang paling indah dan ramai kejadian.
2. **Rekam** dari game asli dengan autopilot dan waktu tetap, sehingga mulus walau komputernya lambat. Untuk 1080x1920:
   ```
   mkdir -p "$PWD/Captures/promo"; R="$PWD/Captures/promo"          # alamat lengkap, dan setelah tools/unity.sh mac-rilis
   Builds/NamaRuang.app/Contents/MacOS/* -screen-width 1080 -screen-height 1920 -screen-fullscreen 0 -logFile "$R/log.txt" \
     --capture "$R" --level w2_01 --from 400 --fps 60 --seconds 60 --no-hud --jpg --audio
   ```
   60 detik memakan sekitar 2 GB. Baris `EV detik kejadian` di log menunjukkan momen terbaik.
3. **Potong** 2-4 bagian yang combonya naik, sekitar 8-10 detik tiap bagian. Bingkai pertama harus sudah seru.
4. **Susun**: `scripts/promo.sh konfigurasi.json hasil.mp4` (peralihan, suara, combo, jumlah koin, kartu judul). Contoh konfigurasi ada di awal skrip. Kerangka baru hanya mencatat `boost`; tambahkan baris `EV detik combo N` dan `EV detik coin` di `CaptureTool` begitu fiturnya ada. Untuk mencoba susunan, pakai potongan 2-3 detik dulu supaya cepat.
5. **Periksa** beberapa bingkai hasil akhir dan pastikan suaranya ada.

Pakai build rilis (`tools/unity.sh mac-rilis`) karena build pengembangan menampilkan tulisan "Development Build".

Angka di layar harus berasal dari log permainan, bukan karangan. Semua musik, suara, dan aset di video harus bebas dipakai untuk promosi.
