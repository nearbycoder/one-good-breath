#!/bin/bash
# Turns the renders of keyart.blood into every picture the game ships.  compose.sh <dir with wide.png tall.png icon.png fg.png mask.png>
# FONT = Young Serif as a .ttf (OFL). Missing renders are skipped, so one part can be redone alone.
set -u; R="$(cd "$(dirname "$0")/../.." && pwd)"; I="${1:?usage: compose.sh <renders>}"; T="$(mktemp -d)"; trap 'rm -rf "$T"' EXIT
FONT="${FONT:-Young-Serif}"; TAG='The moon fell down. You blow glass. Start small.'; U="$R/unity/Assets/OGB/Art"; S="$R/site/img"; mkdir -p "$R/press" "$S" "$U"
put() { cp "$1" "$2.new" && mv "$2.new" "$2"; }

# card <w> <h> <logo width> <logo x> <logo y> <tag size> <tag y> <out>: wide art, a shade under the words, the wordmark, the line
card() {
  magick "$T/wide.png" -resize "$1x$2^" -gravity center -extent "$1x$2" +gravity \
    \( -size "$(( $1 * 6 / 10 ))x$2" -define gradient:direction=east gradient:'#05040396-#05040300' \) -composite \
    \( -background none "$R/press/logo.svg" -density 200 -resize "$3x" \) -geometry "+$4+$5" -composite \
    -density 72 -font "$FONT" -pointsize "$6" -fill '#f3e2c8' -annotate "+$(( $4 + $3 * 4 / 100 ))+$7" "$TAG" -depth 8 "$T/card.png"
  magick "$T/card.png" -quality 91 -sampling-factor 4:4:4 -strip "$T/card.jpg"; put "$T/card.jpg" "$8"
}
if [ -f "$I/wide.png" ]; then
  magick "$I/wide.png" -resize 2560x1440! -depth 16 "$T/wide.png"
  magick "$T/wide.png" -depth 8 -quality 93 -sampling-factor 4:4:4 -strip "$T/k.jpg"; put "$T/k.jpg" "$R/press/keyart.jpg"
  magick "$T/wide.png" -depth 8 -quality 84 -define webp:method=6 -strip "$T/k.webp"; put "$T/k.webp" "$S/keyart.webp"
  card 1600 900 660 70 205 25.4 618 "$R/press/card.jpg"
  card 1200 630 500 48 140 19.2 455 "$S/share.jpg"; put "$S/share.jpg" "$R/press/share.jpg"
fi
if [ -f "$I/tall.png" ]; then
  magick "$I/tall.png" -resize 1080x1920! -depth 8 -quality 84 -define webp:method=6 -strip "$T/t.webp"; put "$T/t.webp" "$S/keyart-tall.webp"
  magick "$I/tall.png" -resize 1080x1920! -depth 8 -quality 93 -sampling-factor 4:4:4 -strip "$T/t.jpg"; put "$T/t.jpg" "$R/press/keyart-tall.jpg"
fi
if [ -f "$I/icon.png" ]; then
  # A little halo, then a touch of contrast for 32 pixels.
  magick "$I/icon.png" -resize 1024x1024! -depth 16 \( +clone -level 45%,100% -blur 0x46 -evaluate multiply 0.55 \) -compose screen -composite -sigmoidal-contrast 2.4x46% -depth 8 -strip "$T/i.png"
  put "$T/i.png" "$U/icon.png"; put "$T/i.png" "$R/press/icon.png"
  for n in 16 32 48 192 512; do magick "$T/i.png" \( -size 1024x1024 xc:black -fill white -draw 'roundrectangle 0,0 1023,1023 210,210' \) -alpha off -compose copy_opacity -composite -filter Lanczos -resize "${n}x$n" -unsharp 0x0.6+0.5+0 -strip "$T/f.png"; put "$T/f.png" "$S/favicon-$n.png"; done
  magick "$T/i.png" -resize 180x180 -strip "$T/f.png"; put "$T/f.png" "$S/icon-180.png"
fi
# Android: the front layer (everything that matters inside the middle 61%), the back layer, and the one-colour drawing.
if [ -f "$I/fg.png" ] && [ -f "$I/mask.png" ]; then
  magick "$I/fg.png" -resize 1024x1024! \( "$I/mask.png" -resize 1024x1024! -colorspace gray -level 20%,80% \) -alpha off -compose copy_opacity -composite -depth 8 -strip "$T/a.png"
  put "$T/a.png" "$U/icon-adaptive.png"; put "$T/a.png" "$R/press/icon-fg.png"
fi
cat > "$T/b.svg" <<'X'
<svg xmlns="http://www.w3.org/2000/svg" width="1024" height="1024" viewBox="0 0 1024 1024"><defs><radialGradient id="a" cx=".46" cy=".56" r=".72"><stop offset="0" stop-color="#2b4a92"/><stop offset=".45" stop-color="#152a5e"/><stop offset="1" stop-color="#060b1f"/></radialGradient><radialGradient id="b" cx=".66" cy=".33" r=".34"><stop offset="0" stop-color="#ff8a2a" stop-opacity=".55"/><stop offset="1" stop-color="#ff7a22" stop-opacity="0"/></radialGradient></defs><rect width="1024" height="1024" fill="url(#a)"/><rect width="1024" height="1024" fill="url(#b)"/></svg>
X
cat > "$T/m.svg" <<'X'
<svg xmlns="http://www.w3.org/2000/svg" width="1024" height="1024" viewBox="0 0 1024 1024"><defs><mask id="m"><rect width="1024" height="1024" fill="#fff"/><g fill="#000"><circle cx="535" cy="500" r="46"/><circle cx="425" cy="600" r="34"/><circle cx="505" cy="650" r="22"/><circle cx="428" cy="488" r="19"/></g></mask></defs><g fill="#fff"><circle cx="478" cy="562" r="158" mask="url(#m)"/><path d="M478 352a210 210 0 1 0 198 140c-7-24-3-41 12-62l-78-72c-20 17-41 20-66 10a209 209 0 0 0-66-16Zm0 30c24 0 44 5 62 13 24 9 46 8 68-5l42 39c-10 22-10 44-2 68a180 180 0 1 1-170-115Z"/><path d="m628 340 78 72 42-46-78-72Z"/><path d="M700 292 1024 -40v78L738 332Z"/></g></svg>
X
rsvg-convert "$T/b.svg" -o "$T/b.png" && put "$T/b.png" "$U/icon-back.png" && put "$T/b.png" "$R/press/icon-bg.png"
rsvg-convert "$T/m.svg" -o "$T/m.png" && put "$T/m.png" "$U/icon-mono.png"
