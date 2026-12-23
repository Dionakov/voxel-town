using Godot;

namespace VoxelTown;

/// <summary>The part of a door that turns. It's only a picture: the door's blocks let everyone through.</summary>
public partial class Door : Node3D
{
    private const float OpenAngle = Mathf.Pi * 0.45f;
    private const float TurnSpeed = 9.0f;

    private readonly Vector3I _position;
    private bool _isAlongX = true;
    private bool _isOpen;

    /// <param name="position">Of its lower block.</param>
    public Door(Vector3I position, BlockType lower, BlockType upper)
    {
        _position = position;
        TopLevel = true;
        AddHalf(lower, height: 0);
        AddHalf(upper, height: 1);
        Place();
    }

    public Vector3 Center => _position + new Vector3(0.5f, 0.0f, 0.5f);

    /// <param name="isAlongX">The wall it stands in goes along x, not z.</param>
    public void Update(bool isAlongX, bool isOpen)
    {
        if (isAlongX != _isAlongX)
        {
            _isAlongX = isAlongX;
            Place();
        }
        _isOpen = isOpen;
    }

    public override void _Process(double delta)
    {
        float targetAngle = GetClosedAngle() + (_isOpen ? OpenAngle : 0.0f);
        Rotation = new Vector3(0.0f, Mathf.LerpAngle(Rotation.Y, targetAngle, Mathf.Min(TurnSpeed * (float)delta, 1.0f)), 0.0f);
    }

    private float GetClosedAngle() => _isAlongX ? 0.0f : -Mathf.Pi / 2.0f;

    /// <summary>The hinge is in the middle of one side of the block.</summary>
    private void Place()
    {
        Position = _position + (_isAlongX ? new Vector3(0.0f, 0.0f, 0.5f) : new Vector3(0.5f, 0.0f, 0.0f));
        Rotation = new Vector3(0.0f, GetClosedAngle(), 0.0f);
    }

    private void AddHalf(BlockType half, int height)
    {
        // The mesh is centered on its block, and goes along x.
        AddChild(new MeshInstance3D { Mesh = BlockMesher.MeshBlock(half), Position = new Vector3(0.5f, height + 0.5f, 0.0f) });
    }
}
