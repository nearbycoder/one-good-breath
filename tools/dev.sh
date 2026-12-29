#!/bin/bash
# Fast Linux build that tools/play.sh drives:   tools/dev.sh   -> build/dev/ogb.x86_64
R="$(cd "$(dirname "$0")/.." && pwd)"; export LOG="$R/build/logs/dev.log" OGB_OUT="$R/build" OGB_ROOT="$R" DISP="${DISP:-163}" KIT_LOCK_NAME=ogb-editor KIT_SLOTS=2 KIT_LOCK_WAIT="${KIT_LOCK_WAIT:-900}"; mkdir -p "$R/build/logs"
exec "$R/tools/lock.sh" "$R/tools/inside.sh" dev BuildGame.Dev -buildTarget Linux64 "$@"
