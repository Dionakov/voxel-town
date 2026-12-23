using Godot;

namespace VoxelTown;

/// <summary>What floats in the air of a biome: snow, petals, embers.</summary>
[Tool]
[GlobalClass]
public partial class AirEffect : Resource
{
    [Export]
    public Color Color { get; set; } = Colors.White;
    [Export]
    public double Size { get; set; } = 0.08;
    /// <summary>In the air around the player at the same time.</summary>
    [Export]
    public int Amount { get; set; } = 200;
    /// <summary>Blocks per second.</summary>
    [Export]
    public Vector3 Velocity { get; set; } = new Vector3(0, -1, 0);
    /// <summary>How much each one strays from the common path.</summary>
    [Export]
    public double Wander { get; set; } = 0.5;
    [Export]
    public double LifetimeSeconds { get; set; } = 8.0;
    /// <summary>Above 0 it shines in the dark.</summary>
    [Export]
    public double Glow { get; set; }
    [Export]
    public bool IsNightOnly { get; set; }
}
