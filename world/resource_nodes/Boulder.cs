using System;
using Godot;

namespace VoxelTown;

/// <summary>
/// The model and collision of one resource node, a child of its anchor's chunk node.
/// Origin at the center of the model's base, half a block below the ground.
/// </summary>
[GlobalClass]
public partial class Boulder : Node3D
{
    /// <summary>Same layer as chunk.scn's StaticBody3D.</summary>
    public const int CollisionLayer = 1;
    public static readonly Vector3 ModelOrigin = new Vector3(1.0f, 0.5f, 1.0f);

    public const double MinShakeMeters = 0.003;
    public const double MaxShakeMeters = 0.015;
    public const double PopScale = 1.06;
    public const double PopSeconds = 0.12;

    public Vector3I Anchor { get; set; }
    private MeshInstance3D _model;
    private Tween? _pop;

    /// <summary>localAnchor: the anchor's position inside the chunk (the parent chunk node is at the chunk's origin).</summary>
    public Boulder(Vector3I worldAnchor, Vector3I localAnchor, BlockType block)
    {
        Anchor = worldAnchor;
        Name = "Boulder";
        Position = (Vector3)localAnchor + ModelOrigin;

        _model = new MeshInstance3D();
        _model.Mesh = BoulderMesher.MeshBoulder(block);
        _model.Rotation = _model.Rotation with { Y = (float)(Mathf.PosMod((int)(uint)GD.Hash(worldAnchor), 4) * Math.PI / 2.0) };
        // Interpolation would smooth the shake away.
        _model.PhysicsInterpolationMode = Node.PhysicsInterpolationModeEnum.Off;
        AddChild(_model);

        StaticBody3D body = new();
        body.CollisionLayer = (uint)CollisionLayer;
        body.CollisionMask = 0;
        CollisionShape3D shape = new();
        BoxShape3D boxShape = new();
        boxShape.Size = (Vector3)NodeFootprint.Size;
        shape.Shape = boxShape;
        shape.Position = (Vector3)NodeFootprint.Size / 2.0f - ModelOrigin;
        body.AddChild(shape);
        AddChild(body);
    }

    public void Shake(double progressRatio)
    {
        Vector3 direction = new Vector3((float)GD.RandRange(-1.0, 1.0), (float)GD.RandRange(-1.0, 1.0), (float)GD.RandRange(-1.0, 1.0));
        _model.Position = direction * (float)Mathf.Lerp(MinShakeMeters, MaxShakeMeters, progressRatio);
    }

    public void StopShaking()
    {
        _model.Position = Vector3.Zero;
    }

    public void Pop()
    {
        if (_pop != null)
        {
            _pop.Kill();
        }
        _model.Scale = Vector3.One * (float)PopScale;
        _pop = CreateTween();
        _pop.TweenProperty(_model, "scale", Vector3.One, PopSeconds);
    }
}
