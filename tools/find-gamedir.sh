#!/usr/bin/env bash
# Shared helper (sourced by setup.sh / build.sh / tools/decompile.sh).
#
#   find_game_dir [override-path]
#
# Prints the Flight of Nova install directory, or returns 1 if not found.
# Search order: $NOVA_GAME_DIR, the override argument, default Steam roots,
# extra libraries from libraryfolders.vdf, then a shallow scan of /mnt and /media.

find_game_dir() {
  local override="${1:-}"
  local candidate root p

  for candidate in "${NOVA_GAME_DIR:-}" "$override"; do
    if [ -n "$candidate" ] && [ -d "$candidate" ]; then
      echo "$candidate"
      return 0
    fi
  done

  local roots=(
    "$HOME/.local/share/Steam/steamapps"
    "$HOME/.steam/steam/steamapps"
    "$HOME/.steam/root/steamapps"
  )

  # Extra libraries registered in Steam's libraryfolders.vdf
  local extra
  extra=$(
    for vdf in "$HOME/.local/share/Steam/steamapps/libraryfolders.vdf" \
               "$HOME/.steam/steam/steamapps/libraryfolders.vdf"; do
      [ -f "$vdf" ] && grep -oE '"/[^"]+"' "$vdf" | tr -d '"'
    done | grep -E '^/' | sort -u
  )
  while IFS= read -r p; do
    [ -n "$p" ] && roots+=("$p/steamapps")
  done <<< "$extra"

  for root in "${roots[@]}"; do
    candidate="$root/common/FlightOfNova"
    if [ -d "$candidate" ]; then
      echo "$candidate"
      return 0
    fi
  done

  # Last resort: shallow scan of common secondary mounts (external drives, /mnt, /media)
  local base
  for base in /mnt/* /media/*/*; do
    for candidate in "$base/steamapps/common/FlightOfNova" \
                     "$base"/*/steamapps/common/FlightOfNova; do
      if [ -d "$candidate" ]; then
        echo "$candidate"
        return 0
      fi
    done
  done

  return 1
}