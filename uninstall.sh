#!/bin/bash
# Removes the Pace Notes mod. Pass --all to also remove BepInEx.
set -euo pipefail
GAME_DIR="${GAME_DIR:-$HOME/Library/Application Support/Steam/steamapps/common/artofrally}"
rm -rf "$GAME_DIR/BepInEx/plugins/ArtOfRallyPaceNotes"
echo "Removed the Pace Notes mod."
if [ "${1:-}" = "--all" ]; then
  rm -rf "$GAME_DIR/BepInEx" "$GAME_DIR/run_bepinex.sh" "$GAME_DIR/libdoorstop.dylib" \
         "$GAME_DIR/.doorstop_version" "$GAME_DIR/changelog.txt"
  echo "Removed BepInEx. Also clear the Launch Options in Steam."
fi
