#!/bin/bash
# Installs BepInEx (macOS) and the Pace Notes mod into art of rally, and generates the voice pack.
# Usage: ./install.sh                         (from a release zip, or after ./build.sh)
#        GAME_DIR=/path/to/artofrally ./install.sh
set -euo pipefail
cd "$(dirname "$0")"

GAME_DIR="${GAME_DIR:-$HOME/Library/Application Support/Steam/steamapps/common/artofrally}"
BEPINEX_ZIP_NAME="BepInEx_macos_universal_5.4.23.6.zip"
BEPINEX_URL="https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.6/$BEPINEX_ZIP_NAME"
BEPINEX_SHA256="2e711e21f6570da964fce4654b1976500dbe043f61778bce0008500078564638"

[ -d "$GAME_DIR/artofrally.app" ] || { echo "art of rally not found at: $GAME_DIR (set GAME_DIR=...)" >&2; exit 1; }

# Plugin files: release layout (next to this script) or a local build (dist/).
SRC="ArtOfRallyPaceNotes"
[ -f "$SRC/ArtOfRallyPaceNotes.dll" ] || SRC="dist/ArtOfRallyPaceNotes"
[ -f "$SRC/ArtOfRallyPaceNotes.dll" ] || { echo "ArtOfRallyPaceNotes.dll not found. Run ./build.sh first." >&2; exit 1; }

if [ ! -f "$GAME_DIR/BepInEx/core/BepInEx.Preloader.dll" ]; then
  ZIP="vendor/$BEPINEX_ZIP_NAME"
  if [ ! -f "$ZIP" ]; then
    ZIP="$(mktemp -d)/$BEPINEX_ZIP_NAME"
    echo "Downloading BepInEx..."
    curl -fsSL "$BEPINEX_URL" -o "$ZIP"
  fi
  echo "$BEPINEX_SHA256  $ZIP" | shasum -a 256 -c - >/dev/null || { echo "BepInEx checksum mismatch" >&2; exit 1; }
  unzip -oq "$ZIP" -d "$GAME_DIR"
  echo "Installed BepInEx into $GAME_DIR"
else
  echo "BepInEx already installed, leaving it as is."
fi

# Point the launcher script at the game bundle and make sure macOS will load the injector.
sed -i '' 's|^executable_name=".*"|executable_name="artofrally.app"|' "$GAME_DIR/run_bepinex.sh"
chmod +x "$GAME_DIR/run_bepinex.sh"
xattr -dr com.apple.quarantine "$GAME_DIR/libdoorstop.dylib" "$GAME_DIR/run_bepinex.sh" "$GAME_DIR/BepInEx" 2>/dev/null || true

PLUGIN_DIR="$GAME_DIR/BepInEx/plugins/ArtOfRallyPaceNotes"
mkdir -p "$PLUGIN_DIR"
# Copy without deleting, so custom asset/config/voice sets you added are kept.
cp -R "$SRC/" "$PLUGIN_DIR/"
# v1 shipped the Noormarkku demo in the default set, where it overrides the generator. It now lives
# in the "demo" set; remove the old copy only if it is the unmodified demo file.
LEGACY="$PLUGIN_DIR/PaceNoteConfigs/default/finland_noormarkku.csv"
if [ -f "$LEGACY" ] && cmp -s "$LEGACY" "$SRC/PaceNoteConfigs/demo/finland_noormarkku.csv"; then
  rm "$LEGACY"
fi
echo "Installed mod to: $PLUGIN_DIR"

# Voice pack, generated with macOS's own text-to-speech (kept if you already have one).
VOICE_DIR="$PLUGIN_DIR/VoicePacks/default"
if ! ls "$VOICE_DIR"/*.wav >/dev/null 2>&1; then
  tools/make_voices.sh "$VOICE_DIR" || echo "Could not generate the voice pack; notes will still show on screen." >&2
else
  echo "Voice pack already present, keeping it."
fi

cat <<MSG

Last step (one time): in Steam, right-click art of rally > Properties > General,
and paste this into "Launch Options":

  "$GAME_DIR/run_bepinex.sh" %command%

Then start the game from Steam. Press Ctrl+F10 (or Cmd+F10; add fn on Mac keyboards)
for the Pace Notes settings. Log: $GAME_DIR/BepInEx/LogOutput.log
MSG
