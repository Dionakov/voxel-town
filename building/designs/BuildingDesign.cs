using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// A copy of a building that can be built again: a box with a block type for each cell. It never changes,
/// so several sites can share it.
/// </summary>
/// <param name="SpecialBlock">The key of the block that decides the type of the building, or PartKey.</param>
/// <param name="Depth">How many of its layers are below the ground.</param>
/// <param name="Blocks">
/// The block type of each cell, by position from the lowest corner of the box. Air means that the cell must be
/// emptied. A cell that isn't in the dictionary keeps the block it has.
/// </param>
public sealed record BuildingDesign(string Name, StringName SpecialBlock, Vector3I Size, int Depth, IReadOnlyDictionary<Vector3I, BlockType> Blocks)
{
    /// <summary>The value of SpecialBlock in a design that isn't a whole building, such as a wall.</summary>
    public static readonly StringName PartKey = "part";

    /// <summary>The longest name or category, in letters.</summary>
    public const int MaxNameLength = 30;

    /// <summary>The name of the group where the player finds this design. Only saved designs use it.</summary>
    public string Category { get; init; } = "Other";

    /// <summary>The design after a quarter turn, seen from above.</summary>
    public BuildingDesign Turn() => this with
    {
        Size = new Vector3I(Size.Z, Size.Y, Size.X),
        Blocks = Blocks.ToDictionary(
            entry => new Vector3I(Size.Z - 1 - entry.Key.Z, entry.Key.Y, entry.Key.X),
            entry => BlockRegistry.GetTurned(entry.Value, FacingRules.TurnRight(entry.Value.Turns))),
    };

    /// <summary>The same design with some block types replaced by others.</summary>
    public BuildingDesign Swap(IReadOnlyDictionary<BlockType, BlockType> replacements) =>
        this with { Blocks = Blocks.ToDictionary(entry => entry.Key, entry => replacements.GetValueOrDefault(entry.Value, entry.Value)) };

    /// <summary>How many blocks of each type are needed, whatever their direction. Something two blocks large, such as a door, counts once.</summary>
    public IReadOnlyDictionary<BlockType, int> CountBlocks() => Blocks.Values
        .Where(type => type.Id != BlockId.Air && !type.IsSecondHalf)
        .GroupBy(type => type.Key)
        .ToDictionary(group => BlockRegistry.GetByKey(group.Key), group => group.Count());
}
