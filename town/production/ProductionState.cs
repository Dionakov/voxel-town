using System.Collections.Generic;
using System.Linq;

namespace VoxelTown;

/// <summary>What a save keeps about the production of the last day.</summary>
/// <param name="Hours">The current hour is first, the oldest one is last.</param>
public sealed record ProductionState(double SecondsInHour, IReadOnlyList<SavedHour> Hours)
{
    private const string SecondsKey = "seconds_in_hour";
    private const string HoursKey = "hours";

    public Godot.Collections.Dictionary Export() => new()
    {
        [SecondsKey] = SecondsInHour,
        [HoursKey] = new Godot.Collections.Array(Hours.Select(SavedHour.Export)),
    };

    public static ProductionState Import(Godot.Collections.Dictionary data) => new(
        data.GetValueOrDefault(SecondsKey, 0.0),
        data.GetValueOrDefault(HoursKey, new Godot.Collections.Array()).Select(SavedHour.Import).ToList());
}
