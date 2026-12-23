using System;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Everybody, with what they do and how they are.</summary>
public partial class PeopleTab : VBoxContainer
{
    private readonly Villagers _villagers;
    private readonly RowList<Villager, PersonRow> _rows;
    private readonly Label _empty = Widgets.Paragraph("Nobody yet. Hire people at a Trade Spot: a closed room with a trade counter.", color: Widgets.Muted);

    /// <param name="showDetails">Opens the screen of that villager.</param>
    public PeopleTab(Villagers villagers, StockGoals goals, Crews crews, Action<Villager> showDetails)
    {
        Name = "Villagers";
        _villagers = villagers;
        VBoxContainer list = new VBoxContainer().Row();
        _rows = new RowList<Villager, PersonRow>(list, villager => new PersonRow(villager, goals, crews, () => showDetails(villager)), row => row.Refresh());
        ScrollContainer scroll = Widgets.Scroll(list);
        scroll.SizeFlagsVertical = SizeFlags.ExpandFill;
        this.Row(_empty, scroll);
    }

    public void Refresh()
    {
        _empty.Visible = _villagers.Count == 0;
        _rows.Show(_villagers.All);
    }
}
