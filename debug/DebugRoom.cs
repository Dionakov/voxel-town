using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Builds a closed room of planks instantly, with a door and the blocks that the building needs inside.</summary>
public static class DebugRoom
{
    public const int Side = 5;

    /// <summary>The places on the floor for the blocks, filled in this order. The other half of a bed or of something wide takes (1, 2). The cells behind the door stay free.</summary>
    private static readonly Vector2I[] Spots = [new(1, 1), new(3, 3), new(2, 3), new(1, 3), new(3, 1), new(2, 2)];
    private static readonly Vector2I Door = new(2, 0);

    /// <param name="origin">The lowest corner of the room. The floor is at this height.</param>
    /// <param name="content">The keys of the blocks to place inside. There can be 6 at most.</param>
    /// <param name="isTurned">Whether the door is on the +z side instead of the -z side.</param>
    /// <param name="depth">The size from the wall with the door to the opposite one.</param>
    public static void Build(IBlockSpace blocks, Vector3I origin, IReadOnlyList<string> content, bool isTurned = false, int depth = Side)
    {
        BlockBox box = new(origin, origin + new Vector3I(Side - 1, Side - 1, depth - 1));
        BlockBox inside = new(box.First + Vector3I.One, box.Last - Vector3I.One);
        foreach (Vector3I cell in box.Cells)
        {
            Set(blocks, cell, inside.Contains(cell) ? "air" : "planks");
        }
        Vector3I awayFromDoor = isTurned ? Vector3I.Forward : Vector3I.Back;
        foreach ((string key, Vector2I spot) in content.Zip(Spots))
        {
            Vector3I cell = GetCell(spot, height: 1);
            BlockType type = BlockRegistry.GetByKey(key);
            PairedBlocks.Place(blocks, cell, type.OtherHalf.IsEmpty
                ? FacingRules.Face(type, cell - origin - Side / 2 * Vector3I.One)
                : Enumerable.Range(0, FacingRules.Fronts.Length)
                    .Select(turns => BlockRegistry.GetTurned(type, turns))
                    .First(turned => PairedBlocks.FindOtherHalf(cell, turned) == cell + awayFromDoor));
        }
        Set(blocks, GetCell(Door, height: 1), "door");

        Vector3I GetCell(Vector2I spot, int height) => origin + new Vector3I(spot.X, height, isTurned ? depth - 1 - spot.Y : spot.Y);
    }

    /// <param name="look">Where a player who placed the block would look. It only matters for a block that turns.</param>
    public static void Set(IBlockSpace blocks, Vector3I cell, string key, Vector3 look = default) =>
        PairedBlocks.Place(blocks, cell, FacingRules.Face(BlockRegistry.GetByKey(key), look));
}
