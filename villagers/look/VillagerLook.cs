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
    private const string SpeakAnimation = "emote-yes";
    private const double BlendSeconds = 0.15;
    private const string HandPart = "arm-right";
    private const float TurnSpeed = 10.0f;
    /// <summary>Of the longest side of what they carry.</summary>
    private const float CarriedSize = 0.45f;
    private static readonly Vector3 InTheArms = new(0.0f, 0.75f, 0.5f);
    private static readonly Vector3 OnTheCart = new(0.0f, 0.7f, -0.85f);

    [Export]
    public Node3D Model { get; set; } = null!;

    // Kept here, because asking the engine creates objects on every tick: the garbage collector then stops the game.
    private AnimationPlayer? _animations;
    private string _animation = "";
    private MeshInstance3D? _held;
    private MeshInstance3D? _pulled;
    private MeshInstance3D? _carried;

    public void Wear(VillagerSkin skin)
    {
        foreach (MeshInstance3D part in Model.FindChildren("*", nameof(MeshInstance3D), owned: false).OfType<MeshInstance3D>())
        {
            part.MaterialOverride = skin.Material;
        }
    }

    /// <summary>Shown in the right hand.</summary>
    /// <param name="mesh">Null for an empty hand.</param>
    public void Hold(Mesh? mesh)
    {
        if (_held == null)
        {
            _held = new MeshInstance3D { Position = new Vector3(-0.2f, -0.95f, 0.35f), RotationDegrees = new Vector3(0.0f, -90.0f, 0.0f) };
            Model.FindChild(HandPart, owned: false).AddChild(_held);
        }
        _held.Mesh = mesh;
    }

    /// <summary>Shown behind them.</summary>
    /// <param name="mesh">Null for nothing.</param>
    public void Pull(Mesh? mesh)
    {
        if (_pulled == null)
        {
            _pulled = new MeshInstance3D { Position = new Vector3(0.0f, 0.5f, -0.85f) };
            AddChild(_pulled);
        }
        _pulled.Mesh = mesh;
    }

    /// <summary>Shown on what they pull, or else in their arms.</summary>
    /// <param name="mesh">Null for nothing.</param>
    public void Carry(Mesh? mesh)
    {
        if (_carried == null)
        {
            _carried = new MeshInstance3D();
            AddChild(_carried);
        }
        _carried.Mesh = mesh;
        if (mesh == null)
            return;
        Aabb box = mesh.GetAabb();
        float scale = CarriedSize / box.GetLongestAxisSize();
        Vector3 bottom = box.GetCenter() with { Y = box.Position.Y };
        _carried.Scale = scale * Vector3.One;
        _carried.Position = (_pulled?.Mesh == null ? InTheArms : OnTheCart) - scale * bottom;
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

    /// <param name="facing">Horizontal.</param>
    /// <param name="isSpeaking">Otherwise they listen.</param>
    public void Talk(Vector3 facing, bool isSpeaking, double delta)
    {
        Play(isSpeaking ? SpeakAnimation : IdleAnimation);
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
