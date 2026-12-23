using Godot;

namespace VoxelTown;

[GlobalClass]
public partial class TargetBlockOutline : MeshInstance3D
{
    [Export]
    public World World { get; set; } = null!;
    [Export]
    public Material Material { get; set; } = GD.Load<Material>("res://player/targeting/outline_material.tres");
    [Export]
    public Vector3 Size { get; set; } = Vector3.One;

    public override void _Ready()
    {
        Mesh = OutlineMesh.Build(Size);
        TopLevel = true;
        SetSurfaceOverrideMaterial(0, Material);
        Hide();
    }

    public void OnBlockInteractorTargetChanged(VoxelRaycast.Hit? target)
    {
        Hide();
        if (target is not VoxelRaycast.Hit hit)
            return;
        Vector3I? nodeAnchor = World.FindNodeAnchor(hit.Position);
        GlobalPosition = nodeAnchor ?? hit.Position;
        Scale = nodeAnchor == null ? Vector3.One : (Vector3)NodeFootprint.Size;
        Show();
    }
}
