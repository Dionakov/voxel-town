using Godot;

namespace VoxelTown;

/// <summary>A block that speeds up the stations around it. Villagers still have to work at the stations.</summary>
[Tool]
[GlobalClass]
public partial class MachineType : Resource
{
    [Export]
    public string Name { get; set; } = null!;
    /// <summary>The key of the machine's block.</summary>
    [Export]
    public StringName Block { get; set; } = null!;
    /// <summary>The keys of the station blocks that it speeds up.</summary>
    [Export]
    public StringName[] Stations { get; set; } = [];
    /// <summary>How far away the stations can be, in blocks.</summary>
    [Export]
    public double Reach { get; set; } = 8.0;
    /// <summary>How many times faster the work goes at these stations.</summary>
    [Export]
    public double SpeedRatio { get; set; } = 1.0;
    /// <summary>
    /// Whether it only runs near water. Water in any of the 26 blocks around it counts, because a bank
    /// is often higher than the water.
    /// </summary>
    [Export]
    public bool NeedsWater { get; set; }
}
