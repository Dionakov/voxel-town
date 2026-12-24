using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Shows a card for each crew: how many people it has, who leads it, and which jobs they have now.</summary>
public partial class CrewsTab : VBoxContainer
{
    private readonly Crews _crews;
    private readonly Priorities _priorities;
    private readonly Workforce _workforce;
    private readonly Label _free = Widgets.Paragraph("");
    private readonly ScrollContainer _scroll;
    private readonly IReadOnlyList<CrewCard> _cards;

    public CrewsTab(Crews crews, Priorities priorities, Workforce workforce, ItemCatalog items)
    {
        Name = "Crews";
        _crews = crews;
        _priorities = priorities;
        _workforce = workforce;
        _cards = crews.Types.Select(crew => new CrewCard(crew, crews, priorities, workforce, items, Refresh)).ToList();
        _scroll = Widgets.Scroll(new VBoxContainer().Row([.. _cards]));
        _scroll.SizeFlagsVertical = SizeFlags.ExpandFill;
        this.Row(_free, _scroll);
    }

    public void Refresh()
    {
        _scroll.Visible = _crews.IsOpen;
        _free.Text = DescribeFree();
        IReadOnlyList<Duty> duties = _priorities.ListDuties();
        foreach (CrewCard card in _cards)
        {
            card.Refresh(duties);
        }
    }

    private string DescribeFree()
    {
        if (!_crews.IsOpen)
            return $"With {Crews.VillagersNeeded} villagers you can put people in crews: a foreman then gives them the jobs that need hands. Until then, choose each job in the Work tab.";
        int free = _workforce.Count(Jobs.None);
        return free == 0
            ? "Everybody has a job. Press - in the Work tab to free somebody, or choose a crew in the Villagers tab."
            : $"{Widgets.Count(free, "villager")} without a job. Press + on a crew to add one of them.";
    }
}
