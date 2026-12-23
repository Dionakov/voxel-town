using System.Collections.Generic;
using System;
using Godot;

namespace VoxelTown;

/// <summary>
/// The blocks a resource node covers: the anchor at the lowest corner (smallest x, y and z),
/// fillers in the rest of the Size box.
/// </summary>
public static class NodeFootprint
{
    public static readonly Vector3I Size = new Vector3I(2, 2, 2);

    public static IReadOnlyList<Vector3I> GetCells(Vector3I anchor)
    {
        List<Vector3I> cells = [];
        for (int y = 0; y < Size.Y; y++)
        {
            for (int z = 0; z < Size.Z; z++)
            {
                for (int x = 0; x < Size.X; x++)
                {
                    cells.Add(anchor + new Vector3I(x, y, z));
                }
            }
        }
        return cells;
    }

    /// <summary>
    /// The anchor whose footprint contains blockPosition, or null. GetBlock(Vector3i) -> int.
    /// Nodes are always far apart, so the first anchor found is the right one.
    /// </summary>
    public static Vector3I? FindAnchor(Vector3I blockPosition, Func<Vector3I, BlockId> getBlock)
    {
        BlockId blockId = getBlock(blockPosition);
        if (!BlockRegistry.IsNodePart(blockId))
            return null;
        if (blockId != BlockId.NodeFiller)
            return blockPosition;
        for (int y = 0; y < Size.Y; y++)
        {
            for (int z = 0; z < Size.Z; z++)
            {
                for (int x = 0; x < Size.X; x++)
                {
                    Vector3I candidate = blockPosition - new Vector3I(x, y, z);
                    BlockId candidateId = getBlock(candidate);
                    if (candidateId != BlockId.NodeFiller && BlockRegistry.IsNodePart(candidateId))
                        return candidate;
                }
            }
        }
        return null;
    }
}
