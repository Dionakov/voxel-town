using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Lists the places that a player who is far away may want to return to: the towns,
/// and chests placed somewhere else.
/// </summary>
public class WaysHome(Towns towns)
{
    /// <summary>A chest farther than this from every town counts as a place of its own, in blocks.</summary>
    private const float BaseDistance = 100.0f;
    private const string TradeCounterKey = "trade_counter";

    /// <summary>Whether the player is close to one of their chests, so that they need no directions.</summary>
    public bool IsAtHome(Vector3 position) => Chests.Any(chest => position.DistanceTo(chest) < TownWork.WorkDistance);

    /// <summary>
    /// The towns in the order of their founding, then the nearest chest outside the towns. Empty if the
    /// player hasn't built anything yet.
    /// </summary>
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

    /// <summary>
    /// The position that stands for the town. The first town has no flag, so its Trade Spot is used, or its first bed
    /// if there is no Trade Spot yet.
    /// </summary>
    private static Vector3I? FindCenter(Town town) =>
        town.Flag ?? town.Fixtures.Find(TradeCounterKey).Concat(town.Fixtures.Find("bed")).Cast<Vector3I?>().FirstOrDefault();
}
