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
            // Lambdas can't read the fields of a struct.
            (Vector3I first, Vector3I size) = (First, Size);
            return from y in Enumerable.Range(0, size.Y)
                   from x in Enumerable.Range(0, size.X)
                   from z in Enumerable.Range(0, size.Z)
                   select first + new Vector3I(x, y, z);
        }
    }

    /// <summary>The smallest one that holds all these cells.</summary>
    public static BlockBox Around(IEnumerable<Vector3I> cells) => cells
        .Select(cell => new BlockBox(cell, cell))
        .Aggregate((box, cell) => new BlockBox(box.First.Min(cell.First), box.Last.Max(cell.Last)));

    public bool Contains(Vector3I cell) => cell == cell.Clamp(First, Last);

    /// <summary>Moves one side, outwards for a positive count of blocks.</summary>
    /// <param name="side">1 long, such as Vector3I.Up.</param>
    public BlockBox Grow(Vector3I side, int blocks) => side.X + side.Y + side.Z > 0
        ? this with { Last = Last + side * blocks }
        : this with { First = First + side * blocks };
}
