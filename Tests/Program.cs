using Newtonsoft.Json;
using Silverpine.ModdingTools;
using SilverpineMods.CustomEnemyLoader;

int checks = 0;
void Check(bool condition, string message)
{
    if (!condition) throw new Exception("FAILED: " + message);
    checks++; Console.WriteLine("PASS: " + message);
}
void Reject(Action action, string message)
{
    bool rejected = false;
    try { action(); } catch (InvalidDataException) { rejected = true; }
    Check(rejected, message);
}

EnemyLightingChecks.Run(Check);
DebugPlacementChecks.Run(Check);
EnemyLightingChecks.CheckCompiledIntegration(Check, args.Length > 0 ? args[0] : Directory.GetCurrentDirectory());

foreach (string name in new[] { "prefab_tile_grass", "PREFAB_TILE_GRASS", "prefab_tile_grass(Clone)",
    "prefab_tile_grass (Clone)", "prefab_tile_grass (1)" })
    Check(EditorTerrainReference.IsGrassGround(name), "terrain reference accepts only base grass or its Unity copies: " + name);
foreach (string? name in new[] { "prefab_tile_grass_overgrowth", "prefab_tile_grass_overgrowth(Clone)",
    "prefab_tile_grass_overgrowth_swamp", "prefab_tile_grass_swamp", "prefab_plant_grass", "grass",
    "prefab_tile_grass (overgrowth)", "prefab_tile_grass (1) extra", "", null })
    Check(!EditorTerrainReference.IsGrassGround(name), "terrain reference rejects vegetation, variants, and ambiguous names: " + name);

Check(EditorTextLayout.Width(0, 920, 0) == 920, "text inputs have a bounded first-layout width");
Check(EditorTextLayout.Width(710, 920, 0) == 710, "text height uses the allocated width after adjacent controls");
Check(EditorTextLayout.Width(1040, 255, 0) == 255, "changing panels cannot reuse an oversized input width");
Check(EditorTextLayout.Width(20, 260, 55) == 55, "numeric inputs retain their minimum width");
Check(EditorTextLayout.Height(20, 20) == 44, "short fields retain a readable single-line box");
Check(EditorTextLayout.Height(140.2f, 80) == 143, "wrapped text grows the box to its measured content height");
Check(EditorTextLayout.Height(20, 80) == 82, "multiline fields retain their minimum writing space");
Check(EditorTextLayout.Height(500, 80) > EditorTextLayout.Height(90, 80), "longer input expands downward instead of being height-capped");
Check(EditorTextLayout.Measurement("") == "M", "empty input has a measurable line");
Check(EditorTextLayout.Measurement("first\n\n") == "first\n\nM", "trailing blank lines are counted when sizing the box");
Check(EditorTextLayout.Measurement("first\r\nsecond\r") == "first\nsecond\nM", "Windows line endings measure as single line breaks");
Check(EditorTextLayout.Measurement("unchanged") == "unchanged", "ordinary text is measured without extra characters");
Check(EditorTextLayout.InputValue("first\r\n\nlast\n", true) == "first\r\n\nlast\n", "multiline content and blank lines are preserved without measurement placeholders");
Check(EditorTextLayout.InputValue("asset\r\nname\n", false) == "assetname", "IDs and paths do not acquire stored line breaks");

var fields = new EditorNumberFields();
float fieldValue = 0.00012345678f;
Check(float.Parse(fields.Text("weight", fieldValue), System.Globalization.CultureInfo.InvariantCulture) == fieldValue,
    "small numeric fields round-trip without three-decimal truncation");
Check(!fields.Edit("weight", "NaN", (float v) => fieldValue = v) && fields.InvalidField == "weight" &&
    fields.Text("weight", fieldValue) == "NaN" && fieldValue > 0, "invalid edits block saving without corrupting the last value");
Check(fields.Edit("weight", "1.2e-5", (float v) => fieldValue = v) && fields.InvalidField == null && fieldValue == 1.2e-5f,
    "corrected exponent notation clears the validation error");
Check(!fields.Edit("offset.1.x", "120", (float _) => { }) && !fields.Edit("rolls", "2147483648", (int _) => { }),
    "out-of-range offsets and overflowing integer input are rejected");
fields.Remove("offset.1.x");
Check(fields.InvalidField == "rolls", "resetting one control does not mask an unrelated validation error");
fields.Clear();
Check(fields.InvalidField == null && fields.Text("weight", 42) == "42", "changing enemies clears stale input");

var candidates = Enumerable.Range(0, 10000).ToList();
int inspected = 0;
Check(SpawnSelection.TryDraw(candidates, n => n - 1, v => { inspected++; return v == 9998; }, out int chosen)
    && chosen == 9998 && inspected == 2 && candidates.Count == 9998,
    "a sparse spawn checks only drawn turfs, even when the first is blocked");
var pool = new List<int> { 1, 2, 3, 4 };
var drawn = new HashSet<int>();
while (SpawnSelection.TryDraw(pool, _ => 0, n => n != 3, out int pos)) drawn.Add(pos);
Check(drawn.SetEquals(new[] { 1, 2, 4 }) && pool.Count == 0, "used and blocked turfs are never drawn twice");
Check(SpawnSelection.InBounds(-1, 1, -150, 149, false) && !SpawnSelection.InBounds(-1, 1, -50, 149, false) &&
    !SpawnSelection.InBounds(0, 0, -51, 0, false), "negative tile coordinates and half-open edges match native turf bounds");
Check(SpawnSelection.InBounds(1, 1, -450, 649, true) && !SpawnSelection.InBounds(1, 1, 650, 0, true) &&
    !SpawnSelection.InBounds(int.MaxValue, 0, -100, 0, false), "dungeon bounds and extreme coordinates do not overflow");
Check(Enumerable.Range(0, 24).Where(h => SpawnSelection.InWindow(20, 5, h))
    .SequenceEqual(new[] { 0, 1, 2, 3, 4, 20, 21, 22, 23 }), "overnight window includes start but not end");
Check(SpawnSelection.CycleDay(20, 5, 3, 23) == SpawnSelection.CycleDay(20, 5, 4, 0) &&
    SpawnSelection.CycleDay(20, 5, 4, 20) == 4, "midnight does not start a second wave");
Check(SpawnSelection.InWindow(8, 10, 8) && !SpawnSelection.InWindow(8, 10, 10) &&
    SpawnSelection.CycleDay(8, 10, 0, 9) == 0, "daytime wave boundaries work on day zero");

var offsets = new VisualOffsets();
offsets.Set(1, .25f, -.4f);
var drag = offsets.Copy();
drag.Set(1, 2f, 1f);
drag.Set(0, 1f, 1f);
Check(offsets.left!.x == .25f && offsets.down == null, "cancelling a drag restores exact offsets and absent directions");
var copy = JsonConvert.DeserializeObject<VisualOffsets>(JsonConvert.SerializeObject(offsets))!;
Check(copy.Get(1).x == .25f && copy.Get(1).y == -.4f && copy.Get(0).x == 0 && copy.Get(3).y == 0,
    "per-direction offsets survive JSON and do not leak to other directions");
copy.Get(2).x = 4;
Check(copy.Get(2).x == 0, "missing directions return independent zero offsets");
Reject(() => offsets.Set(1, float.NaN, 0), "NaN cannot corrupt an existing offset");
Reject(() => offsets.Set(1, 0, float.PositiveInfinity), "infinite offsets are rejected");
Reject(() => offsets.Set(1, 101, 0), "offsets outside the supported range are rejected");
Check(offsets.Get(1).x == .25f, "invalid edits preserve the previous valid value");
foreach (float scale in new[] { .1f, .5f, 1f, 3f, 10f })
{
    const float pixels = 128, offset = .35f;
    float original = 16 / (pixels * scale);
    float shifted = VisualOffset.ShiftPivot(original, pixels, scale, offset);
    float lowerEdge = -shifted * pixels * scale / 32;
    Check(Math.Abs(lowerEdge - (-.5f + offset)) < .00001f, "tile-edge offset stays in world units at scale " + scale);
}
string[] library = { "front", "right", "back", "left" };
Check(ArtDirections.SwapLibrarySides(library).SequenceEqual(new[] { "front", "left", "back", "right" }),
    "shared Front/Right/Back/Left maps to enemy Down/Left/Up/Right");
Check(ArtDirections.SwapLibrarySides(ArtDirections.SwapLibrarySides(library)).SequenceEqual(library),
    "publishing and importing four views round-trips their orientation");

string root = Path.Combine(Path.GetTempPath(), "cel-regression-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(root);
try
{
    SharedArtLibrary.Root = Path.Combine(root, "shared", "ArtLibrary");
    byte[] png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+aE3sAAAAASUVORK5CYII=");
    var entry = SharedArtLibrary.Publish("Skeleton", "skeleton.glb", new[] { png, png, png, png });
    var same = SharedArtLibrary.Publish("Different name", "other.glb", new[] { png, png, png, png });
    Check(entry.id == same.id && same.originalName == "Skeleton", "framework deduplication retains the original art identity");
    string pack = Path.Combine(root, "pack");
    string[] local = SharedArtLibrary.CopyToPack(entry, pack);
    Check(local.Length == 4 && local.All(p => File.Exists(Path.Combine(pack, p))), "all cached views materialize in the distribution pack");
    Check(SharedArtLibrary.CopyToPack(entry, pack).SequenceEqual(local), "reusing art keeps stable local filenames");
    // Recipients have no authoring library; the copied files must remain usable.
    string authoredRoot = SharedArtLibrary.Root;
    SharedArtLibrary.Root = Path.Combine(root, "empty-recipient-library");
    Check(local.All(p => File.ReadAllBytes(Path.Combine(pack, p)).SequenceEqual(png)), "distributed images remain intact without the shared library or GLB");
    SharedArtLibrary.Root = authoredRoot;
    Reject(() => SharedArtLibrary.Resolve("../../escape.png"), "shared art prevents traversal outside its root");
    Reject(() => SharedModelSources.Resolve("../../escape.glb"), "model references prevent traversal outside their root");

    string first = Path.Combine(root, "one"), second = Path.Combine(root, "two");
    Directory.CreateDirectory(first); Directory.CreateDirectory(second);
    string a = Path.Combine(first, "Creature.glb"), b = Path.Combine(second, "Creature.glb");
    File.WriteAllBytes(a, new byte[] { 1, 2, 3 }); File.WriteAllBytes(b, new byte[] { 4, 5, 6 });
    string importedA = SharedModelSources.Import(a), importedB = SharedModelSources.Import(b);
    Check(importedA != importedB && File.ReadAllBytes(importedA).SequenceEqual(new byte[] { 1, 2, 3 }), "same-name GLBs cannot overwrite each other");
    Check(SharedModelSources.Import(importedA) == importedA, "shared models are reused without repeated hash suffixes");
    Check(!SharedModelSources.RemoveEmbeddedCopy(importedA, importedA, false) && File.Exists(importedA),
        "an authoring model can never be its own redundant embedded copy");
    Check(!SharedModelSources.RemoveEmbeddedCopy(importedA, a, false) && File.Exists(importedA),
        "a matching copy outside the shared model library cannot authorize deletion");
    string renamed = Path.Combine(root, "renamed.glb"); File.Copy(a, renamed);
    Check(SharedModelSources.Import(renamed) == importedA, "identical models from different packs share one authoring file");
    Check(!SharedModelSources.RemoveEmbeddedCopy(renamed, importedA, true) && File.Exists(renamed),
        "GLB separation preserves a source still referenced by another enemy");
    Check(!SharedModelSources.RemoveEmbeddedCopy(renamed, importedB, false) && File.Exists(renamed),
        "GLB separation preserves a source whose contents changed after import");
    Check(!SharedModelSources.RemoveEmbeddedCopy(renamed, Path.Combine(root, "missing.glb"), false) && File.Exists(renamed),
        "GLB separation requires an intact authoring copy");
    Check(SharedModelSources.RemoveEmbeddedCopy(renamed, importedA, false) && !File.Exists(renamed) && File.Exists(importedA),
        "committed separation removes only the redundant embedded copy");

    string cache = Path.Combine(pack, ".cache", "test_enemy");
    DirectionalCacheFiles.Write(cache, new[] { png, png, png, png }, "old manifest");
    bool cancelled = false;
    try { DirectionalCacheFiles.Write(cache, new[] { png, png, png, png }, "new manifest", () => throw new OperationCanceledException()); }
    catch (OperationCanceledException) { cancelled = true; }
    Check(cancelled && File.ReadAllText(Path.Combine(cache, "manifest.json")) == "old manifest", "cancelled/stale render preserves the previous complete cache");
    Check(Directory.GetDirectories(Path.GetDirectoryName(cache)!).Length == 1, "cancelled render cleans its staging files");
    DirectionalCacheFiles.Write(cache, new[] { png, png, png, png }, "new manifest");
    Check(File.ReadAllText(Path.Combine(cache, "manifest.json")) == "new manifest" && Directory.GetFiles(cache).Length == 5,
        "successful render replaces all views and the manifest together");
    Reject(() => DirectionalCacheFiles.Write(cache, new[] { png }, "bad"), "incomplete directional output cannot replace a cache");
    string folder = Path.Combine(root, "editor");
    string missingFolder = Path.Combine(root, "missing");
    int skipped = 0;
    Check(!EnemyPackFiles.Find(missingFolder, onSkipped: _ => skipped++).Any() && skipped == 1,
        "ordinary discovery reports a vanished folder and continues");
    bool incompleteScan = false;
    try { EnemyPackFiles.Find(missingFolder, true).ToArray(); }
    catch (IOException) { incompleteScan = true; }
    Check(incompleteScan, "model cleanup fails closed when it cannot verify every reference");
    Directory.CreateDirectory(folder);
    string source = Path.Combine(folder, "bosses.json"), other = Path.Combine(folder, "enemies.json");
    EnemyPackFiles.Write(source, "original", null);
    EnemyPackFiles.Write(other, "unrelated", null);
    string draft = EnemyPackFiles.DraftFor(source, "original");
    EnemyPackFiles.Write(draft, "first", null);
    EnemyPackFiles.Write(draft, "second", "first");
    Check(EnemyPackFiles.TargetFor(draft, out string? revision) == source && revision == "original" &&
        File.ReadAllText(draft) == "second", "recovery records the exact source filename and disk revision");
    string legacy = EnemyPackFiles.TargetFor(Path.Combine(folder, "enemies.enemy-draft"), out string? legacyRevision);
    void Conflict(Action action, string message)
    {
        try { action(); } catch (IOException) { Check(true, message); return; }
        Check(false, message);
    }
    Conflict(() => EnemyPackFiles.Write(legacy, "from draft", legacyRevision), "legacy draft cannot overwrite existing enemies.json");
    Check(File.ReadAllText(other) == "unrelated", "an unrelated pack remains byte-for-byte intact");
    EnemyPackFiles.Write(source, "changed", revision);
    Conflict(() => EnemyPackFiles.TargetFor(draft, out _), "draft rejects recovery into externally modified pack");
    Conflict(() => EnemyPackFiles.Write(source, "lost update", revision), "stale editor refuses to overwrite a disk change");
    Check(!Directory.EnumerateFiles(folder, "*.tmp").Any(), "failed and successful saves clean temporary files");
    string cache2 = cache + "_second";
    var changes = new[] { new DirectionalCacheFiles.Change(cache, new[] { png, png, png, png }, "next"),
        new DirectionalCacheFiles.Change(cache2, new[] { png, png, png, png }, "next2") };
    Conflict(() => DirectionalCacheFiles.Commit(changes, () => EnemyPackFiles.Write(source, "lost update", revision)),
        "a JSON write failure aborts a multi-enemy cache commit");
    Check(!Directory.Exists(cache2) && File.ReadAllText(Path.Combine(cache, "manifest.json")) == "new manifest" &&
        File.ReadAllText(source) == "changed", "cache rollback restores old views, removes new views and preserves the JSON");
    DirectionalCacheFiles.Commit(changes, () => EnemyPackFiles.Write(source, "saved", "changed"));
    Check(File.ReadAllText(Path.Combine(cache2, "manifest.json")) == "next2" &&
        File.ReadAllText(Path.Combine(cache, "manifest.json")) == "next" && File.ReadAllText(source) == "saved",
        "saving multiple caches and JSON commits the same revision");
    Reject(() => DirectionalCacheFiles.Commit(new[] { changes[0], changes[0] }, () => { }),
        "duplicate cache targets are rejected and rolled back");
    Check(EnemyPackFiles.Find(pack).All(path => !path.Contains(".cache")) &&
        EnemyPackFiles.Find(folder).Count() == 2 && EnemyPackFiles.Find(folder, true).Count() == 3,
        "pack discovery prunes cache manifests and includes drafts only for the editor");
}
finally { Directory.Delete(root, recursive: true); } // Only the fresh GUID test directory above.
Console.WriteLine($"{checks} regression checks passed.");
