using System.Collections.Generic;
using System.Linq;

namespace VoxelTown;

/// <summary>What a save keeps about the past days of a town.</summary>
/// <param name="Days">From the oldest day to the latest one.</param>
public sealed record HistoryState(double SecondsInDay, IReadOnlyList<TownDay> Days)
{
    private const string SecondsKey = "seconds_in_day";
    private const string DaysKey = "days";

    public Godot.Collections.Dictionary Export() => new()
    {
        [SecondsKey] = SecondsInDay,
        [DaysKey] = new Godot.Collections.Array(Days.Select(TownDay.Export)),
    };

    public static HistoryState Import(Godot.Collections.Dictionary data) => new(
        data.GetValueOrDefault(SecondsKey, 0.0),
        data.GetValueOrDefault(DaysKey, new Godot.Collections.Array()).Select(TownDay.Import).OfType<TownDay>().ToList());
}
