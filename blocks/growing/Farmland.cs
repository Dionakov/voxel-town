using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// The fields of the town. A field is a group of farmland blocks that touch each other. There is one type of farmland
/// for each crop, so the ground itself says what villagers plant there.
/// </summary>
public static class Farmland
{
    /// <summary>The most blocks of a field that change at once.</summary>
    private const int MaxFieldSize = 2000;
    private static readonly Vector3I[] Sides = [Vector3I.Right, Vector3I.Left, Vector3I.Back, Vector3I.Forward];

    /// <summary>
    /// Turns grass or dirt into farmland, and removes the wild plant that stands on it. If a field is beside it, the new
    /// farmland joins that field. Returns false, and changes nothing, if the block can't become farmland.
    /// </summary>
    public static bool Till(IBlockSpace blocks, Vector3I soil)
    {
        Vector3I above = soil + Vector3I.Up;
        if (GetType(blocks, soil) is not { Ground: GroundKind.Soil, IsFarmland: false } || !HasRoomForPlant(blocks, above))
            return false;
        BlockType? field = ListNeighbors(blocks, soil).Select(cell => GetType(blocks, cell)).FirstOrDefault(type => !type.Crop.IsEmpty);
        if (!blocks.SetBlock(soil, (field ?? BlockRegistry.GetByKey("farmland")).Id))
            return false;
        if (blocks.GetBlock(above) != BlockId.Air)
        {
            blocks.RemoveBlock(above);
        }
        return true;
    }

    /// <summary>Makes villagers plant these seeds in the whole field. Does nothing if the block isn't farmland.</summary>
    public static void ChooseCrop(IBlockSpace blocks, Vector3I soil, StringName seedsId)
    {
        if (!GetType(blocks, soil).IsFarmland || BlockRegistry.BlockTypes.FirstOrDefault(type => type.Crop == seedsId) is not BlockType wanted)
            return;
        foreach (Vector3I cell in ListField(blocks, soil).Where(cell => blocks.GetBlock(cell) != wanted.Id))
        {
            blocks.SetBlock(cell, wanted.Id);
        }
    }

    /// <summary>Whether the cell is empty or only has a wild plant that can be replaced.</summary>
    public static bool HasRoomForPlant(IBlockSpace blocks, Vector3I cell) =>
        blocks.GetBlock(cell) == BlockId.Air || GetType(blocks, cell) is { IsReplaceable: true, IsFixture: false, Shape: not BlockShape.Liquid };

    private static HashSet<Vector3I> ListField(IBlockSpace blocks, Vector3I start)
    {
        HashSet<Vector3I> field = [start];
        Queue<Vector3I> toVisit = new(field);
        while (toVisit.TryDequeue(out Vector3I cell) && field.Count < MaxFieldSize)
        {
            foreach (Vector3I next in ListNeighbors(blocks, cell).Where(field.Add))
            {
                toVisit.Enqueue(next);
            }
        }
        return field;
    }

    /// <summary>The farmland beside this block. It can be one block higher or lower, so that a field can follow a slope.</summary>
    private static List<Vector3I> ListNeighbors(IBlockSpace blocks, Vector3I cell) => Sides
        .SelectMany(side => new[] { cell + side, cell + side + Vector3I.Up, cell + side + Vector3I.Down })
        .Where(next => GetType(blocks, next).IsFarmland)
        .ToList();

    private static BlockType GetType(IBlockSpace blocks, Vector3I cell) => BlockRegistry.GetType(blocks.GetBlock(cell));
}
