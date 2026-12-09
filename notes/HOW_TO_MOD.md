# Flight of Nova — Modding Workflow

## 1. Verify BepInEx loads

1. Launch the game from Steam as usual (no special launch options needed).
2. Open `<game>/BepInEx/LogOutput.log`. A successful run contains lines like:

```
[Info   : BepInEx] BepInEx 5.4.23.6 ...
[Info   : NovaExplorerPlugin] Nova Explorer v1.0.0 loaded into BepInEx.
[Info   : NovaExplorerPlugin] Harmony patches applied.
[Info   : NovaExplorerPlugin] [scene] '<scene name>' — N root object(s)
...
[Info   : NovaExplorerPlugin] [Patch] vk.Start ran — player/save manager initialized.
```

3. If `LogOutput.log` never appears, the doorstop didn't trigger:
   - `winhttp.dll` and `doorstop_config.ini` must sit next to `FlightOfNova.exe`
     (`setup.sh` / `setup.ps1` put them there).
   - Launch through Steam/Proton — the doorstop hooks the Windows loader, so launching the
     exe some other way may skip it.
   - Check `doorstop_config.ini` has `enabled = true`.

Optional: a live log window instead of a file — set `Logging.Console.Enabled = true` in
`BepInEx.cfg` (or launch with `--enable-console`). Note: BepInEx 5's console is a **log
viewer only**, not a code REPL — that's what the Poke window and patches are for.

## 2. The Poke window (live variable poking)

Toggle with **F1** in game (the plugin also logs a warning and falls back to config if the
game disables Unity's legacy input — it uses Rewired). Config fallback: after the first run,
edit `BepInEx/config/com.jader467.novaexplorer.cfg` → `[Window] Open = true`.

Usage:

- **Name mode**: substring match on GameObject names — good for finding scene objects
  (UI panels, the ship, the star map…).
- **Type mode**: matches type names across all loaded assemblies. Try:
  - `vk` → the player/save manager instance
  - `PlayerBasicDataSet` → your save-slot data objects
  - `StarSystemData`, `MapData`, `VesselControlConfig` → other readable data types
- Click a result → its field list appears, **including private fields**.
  Editable values: numbers, bools (`true`/`false`/`1`/`0`), strings, enums (by name,
  case-insensitive), Vector3 (`1, 2, 3`). **Apply edits** writes them live via reflection.
- **Dump selected to log** writes the object's full state to `LogOutput.log` — the easiest
  way to explore an unfamiliar object.

Example sessions:

1. *Who is managing my save?* Type-search `vk`, click the instance, dump to log → see
   `playersDataSet`, `playerDataSet`, campaign progress, etc.
2. *Poke player stats?* Type-search `PlayerBasicDataSet`, edit `playerName`, `playerGrade`,
   or a `moon_*_Unlocked` flag, Apply. Caveat: game logic may re-validate or overwrite
   values, and changes only persist to disk when the game saves.
3. *What's in this scene?* The plugin already logs every scene's root objects + components
   to `LogOutput.log` as scenes load — read that first, it tells you what to poke.

## 3. Reading the game's code

```bash
./tools/decompile.sh                          # once, to populate decompiled/ (git-ignored)
grep -rn "playerDataSet" decompiled/ | head   # find usages
less decompiled/vk.cs                         # read a type
grep -rln "class .*Manager" decompiled/ | head
```

- Obfuscated classes still have readable *field/method* names in many cases — search for
  behavior (`"Save"`, `"Load"`, `"Unlock"`, numeric constants) rather than type names.
- Data classes (`PlayerBasicDataSet`, `StarSystemData`, …) are fully readable — start there.
- For GUI browsing: dnSpyEx / ILSpy on `Assembly-CSharp.dll`.

## 4. Writing and rebuilding patches

Edit `plugin/Patches.cs`, then rebuild:

```bash
./build.sh          # Linux
.\build.ps1         # Windows
```

Manual equivalent: `dotnet build plugin -c Release -p:GameDir=/path/to/FlightOfNova`.
Restart the game to pick up changes. Patch patterns:

```csharp
[HarmonyPatch(typeof(vk), "jak")]        // type + method (private is fine)
[HarmonyPostfix]
private static void MyPostfix(vk __instance)
{
    // __instance        = the object the method runs on
    // other method params are injected by name
    // __result          = return value (postfix only; set it to change the result)
    // AccessTools.Field(typeof(X), "privateField").GetValue(__instance);  // read private
    // AccessTools.Field(...).SetValue(__instance, value);                 // write private
    // return false;     // prefix only: skip the original method entirely
}
```

`Patches.cs` already contains two working examples (observe `vk.Start`, read the active save
slot after `vk.jak`) and a commented template for behavior changes.

## 5. Troubleshooting

- **Plugin not showing in log**: check `BepInEx/plugins/NovaExplorer.dll` exists; look for
  `[Error : BepInEx]` lines in `LogOutput.log`.
- **Patch target not found after a game update**: obfuscated names changed → re-run
  `tools/decompile.sh` and update `Patches.cs`. The plugin catches patch failures and keeps
  loading, so one stale patch won't brick the rest.
- **Game crashes with mods on**: remove DLLs from `BepInEx/plugins/` and relaunch. Full
  disable: set `enabled = false` in `doorstop_config.ini` (or delete `winhttp.dll`).
- **Saves**: back up the save folder (see GAME_MAP.md) before poking anything save-related.
- **Game itself crashes**: check `Player.log` in the save folder and any `mono_crash.*`
  blobs in the game directory.

## 6. Direct Proton launch (optional)

Steam launch is recommended (Steamworks/BiscuitManager needs Steam running). If you ever want
a manual launch:

```bash
STEAM_COMPAT_DATA_PATH="<Steam>/steamapps/compatdata/1069190" \
"<Steam>/steamapps/common/Proton - Experimental/proton" run \
"<game>/FlightOfNova.exe"
```

(Proton versions live under `steamapps/common`; use the one your Steam is configured with.)