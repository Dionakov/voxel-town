using Godot;

namespace VoxelTown;

/// <summary>Where a road can pass. A cell is where the feet of who walks there are.</summary>
public class RoadGround(IBlockSpace blocks, WalkGrid grid)
{
    /// <summary>On the ground or on a road that is there.</summary>
    public bool CanPass(Vector3I feet) =>
        blocks.IsLoaded(feet) && grid.CanStand(feet) && !grid.IsWater(feet) && !IsInTheWay(feet)
        && GetType(feet + Vector3I.Down) is { } ground && (ground.Ground != GroundKind.None || ground.Key == RoadKind.Paved.BlockKey);

    public bool CanStep(Vector3I from, Vector3I to) => grid.CanStep(from, to) && grid.CanStep(to, from);

    /// <summary>Furniture, a field, or a tree to come. Roads and rails can cross.</summary>
    private bool IsInTheWay(Vector3I feet)
    {
        BlockType type = GetType(feet);
        return type.Key != RoadKind.Railway.BlockKey && (type.IsFixture || (type.Id != BlockId.Air && blocks.IsEdited(feet)));
    }

    private BlockType GetType(Vector3I cell) => BlockRegistry.GetType(blocks.GetBlock(cell));
}
