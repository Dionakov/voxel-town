using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Finds the ground below a position, ignoring trees.</summary>
public static class GroundSearch
{
    /// <summary>How far down to search, in blocks. It is more than the height of the highest tree.</summary>
    private const int MaxDepth = 40;

    /// <summary>The first solid block at or below the position that isn't part of a tree. Null if there is none.</summary>
    public static Vector3I? FindBelow(IBlockSpace blocks, Vector3I from) => Enumerable.Range(0, MaxDepth)
        .Select(depth => from + depth * Vector3I.Down)
        .Where(cell => BlockRegistry.GetType(blocks.GetBlock(cell)) is { IsSolid: true, IsTreePart: false })
        .Cast<Vector3I?>()
        .FirstOrDefault();
}
