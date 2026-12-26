#!/bin/bash
# cek_apk.sh BERKAS.apk   Pemeriksaan sebelum unggah: tanda tangan, versi, 64-bit, halaman 16 KB, dan ikon.
A="$1"; [ -f "$A" ] || { sed -n 2p "$0"; exit 1; }
E=$(ls -d /Applications/Unity/Hub/Editor/6000.*/PlaybackEngines/AndroidPlayer 2>/dev/null | sort -V | tail -1)
B=$(ls -d ~/Library/Android/sdk/build-tools/* "$E"/SDK/build-tools/* 2>/dev/null | awk -F/ '{print $NF" "$0}' | sort -V | tail -1 | cut -d' ' -f2-)
[ -x "$B/aapt2" ] || { echo "build-tools Android tidak ditemukan"; exit 1; }
[ -d "$E/OpenJDK" ] && export JAVA_HOME="$E/OpenJDK"
echo "Ukuran: $(du -h "$A" | cut -f1)"
"$B/aapt2" dump badging "$A" | grep -E "^package|targetSdk|minSdk|^sdkVersion|native-code|uses-permission|debuggable" | cut -c1-160
"$B/aapt2" dump badging "$A" | grep -q debuggable && echo "MASALAH: build pengembangan (debuggable)"
C=$("$B/apksigner" verify --print-certs "$A" 2>&1 | grep -m1 "DN:"); echo "Tanda tangan: ${C#*DN: }"
echo "$C" | grep -q "Android Debug" && echo "MASALAH: kunci debug, ditolak Play Store (boleh untuk uji di HP)"
"$B/zipalign" -c -P 16 4 "$A" >/dev/null 2>&1 && echo "zipalign 16 KB: ok" || echo "MASALAH: zipalign 16 KB"
T=$(mktemp -d); unzip -o -q "$A" 'lib/*' -d "$T" </dev/null 2>/dev/null
python3 -I - "$T" <<'PY'
import glob,struct,sys
bad=[]; files=glob.glob(sys.argv[1]+'/lib/*/*.so')
for f in files:
    d=open(f,'rb').read(1<<16)
    if d[4]!=2: bad.append(f.split('/')[-1]+' (32-bit)'); continue
    off=struct.unpack_from('<Q',d,32)[0]; size,num=struct.unpack_from('<HH',d,54)
    if min(struct.unpack_from('<Q',d,off+i*size+48)[0] for i in range(num) if struct.unpack_from('<I',d,off+i*size)[0]==1)<16384: bad.append(f.split('/')[-1])
print('Pustaka 16 KB: ok (%d berkas)'%len(files) if files and not bad else 'MASALAH: pustaka belum 16 KB: '+', '.join(bad))
PY
I=$("$B/aapt2" dump resources "$A" 2>/dev/null | awk '/^ *resource /{on=($3=="mipmap/ic_launcher_foreground"); if($3=="mipmap/app_icon"&&!f) on=1; if($3=="mipmap/ic_launcher_foreground") f=1} on{for(i=1;i<=NF;i++) if($i ~ /^res\/.*\.png$/) p=$i} END{print p}')
# unzip -p: nama berkas di res/ hanya beda huruf besar-kecil, jadi tidak aman diekstrak ke disk Mac
[ -n "$I" ] && unzip -p "$A" "$I" </dev/null > "${A%.apk}-ikon.png" && echo "Ikon disalin ke ${A%.apk}-ikon.png: LIHAT, pastikan bukan logo kubus Unity" || echo "MASALAH: ikon tidak ditemukan, periksa sendiri"
rm -r "${T:?}"
