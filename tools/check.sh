#!/bin/bash
# Compiles every C# file of the game against Unity's assemblies in a few seconds, without starting an editor.
#   tools/check.sh          rules, game and editor code        tools/check.sh rules    only the rules
R="$(cd "$(dirname "$0")/.." && pwd)"; D="$HOME/Unity/Hub/Editor/7000.0.0b2/Editor/Data"; N="$D/DotNetSdk/dotnet"; C=$(ls -d "$D"/DotNetSdk/sdk/*/Roslyn/bincore/csc.dll | tail -1); A="$R/unity/Assets/OGB"; L="$R/unity/Library/ScriptAssemblies"
O=$(mktemp -d "${TMPDIR:-/tmp}/ogb-check.XXXX"); trap 'rm -rf "$O"' EXIT; export DOTNET_CLI_TELEMETRY_OPTOUT=1
NS=(); for f in "$D"/NetStandard/ref/2.1.0/*.dll; do NS+=("-r:$f"); done; [ ${#NS[@]} -gt 0 ] || for f in $(find "$D/NetStandard" "$D/UnityReferenceAssemblies" -name netstandard.dll | head -1); do NS+=("-r:$f"); done
ENG=(); for f in "$D"/Managed/UnityEngine/UnityEngine.*.dll; do ENG+=("-r:$f"); done; EDT=(); for f in "$D"/Managed/UnityEngine/UnityEditor.*.dll; do EDT+=("-r:$f"); done
PKG=(); for f in "$L"/Unity.*.dll "$L"/UnityEngine.UI.dll; do [ -f "$f" ] && [[ "$f" != *.Editor* ]] && PKG+=("-r:$f"); done; PKE=(); for f in "$L"/Unity.*Editor*.dll; do [ -f "$f" ] && PKE+=("-r:$f"); done
go() { local out="$1"; shift; "$N" "$C" -nologo -nostdlib+ -noconfig -target:library -langversion:preview -unsafe -nowarn:0169,0414,0649,0067,0108,0618,1701,1702,0436 -out:"$O/$out" "$@" 2>&1 | grep -E "error|warning CS0162" | sed "s#$R/##g" | sort -u | head -${MAX:-60}; [ -f "$O/$out" ] && echo "ok $out" || { echo "FAILED $out"; return 1; }; }
mapfile -t F < <(find "$A/Rules" -name '*.cs'); go OGB.Rules.dll "${NS[@]}" "${F[@]}" || exit 1; [ "${1:-}" = rules ] && exit
mapfile -t F < <(find "$A/Game" -name '*.cs'); go OGB.dll -define:UNITY_7000_0_OR_NEWER "${NS[@]}" "${ENG[@]}" "${PKG[@]}" -r:"$O/OGB.Rules.dll" "${F[@]}" || exit 1
mapfile -t F < <(find "$A/Editor" -name '*.cs'); [ ${#F[@]} = 0 ] || go OGB.Editor.dll -define:UNITY_EDITOR,UNITY_7000_0_OR_NEWER "${NS[@]}" "${ENG[@]}" "${EDT[@]}" "${PKG[@]}" "${PKE[@]}" -r:"$O/OGB.Rules.dll" -r:"$O/OGB.dll" "${F[@]}"
