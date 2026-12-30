using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// The body that the player sees: its clothes, its direction and its animation. It doesn't
/// know what the villager is doing.
/// </summary>
[GlobalClass]
public partial class VillagerLook : Node3D
{
    private const string IdleAnimation = "idle";
    private const string WalkAnimation = "walk";
    private const string WorkAnimation = "interact-right";
    private const string FightAnimation = "attack-melee-right";
    private const string FallAnimation = "die";
    private const string RestAnimation = "sit";
    private const string SpeakAnimation = "emote-yes";
    private const double BlendSeconds = 0.15;
    private const string HandPart = "arm-right";
    private const string HeadPart = "head";
    private const string LegParts = "leg-";
    private const float TurnSpeed = 10.0f;
    /// <summary>The length of the longest side of the carried item, in blocks. Every item is scaled to it.</summary>
    private const float CarriedSize = 0.45f;
    private static readonly Vector3 InTheArms = new(0.0f, 0.75f, 0.5f);
    private static readonly Vector3 OnTheCart = new(0.0f, 0.7f, -0.85f);

    [Export]
    public Node3D Model { get; set; } = null!;

    // Kept in a field because GetNode() creates objects. Calling it on every tick would make the garbage
    // collector stop the game for moments.
    private AnimationPlayer? _animations;
    private string _animation = "";
    private MeshInstance3D? _held;
    private MeshInstance3D? _pulled;
    private MeshInstance3D? _carried;

    /// <summary>Dresses the villager. Call it once.</summary>
    public void Wear(OutfitParts outfit)
    {
        foreach (MeshInstance3D part in Model.FindChildren("*", nameof(MeshInstance3D), owned: false).OfType<MeshInstance3D>())
        {
            string name = part.Name;
            part.MaterialOverride = name == HeadPart ? outfit.Head : name.StartsWith(LegParts) ? outfit.Trousers : outfit.Top;
        }
        if (outfit.Hat != null)
        {
            Model.FindChild(HeadPart, owned: false).AddChild(new MeshInstance3D { Mesh = outfit.Hat });
        }
    }

    /// <summary>Shows an item in the right hand.</summary>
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

    /// <summary>Shows a cart behind the villager.</summary>
    /// <param name="mesh">Null for no cart.</param>
    public void Pull(Mesh? mesh)
    {
        if (_pulled == null)
        {
            _pulled = new MeshInstance3D { Position = new Vector3(0.0f, 0.5f, -0.85f) };
            AddChild(_pulled);
        }
        _pulled.Mesh = mesh;
    }

    /// <summary>Shows an item in the cart, or in the arms if there is no cart.</summary>
    /// <param name="mesh">Null to show no item.</param>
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

    /// <summary>Falls to the ground and stays there.</summary>
    public void Lie() => Play(FallAnimation, Animation.LoopModeEnum.None);

    /// <param name="facing">The direction to look in. Horizontal, with a length of 1.</param>
    public void Walk(Vector3 facing, double delta)
    {
        Play(WalkAnimation);
        Turn(facing, delta);
    }

    /// <param name="facing">The direction to look in. Horizontal, of any length.</param>
    public void Work(Vector3 facing, double delta)
    {
        Play(WorkAnimation);
        Turn(facing, delta);
    }

    /// <param name="facing">The direction to look in. Horizontal, of any length.</param>
    public void Fight(Vector3 facing, double delta)
    {
        Play(FightAnimation);
        Turn(facing, delta);
    }

    /// <param name="facing">The direction to look in. Horizontal, of any length.</param>
    public void Rest(Vector3 facing, double delta)
    {
        Play(RestAnimation);
        Turn(facing, delta);
    }

    /// <param name="facing">The direction to look in. Horizontal, of any length.</param>
    /// <param name="isSpeaking">True to speak, false to listen.</param>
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

    private void Play(string animation, Animation.LoopModeEnum loop = Animation.LoopModeEnum.Linear)
    {
        if (animation == _animation)
            return;
        _animation = animation;
        _animations ??= Model.GetNode<AnimationPlayer>("AnimationPlayer");
        _animations.GetAnimation(animation).LoopMode = loop;
        _animations.Play(animation, BlendSeconds);
    }
}
