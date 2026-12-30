using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>A small set of blocks for testing rules. It is empty at first, and every chunk counts as loaded.</summary>
public class BlockSketch : IBlockSpace
{
    public event Action<Vector3I>? BlockChanged;

    /// <summary>The direction of the bed of a home, as an index in FacingRules.Fronts.</summary>
    private const int TowardsTable = 2;
    /// <summary>The quarter turns of a workstation along the wall, so that something wide doesn't block the door.</summary>
    private const int TowardsMiddle = 1;

    private readonly Dictionary<Vector3I, BlockId> _blocks = [];
    private readonly HashSet<Vector3I> _natural = [];

    public bool IsEverythingLoaded { get; set; } = true;

    /// <summary>Chunks that aren't loaded: as in the game, all their blocks read as air.</summary>
    public HashSet<Vector3I> UnloadedChunks { get; } = [];

    public BlockId GetBlock(Vector3I blockPosition) =>
        UnloadedChunks.Contains(WorldCoords.BlockToChunk(blockPosition)) ? BlockId.Air : _blocks.GetValueOrDefault(blockPosition, BlockId.Air);

    public string GetKey(Vector3I blockPosition) => BlockRegistry.GetType(GetBlock(blockPosition)).Key;

    public bool SetBlock(Vector3I blockPosition, BlockId blockId)
    {
        _blocks[blockPosition] = blockId;
        _natural.Remove(blockPosition);
        BlockChanged?.Invoke(blockPosition);
        return true;
    }

    public void Set(Vector3I blockPosition, string key) => SetBlock(blockPosition, BlockRegistry.GetByKey(key).Id);

    /// <summary>Fills a box with one type of block. Both corners are included.</summary>
    public void Fill(Vector3I first, Vector3I last, string key)
    {
        foreach (Vector3I cell in ListBox(first, last))
        {
            Set(cell, key);
        }
    }

    /// <summary>Does the same as Fill(), but the blocks count as made by the terrain generator.</summary>
    public void FillNaturally(Vector3I first, Vector3I last, string key)
    {
        Fill(first, last, key);
        _natural.UnionWith(ListBox(first, last));
    }

    /// <summary>Builds a valid home of planks, 3 blocks wide inside, with its door on the -z side.</summary>
    /// <param name="specialBlock">Something else to put in place of the bed, for another type of building.</param>
    /// <param name="length">How long the room is inside, behind the door. It is 3 blocks wide and 3 blocks high.</param>
    public void BuildHome(Vector3I bed, string specialBlock = "bed", int length = 3)
    {
        Vector3I corner = bed - Vector3I.One;
        Fill(corner, corner + new Vector3I(4, 4, length + 1), "planks");
        Fill(bed, bed + new Vector3I(2, 2, length - 1), "air");
        PairedBlocks.Place(this, bed, BlockRegistry.GetTurned(BlockRegistry.GetByKey(specialBlock), specialBlock == "bed" ? TowardsTable : TowardsMiddle));
        Set(bed + new Vector3I(2, 0, 2), "table");
        Set(bed + new Vector3I(1, 0, 2), "chair");
        Set(bed + new Vector3I(1, 0, -1), "door");
        Set(bed + new Vector3I(1, 1, -1), "door_top");
    }

    /// <param name="position">The position of the building's special block. The room around it must be closed.</param>
    public Building FindBuilding(Vector3I position) =>
        new(BuildingInspector.LoadTypes().First(type => type.SpecialBlock == GetKey(position)), position, Room.Find(position, GetBlock)!);

    public bool RemoveBlock(Vector3I blockPosition) => SetBlock(blockPosition, BlockId.Air);

    public bool IsLoaded(Vector3I blockPosition) => IsEverythingLoaded && !UnloadedChunks.Contains(WorldCoords.BlockToChunk(blockPosition));

    public bool IsEdited(Vector3I blockPosition) => _blocks.ContainsKey(blockPosition) && !_natural.Contains(blockPosition);

    public IReadOnlyList<Vector3I> ListBlocks(Vector3I chunkPosition, IReadOnlySet<BlockId> wanted) => _blocks
        .Where(entry => wanted.Contains(entry.Value) && WorldCoords.BlockToChunk(entry.Key) == chunkPosition)
        .Select(entry => entry.Key)
        .ToList();

    public static IEnumerable<Vector3I> ListBox(Vector3I first, Vector3I last) =>
        from x in Enumerable.Range(first.X, last.X - first.X + 1)
        from y in Enumerable.Range(first.Y, last.Y - first.Y + 1)
        from z in Enumerable.Range(first.Z, last.Z - first.Z + 1)
        select new Vector3I(x, y, z);
}
