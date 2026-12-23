using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Makes a design from a building that stands in the world.</summary>
public class DesignCopier(IBlockSpace blocks, ItemCatalog items)
{
    /// <param name="LeftOut">Blocks of the building that nobody can carry, so nobody could place them again.</param>
    public sealed record Copy(BuildingDesign Design, IReadOnlyList<BlockType> LeftOut);

    /// <summary>The walls, the roof and the floor, and nothing around them.</summary>
    public static BlockBox GetBox(Room room) => BlockBox.Around(room.Cells.Concat(room.Walls));

    public Copy CopyBox(string name, StringName specialBlock, BlockBox box)
    {
        Dictionary<Vector3I, BlockType> copied = [];
        HashSet<BlockType> leftOut = [];
        foreach (Vector3I cell in box.Cells)
        {
            BlockType type = GetType(cell);
            if (type.Id == BlockId.Air || IsPlant(type))
            {
                copied[cell - box.First] = BlockRegistry.GetType(BlockId.Air);
            }
            else if (IsLandscape(cell, type) || IsHalfOutside(cell, type, box))
            {
                continue;
            }
            else if (type.IsUpperHalf || items.FindFor(type) != null)
            {
                copied[cell - box.First] = type;
            }
            else
            {
                leftOut.Add(type);
            }
        }
        return new Copy(new BuildingDesign(name, specialBlock, box.Size, FindDepth(box), copied), leftOut.ToList());
    }

    /// <summary>Plants and crops grow by themselves: they aren't part of a building.</summary>
    private static bool IsPlant(BlockType type) => type.Shape == BlockShape.Cross || type.GrowSeconds > 0.0;

    /// <summary>Ground and trees that were there before. A wall of dirt that somebody made is part of the building.</summary>
    private bool IsLandscape(Vector3I cell, BlockType type) =>
        type.Shape == BlockShape.Liquid || (!blocks.IsEdited(cell) && (type.Ground != GroundKind.None || type.IsTreePart));

    private static bool IsHalfOutside(Vector3I cell, BlockType type, BlockBox box) =>
        PairedBlocks.FindOtherHalf(cell, type) is Vector3I otherHalf && !box.Contains(otherHalf);

    /// <summary>Layers with ground on most sides are in the ground: a floor level with the grass is 1 deep.</summary>
    private int FindDepth(BlockBox box)
    {
        int depth = 0;
        while (depth < box.Size.Y - 1 && IsLayerBuried(box, box.First.Y + depth))
        {
            depth += 1;
        }
        return depth;
    }

    private bool IsLayerBuried(BlockBox box, int height)
    {
        BlockBox around = new(box.First with { Y = height } - new Vector3I(1, 0, 1), box.Last with { Y = height } + new Vector3I(1, 0, 1));
        List<Vector3I> ring = around.Cells.Where(cell => !box.Contains(cell)).ToList();
        return ring.Count(cell => GetType(cell).IsSolid) * 2 > ring.Count;
    }

    private BlockType GetType(Vector3I cell) => BlockRegistry.GetType(blocks.GetBlock(cell));
}
