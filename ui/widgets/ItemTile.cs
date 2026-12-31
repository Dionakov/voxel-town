using System;
using Godot;

namespace VoxelTown;

/// <summary>Shows an item with its name and how many there are. A click moves them all, and other clicks move fewer.</summary>
public partial class ItemTile : Button
{
    /// <summary>How many a click moves while Shift is down.</summary>
    public const int Some = 10;
    private const int IconSize = 36;
    private static readonly Vector2 TileSize = new(84.0f, 96.0f);

    private readonly ItemDefinition _item;
    private readonly Func<ItemDefinition, int> _count;
    private readonly Action<int> _move;
    private readonly Label _number = Widgets.Caption("");

    public ItemTile(ItemDefinition item, Func<ItemDefinition, int> count, Action<int> move)
    {
        _item = item;
        _count = count;
        _move = move;
        Text = item.DisplayName;
        TooltipText = item.DisplayName;
        CustomMinimumSize = TileSize;
        FocusMode = FocusModeEnum.None;
        AutowrapMode = TextServer.AutowrapMode.WordSmart;
        IconAlignment = HorizontalAlignment.Center;
        VerticalIconAlignment = VerticalAlignment.Top;
        AddThemeConstantOverride("icon_max_width", IconSize);
        AddThemeFontSizeOverride("font_size", Widgets.SmallFontSize);
        _number.SetAnchorsAndOffsetsPreset(LayoutPreset.TopRight, margin: 4);
        _number.GrowHorizontal = GrowDirection.Begin;
        AddChild(_number);
    }

    public void Refresh()
    {
        // The icons of blocks are only ready a moment after the game starts, so set the icon at each refresh.
        Icon = _item.Icon;
        _number.Text = $"{_count(_item)}";
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (@event is not InputEventMouseButton { Pressed: true } click)
            return;
        switch (click.ButtonIndex)
        {
            case MouseButton.Left:
                _move(click.ShiftPressed ? Some : _count(_item));
                break;
            case MouseButton.Right:
                _move(1);
                break;
        }
    }
}
