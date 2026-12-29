using Godot;

namespace VoxelTown;

/// <summary>Shows what the player is crafting and how far it is. On the HUD, it is hidden while they craft nothing.</summary>
public partial class CraftingBar : VBoxContainer
{
    private const float Height = 8.0f;

    private readonly Crafter _crafter;
    private readonly bool _isHiddenWhenIdle;
    private readonly Label _status = Widgets.Text(fontSize: Widgets.SmallFontSize);
    private readonly ProgressBar _bar = new() { MaxValue = 1.0, Step = 0.0, ShowPercentage = false, CustomMinimumSize = new Vector2(0.0f, Height) };

    /// <param name="isHiddenWhenIdle">False where hiding the bar would move what is below it.</param>
    public CraftingBar(Crafter crafter, bool isHiddenWhenIdle)
    {
        _crafter = crafter;
        MouseFilter = MouseFilterEnum.Ignore;
        _isHiddenWhenIdle = isHiddenWhenIdle;
        AddChild(_status);
        AddChild(_bar);
        Visible = !isHiddenWhenIdle;
    }

    /// <summary>For the HUD: a bar in the lower right corner.</summary>
    public static CraftingBar CreateForHud(Crafter crafter)
    {
        CraftingBar bar = new(crafter, isHiddenWhenIdle: true)
        {
            Theme = GD.Load<Theme>("res://ui/theme/game_theme.tres"),
            CustomMinimumSize = new Vector2(260.0f, 0.0f),
        };
        bar.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomRight, margin: 12);
        bar.GrowHorizontal = GrowDirection.Begin;
        bar.GrowVertical = GrowDirection.Begin;
        return bar;
    }

    public override void _Process(double delta)
    {
        Visible = !_isHiddenWhenIdle || _crafter.Status != null;
        _status.Text = _crafter.Status ?? "You are making nothing";
        _bar.Value = _crafter.Progress;
    }
}
