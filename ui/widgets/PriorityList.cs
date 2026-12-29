using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Shows the duties of a group or a villager in the order they do them, with who works on each, the problems,
/// and lets the player drag them into another order.
/// </summary>
public partial class PriorityList : VBoxContainer
{
    private readonly Priorities _priorities;
    private readonly ItemCatalog _items;
    private readonly Label _origin = Widgets.Paragraph("", Widgets.SmallFontSize, Widgets.Muted);
    private readonly Button _forget;
    private readonly VBoxContainer _box = new VBoxContainer().Row();
    private readonly RowList<string, PriorityRow> _rows;
    private readonly Label _notAsked = Widgets.Paragraph("", Widgets.SmallFontSize, Widgets.Muted);
    private IReadOnlyList<Duty> _shown = [];
    private Subject? _subject;

    /// <param name="List">Returns the duties of this group or villager, out of all the duties of the town.</param>
    /// <param name="SetOrder">Changes the order. Null goes back to the automatic order.</param>
    private sealed record Subject(
        Func<IReadOnlyList<Duty>, IReadOnlyList<Duty>> List,
        Func<bool> HasOrder,
        Action<IReadOnlyList<string>?> SetOrder,
        Func<IReadOnlyList<Villager>> ListWorkers,
        string WithOrder,
        string WithoutOrder);

    public PriorityList(Priorities priorities, ItemCatalog items)
    {
        _priorities = priorities;
        _items = items;
        _forget = Widgets.Button("Auto", () => Change(null));
        _rows = new RowList<string, PriorityRow>(_box, id => new PriorityRow(id, Move), _ => { });
        this.Row(new HBoxContainer().Row(_origin, _forget), _box, _notAsked);
    }

    /// <param name="group">The id of a crew, or the name of a job.</param>
    public void ShowGroup(string group)
    {
        _subject = new Subject(
            duties => _priorities.ListFor(group, duties),
            () => _priorities.HasOrder(group),
            order => _priorities.SetOrder(group, order),
            () => _priorities.ListMembers(group),
            "Your order: they do the first one that is possible.",
            "Automatic: what the town lacks most comes first. Drag a line to change the order.");
        _forget.TooltipText = "What the town lacks most comes first again";
    }

    public void ShowVillager(Villager villager)
    {
        Worker worker = villager.Worker;
        _subject = new Subject(
            duties => _priorities.ListFor(worker, duties),
            () => worker.OwnOrder != null,
            order => _priorities.SetOrder(worker, order),
            () => [villager],
            $"An order for {villager.Person.Name} alone.",
            worker.CrewId == null ? "The same as others with this job. Drag a line to make an exception." : "The same as the crew. Drag a line to make an exception.");
        _forget.TooltipText = "Do the same as the others again";
    }

    /// <param name="duties">The result of Priorities.ListDuties().</param>
    public void Refresh(IReadOnlyList<Duty> duties)
    {
        if (_subject == null)
            return;
        ILookup<bool, Duty> byGoal = _subject.List(duties).ToLookup(duty => duty.Wanted > 0);
        _shown = KeepUnderMouse(byGoal[true]);
        // Hide the list if it is empty.
        Visible = _shown.Count > 0;
        _forget.Visible = _subject.HasOrder();
        _origin.Text = _forget.Visible ? _subject.WithOrder : _subject.WithoutOrder;
        _rows.Show(_shown.Select(duty => duty.Id));
        IReadOnlyList<Villager> workers = _subject.ListWorkers();
        foreach ((int index, Duty duty) in _shown.Index())
        {
            ((PriorityRow)_box.GetChild(index)).Update(duty, index, workers, FindIcon(duty));
        }
        string notAsked = string.Join(", ", byGoal[false].Where(duty => duty.Task is { IsOnlyForSites: false }).Select(duty => duty.Name.ToLower()));
        _notAsked.Text = $"No stock goal: {notAsked}";
        _notAsked.Visible = notAsked != "";
    }

    /// <summary>
    /// Without an order from the player, the rows move when the stock changes. This keeps them in place while the
    /// mouse is over the list, so that the player doesn't grab the wrong one.
    /// </summary>
    private IReadOnlyList<Duty> KeepUnderMouse(IEnumerable<Duty> duties)
    {
        List<string> ids = _shown.Select(duty => duty.Id).ToList();
        bool isAimedAt = !_subject!.HasOrder() && _box.IsVisibleInTree() && _box.GetGlobalRect().HasPoint(GetGlobalMousePosition());
        return isAimedAt ? duties.OrderBy(duty => FindRow(duty.Id)).ToList() : duties.ToList();

        int FindRow(string id)
        {
            int row = ids.IndexOf(id);
            return row >= 0 ? row : int.MaxValue;
        }
    }

    private Texture2D? FindIcon(Duty duty) => duty.Task is WorkTask task ? _items.Get(task.OutputItemIds[0]).Icon : null;

    private void Move(string id, int index)
    {
        List<string> order = _shown.Select(duty => duty.Id).Where(other => other != id).ToList();
        order.Insert(Math.Clamp(index, 0, order.Count), id);
        Change(order);
    }

    private void Change(IReadOnlyList<string>? order)
    {
        _subject?.SetOrder(order);
        Refresh(_priorities.ListDuties());
    }
}
