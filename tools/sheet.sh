#!/bin/bash
# Contact sheet of a group (or of names):  tools/sheet.sh <group> [yaw,pitch]      writes build/shots/sheet_<group>.png      SIZE=360 COLS=5
R="$(cd "$(dirname "$0")/.." && pwd)"; G="${1:?usage: tools/sheet.sh <group> [yaw,pitch]}"; T="$R/unity/Assets/OGB/Resources/Models"; mkdir -p "$R/build/shots"; "$R/tools/bakeao.sh" --make || exit 1
L=$(tr '\n' ' ' < "$R/models/$G.blood" | grep -oE 'const ALL[^=]*=[^]]*\]' | head -1 | sed 's/^[^=]*=//' | grep -oE '"[a-z0-9_]+"' | tr -d '"'); F=(); for n in $L; do if [ -f "$T/$n.bytes" ]; then F+=("$T/$n.bytes"); else echo "missing: $n"; fi; done; [ ${#F[@]} -gt 0 ] || { echo "nothing built in $G yet"; exit 1; }
O="$R/build/shots/sheet_$G"; "$R/build/bin/look" "$O.$$.ppm" "${SIZE:-380}" "${COLS:-5}" -n "${N_:-10}" -v "${2:-28,14}" "${F[@]}" && ffmpeg -v error -y -i "$O.$$.ppm" "$O.png" && echo "$O.png (${#F[@]} models)"; rm -f "$O.$$.ppm"
