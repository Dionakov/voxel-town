using Godot;

namespace VoxelTown;

/// <summary>Shows a walker as a person. For now the body is plain boxes, until there is art for villagers.</summary>
[GlobalClass]
public partial class Villager : Node3D
{
    /// <summary>Between the front leg and the back one.</summary>
    private const float StrideAngle = 0.6f;
    private const float StepsPerBlock = 1.1f;
    private const float TurnSpeed = 10.0f;
    private static readonly Vector3 BodySize = new(0.6f, 1.8f, 0.6f);

    [Export]
    public MeshInstance3D Shirt { get; set; } = null!;
    [Export]
    public MeshInstance3D[] Sleeves { get; set; } = [];
    [Export]
    public Node3D LeftLeg { get; set; } = null!;
    [Export]
    public Node3D RightLeg { get; set; } = null!;
    [Export]
    public Node3D LeftArm { get; set; } = null!;
    [Export]
    public Node3D RightArm { get; set; } = null!;

    private Walker _walker = null!;
    private Stroll _stroll = null!;
    private float _walkedDistance;

    /// <summary>Call once, before the first tick.</summary>
    public void Setup(Walker walker, Stroll stroll, Color shirtColor)
    {
        _walker = walker;
        _stroll = stroll;
        Position = walker.Position;
        StandardMaterial3D shirtMaterial = new() { AlbedoColor = shirtColor };
        Shirt.MaterialOverride = shirtMaterial;
        foreach (MeshInstance3D sleeve in Sleeves)
        {
            sleeve.MaterialOverride = shirtMaterial;
        }
    }

    public Vector3I Cell => _walker.Cell;
    public Vector3I? Destination => _walker.Destination;
    public bool NeedsPath => _walker.NeedsPath;

    public VillagerState GetState() => new(_walker.Cell, _stroll.Center, _walker.Destination);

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
        Animate((_walker.Position - previousPosition) with { Y = 0.0f }, (float)delta);
    }

    public bool OverlapsBlock(Vector3I blockPosition)
    {
        Vector3 corner = _walker.Position - new Vector3(BodySize.X, 0.0f, BodySize.Z) / 2.0f;
        return new Aabb(corner, BodySize).Intersects(new Aabb(blockPosition, Vector3.One));
    }

    private void Animate(Vector3 move, float delta)
    {
        bool isWalking = !move.IsZeroApprox();
        _walkedDistance = isWalking ? _walkedDistance + move.Length() : 0.0f;
        float swing = StrideAngle * Mathf.Sin(_walkedDistance * StepsPerBlock * Mathf.Pi);
        LeftLeg.Rotation = new Vector3(swing, 0.0f, 0.0f);
        RightLeg.Rotation = new Vector3(-swing, 0.0f, 0.0f);
        LeftArm.Rotation = new Vector3(-swing, 0.0f, 0.0f);
        RightArm.Rotation = new Vector3(swing, 0.0f, 0.0f);
        if (isWalking)
        {
            // The model looks towards -Z.
            float targetAngle = Mathf.Atan2(-_walker.Facing.X, -_walker.Facing.Z);
            Rotation = new Vector3(0.0f, Mathf.LerpAngle(Rotation.Y, targetAngle, Mathf.Min(TurnSpeed * delta, 1.0f)), 0.0f);
        }
    }
}
