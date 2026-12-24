using Godot;

namespace VoxelTown;

/// <summary>The model of a water wheel, which turns. It is twice as large as its block, and has no effect on the game.</summary>
public partial class WaterWheel : Node3D
{
    private const float Size = 2.0f;
    private const float TurnSpeed = 0.8f;

    private readonly Node3D _wheel = new();

    public WaterWheel(Vector3I position, BlockType type)
    {
        TopLevel = true;
        Position = position + BlockMesher.CenterOffset;
        Scale = Size * Vector3.One;
        Mesh mesh = BlockMesher.MeshBlock(type);
        // The block's model has four spokes, and the wheel needs eight, so the mesh is added twice.
        _wheel.AddChild(new MeshInstance3D { Mesh = mesh });
        _wheel.AddChild(new MeshInstance3D { Mesh = mesh, RotationDegrees = new Vector3(0.0f, 0.0f, 45.0f) });
        AddChild(_wheel);
    }

    public bool IsRunning { get; set; }

    /// <param name="isAlongX">True if the wall behind the wheel runs along x, false if it runs along z.</param>
    public void Face(bool isAlongX) => Rotation = new Vector3(0.0f, isAlongX ? 0.0f : Mathf.Pi / 2.0f, 0.0f);

    public override void _Process(double delta)
    {
        if (IsRunning)
        {
            _wheel.RotateZ(TurnSpeed * (float)delta);
        }
    }
}
