#!/bin/bash
# The Linux game for players:   tools/linux.sh   -> build/linux
R="$(cd "$(dirname "$0")/.." && pwd)"; export LOG="$R/build/logs/linux.log" OGB_OUT="$R/build" OGB_ROOT="$R" DISP="${DISP:-168}"; mkdir -p "$R/build/logs"
"$R/tools/lock.sh" "$R/tools/inside.sh" desk BuildGame.Linux -buildTarget Linux64 "$@" && node "$R/tools/scrub.mjs" "$R/build/linux"
