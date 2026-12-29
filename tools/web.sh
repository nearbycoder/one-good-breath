#!/bin/bash
# The browser build: WebGL 2, code and data cut into gzipped pieces that any static host can serve without special headers.
#   tools/web.sh            the real one, optimised, with pictures for computers and for phones   -> build/web
#   tools/web.sh -quick     hardly optimised, pictures for computers only: for trying things      -> build/web
#   tools/web.sh -desk      optimised, pictures for computers only
# Try it:  node tools/webtest.mjs build/web build/shots/web --at 5,15        or    python3 -m http.server -d build/web 8080
R="$(cd "$(dirname "$0")/.." && pwd)"; export LOG="$R/build/logs/web.log" OGB_OUT="$R/build" OGB_ROOT="$R" DISP="${DISP:-165}"; mkdir -p "$R/build/logs"; S=$(date +%s)
"$R/tools/lock.sh" "$R/tools/inside.sh" web BuildGame.Web -buildTarget WebGL "$@"; X=$?; [ $X = 0 ] || exit $X
D="$R/build/web/TemplateData"; I="$R/press/icon.png"; if [ -f "$I" ]; then ffmpeg -v error -y -i "$I" -vf scale=512:512:flags=lanczos "$D/app-icon.png"; else ffmpeg -v error -y -f lavfi -i color=0x0b0807:s=512x512 -frames:v 1 "$D/app-icon.png"; fi
for F in Display Text; do for X in "$F" "$F-Regular" Display; do [ -f "$R/unity/Assets/OGB/Resources/Fonts/$X.ttf" ] && { cp "$R/unity/Assets/OGB/Resources/Fonts/$X.ttf" "$D/$F.ttf"; break; }; done; done
node "$R/tools/repack.mjs" "$R/build/web" || exit 1; node "$R/tools/scrub.mjs" "$R/build/web" || exit 1; BIG=$(find "$R/build/web" -type f -size +95M); [ -z "$BIG" ] || { echo "too big for GitHub: $BIG"; exit 1; }
echo "build/web: $(du -sm "$R/build/web" | cut -f1) MB on disk, $(($(date +%s) - S)) s in all"
