using Godot;

namespace VoxelTown;

[GlobalClass]
public partial class ScreenshotTransform : Resource
{
    [Export]
    public Vector3 GlobalPosition { get; set; }
    [Export]
    public Vector3 Rotation { get; set; }
}
