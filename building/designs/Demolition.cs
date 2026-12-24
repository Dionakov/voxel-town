using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Plans how builders take a building down: a construction site that wants air where the building is, and ground where its floor is.</summary>
public class Demolition(IBlockSpace blocks, ItemCatalog items)
{
    /// <summary>Stay where they are: they may be full, or in use.</summary>
    private static readonly StringName[] KeptBlocks = [Chests.BlockKey, Town.FlagKey, Rails.BlockKey, Rails.MinecartKey];

    public ConstructionSite Plan(Building building)
    {
        (Vector3I origin, BuildingDesign standing) = new DesignCopier(blocks, items).CopyRoom(building);
        Dictionary<Vector3I, BlockType> wanted = standing.Blocks
            .Where(entry => entry.Value.Id != BlockId.Air && !KeptBlocks.Contains(entry.Value.Key))
            .ToDictionary(entry => entry.Key, entry => entry.Key.Y < standing.Depth ? FindGroundBeside(origin + entry.Key.Y * Vector3I.Up) : BlockRegistry.GetType(BlockId.Air));
        return new ConstructionSite(origin, standing with { SpecialBlock = ConstructionSite.DemolitionKey, Blocks = wanted });
    }

    /// <summary>The same as around the building.</summary>
    private BlockType FindGroundBeside(Vector3I corner)
    {
        BlockType type = BlockRegistry.GetType(blocks.GetBlock(corner - new Vector3I(1, 0, 1)));
        return type.Ground == GroundKind.None ? BlockRegistry.GetByKey("dirt") : type;
    }
}
