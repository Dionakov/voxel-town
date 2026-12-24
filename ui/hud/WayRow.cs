using Godot;

namespace VoxelTown;

/// <summary>An arrow to a place, its name, and how far it is.</summary>
public partial class WayRow : HBoxContainer
{
    private readonly DirectionArrow _arrow = new();
    private readonly Label _text = Widgets.Text(fontSize: Widgets.SmallFontSize);

    public WayRow()
    {
        this.Row(_arrow, _text);
    }

    /// <param name="way">From the player to the place.</param>
    public void Update(string name, Vector3 way, Vector3 lookDirection)
    {
        _arrow.Angle = GetTurn(lookDirection, way);
        _text.Text = $"{name}, {Flatten(way).Length():0} blocks";
    }

    /// <summary>To the right, in radians, however high both look.</summary>
    public static float GetTurn(Vector3 from, Vector3 to) => Flatten(from).AngleTo(Flatten(to));

    private static Vector2 Flatten(Vector3 direction) => new(direction.X, direction.Z);
}
