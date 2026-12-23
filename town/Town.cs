using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>What people build and own: furniture, buildings, stock, trade. One object per town, so that there can be several.</summary>
public class Town
{
    public Fixtures Fixtures { get; }
    public BuildingInspector Buildings { get; }
    public Chests Chests { get; }
    public StockGoals Goals { get; }
    public Trade Trade { get; }
    public Recruiter Recruiter { get; }

    private readonly Villagers _villagers;

    /// <param name="edits">Holds what was built before.</param>
    public Town(WorldEdits edits, IBlockSpace blocks, WalkGrid grid, Villagers villagers, ItemCatalog items, Traits traits, PeopleMaker peopleMaker)
    {
        _villagers = villagers;
        Fixtures = new Fixtures(edits, blocks.GetBlock);
        Buildings = new BuildingInspector(BuildingInspector.LoadTypes(), Fixtures, blocks);
        Chests = new Chests(Fixtures, items);
        Goals = new StockGoals(StockGoals.LoadTasks(), Chests, items);
        villagers.Work = new TownWork(blocks, grid, Fixtures, Buildings, Chests, Goals, villagers.Claims, items, new SeededRandom(GD.Randi()));
        Trade = new Trade(new PriceBook(), peopleMaker);
        Recruiter = new Recruiter(Trade, traits, Buildings, villagers, grid);
    }

    public TownState GetState() => new(Trade.GetState(), Chests.GetState(), Goals.GetState());

    /// <summary>Call once, after the villagers are back.</summary>
    /// <param name="state">Null for a new town.</param>
    public void Start(TownState? state)
    {
        if (state?.Trade != null)
        {
            Trade.Restore(state.Trade);
        }
        if (state?.Chests != null)
        {
            Chests.Restore(state.Chests);
        }
        if (state?.Goals != null)
        {
            Goals.Restore(state.Goals);
        }
        Trade.FillForHire(_villagers.All.Select(villager => villager.Person.Name));
    }

    public void OnBlockChanged(Vector3I position)
    {
        Fixtures.OnBlockChanged(position);
        Buildings.OnBlockChanged(position);
    }

    /// <summary>Null if that block can be broken.</summary>
    public string? ExplainProtection(Vector3I position) =>
        Chests.Find(position) is { IsEmpty: false } ? "Empty the chest before you break it" : null;

    public void Tick(double delta) => Trade.Prices.Tick(delta);
}
