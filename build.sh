#!/bin/bash
# Builds the Pace Notes mod for macOS and stages it in dist/ArtOfRallyPaceNotes.
# Usage: ./build.sh            (uses the default Steam install location)
#        GAME_DIR=/path/to/artofrally ./build.sh
set -euo pipefail
cd "$(dirname "$0")"

GAME_DIR="${GAME_DIR:-$HOME/Library/Application Support/Steam/steamapps/common/artofrally}"
BEPINEX_ZIP="vendor/BepInEx_macos_universal_5.4.23.6.zip"
BEPINEX_URL="https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.6/BepInEx_macos_universal_5.4.23.6.zip"
BEPINEX_SHA256="2e711e21f6570da964fce4654b1976500dbe043f61778bce0008500078564638"

if ! command -v dotnet >/dev/null 2>&1; then
  if [ -x "$HOME/.dotnet/dotnet" ]; then
    export DOTNET_ROOT="$HOME/.dotnet" PATH="$HOME/.dotnet:$PATH"
  else
    echo "The .NET SDK is required. Install it with:" >&2
    echo "  curl -sSL https://dot.net/v1/dotnet-install.sh | bash -s -- --channel 8.0" >&2
    exit 1
  fi
fi
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1

if [ ! -d "$GAME_DIR/artofrally.app" ]; then
  echo "art of rally not found at: $GAME_DIR (set GAME_DIR=...)" >&2
  exit 1
fi

if [ ! -f "$BEPINEX_ZIP" ]; then
  echo "Downloading BepInEx..."
  mkdir -p vendor
  curl -fsSL "$BEPINEX_URL" -o "$BEPINEX_ZIP"
fi
echo "$BEPINEX_SHA256  $BEPINEX_ZIP" | shasum -a 256 -c - >/dev/null
if [ ! -f vendor/BepInEx/BepInEx/core/BepInEx.dll ]; then
  rm -rf vendor/BepInEx
  unzip -q "$BEPINEX_ZIP" -d vendor/BepInEx
fi

dotnet build ArtOfRallyPaceNotes.csproj -c Release -p:GameDir="$GAME_DIR" -o build/out

rm -rf dist/ArtOfRallyPaceNotes
mkdir -p dist/ArtOfRallyPaceNotes
cp build/out/ArtOfRallyPaceNotes.dll dist/ArtOfRallyPaceNotes/
cp -R PaceNoteAssets PaceNoteConfigs VoicePacks dist/ArtOfRallyPaceNotes/
find dist -name .DS_Store -delete
echo "Built: $(pwd)/dist/ArtOfRallyPaceNotes"
