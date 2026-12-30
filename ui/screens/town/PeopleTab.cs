using System;
using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>Lists all the villagers of the town, with their job, their status and their needs.</summary>
public partial class PeopleTab : VBoxContainer
{
    private readonly Villagers _villagers;
    private readonly Priorities _priorities;
    private IReadOnlyList<Duty> _duties = [];
    private readonly RowList<Villager, PersonRow> _rows;
    private readonly Arrivals _arrivals;
    private readonly Label _newcomers = Widgets.Paragraph("");
    private readonly Label _empty = Widgets.Paragraph("Nobody lives here yet. People ask to join at a trade counter.", color: Widgets.Muted);

    /// <param name="showDetails">Opens the screen of that villager.</param>
    public PeopleTab(
        Villagers villagers,
        Workforce workforce,
        StockGoals goals,
        Crews crews,
        Priorities priorities,
        Arrivals arrivals,
        Action<Villager> showDetails)
    {
        Name = "Villagers";
        _villagers = villagers;
        _priorities = priorities;
        _arrivals = arrivals;
        VBoxContainer list = new VBoxContainer().Row();
        _rows = new RowList<Villager, PersonRow>(
            list,
            villager => new PersonRow(villager, goals, crews, workforce, () => showDetails(villager)),
            row => row.Refresh(priorities, _duties));
        ScrollContainer scroll = Widgets.Scroll(list);
        scroll.SizeFlagsVertical = SizeFlags.ExpandFill;
        this.Row(_newcomers, _empty, scroll);
    }

    public void Refresh()
    {
        _newcomers.Text = _arrivals.Describe();
        _empty.Visible = _villagers.Count == 0;
        _duties = _priorities.ListDuties();
        _rows.Show(_villagers.All);
    }
}
