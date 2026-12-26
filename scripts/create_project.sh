#!/bin/bash
# create_project.sh FOLDER Namespace "Game Title" com.example.game [portrait|landscape]
# Copies the Unity skeleton into a new folder. Never overwrites an existing project.
set -e
[ $# -eq 4 ] || [ $# -eq 5 ] || { sed -n 2,3p "$0"; exit 1; }
D="$1"; NS="$2"; TITLE="$3"; ID="$4"; ORIENTATION="${5:-portrait}"; T="$(cd "$(dirname "$0")/../assets/template" && pwd)"
[[ "$NS" =~ ^[A-Z][A-Za-z0-9]*$ ]] || { echo "Namespace must start with a capital letter and contain no spaces (example: Glider)"; exit 1; }
[[ "$ID" =~ ^[a-z][a-z0-9_]*(\.[a-z][a-z0-9_]*)+$ ]] || { echo "The application ID must look like com.name.game"; exit 1; }
[[ "$TITLE" =~ [\"\\/\&\|] ]] && { echo "The title must not contain quotes, slashes, & or |"; exit 1; }
case "$ORIENTATION" in portrait) WIDTH=540; HEIGHT=1170;; landscape) WIDTH=1170; HEIGHT=540;; *) echo "Screen orientation: portrait or landscape"; exit 1;; esac
[ -e "$D/Assets" ] && { echo "$D already contains a Unity project, cancelled."; exit 1; }
V=$(ls /Applications/Unity/Hub/Editor 2>/dev/null | grep -E '^6000\.3\.' | sort -V | tail -1)
[ -n "$V" ] || V=$(ls /Applications/Unity/Hub/Editor 2>/dev/null | grep -E '^6000\.' | sort -V | tail -1)
[ -n "$V" ] || { echo "Unity 6 is not installed in /Applications/Unity/Hub/Editor"; exit 1; }
mkdir -p "$D/ProjectSettings"; cp -R "$T/" "$D/"; mv "$D/gitignore.txt" "$D/.gitignore"
printf 'm_EditorVersion: %s\n' "$V" > "$D/ProjectSettings/ProjectVersion.txt"
export LC_ALL=C
find "$D/Assets" "$D/tools" -type f \( -name '*.cs' -o -name '*.asmdef' -o -name '*.sh' \) -exec sed -i '' -e "s|__NS__|$NS|g" -e "s|__TITLE__|$TITLE|g" -e "s|__ID__|$ID|g" -e "s|__WIDTH__|$WIDTH|g" -e "s|__HEIGHT__|$HEIGHT|g" {} +
chmod +x "$D/tools/unity.sh"
echo "Ready: $D (Unity $V, $ORIENTATION)"
[[ "$V" == 6000.3.* ]] || echo "Note: the skeleton is tested on 6000.3; adjust the URP package version in Packages/manifest.json if it fails."
echo "Next: cd \"$D\" && tools/unity.sh setup && tools/unity.sh test && tools/unity.sh mac && tools/unity.sh shot Captures/first --times 1,4,8"
