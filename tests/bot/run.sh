#!/bin/bash
# Balance bot and unit tests for the rules. Needs only the .NET that ships inside Unity.
#   tests/bot/run.sh            unit tests, then three players from new game to credits; exit code 1 on any failure
#   tests/bot/run.sh careful    one player with the full timeline        tests/bot/run.sh unit | glass out.html | dials | retime (bends Rules/Prices.cs to the plan in Retime.cs) | balance (writes docs/BALANCE.md)
R="$(cd "$(dirname "$0")/../.." && pwd)"; U="${UNITY_DATA:-$HOME/Unity/Hub/Editor/7000.0.0b2/Editor/Data}"; S="$U/DotNetSdk"; N="$S/dotnet"
C=$(ls -d "$S"/sdk/*/Roslyn/bincore/csc.dll | tail -1); FW=$(ls -d "$S"/shared/Microsoft.NETCore.App/* | tail -1); V=$(basename "$FW")
O=$(mktemp -d "${TMPDIR:-/tmp}/ogb-bot.XXXX"); trap 'rm -rf "$O"' EXIT; export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_TieredPGO=1
REF=(); for f in "$FW"/System*.dll "$FW"/netstandard.dll "$FW"/mscorlib.dll; do case "$f" in *Native*) ;; *) REF+=("-r:$f");; esac; done
"$N" "$C" -nologo -nostdlib+ -noconfig -optimize+ -target:exe -langversion:preview -nowarn:0169,0414,0649,1701,1702 -out:"$O/bot.dll" "${REF[@]}" "$R"/unity/Assets/OGB/Rules/*.cs "$R"/tests/bot/*.cs || exit 1
echo "{\"runtimeOptions\":{\"tfm\":\"net${V%%.*}.0\",\"framework\":{\"name\":\"Microsoft.NETCore.App\",\"version\":\"$V\"},\"configProperties\":{\"System.Globalization.Invariant\":true}}}" > "$O/bot.runtimeconfig.json"
[[ "${1:-}" = tune || "${1:-}" = retime ]] && { M="$1"; shift; "$N" exec "$O/bot.dll" "$M" "$R/unity/Assets/OGB/Rules/Prices.cs" "$@"; exit; }
[ "${1:-}" = balance ] && { "$N" exec "$O/bot.dll" balance "$R/docs/BALANCE.md"; exit $?; }
"$N" exec "$O/bot.dll" "$@"
