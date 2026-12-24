using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>
/// A body that walks from cell to cell. It checks the blocks again before each step, so it finds another
/// way when they change, and falls when the ground goes.
/// </summary>
public class Walker(WalkGrid grid, Pathfinder pathfinder, WalkerSpeeds speeds, Vector3I startCell)
{
    private const float Tolerance = 0.001f;
    private const float HalfWidth = 0.3f;

    /// <summary>Between the feet.</summary>
    public Vector3 Position { get; private set; } = GetCenter(startCell);
    /// <summary>Horizontal and 1 long.</summary>
    public Vector3 Facing { get; private set; } = Vector3.Back;
    /// <summary>Null when there is nowhere to go.</summary>
    public Vector3I? Destination { get; private set; }

    /// <summary>1 is the speed of its WalkerSpeeds.</summary>
    public double SpeedRatio { get; set; } = 1.0;

    public Vector3I Cell => WorldCoords.WorldToBlock(Position + Vector3.Up * Tolerance);
    /// <summary>A search is slow, so the owner of a crowd decides when each one happens: see FindPath().</summary>
    public bool NeedsPath => _path.Count == 0 && Destination != null && IsStanding;
    public bool IsStanding => grid.CanStand(Cell) && Position.Y - Cell.Y < Tolerance;

    private readonly Queue<Vector3I> _path = [];
    /// <summary>Not over yet. Null when there's nothing to look for.</summary>
    private PathSearch? _search;
    /// <summary>The last cell of the path that was reached.</summary>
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

    /// <summary>Stays where it is, or lands first.</summary>
    public void Stop()
    {
        Destination = null;
        _search = null;
        _path.Clear();
    }

    /// <summary>
    /// Call when NeedsPath, again and again if maxCells is small. Without a way there, the destination is
    /// dropped. Returns how many cells were explored.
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
        // Back to the center of the cell first: the steps are only checked from center to center.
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
        // The average speed gives the right height of a jump for any delta, also when time goes faster.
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
