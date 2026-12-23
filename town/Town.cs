using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>What people build and own: furniture, buildings, trade. One object per town, so that there can be several.</summary>
public class Town
{
    public Fixtures Fixtures { get; }
    public BuildingInspector Buildings { get; }
    public Trade Trade { get; }
    public Recruiter Recruiter { get; }

    private readonly Villagers _villagers;

    /// <param name="edits">Holds what was built before.</param>
    public Town(WorldEdits edits, IBlockSpace blocks, WalkGrid grid, Villagers villagers, Traits traits, PeopleMaker peopleMaker)
    {
        _villagers = villagers;
        Fixtures = new Fixtures(edits, blocks.GetBlock);
        Buildings = new BuildingInspector(BuildingInspector.LoadTypes(), Fixtures, blocks);
        Trade = new Trade(new PriceBook(), peopleMaker);
        Recruiter = new Recruiter(Trade, traits, Buildings, villagers, grid);
    }

    public TownState GetState() => new(Trade.GetState());

    /// <summary>Call once, after the villagers are back.</summary>
    /// <param name="state">Null for a new town.</param>
    public void Start(TownState? state)
    {
        if (state?.Trade != null)
        {
            Trade.Restore(state.Trade);
        }
        Trade.FillForHire(_villagers.All.Select(villager => villager.Person.Name));
    }

    public void OnBlockChanged(Vector3I position)
    {
        Fixtures.OnBlockChanged(position);
        Buildings.OnBlockChanged(position);
    }

    public void Tick(double delta) => Trade.Prices.Tick(delta);
}
