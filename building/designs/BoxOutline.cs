using Godot;

namespace VoxelTown;

/// <summary>Draws the edges of a box of blocks in the world.</summary>
public partial class BoxOutline : MeshInstance3D
{
    public BoxOutline()
    {
        MaterialOverride = GD.Load<Material>("res://player/targeting/outline_material.tres");
        Visible = false;
    }

    public void ShowBox(BlockBox box)
    {
        Mesh = OutlineMesh.Build(box.Size);
        Position = box.First;
        Show();
    }
}
