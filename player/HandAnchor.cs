using System;
using Godot;

namespace VoxelTown;

[GlobalClass]
public partial class HandAnchor : Node3D
{
    [Export]
    public Player Player { get; set; } = null!;
    [ExportGroup("Walk bob")]
    [Export]
    public double StrideLength { get; set; } = 2.0;
    [Export]
    public Vector2 Amplitude { get; set; } = new Vector2(0.012f, 0.018f);
    [Export]
    public double BlendSpeed { get; set; } = 10.0;
    [Export]
    public double MaxStrength { get; set; } = 1.5;
    [ExportGroup("FOV")]
    [Export]
    public double ReferenceFov { get; set; } = 75.0;
    [Export(PropertyHint.Range, "0.0,1.0")]
    public double FovCompensation { get; set; } = 1.0;

    private Transform3D _restTransform;
    private double _phase;
    private double _strength;
    private Camera3D _camera = null!;

    public override void _Ready()
    {
        _camera = GetParent<Camera3D>();
        _restTransform = Transform;
    }

    public override void _Process(double delta)
    {
        Vector3 bob = WalkBob(delta);
        Transform = new Transform3D(Basis.FromScale(FovScale()), Vector3.Zero) * _restTransform.Translated(bob);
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

    /// <summary>Spreading the hand out sideways as much as a wider FOV squeezes the view keeps it looking the same on screen.</summary>
    private Vector3 FovScale()
    {
        double widening = Mathf.Tan(Mathf.DegToRad(_camera.Fov) / 2.0f) / Mathf.Tan(Mathf.DegToRad(ReferenceFov) / 2.0);
        double k = Mathf.Lerp(1.0, widening, FovCompensation);
        return new Vector3((float)k, (float)k, 1.0f);
    }
}
