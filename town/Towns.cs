using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>All the towns of the world, and what they share: rails, money and shipments.</summary>
public class Towns
{
    /// <summary>The fixtures of the whole world. Each town also has its own, limited to its land.</summary>
    public Fixtures Fixtures { get; }
    public Rails Rails { get; }
    public Purse Purse { get; } = new();
    public Shipments Shipments { get; }
    /// <summary>All the towns. The first one is where the game started.</summary>
    public IReadOnlyList<Town> All => _towns;
    public Town First => _towns[0];

    private static readonly string[] Names = ["Home town", "Second town", "Third town", "Fourth town", "Fifth town"];

    private readonly List<Town> _towns = [];
    private readonly Country _country;
    private readonly Func<Villagers> _createVillagers;

    private event Action<Town>? Added;

    /// <param name="edits">The player's changes to the world, which contain every fixture already built.</param>
    /// <param name="createVillagers">Creates the empty group of villagers of a new town.</param>
    /// <param name="isPlayerAt">Whether the player's body is in that cell.</param>
    public Towns(WorldEdits edits, IBlockSpace blocks, WalkGrid grid, Func<Villagers> createVillagers, Func<Vector3I, bool> isPlayerAt, ItemCatalog items, Traits traits, PeopleMaker peopleMaker)
    {
        Fixtures = new Fixtures(edits, blocks.GetBlock);
        Rails = new Rails(Fixtures, position => FindAt(position).Chests.Find(position));
        Shipments = new Shipments(this, new TradeRoutes(Fixtures));
        _createVillagers = createVillagers;
        _country = new Country(blocks, grid, cell => isPlayerAt(cell) || IsAnybodyAt(cell), Rails, Purse, items, traits, peopleMaker);
        _towns.Add(new Town(_country, Fixtures.CreatePart(position => !IsAroundFlag(position)), createVillagers(), GetNextName()));
        ForEach(OpenToTrade);
    }

    private void OpenToTrade(Town town)
    {
        town.Goals.HasNeighbours = () => _towns.Count > 1;
        town.Villagers.Work!.AddSpecialJob(Jobs.Carrier, (worker, work) => Shipments.FindErrand(town, worker, work));
    }

    /// <summary>The town that owns the land at that position.</summary>
    public Town FindAt(Vector3I position) => _towns.Find(town => town.IsAroundFlag(position)) ?? First;

    private bool IsAroundFlag(Vector3I position) => _towns.Exists(town => town.IsAroundFlag(position));

    /// <summary>Runs the action on every existing town now, and on each new town when it is added.</summary>
    public void ForEach(Action<Town> action)
    {
        _towns.ForEach(action);
        Added += action;
    }

    /// <summary>
    /// Creates a town around the flag, which takes over the land there from the first town. Call Start() on the
    /// result once its villagers are added.
    /// </summary>
    public Town Add(Vector3I flag)
    {
        Town town = new(_country, Fixtures.CreatePart(position => Town.IsAround(position, flag)), _createVillagers(), GetNextName(), flag);
        TakeOver(town);
        _towns.Add(town);
        First.Fixtures.GiveUp(town.IsAroundFlag);
        Added?.Invoke(town);
        return town;
    }

    private string GetNextName() => Names.ElementAtOrDefault(_towns.Count) ?? $"Town {_towns.Count + 1}";

    public NewTownsState GetNewTownsState() => new(_towns
        .Where(town => town.Flag != null)
        .Select(town => new NewTownState(town.Flag!.Value, town.Villagers.GetState(), town.GetState()))
        .ToList(), Shipments.GetState());

    /// <summary>
    /// Restores every town except the first one. Call it before the first town starts, which would otherwise still
    /// own the chests and minecarts on their land.
    /// </summary>
    public void Restore(NewTownsState state)
    {
        foreach (NewTownState saved in state.Towns)
        {
            Town town = Add(saved.Flag);
            town.Villagers.Restore(saved.Villagers);
            town.Start(saved.Town);
        }
        Shipments.Restore(state.Shipments);
    }

    /// <summary>
    /// Gives the new town what the first town had on its land: the goods in the chests and
    /// minecarts, and the construction sites.
    /// </summary>
    private void TakeOver(Town town)
    {
        town.Chests.Restore(new ChestsState(Pick(First.Chests.GetState().Contents)));
        town.Minecarts.Restore(new MinecartsState(CarriedCount: 0, Pick(First.Minecarts.GetState().Loads)));
        foreach (ConstructionSite site in First.Sites.All.Where(site => town.IsAroundFlag(site.Origin)).ToList())
        {
            First.Sites.Cancel(site);
            town.Sites.Add(site);
        }

        Dictionary<Vector3I, IReadOnlyList<SavedStack>> Pick(IReadOnlyDictionary<Vector3I, IReadOnlyList<SavedStack>> goods) =>
            goods.Where(entry => town.IsAroundFlag(entry.Key)).ToDictionary();
    }

    public bool IsAnybodyAt(Vector3I cell) => _towns.Any(town => town.Villagers.OverlapsBlock(cell));

    /// <summary>The villager on that line who is nearest to its start. Null if there is none.</summary>
    public Villager? FindOnLine(Vector3 start, Vector3 end) => _towns
        .Select(town => town.Villagers.FindOnLine(start, end))
        .OfType<Villager>()
        .MinBy(villager => villager.Position.DistanceSquaredTo(start));

    /// <summary>
    /// Moves a villager to a free bed in another town. Returns false, and changes nothing, if there is no free bed or
    /// if the villager is away on a trip.
    /// </summary>
    public bool Move(Villager villager, Town destination)
    {
        if (villager.Worker.IsAway || destination.Recruiter.FindFreeBed() is not Vector3I bed || _country.Grid.FindCellBeside(bed) is not Vector3I cell)
            return false;
        destination.TakeIn(FindTownOf(villager).Villagers.Remove(villager), cell, bed);
        return true;
    }

    public Town FindTownOf(Villager villager) => _towns.First(town => town.Villagers.All.Contains(villager));

    /// <summary>How much of the goal's target all the towns have together.</summary>
    public int CountFor(Goal goal) =>
        goal.Kind == GoalKind.GoodsBetweenTowns ? Shipments.DeliveredCount : _towns.Sum(town => town.CountFor(goal));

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
        Shipments.Tick(delta);
    }
}
