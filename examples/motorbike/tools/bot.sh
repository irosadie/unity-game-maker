#!/bin/zsh
# Automated test in the Mac build: tools/bot.sh <output folder> <max seconds> [bot arguments...]
# Example: tools/bot.sh /tmp/test 60 -scale 3 -big FlatTire -kit
D="$1"; T="$2"; shift 2; mkdir -p "$D"; rm -f "$D"/*.png(N) "$D"/log.txt(N)
"$(dirname "$0")/../Example/Builds/Mac/EXAMPLE.app/Contents/MacOS/EXAMPLE" -screen-width 1280 -screen-height 590 -screen-fullscreen 0 -bot -shots "$D" -logFile "$D/player.txt" "$@" & P=$!
for i in {1..$T}; do sleep 1; kill -0 $P 2>/dev/null || break; done; kill -9 $P 2>/dev/null; cut -c1-300 "$D/log.txt" 2>/dev/null | tail -${LINES_MAX:-40}
