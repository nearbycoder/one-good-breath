#!/bin/bash
# Plays the Linux build without a screen and takes its picture (build it first: tools/dev.sh):
#   tools/play.sh "new; wait 2; hold 1.8; shot first"            commands: see Game/Core/Script.cs. Pictures land in build/shots
#   W=1280 H=720     size of the window        SHOTS=<dir>   where pictures go        MAX=80   how many lines to show        LIMIT=300   seconds before it is stopped
#   BIN=<file>       another build (build/linux/OneGoodBreath.x86_64)                  DISP=164   private display number      KEEP=1     keep the whole log
# Anything after the commands goes to the game as it is. Exit code: the game's own, 1 when there were exceptions, 124 when it was stopped.
R="$(cd "$(dirname "$0")/.." && pwd)"; W="${W:-1920}"; H="${H:-1080}"; S="${SHOTS:-$R/build/shots}"; B="${BIN:-$R/build/dev/ogb.x86_64}"; mkdir -p "$S" "$R/build/logs"; L="$R/build/logs/play-$$.log"
[ -x "$B" ] || { echo "no build at $B: run tools/dev.sh"; exit 2; }; C="${1:-}"; [ $# -gt 0 ] && shift; case "$S" in /*) ;; *) S="$PWD/$S";; esac
A=(-force-vulkan -screen-fullscreen 0 -screen-width "$W" -screen-height "$H" -logFile "$L" -shots "$S"); [ -z "$C" ] || A+=(-ogb "$C"); T0=$(date +%s)
# A private KDE screen (tools/nested.sh): the Vulkan window of a player loses its connection to Xvfb on this driver.
export TMPDIR="${OGB_TMP:-/tmp/one-good-breath}"; mkdir -p "$TMPDIR"; W=$W H=$H nice -n 19 "$R/tools/nested.sh" timeout -k 5 "${LIMIT:-300}" "$B" "${A[@]}" "$@" >/dev/null 2>&1; X=$?
grep -aE "^(SCRIPT|AUTOPILOT|OGB|SHOT|PERF|KIT)\b|Exception|^Error|\berror\b|Shader .*not supported|Crash|Assertion" "$L" | grep -avE "^\s+at |ALSA|pulse|Curl error|libcurl" | awk '!s[$0]++' | head -n "${MAX:-80}"
E1=$(grep -acE "^[A-Za-z.]*Exception(:|$)" "$L"); [ "$E1" = 0 ] || { echo "--- first exception"; grep -aE -A10 -m1 "^[A-Za-z.]*Exception(:|$)" "$L"; [ $X = 0 ] && X=1; }
echo "exit $X after $(($(date +%s) - T0)) s, $E1 exceptions, log $L"; [ $X = 0 ] && [ -z "${KEEP:-}" ] && rm -f "$L"; exit $X
