#!/bin/bash
# Cuts the trailer from numbered clips of the real game and its own music. Needs ffmpeg and nothing else.
#   site/trailer.sh [music file]        writes build/trailer.mp4, then run site/build_media.sh
# Clips: build/clips/01.mp4, 02.mp4, ... in story order (names may go on: 03-square.mp4). Six to eleven of them, any size, any sound; at least 5 s each.
# Music: first argument, or build/clips/music.wav, or audio/title.ogg (the trailer cut), or the longest piece in the game. The last clip gets the longest hold.
# Cards: build/clips/cards.txt if it exists, else the four below. One per line: "clip number|text", or "clip number|text|height" with 0 the top and 1 the bottom (.80 if left out).
set -euo pipefail
# The graphics card encodes when it can; HW=0 uses x264 (slower, a little finer).
VA=/dev/dri/renderD128; if [ "${HW:-1}" = 1 ] && ffmpeg -v quiet -y -vaapi_device $VA -f lavfi -i color=s=640x360:d=0.2 -vf format=nv12,hwupload -c:v h264_vaapi -f null - </dev/null; then H=(-vaapi_device $VA); PF=nv12,hwupload; E=(-c:v h264_vaapi -rc_mode VBR -b:v 7M -maxrate 10M -bufsize 14M -profile:v high -g 120)
else H=(); PF=yuv420p; E=(-c:v libx264 -preset medium -crf 20 -maxrate 9M -bufsize 18M -profile:v high -g 120); fi
cd "$(dirname "$0")/.."; C=build/clips; T=build/trailer-work; rm -rf $T; mkdir -p $T; LEN="${LEN:-40}"; FONT=unity/Assets/OGB/Resources/Fonts/Display.ttf; LOGO=press/logo.png
mapfile -t A < <(ls $C/[0-9][0-9]*.mp4 2>/dev/null | sort); N=${#A[@]}; [ "$N" -ge 3 ] || { echo "need at least three numbered clips in $C, found $N"; exit 1; }
M="${1:-}"; [ -n "$M" ] || for f in $C/music.* build/music.* audio/title.ogg; do [ -f "$f" ] && M="$f" && break; done; [ -n "$M" ] || M=$(find audio unity/Assets/OGB/Resources/Audio -type f \( -name '*.wav' -o -name '*.ogg' -o -name '*.mp3' \) -size +400k -printf '%s %p\n' 2>/dev/null | sort -rn | head -1 | cut -d' ' -f2-); [ -n "$M" ] || { echo "no music found"; exit 1; }
CARDS=("1|The moon fell down." "2|You blow glass." "3|Start small." "$N|let go."); [ -f $C/cards.txt ] && mapfile -t CARDS < <(grep '|' $C/cards.txt)
# Every clip gets the same share, the last one half as much again, and a second and a half of name at the end.
END=2.6; SHARE=$(awk "BEGIN{printf \"%.3f\", ($LEN-$END)/($N+.5)}")
i=0; : > $T/list.txt; for f in "${A[@]}"; do i=$((i+1)); D=$SHARE; [ $i = "$N" ] && D=$(awk "BEGIN{printf \"%.3f\", $SHARE*1.5}"); L=$(ffprobe -v error -show_entries format=duration -of csv=p=0 "$f"); D=$(awk "BEGIN{print ($D<$L)?$D:$L}"); S=$(awk "BEGIN{s=($L-$D)*.6; printf \"%.3f\", (s>0)?s:0}")
  VF="scale=1920:1080:force_original_aspect_ratio=increase:flags=lanczos,crop=1920:1080,fps=60,scale=out_range=tv"
  for c in "${CARDS[@]}"; do [ "${c%%|*}" = $i ] || continue; X="${c#*|}"; Y=.80; [[ "$X" == *"|"* ]] && { Y="${X##*|}"; X="${X%|*}"; }; echo -n "$X" > $T/card$i.txt; VF="$VF,drawtext=fontfile=$FONT:textfile=$T/card$i.txt:fontsize=76:fontcolor=0xFBF2E0:x=(w-tw)/2:y=h*$Y:shadowcolor=0x000000AA:shadowx=0:shadowy=3:alpha='if(lt(t,.35),0,if(lt(t,.75),(t-.35)/.4,if(lt(t,$D-.45),1,max(0,($D-.05-t)/.4))))'"; done
  [ $i = 1 ] && VF="$VF,fade=in:0:30"; [ $i = "$N" ] && VF="$VF,fade=out:st=$(awk "BEGIN{print $D-.5}"):d=0.5"
  ffmpeg "${H[@]}" -v error -y -ss "$S" -i "$f" -t "$D" -an -vf "$VF,format=$PF" "${E[@]}" $T/$i.mp4; echo "file '$i.mp4'" >> $T/list.txt; echo "$i $(basename "$f") from ${S}s for ${D}s"; done
# The name, on black, over the last note.
if [ -f $LOGO ]; then ffmpeg "${H[@]}" -v error -y -f lavfi -i "color=0x0b0908:s=1920x1080:r=60:d=$END" -loop 1 -i $LOGO -filter_complex "[1]scale=1000:-1,format=rgba,fade=in:st=0:d=0.6:alpha=1[l];[0][l]overlay=(W-w)/2:(H-h)/2:shortest=1,fade=out:st=$(awk "BEGIN{print $END-.6}"):d=0.6,format=$PF" -t $END "${E[@]}" $T/end.mp4
else ffmpeg "${H[@]}" -v error -y -f lavfi -i "color=0x0b0908:s=1920x1080:r=60:d=$END" -vf "drawtext=fontfile=$FONT:text='One Good Breath':fontsize=130:fontcolor=0xFBF2E0:x=(w-tw)/2:y=(h-th)/2,fade=in:st=0:d=0.5,format=$PF" "${E[@]}" $T/end.mp4; fi; echo "file 'end.mp4'" >> $T/list.txt
TOTAL=$(for f in $T/[0-9]*.mp4 $T/end.mp4; do ffprobe -v error -show_entries format=duration -of csv=p=0 $f; done | awk '{s+=$1} END {print s}')
ffmpeg -v error -y -f concat -safe 0 -i $T/list.txt -stream_loop -1 -i "$M" -map 0:v -map 1:a -t "$TOTAL" -af "loudnorm=I=-15:TP=-1.5:LRA=11,afade=in:d=0.4,afade=out:st=$(awk "BEGIN{print $TOTAL-2}"):d=2" -c:v copy -c:a aac -b:a 192k -ar 48000 -movflags +faststart build/trailer.mp4
rm -rf $T; echo "build/trailer.mp4 ${TOTAL}s $(du -h build/trailer.mp4 | cut -f1), music: $(basename "$M")"
