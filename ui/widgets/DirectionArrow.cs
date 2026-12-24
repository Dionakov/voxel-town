using Godot;

namespace VoxelTown;

/// <summary>An arrow that shows a direction. It points up when the place is in front of the player.</summary>
public partial class DirectionArrow : Control
{
    private const float Radius = 9.0f;
    private static readonly Vector2[] Shape = [new(0.0f, -Radius), new(0.7f * Radius, Radius), new(0.0f, 0.5f * Radius), new(-0.7f * Radius, Radius)];

    private float _angle;

    /// <summary>The angle to the right of the player's view, in radians.</summary>
    public float Angle
    {
        get => _angle;
        set
        {
            _angle = value;
            QueueRedraw();
        }
    }

    public DirectionArrow()
    {
        CustomMinimumSize = 2.0f * Radius * Vector2.One;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Draw()
    {
        DrawSetTransform(Size / 2.0f, _angle);
        DrawColoredPolygon(Shape, Widgets.Idle);
    }
}
