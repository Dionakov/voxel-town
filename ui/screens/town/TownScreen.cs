using System;
using Godot;

namespace VoxelTown;

/// <summary>The work, the crews, the people and the buildings of the town, one tab each.</summary>
public partial class TownScreen : PanelScreen
{
    private readonly Villagers _villagers;
    private readonly Trade _trade;
    private readonly TabContainer _tabs = new() { SizeFlagsVertical = SizeFlags.ExpandFill, TabFocusMode = FocusModeEnum.None };

    protected override string ToggleAction => "toggle_town";

    public TownScreen(Town town, Villagers villagers, ItemCatalog items, Func<Vector3> getPlayerPosition, VillagerScreen villagerScreen, BuildingScreen buildingScreen)
        : base(new Vector2(1060.0f, 580.0f))
    {
        _villagers = villagers;
        _trade = town.Trade;
        Workforce workforce = new(villagers);
        WorkTab work = new(town.Goals, town.Production, workforce, items);
        CrewsTab crews = new(town.Crews, workforce);
        PeopleTab people = new(villagers, town.Goals, town.Crews, villager =>
        {
            villagerScreen.Choose(villager);
            villagerScreen.OpenOver(this);
        });
        BuildingsTab buildings = new(town.Buildings, town.Workshops, villagers, getPlayerPosition, (position, specialBlock) =>
        {
            buildingScreen.Choose(position, specialBlock);
            buildingScreen.OpenOver(this);
        });
        _tabs.AddChild(work);
        _tabs.AddChild(crews);
        _tabs.AddChild(people);
        _tabs.AddChild(buildings);
        _tabs.TabChanged += _ => Refresh();
        Content.AddChild(_tabs);
    }

    protected override void Refresh()
    {
        Title = $"Town  -  {Widgets.Count(_villagers.Count, "villager")}, {Widgets.FormatToxels(_trade.Toxels)}";
        switch (_tabs.GetCurrentTabControl())
        {
            case WorkTab work:
                work.Refresh();
                break;
            case CrewsTab crews:
                crews.Refresh();
                break;
            case PeopleTab people:
                people.Refresh();
                break;
            case BuildingsTab buildings:
                buildings.Refresh();
                break;
        }
    }
}
