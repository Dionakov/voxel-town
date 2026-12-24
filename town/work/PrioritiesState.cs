using System.Collections.Generic;
using System.Linq;

namespace VoxelTown;

/// <summary>
/// What a save keeps about the orders that the player chose for groups: lists of
/// duty ids, by crew id or job name.
/// </summary>
public sealed record PrioritiesState(IReadOnlyDictionary<string, IReadOnlyList<string>> GroupOrders)
{
    public Godot.Collections.Dictionary Export()
    {
        Godot.Collections.Dictionary data = [];
        foreach ((string group, IReadOnlyList<string> order) in GroupOrders)
        {
            data[group] = order.ToArray();
        }
        return data;
    }

    public static PrioritiesState Import(Godot.Collections.Dictionary data) =>
        new(data.ToDictionary(entry => entry.Key.AsString(), IReadOnlyList<string> (entry) => entry.Value.AsStringArray().Distinct().ToList()));
}
