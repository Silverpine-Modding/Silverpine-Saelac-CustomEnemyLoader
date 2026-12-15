#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace SilverpineMods.CustomEnemyLoader;

internal static class EnemyPackFiles
{
    private const string DraftSuffix = ".enemy-draft";

    internal static IEnumerable<string> Find(string root, bool includeDrafts = false,
        Action<string>? onSkipped = null)
    {
        var pending = new Stack<DirectoryInfo>();
        pending.Push(new DirectoryInfo(root));
        while (pending.Count != 0)
        {
            DirectoryInfo folder = pending.Pop();
            FileSystemInfo[] entries;
            try { entries = folder.GetFileSystemInfos(); }
            catch (Exception error) when (onSkipped != null && error is IOException or UnauthorizedAccessException)
            {
                onSkipped($"Cannot inspect enemy folder '{folder.FullName}': {error.Message}");
                continue;
            }
            foreach (FileSystemInfo entry in entries)
            {
                if ((entry.Attributes & FileAttributes.ReparsePoint) != 0)
                {
                    // Reference checks must fail closed before any model cleanup.
                    if (onSkipped == null) throw new IOException("Cannot verify linked path " + entry.FullName);
                    onSkipped("Skipping linked enemy pack path: " + entry.FullName);
                    continue;
                }
                if (entry is DirectoryInfo child)
                {
                    if (!child.Name.Equals(".cache", StringComparison.OrdinalIgnoreCase))
                        pending.Push(child);
                }
                else if (entry.Extension.Equals(".json", StringComparison.OrdinalIgnoreCase) ||
                         (includeDrafts && entry.Extension.Equals(DraftSuffix, StringComparison.OrdinalIgnoreCase)))
                    yield return entry.FullName;
            }
        }
    }

    // Keep the original filename and revision even if packId changes or multiple
    // JSON files share a folder. The draft itself remains ordinary pack JSON.
    internal static string DraftFor(string source, string original)
    {
        using var hash = SHA256.Create();
        string revision = BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(original)), 0, 12)
            .Replace("-", "");
        return source + "." + revision + DraftSuffix;
    }

    internal static string TargetFor(string draft, out string? expected)
    {
        string stem = draft.Substring(0, draft.Length - DraftSuffix.Length);
        string source = Path.ChangeExtension(stem, null);
        expected = null;
        if (!source.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            return stem + ".json"; // New and legacy drafts must never overwrite an existing file.
        if (!File.Exists(source))
            throw new IOException("The original pack was removed. Recover the draft to a new JSON file.");
        expected = File.ReadAllText(source);
        if (!DraftFor(source, expected).Equals(draft, StringComparison.OrdinalIgnoreCase))
            throw new IOException("The original pack changed since this draft was created. Review both files before recovering.");
        return source;
    }

    internal static void Write(string path, string json, string? expected)
    {
        string temp = Path.Combine(Path.GetDirectoryName(path)!, Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            File.WriteAllText(temp, json);
            if (expected == null) File.Move(temp, path);
            else
            {
                if (!File.Exists(path) || File.ReadAllText(path) != expected)
                    throw new IOException(Path.GetFileName(path) + " changed on disk. Reload before saving.");
                File.Replace(temp, path, null);
            }
        }
        finally
        {
            if (File.Exists(temp)) File.Delete(temp);
        }
    }
}
