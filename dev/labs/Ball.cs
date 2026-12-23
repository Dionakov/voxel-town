using Godot;

namespace VoxelTown;

public partial class Ball : RigidBody3D
{
    [Export]
    public double Radius { get; set; } = 0.3;

    [ExportGroup("Controls")]
    [Export]
    public double JumpSpeed { get; set; } = 5.0; // upward speed given by a jump, in m/s
    [Export]
    public double Speed { get; set; } = 3.0;

    public override void _PhysicsProcess(double _delta)
    {
        // The Water node owns the wave clock and the CPU copy of the wave math.
        ApplyPlayerInput();
    }

    private void ApplyPlayerInput()
    {
        // x: left/right, y: forward/back (forward is negative, like screen coordinates)
        Vector2 inputDirection = Input.GetVector("move_left", "move_right", "move_forward", "move_back");

        // Move relative to where the camera looks, ignoring its up/down tilt,
        // so "forward" is always "away from the camera" along the water.
        Camera3D camera = GetViewport().GetCamera3D();
        Vector3 cameraForward = -camera.GlobalBasis.Z;
        cameraForward.Y = 0.0f;
        cameraForward = cameraForward.Normalized();
        Vector3 cameraRight = camera.GlobalBasis.X;
        cameraRight.Y = 0.0f;
        cameraRight = cameraRight.Normalized();
        Vector3 moveDirection = cameraRight * inputDirection.X - cameraForward * inputDirection.Y;

        ApplyCentralForce(moveDirection * (float)Speed * Mass);

        if (Input.IsActionJustPressed("jump"))
        {
            // Set the upward speed directly (impulse = mass x change in speed),
            // so a jump is the same height whether the ball was bobbing up or down.
            double speedChange = JumpSpeed - LinearVelocity.Y;
            ApplyCentralImpulse(Vector3.Up * (float)speedChange * Mass);
        }
    }
}
