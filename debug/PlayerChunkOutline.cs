using Godot;

namespace VoxelTown;

[GlobalClass]
public partial class PlayerChunkOutline : MeshInstance3D
{
    [Export]
    public Material Material { get; set; } = GD.Load<Material>("res://player/targeting/outline_material.tres");
    [Export]
    public Vector3 Size { get; set; } = Vector3.One * ChunkData.ChunkSize;
    [Export]
    public Node3D? Player { get; set; }

    public override void _Ready()
    {
        Mesh = OutlineMesh.Build(Size);
        TopLevel = true;
        SetSurfaceOverrideMaterial(0, Material);
        Hide();
    }

    /// <summary>Follows the player's chunk itself: respawns and teleports don't emit ChunkPositionChanged.</summary>
    public override void _Process(double _delta)
    {
        if (Visible && Player != null)
        {
            GlobalPosition = (Vector3)WorldCoords.WorldToChunk(Player.GlobalPosition) * Size;
        }
    }

    public override void _Input(InputEvent @event)
    {
        if (@event.IsActionPressed("debug_toggle_chunk_outline"))
        {
            Visible = !Visible;
        }
    }
}
