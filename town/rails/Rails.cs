using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>The network of rails, which finds the route of a minecart from the chest beside it to another chest.</summary>
public class Rails
{
    public static readonly StringName BlockKey = "rail";
    public static readonly StringName MinecartKey = "minecart";

    private static readonly Vector3I[] Sides = [Vector3I.Right, Vector3I.Left, Vector3I.Back, Vector3I.Forward];
    /// <summary>The heights of a neighboring rail compared with this one: rails can go up or down one block at a time.</summary>
    private static readonly Vector3I[] Heights = [Vector3I.Zero, Vector3I.Up, Vector3I.Down];

    private readonly Fixtures _fixtures;
    private readonly Func<Vector3I, Chest?> _findChest;

    /// <summary>Raised when a rail or a minecart is placed or removed at that position.</summary>
    public event Action<Vector3I>? Changed;

    /// <param name="findChest">Finds a chest of any town. Returns null if there is no chest at that position.</param>
    public Rails(Fixtures fixtures, Func<Vector3I, Chest?> findChest)
    {
        _fixtures = fixtures;
        _findChest = findChest;
        fixtures.Added += (position, _) => Report(position);
        fixtures.Removed += Report;

        void Report(Vector3I position) => Changed?.Invoke(position);
    }

    public bool IsRail(Vector3I position) => _fixtures.Find(BlockKey).Contains(position);

    /// <summary>The rails and minecarts connected to this position, including those one block higher or lower.</summary>
    public IEnumerable<Vector3I> ListLinks(Vector3I position) =>
        ListAround(position).Where(cell => IsRail(cell) || _fixtures.Find(MinecartKey).Contains(cell));

    /// <summary>
    /// The middle of the track on this block. If a connected rail is higher, this one is a ramp, so
    /// its middle is half a block up.
    /// </summary>
    public Vector3 GetMiddle(Vector3I position) =>
        position + new Vector3(0.5f, ListLinks(position).Any(link => link.Y > position.Y) ? 0.5f : 0.0f, 0.5f);

    /// <summary>The point where the tracks of two connected rails meet.</summary>
    public static Vector3 GetJoint(Vector3I position, Vector3I link) =>
        new((position.X + link.X + 1) / 2.0f, Math.Max(position.Y, link.Y), (position.Z + link.Z + 1) / 2.0f);

    public Chest? FindChest(Vector3I position) => _findChest(position);

    /// <summary>A chest on one of the four sides of the position. Null if there is none.</summary>
    /// <param name="except">A chest to ignore.</param>
    public Vector3I? FindChestBeside(Vector3I position, Vector3I? except = null) => Sides
        .Select(side => position + side)
        .Where(cell => cell != except && FindChest(cell) != null)
        .Cast<Vector3I?>()
        .FirstOrDefault();

    /// <summary>The shortest way from the minecart to a rail beside another chest than its own. Null if there is none.</summary>
    public IReadOnlyList<Vector3I>? FindRoute(Vector3I minecart)
    {
        Vector3I? ownChest = FindChestBeside(minecart);
        Dictionary<Vector3I, Vector3I> previous = new() { [minecart] = minecart };
        Queue<Vector3I> toExplore = new([minecart]);
        while (toExplore.TryDequeue(out Vector3I cell))
        {
            if (cell != minecart && FindChestBeside(cell, except: ownChest) != null)
                return BuildRoute(previous, cell);
            foreach (Vector3I next in ListAround(cell).Where(IsRail).Where(next => previous.TryAdd(next, cell)))
            {
                toExplore.Enqueue(next);
            }
        }
        return null;
    }

    private static IEnumerable<Vector3I> ListAround(Vector3I position) =>
        from side in Sides
        from height in Heights
        select position + side + height;

    private static List<Vector3I> BuildRoute(Dictionary<Vector3I, Vector3I> previous, Vector3I end)
    {
        List<Vector3I> route = [end];
        while (previous[route[^1]] != route[^1])
        {
            route.Add(previous[route[^1]]);
        }
        route.Reverse();
        return route;
    }
}
