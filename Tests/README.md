# Enemy Loader regression checks

Run from the game workspace:

```powershell
dotnet build "Plugin Development/CustomEnemyLoader/CustomEnemyLoader.csproj" -c Release
dotnet run --project "Plugin Development/CustomEnemyLoader/Tests/RegressionChecks.csproj" -c Release
```

The checks exercise text-box sizing and newline preservation, production offset math/serialization, direction interchange,
the ModdingTools shared art file protocol, pack independence from authoring files,
model deduplication and collision handling, safe embedded-source removal,
traversal rejection, transactional cache replacement/cancellation, multi-cache
rollback after a failed JSON write, revision-aware drafts, stale edit rejection,
numeric precision, invalid input, spawn selection, and overnight wave timing.
The compiled checks also compare Harmony hook targets, parameter names and field
types with the installed game. The placement tests use stand-in game objects
and the real activation, boss defeat, and v1 serialization code. These checks
do not run Harmony or launch Unity.
All fixtures use a fresh GUID temporary directory.
The host links the framework's pure file implementations for testing; the actual
plugin references the installed ModdingTools assembly and does not embed them.

Optional hook integration test: run `Tests/Run-DebugPlacement.ps1` after building
the loader. It uses the existing Salt Extra Debug test Mono host (not the game
process) and applies the compiled loader's hook to Silverpine's actual placement
callback. If Salt Extra Debug is installed it also applies that mod's placement
hook and checks the resulting instructions. Unity engine internal calls are
unavailable in this host; it inspects the patched code, not a rendered scene.
For an in-game check use a disposable save: place a normal and a boss prefab,
save/reload, kill the debug boss, then visit the configured boss location.
Confirm the real boss still appears and that killing it records a normal defeat.

Lighting checks exercise the production material-assignment helper with narrow
Unity stand-ins (including destroyed-object null behavior). Compiled-assembly
checks verify that all enemy visual modes pass through it and that the installed
game uses the same native diffuse resource. Run from the workspace root, or pass
the workspace path after `--`. These checks do not simulate GPU lighting.

Manual lighting checks: compare custom single-image, directional-image, and
cached-GLB enemies in daylight, darkness, and near a lantern. Include a clone
whose original sprite is unlit; check boss/timed spawns and a save/reload too.
Native enemy visuals and editor previews must remain unchanged. Existing caches
should work without regeneration.

Manual text checks: paste a long paragraph into the scene description, add blank
lines with Enter, and delete text again. Confirm the box grows/shrinks and pushes
the clone/HP controls down without horizontal overflow. Test a long asset path
beside Browse too; it must wrap without gaining stored line breaks. Discard all
test changes.

Manual in-game checks: open through ModdingTools, visit every tab, switch preview
directions, drag/nudge/reset offsets, cancel a drag/picker with Escape, switch away
from unsaved edits, import an existing shared entry, and build a GLB while changing
selection to confirm cancellation. Do not save test edits into a released pack.
Use a disposable pack to verify that building then discarding preserves the
previous cache, and that saving updates all four views. Test a scaled enemy
entering water, passage between tiles with a blocked arrival point, a one-time
boss killed before saving, and a timed wave through midnight and save/reload.
Check that an older save without plugin state doesn't inherit the first world's
defeated bosses. Check passive wandering after a failed flee and auto/explicit
tiers on a multi-component item.
