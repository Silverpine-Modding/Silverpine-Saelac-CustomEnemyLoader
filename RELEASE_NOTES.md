# Custom Enemy Loader 1.4.6

Created by **Saelac and ChatGPT**.

## Requirements

- Silverpine 1.7.3 and BepInEx 5.
- **[ModdingTools 1.13.1 or newer](https://github.com/Silverpine-Modding/Silverpine-Saelac-Modding-Tools/releases) is required.** ModdingTools is distributed separately.
- Custom Item Loader is optional, for selecting its registered items in enemy loot pools.

## Changes since 1.4.5

- Fixed **Spawn Prefab** leaving custom enemies inactive. Debug placement now activates and registers each custom clone without changing the prefab template or other mods' prefabs.
- Debug bosses keep their combat and music but cannot record or clear a configured boss's defeat or block its spawn. The separation persists across save/reload. Debug timed variants are independent of wave schedules.
- Verified the placement callback both with and without Salt Extra Debug's placement hook. No updates to other mods are required.

## Changes in 1.4.5

- Random spawns draw without sorting the tile. Dungeon rules match concrete dungeon types. Boss and timed checks use the live enemy registry; timed waves can retry when every turf is occupied.
- Defeats are recorded before the death fade. Loading an older world clears stale boss and wave history, and the old-save ability fallback restores custom attacks.
- The editor checks disk revisions, keeps separate recovery drafts per JSON, and commits pending GLB views alongside the pack. Failed writes roll back the affected views.
- Reduced GLB readback and thumbnail work. Damaged authoring caches can regenerate. Custom sprites retain their placement in water.
- Improved numeric precision, drag cancellation, spawn ID generation, passive wandering, custom audio fallback, projectile cleanup, custom item lookup and quality updates. Added validation for conflicting IDs, invalid values and excessive loot/bubble counts.

Existing JSON packs, distributed directional PNG caches, disabled markers, and saved enemy prefab names remain compatible. Recipients do not need an authoring GLB when the pack includes its complete four-view cache.

## Installation

Close Silverpine, install the required ModdingTools version, then extract the ZIP into `BepInEx/plugins/CustomEnemyLoader/`. Alternatively, replace only `CustomEnemyLoader.dll` in that folder.

The ZIP contains the plugin DLL, README, release notes, and an example JSON definition. It does not include ModdingTools, game assemblies, personal packs, configuration files, or debug symbols. The example requires its own artwork/audio and is not an installed enemy pack.

Keep your existing packs under `BepInEx/config/CustomEnemyLoader/` and restart the game after updating.

## Verification

- Release build passed with zero warnings and zero errors.
- Automated checks cover file transactions, numeric editing, spawning, lighting, offsets and compiled hook signatures against the installed game.
- Live gameplay, GPU rendering and frame-time profiling have not been tested for this build.
- No installed pack JSON or artwork files were edited.
