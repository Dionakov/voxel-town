namespace VoxelTown;

/// <summary>The speeds of a walker in blocks per second, and its gravity in blocks per second squared.</summary>
public record WalkerSpeeds
{
    public const double DefaultWalk = 3.0;

    public double Walk { get; init; } = DefaultWalk;
    public double Swim { get; init; } = 1.5;
    /// <summary>How fast it rises to the surface when it is under water.</summary>
    public double Rise { get; init; } = 2.0;
    public double Gravity { get; init; } = 30.0;
    /// <summary>How high it jumps, in blocks: a little more than the one block it has to climb.</summary>
    public double JumpHeight { get; init; } = 1.25;
    /// <summary>The fastest fall. It is less than one block per tick, so that nobody falls through the ground.</summary>
    public double MaxFall { get; init; } = 40.0;
}
