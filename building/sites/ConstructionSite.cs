using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// A design to build at a certain place. It doesn't store any progress: what is left to do is found by comparing
/// the design with the world. Any villager can therefore help, and the player too. A block may have another direction
/// than in the design, except a bed, whose other half would be in another cell.
/// </summary>
/// <param name="Origin">The position of the design's lowest corner.</param>
/// <param name="TakesDown">The demolition site to add once this site is finished, to replace a building by its copy. Null for none.</param>
public sealed record ConstructionSite(Vector3I Origin, BuildingDesign Design, ConstructionSite? TakesDown = null)
{
    /// <summary>The value of SpecialBlock in the design of a demolition.</summary>
    public static readonly StringName DemolitionKey = "air";

    /// <summary>The value of SpecialBlock in the design of a zone to dig up. See DigPlan.</summary>
    public static readonly StringName DiggingKey = "dig";

    public bool IsDemolition => Design.SpecialBlock == DemolitionKey;

    public bool IsDigging => Design.SpecialBlock == DiggingKey;

    /// <summary>Whether it is a part of a road or of rails, rather than a building.</summary>
    public bool IsRoad => RoadKind.All.Any(kind => kind.BlockKey == Design.SpecialBlock);

    public BlockBox Box => new(Origin, Origin + Design.Size - Vector3I.One);

    public Vector3I Center => Origin + Design.Size / 2;

    /// <summary>The wanted block type of each cell, by position in the world.</summary>
    public IEnumerable<KeyValuePair<Vector3I, BlockType>> Cells => Design.Blocks.Select(entry => KeyValuePair.Create(Origin + entry.Key, entry.Value));

    /// <summary>The wanted block type at a position in the world. Null if the cell keeps the block it has.</summary>
    public BlockType? Find(Vector3I position) => Design.Blocks.GetValueOrDefault(position - Origin);

    /// <summary>
    /// Whether a block must be removed before the wanted one can be placed. Water doesn't need to be removed first,
    /// and neither does the ground below a paved road.
    /// </summary>
    public bool NeedsClearing(Vector3I position, Func<Vector3I, BlockId> getBlock)
    {
        if (Find(position) is not BlockType wanted)
            return false;
        BlockType current = BlockRegistry.GetType(getBlock(position));
        bool makesRoom = current.IsReplaceable || current.Shape == BlockShape.Liquid || (wanted.ReplacesGround && current.Ground != GroundKind.None);
        return !IsAsWanted(current, wanted) && current.Id != BlockId.Air && (wanted.Id == BlockId.Air || !makesRoom);
    }

    /// <summary>
    /// Whether the wanted block still has to be placed. The second half of a pair never counts, because it is
    /// placed together with the first one.
    /// </summary>
    public bool NeedsBlock(Vector3I position, Func<Vector3I, BlockId> getBlock) =>
        Find(position) is BlockType wanted && wanted.Id != BlockId.Air && !wanted.IsSecondHalf && !IsAsWanted(BlockRegistry.GetType(getBlock(position)), wanted);

    public bool IsFinished(Func<Vector3I, BlockId> getBlock) =>
        Cells.All(entry => IsAsWanted(BlockRegistry.GetType(getBlock(entry.Key)), entry.Value));

    public static bool IsAsWanted(BlockType current, BlockType wanted) => current.Key == wanted.Key && (wanted.OtherHalf.IsEmpty || current.Turns == wanted.Turns);
}
