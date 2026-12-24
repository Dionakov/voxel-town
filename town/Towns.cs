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
    public Shipments Shipments { get; }
    /// <summary>The first one is where the game started.</summary>
    public IReadOnlyList<Town> All => _towns;
    public Town First => _towns[0];

    private static readonly string[] Names = ["Home town", "Second town", "Third town", "Fourth town", "Fifth town"];

    private readonly List<Town> _towns = [];
    private readonly Country _country;
    private readonly Func<Villagers> _createVillagers;

    private event Action<Town>? Added;

    /// <param name="edits">Holds what was built before.</param>
    /// <param name="createVillagers">Gives the people of one town, nobody at first.</param>
    /// <param name="isPlayerAt">The player's body takes space there.</param>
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

    /// <summary>The town that this place belongs to.</summary>
    public Town FindAt(Vector3I position) => _towns.Find(town => town.IsAroundFlag(position)) ?? First;

    private bool IsAroundFlag(Vector3I position) => _towns.Exists(town => town.IsAroundFlag(position));

    /// <summary>For the towns there are now, and for each new one.</summary>
    public void ForEach(Action<Town> action)
    {
        _towns.ForEach(action);
        Added += action;
    }

    /// <summary>It takes over everything around its flag. Call its Start() once its villagers are there.</summary>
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

    /// <summary>Call before the first town starts, so that it doesn't look for the goods of the others.</summary>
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

    /// <summary>What the first town already had there: the goods in the chests and minecarts, and the construction sites.</summary>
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

    /// <summary>The nearest to the start, among the villagers on that line. Null if there's none.</summary>
    public Villager? FindOnLine(Vector3 start, Vector3 end) => _towns
        .Select(town => town.Villagers.FindOnLine(start, end))
        .OfType<Villager>()
        .MinBy(villager => villager.Position.DistanceSquaredTo(start));

    /// <summary>To a free bed of another town. Returns false, and changes nothing, when there's none or while the villager is away.</summary>
    public bool Move(Villager villager, Town destination)
    {
        if (villager.Worker.IsAway || destination.Recruiter.FindFreeBed() is not Vector3I bed || _country.Grid.FindCellBeside(bed) is not Vector3I cell)
            return false;
        destination.TakeIn(FindTownOf(villager).Villagers.Remove(villager), cell, bed);
        return true;
    }

    public Town FindTownOf(Villager villager) => _towns.First(town => town.Villagers.All.Contains(villager));

    /// <summary>How many of what a goal wants there are, in all the towns.</summary>
    public int CountFor(Goal goal) =>
        goal.Kind == GoalKind.GoodsBetweenTowns ? Shipments.DeliveredCount : _towns.Sum(town => town.CountFor(goal));

    /// <summary>Null if that block can be broken.</summary>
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
