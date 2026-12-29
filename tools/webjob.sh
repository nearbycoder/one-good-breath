#!/usr/bin/env bash
# The browser build in memory, on its own: survives the end of the session that started it.   setsid nohup tools/webjob.sh -quick &      result: build/logs/webjob.txt
cd "$(dirname "$0")/.."; mkdir -p build/logs; export OGB_WORK=${OGB_WORK:-/dev/shm/ogb-builds} OGB_WEBAUDIO=1 OGB_VERSION=${OGB_VERSION:-1.0.0} KIT_LOCK_WAIT=7200
{ echo "started $(date +%T)"; bash tools/web.sh "$@"; echo "web exit $? $(date +%T)"; } > build/logs/webjob.txt 2>&1
