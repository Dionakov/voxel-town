using System;
using Godot;

namespace VoxelTown;

[GlobalClass]
public partial class HandAnchor : Node3D
{
    [Export]
    public Player Player { get; set; } = null!;
    [Export]
    public BlockInteractor BlockInteractor { get; set; } = null!;
    [ExportGroup("Walk bob")]
    [Export]
    public double StrideLength { get; set; } = 2.0;
    [Export]
    public Vector2 Amplitude { get; set; } = new(0.012f, 0.018f);
    [Export]
    public double BlendSpeed { get; set; } = 10.0;
    [Export]
    public double MaxStrength { get; set; } = 1.5;
    [ExportGroup("FOV")]
    [Export]
    public double ReferenceFov { get; set; } = 75.0;
    [Export(PropertyHint.Range, "0.0,1.0")]
    public double FovCompensation { get; set; } = 1.0;

    /// <summary>From the place of the hand to the mouth, as the camera sees it.</summary>
    private static readonly Vector3 ToMouth = new(-0.42f, 0.07f, 0.0f);
    /// <summary>Turns the food, because only its edge would be seen in front of the camera.</summary>
    private static readonly float TurnAtMouth = Mathf.DegToRad(65.0f);
    private const double SecondsToMouth = 0.2;
    private const double BitesPerSecond = 3.0;
    private const float BiteHeight = 0.03f;

    private Transform3D _restTransform;
    private double _phase;
    private double _strength;
    /// <summary>How far the hand is on its way to the mouth, from 0 to 1.</summary>
    private double _raised;
    private double _eatingSeconds;
    private Camera3D _camera = null!;

    public override void _Ready()
    {
        _camera = GetParent<Camera3D>();
        _restTransform = Transform;
    }

    public override void _Process(double delta)
    {
        Transform3D hand = Eat(delta, _restTransform.Translated(WalkBob(delta)));
        Transform = new Transform3D(Basis.FromScale(FovScale()), Vector3.Zero) * hand;
    }

    /// <summary>Moves the food to the mouth, then up and down for each bite.</summary>
    private Transform3D Eat(double delta, Transform3D hand)
    {
        bool isEating = BlockInteractor.IsEating;
        _raised = Mathf.MoveToward(_raised, isEating ? 1.0 : 0.0, delta / SecondsToMouth);
        _eatingSeconds = isEating ? _eatingSeconds + delta : 0.0;
        double bite = Mathf.Abs(Mathf.Sin(_eatingSeconds * BitesPerSecond * Mathf.Pi));
        float raised = (float)Mathf.SmoothStep(0.0, 1.0, _raised);
        Vector3 offset = ToMouth + (float)bite * BiteHeight * Vector3.Up;
        return new Transform3D(new Basis(Vector3.Up, raised * TurnAtMouth) * hand.Basis, hand.Origin + raised * offset);
    }

    private Vector3 WalkBob(double delta)
    {
        double horizontalSpeed = new Vector2(Player.Velocity.X, Player.Velocity.Z).Length();
        bool isWalking = Player.IsOnFloor() && !Player.IsFlyMode;
        double targetStrength = isWalking ? Mathf.Min(horizontalSpeed / Player.WalkSpeed, MaxStrength) : 0.0;
        _strength = Mathf.Lerp(_strength, targetStrength, 1.0 - Mathf.Exp(-BlendSpeed * delta));

        if (_strength < 0.001)
        {
            _phase = 0.0;
        }
        else
        {
            _phase = (_phase + horizontalSpeed * delta / StrideLength * Math.Tau) % Math.Tau;
        }

        // One phase cycle is two steps: the sway goes left then right, and abs() makes the hand dip on each step.
        return new Vector3((float)(Mathf.Sin(_phase) * Amplitude.X), (float)(-Mathf.Abs(Mathf.Cos(_phase)) * Amplitude.Y + Amplitude.Y), 0.0f) * (float)_strength;
    }

    /// <summary>How much to scale the hand so that it looks the same on screen when the field of view changes.</summary>
    private Vector3 FovScale()
    {
        double widening = Mathf.Tan(Mathf.DegToRad(_camera.Fov) / 2.0f) / Mathf.Tan(Mathf.DegToRad(ReferenceFov) / 2.0);
        double k = Mathf.Lerp(1.0, widening, FovCompensation);
        return new Vector3((float)k, (float)k, 1.0f);
    }
}
