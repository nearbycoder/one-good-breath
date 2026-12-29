#!/bin/bash
# The Windows game for players:   tools/windows.sh   -> build/windows
R="$(cd "$(dirname "$0")/.." && pwd)"; export LOG="$R/build/logs/windows.log" OGB_OUT="$R/build" OGB_ROOT="$R" DISP="${DISP:-168}"; mkdir -p "$R/build/logs"
"$R/tools/lock.sh" "$R/tools/inside.sh" desk BuildGame.Windows -buildTarget Win64 "$@" && node "$R/tools/scrub.mjs" "$R/build/windows"
