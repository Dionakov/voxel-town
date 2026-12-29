using System;
using Godot;

namespace VoxelTown;

/// <summary>Shows an item, how many there are, and buttons to move one, some or all of them.</summary>
public partial class StackRow : HBoxContainer
{
    private const int Some = 10;
    private const int IconSize = 36;

    private readonly ItemDefinition _item;
    private readonly Func<ItemDefinition, int> _count;
    private readonly TextureRect _icon = Widgets.Icon(null, IconSize);
    private readonly Label _name = Widgets.Text();
    private readonly Button _moveOne;
    private readonly Button _moveSome;

    /// <param name="verb">The text of the buttons, such as "Take".</param>
    public StackRow(ItemDefinition item, string verb, Func<ItemDefinition, int> count, Action<int> move)
    {
        _item = item;
        _count = count;
        _moveOne = Widgets.Button($"{verb} 1", () => move(1));
        _moveSome = Widgets.Button($"{verb} {Some}", () => move(Some));
        this.Row(_icon, _name.Expand(), _moveOne, _moveSome, Widgets.Button($"{verb} all", () => move(count(item))));
    }

    public void Refresh()
    {
        int count = _count(_item);
        // The icons of blocks are only ready a moment after the game starts, so set the icon at each refresh.
        _icon.Texture = _item.Icon;
        _name.Text = $"{_item.DisplayName} ×{count}";
        _moveOne.Visible = count > 1;
        _moveSome.Visible = count > Some;
    }
}
