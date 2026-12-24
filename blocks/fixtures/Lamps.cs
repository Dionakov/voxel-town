using Godot;

namespace VoxelTown;

/// <summary>Adds a light to every lamp.</summary>
public partial class Lamps : Node3D
{
    private const float Range = 7.0f;
    private const float Energy = 1.5f;
    /// <summary>A lamp farther than this from the camera looks bright, but doesn't light the blocks around it.</summary>
    private const float VisibleDistance = 48.0f;
    private static readonly Color LightColor = new("ffd9a0");
    private static readonly StringName BlockKey = "lamp";

    public Lamps(Fixtures fixtures)
    {
        new FixtureNodes<OmniLight3D>(this, BlockKey, (position, _) => MakeLight(position)).Follow(fixtures);
    }

    private static OmniLight3D MakeLight(Vector3I position) => new()
    {
        Position = position + BlockMesher.CenterOffset,
        LightColor = LightColor,
        LightEnergy = Energy,
        OmniRange = Range,
        DistanceFadeEnabled = true,
        DistanceFadeBegin = VisibleDistance,
    };
}
