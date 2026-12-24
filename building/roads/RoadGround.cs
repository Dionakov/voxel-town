using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Where a road or rails can pass. A cell is where the feet of who walks there are.</summary>
public class RoadGround(RoadKind kind, IBlockSpace blocks, WalkGrid grid)
{
    /// <summary>What bridges are made of. They lie in the water, at its surface.</summary>
    public static readonly StringName BridgeKey = "planks";

    private static readonly Vector3I[] Beside = [Vector3I.Right, Vector3I.Left, Vector3I.Back, Vector3I.Forward, Vector3I.Down];

    /// <summary>On the ground, on a road or a bridge that is there, or over water.</summary>
    public bool CanPass(Vector3I feet) =>
        blocks.IsLoaded(feet) && !IsInTheWay(feet)
        && (NeedsBridge(feet) || (grid.CanStand(feet) && !grid.IsWater(feet) && CanCarryRoad(feet + Vector3I.Down)));

    /// <summary>Right above water, with room to walk.</summary>
    public bool NeedsBridge(Vector3I feet) =>
        grid.IsWater(feet + Vector3I.Down) && blocks.GetBlock(feet) == BlockId.Air && !grid.IsSolid(feet + Vector3I.Up);

    /// <summary>Planks with water under or beside them. Others are the floor of a house.</summary>
    public bool IsOnBridge(Vector3I feet)
    {
        Vector3I ground = feet + Vector3I.Down;
        return GetType(ground).Key == BridgeKey && Beside.Any(side => grid.IsWater(ground + side));
    }

    /// <summary>In both directions, once the bridge is there.</summary>
    public bool CanStep(Vector3I from, Vector3I to)
    {
        if (!NeedsBridge(from) && !NeedsBridge(to))
            return grid.CanStep(from, to) && grid.CanStep(to, from);
        Vector3I lower = from.Y < to.Y ? from : to;
        return from.Y == to.Y || !grid.IsSolid(lower + 2 * Vector3I.Up);
    }

    /// <summary>A road replaces the ground, so it keeps away from what people built. Rails lie on top, on the floor of a house too.</summary>
    private bool CanCarryRoad(Vector3I ground) =>
        (kind.Height == 0 && !GetType(ground).IsFixture)
        || GetType(ground).Ground != GroundKind.None || GetType(ground).Key == RoadKind.Paved.BlockKey || IsOnBridge(ground + Vector3I.Up);

    /// <summary>Furniture, a field, or a tree to come. Roads and rails can cross.</summary>
    private bool IsInTheWay(Vector3I feet)
    {
        BlockType type = GetType(feet);
        return type.Key != RoadKind.Railway.BlockKey && (type.IsFixture || (type.Id != BlockId.Air && blocks.IsEdited(feet)));
    }

    private BlockType GetType(Vector3I cell) => BlockRegistry.GetType(blocks.GetBlock(cell));
}
