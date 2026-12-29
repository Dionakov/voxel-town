using Godot;

namespace VoxelTown;

/// <summary>A see-through box around a zone that the player chooses or that builders dig up.</summary>
public partial class ZoneBox : MeshInstance3D
{
    private static readonly Color Color = new(0.45f, 0.8f, 1.0f, 0.25f);
    /// <summary>The box is a little larger than the blocks, so that its sides don't flicker with theirs.</summary>
    private const float Margin = 0.02f;

    /// <param name="showsThroughGround">Whether the part inside the ground is visible too.</param>
    public ZoneBox(bool showsThroughGround) => MaterialOverride = new StandardMaterial3D
    {
        AlbedoColor = Color,
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        NoDepthTest = showsThroughGround,
    };

    public void ShowBox(BlockBox box)
    {
        Mesh = new BoxMesh { Size = box.Size + 2.0f * Margin * Vector3.One };
        Position = box.First + (Vector3)box.Size / 2.0f;
        Show();
    }
}
