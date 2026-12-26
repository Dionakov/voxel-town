using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>
/// A body that walks from cell to cell. It checks the blocks again before each step. If they have changed, it
/// looks for another path, and it falls if the ground is gone.
/// </summary>
public class Walker(WalkGrid grid, Pathfinder pathfinder, WalkerSpeeds speeds, Vector3I startCell, double walkedDistanceTotal)
{
    private const float Tolerance = 0.001f;
    private const float HalfWidth = 0.3f;

    /// <summary>The point on the ground between the feet.</summary>
    public Vector3 Position { get; private set; } = GetCenter(startCell);
    /// <summary>The direction in which it walks. Horizontal, with a length of 1.</summary>
    public Vector3 Facing { get; private set; } = Vector3.Back;
    /// <summary>Null when it isn't going anywhere.</summary>
    public Vector3I? Destination { get; private set; }

    /// <summary>Multiplies the speeds of WalkerSpeeds. 1 is the normal speed.</summary>
    public double SpeedRatio { get; set; } = 1.0;

    /// <summary>How many meters the villager has walked since they came. Falls and jumps don't count.</summary>
    public double WalkedDistanceTotal { get; private set; } = walkedDistanceTotal;

    public Vector3I Cell => WorldCoords.WorldToBlock(Position + Vector3.Up * Tolerance);
    /// <summary>
    /// Whether FindPath() must be called before it can walk. The owner makes the call, because a search is slow and a
    /// crowd must not do them all in one tick.
    /// </summary>
    public bool NeedsPath => _path.Count == 0 && Destination != null && IsStanding;
    public bool IsStanding => grid.CanStand(Cell) && Position.Y - Cell.Y < Tolerance;

    private readonly Queue<Vector3I> _path = [];
    /// <summary>The path search that is still going on. Null if there is none.</summary>
    private PathSearch? _search;
    /// <summary>The cell where the current step started: the last cell of the path that was reached.</summary>
    private Vector3I _stepStart = startCell;
    private double _verticalSpeed;

    public void GoTo(Vector3I destination)
    {
        Destination = destination;
        _search = null;
        _path.Clear();
    }

    public void PutAt(Vector3I cell)
    {
        Stop();
        _stepStart = cell;
        _verticalSpeed = 0.0;
        Position = GetCenter(cell);
    }

    /// <summary>Forgets the destination. If it is in the air, it still falls to the ground.</summary>
    public void Stop()
    {
        Destination = null;
        _search = null;
        _path.Clear();
    }

    /// <summary>
    /// Continues the path search. Call it while NeedsPath is true: with a small maxCells, it takes several calls. If
    /// there is no path, the destination is dropped. Returns how many cells were explored.
    /// </summary>
    public int FindPath(int maxCells = int.MaxValue)
    {
        if (Destination is not Vector3I destination)
            return 0;
        if (_search?.Start != Cell)
        {
            _search = pathfinder.StartSearch(Cell, destination);
        }
        PathSearch search = _search;
        int explored = search.Continue(maxCells);
        if (search.IsOver)
        {
            _search = null;
            Follow(search.Path);
        }
        return explored;
    }

    private void Follow(IReadOnlyList<Vector3I>? path)
    {
        if (path == null)
        {
            Destination = null;
            return;
        }
        // Go to the center of the current cell first, because CanStep() only checks steps from center to center.
        _stepStart = Cell;
        _path.Enqueue(Cell);
        foreach (Vector3I cell in path)
        {
            _path.Enqueue(cell);
        }
    }

    public void Tick(double delta)
    {
        FollowPath();
        if (_path.TryPeek(out Vector3I nextCell))
        {
            WalkTowards(nextCell, delta);
        }
        MoveVertically(delta);
    }

    private void FollowPath()
    {
        if (_path.TryPeek(out Vector3I nextCell) && HasReached(nextCell))
        {
            _stepStart = _path.Dequeue();
            if (_stepStart == Destination)
            {
                Destination = null;
            }
        }
        if (_path.TryPeek(out nextCell) && !CanStillReach(nextCell))
        {
            _path.Clear();
        }
    }

    private bool HasReached(Vector3I cell) => IsStanding && Position.DistanceTo(GetCenter(cell)) < Tolerance;

    private bool CanStillReach(Vector3I nextCell) =>
        nextCell == _stepStart ? grid.CanStand(nextCell) : grid.CanStep(_stepStart, nextCell);

    private void WalkTowards(Vector3I nextCell, double delta)
    {
        Vector3 offset = (GetCenter(nextCell) - Position) with { Y = 0.0f };
        float distance = offset.Length();
        if (distance < Tolerance)
            return;
        Facing = offset / distance;

        bool isBelowNextCell = Position.Y < nextCell.Y - Tolerance;
        if (isBelowNextCell && IsStanding)
        {
            _verticalSpeed = Mathf.Sqrt(2.0 * speeds.Gravity * speeds.JumpHeight);
        }
        // A jumping walker waits in front of the block until its feet are above it.
        float wallDistance = isBelowNextCell ? 0.5f + HalfWidth : 0.0f;
        double speed = grid.IsWater(Cell) ? speeds.Swim : speeds.Walk * grid.GetSpeedRatio(Cell);
        float move = Mathf.Clamp(distance - wallDistance, 0.0f, (float)(speed * SpeedRatio * delta));
        WalkedDistanceTotal += move;
        Position += Facing * move;
    }

    private void MoveVertically(double delta)
    {
        Vector3I cell = Cell;
        if (grid.IsSolid(cell))
        {
            // A block appeared around the feet, for example when its chunk loads.
            LandAt(cell.Y + 1);
            return;
        }
        bool isUnderWater = grid.IsWater(cell) && grid.IsWater(cell + Vector3I.Up);
        double speedBefore = _verticalSpeed;
        _verticalSpeed = isUnderWater ? speeds.Rise : Mathf.Max(_verticalSpeed - speeds.Gravity * delta, -speeds.MaxFall);
        // Use the average of the old and the new speed. The jump then has the right height for any delta,
        // even when the game runs faster.
        float height = Position.Y + (float)((isUnderWater ? _verticalSpeed : (speedBefore + _verticalSpeed) / 2.0) * delta);
        bool isHeldUp = grid.IsWater(cell) || grid.IsSolid(cell + Vector3I.Down);
        if (isHeldUp && height <= cell.Y)
        {
            LandAt(cell.Y);
            return;
        }
        Position = Position with { Y = height };
    }

    private void LandAt(float height)
    {
        _verticalSpeed = 0.0;
        Position = Position with { Y = height };
    }

    private static Vector3 GetCenter(Vector3I cell) => new(cell.X + 0.5f, cell.Y, cell.Z + 0.5f);
}
