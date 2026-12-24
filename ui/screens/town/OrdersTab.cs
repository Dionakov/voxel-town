using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// Shows how much of each item this town has, how much the other towns can spare, and how much they should send.
/// </summary>
public partial class OrdersTab : VBoxContainer
{
    private readonly Town _town;
    private readonly Towns _towns;
    private readonly RowList<ItemDefinition, OrderRow> _rows;
    private readonly Label _explanation = Widgets.Paragraph("", Widgets.SmallFontSize);

    public OrdersTab(Town town, Towns towns)
    {
        Name = "Orders";
        _town = town;
        _towns = towns;
        VBoxContainer list = new VBoxContainer().Row();
        _rows = new RowList<ItemDefinition, OrderRow>(list, item => new OrderRow(item, town, towns), row => row.Refresh());
        ScrollContainer scroll = Widgets.Scroll(list);
        scroll.SizeFlagsVertical = SizeFlags.ExpandFill;
        this.Row(_explanation, scroll);
    }

    public void Refresh()
    {
        bool canOrder = _towns.All.Count > 1;
        string? problem = ExplainProblem();
        _explanation.Text = problem ?? "Carriers from the other towns bring what those can spare. With a cart they bring more at once.";
        _explanation.AddThemeColorOverride("font_color", problem == null ? Widgets.Muted : Widgets.Bad);
        _rows.Show(canOrder ? ListGoods() : []);
    }

    /// <summary>Explains why no goods can come from other towns. Null if they can.</summary>
    private string? ExplainProblem()
    {
        if (_towns.All.Count == 1)
            return "Once you have a second town, you can choose here what the towns send each other.";
        if (Shipments.FindTradeSpot(_town) == null)
            return "This town needs a Trade Spot before other towns can send it something.";
        List<Town> senders = _towns.All.Where(town => town != _town && Shipments.FindTradeSpot(town) != null).ToList();
        if (senders.Count == 0)
            return "No other town has a Trade Spot to send goods from.";
        return senders.Any(town => Shipments.ListCarriers(town).Any()) ? null : "Nobody brings goods here: give somebody in another town the Carrier job.";
    }

    private IEnumerable<ItemDefinition> ListGoods() => _towns.All
        .SelectMany(town => town.Chests.All.Values)
        .SelectMany(chest => chest.Counts.Keys)
        .Concat(_town.Orders.All.Keys)
        .Distinct()
        .OrderBy(item => item.DisplayName);
}
