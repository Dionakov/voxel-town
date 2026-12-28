using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Tells the player when a new chest lets miners work somewhere they couldn't before.</summary>
public class MiningNews
{
    public event Action<string>? Said;

    private readonly IBlockSpace _blocks;
    private readonly Towns _towns;

    public MiningNews(IBlockSpace blocks, Towns towns)
    {
        _blocks = blocks;
        _towns = towns;
        towns.Fixtures.Added += OnFixtureAdded;
    }

    private void OnFixtureAdded(Vector3I position, BlockType type)
    {
        if (type.Key != Chests.BlockKey)
            return;
        List<Vector3I> others = _towns.FindAt(position).Chests.All.Keys.Where(chest => chest != position).ToList();
        IReadOnlyList<StringName> kinds = MiningReach.ListNewKinds(_blocks, position, others);
        if (kinds.Count > 0)
        {
            Said?.Invoke($"Miners can now work here: {string.Join(", ", kinds)}");
        }
    }
}
