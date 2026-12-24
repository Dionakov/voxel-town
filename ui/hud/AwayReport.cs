using System;
using System.Collections.Generic;
using System.Linq;

namespace VoxelTown;

/// <summary>Describes how the stock of a town changed while the player was away.</summary>
public static class AwayReport
{
    private const int MaxItems = 4;

    /// <summary>A text such as "40 more Bread, 12 fewer Wheat". It only mentions the largest changes.</summary>
    /// <param name="changes">How much the stock of each item changed. Items without a change must be left out.</param>
    public static string Describe(IReadOnlyDictionary<ItemDefinition, int> changes)
    {
        IEnumerable<string> largest = changes
            .OrderByDescending(change => Math.Abs(change.Value))
            .Take(MaxItems)
            .Select(change => $"{Math.Abs(change.Value)} {(change.Value > 0 ? "more" : "fewer")} {change.Key.DisplayName}");
        return string.Join(", ", largest);
    }
}
