#!/bin/bash
# Generates a voice pack with macOS's built-in text-to-speech.
# Usage: tools/make_voices.sh <output-folder> [voice] [words-per-minute]
#   e.g. tools/make_voices.sh VoicePacks/default Daniel 215
# List voices with: say -v '?'
set -euo pipefail
OUT="$1"
VOICE="${2:-Daniel}"
RATE="${3:-215}"
PHRASES="$(dirname "$0")/voice_phrases.txt"

if ! say -v '?' | grep -q "^${VOICE} "; then
  echo "Voice '$VOICE' not installed, using the system default voice." >&2
  VOICE=""
fi

mkdir -p "$OUT"
count=0
while IFS='|' read -r key text; do
  case "$key" in ''|\#*) continue ;; esac
  say ${VOICE:+-v "$VOICE"} -r "$RATE" --file-format=WAVE --data-format=LEI16@22050 -o "$OUT/$key.wav" "$text"
  count=$((count + 1))
done < "$PHRASES"
echo "Generated $count voice clips in $OUT${VOICE:+ (voice: $VOICE)}"
