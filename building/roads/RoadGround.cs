using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Tells where a road or rails can go. Positions are those of the feet of someone who walks on the road.</summary>
public class RoadGround(RoadKind kind, IBlockSpace blocks, WalkGrid grid)
{
    /// <summary>The block that bridges are made of. It replaces the water at the surface.</summary>
    public static readonly StringName BridgeKey = "planks";

    private static readonly Vector3I[] Beside = [Vector3I.Right, Vector3I.Left, Vector3I.Back, Vector3I.Forward, Vector3I.Down];

    /// <summary>
    /// Whether the road can go through this cell: on the ground, on an existing road or bridge, over water with a new
    /// bridge, or through a hill with a tunnel.
    /// </summary>
    public bool CanPass(Vector3I feet) =>
        blocks.IsLoaded(feet) && !IsInTheWay(feet) && !GetType(feet + Vector3I.Down).IsFarmland
        && (NeedsBridge(feet) || NeedsDigging(feet) || (grid.CanStand(feet) && !grid.IsWater(feet) && CanCarryRoad(feet + Vector3I.Down)));

    /// <summary>Whether the cell is directly above water and has room to walk.</summary>
    public bool NeedsBridge(Vector3I feet) =>
        grid.IsWater(feet + Vector3I.Down) && blocks.GetBlock(feet) == BlockId.Air && !grid.IsSolid(feet + Vector3I.Up);

    /// <summary>
    /// Whether the cell is inside a hill and can be dug out. It can't if someone built
    /// there, or if water would flow in.
    /// </summary>
    public bool NeedsDigging(Vector3I feet)
    {
        Vector3I head = feet + Vector3I.Up;
        return (grid.IsSolid(feet) || grid.IsSolid(head))
            && IsHill(feet + Vector3I.Down) && CanBeDug(feet) && CanBeDug(head)
            && !IsInTheWay(head + Vector3I.Up) && !GetType(head + Vector3I.Up).IsTrunk
            && !Beside.Append(Vector3I.Up).Any(side => grid.IsWater(feet + side) || grid.IsWater(head + side));
    }

    private bool CanBeDug(Vector3I cell) => IsHill(cell) || (!grid.IsSolid(cell) && !grid.IsWater(cell) && !IsInTheWay(cell));

    private bool IsHill(Vector3I cell) => (GetType(cell).IsRock || GetType(cell).Ground != GroundKind.None) && !blocks.IsEdited(cell);

    /// <summary>
    /// Whether the ground of this cell is a bridge. Planks with no water beside or below them are
    /// taken for the floor of a house.
    /// </summary>
    public bool IsOnBridge(Vector3I feet)
    {
        Vector3I ground = feet + Vector3I.Down;
        return GetType(ground).Key == BridgeKey && Beside.Any(side => grid.IsWater(ground + side));
    }

    /// <summary>Whether one can walk between the two cells in both directions once the road is built.</summary>
    public bool CanStep(Vector3I from, Vector3I to)
    {
        if (!NeedsWork(from) && !NeedsWork(to))
            return grid.CanStep(from, to) && grid.CanStep(to, from);
        Vector3I lower = from.Y < to.Y ? from : to;
        return from.Y == to.Y || !grid.IsSolid(lower + 2 * Vector3I.Up);
    }

    /// <summary>Whether a bridge or a tunnel must be built before anyone can walk there.</summary>
    public bool NeedsWork(Vector3I feet) => NeedsBridge(feet) || NeedsDigging(feet);

    /// <summary>
    /// Whether the road can be placed on this ground. A paved road replaces the ground, so it can't go over something
    /// that people built. Rails are placed on top, so they can.
    /// </summary>
    private bool CanCarryRoad(Vector3I ground) =>
        (kind.Height == 0 && !GetType(ground).IsFixture)
        || GetType(ground).Ground != GroundKind.None || IsHill(ground) || GetType(ground).Key == RoadKind.Paved.BlockKey || IsOnBridge(ground + Vector3I.Up);

    /// <summary>
    /// Whether the cell contains something that the road must go around, such as furniture or crops. Rails don't
    /// count, because a road can cross them.
    /// </summary>
    private bool IsInTheWay(Vector3I feet)
    {
        BlockType type = GetType(feet);
        return type.Key != RoadKind.Railway.BlockKey && (type.IsFixture || (type.Id != BlockId.Air && blocks.IsEdited(feet)));
    }

    private BlockType GetType(Vector3I cell) => BlockRegistry.GetType(blocks.GetBlock(cell));
}
