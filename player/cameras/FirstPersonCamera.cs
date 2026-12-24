using Godot;

namespace VoxelTown;

[GlobalClass]
public partial class FirstPersonCamera : Node3D
{
    [Export]
    public Node3D Target { get; set; } = null!;
    [Export]
    public double MouseSensitivity { get; set; } = 0.003; // radians turned per pixel of mouse movement
    /// <summary>A multiplier for MouseSensitivity, from the player's settings. 1 is the normal speed.</summary>
    public double MouseSpeed { get; set; } = 1.0;
    [Export]
    public double LowestAngleDegrees { get; set; } = -89.0;
    [Export]
    public double HighestAngleDegrees { get; set; } = 89.0;
    [Export]
    public double Fov { get; set; } = 75;
    [Export]
    public double SprintFov { get; set; } = 85;
    [Export]
    public double FovTransitionSpeed { get; set; } = 80;

    public double HorizontalAngle { get; set; } // left/right turn (yaw), in radians
    public double VerticalAngle { get; set; } // up/down tilt (pitch), in radians

    private double _targetFov;

    public override void _Ready()
    {
        _targetFov = Fov;
        Input.MouseMode = Input.MouseModeEnum.Captured;
        GetNode<Camera3D>("Camera3D").Fov = (float)_targetFov;
        GlobalPosition = Target.GlobalPosition;
    }

    /// <summary>Changes the normal field of view. Running still widens the view by the same amount.</summary>
    public void ChangeFov(double fov)
    {
        SprintFov += fov - Fov;
        Fov = fov;
        _targetFov = fov;
    }

    public CameraState GetState() => new(HorizontalAngle, VerticalAngle);

    public void Restore(CameraState state)
    {
        HorizontalAngle = state.HorizontalAngle;
        VerticalAngle = state.VerticalAngle;
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventMouseMotion mouseMotion && Input.MouseMode == Input.MouseModeEnum.Captured)
        {
            // screen_relative: real mouse movement, unaffected by window scaling
            Vector2 mouseMovement = mouseMotion.ScreenRelative;
            HorizontalAngle -= mouseMovement.X * MouseSensitivity * MouseSpeed;
            VerticalAngle -= mouseMovement.Y * MouseSensitivity * MouseSpeed;
            VerticalAngle = Mathf.Clamp(VerticalAngle, Mathf.DegToRad(LowestAngleDegrees), Mathf.DegToRad(HighestAngleDegrees));
        }
        else if (@event.IsActionPressed("ui_cancel"))
        {
            Input.MouseMode = Input.MouseModeEnum.Visible;
        }
        else if (@event is InputEventMouseButton && @event.IsPressed() && Input.MouseMode == Input.MouseModeEnum.Visible)
        {
            // Clicks on UI (the open bag) never get here: the GUI takes them first.
            Input.MouseMode = Input.MouseModeEnum.Captured;
            // This click only grabs the mouse: don't let the player see it as a break or place
            Input.ActionRelease("break_block");
            Input.ActionRelease("place_block");
        }
    }

    public override void _Process(double delta)
    {
        GlobalPosition = Target.GetGlobalTransformInterpolated().Origin;
        Rotation = new Vector3((float)VerticalAngle, (float)HorizontalAngle, 0.0f);
        GetNode<Camera3D>("Camera3D").Fov = (float)Mathf.MoveToward(GetNode<Camera3D>("Camera3D").Fov, _targetFov, FovTransitionSpeed * delta);
    }

    private void OnPlayerSprintStart()
    {
        _targetFov = SprintFov;
    }

    private void OnPlayerSprintEnd()
    {
        _targetFov = Fov;
    }
}
