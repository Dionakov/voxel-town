using Godot;

namespace VoxelTown;

/// <summary>Small things that float in the air of a biome, such as snow, petals or embers.</summary>
[Tool]
[GlobalClass]
public partial class AirEffect : Resource
{
    [Export]
    public Color Color { get; set; } = Colors.White;
    [Export]
    public double Size { get; set; } = 0.08;
    /// <summary>How many are in the air around the player at the same time.</summary>
    [Export]
    public int Amount { get; set; } = 200;
    /// <summary>In blocks per second.</summary>
    [Export]
    public Vector3 Velocity { get; set; } = new Vector3(0, -1, 0);
    /// <summary>How much the path of each one differs from Velocity.</summary>
    [Export]
    public double Wander { get; set; } = 0.5;
    [Export]
    public double LifetimeSeconds { get; set; } = 8.0;
    /// <summary>How bright they are in the dark. 0 for no glow.</summary>
    [Export]
    public double Glow { get; set; }
    [Export]
    public bool IsNightOnly { get; set; }
}
