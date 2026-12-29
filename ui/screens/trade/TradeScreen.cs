using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>The screen of the Trade Spot. It shows what the player can sell and the people for hire.</summary>
public partial class TradeScreen : PanelScreen
{
    private const float PeopleWidth = 380.0f;

    private readonly Trade _trade;
    private readonly Recruiter _recruiter;
    private readonly Inventory _inventory;
    private readonly Sales _sales;
    private readonly RowList<ItemDefinition, SaleRow> _bagRows;
    private readonly RowList<ItemDefinition, SaleRow> _chestRows;
    private readonly RowList<Person, HireRow> _people;
    private readonly Label _emptyBag = Widgets.Paragraph("Nothing to sell in your bag.", Widgets.SmallFontSize, Widgets.Muted);
    private readonly Label _emptyChests = Widgets.Paragraph("The chests have nothing to spare: the town keeps half of each stock goal.", Widgets.SmallFontSize, Widgets.Muted);
    private Vector3I _tradeCounter;

    public TradeScreen(Trade trade, Sales sales, Recruiter recruiter, Inventory inventory) : base(new Vector2(1060.0f, 540.0f))
    {
        _trade = trade;
        _recruiter = recruiter;
        _inventory = inventory;
        _sales = sales;
        VBoxContainer bag = new VBoxContainer().Row();
        VBoxContainer chests = new VBoxContainer().Row();
        VBoxContainer people = new VBoxContainer().Row();
        _bagRows = new RowList<ItemDefinition, SaleRow>(
            bag,
            item => new SaleRow(item, trade.Prices, () => inventory.CountOf(item), count => SellFromBag(item, count)),
            row => row.Refresh());
        _chestRows = new RowList<ItemDefinition, SaleRow>(
            chests,
            item => new SaleRow(item, trade.Prices, () => sales.CountSpare(item), count => SellFromChests(item, count)),
            row => row.Refresh());
        _people = new RowList<Person, HireRow>(people, person => new HireRow(person, recruiter, () => Hire(person)), row => row.Refresh());

        ScrollContainer scroll = Widgets.Scroll(new VBoxContainer().Row(
            Widgets.Text("From the chests", color: Widgets.Muted),
            _emptyChests,
            chests,
            new HSeparator(),
            Widgets.Text("From your bag", color: Widgets.Muted),
            _emptyBag,
            bag));
        scroll.SizeFlagsVertical = SizeFlags.ExpandFill;
        ScrollContainer peopleScroll = Widgets.Scroll(people);
        peopleScroll.SizeFlagsVertical = SizeFlags.ExpandFill;
        VBoxContainer goodsColumn = new VBoxContainer().Row(
            Widgets.Paragraph("Each sale lowers the price of that item for a while: sell different things.", Widgets.SmallFontSize, Widgets.Muted),
            scroll);
        VBoxContainer peopleColumn = new VBoxContainer { CustomMinimumSize = new Vector2(PeopleWidth, 0.0f) }.Row(
            Widgets.Text("People for hire", color: Widgets.Muted),
            Widgets.Paragraph("Each needs a free bed in a home. More people come over time, and they stay until you hire them.", Widgets.SmallFontSize, Widgets.Muted),
            peopleScroll);
        HBoxContainer columns = new() { SizeFlagsVertical = SizeFlags.ExpandFill };
        Content.AddChild(columns.Row(goodsColumn.Expand(), new VSeparator(), peopleColumn));
    }

    public void Show(Vector3I tradeCounter)
    {
        _tradeCounter = tradeCounter;
        Open();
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
        _people.Show(_trade.ForHire);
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

    private void Hire(Person person)
    {
        _recruiter.Hire(_trade.ForHire.ToList().IndexOf(person), _tradeCounter);
        Refresh();
    }
}
