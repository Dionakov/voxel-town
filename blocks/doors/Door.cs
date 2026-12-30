using Godot;

namespace VoxelTown;

/// <summary>
/// The model of a door, which turns when the door opens. It has no effect on movement: people can always
/// walk through the blocks of a door.
/// </summary>
public partial class Door : Node3D
{
    private const float OpenAngle = Mathf.Pi * 0.45f;
    private const float TurnSpeed = 9.0f;
    private static readonly AudioStream OpenSound = GD.Load<AudioStream>("res://sounds/door_open.tres");
    private static readonly AudioStream CloseSound = GD.Load<AudioStream>("res://sounds/door_close.tres");

    private readonly Vector3I _position;
    private bool _isAlongX = true;
    private bool _isMirrored;
    private bool _isOpen;
    private float _openAngle = OpenAngle;
    private readonly AudioStreamPlayer3D _sound = new() { VolumeDb = -16.0f, UnitSize = 5.0f, MaxDistance = 32.0f };

    /// <param name="position">The position of the lower block.</param>
    public Door(Vector3I position, BlockType lower, BlockType upper)
    {
        _position = position;
        TopLevel = true;
        AddHalf(lower, height: 0);
        AddHalf(upper, height: 1);
        AddChild(_sound);
        Place();
    }

    public Vector3 Center => _position + new Vector3(0.5f, 0.0f, 0.5f);

    /// <param name="isAlongX">True if the wall around the door runs along x, false if it runs along z.</param>
    /// <param name="isMirrored">Whether the hinge is on the other side, for the second half of a double door.</param>
    /// <param name="nearestPerson">The door opens away from them. It keeps its direction while they walk through.</param>
    public void Update(bool isAlongX, bool isMirrored, bool isOpen, Vector3 nearestPerson)
    {
        if (isAlongX != _isAlongX || isMirrored != _isMirrored)
        {
            _isAlongX = isAlongX;
            _isMirrored = isMirrored;
            Place();
        }
        if (isOpen && !_isOpen)
        {
            _openAngle = IsInFront(nearestPerson) != _isMirrored ? OpenAngle : -OpenAngle;
        }
        if (isOpen != _isOpen)
        {
            _sound.Stream = isOpen ? OpenSound : CloseSound;
            _sound.Play();
        }
        _isOpen = isOpen;
    }

    public override void _Process(double delta)
    {
        float targetAngle = GetClosedAngle() + (_isOpen ? _openAngle : 0.0f);
        Rotation = new Vector3(0.0f, Mathf.LerpAngle(Rotation.Y, targetAngle, Mathf.Min(TurnSpeed * (float)delta, 1.0f)), 0.0f);
    }

    /// <summary>A positive angle turns the door away from the people in front of it, or towards them if it is mirrored.</summary>
    private bool IsInFront(Vector3 person) => _isAlongX ? person.Z > Center.Z : person.X < Center.X;

    private float GetClosedAngle() => (_isAlongX ? 0.0f : -Mathf.Pi / 2.0f) + (_isMirrored ? Mathf.Pi : 0.0f);

    /// <summary>Places the hinge in the middle of one side of the block.</summary>
    private void Place()
    {
        float hinge = _isMirrored ? 1.0f : 0.0f;
        Position = _position + (_isAlongX ? new Vector3(hinge, 0.0f, 0.5f) : new Vector3(0.5f, 0.0f, hinge));
        Rotation = new Vector3(0.0f, GetClosedAngle(), 0.0f);
    }

    private void AddHalf(BlockType half, int height)
    {
        // The mesh is centered on its block, and goes along x.
        AddChild(new MeshInstance3D { Mesh = BlockMesher.MeshBlock(half), Position = new Vector3(0.5f, height + 0.5f, 0.0f) });
    }
}
