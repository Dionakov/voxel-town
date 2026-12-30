using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Makes a design from a building that stands in the world, or from a part of it.</summary>
public class DesignCopier(IBlockSpace blocks, ItemCatalog items)
{
    /// <param name="Origin">The position of the design's lowest corner in the world.</param>
    public sealed record Copy(Vector3I Origin, BuildingDesign Design);

    private readonly BuildingBlocks _buildingBlocks = new(blocks);

    /// <summary>The category of the designs made by CopyBox().</summary>
    private const string PartCategory = "Parts";

    /// <summary>Copies only the room, without the blocks built around it.</summary>
    public Copy CopyRoom(Building building) => CopyBlocks(building.Type.Name, building, _buildingBlocks.FindRoom(building));

    /// <summary>
    /// Copies the given blocks. The empty space inside the rooms is copied as air, and everything else is left out.
    /// </summary>
    /// <param name="cells">The blocks to copy. Those that CanCopy() refuses are left out.</param>
    public Copy CopyBlocks(string name, Building building, IReadOnlySet<Vector3I> cells) =>
        MakeCopy(FindCopied(cells), building.Room.Cells, name, building.Type.SpecialBlock, building.Type.Name);

    /// <summary>Copies what people placed in a box. Null if there is nothing.</summary>
    public Copy? CopyBox(string name, BlockBox box)
    {
        Dictionary<Vector3I, BlockType> copied = FindCopied(box.Cells.Where(_buildingBlocks.IsPlaced).ToHashSet());
        return copied.Count == 0 ? null : MakeCopy(copied, [], name, BuildingDesign.PartKey, PartCategory);
    }

    private Dictionary<Vector3I, BlockType> FindCopied(IReadOnlySet<Vector3I> cells) => cells
        .Where(cell => CanCopy(cell) && !IsHalfMissing(cell, cells))
        .ToDictionary(cell => cell, GetType);

    /// <param name="room">Cells to keep empty, besides those that the copied blocks enclose.</param>
    private Copy MakeCopy(Dictionary<Vector3I, BlockType> copied, IEnumerable<Vector3I> room, string name, StringName specialBlock, string category)
    {
        IEnumerable<Vector3I> inside = room
            .Concat(EnclosedSpace.Find(copied.Keys, cell => copied.TryGetValue(cell, out BlockType? type) && Room.IsWall(type)))
            .Where(cell => !_buildingBlocks.IsLandscape(cell));
        foreach (Vector3I cell in inside)
        {
            copied.TryAdd(cell, BlockRegistry.GetType(BlockId.Air));
        }
        BlockBox box = BlockBox.Around(copied.Keys);
        return new Copy(box.First, new BuildingDesign(
            name,
            specialBlock,
            box.Size,
            FindDepth(box, copied.Keys.ToHashSet()),
            copied.ToDictionary(entry => entry.Key - box.First, entry => entry.Value))
        {
            Category = category,
        });
    }

    /// <summary>Whether an item exists that places this block. Without one, nobody could build it again.</summary>
    public static bool CanCopy(BlockType type, ItemCatalog items) => type.IsSecondHalf || items.FindFor(type) != null;

    public bool CanCopy(Vector3I cell) => CanCopy(GetType(cell), items);

    private bool IsHalfMissing(Vector3I cell, IReadOnlySet<Vector3I> cells) =>
        PairedBlocks.FindOtherHalf(cell, GetType(cell)) is Vector3I otherHalf && !cells.Contains(otherHalf);

    /// <summary>
    /// How many layers of the building are below the ground. A layer is below the ground if most of the blocks around
    /// it are solid. A floor at the level of the grass gives 1.
    /// </summary>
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
