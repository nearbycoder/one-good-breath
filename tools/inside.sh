#!/bin/bash
# What the build scripts run once they have a place in the queue: bring a private copy up to date, then build in it.   tools/inside.sh <copy> <method> [editor arguments]
R="$(cd "$(dirname "$0")/.." && pwd)"; C="$1"; shift; PROJ="$("$R/tools/twin.sh" "$C")" || exit 1; export PROJ; exec "$R/tools/unity.sh" "$@"
