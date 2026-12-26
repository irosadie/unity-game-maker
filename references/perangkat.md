# Emulator dan HP

## Melihat di Mac

Paling cepat untuk pengguna: `Builds/Dev.app/Contents/MacOS/NAMA -screen-width 900 -screen-height 1950 -screen-fullscreen 0`. Tutup dulu jendela ini sebelum membuat ulang `Dev.app`.

**"Emulator Unity" = Device Simulator di Unity Editor.** Waktu pengguna bilang "jalankan di emulator unity", emulator Android yang jalan tanpa jendela dijawab "mana blm ada yang kebuka". Yang diterima: proyek dibuka di Editor, Play Mode, jendela Device Simulator mendatar. Apa pun yang dipakai, pastikan **jendelanya terlihat di depan** sebelum bilang sudah terbuka, dan jangan menjalankan perintah Unity lain di proyek itu selama Editor terbuka.

Editor memakai simpanan yang sama dengan pengguna. Untuk menguji, alihkan ke salinan lalu kembalikan.

## Emulator Android

- Jalankan **berjendela** dengan GPU Mac: `nohup ~/Library/Android/sdk/emulator/emulator -avd NAMA -gpu host -no-boot-anim &`. Tanpa `-gpu host` emulator bisa jatuh ke gambar perangkat lunak dan hanya 2 fps, yang tampak seperti game rusak.
- Bila emulator yang ada sedang dipakai pekerjaan lain, terkunci pola, atau portnya bentrok, buat AVD baru (`avdmanager create avd`) dengan port sendiri (`-port 5560`). Di Mac pengguna sudah ada AVD "Sluncur" yang dibuat untuk ini.
- **Pakai jendela emulator di Mac dan `adb`, bukan panel perangkat T3 Code.** Pengguna memintanya langsung ("buka emulator di mesin mac jangan di t3"). Alat perangkat T3 hanya bila ia meminta di percakapan itu.
- Sebelum mengetuk atau memasang, **lihat layarnya** dan pastikan pengguna tidak sedang bermain: `adb -s ID shell 'timeout 8 getevent'` yang mengeluarkan baris berarti ada sentuhan. Kalau yang tampil bukan game ini, jangan disentuh. Simpanan dan pengaturan pengguna dicadangkan sebelum uji dan dikembalikan sesudahnya.
- Setelah memasang, pastikan versinya benar-benar berganti: `adb -s ID shell dumpsys package PAKET | grep lastUpdateTime`. Pemasangan pernah gagal diam-diam dan versi lama yang terlihat.
- OpenGL ES 3 dijadikan pilihan pertama karena Vulkan pernah berhenti di layar gelap pada emulator. Belum diketahui apakah itu terjadi di HP. Bila tetap berhenti (terlihat pada Android 17, `UnityGfxDeviceW` memakan 100 % CPU), buat APK uji hanya dengan OpenGL ES dan biarkan build toko memilih sendiri.
- Vulkan juga pernah macet bermenit-menit di emulator Android 14 saat membuka tekstur ASTC (NARIK, terlihat di dalam driver). Dengan OpenGL ES game yang sama langsung jalan. Buka APK **tanpa argumen tambahan** sebelum menyerahkannya: uji dengan `-force-gles31` bukan bukti untuk pengguna.
- "Aplikasi tidak merespons" saat pertama dibuka biasanya emulator tanpa `-gpu host`, bukan game-nya.
- `adb` terputus sendiri: `adb start-server`, ulangi, dan pastikan pemasangan mencetak "Success".

### Senyap

Pengguna sering sedang rapat. Semua pemeriksaan tanpa suara dan tanpa jendela yang merebut layar.
- Mac: `tools/unity.sh shot` sudah senyap. Untuk bermain biasa tambahkan `--senyap`.
- Emulator: `adb -s ID shell cmd audio set-volume 3 0`, lalu pastikan `streamVolume:0` pada STREAM_MUSIC di `dumpsys audio`. `cmd media_session volume --set` gagal tanpa pesan. Kembalikan volumenya setelah selesai.
- Tes PlayMode: matikan suara lewat pengaturan game di awal tes, dan pastikan nilainya nol, karena pengaturan tersimpan bisa menyalakannya lagi.

### Mengendalikan dari baris perintah

| Perlu | Cara |
|---|---|
| Ketukan yang andal | `input swipe X Y X Y 150`; `input tap` kadang tidak terbaca |
| Menahan tombol | `input keyevent --duration 1500 KEYCODE_W` |
| Memiringkan | `adb -s ID emu sensor set acceleration 9.0:3.9:0` dan `9.0:-3.9:0` |
| Keyboard Mac bisa ditahan di emulator | `hw.keyboard=yes` di AVD, `QtRawKeyboardInput = on` di `~/.android/advancedFeatures.ini`, lalu nyalakan dingin (`-no-snapshot-load`) |

Build Android pertama memakan 5-6 menit (kompilasi IL2CPP) dan beberapa GB disk; berikutnya jauh lebih cepat. Jalankan di latar belakang dan periksa sisa disk (`df -h`) lebih dulu.

## HP sungguhan

Emulator membuktikan game jalan, bukan bahwa game lancar. Pengguna tidak punya HP Android, jadi tawarkan jalan lain: pinjam sebentar, penguji di uji tertutup Play Store, atau layanan HP jarak jauh. Selama belum ada, tulis jelas di laporan bahwa kelancaran di HP belum terbukti. Bila ada HP:

1. Pengguna menyalakan Opsi Pengembang (ketuk Nomor Build 7 kali) dan USB debugging, mencolok kabel, lalu menyetujui di layar HP. Tanpa kabel: kirim APK lewat Drive atau WhatsApp.
2. `adb devices -l`, lalu `adb -s ID install -r Builds/NAMA.apk`.
3. Ukur saat dimainkan, terutama di bagian terberat:
   - `adb -s ID shell dumpsys gfxinfo PAKET` tidak menghitung bingkai Unity dengan baik. Lebih andal mencatat fps rata-rata dan bingkai terburuk dari dalam game (build uji), lalu baca `adb logcat -s Unity`.
   - Suhu: `adb -s ID shell dumpsys battery | grep temperature` sebelum dan sesudah 15-20 menit.
4. Minta pengguna menilai yang tidak bisa diukur: rasa kontrol, getar, suara, dan apakah jempol menutupi karakter.

60 fps berarti 16,7 milidetik per bingkai, 30 fps berarti 33,3. Bandingkan milidetik, bukan fps: turun dari 60 ke 50 fps hanya 3,3 milidetik, dari 30 ke 25 sudah 6,7. Lihat juga bingkai terburuk (persentil 99), bukan rata-ratanya.

Kalau berat, turunkan berurutan: skala gambar (0,85), MSAA 4x ke 2x, jarak dan tingkat bayangan, kepadatan tumbuhan jauh. Resolusi tekstur dan bentuk karakter diturunkan terakhir karena paling terlihat.

APK uji memakai kunci debug dan nama paket berakhiran `.dev`, jadi terpasang berdampingan dengan versi Play Store. Progresnya terpisah. Layanan yang terikat nama paket (Firebase, masuk akun, iklan) perlu didaftarkan untuk kedua nama. Proyek lama tanpa `.dev`: aplikasi uji harus dihapus dulu dan progresnya hilang, beri tahu pengguna.
