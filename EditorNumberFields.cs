#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;

namespace SilverpineMods.CustomEnemyLoader;

// IMGUI calls the same controls repeatedly for layout and repaint. Keep only
// active edits, and never round-trip a displayed value through the parser.
internal sealed class EditorNumberFields
{
    private readonly Dictionary<string, string> edits = new();
    private readonly HashSet<string> invalid = new();
    internal string? InvalidField
    {
        get { foreach (string key in invalid) return key; return null; }
    }

    internal string Text(string key, int value) =>
        edits.TryGetValue(key, out var text) ? text : value.ToString(CultureInfo.InvariantCulture);
    internal string Text(string key, float value) =>
        edits.TryGetValue(key, out var text) ? text : value.ToString("R", CultureInfo.InvariantCulture);

    internal bool Edit(string key, string text, Action<int> assign)
    {
        edits[key] = text;
        if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
        {
            invalid.Add(key);
            return false;
        }
        invalid.Remove(key);
        assign(parsed);
        return true;
    }

    internal bool Edit(string key, string text, Action<float> assign)
    {
        edits[key] = text;
        if (!float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed) ||
            float.IsNaN(parsed) || float.IsInfinity(parsed) ||
            (key.StartsWith("offset.", StringComparison.Ordinal) && Math.Abs(parsed) > 100f))
        {
            invalid.Add(key);
            return false;
        }
        invalid.Remove(key);
        assign(parsed);
        return true;
    }

    internal void Remove(string key) { edits.Remove(key); invalid.Remove(key); }
    internal void Clear() { edits.Clear(); invalid.Clear(); }
}
