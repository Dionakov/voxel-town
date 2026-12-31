using Godot;

namespace VoxelTown;

/// <summary>A box with the picture of what somebody uses or carries, and a caption below. An empty box shows what they could have.</summary>
public static class GearSlot
{
    private const int IconSize = 32;

    /// <param name="item">Null for an empty box.</param>
    /// <param name="hint">Shown when the mouse points at an empty box.</param>
    public static VBoxContainer Create(ItemDefinition? item, string caption, int count = 1, string hint = "")
    {
        PanelContainer box = new() { ThemeTypeVariation = "Slot", MouseFilter = Control.MouseFilterEnum.Pass };
        box.AddChild(Widgets.Icon(item?.Icon, IconSize));
        if (count > 1)
        {
            Label number = Widgets.Caption($"{count}");
            number.SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd;
            number.SizeFlagsVertical = Control.SizeFlags.ShrinkEnd;
            box.AddChild(number);
        }
        HBoxContainer center = new() { Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = Control.MouseFilterEnum.Pass };
        center.AddChild(box);
        Label name = Widgets.Text(caption, Widgets.SmallFontSize, Widgets.Muted);
        name.HorizontalAlignment = HorizontalAlignment.Center;
        VBoxContainer slot = new() { TooltipText = item?.DisplayName ?? hint };
        slot.AddThemeConstantOverride("separation", 2);
        slot.AddChild(center);
        slot.AddChild(name);
        return slot;
    }
}
