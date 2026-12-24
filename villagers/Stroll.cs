using Godot;

namespace VoxelTown;

/// <summary>Where idle villagers walk: to random places around a center, with pauses in between.</summary>
public class Stroll(WalkGrid grid, Pathfinder pathfinder, SeededRandom random, Vector3I center)
{
    /// <summary>How far from the center they go, horizontally and in blocks.</summary>
    public const int Radius = 8;
    /// <summary>How many cells CanComeBack() may search. It is enough for a short way around an obstacle.</summary>
    private const int MaxExplored = 300;
    private const int MaxHeightDifference = 4;
    private const float MinPauseSeconds = 1.0f;
    private const float MaxPauseSeconds = 5.0f;

    public Vector3I Center { get; set; } = center;

    private double _pauseSeconds = random.NextFloat(0.0f, MaxPauseSeconds);

    /// <summary>
    /// Returns the next place to walk to, or null to stay here. Call it only while the villager has no destination.
    /// </summary>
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

    /// <summary>
    /// Whether the villager can walk back from the destination. Without this check, they could jump down into a pit
    /// that is too deep to climb out of.
    /// </summary>
    private bool CanComeBack(Vector3I destination, Vector3I currentCell) =>
        pathfinder.FindPath(destination, currentCell, MaxExplored) != null;
}
