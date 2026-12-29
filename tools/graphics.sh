#!/usr/bin/env bash
# The proof for docs/GRAPHICS.md: the same frozen moment with one technique on and off, side by side. Needs the dev build.
#   tools/graphics.sh          all twelve          tools/graphics.sh 7 8      only those          TIER=3
set -euo pipefail
R=$(cd "$(dirname "$0")/.." && pwd); T=${TIER:-3}; S=$R/build/shots/tech; mkdir -p "$S" "$R/docs/graphics"; [ $# -gt 0 ] || set -- 1 2 3 4 5 6 7 8 9 10 11 12
# where each one shows best: the commands that lead there
where() { case $1 in
  1|2|3|4|5) echo "place Bench; look Away; wait 3";; 6|8|9|11|12) echo "place Bench; look Work; until 0.7";; 7) echo "place Harbour; look Work; wait 3";; 10) echo "place Harbour; look Away; wait 3";; *) echo "place Square; look Away; wait 3";; esac; }
A=("all"); C="new; seed 7; tier $T; all; shape Free; skin Plain; colour Amber; people; make 60; lit 0.9; ui off"
for n in "$@"; do C+="; speed 1; release; tech all on; $(where $n); real 1; speed 0; real 0.3; shot t$n-on; tech $n off; real 0.4; shot t$n-off; tech $n on"; done
W=1600 H=900 SHOTS=$S LIMIT=${LIMIT:-280} bash "$R/tools/play.sh" "$C; quit"
for n in "$@"; do ffmpeg -v error -y -i "$S/t$n-off.png" -i "$S/t$n-on.png" -filter_complex "[0]crop=iw/2:ih:0:0[a];[1]crop=iw/2:ih:iw/2:0[b];[a][b]hstack,drawbox=x=iw/2-1:y=0:w=2:h=ih:color=white@0.8:t=fill" -q:v 3 "$R/docs/graphics/$(printf %02d $n)-split.jpg"
  for k in on off; do ffmpeg -v error -y -i "$S/t$n-$k.png" -vf scale=1280:-1 -q:v 4 "$R/docs/graphics/$(printf %02d $n)-$k.jpg"; done; done
