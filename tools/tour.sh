#!/usr/bin/env bash
# Pictures of every place and room from the dev build, then one sheet to look at.   tools/tour.sh [bench|places|rooms|finale]   W H TIER as in play.sh
set -uo pipefail
R=$(cd "$(dirname "$0")/.." && pwd); P=${1:-bench}; S=$R/build/shots/$P${TAG:-}; mkdir -p "$S"; rm -f "$S"/*.png; T=${TIER:-3}
case $P in
  bench) C="new; seed 7; ${PRE:-real 0}; tier $T; wait 2; shot 1-title; until 0.35; real .3; shot 2-blow; speed 1; release; wait 3; breath; wait 1; shot 3-made; make 12; give 500; look Wall; wait 1.5; shot 4-wall; look Shelf; wait 1.5; shot 5-shelf; look Door; wait 1.5; shot 6-door";;
  places) C="new; seed 7; ${PRE:-real 0}; tier $T; all; people; make 80; lit 0.9"; i=1; for p in Bench Square Harbour Observatory Crater; do C+="; place $p; wait 2.5; shot $i-$p; look Window; wait 1.5; shot $i-$p-window; look Work"; i=$((i+1)); done;;
  dark) C="new; seed 7; ${PRE:-real 0}; tier $T; all; people; make 80; lit 0"; i=1; for p in Square Harbour Observatory Crater; do C+="; place $p; wait 2.5; shot $i-$p"; i=$((i+1)); done;;
  finale) C="new; seed 7; ${PRE:-real 0}; tier $T; all; people; make 80; lit 1; place Crater; finale; wait 3; shot 1; hold; wait 10; shot 2; wait 20; shot 3; letgo; wait 6; shot 4; wait 12; shot 5; wait 12; shot 6; wait 12; shot 7";;
esac
SHOTS=$S LIMIT=${LIMIT:-150} bash "$R/tools/play.sh" "$C; perf; quit"; magick montage "$S"/*.png -resize 960x -tile 2x -geometry +6+6 -background '#222' -quality 88 "$S/sheet.jpg" && echo "$S/sheet.jpg"
