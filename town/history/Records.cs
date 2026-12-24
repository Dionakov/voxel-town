using System;
using System.Collections.Generic;
using System.Linq;

namespace VoxelTown;

/// <summary>Notices the first villager of the town who made a lot of something, so that the player gets to know them.</summary>
public class Records(Villagers villagers)
{
    public const int Threshold = 100;

    public event Action<Person, ItemDefinition>? Broken;

    /// <summary>Call it once it is counted for the worker.</summary>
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
