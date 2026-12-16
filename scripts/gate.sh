#!/usr/bin/env bash
# Runs the pure-logic tests, then builds and packages the mod when tModLoader is installed.
set -euo pipefail
cd "$(dirname "$0")/.."
dotnet format whitespace . --folder --verify-no-changes
dotnet run --project tests
tml=${TML_DIR:-$HOME/.local/share/Steam/steamapps/common/tModLoader}
if [[ ! -f $tml/tMLMod.targets ]]; then
  echo "tModLoader not found at $tml: skipped the mod build"
  exit 0
fi
# Package into a repo-local save directory so the build never writes to your own tModLoader data.
save=$PWD/.tml-save
dotnet build GravekeeperNPC/GravekeeperNPC.csproj -p:TmlDir="$tml" "-p:ExtraBuildModFlags=-tmlsavedirectory $save"
mkdir -p dist
cp "$save/Mods/GravekeeperNPC.tmod" dist/gravekeeper-npc.tmod
echo "packaged dist/gravekeeper-npc.tmod"
