using System;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Shows one kind of goods, its current price, and buttons to sell some or all of it.</summary>
public partial class SaleRow : HBoxContainer
{
    private const int IconSize = 36;
    private const double LowRatio = 0.7;
    private const float ButtonWidth = 104.0f;
    /// <summary>The amounts on the first buttons. One more button sells everything.</summary>
    private static readonly int[] Amounts = [1, 10];

    private readonly ItemDefinition _item;
    private readonly PriceBook _prices;
    private readonly Func<int> _count;
    private readonly TextureRect _icon = Widgets.Icon(null, IconSize);
    private readonly Label _name = Widgets.Text();
    private readonly Label _price = Widgets.Text(fontSize: Widgets.SmallFontSize);
    private readonly Button[] _amountButtons;
    private readonly Button _sellAll;

    /// <param name="count">Returns how many can be sold.</param>
    public SaleRow(ItemDefinition item, PriceBook prices, Func<int> count, Action<int> sell)
    {
        _item = item;
        _prices = prices;
        _count = count;
        _amountButtons = Amounts.Select(amount => CreateButton(() => sell(amount))).ToArray();
        _sellAll = CreateButton(() => sell(count()));
        VBoxContainer texts = new();
        texts.AddThemeConstantOverride("separation", 0);
        texts.AddChild(_name);
        texts.AddChild(_price);
        this.Row([_icon, texts.Expand(), .. _amountButtons, _sellAll]);
    }

    public void Refresh()
    {
        int count = _count();
        double ratio = _prices.GetRatio(_item);
        // The icons of blocks are only ready a moment after the game starts, so set the icon at each refresh.
        _icon.Texture = _item.Icon;
        _name.Text = $"{_item.DisplayName} ×{count}";
        _price.Text = ratio < 1.0 ? $"{_item.Price * ratio:0.#} each, {ratio * 100.0:0}% of the full price" : $"{_item.Price:0.#} each";
        _price.AddThemeColorOverride("font_color", ratio < LowRatio ? Widgets.Bad : Widgets.Muted);
        foreach ((Button button, int amount) in _amountButtons.Zip(Amounts))
        {
            button.Text = $"{amount} for {_prices.Quote(_item, amount)}";
            button.Disabled = count < amount;
        }
        _sellAll.Text = $"All for {_prices.Quote(_item, count)}";
    }

    private static Button CreateButton(Action onPressed)
    {
        Button button = Widgets.Button("", onPressed);
        button.CustomMinimumSize = new Vector2(ButtonWidth, 0.0f);
        return button;
    }
}
