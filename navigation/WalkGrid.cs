using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>One move to a neighbor cell. The cost of a step on ordinary flat ground is its length in blocks.</summary>
public readonly record struct WalkStep(Vector3I Cell, float Cost);

/// <summary>
/// Where someone two blocks tall can stand, and how they get from one cell to the next. A cell is the
/// block that holds their feet.
/// </summary>
public class WalkGrid(Func<Vector3I, bool> isSolid, Func<Vector3I, bool> isWater, Func<Vector3I, double> getGroundSpeed)
{
    /// <summary>In blocks. Going up, one block is the most a villager can jump.</summary>
    public const int MaxDrop = 3;
    /// <summary>Water costs this many times more than ground: villagers swim only when the way around is long.</summary>
    public const float WaterCost = 4.0f;
    /// <summary>Added for each block up or down.</summary>
    public const float HeightCost = 0.5f;

    private static readonly Vector3I[] Directions =
    [
        new(1, 0, 0), new(-1, 0, 0), new(0, 0, 1), new(0, 0, -1),
        new(1, 0, 1), new(1, 0, -1), new(-1, 0, 1), new(-1, 0, -1),
    ];

    /// <summary>Sees the changes of the blocks.</summary>
    public static WalkGrid Over(IBlockSpace blocks) => new(
        cell => BlockRegistry.GetType(blocks.GetBlock(cell)).IsSolid,
        cell => blocks.GetBlock(cell) == BlockId.Water,
        block => BlockRegistry.GetType(blocks.GetBlock(block)).WalkSpeedRatio);

    public bool IsSolid(Vector3I cell) => isSolid(cell);

    public bool IsWater(Vector3I cell) => isWater(cell);

    /// <summary>How fast one walks there, depending on the ground: 1 is ordinary.</summary>
    public double GetSpeedRatio(Vector3I cell) => getGroundSpeed(cell + Vector3I.Down);

    /// <summary>On solid ground, or swimming at the surface of water.</summary>
    public bool CanStand(Vector3I cell)
    {
        Vector3I head = cell + Vector3I.Up;
        if (isSolid(cell) || isSolid(head))
            return false;
        return isWater(cell) ? !isWater(head) : isSolid(cell + Vector3I.Down);
    }

    /// <summary>Where to stand to use a block. Null if it's walled in.</summary>
    public Vector3I? FindCellBeside(Vector3I block) =>
        (from height in new[] { 0, -1, 1 } from direction in Directions select block + direction + height * Vector3I.Up)
            .Where(CanStand)
            .Cast<Vector3I?>()
            .FirstOrDefault();

    public IEnumerable<WalkStep> ListSteps(Vector3I from)
    {
        foreach (Vector3I direction in Directions)
        {
            if (FindLanding(from, direction) is Vector3I landing)
                yield return new WalkStep(landing, GetCost(from, landing));
        }
    }

    /// <summary>Blocks may have changed since the path was found: ask again before each step.</summary>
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

    /// <summary>A diagonal step passes over the corners of two other cells.</summary>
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
        return length * (isWater(to) ? WaterCost : 1.0f / (float)GetSpeedRatio(to)) + Mathf.Abs(offset.Y) * HeightCost;
    }
}
