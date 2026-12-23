using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>The Trade Spot: what's in the bag to sell, and the people for hire.</summary>
public partial class TradeScreen : PanelScreen
{
    private readonly Trade _trade;
    private readonly Recruiter _recruiter;
    private readonly Inventory _inventory;
    private readonly VBoxContainer _goods = new();
    private readonly VBoxContainer _people = new();
    private Vector3I _tradeCounter;

    public TradeScreen(Trade trade, Recruiter recruiter, Inventory inventory) : base(new Vector2(960.0f, 480.0f))
    {
        _trade = trade;
        _recruiter = recruiter;
        _inventory = inventory;
        ScrollContainer scroll = new() { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsVertical = SizeFlags.ExpandFill, SizeFlagsStretchRatio = 1.4f };
        scroll.AddChild(_goods.Expand());
        HBoxContainer columns = new() { SizeFlagsVertical = SizeFlags.ExpandFill };
        columns.Row(scroll.Expand(), new VSeparator(), _people.Expand());
        Content.AddChild(columns);
    }

    public void Show(Vector3I tradeCounter)
    {
        _tradeCounter = tradeCounter;
        Open();
    }

    protected override void Refresh()
    {
        Title = $"Trade Spot  -  {_trade.Toxels} Toxels";
        _goods.Clear();
        _goods.Row([Widgets.Text("Sell from your bag", color: Widgets.Muted), .. ListGoods().Select(CreateSaleRow)]);
        _people.Clear();
        _people.Row(
        [
            Widgets.Text("People for hire", color: Widgets.Muted),
            .. _trade.ForHire.Select(CreatePersonRow),
            Widgets.Text(
                _recruiter.FindFreeBed() == null ? "No free bed: build another home first." : "A home is ready.",
                Widgets.SmallFontSize,
                _recruiter.FindFreeBed() == null ? Widgets.Bad : Widgets.Good),
        ]);
    }

    private IEnumerable<ItemDefinition> ListGoods() => Enumerable.Range(0, Inventory.SlotsCount)
        .Select(index => _inventory.GetSlot(index)?.Item)
        .OfType<ItemDefinition>()
        .Where(item => item.CanBeSold)
        .Distinct()
        .OrderBy(item => item.DisplayName);

    private Control CreateSaleRow(ItemDefinition item)
    {
        int count = _inventory.CountOf(item);
        VBoxContainer texts = new();
        texts.AddThemeConstantOverride("separation", 0);
        double ratio = _trade.Prices.GetRatio(item);
        texts.AddChild(Widgets.Text($"{item.DisplayName} ×{count}"));
        texts.AddChild(Widgets.Text($"{item.Price * ratio:0.#} each, {ratio * 100.0:0}% of full price", Widgets.SmallFontSize, ratio < 0.7 ? Widgets.Bad : Widgets.Muted));
        HBoxContainer row = new HBoxContainer().Row(Widgets.Icon(item.Icon, 36), texts.Expand());
        foreach (int amount in new[] { 1, 10, count }.Where(amount => amount <= count).Distinct())
        {
            row.AddChild(Widgets.Button($"{amount} for {_trade.Prices.Quote(item, amount)}", () => Sell(item, amount)));
        }
        return row;
    }

    private void Sell(ItemDefinition item, int count)
    {
        if (_inventory.CountOf(item) < count)
            return;
        _inventory.Remove(item, count);
        _trade.Sell(item, count);
        RefreshSoon();
    }

    private Control CreatePersonRow(Person person, int index)
    {
        Trait trait = _recruiter.GetTrait(person);
        Label description = Widgets.Text(trait.Description, Widgets.SmallFontSize, Widgets.Muted);
        description.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        VBoxContainer texts = new();
        texts.AddThemeConstantOverride("separation", 0);
        texts.AddChild(Widgets.Text($"{person.Name}, {trait.Name.ToLower()}"));
        texts.AddChild(description);
        Button hire = Widgets.Button($"Hire for {trait.Cost}", () => Hire(index));
        hire.Disabled = !_recruiter.CanHire(person);
        return new HBoxContainer().Row(texts.Expand(), hire);
    }

    private void Hire(int index)
    {
        _recruiter.Hire(index, _tradeCounter);
        RefreshSoon();
    }
}
