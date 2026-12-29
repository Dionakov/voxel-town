using Godot;

namespace VoxelTown;

/// <summary>The movement that the player asks for with the keys. Direction: horizontal, at most 1 long. FlyAxis: -1 (down) to 1 (up).</summary>
public readonly record struct MovementInput(Vector3 Direction, bool IsSprinting, bool IsRising, float FlyAxis);

public readonly record struct MovementState(Vector3 Velocity, bool IsOnFloor, bool IsOnWall, bool IsFlying, bool IsSwimming, Climbing Climbing);

/// <summary>Whether the player is in something that they can climb.</summary>
public enum Climbing
{
    No,
    Inside,
    // On top of it, where they can only go down.
    OnTop,
}

/// <summary>How the player's velocity changes from one tick to the next. Speeds are in blocks per second.</summary>
public record MovementRules
{
    public required double Gravity { get; init; }
    public required double JumpHeight { get; init; }
    public required double WalkSpeed { get; init; }
    public required double SprintSpeedRelative { get; init; }
    public required double GroundAcceleration { get; init; }
    public required double AirAcceleration { get; init; }
    public required double FlightVerticalSpeed { get; init; }
    public required double SwimSpeedRelative { get; init; }
    public required double SwimRiseSpeed { get; init; }
    public required double SwimClimbHeight { get; init; }
    public required double SinkSpeed { get; init; }
    public required double ClimbSpeed { get; init; }

    public Vector3 GetNextVelocity(MovementState state, MovementInput input, double delta)
    {
        Vector3 target = input.Direction * (float)GetHorizontalSpeed(state, input);
        double step = (state.IsOnFloor || state.IsFlying || state.Climbing != Climbing.No ? GroundAcceleration : AirAcceleration) * delta;
        return new Vector3(
            (float)Mathf.MoveToward(state.Velocity.X, target.X, step),
            (float)GetVerticalVelocity(state, input, delta),
            (float)Mathf.MoveToward(state.Velocity.Z, target.Z, step));
    }

    public Vector3 Jump(Vector3 velocity) => velocity with { Y = (float)GetJumpVelocity(JumpHeight) };

    private double GetHorizontalSpeed(MovementState state, MovementInput input)
    {
        double speed = WalkSpeed * (input.IsSprinting ? SprintSpeedRelative : 1.0);
        return state.IsSwimming && !state.IsFlying ? speed * SwimSpeedRelative : speed;
    }

    private double GetVerticalVelocity(MovementState state, MovementInput input, double delta)
    {
        double current = state.Velocity.Y;
        if (state.IsFlying)
            return Mathf.MoveToward(current, input.FlyAxis * FlightVerticalSpeed, GroundAcceleration * delta);
        // Without a key, the climber stays at the same height, to build from there.
        if (state.Climbing != Climbing.No)
            return (input.IsRising && state.Climbing == Climbing.Inside ? 1.0f : Mathf.Min(input.FlyAxis, 0.0f)) * ClimbSpeed;
        if (!state.IsSwimming)
            return current - Gravity * delta;
        // A swimmer who pushes against a bank jumps out of the water.
        if (input.IsRising && state.IsOnWall)
            return GetJumpVelocity(SwimClimbHeight);
        return Mathf.MoveToward(current, input.IsRising ? SwimRiseSpeed : -SinkSpeed, 2.0 * Gravity * delta);
    }

    /// <summary>The upward speed needed to jump exactly that high.</summary>
    private double GetJumpVelocity(double height) => Mathf.Sqrt(2 * Gravity * height);
}
