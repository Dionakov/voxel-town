using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>What villagers can build along a way that the player draws.</summary>
/// <param name="Height">Of its blocks, from the feet of who walks there: -1 is in the ground.</param>
/// <param name="Width">In blocks.</param>
public sealed record RoadKind(string Name, StringName BlockKey, int Height, int Width, bool AvoidsChests = false)
{
    public static readonly RoadKind Paved = new("Road", "paving", Height: -1, Width: 2);
    /// <summary>Minecarts unload at the first chest beside them, so rails keep away from the chests on their way.</summary>
    public static readonly RoadKind Railway = new("Rails", Rails.BlockKey, Height: 0, Width: 1, AvoidsChests: true);

    public static readonly IReadOnlyList<RoadKind> All = [Paved, Railway];

    public BlockType Block => BlockRegistry.GetByKey(BlockKey);

    /// <summary>The cells side by side at each step of the way.</summary>
    public IEnumerable<Vector3I> Lanes =>
        from z in Enumerable.Range(0, Width)
        from x in Enumerable.Range(0, Width)
        select new Vector3I(x, 0, z);
}
