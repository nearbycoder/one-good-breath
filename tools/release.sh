#!/bin/bash
# Build every platform and pack the downloads. Publishing stays a separate, deliberate step.
#   tools/release.sh 1.0.0                               all five, then pack
#   PLATFORMS="web mac" tools/release.sh 1.0.0           builds only those again and packs everything that has been built
#   PLATFORMS=none tools/release.sh 1.0.0                only packs, for instance after a change to the website
# Writes dist/one-good-breath-<version>-{windows,mac,linux}.zip, -web.zip, -android.apk, dist/SHA256SUMS.txt and dist/pages (site/ with the game in play/, for tools/pages.sh).
# Web runs beside the desktop builds, Android after them: at most two editors at once, each in its own copy of the project.
set -uo pipefail
R="$(cd "$(dirname "$0")/.." && pwd)"; V="${1:?usage: tools/release.sh <version>}"; B="$R/build"; D="$R/dist"; N=one-good-breath; T="One Good Breath"; E=OneGoodBreath; mkdir -p "$D/stage" "$B/logs"; T0=$(date +%s)
[[ "$V" =~ ^[0-9]+\.[0-9]+\.[0-9]+$ ]] || { echo "a version looks like 1.0.0"; exit 2; }; export OGB_VERSION="$V"; FREE=$(df --output=avail -BG "$R" | tail -1 | tr -dc 0-9); [ "$FREE" -ge 12 ] || { echo "only $FREE GB free"; exit 1; }
step() { local s; s=$(date +%s); "$R/tools/$1.sh" > "$B/logs/release-$1.txt" 2>&1; local c=$?; echo "$1: $([ $c = 0 ] && echo built || echo "FAILED ($c), see build/logs/release-$1.txt") after $(($(date +%s) - s)) s"; [ $c = 0 ] || tail -15 "$B/logs/release-$1.txt"; return $c; }
P="${PLATFORMS:-web linux windows mac android}"; X=0; W=""; if [ "$P" != none ]; then [[ " $P " == *" web "* ]] && { step web & W=$!; }; for p in linux windows mac android; do [[ " $P " == *" $p "* ]] && { step $p || X=1; }; done; [ -z "$W" ] || wait "$W" || X=1; fi
[ $X = 0 ] || { echo "not packing: something did not build"; exit 1; }

readme() {
  echo "ONE GOOD BREATH $V for $1"; echo; echo "$2"; echo
  cat <<'TXT'
The moon fell down. You blow glass. Start small.

Hold to blow, keep turning, let go when it sings.
  Mouse or touch   hold anywhere to blow, move sideways to turn
  Keyboard         Space to blow, A and D or the arrows to turn, Esc for the menu
  Controller       A or the right trigger to blow, left stick to turn
Nothing you do can fail. It saves by itself, on this computer, all the time.

Free and open source (MIT, see LICENSE.txt). Play it in the browser: https://nearbycoder.github.io/one-good-breath/
Source code: https://github.com/nearbycoder/one-good-breath
TXT
}
# The same folder for everybody: the game, how to start it, the licences. Debug symbols are for us, not for players.
stage() {
  S="$D/stage/$1/$T"; mkdir -p "$S"; rsync -a --delete --exclude '*DoNotShip*' --exclude '*DontShipIt*' --exclude '*.pdb' --exclude '*.debug' "$B/$1/" "$S/"; readme "$2" "$3" > "$S/README.txt"
  [ -f "$R/LICENSE" ] && cp "$R/LICENSE" "$S/LICENSE.txt"; [ -f "$R/CREDITS.md" ] && cp "$R/CREDITS.md" "$S/CREDITS.txt"; node "$R/tools/scrub.mjs" "$S"; [ "$1" != windows ] || sed -i 's/$/\r/' "$S"/*.txt
}
pack() { python3 -I "$R/tools/zipdir.py" "$D/$N-$V-$1.new" "$2" && python3 -I -m zipfile -t "$D/$N-$V-$1.new" >/dev/null && mv -f "$D/$N-$V-$1.new" "$D/$N-$V-$1.zip" || { echo "PROBLEM: $1 zip"; X=1; }; }
if [ -d "$B/windows" ]; then stage windows "Windows 10 or 11 (64-bit)" "Unpack the whole zip first (right-click it, Extract All), then start $E.exe in the folder.

Windows may show a blue box, 'Windows protected your PC', because this free game has no paid
certificate. Click More info, then Run anyway. You only have to do this once."; pack windows "$S"; fi
if [ -d "$B/linux" ]; then stage linux "Linux (64-bit x86)" "Unpack the zip and start $E.x86_64, or from a terminal in this folder:
  ./$E.x86_64
If your unpacker dropped the permission to run it:  chmod +x $E.x86_64"; chmod +x "$S/$E.x86_64"; pack linux "$S"; fi
if [ -d "$B/mac/$T.app" ]; then stage mac "Mac (Apple silicon, M1 or newer)" "Drag One Good Breath into your Applications folder and open it.

The first time, macOS says that Apple could not verify the app. That is because this free game has
no paid Apple certificate. To open it all the same, on macOS 15 or newer:
  1. Open One Good Breath once and click Done.
  2. Open System Settings, Privacy & Security, and scroll down to Security.
  3. Next to the line about One Good Breath, click Open Anyway, then confirm with your password.
On macOS 14 or older: hold Control, click the app, choose Open, then Open again.
You only have to do this once. If you would rather use Terminal, this one line does the same:
  xattr -dr com.apple.quarantine \"/Applications/One Good Breath.app\""; "$R/tools/mac.sh" --sign "$S/$T.app" || X=1; pack mac "$S"; fi
if [ -f "$B/android/$N.apk" ]; then "$R/tools/android.sh" --check "$B/android/$N.apk" || X=1; cp "$B/android/$N.apk" "$D/$N-$V-android.apk"; fi
if [ -d "$B/web" ]; then
  G="$D/pages"; mkdir -p "$G/play"; [ -d "$R/site" ] && rsync -a --delete --exclude /play --exclude '*.py' --exclude '*.mjs' --exclude '*.sh' "$R/site/" "$G/"; rsync -a --delete "$B/web/" "$G/play/"; touch "$G/.nojekyll"
  grep -q '"phone":' "$G/play/index.html" || echo "NOTE: the browser game has no pictures for phones: build it without -quick"; mkdir -p "$D/stage/web/$T"; rsync -a --delete "$B/web/" "$D/stage/web/$T/"
  readme "any web server" "This is the browser build. Put the folder on any web server (it needs no special settings) or, on your own
computer, run  python3 -m http.server  in it and open http://localhost:8000. Opening index.html from the disk does not work." > "$D/stage/web/$T/README.txt"; pack web "$D/stage/web/$T"
  BIG=$(find "$G" -type f -size +95M); [ -z "$BIG" ] || { echo "PROBLEM: GitHub refuses files over 100 MB: $BIG"; X=1; }; echo "dist/pages: $(du -sm --apparent-size "$G" | cut -f1) MB"
fi
(cd "$D" && for f in "$N-$V"-windows.zip "$N-$V"-mac.zip "$N-$V"-linux.zip "$N-$V"-web.zip "$N-$V"-android.apk; do [ -f "$f" ] && sha256sum "$f" || { echo "NOTE: no $f" >&2; }; done > SHA256SUMS.txt; sha256sum -c --quiet SHA256SUMS.txt && ls -l "$N-$V"-*.zip "$N-$V"-*.apk 2>/dev/null | awk '{printf "%7.1f MB  %s\n", $5/1e6, $9}')
echo "release $V $([ $X = 0 ] && echo ready || echo "has PROBLEMS") in dist after $(($(date +%s) - T0)) s"; exit $X
