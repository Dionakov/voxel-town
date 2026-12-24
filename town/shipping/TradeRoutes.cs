using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Finds the fastest way between two places, on the roads where that saves time and straight ahead elsewhere.
/// Most of the way isn't loaded, so nothing but the roads is known about the ground.
/// </summary>
/// <param name="fixtures">With the paving of the whole world.</param>
public class TradeRoutes(Fixtures fixtures)
{
    /// <summary>In blocks. All the paving in a square counts as one place, or a long road would have thousands of them.</summary>
    private const int SquareSize = 4;

    /// <summary>Goes from place to place, always on from the one that is reached first.</summary>
    public TradeRoute Find(Vector3I from, Vector3I to)
    {
        List<Vector3> places = [from, .. ListRoadPlaces(), to];
        double[] seconds = places.Select(_ => double.PositiveInfinity).ToArray();
        int[] previous = new int[places.Count];
        HashSet<int> left = Enumerable.Range(0, places.Count).ToHashSet();
        int end = places.Count - 1;
        seconds[0] = 0.0;
        while (true)
        {
            int reached = left.MinBy(place => seconds[place]);
            if (reached == end)
                return new TradeRoute(FollowBack(places, previous));
            left.Remove(reached);
            foreach (int next in left)
            {
                double arrival = seconds[reached] + Connect(places, reached, next).Seconds;
                if (arrival < seconds[next])
                {
                    seconds[next] = arrival;
                    previous[next] = reached;
                }
            }
        }
    }

    private static List<RoutePart> FollowBack(IReadOnlyList<Vector3> places, int[] previous)
    {
        List<RoutePart> parts = [];
        for (int place = places.Count - 1; place != 0; place = previous[place])
        {
            parts.Add(Connect(places, previous[place], place));
        }
        parts.Reverse();
        return parts;
    }

    /// <summary>The first and the last place are not on a road.</summary>
    private static RoutePart Connect(IReadOnlyList<Vector3> places, int from, int to) =>
        new(places[from], places[to], from != 0 && to != places.Count - 1 && AreNeighbours(GetSquare(places[from]), GetSquare(places[to])));

    private static bool AreNeighbours(Vector2I one, Vector2I other) => Math.Abs(one.X - other.X) <= 1 && Math.Abs(one.Y - other.Y) <= 1;

    /// <summary>The middle of the paving in each square, where the feet are.</summary>
    private IEnumerable<Vector3> ListRoadPlaces() => fixtures.Find(RoadKind.Paved.BlockKey)
        .GroupBy(block => GetSquare(block))
        .Select(square => square.Aggregate(Vector3.Zero, (sum, block) => sum + block) / square.Count() + new Vector3(0.5f, 1.0f, 0.5f));

    private static Vector2I GetSquare(Vector3 place) =>
        new(Mathf.FloorToInt(place.X / SquareSize), Mathf.FloorToInt(place.Z / SquareSize));
}
