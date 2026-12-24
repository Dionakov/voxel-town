using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>A design to build somewhere. What is left to do is read from the world, so anybody can help, and nothing gets out of step.</summary>
/// <param name="Origin">The lowest corner.</param>
/// <param name="TakesDown">What to plan once this one is finished: the building that it replaces goes away. Null for none.</param>
public sealed record ConstructionSite(Vector3I Origin, BuildingDesign Design, ConstructionSite? TakesDown = null)
{
    /// <summary>In place of the special block, when a building goes away.</summary>
    public static readonly StringName DemolitionKey = "air";

    public bool IsDemolition => Design.SpecialBlock == DemolitionKey;

    /// <summary>Part of a road: only its blocks, in any shape.</summary>
    public bool IsRoad => RoadKind.All.Any(kind => kind.BlockKey == Design.SpecialBlock);

    public BlockBox Box => new(Origin, Origin + Design.Size - Vector3I.One);

    public Vector3I Center => Origin + Design.Size / 2;

    /// <summary>In the world.</summary>
    public IEnumerable<KeyValuePair<Vector3I, BlockType>> Cells => Design.Blocks.Select(entry => KeyValuePair.Create(Origin + entry.Key, entry.Value));

    /// <summary>Null for a cell that stays as it is.</summary>
    public BlockType? Find(Vector3I position) => Design.Blocks.GetValueOrDefault(position - Origin);

    /// <summary>Something is in the way of what the design wants there. Paving takes the place of the ground without digging, and everything takes the place of water.</summary>
    public bool NeedsClearing(Vector3I position, Func<Vector3I, BlockId> getBlock)
    {
        if (Find(position) is not BlockType wanted)
            return false;
        BlockType current = BlockRegistry.GetType(getBlock(position));
        bool makesRoom = current.IsReplaceable || current.Shape == BlockShape.Liquid || (wanted.ReplacesGround && current.Ground != GroundKind.None);
        return current != wanted && current.Id != BlockId.Air && (wanted.Id == BlockId.Air || !makesRoom);
    }

    /// <summary>A block to put there is missing. The upper half of a door comes with the lower one.</summary>
    public bool NeedsBlock(Vector3I position, Func<Vector3I, BlockId> getBlock) =>
        Find(position) is BlockType wanted && wanted.Id != BlockId.Air && !wanted.IsUpperHalf && getBlock(position) != wanted.Id;

    public bool IsFinished(Func<Vector3I, BlockId> getBlock) =>
        Cells.All(entry => getBlock(entry.Key) == entry.Value.Id);
}
