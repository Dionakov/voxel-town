using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Finds the fastest route between two positions. It follows roads where that saves time, and goes in a straight
/// line elsewhere: most of the way isn't loaded, so roads are the only thing known about the ground.
/// </summary>
/// <param name="fixtures">The fixtures of the whole world, which include the paving of the roads.</param>
public class TradeRoutes(Fixtures fixtures)
{
    /// <summary>
    /// The size of a square of ground, in blocks. All the paving in one square counts as one place, so that a long
    /// road doesn't give thousands of places to search.
    /// </summary>
    private const int SquareSize = 4;

    /// <summary>
    /// Finds the fastest route with Dijkstra's algorithm: it always continues from the place
    /// that can be reached the soonest.
    /// </summary>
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

    /// <summary>
    /// The part of a route between two places. The first and the last place are the ends of the
    /// route, which are never on a road.
    /// </summary>
    private static RoutePart Connect(IReadOnlyList<Vector3> places, int from, int to) =>
        new(places[from], places[to], from != 0 && to != places.Count - 1 && AreNeighbours(GetSquare(places[from]), GetSquare(places[to])));

    private static bool AreNeighbours(Vector2I one, Vector2I other) => Math.Abs(one.X - other.X) <= 1 && Math.Abs(one.Y - other.Y) <= 1;

    /// <summary>
    /// One place for each square that has paving: the average position of its paving, at the height of the feet.
    /// </summary>
    private IEnumerable<Vector3> ListRoadPlaces() => fixtures.Find(RoadKind.Paved.BlockKey)
        .GroupBy(block => GetSquare(block))
        .Select(square => square.Aggregate(Vector3.Zero, (sum, block) => sum + block) / square.Count() + new Vector3(0.5f, 1.0f, 0.5f));

    private static Vector2I GetSquare(Vector3 place) =>
        new(Mathf.FloorToInt(place.X / SquareSize), Mathf.FloorToInt(place.Z / SquareSize));
}
