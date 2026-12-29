using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>All the towns of the world, and what they share: rails and money.</summary>
public class Towns
{
    /// <summary>The fixtures of the whole world.</summary>
    public Fixtures Fixtures { get; }
    public Rails Rails { get; }
    public Purse Purse { get; } = new();
    /// <summary>All the towns. The first one is where the game started.</summary>
    public IReadOnlyList<Town> All => _towns;
    public Town First => _towns[0];

    private readonly List<Town> _towns = [];
    private readonly Country _country;

    /// <param name="edits">The player's changes to the world, which contain every fixture already built.</param>
    /// <param name="createVillagers">Creates the empty group of villagers of a new town.</param>
    /// <param name="isPlayerAt">Whether the player's body is in that cell.</param>
    public Towns(WorldEdits edits, IBlockSpace blocks, WalkGrid grid, Func<Villagers> createVillagers, Func<Vector3I, bool> isPlayerAt, ItemCatalog items, Traits traits, PeopleMaker peopleMaker)
    {
        Fixtures = new Fixtures(edits, blocks.GetBlock);
        Rails = new Rails(Fixtures, position => FindAt(position).Chests.Find(position));
        _country = new Country(blocks, grid, cell => isPlayerAt(cell) || IsAnybodyAt(cell), Rails, Purse, items, traits, peopleMaker);
        _towns.Add(new Town(_country, Fixtures, createVillagers(), "Home town"));
    }

    /// <summary>The town that owns the land at that position.</summary>
    public Town FindAt(Vector3I _) => First;

    /// <summary>Runs the action on every town.</summary>
    public void ForEach(Action<Town> action) => _towns.ForEach(action);

    public bool IsAnybodyAt(Vector3I cell) => _towns.Any(town => town.Villagers.OverlapsBlock(cell));

    /// <summary>The villager on that line who is nearest to its start. Null if there is none.</summary>
    public Villager? FindOnLine(Vector3 start, Vector3 end) => _towns
        .Select(town => town.Villagers.FindOnLine(start, end))
        .OfType<Villager>()
        .MinBy(villager => villager.Position.DistanceSquaredTo(start));

    public Town FindTownOf(Villager villager) => _towns.First(town => town.Villagers.All.Contains(villager));

    /// <summary>How much of the goal's target all the towns have together.</summary>
    public int CountFor(Goal goal) => _towns.Sum(town => town.CountFor(goal));

    /// <summary>Why the player can't break the block at that position. Null if they can.</summary>
    public string? ExplainProtection(Vector3I position) => _country.Blocks.GetBlock(position) == BlockRegistry.GetByKey(OldChests.BlockKey).Id
        ? "Open it instead: breaking it would ruin what's inside"
        : FindAt(position).ExplainProtection(position);

    public void OnBlockChanged(Vector3I position)
    {
        Fixtures.OnBlockChanged(position);
        foreach (Town town in _towns)
        {
            town.OnBlockChanged(position);
        }
    }

    public void Tick(double delta)
    {
        foreach (Town town in _towns)
        {
            town.Tick(delta);
        }
    }
}
