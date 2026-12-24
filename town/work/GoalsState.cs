using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>The stock goals that the player chose, by the id of their task.</summary>
public sealed record GoalsState(IReadOnlyDictionary<string, int> Goals)
{
    public Godot.Collections.Dictionary Export()
    {
        Godot.Collections.Dictionary data = [];
        foreach ((string taskId, int goal) in Goals)
        {
            data[taskId] = goal;
        }
        return data;
    }

    public static GoalsState Import(Godot.Collections.Dictionary data) =>
        new(data.Where(entry => entry.Value.IsNumber()).ToDictionary(entry => entry.Key.AsString(), entry => entry.Value.AsInt32()));
}
