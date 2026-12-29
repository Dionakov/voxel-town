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
    private readonly RowList<ItemDefinition, SaleRow> _sales;
    private readonly RowList<Person, HireRow> _people;
    private readonly Label _nothingToSell = Widgets.Paragraph("Your bag has nothing to sell. Take goods from your chests, and come back.", Widgets.SmallFontSize, Widgets.Muted);
    private Vector3I _tradeCounter;

    public TradeScreen(Trade trade, Recruiter recruiter, Inventory inventory) : base(new Vector2(1060.0f, 540.0f))
    {
        _trade = trade;
        _recruiter = recruiter;
        _inventory = inventory;
        VBoxContainer sales = new VBoxContainer().Row();
        VBoxContainer people = new VBoxContainer().Row();
        _sales = new RowList<ItemDefinition, SaleRow>(sales, item => new SaleRow(item, trade.Prices, inventory, count => Sell(item, count)), row => row.Refresh());
        _people = new RowList<Person, HireRow>(people, person => new HireRow(person, recruiter, () => Hire(person)), row => row.Refresh());

        ScrollContainer scroll = Widgets.Scroll(sales);
        scroll.SizeFlagsVertical = SizeFlags.ExpandFill;
        ScrollContainer peopleScroll = Widgets.Scroll(people);
        peopleScroll.SizeFlagsVertical = SizeFlags.ExpandFill;
        VBoxContainer goodsColumn = new VBoxContainer().Row(
            Widgets.Text("Sell from your bag", color: Widgets.Muted),
            Widgets.Paragraph("Each sale lowers the price of that item for a while: sell different things.", Widgets.SmallFontSize, Widgets.Muted),
            _nothingToSell,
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
        ItemDefinition[] goods = _inventory.ListItems().Where(item => item.CanBeSold).ToArray();
        _sales.Show(goods);
        _nothingToSell.Visible = goods.Length == 0;
        _people.Show(_trade.ForHire);
    }

    private void Sell(ItemDefinition item, int count)
    {
        if (_inventory.CountOf(item) < count)
            return;
        _inventory.Remove(item, count);
        _trade.Sell(item, count);
        Refresh();
    }

    private void Hire(Person person)
    {
        _recruiter.Hire(_trade.ForHire.ToList().IndexOf(person), _tradeCounter);
        Refresh();
    }
}
