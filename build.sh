#!/usr/bin/env bash
# Builds the NovaExplorer plugin and deploys it into the game's BepInEx/plugins folder.
#
# Usage: ./build.sh [path-to-FlightOfNova]
set -euo pipefail
cd "$(dirname "$0")"
source tools/find-gamedir.sh

GAME_DIR="$(find_game_dir "${1:-}")" || {
  echo "Could not find Flight of Nova." >&2
  echo "Export NOVA_GAME_DIR=/path/to/FlightOfNova (or pass it as the first argument) and re-run." >&2
  exit 1
}

if [ ! -f "$GAME_DIR/BepInEx/core/BepInEx.dll" ]; then
  echo "BepInEx is not installed in '$GAME_DIR' - run ./setup.sh first." >&2
  exit 1
fi

# dotnet may be a user-local install (~/.dotnet) rather than on PATH
if ! command -v dotnet >/dev/null 2>&1 && [ -x "$HOME/.dotnet/dotnet" ]; then
  export DOTNET_ROOT="$HOME/.dotnet"
  export PATH="$HOME/.dotnet:$PATH"
fi
if ! command -v dotnet >/dev/null 2>&1; then
  echo "ERROR: .NET SDK not found. Install it from https://dotnet.microsoft.com/download" >&2
  exit 1
fi

dotnet build plugin -c Release -p:GameDir="$GAME_DIR"

echo
echo "Deployed to: $GAME_DIR/BepInEx/plugins/"
echo "Launch the game, then check: $GAME_DIR/BepInEx/LogOutput.log"