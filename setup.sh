#!/usr/bin/env bash
# Installs BepInEx 5.4.23.6 (win_x64) into the Flight of Nova folder.
# Flight of Nova is a Windows game — on Linux it runs through Proton, and this
# same Windows BepInEx build works there (doorstop injection via winhttp.dll).
#
# Usage: ./setup.sh [path-to-FlightOfNova]
set -euo pipefail
cd "$(dirname "$0")"
source tools/find-gamedir.sh

GAME_DIR="$(find_game_dir "${1:-}")" || {
  echo "Could not find Flight of Nova." >&2
  echo "Export NOVA_GAME_DIR=/path/to/FlightOfNova (or pass it as the first argument) and re-run." >&2
  exit 1
}
echo "Game folder: $GAME_DIR"

if [ ! -f "$GAME_DIR/FlightOfNova_Data/Managed/Assembly-CSharp.dll" ]; then
  echo "ERROR: '$GAME_DIR' does not look like a Flight of Nova install." >&2
  exit 1
fi

if [ -f "$GAME_DIR/BepInEx/core/BepInEx.dll" ]; then
  echo "BepInEx is already installed - nothing to do."
else
  VERSION="5.4.23.6"
  URL="https://github.com/BepInEx/BepInEx/releases/download/v${VERSION}/BepInEx_win_x64_${VERSION}.zip"
  TMP_ZIP="$(mktemp /tmp/BepInEx_XXXXXX.zip)"
  trap 'rm -f "$TMP_ZIP"' EXIT
  echo "Downloading BepInEx ${VERSION} (win_x64)..."
  curl -fL --retry 3 -o "$TMP_ZIP" "$URL"
  echo "Extracting into $GAME_DIR ..."
  unzip -q -o "$TMP_ZIP" -d "$GAME_DIR"
fi

mkdir -p "$GAME_DIR/BepInEx/plugins"
echo
echo "Setup complete."
echo "Next: ./build.sh, then launch the game and watch BepInEx/LogOutput.log"