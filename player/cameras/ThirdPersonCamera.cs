using Godot;

namespace VoxelTown;

/// <summary>
/// Scene layout: ThirdPersonCamera (this) > SpringArm3D > Camera3D
/// This node sits on the target and rotates; the SpringArm3D holds the camera
/// at a distance behind it and pulls it closer if something is in the way.
/// </summary>
[GlobalClass]
public partial class ThirdPersonCamera : Node3D
{
    [Export]
    public Node3D Target { get; set; } = null!;
    [Export]
    public double MouseSensitivity { get; set; } = 0.003; // radians turned per pixel of mouse movement
    [Export]
    public double LowestAngleDegrees { get; set; } = -70.0;
    [Export]
    public double HighestAngleDegrees { get; set; } = 15.0;
    [Export]
    public double FollowSmoothing { get; set; } = 12.0; // higher = camera sticks closer to the target

    private double HorizontalAngle { get; set; } // left/right turn (yaw), in radians
    private double VerticalAngle { get; set; } = Mathf.DegToRad(-20.0); // up/down tilt (pitch), in radians

    private SpringArm3D SpringArm { get; set; } = null!;

    public override void _Ready()
    {
        SpringArm = GetNode<SpringArm3D>("SpringArm3D");
        Input.MouseMode = Input.MouseModeEnum.Captured;
        // The spring arm must not "hit" the ball it is orbiting, or the camera
        // would snap right onto it.
        if (Target is CollisionObject3D)
        {
            SpringArm.AddExcludedObject(((CollisionObject3D)Target).GetRid());
        }
        GlobalPosition = Target.GlobalPosition;
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventMouseMotion mouseMotion && Input.MouseMode == Input.MouseModeEnum.Captured)
        {
            // screen_relative: real mouse movement, unaffected by window scaling
            Vector2 mouseMovement = mouseMotion.ScreenRelative;
            HorizontalAngle -= mouseMovement.X * MouseSensitivity;
            VerticalAngle -= mouseMovement.Y * MouseSensitivity;
            VerticalAngle = Mathf.Clamp(VerticalAngle, Mathf.DegToRad(LowestAngleDegrees), Mathf.DegToRad(HighestAngleDegrees));
        }
        else if (@event.IsActionPressed("ui_cancel"))
        {
            Input.MouseMode = Input.MouseModeEnum.Visible;
        }
        else if (@event is InputEventMouseButton && @event.IsPressed())
        {
            Input.MouseMode = Input.MouseModeEnum.Captured;
        }
    }

    public override void _Process(double delta)
    {
        // Move smoothly toward the target. The ball moves in physics steps, so
        // smoothing also hides small jitter. "1 - exp(...)" keeps the smoothing
        // the same at any frame rate.
        double followAmount = 1.0 - Mathf.Exp(-FollowSmoothing * delta);
        GlobalPosition = GlobalPosition.Lerp(Target.GetGlobalTransformInterpolated().Origin, (float)followAmount);
        // Only rotate from our own angles: the ball's own spin is ignored because
        // this node is not a child of the ball.
        Rotation = new Vector3((float)VerticalAngle, (float)HorizontalAngle, 0.0f);
    }
}
