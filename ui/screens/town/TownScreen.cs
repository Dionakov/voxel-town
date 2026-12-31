using System;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>The main screen of a town, with one tab for each topic, such as the work, the villagers and the buildings.</summary>
public partial class TownScreen : PanelScreen
{
    private const int CountSpacing = 24;

    private readonly Town _town;
    private readonly Workforce _workforce;
    private readonly Label _villagerCount = Widgets.Text();
    private readonly Label _freeCount = Widgets.Text();
    private readonly Label _bedCount = Widgets.Text();
    private readonly CrewsTab _crewsTab;
    private readonly HistoryTab _historyTab;
    private readonly TabContainer _tabs = new() { SizeFlagsVertical = SizeFlags.ExpandFill, TabFocusMode = FocusModeEnum.None };

    protected override string ToggleAction => "toggle_town";

    public TownScreen(
        Town town,
        ItemCatalog items,
        Func<Vector3> getPlayerPosition,
        VillagerScreen villagerScreen,
        BuildingScreen buildingScreen,
        PrioritiesScreen prioritiesScreen)
        : base(new Vector2(1060.0f, 580.0f))
    {
        _town = town;
        _workforce = new Workforce(town.Villagers);
        Title = "Your town";
        HBoxContainer counts = new HBoxContainer().Row(
            new HBoxContainer().Row(Widgets.Symbol(Symbols.People), _villagerCount),
            new HBoxContainer().Row(Widgets.Symbol(Symbols.Job), _freeCount),
            new HBoxContainer().Row(Widgets.Symbol(Symbols.Bed), _bedCount));
        counts.AddThemeConstantOverride("separation", CountSpacing);
        Header.AddChild(counts);
        WorkTab work = new(town, _workforce, items, ShowPriorities, ShowVillager, ShowBuildings);
        _crewsTab = new CrewsTab(town.Crews, town.Priorities, _workforce, items);
        _historyTab = new HistoryTab(town.History, items);
        PeopleTab people = new(town.Villagers, _workforce, town.Goals, town.Crews, town.Priorities, town.Arrivals, ShowVillager);
        BuildingsTab buildings = new(town.Buildings, town.Workshops, town.Recruiter, getPlayerPosition, (position, specialBlock) =>
        {
            buildingScreen.Choose(position, specialBlock);
            buildingScreen.OpenOver(this);
        });
        _tabs.AddChild(work);
        _tabs.AddChild(_crewsTab);
        _tabs.AddChild(people);
        _tabs.AddChild(buildings);
        _tabs.AddChild(_historyTab);
        _tabs.TabChanged += _ => Refresh();
        RemoveMargins();
        Content.AddChild(_tabs);

        void ShowPriorities(string job)
        {
            prioritiesScreen.Choose(job);
            prioritiesScreen.OpenOver(this);
        }

        void ShowVillager(Villager villager)
        {
            villagerScreen.Choose(villager);
            villagerScreen.OpenOver(this);
        }

        void ShowBuildings() => _tabs.CurrentTab = Array.FindIndex([.. _tabs.GetChildren()], tab => tab is BuildingsTab);
    }

    protected override void Refresh()
    {
        // These tabs have nothing to show yet in a new town.
        _tabs.SetTabHidden(_crewsTab.GetIndex(), !_town.Crews.IsOpen);
        _tabs.SetTabHidden(_historyTab.GetIndex(), _town.History.Days.Count == 0);
        _villagerCount.Text = Widgets.Count(_town.Villagers.Count, "villager");
        _freeCount.Text = $"{_workforce.Count(Jobs.None)} without a job";
        _bedCount.Text = Widgets.Count(_town.Recruiter.ListFreeBeds().Count(), "free bed");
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
            case HistoryTab history:
                history.Refresh();
                break;
        }
    }
}
