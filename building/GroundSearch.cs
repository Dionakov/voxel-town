using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Finds what one can build on.</summary>
public static class GroundSearch
{
    /// <summary>In blocks. More than the highest tree.</summary>
    private const int MaxDepth = 40;

    /// <summary>The first solid block from there down that isn't part of a tree. Null if there's none.</summary>
    public static Vector3I? FindBelow(IBlockSpace blocks, Vector3I from) => Enumerable.Range(0, MaxDepth)
        .Select(depth => from + depth * Vector3I.Down)
        .Where(cell => BlockRegistry.GetType(blocks.GetBlock(cell)) is { IsSolid: true, IsTreePart: false })
        .Cast<Vector3I?>()
        .FirstOrDefault();
}
