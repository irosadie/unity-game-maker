#!/bin/zsh
# Uji otomatis di build Mac: tools/bot.sh <folder hasil> <detik maks> [argumen bot...]
# Contoh: tools/bot.sh /tmp/uji 60 -scale 3 -big BanBocor -kit
D="$1"; T="$2"; shift 2; mkdir -p "$D"; rm -f "$D"/*.png(N) "$D"/log.txt(N)
"$(dirname "$0")/../Acuan/Builds/Mac/ACUAN.app/Contents/MacOS/ACUAN" -screen-width 1280 -screen-height 590 -screen-fullscreen 0 -bot -shots "$D" -logFile "$D/player.txt" "$@" & P=$!
for i in {1..$T}; do sleep 1; kill -0 $P 2>/dev/null || break; done; kill -9 $P 2>/dev/null; cut -c1-300 "$D/log.txt" 2>/dev/null | tail -${LINES_MAX:-40}
