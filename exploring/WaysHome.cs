using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Where a player who is far away may want to go back to: the towns, and what they left somewhere on the way.</summary>
public class WaysHome(Towns towns)
{
    /// <summary>A chest that far from every town, in blocks, is a place of its own.</summary>
    private const float BaseDistance = 100.0f;
    private const string TradeCounterKey = "trade_counter";

    /// <summary>In a straight line.</summary>
    public bool IsAtHome(Vector3 position) => Chests.Any(chest => position.DistanceTo(chest) < TownWork.WorkDistance);

    /// <summary>The towns in their order, then the nearest chest elsewhere. Empty as long as nothing is built.</summary>
    public IReadOnlyList<Place> List(Vector3 from)
    {
        List<Place> places = towns.All
            .Select(town => FindCenter(town) is Vector3I center ? new Place(town.Name, center) : null)
            .OfType<Place>()
            .ToList();
        IEnumerable<Place> chests = Chests
            .Where(chest => places.All(place => place.Position.DistanceTo(chest) > BaseDistance))
            .OrderBy(chest => from.DistanceSquaredTo(chest))
            .Take(1)
            .Select(chest => new Place("Your chest", chest));
        return [.. places, .. chests];
    }

    private IEnumerable<Vector3I> Chests => towns.Fixtures.Find(VoxelTown.Chests.BlockKey);

    /// <summary>The first town has no flag: people know it by its Trade Spot, and before that by its first bed.</summary>
    private static Vector3I? FindCenter(Town town) =>
        town.Flag ?? town.Fixtures.Find(TradeCounterKey).Concat(town.Fixtures.Find("bed")).Cast<Vector3I?>().FirstOrDefault();
}
