#!/bin/bash
# tools/unity.sh setup | test [EditMode|PlayMode] | mac | mac-rilis | android | aab | method NAMA | shot DIR [argumen perekam]
set -o pipefail
P="$(cd "$(dirname "$0")/.." && pwd)"
V=$(sed -n 's/m_EditorVersion: //p' "$P/ProjectSettings/ProjectVersion.txt")
U="/Applications/Unity/Hub/Editor/$V/Unity.app/Contents/MacOS/Unity"
N="__NS__.EditorTools"
L="$P/Logs/$1.log"; mkdir -p "$P/Logs"
APP="$P/Builds/Dev.app/Contents/MacOS"

saring() { grep -E "error CS|Shader error|GAME |Exception:|Scripts have compiler|Aborting batch|No valid Unity Editor license" "$L" | sort -u | head -40; }
# Satu proyek hanya boleh dibuka satu Unity; dua sekaligus gagal dengan pesan yang membingungkan.
sendiri() { if pgrep -f -- "Unity.*-projectPath $P( |$)" >/dev/null; then echo "Unity lain masih memakai proyek ini, tunggu selesai."; exit 3; fi; }
jalankan() { sendiri; "$U" -batchmode -projectPath "$P" "$@" -logFile "$L"; r=$?; saring; exit $r; }

case "$1" in
  setup)     jalankan -quit -executeMethod $N.ProjectSetup.Run;;
  method)    jalankan -quit -executeMethod "$2";;
  mac)       if pgrep -f "$APP" >/dev/null; then echo "Game Mac masih terbuka; tutup dulu supaya tidak rusak saat ditimpa."; exit 3; fi
             jalankan -buildTarget StandaloneOSX -executeMethod $N.Builder.MacDev;;
  mac-rilis) jalankan -buildTarget StandaloneOSX -executeMethod $N.Builder.Mac;;
  android)   jalankan -buildTarget Android -executeMethod $N.Builder.Android;;
  aab)       jalankan -buildTarget Android -executeMethod $N.Builder.Aab;;
  test)      sendiri; rm -f "$P/Logs/test.xml"; "$U" -batchmode -projectPath "$P" -runTests -testPlatform "${2:-EditMode}" -testResults "$P/Logs/test.xml" -logFile "$L"; r=$?; saring
             python3 - "$P/Logs/test.xml" <<'PY'
import os,sys,xml.etree.ElementTree as E
if not os.path.exists(sys.argv[1]): sys.exit("TES TIDAK JALAN: tidak ada hasil, biasanya kode gagal dikompilasi. Lihat Logs/test.log")
r=E.parse(sys.argv[1]).getroot(); print("TES:",r.get("passed"),"lulus,",r.get("failed"),"gagal")
for c in r.iter("test-case"):
    if c.get("result")=="Failed": print("GAGAL",c.get("fullname"),(c.findtext("failure/message") or "").strip()[:400])
PY
             exit $r;;
  shot)      shift; mkdir -p "$1"; D="$(cd "$1" && pwd)"; shift # aplikasi Mac butuh alamat lengkap
             B=$(ls "$APP" 2>/dev/null | head -1); [ -n "$B" ] || { echo "Belum ada build Mac: jalankan tools/unity.sh mac"; exit 1; }
             # Log per folder, jadi beberapa tangkapan boleh berjalan bersamaan (maksimal 3-4).
             "$APP/$B" -screen-width "${LEBAR:-__LEBAR__}" -screen-height "${TINGGI:-__TINGGI__}" -screen-fullscreen 0 -logFile "$D/log.txt" --capture "$D" "$@" >/dev/null 2>&1
             grep -E "^CAPTURE|^EV |^[A-Za-z]*Exception|Shader error" "$D/log.txt" | head -40;;
  *)         sed -n 2p "$0"; exit 1;;
esac
