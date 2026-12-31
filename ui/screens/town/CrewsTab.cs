using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Shows a card for each crew once the town is large enough for them: how many people it has, who leads it, and which jobs they have now.</summary>
public partial class CrewsTab : VBoxContainer
{
    private const int Columns = 2;

    private readonly Priorities _priorities;
    private readonly IReadOnlyList<CrewCard> _cards;

    public CrewsTab(Crews crews, Priorities priorities, Workforce workforce, ItemCatalog items)
    {
        Name = "Crews";
        _priorities = priorities;
        _cards = crews.Types.Select(crew => new CrewCard(crew, crews, priorities, workforce, items, Refresh)).ToList();
        GridContainer grid = new() { Columns = Columns };
        foreach (CrewCard card in _cards)
        {
            grid.AddChild(card.Expand());
        }
        ScrollContainer scroll = Widgets.Scroll(grid);
        scroll.SizeFlagsVertical = SizeFlags.ExpandFill;
        AddChild(scroll);
    }

    public void Refresh()
    {
        IReadOnlyList<Duty> duties = _priorities.ListDuties();
        foreach (CrewCard card in _cards)
        {
            card.Refresh(duties);
        }
    }
}
