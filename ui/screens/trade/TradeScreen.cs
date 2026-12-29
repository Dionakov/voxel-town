using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>The screen of the Trade Spot. It shows what the player can sell.</summary>
public partial class TradeScreen : PanelScreen
{
    private readonly Trade _trade;
    private readonly Inventory _inventory;
    private readonly Sales _sales;
    private readonly RowList<ItemDefinition, SaleRow> _bagRows;
    private readonly RowList<ItemDefinition, SaleRow> _chestRows;
    private readonly Label _emptyBag = Widgets.Paragraph("Nothing to sell in your bag.", Widgets.SmallFontSize, Widgets.Muted);
    private readonly Label _emptyChests = Widgets.Paragraph("The chests have nothing to spare: the town keeps half of each stock goal.", Widgets.SmallFontSize, Widgets.Muted);

    public TradeScreen(Trade trade, Sales sales, Inventory inventory) : base(new Vector2(1060.0f, 540.0f))
    {
        _trade = trade;
        _inventory = inventory;
        _sales = sales;
        VBoxContainer bag = new VBoxContainer().Row();
        VBoxContainer chests = new VBoxContainer().Row();
        _bagRows = new RowList<ItemDefinition, SaleRow>(
            bag,
            item => new SaleRow(item, trade.Prices, () => inventory.CountOf(item), count => SellFromBag(item, count)),
            row => row.Refresh());
        _chestRows = new RowList<ItemDefinition, SaleRow>(
            chests,
            item => new SaleRow(item, trade.Prices, () => sales.CountSpare(item), count => SellFromChests(item, count)),
            row => row.Refresh());

        ScrollContainer scroll = Widgets.Scroll(new VBoxContainer().Row(
            Widgets.Text("From the chests", color: Widgets.Muted),
            _emptyChests,
            chests,
            new HSeparator(),
            Widgets.Text("From your bag", color: Widgets.Muted),
            _emptyBag,
            bag));
        scroll.SizeFlagsVertical = SizeFlags.ExpandFill;
        Content.Row(
            Widgets.Paragraph("Each sale lowers the price of that item for a while: sell different things.", Widgets.SmallFontSize, Widgets.Muted),
            scroll);
    }

    protected override void Refresh()
    {
        Title = $"Trade Spot  -  {Widgets.FormatToxels(_trade.Toxels)}";
        ItemDefinition[] inBag = _inventory.ListItems().Where(item => item.CanBeSold).ToArray();
        _bagRows.Show(inBag);
        _emptyBag.Visible = inBag.Length == 0;
        IReadOnlyList<ItemDefinition> inChests = _sales.ListSpare();
        _chestRows.Show(inChests);
        _emptyChests.Visible = inChests.Count == 0;
    }

    private void SellFromBag(ItemDefinition item, int count)
    {
        if (_inventory.CountOf(item) < count)
            return;
        _inventory.Remove(item, count);
        _trade.Sell(item, count);
        Refresh();
    }

    private void SellFromChests(ItemDefinition item, int count)
    {
        _sales.SellFromChests(item, count);
        Refresh();
    }
}
