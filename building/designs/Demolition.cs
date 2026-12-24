using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Plans how builders take a building down: a construction site that wants air where the building is, and ground where its floor is.</summary>
public class Demolition(IBlockSpace blocks, ItemCatalog items)
{
    /// <summary>Stay where they are: they may be full, or in use.</summary>
    private static readonly StringName[] KeptBlocks = [Chests.BlockKey, Town.FlagKey, Rails.BlockKey, Rails.MinecartKey];

    /// <param name="cells">The blocks of the building.</param>
    /// <param name="neighbors">Their walls stay, also the ones they share with the building.</param>
    public ConstructionSite Plan(Building building, IReadOnlySet<Vector3I> cells, IEnumerable<Building> neighbors)
    {
        HashSet<Vector3I> kept = neighbors.SelectMany(neighbor => neighbor.Room.Shell).ToHashSet();
        (Vector3I origin, BuildingDesign standing) = new DesignCopier(blocks, items).CopyBlocks(building.Type.Name, building, cells);
        Dictionary<Vector3I, BlockType> wanted = standing.Blocks
            .Where(entry => entry.Value.Id != BlockId.Air && !KeptBlocks.Contains(entry.Value.Key) && !kept.Contains(origin + entry.Key))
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
