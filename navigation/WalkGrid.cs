using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>One move to a neighbor cell. The cost of a step on ordinary flat ground is its length in blocks.</summary>
public readonly record struct WalkStep(Vector3I Cell, float Cost);

/// <summary>
/// Knows where someone two blocks tall can stand, and how they can step from one cell to the next. A cell is the
/// position of the block that contains their feet.
/// </summary>
/// <param name="isFurniture">Whether a block is something that people don't climb on if they can walk around it.</param>
public class WalkGrid(Func<Vector3I, bool> isSolid, Func<Vector3I, bool> isWater, Func<Vector3I, double> getGroundSpeed, Func<Vector3I, bool>? isFurniture = null)
{
    /// <summary>The deepest step down, in blocks. A step up is one block at most.</summary>
    private const int MaxDrop = 3;
    /// <summary>
    /// How many times more a step in water costs than one on the ground. Villagers only
    /// swim if the way around is long.
    /// </summary>
    private const float WaterCost = 4.0f;
    /// <summary>The extra cost of each block up or down.</summary>
    public const float HeightCost = 0.5f;
    /// <summary>The extra cost of a step onto furniture. Villagers prefer to walk this many blocks more.</summary>
    private const float FurnitureCost = 12.0f;

    /// <summary>A closed place with fewer cells than this has no way out. Larger ones aren't checked, to stay fast.</summary>
    private const int MaxClosedCells = 60;

    private static readonly Vector3I[] Directions =
    [
        new(1, 0, 0), new(-1, 0, 0), new(0, 0, 1), new(0, 0, -1),
        new(1, 0, 1), new(1, 0, -1), new(-1, 0, 1), new(-1, 0, -1),
    ];

    /// <summary>
    /// Creates a grid over these blocks. It always reads the current blocks, so later changes are taken into account.
    /// </summary>
    /// <param name="canOpenDoors">Whether those who walk there go through doors. If not, a door is like a wall.</param>
    public static WalkGrid Over(IBlockSpace blocks, bool canOpenDoors = true) => new(
        cell => BlockRegistry.GetType(blocks.GetBlock(cell)) is BlockType type && (type.IsSolid || (type.IsBarrier && !canOpenDoors)),
        cell => blocks.GetBlock(cell) == BlockId.Water,
        block => BlockRegistry.GetType(blocks.GetBlock(block)).WalkSpeedRatio,
        cell => BlockRegistry.GetType(blocks.GetBlock(cell)) is { IsFixture: true, IsSolid: true, ReplacesGround: false });

    public bool IsSolid(Vector3I cell) => isSolid(cell);

    public bool IsWater(Vector3I cell) => isWater(cell);

    /// <summary>How fast one walks in that cell, depending on the ground. 1 is the normal speed.</summary>
    public double GetSpeedRatio(Vector3I cell) => getGroundSpeed(cell + Vector3I.Down);

    /// <summary>Whether someone can be in that cell, either on solid ground or swimming at the surface of water.</summary>
    public bool CanStand(Vector3I cell)
    {
        Vector3I head = cell + Vector3I.Up;
        if (isSolid(cell) || isSolid(head))
            return false;
        return isWater(cell) ? !isWater(head) : isSolid(cell + Vector3I.Down);
    }

    /// <summary>Whether someone in that cell stands on furniture, such as a chest or a table.</summary>
    public bool IsOnFurniture(Vector3I cell) => isFurniture?.Invoke(cell + Vector3I.Down) ?? false;

    /// <summary>A cell beside the block where someone can stand to use it. Null if there is none.</summary>
    public Vector3I? FindCellBeside(Vector3I block) =>
        (from height in new[] { 0, -1, 1 } from direction in Directions select block + direction + height * Vector3I.Up)
            .Where(CanStand)
            .Cast<Vector3I?>()
            .FirstOrDefault();

    /// <summary>
    /// The dry cells where one can stand to reach one of the blocks, those nearest to origin first. The top of furniture
    /// comes last.
    /// </summary>
    /// <param name="reachSideways">How far away the cell can be, in blocks. With 1, it is directly beside the block and never diagonal, because there could be a wall in between.</param>
    /// <param name="reachUp">How much higher than the feet the block can be, in blocks.</param>
    public IReadOnlyList<Vector3I> ListCellsAround(IEnumerable<Vector3I> targets, Vector3I origin, int reachSideways = 1, int reachUp = 1) =>
        (from target in targets
         from x in Enumerable.Range(-reachSideways, 2 * reachSideways + 1)
         from z in Enumerable.Range(-reachSideways, 2 * reachSideways + 1)
         where Math.Abs(x) + Math.Abs(z) <= reachSideways
         from y in Enumerable.Range(-reachUp, reachUp + 2)
         let cell = target + new Vector3I(x, y, z)
         where CanStand(cell) && !isWater(cell)
         orderby IsOnFurniture(cell), (cell - origin).LengthSquared()
         select cell).ToList();

    public IEnumerable<WalkStep> ListSteps(Vector3I from)
    {
        foreach (Vector3I direction in Directions)
        {
            if (FindLanding(from, direction) is Vector3I landing)
                yield return new WalkStep(landing, GetCost(from, landing));
        }
    }

    /// <summary>
    /// Whether one can walk away from this cell. False in a small closed place, such as a corner behind furniture.
    /// </summary>
    public bool HasWayOut(Vector3I cell)
    {
        HashSet<Vector3I> reached = [cell];
        Queue<Vector3I> toExplore = new(reached);
        while (reached.Count < MaxClosedCells && toExplore.TryDequeue(out Vector3I from))
        {
            foreach (WalkStep step in ListSteps(from).Where(step => reached.Add(step.Cell)))
            {
                toExplore.Enqueue(step.Cell);
            }
        }
        return reached.Count >= MaxClosedCells;
    }

    /// <summary>
    /// Whether one step from one cell to the other is possible. Ask again before each step of a path,
    /// because the blocks may have changed.
    /// </summary>
    public bool CanStep(Vector3I from, Vector3I to)
    {
        Vector3I direction = (to - from) with { Y = 0 };
        return CanStand(from) && FindLanding(from, direction) == to;
    }

    private Vector3I? FindLanding(Vector3I from, Vector3I direction)
    {
        Vector3I ahead = from + direction;
        if (CanStand(ahead))
            return IsCornerFree(from, direction) ? ahead : null;
        bool isDiagonal = direction.X != 0 && direction.Z != 0;
        if (isDiagonal)
            return null;
        return isSolid(ahead) ? FindStepUp(from, ahead) : FindDrop(ahead);
    }

    /// <summary>Whether nothing blocks the corners of a diagonal step, which passes over two other cells.</summary>
    private bool IsCornerFree(Vector3I from, Vector3I direction) =>
        CanStand(from + direction with { X = 0 }) && CanStand(from + direction with { Z = 0 });

    private Vector3I? FindStepUp(Vector3I from, Vector3I ahead)
    {
        bool hasRoomToJump = !isSolid(from + 2 * Vector3I.Up);
        Vector3I top = ahead + Vector3I.Up;
        return hasRoomToJump && CanStand(top) ? top : null;
    }

    private Vector3I? FindDrop(Vector3I ahead)
    {
        if (isSolid(ahead + Vector3I.Up))
            return null;
        for (int depth = 1; depth <= MaxDrop; depth++)
        {
            Vector3I landing = ahead + depth * Vector3I.Down;
            if (CanStand(landing))
                return landing;
        }
        return null;
    }

    private float GetCost(Vector3I from, Vector3I to)
    {
        Vector3I offset = to - from;
        float length = offset.X != 0 && offset.Z != 0 ? Mathf.Sqrt2 : 1.0f;
        return length * (isWater(to) ? WaterCost : 1.0f / (float)GetSpeedRatio(to))
            + Mathf.Abs(offset.Y) * HeightCost
            + (IsOnFurniture(to) ? FurnitureCost : 0.0f);
    }
}
