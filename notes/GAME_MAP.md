# Flight of Nova — Game Map

## The basics

| Fact | Value |
|---|---|
| Game | Flight of Nova (Steam app 1069190), by Aerovery Lab |
| Engine | Unity **6000.2.15f1**, **Mono** backend (not IL2CPP) |
| Game code | `<game>/FlightOfNova_Data/Managed/Assembly-CSharp.dll` (~7.1 MB, readable .NET assembly) |
| Runtime | Windows exe; on Linux it runs through **Proton** |
| Obfuscation | Partial (GUPS.Obfuscator): many classes/methods have short meaningless names (`vk`, `xs`, `rf`, `bbje`…). Data classes and several managers keep readable names. |

`<game>` = your Flight of Nova install folder, e.g. `<Steam>/steamapps/common/FlightOfNova`.
The `setup`/`build` scripts in this repo locate it automatically; override with `NOVA_GAME_DIR`.

Mono backend is the good news: the game code is plain IL, so everything can be decompiled and
patched with Harmony. No metadata decryption needed (that's an IL2CPP thing).

## Repo layout

```
flight-of-nova-mods/
├── README.md
├── setup.sh / setup.ps1     <- locate game, install BepInEx 5.4.23.6
├── build.sh / build.ps1     <- build the plugin into <game>/BepInEx/plugins/
├── tools/
│   ├── find-gamedir.sh/.ps1 <- shared game-folder detection
│   └── decompile.sh         <- regenerate decompiled/ locally (not committed)
├── plugin/                  <- NovaExplorer starter plugin source (dotnet build)
└── notes/
    ├── GAME_MAP.md          <- this file
    ├── HOW_TO_MOD.md        <- workflow guide
    └── classes.txt          <- all 1612 type names in Assembly-CSharp.dll
```

`decompiled/` is deliberately **not** committed (it's derived from the game's proprietary DLLs).
Run `tools/decompile.sh` to regenerate it locally, then grep/browse it. For comfortable
interactive browsing, open `Assembly-CSharp.dll` in **dnSpyEx** or **ILSpy** instead.

## Key types (verified by reading the decompiled code)

| Type | What it is |
|---|---|
| `vk` | **Player/save manager** MonoBehaviour. Fields: `playersDataSet[3]` (save slots), `playerDataSet` (active slot), `bbjd` (slot index), campaign progress. `jak()` selects the active slot; `Start()` grabs an `rf` component. |
| `PlayerBasicDataSet` | Per-slot save data (ScriptableObject). Readable private fields: `playerName`, `playerGrade`, `shipCrashs`, `platformLandings`, `hatchDockings`, `moon_*_Unlocked` flags, `rogueModeUnlocked`, … |
| `xs` | Star-system map controller: `StarSystemData_Body[]`, orbit sliders, `sideralTimeScale`. |
| `BiscuitManager` | Singleton wrapping Steamworks integration. |
| `rf` | Component fetched in `vk.Start` (purpose unclear — read `decompiled/rf.cs`). |
| `StarSystemData`, `CareerMissionData`, `MapData`, `VesselControlConfig` | Readable data classes — good first reads. |

Because of obfuscation, short names (`vk`, `xs`, …) can change between game updates.
Re-decompile after an update and re-check your patches.

## Save files

- Formats: BinaryFormatter (`.pso`), JsonUtility, PlayerPrefs.
- **Windows / Proton:** `<Steam>/steamapps/compatdata/1069190/pfx/drive_c/users/steamuser/AppData/LocalLow/Aerovery Lab_/FlightOfNova/`
  (that's the game's `Application.persistentDataPath` inside the Proton prefix)
- Native Linux runs may instead use `~/.config/unity3d/Aerovery Lab_/FlightOfNova/`.
- Files include: `BasicUserDat_*.pso`, `CareerDat_player_*.pso`, `QMissionStageStatus_player_*.pso`,
  `CareerMissionsData`, `MapPlayerData_330`, `UDate`, plus `Player.log` (Unity's own log).
- **Back this folder up before experimenting with save-related poking.**

## Modding setup (what the scripts install)

- BepInEx **5.4.23.6** (win_x64) extracted into the game root: doorstop via `winhttp.dll` +
  `doorstop_config.ini` (`enabled = true`), `BepInEx/core/`, `BepInEx/plugins/`.
- Verified: the game's `UnityPlayer.dll` imports `WINHTTP.dll`, so the doorstop triggers
  under Proton — BepInEx loads when the game starts.
- Starter plugin **NovaExplorer** (`plugin/`, GUID `com.jader467.novaexplorer`) builds to
  `BepInEx/plugins/NovaExplorer.dll`.
- All plugin output goes to `<game>/BepInEx/LogOutput.log`.