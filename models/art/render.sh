#!/bin/bash
# Renders keyart.blood into the pictures compose.sh wants.  render.sh <bloodshot checkout> <out dir> [wide tall icon fg mask]
# OIDN_DIR = folder with libOpenImageDenoise.so.2 (Unity: Editor/Data/Tools). Keep the checkout and the out dir off slow disks. The wide one takes about 5 minutes on a small laptop chip.
# Never let transparent_shadows on for the nested glass shells: it hangs the graphics card.
set -eu; D="$(cd "$(dirname "$0")" && pwd)"; B="$(cd "$1" && pwd)"; mkdir -p "$2"; O="$(cd "$2" && pwd)"; shift 2; [ $# -gt 0 ] || set -- wide tall icon fg mask
# The tall view shows two strips of sky above the ends of the arch (wall_mesh leaves them open): they were painted out by hand in the shipped picture.
cp "$D/keyart.blood" "$B/src/examples/flagship/keyart.blood"; cd "$B"; ./scripts/bloodshot build keyart; gcc -O2 "$D/denoise.c" -o "$O/denoise" -ldl
SET="photons=2 cone=6.4 moony=4.2 moonr=7 moonx=8.6 lamps=2 roof=2.6 ironglow=1.6 furnace=0.7 fr=40 fg=22 fb=13 cobalt=1.6 ruby=1.6 key=16 crack=1.0 sky=0.6 moonkey=0.8 fire=8"
ICON="disp=0 moonsize=0.60 moonemit=1.45 heatlow=-0.30 ironglow=2 skin=3.8 irim=1.6 ikey=0.35"
one() { local n=$1 s=$2 spp=$3 a=() k; shift 3; for k in "$@"; do a+=(--set "$k"); done
  mkdir -p "$O/$n"; BLOODSHOT_SPP=$spp nice ./target/keyart --size "$s" --scale 1 --stills "$O/$n" --at f1 "${a[@]}"
  if [ "$n" = mask ]; then cp "$O/$n/f1.png" "$O/$n.png"; return; fi
  magick "$O/$n/f1.png" -alpha off -depth 16 "ppm:$O/$n/a"; LD_LIBRARY_PATH="${OIDN_DIR:?folder with libOpenImageDenoise.so.2}" "$O/denoise" "$O/$n/a" "$O/$n/b"; magick "ppm:$O/$n/b" "$O/$n.png"; rm "$O/$n/a" "$O/$n/b"; }
for p in "$@"; do case $p in
  wide) one wide 2560x1440 12 $SET eyez=9.4 aimy=1.62;;
  tall) one tall 1080x1920 10 $SET focal=0.32 eyex=0 aimx=0 aimy=2.15;;
  icon) one icon 768x768 20 view=2 $ICON ibg=0.7 iback=0.9;;
  fg) one fg 768x768 16 view=3 $ICON ifocal=0.56;;
  mask) one mask 768x768 8 view=4 $ICON ifocal=0.56;;
esac; done; echo "now: models/art/compose.sh $O"
