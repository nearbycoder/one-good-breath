#!/bin/bash
# Renders every note and noise of the game into unity/Assets/OGB/Resources/Audio, then checks it.
#   audio/build.sh            everything (about half a minute)     audio/build.sh sfx [prefix]     audio/build.sh music [p0..p4 finale letgo credits title]     audio/build.sh check
# Needs clang++ (or g++) and an ffmpeg with libvorbis. The title cut for the trailer goes to audio/title.ogg and does not ship in the game.
set -euo pipefail
H="$(cd "$(dirname "$0")" && pwd)"; O="$H/../unity/Assets/OGB/Resources/Audio"; T="${OGB_AUDIO_TMP:-${TMPDIR:-/tmp}/ogb-audio}"; mkdir -p "$T"/{bin,music,sfx} "$O"; CXX="$(command -v clang++ || command -v g++)"; W="${1:-all}"; shift || true
for f in music sfx check; do [ "$T/bin/$f" -nt "$H/$f.cpp" ] && [ "$T/bin/$f" -nt "$H/synth.h" ] || "$CXX" -O3 -ffast-math -march=native -std=c++20 -w "$H/$f.cpp" -o "$T/bin/$f"; done
enc() { ffmpeg -v error -y -i "$1" -map_metadata -1 -fflags +bitexact -flags:a +bitexact -c:a libvorbis -q:a "$3" "$2"; }; export -f enc
if [ "$W" = all ] || [ "$W" = sfx ]; then rm -f "$T"/sfx/*.wav; "$T/bin/sfx" "$T/sfx" "$@"; for f in "$T"/sfx/*.wav; do echo "$f $O/$(basename "$f" .wav).ogg 1.5"; done | xargs -P 8 -L 1 bash -c 'enc "$@"' _; fi
if [ "$W" = all ] || [ "$W" = music ]; then rm -f "$T"/music/*.wav; [ $# -gt 0 ] || set -- p0 p1 p2 p3 p4 finale letgo credits title; printf '%s\n' "$@" | xargs -P 8 -I{} "$T/bin/music" {} "$T/music"
  for f in "$T"/music/*.wav; do n="$(basename "$f" .wav)"; [ "$n" = title ] && echo "$f $H/title.ogg 6" || echo "$f $O/$n.ogg 0.5"; done | xargs -P 8 -L 1 bash -c 'enc "$@"' _; fi
BAD=0; for f in "$O"/*.ogg; do n="$(basename "$f" .ogg)"; r=$(ffprobe -v error -show_entries stream=sample_rate -of csv=p=0 "$f"); l=0; case "$n" in m_letgo|m_credits) ;; m_*|amb_*|breath|sing|turn|furnace) l=1;; esac; ffmpeg -v error -i "$f" -af "pan=stereo|c0=c0|c1=$([ "$(ffprobe -v error -show_entries stream=channels -of csv=p=0 "$f")" = 2 ] && echo c1 || echo c0)" -f f32le - | "$T/bin/check" "$n" "$r" $l || BAD=$((BAD + 1)); done > "$T/check.txt"
grep -e '<--' "$T/check.txt" || true; echo "$(ls "$O"/*.ogg | wc -l) clips, $(du -cb "$O"/*.ogg | tail -1 | cut -f1) bytes, $BAD with a complaint (all numbers in $T/check.txt)"
