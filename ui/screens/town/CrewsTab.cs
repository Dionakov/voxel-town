using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Shows a card for each crew once the town is large enough for them: how many people it has, who leads it, and which jobs they have now.</summary>
public partial class CrewsTab : VBoxContainer
{
    private readonly Priorities _priorities;
    private readonly Workforce _workforce;
    private readonly Label _free = Widgets.Paragraph("");
    private readonly IReadOnlyList<CrewCard> _cards;

    public CrewsTab(Crews crews, Priorities priorities, Workforce workforce, ItemCatalog items)
    {
        Name = "Crews";
        _priorities = priorities;
        _workforce = workforce;
        _cards = crews.Types.Select(crew => new CrewCard(crew, crews, priorities, workforce, items, Refresh)).ToList();
        ScrollContainer scroll = Widgets.Scroll(new VBoxContainer().Row([.. _cards]));
        scroll.SizeFlagsVertical = SizeFlags.ExpandFill;
        this.Row(_free, scroll);
    }

    public void Refresh()
    {
        _free.Text = DescribeFree();
        IReadOnlyList<Duty> duties = _priorities.ListDuties();
        foreach (CrewCard card in _cards)
        {
            card.Refresh(duties);
        }
    }

    private string DescribeFree()
    {
        int free = _workforce.Count(Jobs.None);
        return free == 0
            ? "Everybody has a job. Press - in the Work tab to free somebody, or choose a crew in the Villagers tab."
            : $"{Widgets.Count(free, "villager")} without a job. Press + on a crew to add one of them.";
    }
}
