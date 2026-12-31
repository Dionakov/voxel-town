using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// The places far away that the map shows: the settlers that the player has met, and the nearest ruins once a scout
/// lives in the town.
/// </summary>
/// <param name="listRuins">Returns the ruins around a position, nearest first.</param>
public class FarPlaces(Settlers settlers, Town town, Func<Vector3I, IEnumerable<LandmarkPlan>> listRuins)
{
    /// <summary>How many ruins a scout knows around the player.</summary>
    public const int RuinCount = 12;

    /// <summary>Slow, so don't call it at every frame.</summary>
    public IReadOnlyList<Place> List(Vector3I around)
    {
        IEnumerable<Place> met = settlers.Met.All.Select(settler => new Place(settler.NameWithTitle, settler.Cell));
        bool hasScout = town.Villagers.All.Any(villager => villager.Worker.Trait.KnowsFarPlaces);
        IEnumerable<Place> ruins = hasScout ? listRuins(around).Take(RuinCount).Select(ruin => new Place(ruin.Landmark.Name, ruin.Origin)) : [];
        return [.. met, .. ruins];
    }
}
