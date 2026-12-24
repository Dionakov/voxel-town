using System;
using Godot;

namespace VoxelTown;

/// <summary>Where the old map leads, in the corner of the screen. Hidden at home, where the player has other things to do.</summary>
public partial class OldMapPanel : PanelContainer
{
    private readonly OldMap _map;
    private readonly Func<Vector3> _getPosition;
    private readonly Func<Vector3> _getLookDirection;
    private readonly Func<bool> _isAtHome;
    private readonly DirectionArrow _arrow = new();
    private readonly Label _text = Widgets.Text(fontSize: Widgets.SmallFontSize);

    public OldMapPanel(OldMap map, Func<Vector3> getPosition, Func<Vector3> getLookDirection, Func<bool> isAtHome)
    {
        _map = map;
        _getPosition = getPosition;
        _getLookDirection = getLookDirection;
        _isAtHome = isAtHome;
        Theme = GD.Load<Theme>("res://ui/theme/game_theme.tres");
        MouseFilter = MouseFilterEnum.Ignore;
        SelfModulate = new Color(1.0f, 1.0f, 1.0f, 0.8f);
        SetAnchorsAndOffsetsPreset(LayoutPreset.TopLeft, margin: 12);
        AddChild(new HBoxContainer().Row(_arrow, _text));
    }

    public override void _Process(double _delta)
    {
        MapMark? mark = _isAtHome() ? null : _map.Mark;
        Visible = mark != null;
        if (mark == null)
            return;
        Vector3 way = mark.Chest - _getPosition();
        _arrow.Angle = GetTurn(_getLookDirection(), way);
        _text.Text = $"Old map: {mark.Name.ToLower()}, {Flatten(way).Length():0} blocks";
    }

    /// <summary>To the right, in radians, however high both look.</summary>
    public static float GetTurn(Vector3 from, Vector3 to) => Flatten(from).AngleTo(Flatten(to));

    private static Vector2 Flatten(Vector3 direction) => new(direction.X, direction.Z);
}
