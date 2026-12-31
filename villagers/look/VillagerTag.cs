using Godot;

namespace VoxelTown;

/// <summary>
/// The label that floats above a villager. It shows the item they carry. When the player is close, it also shows
/// their name. If the player looks at them, it shows what they are doing too.
/// </summary>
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
        AutowrapMode = TextServer.AutowrapMode.Word,
        Width = 700,
        VisibilityRangeEnd = ReadingDistance,
        Font = GD.Load<Font>("res://ui/theme/fonts/Barlow-Medium.ttf"),
    };

    public VillagerTag()
    {
        AddChild(_icon);
        AddChild(_label);
    }

    /// <param name="activity">What the villager is doing. Null to show only the name.</param>
    /// <param name="carried">The icon of the item they carry. Null if they carry nothing.</param>
    public void Update(string name, string? activity, Texture2D? carried)
    {
        _icon.Visible = carried != null;
        if (carried != null && _icon.Texture != carried)
        {
            _icon.Texture = carried;
            _icon.PixelSize = IconSize / carried.GetHeight();
        }
        // Otherwise, a block right above the villager would hide what the player looks at.
        _label.NoDepthTest = activity != null;
        _label.Text = activity == null ? name : $"{name}\n{activity}";
    }
}
