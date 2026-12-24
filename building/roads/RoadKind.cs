using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>What villagers can build along a way that the player draws.</summary>
/// <param name="Height">Of its blocks, from the feet of who walks there: -1 is in the ground.</param>
/// <param name="Width">In blocks.</param>
public sealed record RoadKind(string Name, StringName BlockKey, int Height, int Width)
{
    public static readonly RoadKind Paved = new("Road", "paving", Height: -1, Width: 2);

    public static readonly IReadOnlyList<RoadKind> All = [Paved];

    public BlockType Block => BlockRegistry.GetByKey(BlockKey);

    /// <summary>The cells side by side at each step of the way.</summary>
    public IEnumerable<Vector3I> Lanes =>
        from z in Enumerable.Range(0, Width)
        from x in Enumerable.Range(0, Width)
        select new Vector3I(x, 0, z);
}
