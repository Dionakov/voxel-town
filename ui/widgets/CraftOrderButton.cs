using Godot;

namespace VoxelTown;

/// <summary>Shows what an order makes and how many times it is still to be made. A click cancels it.</summary>
public partial class CraftOrderButton : Button
{
    private const int IconSize = 28;

    private readonly CraftOrder _order;

    public CraftOrderButton(CraftOrder order, Crafter crafter, ItemDefinition output)
    {
        _order = order;
        Icon = output.Icon;
        TooltipText = $"{output.DisplayName}: click to cancel";
        FocusMode = FocusModeEnum.None;
        AddThemeConstantOverride("icon_max_width", IconSize);
        Pressed += () => crafter.Cancel(order);
    }

    public void Refresh() => Text = $"×{_order.TimesLeft}";
}
