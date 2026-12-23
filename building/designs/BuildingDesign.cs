using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>A building to make again: what goes in each cell of a box. It never changes, so sites can share it.</summary>
/// <param name="SpecialBlock">The key of the block that decides the type of the building.</param>
/// <param name="Depth">How many of its layers go into the ground.</param>
/// <param name="Blocks">By cell, from the lowest corner. Air for a cell to keep empty. A cell that isn't there stays as it is.</param>
public sealed record BuildingDesign(string Name, StringName SpecialBlock, Vector3I Size, int Depth, IReadOnlyDictionary<Vector3I, BlockType> Blocks)
{
    /// <summary>A quarter turn, seen from above.</summary>
    public BuildingDesign Turn() => this with
    {
        Size = new Vector3I(Size.Z, Size.Y, Size.X),
        Blocks = Blocks.ToDictionary(entry => new Vector3I(Size.Z - 1 - entry.Key.Z, entry.Key.Y, entry.Key.X), entry => entry.Value),
    };

    /// <summary>The same shape in other materials.</summary>
    public BuildingDesign Swap(IReadOnlyDictionary<BlockType, BlockType> replacements) =>
        this with { Blocks = Blocks.ToDictionary(entry => entry.Key, entry => replacements.GetValueOrDefault(entry.Value, entry.Value)) };

    /// <summary>What it takes. A thing two blocks tall, such as a door, counts once.</summary>
    public IReadOnlyDictionary<BlockType, int> CountBlocks() => Blocks.Values
        .Where(type => type.Id != BlockId.Air && !type.IsUpperHalf)
        .GroupBy(type => type)
        .ToDictionary(group => group.Key, group => group.Count());
}
