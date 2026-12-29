#!/bin/bash
# Compiles the small C tools when their source is newer (build/bin/bakeao, build/bin/look):  tools/bakeao.sh --make      or bakes one file:  tools/bakeao.sh in.raw out.bytes
T="$(cd "$(dirname "$0")" && pwd)"; N="$(cd "$T/.." && pwd)/build/bin"; mkdir -p "$N"; exec 7>"$N/lock"; flock 7
for n in bakeao look; do [ -f "$T/$n.c" ] || continue; if [ ! -x "$N/$n" ] || [ "$T/$n.c" -nt "$N/$n" ] || [ "$T/bsm.h" -nt "$N/$n" ]; then ${CC:-clang} -O3 -march=native -ffast-math -fno-finite-math-only -w -o "$N/$n.new" "$T/$n.c" -lm -lpthread && mv "$N/$n.new" "$N/$n" || { [ -x "$N/$n" ] || exit 1; }; fi; done; flock -u 7
[ "${1:-}" = --make ] || exec nice -n 5 "$N/bakeao" "$@"
