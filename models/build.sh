#!/bin/bash
# Builds one group of models and puts them in the game:  models/build.sh <group> [names]      groups: shop tools village harbour heights people
# Each group has its own bloodshot checkout ($OGB_WORK/bs-<group>, copied on first use), so a half-written file only stops its own author.
# Blood writes build/models/<name>.raw; tools/bakeao welds, flips to Unity's hand, bakes AO and thickness and writes Resources/Models/<name>.bytes.
set -u; R="$(cd "$(dirname "$0")/.." && pwd)"; G="${1:?usage: models/build.sh <group> [names]}"; shift
S="${OGB_SRC:-$R/models/$G.blood}"; [ -f "$S" ] || { echo "no $S yet"; exit 2; }
W="${OGB_WORK:-$HOME/idle8/work-one-good-breath}"; B="${BLOODSHOT:-$W/bs-$G}"; O="$R/build/models"; D="$B/src/examples/studies/ogb"; T="$R/unity/Assets/OGB/Resources/Models"; [ "$G" = test ] && T="$O"
mkdir -p "$O" "$T" "$W"
exec 8>"$W/bs-$G.lock"; flock 8
[ -d "$B/scripts" ] || cp -a --reflink=auto "${BLOODSHOT_SRC:-$HOME/idle8/bloodshot}" "$B" || exit 1
mkdir -p "$D"
put() { cmp -s "$1" "$2" || cp "$1" "$2"; }          # unchanged files keep their time, so nothing is compiled twice
for f in "$D"/*.blood; do case "$(basename "$f")" in kit.blood|main.blood|"$G.blood") ;; *) rm -f "$f";; esac; done
put "$R/models/kit.blood" "$D/kit.blood"; put "$R/models/main.blood" "$D/main.blood"; put "$S" "$D/$G.blood"
"$R/tools/bakeao.sh" --make || exit 1
(cd "$B" && ./scripts/bloodshot build ogb 2>&1) >"$B/ogb.log" || { grep -v '^\s*$' "$B/ogb.log" | head -80; echo "BUILD FAILED ($G)"; exit 1; }
cd "$B"; if [ $# -gt 0 ]; then N=("$@"); else mapfile -t N < <(./target/ogb . list 2>&1); fi
printf '%s\n' "${N[@]}" | xargs -P 4 -I{} sh -c 'rm -f "$1/$2.raw"; ./target/ogb "$1" "$2" 2>&1 | grep -v "triangles$"; [ -f "$1/$2.raw" ] && "$3/build/bin/bakeao" "$1/$2.raw" "$4/$2.bytes"' _ "$O" {} "$R" "$T"
node "$(dirname "$0")/../tools/packmodels.mjs"
