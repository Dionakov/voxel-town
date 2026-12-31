using System;
using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>Lists all the villagers of the town, with their job, their status and their needs.</summary>
public partial class PeopleTab : VBoxContainer
{
    /// <summary>The width of the job and of the button beside it.</summary>
    private const float JobWidth = 302.0f;

    private readonly Villagers _villagers;
    private readonly HBoxContainer _headings;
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
        VBoxContainer list = new();
        list.AddThemeConstantOverride("separation", 0);
        _rows = new RowList<Villager, PersonRow>(
            list,
            villager => new PersonRow(villager, goals, crews, workforce, () => showDetails(villager)),
            row => row.Refresh(priorities, _duties));
        _headings = new HBoxContainer().Row(
            Widgets.ColumnHeading("Name").Expand(),
            Widgets.ColumnHeading("Happiness", PersonRow.HappinessWidth),
            Widgets.ColumnHeading("Food", PersonRow.NeedWidth),
            Widgets.ColumnHeading("Rest", PersonRow.NeedWidth),
            Widgets.ColumnHeading("Job", JobWidth));
        ScrollContainer scroll = Widgets.Scroll(new VBoxContainer().Row(_headings, list));
        scroll.SizeFlagsVertical = SizeFlags.ExpandFill;
        this.Row(new HBoxContainer().Row(Widgets.Symbol(Symbols.People), _newcomers), _empty, scroll);
    }

    public void Refresh()
    {
        _newcomers.Text = _arrivals.Describe();
        _empty.Visible = _villagers.Count == 0;
        _headings.Visible = !_empty.Visible;
        _duties = _priorities.ListDuties();
        _rows.Show(_villagers.All);
    }
}
