#!/bin/bash
# tools/unity.sh setup | test [EditMode|PlayMode] | mac | mac-release | android | aab | method NAME | shot DIR [recorder arguments]
#                compare DIR EFFECT [recorder arguments] | measure [SECONDS] [recorder arguments]
#                cost [SECONDS] [recorder arguments]   draw calls, triangles, memory and frame time without culling, detail levels, pools, baked light
#                audit [SCENE]     check the graphics maths, read only; the report is Audit/REPORT.md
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
             grep -E "^CAPTURE|^FPS|^LOAD|^EV |^[A-Za-z]*Exception|Shader error" "$D/log.txt" | head -40;;
  compare)   # before/after proof of one technique, by number or name: DIR/on, DIR/off and DIR/compare (off | on | difference)
             [ $# -ge 3 ] || { echo "compare DIR EFFECT [recorder arguments]"; exit 1; }
             D="$2"; E="$3"; shift 3; "$0" shot "$D/on" "$@" & "$0" shot "$D/off" --off "$E" "$@" & wait
             swift "$P/tools/compare.swift" "$D/off" "$D/on" "$D/compare";;
  measure)   # real frame times on this Mac, one tier after another so they do not slow each other down
             S="${2:-8}"; shift; [ $# -gt 0 ] && shift
             export WIDTH="${WIDTH:-$((__WIDTH__ * 2))}" HEIGHT="${HEIGHT:-$((__HEIGHT__ * 2))}" # the size of a phone screen; a small window hides the cost
             for q in low medium high xhigh; do "$0" shot "$P/Logs/measure-$q" --quality $q --measure "$S" "$@" | grep -v "CAPTURE DONE"; done;;
  cost)      # what each saving is worth: everything on, then without one of them. One after another, or they slow each other down
             S="${2:-5}"; shift; [ $# -gt 0 ] && shift
             export WIDTH="${WIDTH:-$((__WIDTH__ * 2))}" HEIGHT="${HEIGHT:-$((__HEIGHT__ * 2))}"
             for e in none FrustumCulling LevelOfDetail ObjectPooling LightBaking; do
               O=(); [ $e = none ] || O=(--off $e); "$0" shot "$P/Logs/cost-$e" "${O[@]}" --measure "$S" "$@" >/dev/null
             done
             python3 - "$P/Logs" <<'PY'
import re,sys
rows=[("everything on","none"),("23 FrustumCulling off","FrustumCulling"),("24 LevelOfDetail off","LevelOfDetail"),("25 ObjectPooling off","ObjectPooling"),("10 LightBaking off","LightBaking")]
keys=["draws","batches","setpass","triangles","shadowcasters","memory/frame","made-while-playing"]
print("| | "+" | ".join(keys)+" | average ms | slowest 1 % ms |"); print("|---"*(len(keys)+3)+"|")
for title,e in rows:
    t=open(f"{sys.argv[1]}/cost-{e}/log.txt",errors="ignore").read(); load=re.search(r"^LOAD (.*)$",t,re.M); fps=re.search(r"^FPS .*?\(([\d.]+) ms\) slowest-1%=([\d.]+)",t,re.M)
    if not load or not fps: print(f"| {title} | NOT MEASURED, see Logs/cost-{e}/log.txt |"); continue
    d=dict(x.split("=") for x in load[1].split()); print(f"| {title} | "+" | ".join(d.get(k,"?") for k in keys)+f" | {fps[1]} | {fps[2]} |")
PY
             ;;
  audit)     # the running game first (needs a Mac build), then the editor measures and writes the report
             only_unity; SCENE="$2"; RUNS="$P/Logs/audit"; mkdir -p "$RUNS"
             fingerprint() { (cd "$P" && find Assets ProjectSettings Packages -type f ! -name .DS_Store -print0 | sort -z | xargs -0 shasum); }
             BEFORE=$(fingerprint); B=$(ls "$APP" 2>/dev/null | head -1)
             if [ -z "$B" ]; then RUNS=""; echo "No Mac build: frame time, frame rate independence and the other live checks stay UNVERIFIED (tools/unity.sh mac first)."; else
               [ -z "$(find "$P/Assets" -type f -newer "$P/Logs/mac.log" -print -quit)" ] || echo "NOTE: the Mac build is older than the project, so the live checks describe the old version."
               play() { "$APP/$B" -screen-width "$3" -screen-height "$4" -screen-fullscreen 0 -logFile "$RUNS/$1.txt" --audit "$2" ${SCENE:+--scene "$SCENE"} >/dev/null 2>&1; }
               play 30 30 480 270 & play 120 120 480 270 & wait; play live live $((__WIDTH__ * 2)) $((__HEIGHT__ * 2)) # alone, or the other runs would slow it down
             fi
             AUDIT_SCENE="$SCENE" AUDIT_RUNS="$RUNS" "$U" -batchmode -quit -projectPath "$P" -buildTarget StandaloneOSX -executeMethod $N.MathAudit.Run -logFile "$L"; r=$?; show_errors
             AFTER=$(fingerprint); [ "$BEFORE" = "$AFTER" ] && echo "READ ONLY: Assets, ProjectSettings and Packages are unchanged." || { echo "WARNING: these files changed during the audit:"; diff <(echo "$BEFORE") <(echo "$AFTER") | sed -n 's/^[<>] [0-9a-f]*  /  /p' | sort -u; r=4; }
             exit $r;;
  *)         sed -n 2,5p "$0"; exit 1;;
esac
