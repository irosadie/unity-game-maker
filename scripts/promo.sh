#!/bin/bash
# promo.sh KONFIGURASI.json HASIL.mp4
# Menyusun video promo dari rekaman CaptureTool (--fps 60 --jpg --audio --no-hud). Contoh konfigurasi:
# {
#   "frames": "/alamat/REKAM", "log": "/alamat/REKAM/log.txt",
#   "segments": [[1,9],[28,37],[47.5,58]],          detik rekaman, 2-4 potongan
#   "title": "JUDUL", "tagline": "Satu kalimat", "cta": "Ajakan", "titleSeconds": 3,
#   "font": "/alamat/Huruf.ttf", "fontName": "NamaPostScript",
#   "combo": "COMBO", "counter": "KOIN", "counterEvent": "coin"
# }
# Angka diambil dari baris log "EV detik combo N" dan "EV detik coin". Alamat harus lengkap.
set -eo pipefail
[ $# -eq 2 ] || { sed -n 2,12p "$0"; exit 1; }
HERE="$(cd "$(dirname "$0")" && pwd)"
FF="$(command -v ffmpeg || true)"; [ -n "$FF" ] || FF="$HOME/Library/Android/sdk/platform-tools/ffmpeg"
[ -x "$FF" ] || { echo "ffmpeg tidak ditemukan"; exit 1; }
T="$(mktemp -d)"; trap 'rm -rf "${T:?}"' EXIT
swiftc -O "$HERE/promo.swift" -o "$T/promo" 2>"$T/err" || { cat "$T/err"; exit 1; }
read -r SIZE FPS < <("$T/promo" "$1" --info) || { "$T/promo" "$1" --info; exit 1; }
FR="$(plutil -extract frames raw -o - "$1")"; LOG="$(plutil -extract log raw -o - "$1")"
SUARA=()
if [ -f "$FR/audio.f32" ]; then
  RATE="$(awk 'match($0,/audio rate=[0-9]+/){print substr($0,RSTART+11,RLENGTH-11); exit}' "$LOG")"
  "$FF" -y -v error -f f32le -ar "${RATE:-48000}" -ac 2 -i "$FR/audio.f32" -filter_complex "$("$T/promo" "$1" --audio-filter)" -map "[au]" "$T/suara.wav"
  SUARA=(-i "$T/suara.wav" -c:a aac -b:a 192k -shortest)
else echo "Peringatan: audio.f32 tidak ada, video tanpa suara"; fi
"$T/promo" "$1" | "$FF" -y -v error -f rawvideo -pix_fmt bgra -s "$SIZE" -r "$FPS" -i - ${SUARA[@]+"${SUARA[@]}"} -vf format=yuv420p -c:v libx264 -preset medium -crf 19 -movflags +faststart "$2"
ls -lh "$2" | awk '{print "Jadi:", $5, $NF}'
