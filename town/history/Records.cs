using System;
using System.Collections.Generic;
using System.Linq;

namespace VoxelTown;

/// <summary>
/// Detects when a villager is the first of the town to make a lot of one item, so that the game can announce it.
/// </summary>
public class Records(Villagers villagers)
{
    public const int Threshold = 100;

    public event Action<Person, ItemDefinition>? Broken;

    /// <summary>Call it after the items have been added to the worker's own count.</summary>
    public void OnMade(Worker worker, ItemDefinition item, int count)
    {
        int total = CountMade(worker, item);
        if (total < Threshold || total - count >= Threshold)
            return;
        Villager maker = villagers.All.First(villager => villager.Worker == worker);
        if (villagers.All.All(villager => villager == maker || CountMade(villager.Worker, item) < Threshold))
        {
            Broken?.Invoke(maker.Person, item);
        }
    }

    private static int CountMade(Worker worker, ItemDefinition item) => worker.Made.GetValueOrDefault(item.Id);
}
