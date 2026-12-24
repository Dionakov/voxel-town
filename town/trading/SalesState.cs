using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>What a save keeps about the goods that are marked for sale.</summary>
public sealed record SalesState(IReadOnlyList<string> ItemIds)
{
    public Godot.Collections.Dictionary Export() =>
        new() { ["items"] = new Godot.Collections.Array(ItemIds.Select(itemId => (Variant)itemId)) };

    public static SalesState Import(Godot.Collections.Dictionary data) =>
        new(data.GetValueOrDefault("items", new Godot.Collections.Array()).Select(itemId => itemId.AsString()).ToList());
}
