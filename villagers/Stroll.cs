using Godot;

namespace VoxelTown;

/// <summary>What a villager does without work: short walks around a place, with pauses.</summary>
public class Stroll(WalkGrid grid, Pathfinder pathfinder, SeededRandom random, Vector3I center)
{
    /// <summary>In blocks, horizontally from the center.</summary>
    public const int Radius = 8;
    /// <summary>A way back longer than a few steps around an obstacle isn't worth the search.</summary>
    private const int MaxExplored = 300;
    private const int MaxHeightDifference = 4;
    private const float MinPauseSeconds = 1.0f;
    private const float MaxPauseSeconds = 5.0f;

    public Vector3I Center { get; set; } = center;

    private double _pauseSeconds = random.NextFloat(0.0f, MaxPauseSeconds);

    /// <summary>Call only while the villager has nowhere to go. Returns where to go next, or null to stay here.</summary>
    public Vector3I? Tick(Vector3I currentCell, double delta)
    {
        _pauseSeconds -= delta;
        if (_pauseSeconds > 0.0)
            return null;
        _pauseSeconds = random.NextFloat(MinPauseSeconds, MaxPauseSeconds);
        return PickDestination() is Vector3I destination && CanComeBack(destination, currentCell) ? destination : null;
    }

    private Vector3I? PickDestination()
    {
        Vector3I column = Center + new Vector3I(random.NextInt(-Radius, Radius), 0, random.NextInt(-Radius, Radius));
        for (int height = MaxHeightDifference; height >= -MaxHeightDifference; height--)
        {
            Vector3I cell = column + height * Vector3I.Up;
            if (grid.CanStand(cell))
                return grid.IsWater(cell) ? null : cell;
        }
        return null;
    }

    /// <summary>A drop can be too high to climb again: a stroll must not end at the bottom of a pit.</summary>
    private bool CanComeBack(Vector3I destination, Vector3I currentCell) =>
        pathfinder.FindPath(destination, currentCell, MaxExplored) != null;
}
