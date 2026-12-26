#!/bin/bash
# promo.sh CONFIG.json OUTPUT.mp4
# Builds a promo video from a CaptureTool recording (--fps 60 --jpg --audio --no-hud). Example config:
# {
#   "frames": "/path/RECORDING", "log": "/path/RECORDING/log.txt",
#   "segments": [[1,9],[28,37],[47.5,58]],          recording seconds, 2-4 clips
#   "title": "TITLE", "tagline": "One sentence", "cta": "Call to action", "titleSeconds": 3,
#   "font": "/path/Font.ttf", "fontName": "PostScriptName",
#   "combo": "COMBO", "counter": "COINS", "counterEvent": "coin"
# }
# Numbers come from the log lines "EV seconds combo N" and "EV seconds coin". Paths must be absolute.
set -eo pipefail
[ $# -eq 2 ] || { sed -n 2,12p "$0"; exit 1; }
HERE="$(cd "$(dirname "$0")" && pwd)"
FF="$(command -v ffmpeg || true)"; [ -n "$FF" ] || FF="$HOME/Library/Android/sdk/platform-tools/ffmpeg"
[ -x "$FF" ] || { echo "ffmpeg not found"; exit 1; }
T="$(mktemp -d)"; trap 'rm -rf "${T:?}"' EXIT
swiftc -O "$HERE/promo.swift" -o "$T/promo" 2>"$T/err" || { cat "$T/err"; exit 1; }
read -r SIZE FPS < <("$T/promo" "$1" --info) || { "$T/promo" "$1" --info; exit 1; }
FR="$(plutil -extract frames raw -o - "$1")"; LOG="$(plutil -extract log raw -o - "$1")"
SOUND=()
if [ -f "$FR/audio.f32" ]; then
  RATE="$(awk 'match($0,/audio rate=[0-9]+/){print substr($0,RSTART+11,RLENGTH-11); exit}' "$LOG")"
  "$FF" -y -v error -f f32le -ar "${RATE:-48000}" -ac 2 -i "$FR/audio.f32" -filter_complex "$("$T/promo" "$1" --audio-filter)" -map "[au]" "$T/sound.wav"
  SOUND=(-i "$T/sound.wav" -c:a aac -b:a 192k -shortest)
else echo "Warning: audio.f32 is missing, the video has no sound"; fi
"$T/promo" "$1" | "$FF" -y -v error -f rawvideo -pix_fmt bgra -s "$SIZE" -r "$FPS" -i - ${SOUND[@]+"${SOUND[@]}"} -vf format=yuv420p -c:v libx264 -preset medium -crf 19 -movflags +faststart "$2"
ls -lh "$2" | awk '{print "Done:", $5, $NF}'
