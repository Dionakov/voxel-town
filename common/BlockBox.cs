using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>A box of blocks, both corners included.</summary>
public readonly record struct BlockBox(Vector3I First, Vector3I Last)
{
    public Vector3I Size => Last - First + Vector3I.One;

    public IEnumerable<Vector3I> Cells
    {
        get
        {
            // A lambda can't read the fields of a struct, so copy them first.
            (Vector3I first, Vector3I size) = (First, Size);
            return from y in Enumerable.Range(0, size.Y)
                   from x in Enumerable.Range(0, size.X)
                   from z in Enumerable.Range(0, size.Z)
                   select first + new Vector3I(x, y, z);
        }
    }

    /// <summary>The smallest box that contains all these cells.</summary>
    public static BlockBox Around(IEnumerable<Vector3I> cells) => cells
        .Select(cell => new BlockBox(cell, cell))
        .Aggregate((box, cell) => new BlockBox(box.First.Min(cell.First), box.Last.Max(cell.Last)));

    public bool Contains(Vector3I cell) => cell == cell.Clamp(First, Last);
}
