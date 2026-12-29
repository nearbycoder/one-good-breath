#!/bin/bash
# Builds every picture, film and number the page needs from what the game and the artists made, then writes media.js and downloads.json.
# Safe to run again at any time; anything whose source is missing is skipped, and the page hides what media.js does not list.
#   site/build_media.sh [release folder, default dist]
# Reads (from the top of the repository):
#   build/captures/place-1..5.png      the five places, from the real game (or press/place-N.*, which wins)
#   docs/graphics/NN-on.png NN-off.png for 01 to 12 (also tech-01-off, 01_off, 01-some-name-off; png, jpg or webp)
#   press/keyart.* or press/card.jpg or build/captures/keyart.png; press/wall.* or build/captures/wall.png
#   build/clips/hero.mp4 (behind the first screen), verb-1..3.mp4 (hold, turn, let go), place-1..5.mp4 (inside the five balls): silent loops
#   build/trailer.mp4 or build/clips/trailer.mp4; if there is neither but there are numbered clips (01.mp4 ...), site/trailer.sh cuts one first
#   dist/one-good-breath-*-windows.zip and so on, for the sizes (site/sizes.mjs)
# FORCE=1 makes everything again.
set -euo pipefail
cd "$(dirname "$0")/.."; R="${1:-dist}"; I=site/img; V=site/media; mkdir -p $I $V press
first() { local f; for f in "$@"; do [ -f "$f" ] && { echo "$f"; return; }; done; return 0; }
any() { local b="$1" e; for e in png jpg jpeg webp; do [ -f "$b.$e" ] && { echo "$b.$e"; return; }; done; return 0; }
newer() { [ "${FORCE:-0}" = 1 ] || [ ! -f "$2" ] || [ "$1" -nt "$2" ]; }
webp() { newer "$1" "$2" || return 0; magick "$1" -resize "$3" -quality "${4:-82}" -define webp:method=5 "$2"; echo "$2 $(stat -c %s "$2")"; }
# loop <in> <out> <width> <height> <crf> [seconds]: silent, starts at once, plays everywhere
# The graphics card encodes when it can (a busy machine needs minutes otherwise). HW=0 uses x264, a little smaller and much slower.
VA=/dev/dri/renderD128; [ "${HW:-1}" = 1 ] && ffmpeg -v quiet -y -vaapi_device $VA -f lavfi -i color=s=640x360:d=.2 -vf format=nv12,hwupload -c:v h264_vaapi -f null - </dev/null && HW=1 || HW=0; export HW
loop() { newer "$1" "$2" || return 0; local V="scale=$3:$4:force_original_aspect_ratio=increase:flags=lanczos,crop=$3:$4,fps=30"
  if [ $HW = 1 ]; then ffmpeg -v error -y -vaapi_device $VA -i "$1" ${6:+-t $6} -an -vf "$V,format=nv12,hwupload" -c:v h264_vaapi -rc_mode CQP -qp $(($5 + 1)) -profile:v high -movflags +faststart "$2" </dev/null
  else ffmpeg -v error -y -i "$1" ${6:+-t $6} -an -vf "$V" -c:v libx264 -preset slow -crf "$5" -profile:v high -pix_fmt yuv420p -movflags +faststart "$2" </dev/null; fi; echo "$2 $(stat -c %s "$2")"; }
still() { newer "$1" "$2" || return 0; ffmpeg -v error -y -ss "${3:-0.1}" -i "$1" -frames:v 1 -f image2pipe -c:v png - | magick - -resize "${4:-1280x}" -quality 82 "$2"; echo "$2"; }

K=$(first "$(any press/keyart)" "$(any press/card)" "$(any models/art/keyart)" "$(any build/captures/keyart)"); [ -n "$K" ] && webp "$K" $I/keyart.webp 2560x1440\> 80
P=$(any press/keyart-tall); [ -n "$P" ] && webp "$P" $I/keyart-tall.webp 1080x 80
for i in 1 2 3 4 5; do P=$(first "$(any press/place-$i)" "$(any build/captures/place-$i)" "$(any docs/places/place-$i)"); [ -n "$P" ] && webp "$P" $I/place-$i.webp "$([ $i = 5 ] && echo 2000x || echo 1400x)" 82; done; W=$(first "$(any press/wall)" "$(any build/captures/wall)"); [ -n "$W" ] && webp "$W" $I/wall.webp 2000x 82
for n in 01 02 03 04 05 06 07 08 09 10 11 12; do for s in off on; do P=$(first "$(any docs/graphics/$n-$s)" "$(any docs/graphics/tech-$n-$s)" "$(any docs/graphics/${n}_$s)" "$(find docs/graphics -maxdepth 1 -name "*$n*$s.*" 2>/dev/null | sort | head -1)"); [ -n "$P" ] && webp "$P" $I/tech-$n-$s.webp 1600x 84; done; done
[ -f build/clips/hero.mp4 ] && { loop build/clips/hero.mp4 $V/hero.mp4 1920 1080 25 12; [ -f $I/keyart.webp ] || still build/clips/hero.mp4 $I/keyart.webp 0 1920x; }
for i in 1 2 3; do [ -f build/clips/verb-$i.mp4 ] && { loop build/clips/verb-$i.mp4 $V/verb-$i.mp4 960 720 24 10; still build/clips/verb-$i.mp4 $I/verb-$i.webp 1 960x; }; done
for i in 1 2 3 4 5; do [ -f build/clips/place-$i.mp4 ] && loop build/clips/place-$i.mp4 $V/place-$i.mp4 960 960 25 8; done
[ -f build/clips/trailer.mp4 ] && newer build/clips/trailer.mp4 build/trailer.mp4 && cp build/clips/trailer.mp4 build/trailer.mp4
[ -f build/trailer.mp4 ] || [ "$(ls build/clips/[0-9][0-9]*.mp4 2>/dev/null | wc -l)" -lt 3 ] || site/trailer.sh || echo "no trailer this time"
for f in build/clips/*.mp4; do case "$(basename "$f")" in hero.mp4|verb-[123].mp4|place-[1-5].mp4|trailer.mp4|loop.mp4|[0-9][0-9]*.mp4) ;; '*.mp4') ;; *) echo "not used: $f";; esac; done
[ -f build/trailer.mp4 ] && { newer build/trailer.mp4 $V/trailer.mp4 && cp build/trailer.mp4 $V/trailer.mp4; P=$(any press/poster); [ -n "$P" ] && webp "$P" $I/trailer.webp 1920x || still build/trailer.mp4 $I/trailer.webp "${POSTER_AT:-8}" 1920x; }

# The picture people see when they share the link: press/card.jpg, or key art with the name on it, or the front of the page until there is any.
C=$(any press/card); S=$(first "$C" "$K" build/site/share.png); if [ -n "$C" ]; then newer "$C" $I/share.jpg && magick "$C" -resize 1200x630^ -gravity center -extent 1200x630 -quality 90 $I/share.jpg || true; elif [ -n "$S" ]; then
  if [ -n "$K" ]; then L=$(first press/logo-wide.svg press/logo.svg); magick "$K" -resize 1200x630^ -gravity center -extent 1200x630 \( -size 1200x630 gradient:'#0b090800-#0b0908dd' \) -compose over -composite build/share-bg.png; [ -n "$L" ] && rsvg-convert -w 620 "$L" -o build/share-logo.png && magick build/share-bg.png build/share-logo.png -gravity southwest -geometry +54+44 -composite -quality 88 $I/share.jpg || magick build/share-bg.png -quality 88 $I/share.jpg
  else magick "$S" -resize 1200x630^ -gravity north -extent 1200x630 -quality 88 $I/share.jpg; fi; echo "$I/share.jpg $(stat -c %s $I/share.jpg)"; fi

# media.js: what is there, with its size, so the page never asks for something that is missing
{ echo "/* Written by site/build_media.sh. */"; echo "window.OGB_MEDIA = {"
  (cd site && find img -name '*.webp' | sort | xargs -r magick identify -format '  "%d/%f": [%w,%h],\n' && find media -name '*.mp4' | sort | while read -r f; do echo "  \"$f\": [$(ffprobe -v error -select_streams v:0 -show_entries stream=width,height -of csv=p=0 "$f" </dev/null | tr -d '\r' | sed 's/,$//')],"; done); echo "};"; } > site/media.js

# downloads.json and press/game.json: true sizes, read from the packed files
node site/sizes.mjs "$R"
size() { [ -f "$1" ] && stat -c %s "$1" || echo 0; }
# One loop for the shared page: 8 seconds, 1280x720, under 4 MB
L=$(first build/clips/loop.mp4 build/clips/hero.mp4 build/clips/verb-1.mp4); if [ -n "$L" ]; then loop "$L" press/loop.mp4 1280 720 24 8; [ "$(size press/loop.mp4)" -gt 4000000 ] && { rm press/loop.mp4; loop "$L" press/loop.mp4 1280 720 30 8; }; fi
# If the release has already been packed, the page in dist/pages gets the new files too.
[ -f dist/pages/index.html ] && rsync -a --delete --exclude /play --exclude /.nojekyll --exclude '*.py' --exclude '*.mjs' --exclude '*.sh' site/ dist/pages/
grep -c '": \[' site/media.js | sed 's/$/ files listed in media.js/'; du -sh site | cut -f1
