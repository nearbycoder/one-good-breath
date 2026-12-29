#!/bin/bash
# The three desktop games one after another in a copy of the project in memory (CoreCLR builds are light, so they do not queue):   tools/desks.sh [linux windows mac]
# Result: build/logs/desks.txt. Start it with setsid nohup when it should survive the session.
R="$(cd "$(dirname "$0")/.." && pwd)"; W="${OGB_WORK:-/dev/shm/ogb-builds}"; T="$W/builds-desk-unity"; export OGB_OUT="$R/build" OGB_ROOT="$R" OGB_VERSION="${OGB_VERSION:-1.0.0}" DISP="${DISP:-168}" PROJ="$T"; mkdir -p "$W" "$R/build/logs"
[ -d "$T" ] || cp -a "${OGB_RAM:-/dev/shm/ogb-main}/unity" "$T"; rm -f "$T/Temp/UnityLockfile"; for d in Assets Packages ProjectSettings; do rsync -a --delete --exclude '*.gen.csproj' --filter 'P *.meta' "$R/unity/$d/" "$T/$d/"; done
P=("$@"); [ $# -gt 0 ] || P=(linux windows mac); BAD=0
{ echo "started $(date +%T)"; for p in "${P[@]}"; do case $p in linux) M=Linux B=Linux64;; windows) M=Windows B=Win64;; mac) M=Mac B=OSXUniversal;; esac
  LOG="$R/build/logs/$p.log" "$R/tools/unity.sh" "BuildGame.$M" -buildTarget $B && node "$R/tools/scrub.mjs" "$R/build/$p" && { [ $p != mac ] || "$R/tools/mac.sh" --sign "$R/build/mac/One Good Breath.app"; } && echo "$p built $(date +%T)" || { echo "$p FAILED $(date +%T)"; BAD=1; }; done; echo "desks exit $BAD $(date +%T)"; } > "$R/build/logs/desks.txt" 2>&1
