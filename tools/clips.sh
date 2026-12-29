#!/usr/bin/env bash
# Films the real game for the site, the trailer and press/loop.mp4 (dev build, 30 pictures a second whatever the machine manages).
#   tools/clips.sh             all groups          tools/clips.sh verb hero      only those: hero verb places trailer finale
# Writes build/clips/*.mp4 at 1920x1080, then run site/build_media.sh. One group is one run of the game, so a group can be done again by itself.
set -uo pipefail
R=$(cd "$(dirname "$0")/.." && pwd); T=${TIER:-3}; O=$R/build/clips; mkdir -p "$O"; [ $# -gt 0 ] || set -- hero verb places trailer wall finale
P="new; seed 7; ui off; tier $T"; X=0
for g in "$@"; do
  S=$R/build/shots/clips-$g; mkdir -p "$S"
  case $g in
    hero) C="$P; all; make 30; lit .55; place Bench; kind Bauble; shape Free; skin Plain; colour Amber; breath; wait 4; skin Murrine; rec hero; wait .4; breath; wait 1.4; breath; wait 1.6; cut";;
    verb) C="$P; all; make 6; lit .3; place Bench; kind Bauble; shape Free; skin Plain; colour Ruby; breath; wait 5; rec verb-1; until 1; speed 1; wait .4; cut; release; wait 3; kind Bottle; skin Cane; colour Sea; breath; wait 3; rec verb-2; hold; wait 1.6; turn .8; wait 2; turn -.6; wait 1; turn 0; cut; release; wait 3; skin Leaf; colour Amber; breath; wait 2; until .55; speed 1; rec verb-3; hold; wait .1; breath; wait 2.4; cut";;
    places) C="$P; all; people; make 90"; i=1; for p in Bench Square Harbour Observatory Crater; do C+="; place $p; lit .9; look Away; wait 5; film place-$i 6"; i=$((i+1)); done;;
    trailer) C="new; seed 7; tier $T; ui off; wait 4; rec 01; wait .6; breath; wait 2; cut; all; shape Free; skin Cane; colour Amber; make 14; breath; wait 2; rec 02; breath; wait 2; cut; people; make 40; lit .9; place Square; kind Bell; skin Plain; colour Ruby; breath; wait 4; rec 04; breath; wait 3; cut; make 40; lit .9; place Harbour; kind Float; skin Thread; colour Sea; breath; wait 4; rec 05; breath; wait 3; cut; lit .9; place Observatory; kind Dome; skin Murrine; colour Cobalt; breath; wait 4; rec 06; breath; wait 3; cut; lit .9; place Crater; kind Moon; skin Plain; colour Moon; breath; wait 4; rec 07; hold; wait 4; cut; release";;
    wall) C="new; seed 7; tier $T; make 3; give 900; look Wall; wait 2; rec 03; wait .7; buy furnace; wait .8; buy gather; wait .8; buy furnace; wait .7; buy coal; wait 1.2; cut";;
    finale) C="$P; all; people; make 90; lit 1; place Crater; wait 3; finale; wait 2; rec finale; hold; wait 14; cut";;
    *) echo "no group $g"; exit 2;;
  esac
  LIMIT=${LIMIT:-900} SHOTS=$S bash "$R/tools/play.sh" "$C; state; quit" -film 30 > "$R/build/logs/clips-$g.txt" 2>&1 || { X=1; tail -4 "$R/build/logs/clips-$g.txt"; }
  for d in "$S"/*/; do n=$(basename "$d"); [ -f "$d/00000.jpg" ] || continue; nice -n 19 ffmpeg -v error -y -framerate 30 -i "$d/%05d.jpg" -c:v libx264 -preset veryfast -crf 14 -pix_fmt yuv420p "$O/$n.mp4" </dev/null && echo "$O/$n.mp4 $(ls "$d" | wc -l) pictures"; rm -rf "$d"; done
done; exit $X
