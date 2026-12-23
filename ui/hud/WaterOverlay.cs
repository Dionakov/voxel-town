using Godot;

namespace VoxelTown;

/// <summary>Tints the screen while the camera is under water.</summary>
public partial class WaterOverlay : ColorRect
{
    [Export]
    public World World { get; set; } = null!;

    public override void _Process(double _delta)
    {
        Camera3D? camera = GetViewport().GetCamera3D();
        if (camera == null)
            return;
        Vector3 eye = camera.GlobalPosition;
        Vector3I block = WorldCoords.WorldToBlock(eye);
        bool isSurface = !World.IsWater(block + Vector3I.Up);
        Visible = World.IsWater(block) && (!isSurface || eye.Y - block.Y < WaterEmitter.SurfaceHeight);
    }
}
