using Godot;

namespace VoxelTown;

/// <summary>What floats around a villager: the item they carry, and their name when the player is close, with their activity for the one the player looks at.</summary>
public partial class VillagerTag : Node3D
{
    public const float ReadingDistance = 10.0f;
    private const float IconSize = 0.45f;

    private readonly Sprite3D _icon = new() { Billboard = BaseMaterial3D.BillboardModeEnum.FixedY, Position = new Vector3(0.0f, 2.1f, 0.0f), Shaded = true };
    private readonly Label3D _label = new()
    {
        Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
        Position = new Vector3(0.0f, 2.6f, 0.0f),
        PixelSize = 0.005f,
        FontSize = 36,
        OutlineSize = 10,
        VisibilityRangeEnd = ReadingDistance,
        Font = GD.Load<Font>("res://ui/theme/fonts/PixeloidSans.otf"),
    };

    public VillagerTag()
    {
        AddChild(_icon);
        AddChild(_label);
    }

    /// <param name="activity">Null to show the name alone.</param>
    /// <param name="carried">Null for empty hands.</param>
    public void Update(string name, string? activity, Texture2D? carried)
    {
        _icon.Visible = carried != null;
        if (carried != null && _icon.Texture != carried)
        {
            _icon.Texture = carried;
            _icon.PixelSize = IconSize / carried.GetHeight();
        }
        _label.Text = activity == null ? name : $"{name}\n{activity}";
    }
}
