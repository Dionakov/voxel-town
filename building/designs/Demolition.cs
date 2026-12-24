using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Plans how to take a building down. The plan is a construction site that wants air in place of the building,
/// and ground in place of its floor.
/// </summary>
public class Demolition(IBlockSpace blocks, ItemCatalog items)
{
    /// <summary>Blocks that are never removed, because they may contain something or be in use.</summary>
    private static readonly StringName[] KeptBlocks = [Chests.BlockKey, Town.FlagKey, Rails.BlockKey, Rails.MinecartKey];

    /// <param name="cells">The blocks that belong to the building.</param>
    /// <param name="neighbors">Other buildings, whose walls must stay even if they are shared with this one.</param>
    public ConstructionSite Plan(Building building, IReadOnlySet<Vector3I> cells, IEnumerable<Building> neighbors)
    {
        HashSet<Vector3I> kept = neighbors.SelectMany(neighbor => neighbor.Room.Shell).ToHashSet();
        (Vector3I origin, BuildingDesign standing) = new DesignCopier(blocks, items).CopyBlocks(building.Type.Name, building, cells);
        Dictionary<Vector3I, BlockType> wanted = standing.Blocks
            .Where(entry => entry.Value.Id != BlockId.Air && !KeptBlocks.Contains(entry.Value.Key) && !kept.Contains(origin + entry.Key))
            .ToDictionary(entry => entry.Key, entry => entry.Key.Y < standing.Depth ? FindGroundBeside(origin + entry.Key.Y * Vector3I.Up) : BlockRegistry.GetType(BlockId.Air));
        return new ConstructionSite(origin, standing with { SpecialBlock = ConstructionSite.DemolitionKey, Blocks = wanted });
    }

    /// <summary>The type of ground beside the building, to fill the hole left by the floor.</summary>
    private BlockType FindGroundBeside(Vector3I corner)
    {
        BlockType type = BlockRegistry.GetType(blocks.GetBlock(corner - new Vector3I(1, 0, 1)));
        return type.Ground == GroundKind.None ? BlockRegistry.GetByKey("dirt") : type;
    }
}
