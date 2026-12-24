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
        BlockBox box = DesignCopier.GetBox(building.Room);
        BuildingDesign standing = new DesignCopier(blocks, items).CopyBox(building.Type.Name, building.Type.SpecialBlock, box).Design;
        Dictionary<Vector3I, BlockType> wanted = standing.Blocks
            .Where(entry => entry.Value.Id != BlockId.Air && !KeptBlocks.Contains(entry.Value.Key))
            .ToDictionary(entry => entry.Key, entry => entry.Key.Y < standing.Depth ? FindGroundBeside(box, box.First.Y + entry.Key.Y) : BlockRegistry.GetType(BlockId.Air));
        return new ConstructionSite(box.First, standing with { SpecialBlock = ConstructionSite.DemolitionKey, Blocks = wanted });
    }

    /// <summary>The same as around the building.</summary>
    private BlockType FindGroundBeside(BlockBox box, int height)
    {
        Vector3I beside = box.First with { Y = height } - new Vector3I(1, 0, 1);
        BlockType type = BlockRegistry.GetType(blocks.GetBlock(beside));
        return type.Ground == GroundKind.None ? BlockRegistry.GetByKey("dirt") : type;
    }
}
