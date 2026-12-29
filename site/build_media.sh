#!/bin/bash
# Builds every picture, film and number the page needs from what the game and the artists made, then writes media.js and downloads.json.
# Safe to run again at any time; anything whose source is missing is skipped, and the page hides what media.js does not list.
#   site/build_media.sh [release folder, default dist]
# Reads (from the top of the repository):
#   docs/graphics/01-off.png 01-on.png ... 12-on.png   (also tech-01-off, 01_off, 01-some-name-off; png, jpg or webp)
#   press/card.jpg or press/keyart.*   press/place-1..5.*   press/wall.*   press/shot-1..4.*      pictures
#   build/clips/hero.mp4 verb-1.mp4 verb-2.mp4 verb-3.mp4      silent loops; build/trailer.mp4 (from site/trailer.sh)
#   dist/one-good-breath-*-windows.zip and so on, build/web or dist/pages/play for the size of the browser game
set -euo pipefail
cd "$(dirname "$0")/.."; R="${1:-dist}"; I=site/img; V=site/media; mkdir -p $I $V press; VERSION="${VERSION:-1.0.0}"
first() { local f; for f in "$@"; do [ -f "$f" ] && { echo "$f"; return; }; done; return 0; }
any() { local b="$1" e; for e in png jpg jpeg webp; do [ -f "$b.$e" ] && { echo "$b.$e"; return; }; done; return 0; }
newer() { [ ! -f "$2" ] || [ "$1" -nt "$2" ]; }
webp() { newer "$1" "$2" || return 0; magick "$1" -resize "$3" -quality "${4:-82}" -define webp:method=5 "$2"; echo "$2 $(stat -c %s "$2")"; }
# loop <in> <out> <width> <height> <crf> [seconds]: silent, starts at once, plays everywhere
loop() { newer "$1" "$2" || return 0; ffmpeg -v error -y -i "$1" ${6:+-t $6} -an -vf "scale=$3:$4:force_original_aspect_ratio=increase:flags=lanczos,crop=$3:$4,fps=30" -c:v libx264 -preset slow -crf "$5" -profile:v high -pix_fmt yuv420p -movflags +faststart "$2"; echo "$2 $(stat -c %s "$2")"; }
still() { newer "$1" "$2" || return 0; ffmpeg -v error -y -ss "${3:-0.1}" -i "$1" -frames:v 1 -f image2pipe -c:v png - | magick - -resize "${4:-1280x}" -quality 82 "$2"; echo "$2"; }

K=$(first "$(any press/keyart)" "$(any press/card)" "$(any models/art/keyart)"); [ -n "$K" ] && webp "$K" $I/keyart.webp 2560x1440\> 80
for i in 1 2 3 4 5; do P=$(first "$(any press/place-$i)" "$(any docs/places/place-$i)"); [ -n "$P" ] && webp "$P" $I/place-$i.webp "$([ $i = 5 ] && echo 2000x || echo 1400x)" 82; done; W=$(any press/wall); [ -n "$W" ] && webp "$W" $I/wall.webp 2000x 82
for n in 01 02 03 04 05 06 07 08 09 10 11 12; do for s in off on; do P=$(first "$(any docs/graphics/$n-$s)" "$(any docs/graphics/tech-$n-$s)" "$(any docs/graphics/${n}_$s)" "$(find docs/graphics -maxdepth 1 -name "*$n*$s.*" 2>/dev/null | sort | head -1)"); [ -n "$P" ] && webp "$P" $I/tech-$n-$s.webp 1600x 84; done; done
[ -f build/clips/hero.mp4 ] && { loop build/clips/hero.mp4 $V/hero.mp4 1920 1080 25 12; [ -f $I/keyart.webp ] || still build/clips/hero.mp4 $I/keyart.webp 0 1920x; }
for i in 1 2 3; do [ -f build/clips/verb-$i.mp4 ] && { loop build/clips/verb-$i.mp4 $V/verb-$i.mp4 960 720 24 10; still build/clips/verb-$i.mp4 $I/verb-$i.webp 1 960x; }; done
[ -f build/trailer.mp4 ] && { newer build/trailer.mp4 $V/trailer.mp4 && cp build/trailer.mp4 $V/trailer.mp4; P=$(any press/poster); [ -n "$P" ] && webp "$P" $I/trailer.webp 1920x || still build/trailer.mp4 $I/trailer.webp "${POSTER_AT:-8}" 1920x; }

# The picture people see when they share the link: key art with the name on it, or the front of the page until there is any.
S=$(first "$K" build/site/share.png); if [ -n "$S" ]; then
  if [ -n "$K" ]; then L=$(first press/logo-wide.svg press/logo.svg); magick "$K" -resize 1200x630^ -gravity center -extent 1200x630 \( -size 1200x630 gradient:'#0b090800-#0b0908dd' \) -compose over -composite build/share-bg.png; [ -n "$L" ] && rsvg-convert -w 620 "$L" -o build/share-logo.png && magick build/share-bg.png build/share-logo.png -gravity southwest -geometry +54+44 -composite -quality 88 $I/share.jpg || magick build/share-bg.png -quality 88 $I/share.jpg
  else magick "$S" -resize 1200x630^ -gravity north -extent 1200x630 -quality 88 $I/share.jpg; fi; echo "$I/share.jpg $(stat -c %s $I/share.jpg)"; fi

# media.js: what is there, with its size, so the page never asks for something that is missing
{ echo "/* Written by site/build_media.sh. */"; echo "window.OGB_MEDIA = {"; for f in $(cd site && find img media -type f \( -name '*.webp' -o -name '*.mp4' \) | sort); do echo "  \"$f\": [$(ffprobe -v error -select_streams v:0 -show_entries stream=width,height -of csv=p=0 "site/$f" | tr -d '\r' | sed 's/,$//')],"; done; echo "};"; } > site/media.js

# downloads.json: true sizes, read from the packed files
size() { [ -f "$1" ] && stat -c %s "$1" || echo 0; }; P=0; for d in dist/pages/play build/web site/play; do [ -d $d ] && { P=$(find $d -type f ! -name '*.map' -printf '%s\n' | awk '{s+=$1} END {print s+0}'); break; }; done
N=one-good-breath-$VERSION; { echo "{"; echo "  \"version\": \"$VERSION\","; echo "  \"base\": \"https://github.com/nearbycoder/one-good-breath/releases/download/v$VERSION/\","; echo "  \"play\": $P,"; echo "  \"files\": {"
for o in windows.zip mac.zip linux.zip android.apk; do echo "    \"${o%.*}\": { \"file\": \"$N-$o\", \"bytes\": $(size "$R/$N-$o") }$([ $o = android.apk ] || echo ,)"; done; echo "  }"; echo "}"; } > site/downloads.json
# press/game.json keeps the same numbers for the shared site
node -e 'const fs=require("fs"),d=JSON.parse(fs.readFileSync("site/downloads.json")),f="press/game.json";if(fs.existsSync(f)){const g=JSON.parse(fs.readFileSync(f));g.version=d.version;g.downloads=Object.fromEntries(Object.entries(d.files).map(([k,v])=>[k,{url:d.base+v.file,bytes:v.bytes}]));g.web_bytes=d.play;fs.writeFileSync(f,JSON.stringify(g,null,2)+"\n")}'
# One loop for the shared page: 8 seconds, 1280x720, under 4 MB
L=$(first build/clips/loop.mp4 build/clips/hero.mp4 build/clips/verb-1.mp4); if [ -n "$L" ]; then loop "$L" press/loop.mp4 1280 720 24 8; [ "$(size press/loop.mp4)" -gt 4000000 ] && { rm press/loop.mp4; loop "$L" press/loop.mp4 1280 720 30 8; }; fi
# If the release has already been packed, the page in dist/pages gets the new files too.
[ -f dist/pages/index.html ] && rsync -a --delete --exclude /play --exclude /.nojekyll --exclude '*.py' --exclude '*.mjs' --exclude '*.sh' site/ dist/pages/
grep -c '": \[' site/media.js | sed 's/$/ files listed in media.js/'; du -sh site | cut -f1
