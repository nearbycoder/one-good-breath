#!/bin/bash
# Prints the path of a private copy of the Unity project, brought up to date, so that builds never touch the project other people have open:   PROJ=$(tools/twin.sh web) tools/unity.sh ...
#   OGB_SRC=<folder>   take Assets, Packages and ProjectSettings from there instead of unity/, for instance a snapshot that is known to compile
# Names in use: dev, desk (Windows, Mac, Linux), web, android. They live in $OGB_WORK (default ~/idle8/work-one-good-breath) as builds-<name>-unity; throw them away whenever you like.
# On btrfs the first copy is made once in a subvolume of its own (builds-base) and the others are snapshots of it: instant, and away from the lock that everything else in the home folder waits for.
set -euo pipefail
R="$(cd "$(dirname "$0")/.." && pwd)"; W="${OGB_WORK:-$HOME/idle8/work-one-good-breath}"; SRC="${OGB_SRC:-$R/unity}"; T="$W/builds-$1-unity"; B="$W/builds-base"; mkdir -p "$W"
if [ ! -d "$B/Library" ]; then
  [ -d "$B" ] || btrfs subvolume create "$B" >&2 || mkdir -p "$B"; mkdir -p "$B/Library"; for f in "$R"/unity/*.*; do [ ! -f "$f" ] || cp -a "$f" "$B/"; done
  # Documentation and samples inside packages are never read; the build caches would be out of date anyway.
  tar cf - -C "$R/unity" --exclude '*~' --exclude Library/MSBuild --exclude Library/BurstCache --exclude Library/Bee --exclude '*lock' --exclude '*.pid' Library | tar xf - -C "$B"
fi
[ -d "$T" ] || btrfs subvolume snapshot "$B" "$T" >&2 2>/dev/null || cp -a --reflink=auto "$B" "$T"
rm -f "$T/Temp/UnityLockfile" "$T/Library/ArtifactDB-lock" "$T/Library/SourceAssetDB-lock"
# The .meta files a copy makes for itself stay, otherwise everything would be imported again each time. The .gen.csproj files belong to the editor.
for d in Assets Packages ProjectSettings; do rsync -a --delete --exclude '*.gen.csproj' --filter 'P *.meta' "$SRC/$d/" "$T/$d/"; done
echo "$T"
