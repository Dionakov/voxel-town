using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>What a save keeps about the minecarts.</summary>
/// <param name="Loads">What each one carries, by the position of its block.</param>
public sealed record MinecartsState(int CarriedCount, IReadOnlyDictionary<Vector3I, IReadOnlyList<SavedStack>> Loads)
{
    public Godot.Collections.Dictionary Export() => new()
    {
        ["carried"] = CarriedCount,
        // The same shape as chests: things at a position.
        ["loads"] = new ChestsState(Loads).Export(),
    };

    public static MinecartsState Import(Godot.Collections.Dictionary data) => new(
        data.GetValueOrDefault("carried", 0),
        ChestsState.Import(data.GetValueOrDefault("loads", new Godot.Collections.Dictionary())).Contents);
}
