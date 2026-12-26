#!/bin/bash
# buat_proyek.sh FOLDER NamaRuang "Judul Game" com.contoh.game [tegak|mendatar]
# Menyalin kerangka Unity ke folder baru. Tidak pernah menimpa proyek yang sudah ada.
set -e
[ $# -eq 4 ] || [ $# -eq 5 ] || { sed -n 2,3p "$0"; exit 1; }
D="$1"; NS="$2"; TITLE="$3"; ID="$4"; ARAH="${5:-tegak}"; T="$(cd "$(dirname "$0")/../assets/template" && pwd)"
[[ "$NS" =~ ^[A-Z][A-Za-z0-9]*$ ]] || { echo "NamaRuang harus huruf besar di awal, tanpa spasi (contoh: Sluncur)"; exit 1; }
[[ "$ID" =~ ^[a-z][a-z0-9_]*(\.[a-z][a-z0-9_]*)+$ ]] || { echo "ID aplikasi harus seperti com.nama.game"; exit 1; }
[[ "$TITLE" =~ [\"\\/\&\|] ]] && { echo "Judul tidak boleh memuat tanda kutip, garis miring, & atau |"; exit 1; }
case "$ARAH" in tegak) LEBAR=540; TINGGI=1170;; mendatar) LEBAR=1170; TINGGI=540;; *) echo "Arah layar: tegak atau mendatar"; exit 1;; esac
[ -e "$D/Assets" ] && { echo "$D sudah berisi proyek Unity, dibatalkan."; exit 1; }
V=$(ls /Applications/Unity/Hub/Editor 2>/dev/null | grep -E '^6000\.3\.' | sort -V | tail -1)
[ -n "$V" ] || V=$(ls /Applications/Unity/Hub/Editor 2>/dev/null | grep -E '^6000\.' | sort -V | tail -1)
[ -n "$V" ] || { echo "Unity 6 belum terpasang di /Applications/Unity/Hub/Editor"; exit 1; }
mkdir -p "$D/ProjectSettings"; cp -R "$T/" "$D/"; mv "$D/gitignore.txt" "$D/.gitignore"
printf 'm_EditorVersion: %s\n' "$V" > "$D/ProjectSettings/ProjectVersion.txt"
export LC_ALL=C
find "$D/Assets" "$D/tools" -type f \( -name '*.cs' -o -name '*.asmdef' -o -name '*.sh' \) -exec sed -i '' -e "s|__NS__|$NS|g" -e "s|__TITLE__|$TITLE|g" -e "s|__ID__|$ID|g" -e "s|__LEBAR__|$LEBAR|g" -e "s|__TINGGI__|$TINGGI|g" {} +
chmod +x "$D/tools/unity.sh"
echo "Siap: $D (Unity $V, layar $ARAH)"
[[ "$V" == 6000.3.* ]] || echo "Catatan: kerangka diuji di 6000.3; sesuaikan versi paket URP di Packages/manifest.json bila gagal."
echo "Lanjut: cd \"$D\" && tools/unity.sh setup && tools/unity.sh test && tools/unity.sh mac && tools/unity.sh shot Captures/awal --times 1,4,8"
