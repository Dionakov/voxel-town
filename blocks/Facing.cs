using System;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// How a block model is turned. It depends on the blocks beside it, so the player doesn't
/// choose it and it is never saved.
/// </summary>
public enum Facing
{
    // Never turned, for a block that looks the same from all sides.
    Always,
    // The back is against a wall, for example a cupboard or a chest.
    AwayFromWall,
    // The front is against a wall, for example a bed with its pillow at the wall.
    ToWall,
    // The front is towards a table, for example a chair. Without a table, the back is against a wall.
    ToTable,
    // In line with the wall that it is a part of, for example a window.
    AcrossWall,
    // The high side is towards what it leads up to, for example steps and roof tiles.
    Uphill,
}

public static class FacingRules
{
    /// <summary>The direction of a model's front after 0, 1, 2 and 3 quarter turns.</summary>
    public static readonly Vector3I[] Fronts = [Vector3I.Forward, Vector3I.Right, Vector3I.Back, Vector3I.Left];

    private static BlockId Table => BlockRegistry.GetByKey("table").Id;

    /// <summary>How many quarter turns the block needs, as an index in Fronts. ModelVertex.Turn() uses the same turns.</summary>
    /// <param name="getNeighbor">Returns the block at an offset, at most one block away in each direction.</param>
    public static int FindTurns(Facing facing, Func<Vector3I, BlockId> getNeighbor) => facing switch
    {
        Facing.AwayFromWall => TurnFromWall(getNeighbor),
        Facing.ToWall => FindWall(getNeighbor) ?? 0,
        Facing.ToTable => FindSide(side => getNeighbor(side) == Table) ?? TurnFromWall(getNeighbor),
        Facing.AcrossWall => FindSide(side => IsWallBeside(getNeighbor, side) && IsWallBeside(getNeighbor, -side)) ?? FindSide(side => IsWallBeside(getNeighbor, side)) ?? 0,
        Facing.Uphill => FindUphill(getNeighbor),
        _ => 0,
    };

    private static bool IsWallBeside(Func<Vector3I, BlockId> getNeighbor, Vector3I front)
    {
        BlockId neighbor = getNeighbor(new Vector3I(-front.Z, 0, front.X));
        return IsWall(neighbor) || BlockRegistry.JoinsWalls(neighbor);
    }

    /// <summary>
    /// The side towards which steps go up, when there are no other steps around them. See
    /// SlopeRules for the other cases.
    /// </summary>
    private static int FindUphill(Func<Vector3I, BlockId> getNeighbor) =>
        FindSide(side => IsWall(getNeighbor(side)) && !IsWall(getNeighbor(side + Vector3I.Up)))
        ?? FindWall(getNeighbor)
        ?? 0;

    private static int TurnFromWall(Func<Vector3I, BlockId> getNeighbor) => FindWall(getNeighbor) is int wall ? TurnAround(wall) : 0;

    /// <summary>
    /// The side with a wall. Between two opposite walls, it prefers one with free space in front of
    /// it. In a corner, both are fine.
    /// </summary>
    private static int? FindWall(Func<Vector3I, BlockId> getNeighbor) =>
        FindSide(side => IsWall(getNeighbor(side)) && !IsWall(getNeighbor(-side))) ?? FindSide(side => IsWall(getNeighbor(side)));

    private static bool IsWall(BlockId neighbor) => BlockRegistry.IsOpaque(neighbor);

    private static int? FindSide(Func<Vector3I, bool> isWanted) =>
        Enumerable.Range(0, Fronts.Length).Where(turns => isWanted(Fronts[turns])).Cast<int?>().FirstOrDefault();

    public static int TurnRight(int turns) => (turns + 1) % Fronts.Length;

    public static int TurnAround(int turns) => (turns + Fronts.Length / 2) % Fronts.Length;
}
