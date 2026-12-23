using Godot;

namespace VoxelTown;

/// <summary>A block that speeds up the stations around it. Somebody still has to work there.</summary>
[Tool]
[GlobalClass]
public partial class MachineType : Resource
{
    [Export]
    public string Name { get; set; } = null!;
    /// <summary>The key of the block.</summary>
    [Export]
    public StringName Block { get; set; } = null!;
    /// <summary>The keys of the stations it drives.</summary>
    [Export]
    public StringName[] Stations { get; set; } = [];
    /// <summary>In blocks.</summary>
    [Export]
    public double Reach { get; set; } = 8.0;
    /// <summary>How many times as fast the work goes.</summary>
    [Export]
    public double SpeedRatio { get; set; } = 1.0;
    /// <summary>Stands still without water beside it, also across a corner: a bank is often higher than the water.</summary>
    [Export]
    public bool NeedsWater { get; set; }
}
