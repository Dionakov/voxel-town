using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Builds a closed room of planks at once, with a door and what the building needs inside.</summary>
public static class DebugRoom
{
    public const int Side = 5;

    /// <summary>On the floor, filled in this order. They leave the way in free.</summary>
    private static readonly Vector2I[] Spots = [new(1, 1), new(3, 3), new(2, 3), new(1, 3), new(3, 1), new(2, 2)];
    private static readonly Vector2I Door = new(2, 0);

    /// <param name="origin">The lowest corner. The floor is at that height.</param>
    /// <param name="content">The keys of the blocks inside, 6 at most.</param>
    /// <param name="isTurned">The door is towards +z instead of -z.</param>
    public static void Build(IBlockSpace blocks, Vector3I origin, IReadOnlyList<string> content, bool isTurned = false)
    {
        BlockBox box = new(origin, origin + (Side - 1) * Vector3I.One);
        BlockBox inside = new(box.First + Vector3I.One, box.Last - Vector3I.One);
        foreach (Vector3I cell in box.Cells)
        {
            Set(blocks, cell, inside.Contains(cell) ? "air" : "planks");
        }
        foreach ((string key, Vector2I spot) in content.Zip(Spots))
        {
            Set(blocks, GetCell(spot, height: 1), key);
        }
        Set(blocks, GetCell(Door, height: 1), "door");
        Set(blocks, GetCell(Door, height: 2), "door_top");

        Vector3I GetCell(Vector2I spot, int height) => origin + new Vector3I(spot.X, height, isTurned ? Side - 1 - spot.Y : spot.Y);
    }

    public static void Set(IBlockSpace blocks, Vector3I cell, string key) => blocks.SetBlock(cell, BlockRegistry.GetByKey(key).Id);
}
