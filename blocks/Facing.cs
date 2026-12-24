using System;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Which way furniture stands. Nobody has to turn it: it goes by what is beside it, so it's never saved.</summary>
public enum Facing
{
    // It looks the same from everywhere, or nobody cares.
    Always,
    // With its back to a wall: a cupboard, a chest...
    AwayFromWall,
    // A bed, with the pillow at the wall.
    ToWall,
    // A chair. Without a table, with its back to a wall.
    ToTable,
    // A window: it looks through the wall that it's part of.
    AcrossWall,
    // Steps and roofs: the high side is towards what they lead up to.
    Uphill,
}

public static class FacingRules
{
    /// <summary>Where the front of a model looks after 0, 1, 2 and 3 quarter turns.</summary>
    public static readonly Vector3I[] Fronts = [Vector3I.Forward, Vector3I.Right, Vector3I.Back, Vector3I.Left];

    private static readonly BlockId Table = BlockRegistry.GetByKey("table").Id;

    /// <summary>In quarter turns. Like Fronts, and the same for the vertices of a model.</summary>
    /// <param name="getNeighbor">The block at that offset, at most one block away in each direction.</param>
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

    /// <summary>The other steps of the same flight decide first, then a block that one can climb onto.</summary>
    private static int FindUphill(Func<Vector3I, BlockId> getNeighbor) =>
        FindSide(side => IsStep(getNeighbor(side + Vector3I.Up)))
        ?? FindSide(side => IsStep(getNeighbor(-side + Vector3I.Down)))
        ?? FindSide(side => IsWall(getNeighbor(side)) && !IsWall(getNeighbor(side + Vector3I.Up)))
        ?? FindWall(getNeighbor)
        ?? 0;

    private static bool IsStep(BlockId block) => BlockRegistry.GetFacing(block) == Facing.Uphill;

    private static int TurnFromWall(Func<Vector3I, BlockId> getNeighbor) => FindWall(getNeighbor) is int wall ? TurnAround(wall) : 0;

    /// <summary>In a narrow place, a wall with room in front of it. In a corner, any of the two.</summary>
    private static int? FindWall(Func<Vector3I, BlockId> getNeighbor) =>
        FindSide(side => IsWall(getNeighbor(side)) && !IsWall(getNeighbor(-side))) ?? FindSide(side => IsWall(getNeighbor(side)));

    private static bool IsWall(BlockId neighbor) => BlockRegistry.IsOpaque(neighbor);

    private static int? FindSide(Func<Vector3I, bool> isWanted) =>
        Enumerable.Range(0, Fronts.Length).Where(turns => isWanted(Fronts[turns])).Cast<int?>().FirstOrDefault();

    private static int TurnAround(int turns) => (turns + Fronts.Length / 2) % Fronts.Length;
}
