using System;
using Godot;

namespace VoxelTown;

/// <summary>The main screen of a town, with one tab for each topic, such as the work, the villagers and the buildings.</summary>
public partial class TownScreen : PanelScreen
{
    private readonly Town _town;
    private readonly Func<bool> _isPlayerHere;
    private readonly TabContainer _tabs = new() { SizeFlagsVertical = SizeFlags.ExpandFill, TabFocusMode = FocusModeEnum.None };

    protected override string ToggleAction => "toggle_town";

    protected override bool CanToggle => _isPlayerHere();

    /// <param name="isPlayerHere">Returns whether the player is in this town, and not in another one.</param>
    public TownScreen(
        Town town,
        Towns towns,
        Progression progression,
        ItemCatalog items,
        Func<Vector3> getPlayerPosition,
        Func<bool> isPlayerHere,
        VillagerScreen villagerScreen,
        BuildingScreen buildingScreen,
        PrioritiesScreen prioritiesScreen)
        : base(new Vector2(1060.0f, 580.0f))
    {
        _town = town;
        _isPlayerHere = isPlayerHere;
        Workforce workforce = new(town.Villagers);
        WorkTab work = new(town.Goals, town.Production, workforce, town.Sales, items, town.Priorities, job =>
        {
            prioritiesScreen.Choose(job);
            prioritiesScreen.OpenOver(this);
        });
        CrewsTab crews = new(town.Crews, town.Priorities, workforce, items);
        PeopleTab people = new(town.Villagers, town.Goals, town.Crews, town.Priorities, villager =>
        {
            villagerScreen.Choose(villager);
            villagerScreen.OpenOver(this);
        });
        BuildingsTab buildings = new(town.Buildings, town.Workshops, town.Villagers, getPlayerPosition, (position, specialBlock) =>
        {
            buildingScreen.Choose(position, specialBlock);
            buildingScreen.OpenOver(this);
        });
        _tabs.AddChild(work);
        _tabs.AddChild(crews);
        _tabs.AddChild(people);
        _tabs.AddChild(buildings);
        _tabs.AddChild(new OrdersTab(town, towns));
        _tabs.AddChild(new HistoryTab(town.History, items));
        _tabs.AddChild(new StagesTab(progression, items));
        _tabs.TabChanged += _ => Refresh();
        Content.AddChild(_tabs);
    }

    protected override void Refresh()
    {
        Title = $"{_town.Name}  -  {Widgets.Count(_town.Villagers.Count, "villager")}, {Widgets.FormatToxels(_town.Trade.Toxels)}";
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
            case OrdersTab orders:
                orders.Refresh();
                break;
            case HistoryTab history:
                history.Refresh();
                break;
            case StagesTab stages:
                stages.Refresh();
                break;
        }
    }
}
