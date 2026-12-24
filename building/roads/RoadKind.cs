using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>A kind of road that the player can draw and villagers can build.</summary>
/// <param name="Height">The height of its blocks compared with the feet of someone who walks on it. -1 means that the blocks replace the ground.</param>
/// <param name="Width">How many blocks wide it is.</param>
public sealed record RoadKind(string Name, StringName BlockKey, int Height, int Width, bool AvoidsChests = false)
{
    public static readonly RoadKind Paved = new("Road", "paving", Height: -1, Width: 2);
    /// <summary>Rails avoid the chests on their way, because a minecart unloads at the first chest beside the rails.</summary>
    public static readonly RoadKind Railway = new("Rails", Rails.BlockKey, Height: 0, Width: 1, AvoidsChests: true);

    public static readonly IReadOnlyList<RoadKind> All = [Paved, Railway];

    public BlockType Block => BlockRegistry.GetByKey(BlockKey);

    /// <summary>The offsets of the cells that the road covers at each step of the way.</summary>
    public IEnumerable<Vector3I> Lanes =>
        from z in Enumerable.Range(0, Width)
        from x in Enumerable.Range(0, Width)
        select new Vector3I(x, 0, z);
}
