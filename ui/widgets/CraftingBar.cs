using Godot;

namespace VoxelTown;

/// <summary>Shows what the player is crafting and how far it is. It is hidden while they craft nothing.</summary>
public partial class CraftingBar : PanelContainer
{
    private const float Height = 8.0f;
    private const float HotbarHeight = 76.0f;

    private readonly Crafter _crafter;
    private readonly Label _status = Widgets.Text(fontSize: Widgets.SmallFontSize);
    private readonly ProgressBar _bar = new() { MaxValue = 1.0, Step = 0.0, ShowPercentage = false, CustomMinimumSize = new Vector2(0.0f, Height) };

    public CraftingBar(Crafter crafter)
    {
        _crafter = crafter;
        MouseFilter = MouseFilterEnum.Ignore;
        ThemeTypeVariation = "Note";
        AddChild(new VBoxContainer().Row(_status, _bar));
        Hide();
    }

    /// <summary>For the HUD: a bar in the lower right corner. It is higher than the hotbar, which reaches the corner when the texts are large.</summary>
    public static CraftingBar CreateForHud(Crafter crafter)
    {
        CraftingBar bar = new(crafter)
        {
            Theme = GD.Load<Theme>("res://ui/theme/game_theme.tres"),
            CustomMinimumSize = new Vector2(260.0f, 0.0f),
        };
        bar.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomRight, margin: 12);
        bar.Position += Vector2.Up * HotbarHeight;
        bar.GrowHorizontal = GrowDirection.Begin;
        bar.GrowVertical = GrowDirection.Begin;
        return bar;
    }

    public override void _Process(double delta)
    {
        Visible = _crafter.Status != null;
        _status.Text = _crafter.Status ?? "";
        _bar.Value = _crafter.Progress;
    }
}
