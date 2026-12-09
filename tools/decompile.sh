#!/usr/bin/env bash
# Regenerates decompiled/ — readable game source for studying and grepping.
# The output is NOT committed (see .gitignore): it is derived from the game's
# proprietary Assembly-CSharp.dll, so every user regenerates it locally.
#
# Usage: ./tools/decompile.sh [path-to-FlightOfNova]
set -euo pipefail
cd "$(dirname "$0")/.."
source tools/find-gamedir.sh

GAME_DIR="$(find_game_dir "${1:-}")" || {
  echo "Could not find Flight of Nova." >&2
  echo "Export NOVA_GAME_DIR=/path/to/FlightOfNova (or pass it as the first argument) and re-run." >&2
  exit 1
}

# dotnet may be a user-local install (~/.dotnet) rather than on PATH
if ! command -v dotnet >/dev/null 2>&1 && [ -x "$HOME/.dotnet/dotnet" ]; then
  export DOTNET_ROOT="$HOME/.dotnet"
  export PATH="$HOME/.dotnet:$PATH"
fi
if ! command -v dotnet >/dev/null 2>&1; then
  echo "ERROR: .NET SDK not found. Install it from https://dotnet.microsoft.com/download" >&2
  exit 1
fi

# ilspycmd 8.2 targets .NET 6; roll forward so it runs on newer runtimes.
export DOTNET_ROLL_FORWARD=LatestMajor
if [ -z "${DOTNET_ROOT:-}" ] && [ -x "$HOME/.dotnet/dotnet" ]; then
  export DOTNET_ROOT="$HOME/.dotnet"
  export PATH="$DOTNET_ROOT:$DOTNET_ROOT/tools:$PATH"
fi

if ! command -v ilspycmd >/dev/null 2>&1; then
  echo "Installing ilspycmd 8.2.0.7535 (newer ilspycmd versions cannot read this assembly)..."
  dotnet tool install --global ilspycmd --version 8.2.0.7535
  export PATH="$HOME/.dotnet/tools:$PATH"
fi

DLL="$GAME_DIR/FlightOfNova_Data/Managed/Assembly-CSharp.dll"
echo "Decompiling $DLL ..."
ilspycmd -p -o decompiled "$DLL" || {
  echo "Note: the project decompiler sometimes crashes near the end; most files are still written."
  echo "For individual missing types: ilspycmd -t <TypeName> \"$DLL\""
}

echo "Done. Decompiled sources are in ./decompiled (git-ignored)."