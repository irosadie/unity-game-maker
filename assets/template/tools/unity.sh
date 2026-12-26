#!/bin/bash
# tools/unity.sh setup | test [EditMode|PlayMode] | mac | mac-release | android | aab | method NAME | shot DIR [recorder arguments]
set -o pipefail
P="$(cd "$(dirname "$0")/.." && pwd)"
V=$(sed -n 's/m_EditorVersion: //p' "$P/ProjectSettings/ProjectVersion.txt")
U="/Applications/Unity/Hub/Editor/$V/Unity.app/Contents/MacOS/Unity"
N="__NS__.EditorTools"
L="$P/Logs/$1.log"; mkdir -p "$P/Logs"
APP="$P/Builds/Dev.app/Contents/MacOS"

show_errors() { grep -E "error CS|Shader error|GAME |Exception:|Scripts have compiler|Aborting batch|No valid Unity Editor license" "$L" | sort -u | head -40; }
# A project can only be open in one Unity; opening it twice fails with a confusing message.
only_unity() { if pgrep -f -- "Unity.*-projectPath $P( |$)" >/dev/null; then echo "Another Unity is still using this project, wait for it to finish."; exit 3; fi; }
run() { only_unity; "$U" -batchmode -projectPath "$P" "$@" -logFile "$L"; r=$?; show_errors; exit $r; }

case "$1" in
  setup)     run -quit -executeMethod $N.ProjectSetup.Run;;
  method)    run -quit -executeMethod "$2";;
  mac)       if pgrep -f "$APP" >/dev/null; then echo "The Mac game is still open; close it first so overwriting does not break it."; exit 3; fi
             run -buildTarget StandaloneOSX -executeMethod $N.Builder.MacDev;;
  mac-release) run -buildTarget StandaloneOSX -executeMethod $N.Builder.Mac;;
  android)   run -buildTarget Android -executeMethod $N.Builder.Android;;
  aab)       run -buildTarget Android -executeMethod $N.Builder.Aab;;
  test)      only_unity; rm -f "$P/Logs/test.xml"; "$U" -batchmode -projectPath "$P" -runTests -testPlatform "${2:-EditMode}" -testResults "$P/Logs/test.xml" -logFile "$L"; r=$?; show_errors
             python3 - "$P/Logs/test.xml" <<'PY'
import os,sys,xml.etree.ElementTree as E
if not os.path.exists(sys.argv[1]): sys.exit("TESTS DID NOT RUN: no results, usually because the code failed to compile. See Logs/test.log")
r=E.parse(sys.argv[1]).getroot(); print("TESTS:",r.get("passed"),"passed,",r.get("failed"),"failed")
for c in r.iter("test-case"):
    if c.get("result")=="Failed": print("FAILED",c.get("fullname"),(c.findtext("failure/message") or "").strip()[:400])
PY
             exit $r;;
  shot)      shift; mkdir -p "$1"; D="$(cd "$1" && pwd)"; shift # the Mac app needs an absolute path
             B=$(ls "$APP" 2>/dev/null | head -1); [ -n "$B" ] || { echo "No Mac build yet: run tools/unity.sh mac"; exit 1; }
             # One log per folder, so several captures may run at once (3-4 at most).
             "$APP/$B" -screen-width "${WIDTH:-__WIDTH__}" -screen-height "${HEIGHT:-__HEIGHT__}" -screen-fullscreen 0 -logFile "$D/log.txt" --capture "$D" "$@" >/dev/null 2>&1
             grep -E "^CAPTURE|^EV |^[A-Za-z]*Exception|Shader error" "$D/log.txt" | head -40;;
  *)         sed -n 2p "$0"; exit 1;;
esac
