using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>The body people see: a skin, a direction and an animation. It knows nothing about what the villager does.</summary>
[GlobalClass]
public partial class VillagerLook : Node3D
{
    private const string IdleAnimation = "idle";
    private const string WalkAnimation = "walk";
    private const string WorkAnimation = "interact-right";
    private const string RestAnimation = "sit";
    private const double BlendSeconds = 0.15;
    private const float TurnSpeed = 10.0f;

    [Export]
    public Node3D Model { get; set; } = null!;

    // Kept here, because asking the engine creates objects on every tick: the garbage collector then stops the game.
    private AnimationPlayer? _animations;
    private string _animation = "";

    public void Wear(VillagerSkin skin)
    {
        foreach (MeshInstance3D part in Model.FindChildren("*", nameof(MeshInstance3D), owned: false).OfType<MeshInstance3D>())
        {
            part.MaterialOverride = skin.Material;
        }
    }

    public void Stand() => Play(IdleAnimation);

    /// <param name="facing">Horizontal and 1 long.</param>
    public void Walk(Vector3 facing, double delta)
    {
        Play(WalkAnimation);
        Turn(facing, delta);
    }

    /// <param name="facing">Horizontal.</param>
    public void Work(Vector3 facing, double delta)
    {
        Play(WorkAnimation);
        Turn(facing, delta);
    }

    /// <param name="facing">Horizontal.</param>
    public void Rest(Vector3 facing, double delta)
    {
        Play(RestAnimation);
        Turn(facing, delta);
    }

    private void Turn(Vector3 facing, double delta)
    {
        // The model looks towards +Z.
        float targetAngle = Mathf.Atan2(facing.X, facing.Z);
        float turn = Mathf.Min(TurnSpeed * (float)delta, 1.0f);
        Rotation = new Vector3(0.0f, Mathf.LerpAngle(Rotation.Y, targetAngle, turn), 0.0f);
    }

    private void Play(string animation)
    {
        if (animation == _animation)
            return;
        _animation = animation;
        _animations ??= Model.GetNode<AnimationPlayer>("AnimationPlayer");
        _animations.GetAnimation(animation).LoopMode = Animation.LoopModeEnum.Linear;
        _animations.Play(animation, BlendSeconds);
    }
}
