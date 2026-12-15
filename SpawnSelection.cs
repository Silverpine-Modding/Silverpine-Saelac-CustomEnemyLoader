#nullable enable
using System;
using System.Collections.Generic;

namespace SilverpineMods.CustomEnemyLoader;

internal static class SpawnSelection
{
    // Each draw is uniform over the remaining candidates. Test occupancy only
    // for drawn positions; rejected/used positions can never be drawn again.
    internal static bool TryDraw<T>(List<T> candidates, Func<int, int> randomIndex,
        Predicate<T> allowed, out T position)
    {
        while (candidates.Count != 0)
        {
            int index = randomIndex(candidates.Count);
            int last = candidates.Count - 1;
            position = candidates[index];
            candidates[index] = candidates[last];
            candidates.RemoveAt(last);
            if (allowed(position)) return true;
        }
        position = default!;
        return false;
    }

    internal static bool InBounds(int tileX, int tileY, int x, int y, bool dungeon)
    {
        // Same half-open bounds as Silverpine's Turfs.GetWorldTileTurfs.
        long dx = x - (long)tileX * 100, dy = y - (long)tileY * 100;
        int radius = dungeon ? 550 : 50;
        return dx >= -radius && dx < radius && dy >= -radius && dy < radius;
    }

    internal static bool InWindow(int start, int end, int hour) =>
        start < end ? hour >= start && hour < end : hour >= start || hour < end;

    internal static int CycleDay(int start, int end, int day, int hour) =>
        start > end && hour < end ? day - 1 : day;
}
