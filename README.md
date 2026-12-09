# flight-of-nova-mods

BepInEx modding toolkit for **Flight of Nova** (Steam app 1069190) — Unity 6000.2, Mono backend.

The starter plugin **NovaExplorer** gives you:

- **Scene logging** — every scene's root objects + components are written to `BepInEx/LogOutput.log` as they load.
- **Example Harmony patches** on the game's player/save manager (obfuscated class `vk`), reading private save data (`PlayerBasicDataSet`).
- **An in-game poke window (F1)** — search any loaded object by name or type, view all its fields (including private ones), and edit them live.

## Requirements

- Flight of Nova installed via Steam (runs natively on Windows, or through Proton on Linux)
- [.NET SDK](https://dotnet.microsoft.com/download) (any recent version) to build the plugin
- Windows: if the game is under `Program Files`, run the scripts as Administrator

## Quickstart

### Linux (Proton)

```bash
./setup.sh      # locate the game folder, install BepInEx 5.4.23.6
./build.sh      # build NovaExplorer.dll into <game>/BepInEx/plugins/
```

Launch the game from Steam, then watch `<game>/BepInEx/LogOutput.log`. Press **F1** in game for the poke window.

### Windows

```powershell
.\setup.ps1
.\build.ps1
```

If auto-detection misses your install: `export NOVA_GAME_DIR=/path/to/FlightOfNova`
(or `.\setup.ps1 -Override C:\path\to\FlightOfNova`).

## Reading the game's code

The game is partially obfuscated (short names like `vk`, `xs`), but data classes keep readable
names. Run `./tools/decompile.sh` to regenerate `decompiled/` locally (not committed — it is
derived from the game's proprietary DLLs), then grep/browse it, or open
`FlightOfNova_Data/Managed/Assembly-CSharp.dll` in dnSpyEx/ILSpy.

## Docs

- [`notes/GAME_MAP.md`](notes/GAME_MAP.md) — engine facts, key classes, save-file locations, obfuscation notes
- [`notes/HOW_TO_MOD.md`](notes/HOW_TO_MOD.md) — poking variables, writing patches, troubleshooting
- [`notes/classes.txt`](notes/classes.txt) — every type name in `Assembly-CSharp.dll`

## Caveats

- The game re-obfuscates names on updates — short class names in `plugin/Patches.cs` may break; re-decompile and update.
- Back up your save folder before poking anything save-related (path in `notes/GAME_MAP.md`).

## Acknowledgements

This mod was created with the assistance of **Qwen4-35B-A3B** (an AI language model),
used solely for the purpose of building this mod — helping decipher the game's internals,
write the plugin code, and put together the tooling. The game, its code, and every
discovery about it belong to Aerovery Lab and the Flight of Nova community.
Special thanks to Qwen4-35B-A3B for the assistance that made this project possible.

Author: jader467
License: [MIT](LICENSE) — Copyright (c) 2026 BioSynthArt Studios