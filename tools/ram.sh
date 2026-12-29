#!/usr/bin/env bash
# A working copy of the Unity project in memory. ram.sh push|pull|dev [method args...]
# push: repo sources -> copy. pull: what the editor made (metas, settings, scene) -> repo. dev: push, then build the Linux test player.
set -euo pipefail
R=$(cd "$(dirname "$0")/.." && pwd); W=${OGB_RAM:-/dev/shm/ogb-main}; mkdir -p "$W"
X=(--exclude=/Library --exclude=/Temp --exclude=/Logs --exclude=/obj --exclude=/UserSettings --exclude='*.gen.csproj' --exclude='*.tmp' --exclude=NuGet.config --exclude=global.json)
push() { rsync -a --delete "${X[@]}" "$R/unity/" "$W/unity/"; }
pull() { rsync -a "${X[@]}" --include='*/' --include='*.meta' --include='/Assets/OGB/Settings/**' --include='/Assets/OGB/Resources/Refs.asset' --include='/Assets/OGB/Resources/UI/Panel.asset' --include='/Assets/OGB/Main.unity' --include='/Assets/*.asset' --include='/ProjectSettings/**' --include='/Packages/**' --exclude='*' --prune-empty-dirs "$W/unity/" "$R/unity/"; }
case ${1:-dev} in
  push) push;; pull) pull;;
  try) push; OGB_OUT=$R/build OGB_ROOT=$R PROJ=$W/unity DISP=${DISP:-161} LOG=$W/try.log bash "$R/tools/unity.sh" "$2" -buildTarget Linux64;;
  dev) push; OGB_OUT=$R/build OGB_ROOT=$R PROJ=$W/unity DISP=${DISP:-161} LOG=$W/dev.log bash "$R/tools/unity.sh" ShaderCheck.Dev -buildTarget Linux64 && pull;;
esac
