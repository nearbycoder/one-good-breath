#!/bin/bash
# The Mac game (Apple silicon), made and sealed on Linux:
#   tools/mac.sh                    build, sign without a certificate (ad hoc), check the seal   -> "build/mac/One Good Breath.app"
#   tools/mac.sh --sign <X.app>     only sign and check
#   tools/mac.sh --check <X.app>    only check the seal
# Without a valid seal macOS calls an app 'damaged' and will not open it at all. rcodesign (apple-codesign) is fetched once into ~/idle8/tools and compared with its published checksum.
set -euo pipefail
R="$(cd "$(dirname "$0")/.." && pwd)"; V=0.29.0; N="apple-codesign-$V-x86_64-unknown-linux-musl"; D="$HOME/idle8/tools"
seal() {
  [ -d "$1/Contents/MacOS" ] || { echo "not an app: $1"; return 1; }; chmod +x "$1"/Contents/MacOS/*
  if [ ! -x "$D/$N/rcodesign" ]; then
    mkdir -p "$D"; local u="https://github.com/indygreg/apple-platform-rs/releases/download/apple-codesign%2F$V/$N.tar.gz"; curl -fsSL -o "$D/$N.tar.gz" "$u"; curl -fsSL -o "$D/$N.sha256" "$u.sha256"
    [ "$(sha256sum "$D/$N.tar.gz" | cut -c1-64)" = "$(tr -d ' \n' < "$D/$N.sha256" | cut -c1-64)" ] || { echo "rcodesign: wrong checksum"; return 1; }; tar -xzf "$D/$N.tar.gz" -C "$D"
  fi
  "$D/$N/rcodesign" sign "$1" > "$R/build/logs/macsign.log" 2>&1 || { tail -5 "$R/build/logs/macsign.log"; return 1; }; python3 -I "$R/tools/macseal.py" "$1"
}
[ "${1:-}" != --check ] || { python3 -I "$R/tools/macseal.py" "$2"; exit; }
mkdir -p "$R/build/logs"; [ "${1:-}" = --sign ] && { seal "$2"; exit; }
export LOG="$R/build/logs/mac.log" OGB_OUT="$R/build" OGB_ROOT="$R" DISP="${DISP:-168}"
"$R/tools/lock.sh" "$R/tools/inside.sh" desk BuildGame.Mac -buildTarget OSXUniversal "$@"; node "$R/tools/scrub.mjs" "$R/build/mac"; seal "$R/build/mac/One Good Breath.app"
