#nullable enable
using System;
using System.Collections.Generic;
using System.IO;

namespace SilverpineMods.CustomEnemyLoader;

internal static class DirectionalCacheFiles
{
    private static readonly string[] Names = { "down", "left", "up", "right" };

    // Stage the complete cache before replacing a previous release. If the swap fails,
    // restore the original directory; never leave a mixture of old and new directions.
    internal static void Write(string cache, byte[][] pngs, string manifest, Action? ensureCurrent = null)
        => Commit(new[] { new Change(cache, pngs, manifest) }, () => { }, ensureCurrent);

    internal sealed class Change
    {
        internal readonly string Target;
        internal readonly byte[][] Pngs;
        internal readonly string Manifest;
        internal Change(string cache, byte[][] pngs, string manifest)
        {
            Target = Path.GetFullPath(cache);
            Pngs = pngs;
            Manifest = manifest;
        }
    }

    // Keep previous views until the pack JSON is safely replaced. A failed
    // later cache or JSON write must roll back all the earlier swaps too.
    internal static void Commit(IEnumerable<Change> changes, Action save, Action? ensureCurrent = null)
    {
        var backups = new Stack<(string target, string? backup)>();
        var targets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            foreach (Change change in changes)
            {
                if (!targets.Add(change.Target))
                    throw new InvalidDataException("Two enemies have the same cache folder: " + change.Target);
                backups.Push((change.Target, Swap(change, ensureCurrent)));
            }
            save();
        }
        catch
        {
            foreach (var pair in backups)
            {
                TryRemove(pair.target);
                if (pair.backup != null) Directory.Move(pair.backup, pair.target);
            }
            throw;
        }
        foreach (var pair in backups)
            if (pair.backup != null) TryRemove(pair.backup);
    }

    private static string? Swap(Change change, Action? ensureCurrent)
    {
        byte[][] pngs = change.Pngs;
        if (pngs.Length != 4) throw new InvalidDataException("A directional cache requires four PNGs.");
        string target = change.Target;
        string parent = Path.GetDirectoryName(target) ?? throw new InvalidDataException("Cache needs a parent directory.");
        Directory.CreateDirectory(parent);
        string stage = target + ".render-" + Guid.NewGuid().ToString("N");
        string backup = target + ".previous-" + Guid.NewGuid().ToString("N");
        Directory.CreateDirectory(stage);
        bool replaced = false;
        try
        {
            for (int i = 0; i < 4; i++) File.WriteAllBytes(Path.Combine(stage, Names[i] + ".png"), pngs[i]);
            File.WriteAllText(Path.Combine(stage, "manifest.json"), change.Manifest);
            ensureCurrent?.Invoke();
            if (Directory.Exists(target)) { Directory.Move(target, backup); replaced = true; }
            try { Directory.Move(stage, target); }
            catch
            {
                if (replaced) Directory.Move(backup, target);
                throw;
            }
            return replaced ? backup : null;
        }
        finally { TryRemove(stage); }
    }

    private static void TryRemove(string directory)
    {
        try { if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}
