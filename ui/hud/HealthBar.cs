using Godot;

namespace VoxelTown;

/// <summary>Shows the player's health above their food while they are hurt. The screen turns red for a moment at each bite.</summary>
public partial class HealthBar : Control
{
    private const float FlashStrength = 0.35f;
    private const float FlashFade = 1.2f;
    private static readonly Color FlashColor = new(0.8f, 0.1f, 0.1f);

    private readonly Player _player;
    private readonly ColorRect _flash = new() { Color = Colors.Transparent, MouseFilter = MouseFilterEnum.Ignore };
    private readonly HBoxContainer _row = new() { MouseFilter = MouseFilterEnum.Ignore };
    private readonly ProgressBar _bar = new()
    {
        MaxValue = Health.Max,
        ShowPercentage = false,
        CustomMinimumSize = new Vector2(180.0f, 12.0f),
        SizeFlagsVertical = SizeFlags.ShrinkCenter,
        MouseFilter = MouseFilterEnum.Ignore,
        Modulate = Widgets.Bad,
    };
    private double _shownHealth;

    public HealthBar(Player player)
    {
        _player = player;
        _shownHealth = player.Health.Points;
        Theme = GD.Load<Theme>("res://ui/theme/game_theme.tres");
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsPreset(LayoutPreset.FullRect);
        _flash.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(_flash);
        // Its right end is above the one of the food bar.
        _row.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterBottom);
        _row.GrowHorizontal = GrowDirection.Begin;
        _row.GrowVertical = GrowDirection.Begin;
        _row.OffsetLeft = _row.OffsetRight = 260.0f;
        _row.OffsetTop = _row.OffsetBottom = -88.0f;
        AddChild(_row.Row(Widgets.Text("Health", Widgets.SmallFontSize), _bar));
        Update(0.0);
    }

    public override void _Process(double delta) => Update(delta);

    private void Update(double delta)
    {
        double health = _player.Health.Points;
        float strength = health < _shownHealth ? FlashStrength : Mathf.Max(_flash.Color.A - FlashFade * FlashStrength * (float)delta, 0.0f);
        _shownHealth = health;
        _flash.Color = FlashColor with { A = strength };
        _flash.Visible = strength > 0.0f;
        _row.Visible = health < Health.Max;
        _bar.Value = health;
    }
}
