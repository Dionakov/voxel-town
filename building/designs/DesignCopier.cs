using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Makes a design from a building that stands in the world.</summary>
public class DesignCopier(IBlockSpace blocks, ItemCatalog items)
{
    /// <param name="Origin">Where the lowest corner of the design is in the world.</param>
    public sealed record Copy(Vector3I Origin, BuildingDesign Design);

    private readonly BuildingBlocks _buildingBlocks = new(blocks);

    /// <summary>The room only, without what was built around it.</summary>
    public Copy CopyRoom(Building building) => CopyBlocks(building.Type.Name, building, _buildingBlocks.FindRoom(building));

    /// <summary>These blocks, and nothing else but the empty space of the rooms they close.</summary>
    /// <param name="cells">Blocks that can't be copied are left out.</param>
    public Copy CopyBlocks(string name, Building building, IReadOnlySet<Vector3I> cells)
    {
        Dictionary<Vector3I, BlockType> copied = cells
            .Where(cell => CanCopy(cell) && !IsHalfMissing(cell, cells))
            .ToDictionary(cell => cell, GetType);
        IEnumerable<Vector3I> inside = building.Room.Cells
            .Concat(EnclosedSpace.Find(copied.Keys, cell => copied.TryGetValue(cell, out BlockType? type) && Room.IsWall(type)))
            .Where(cell => !_buildingBlocks.IsLandscape(cell));
        foreach (Vector3I cell in inside)
        {
            copied.TryAdd(cell, BlockRegistry.GetType(BlockId.Air));
        }
        BlockBox box = BlockBox.Around(copied.Keys);
        return new Copy(box.First, new BuildingDesign(
            name,
            building.Type.SpecialBlock,
            box.Size,
            FindDepth(box, copied.Keys.ToHashSet()),
            copied.ToDictionary(entry => entry.Key - box.First, entry => entry.Value)));
    }

    /// <summary>False for a block that nobody can carry: nobody could place it again.</summary>
    public bool CanCopy(Vector3I cell) => GetType(cell) is var type && (type.IsUpperHalf || items.FindFor(type) != null);

    private bool IsHalfMissing(Vector3I cell, IReadOnlySet<Vector3I> cells) =>
        PairedBlocks.FindOtherHalf(cell, GetType(cell)) is Vector3I otherHalf && !cells.Contains(otherHalf);

    /// <summary>Layers with ground on most sides are in the ground: a floor level with the grass is 1 deep.</summary>
    private int FindDepth(BlockBox box, IReadOnlySet<Vector3I> cells)
    {
        ILookup<int, Vector3I> layers = cells.ToLookup(cell => cell.Y);
        return Enumerable.Range(box.First.Y, box.Size.Y - 1).TakeWhile(height => IsLayerBuried(layers[height], cells)).Count();
    }

    private bool IsLayerBuried(IEnumerable<Vector3I> layer, IReadOnlySet<Vector3I> cells)
    {
        Vector3I corner = new(1, 0, 1);
        HashSet<Vector3I> ring = layer
            .SelectMany(cell => new BlockBox(cell - corner, cell + corner).Cells)
            .Where(cell => !cells.Contains(cell))
            .ToHashSet();
        return ring.Count(cell => GetType(cell).IsSolid) * 2 > ring.Count;
    }

    private BlockType GetType(Vector3I cell) => BlockRegistry.GetType(blocks.GetBlock(cell));
}
