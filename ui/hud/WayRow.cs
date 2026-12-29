using Godot;

namespace VoxelTown;

/// <summary>Shows an arrow to a place, its name and its distance.</summary>
public partial class WayRow : HBoxContainer
{
    private readonly DirectionArrow _arrow = new();
    private readonly Label _text = Widgets.Text(fontSize: Widgets.SmallFontSize);

    public WayRow()
    {
        this.Row(_arrow, _text);
    }

    /// <param name="way">The vector from the player to the place.</param>
    public void Update(string name, Vector3 way, Vector3 lookDirection)
    {
        _arrow.Angle = GetTurn(lookDirection, way);
        _text.Text = $"{name}, {Widgets.FormatDistance(Flatten(way).Length())}";
    }

    /// <summary>
    /// The angle to turn to the right to go from one direction to the other, in radians.
    /// The height of both is ignored.
    /// </summary>
    public static float GetTurn(Vector3 from, Vector3 to) => Flatten(from).AngleTo(Flatten(to));

    private static Vector2 Flatten(Vector3 direction) => new(direction.X, direction.Z);
}
