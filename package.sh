#!/bin/bash
# Builds the mod and creates release zips for macOS and Windows in release/.
set -euo pipefail
cd "$(dirname "$0")"
./build.sh
VERSION=$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' ArtOfRallyPaceNotes.csproj)
rm -rf release && mkdir -p release/stage-mac/tools release/stage-win/tools

# macOS
cp -R dist/ArtOfRallyPaceNotes release/stage-mac/
cp install.sh uninstall.sh README.md LICENSE release/stage-mac/
cp tools/make_voices.sh tools/voice_phrases.txt release/stage-mac/tools/
(cd release/stage-mac && zip -qr "../ArtOfRallyPaceNotes-$VERSION-mac.zip" . -x '.DS_Store')

# Windows (CRLF line endings for scripts and text)
cp -R dist/ArtOfRallyPaceNotes release/stage-win/
cp install.bat install.ps1 uninstall.ps1 README.md LICENSE release/stage-win/
cp tools/make_voices.ps1 tools/voice_phrases.txt release/stage-win/tools/
find release/stage-win \( -name '*.ps1' -o -name '*.txt' -o -name '*.md' -o -name 'LICENSE' -o -name '*.csv' \) -print0 |
  xargs -0 perl -pi -e 's/\r?\n/\r\n/'
(cd release/stage-win && zip -qr "../ArtOfRallyPaceNotes-$VERSION-windows.zip" . -x '.DS_Store')

rm -rf release/stage-mac release/stage-win
ls -la release
