using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>What a save keeps about the villagers, in the order they were added: their shirt color depends on it.</summary>
public sealed record VillagersState(IReadOnlyList<VillagerState> Villagers)
{
    public Godot.Collections.Dictionary Export() =>
        new() { ["list"] = new Godot.Collections.Array(Villagers.Select(villager => (Variant)villager.Export())) };

    /// <summary>Skips the villagers that can't be read.</summary>
    public static VillagersState Import(Godot.Collections.Dictionary data)
    {
        List<VillagerState> villagers = [];
        foreach (Variant savedVillager in data.GetValueOrDefault("list", new Godot.Collections.Array()))
        {
            if (VillagerState.Import(savedVillager) is VillagerState villager)
            {
                villagers.Add(villager);
            }
            else
            {
                GD.PushWarning($"Villagers: unreadable saved villager {savedVillager}, lost");
            }
        }
        return new VillagersState(villagers);
    }
}
