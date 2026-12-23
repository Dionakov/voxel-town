using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Every town, and what they share.</summary>
public class Towns
{
    /// <summary>In the whole world.</summary>
    public Fixtures Fixtures { get; }
    public Rails Rails { get; }
    public Purse Purse { get; } = new();
    /// <summary>The first one is where the game started.</summary>
    public IReadOnlyList<Town> All => _towns;
    public Town First => _towns[0];

    private readonly List<Town> _towns = [];

    /// <param name="edits">Holds what was built before.</param>
    /// <param name="createVillagers">Gives the people of one town, nobody at first.</param>
    /// <param name="isPlayerAt">The player's body takes space there.</param>
    public Towns(WorldEdits edits, IBlockSpace blocks, WalkGrid grid, Func<Villagers> createVillagers, Func<Vector3I, bool> isPlayerAt, ItemCatalog items, Traits traits, PeopleMaker peopleMaker)
    {
        Fixtures = new Fixtures(edits, blocks.GetBlock);
        Rails = new Rails(Fixtures, position => FindAt(position).Chests.Find(position));
        Country country = new(blocks, grid, cell => isPlayerAt(cell) || IsAnybodyAt(cell), Rails, Purse, items, traits, peopleMaker);
        _towns.Add(new Town(country, Fixtures.CreatePart(_ => true), createVillagers()));
    }

    /// <summary>The town that this place belongs to.</summary>
    public Town FindAt(Vector3I _position) => First;

    public bool IsAnybodyAt(Vector3I cell) => _towns.Any(town => town.Villagers.OverlapsBlock(cell));

    /// <summary>The nearest to the start, among the villagers on that line. Null if there's none.</summary>
    public Villager? FindOnLine(Vector3 start, Vector3 end) => _towns
        .Select(town => town.Villagers.FindOnLine(start, end))
        .OfType<Villager>()
        .MinBy(villager => villager.Position.DistanceSquaredTo(start));

    /// <summary>How many of what a goal wants there are, in all the towns.</summary>
    public int CountFor(Goal goal) => _towns.Sum(town => town.CountFor(goal));

    /// <summary>Null if that block can be broken.</summary>
    public string? ExplainProtection(Vector3I position) => FindAt(position).ExplainProtection(position);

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
