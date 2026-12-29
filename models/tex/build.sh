#!/bin/bash
# Bakes every texture of the game with Bloodshot and packs them for Unity.   models/tex/build.sh [names]      FINE=1 for four samples a texel (what ships)
#   BLOODSHOT=<checkout> OUT=<scratch folder>
R="$(cd "$(dirname "$0")/../.." && pwd)"; B="${BLOODSHOT:-$R/build/bloodshot}"; O="${OUT:-$R/build/tex}"; T="$R/unity/Assets/OGB/Resources/Tex"; [ -d "$B" ] || git clone --depth 1 https://github.com/anomalyco/bloodshot "$B"; [ -d "$B/.toolchain" ] || (cd "$B" && ./scripts/bloodshot setup)
D="$B/src/examples/studies/ogbtex"; mkdir -p "$D" "$O" "$T"; rsync -a --delete --include '*.blood' --exclude '*' "$R/models/tex/" "$D/"; cd "$B" && ./scripts/bloodshot build ogbtex || exit 1
[ "$1" = none ] && exit 0
ALL="flagstone cobble oak darkwood brick plaster iron brass slate moonrock sand cloth leather skin leaf paint noise caustic glass studio night"
W="${*:-$ALL}"; L=""; if [ "$LIGHT" != blood ]; then K=""; for w in $W; do case $w in caustic|glass|studio|night) L="$L $w";; *) K="$K $w";; esac; done; else K="$W"; fi
[ -n "$L" ] && { gcc -O3 -march=native -ffast-math -fopenmp "$R/models/tex/light.c" -o "$O/light" -lm && SPP=${SPP:-32} "$O/light" "$O" $L || exit 1; }   # the light maps: C by default, LIGHT=blood for light.blood
[ -n "$K" ] && { echo $K | tr ' ' '\n' | xargs -P 3 -I{} ./target/ogbtex "$O" {} ${FINE:+fine} || exit 1; }
png() { [ -f "$O/$1.rgba" ] && ffmpeg -v error -y -f rawvideo -pix_fmt rgba -s $3 -i "$O/$1.rgba" ${4:+-vf format=$4} -compression_level 9 -pred mixed "$T/$2.png"; }
case " $W " in *" noise "*) png noise noise 512x512;; esac; case " $W " in *" caustic "*) png caustic caustic 512x512;; esac; case " $W " in *" glass "*) png glass glass_caustic 1024x1024 rgb24;; esac
case " $W " in *" studio "*) png studio env_studio 1024x512;; esac; case " $W " in *" night "*) png night env_night 1024x512;; esac
./target/ogbtex "$O" atlas && png atlas.a world_albedo 4096x4096 && png atlas.b world_normal 4096x4096; ls -la "$T"/*.png
