using Godot;

namespace VoxelTown;

/// <summary>A person: someone who walks or strolls, and the look that shows it.</summary>
[GlobalClass]
public partial class Villager : Node3D
{
    private static readonly Vector3 BodySize = new(0.6f, 1.8f, 0.6f);

    [Export]
    public VillagerLook Look { get; set; } = null!;

    private Walker _walker = null!;
    private Stroll _stroll = null!;

    /// <summary>Call once, before the first tick.</summary>
    public void Setup(Walker walker, Stroll stroll, Person person, VillagerSkin skin, Vector3I? bed)
    {
        _walker = walker;
        _stroll = stroll;
        Person = person;
        Bed = bed;
        Position = walker.Position;
        Look.Wear(skin);
        Look.Stand();
    }

    public Person Person { get; private set; } = null!;
    /// <summary>Null for somebody without a home.</summary>
    public Vector3I? Bed { get; set; }
    public Vector3I Cell => _walker.Cell;
    public Vector3I? Destination => _walker.Destination;
    public bool NeedsPath => _walker.NeedsPath;

    public VillagerState GetState() => new(_walker.Cell, _stroll.Center, _walker.Destination, Person: Person, Bed: Bed);

    /// <summary>The villager strolls around that place afterwards.</summary>
    public void SendTo(Vector3I cell)
    {
        _walker.GoTo(cell);
        _stroll.Center = cell;
    }

    public void FindPath() => _walker.FindPath();

    public void Tick(double delta)
    {
        if (_walker.Destination == null && _stroll.Tick(_walker.Cell, delta) is Vector3I destination)
        {
            _walker.GoTo(destination);
        }
        Vector3 previousPosition = _walker.Position;
        _walker.Tick(delta);
        Position = _walker.Position;
        ShowMove(_walker.Position - previousPosition, delta);
    }

    public bool OverlapsBlock(Vector3I blockPosition)
    {
        Vector3 corner = _walker.Position - new Vector3(BodySize.X, 0.0f, BodySize.Z) / 2.0f;
        return new Aabb(corner, BodySize).Intersects(new Aabb(blockPosition, Vector3.One));
    }

    private void ShowMove(Vector3 move, double delta)
    {
        // Jumping up a step counts: the villager doesn't move forward for a moment.
        if (move.IsZeroApprox())
        {
            Look.Stand();
        }
        else
        {
            Look.Walk(_walker.Facing, delta);
        }
    }
}
