using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>Shows one item in the OrdersTab.</summary>
public partial class OrderRow : HBoxContainer
{
    private const int Step = 10;
    private const int IconSize = 28;
    private const float CountWidth = 170.0f;

    private readonly ItemDefinition _item;
    private readonly Town _town;
    private readonly Towns _towns;
    private readonly TextureRect _icon = Widgets.Icon(null, IconSize);
    private readonly Label _underway = Widgets.Text(fontSize: Widgets.SmallFontSize, color: Widgets.Good);
    private readonly Label _spare = Widgets.Text(fontSize: Widgets.SmallFontSize, color: Widgets.Muted);
    private readonly Label _count = Widgets.Text();
    private readonly Button _less;

    public OrderRow(ItemDefinition item, Town town, Towns towns)
    {
        _item = item;
        _town = town;
        _towns = towns;
        _spare.CustomMinimumSize = new Vector2(CountWidth, 0.0f);
        _count.CustomMinimumSize = new Vector2(CountWidth, 0.0f);
        _less = Widgets.Button("-", () => Change(-Step));
        this.Row(_icon, Widgets.Text(item.DisplayName).Expand(), _underway, _spare, _count, _less, Widgets.Button("+", () => Change(Step)));
    }

    public void Refresh()
    {
        int ordered = _town.Orders.Get(_item);
        int underway = _towns.Shipments.CountUnderway(_town, _item);
        // The icons of blocks are only ready a moment after the game starts, so set the icon at each refresh.
        _icon.Texture = _item.Icon;
        _underway.Text = underway == 0 ? "" : $"{underway} on the way";
        int spare = _towns.All.Where(town => town != _town).Sum(town => town.CountSpare(_item));
        _spare.Text = spare == 0 ? "" : $"{spare} to spare elsewhere";
        _count.Text = ordered == 0 ? $"{_town.Chests.CountOf(_item)} here" : $"{_town.Chests.CountOf(_item)} of {ordered} here";
        _less.Disabled = ordered == 0;
    }

    private void Change(int change)
    {
        _town.Orders.Set(_item, _town.Orders.Get(_item) + change);
        Refresh();
    }
}
