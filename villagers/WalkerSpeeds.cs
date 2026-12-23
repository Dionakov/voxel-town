namespace VoxelTown;

/// <summary>In blocks per second. Gravity is in blocks per second, per second.</summary>
public record WalkerSpeeds
{
    public double Walk { get; init; } = 3.0;
    public double Swim { get; init; } = 1.5;
    /// <summary>From under water up to the surface.</summary>
    public double Rise { get; init; } = 2.0;
    public double Gravity { get; init; } = 30.0;
    /// <summary>A little more than the block to climb.</summary>
    public double JumpHeight { get; init; } = 1.25;
    /// <summary>Less than one block per tick, so nobody falls through the ground.</summary>
    public double MaxFall { get; init; } = 40.0;
}
