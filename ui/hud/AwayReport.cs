using System;
using System.Collections.Generic;
using System.Linq;

namespace VoxelTown;

/// <summary>Tells the player what the town did without them.</summary>
public static class AwayReport
{
    private const int MaxItems = 4;

    /// <summary>"While you were away: 40 more Bread, 12 fewer Wheat". The largest changes only.</summary>
    /// <param name="changes">Of the stock, without zeros.</param>
    public static string Describe(IReadOnlyDictionary<ItemDefinition, int> changes)
    {
        IEnumerable<string> largest = changes
            .OrderByDescending(change => Math.Abs(change.Value))
            .Take(MaxItems)
            .Select(change => $"{Math.Abs(change.Value)} {(change.Value > 0 ? "more" : "fewer")} {change.Key.DisplayName}");
        return $"While you were away: {string.Join(", ", largest)}";
    }
}
