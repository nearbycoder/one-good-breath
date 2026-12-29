#!/bin/bash
# A lit picture of one model in a second or two:  tools/look.sh <name> [yaw,pitch | all] [x,y,z,r]      writes build/shots/m_<name>.png
#   yaw 0 = straight at the front, positive = from its right hand side of the picture.  all = four sides in one picture.  x,y,z,r = close-up of a ball (your own Blood coordinates).  SIZE=900 N=14 (samples)
R="$(cd "$(dirname "$0")/.." && pwd)"; N="${1:?usage: tools/look.sh <name> [yaw,pitch|all] [x,y,z,r]}"; M="$R/unity/Assets/OGB/Resources/Models/$N.bytes"; [ -f "$M" ] || M="$R/build/models/$N.bytes"; [ -f "$M" ] || { echo "no model $N yet"; exit 1; }
"$R/tools/bakeao.sh" --make || exit 1; mkdir -p "$R/build/shots"; O="$R/build/shots/m_$N"; Z=(); [ -n "${3:-}" ] && Z=(-z "$3") && O="${O}_close"
if [ "${2:-}" = all ]; then A=("$O.$$.ppm" "${SIZE:-640}" 2 -n "${N_:-10}" "${Z[@]}" -v 25,12 "$M" -v -40,20 "$M" -v 155,12 "$M" -v 90,45 "$M"); else A=("$O.$$.ppm" "${SIZE:-900}" 1 -n "${N_:-14}" "${Z[@]}" -v "${2:-28,14}" "$M"); fi
"$R/build/bin/look" "${A[@]}" && ffmpeg -v error -y -i "$O.$$.ppm" "$O.png" && echo "$O.png"; rm -f "$O.$$.ppm"
