using System.Collections.Generic;
using System.Linq;

namespace VoxelTown;

/// <summary>What the player wants each group to do first: the ids of the duties, by crew or job.</summary>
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
