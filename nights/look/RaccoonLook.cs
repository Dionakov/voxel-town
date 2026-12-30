using Godot;

namespace VoxelTown;

/// <summary>The body of a raccoon that the player sees: its direction, its animation and what it carries.</summary>
public partial class RaccoonLook : Node3D
{
    private const float ModelScale = 0.6f;
    private const double BlendSeconds = 0.15;
    private const float TurnSpeed = 12.0f;
    private const float LootSize = 0.4f;
    private const double FlinchSeconds = 0.35;
    private const float BackHeight = 0.8f;
    private static readonly PackedScene Scene = GD.Load<PackedScene>("res://nights/look/raccoon.glb");

    private readonly AnimationPlayer _animations;
    private readonly MeshInstance3D _loot = new();
    private string _animation = "";
    private double _secondsFlinching;

    public RaccoonLook()
    {
        Node3D model = Scene.Instantiate<Node3D>();
        model.Scale = ModelScale * Vector3.One;
        AddChild(model);
        AddChild(_loot);
        _animations = model.GetNode<AnimationPlayer>("AnimationPlayer");
    }

    /// <summary>Shows for a moment that it was hit.</summary>
    public void Flinch()
    {
        Play("hurt");
        _secondsFlinching = FlinchSeconds;
    }

    public override void _PhysicsProcess(double delta) => _secondsFlinching -= delta;

    public void Stand() => Play("idle");

    public void Run(Vector3 facing, double delta)
    {
        Play("run");
        Turn(facing, delta);
    }

    /// <param name="facing">The direction of the chest. Horizontal, of any length.</param>
    public void Search(Vector3 facing, double delta)
    {
        Play("dig");
        Turn(facing, delta);
    }

    /// <summary>Shows an item on its back.</summary>
    public void Carry(Mesh? mesh)
    {
        _loot.Mesh = mesh;
        if (mesh == null)
            return;
        Aabb box = mesh.GetAabb();
        float scale = LootSize / box.GetLongestAxisSize();
        _loot.Scale = scale * Vector3.One;
        _loot.Position = BackHeight * Vector3.Up - scale * (box.GetCenter() with { Y = box.Position.Y });
    }

    private void Turn(Vector3 facing, double delta)
    {
        // The model looks towards +Z.
        float targetAngle = Mathf.Atan2(facing.X, facing.Z);
        Rotation = new Vector3(0.0f, Mathf.LerpAngle(Rotation.Y, targetAngle, Mathf.Min(TurnSpeed * (float)delta, 1.0f)), 0.0f);
    }

    private void Play(string animation)
    {
        if (animation == _animation || _secondsFlinching > 0.0)
            return;
        _animation = animation;
        _animations.GetAnimation(animation).LoopMode = Animation.LoopModeEnum.Linear;
        _animations.Play(animation, BlendSeconds);
    }
}
