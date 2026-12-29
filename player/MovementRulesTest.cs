using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
public class MovementRulesTest
{
    private const double Tick = 1.0 / 60.0;
    private static readonly MovementRules Rules = new()
    {
        Gravity = 30.0,
        JumpHeight = 1.25,
        WalkSpeed = 4.0,
        SprintSpeedRelative = 1.5,
        GroundAcceleration = 30.0,
        AirAcceleration = 15.0,
        FlightVerticalSpeed = 4.0,
        SwimSpeedRelative = 0.5,
        SwimRiseSpeed = 3.5,
        SwimClimbHeight = 2.0,
        SinkSpeed = 2.0,
        ClimbSpeed = 4.0,
    };
    private static readonly MovementState Standing = new() { IsOnFloor = true };
    private static readonly MovementInput NoInput = new();
    private static readonly MovementInput Forward = new() { Direction = Vector3.Forward };

    [TestCase]
    public void WalkingReachesWalkSpeedAndStaysThere()
    {
        AssertThat(HorizontalSpeedAfterOneSecond(Standing, Forward)).IsEqualApprox(Rules.WalkSpeed, 0.001);
    }

    [TestCase]
    public void SprintingIsFasterAndSwimmingIsSlower()
    {
        double sprint = HorizontalSpeedAfterOneSecond(Standing, Forward with { IsSprinting = true });
        double swim = HorizontalSpeedAfterOneSecond(new MovementState { IsSwimming = true }, Forward);
        AssertThat(sprint).IsEqualApprox(Rules.WalkSpeed * Rules.SprintSpeedRelative, 0.001);
        AssertThat(swim).IsEqualApprox(Rules.WalkSpeed * Rules.SwimSpeedRelative, 0.001);
    }

    [TestCase]
    public void TurningIsSlowerInTheAir()
    {
        double onGround = -Rules.GetNextVelocity(Standing, Forward, Tick).Z;
        double inTheAir = -Rules.GetNextVelocity(new MovementState(), Forward, Tick).Z;
        AssertThat(inTheAir).IsLess(onGround);
    }

    [TestCase]
    public void AJumpReachesItsHeight()
    {
        Vector3 velocity = Rules.Jump(Vector3.Zero);
        double height = 0.0;
        double highest = 0.0;
        const double shortTick = Tick / 100.0;
        while (velocity.Y > 0.0f)
        {
            height += velocity.Y * shortTick;
            highest = Mathf.Max(highest, height);
            velocity = Rules.GetNextVelocity(new MovementState { Velocity = velocity }, NoInput, shortTick);
        }
        AssertThat(highest).IsEqualApprox(Rules.JumpHeight, 0.01);
    }

    [TestCase]
    public void FlyingIgnoresGravity()
    {
        MovementState flying = new() { IsFlying = true };
        AssertThat((double)Rules.GetNextVelocity(flying, NoInput, Tick).Y).IsZero();
        AssertThat((double)Rules.GetNextVelocity(flying, NoInput with { FlyAxis = 1.0f }, Tick).Y).IsGreater(0.0);
    }

    [TestCase]
    public void ASwimmerSinksRisesAndClimbsOutAtABank()
    {
        MovementState swimming = new() { IsSwimming = true };
        MovementInput rise = NoInput with { IsRising = true };
        double rising = Rules.GetNextVelocity(swimming, rise, 1.0).Y;
        double climbing = Rules.GetNextVelocity(swimming with { IsOnWall = true }, rise, 1.0).Y;
        AssertThat((double)Rules.GetNextVelocity(swimming, NoInput, 1.0).Y).IsEqualApprox(-Rules.SinkSpeed, 0.001);
        AssertThat(rising).IsEqualApprox(Rules.SwimRiseSpeed, 0.001);
        AssertThat(climbing).IsGreater(rising);
    }

    [TestCase(Climbing.Inside, false, 0.0f, 0.0)]
    [TestCase(Climbing.Inside, true, 0.0f, 4.0)]
    [TestCase(Climbing.Inside, false, -1.0f, -4.0)]
    [TestCase(Climbing.OnTop, false, 0.0f, 0.0)]
    [TestCase(Climbing.OnTop, true, 0.0f, 0.0)]
    [TestCase(Climbing.OnTop, false, -1.0f, -4.0)]
    public void AClimberOnlyMovesWithAKeyAndStopsAtTheTop(Climbing climbing, bool isRising, float axis, double speed)
    {
        MovementState state = new() { Climbing = climbing, Velocity = 10.0f * Vector3.Down };
        AssertThat((double)Rules.GetNextVelocity(state, NoInput with { IsRising = isRising, FlyAxis = axis }, Tick).Y).IsEqualApprox(speed, 0.001);
    }

    private static double HorizontalSpeedAfterOneSecond(MovementState start, MovementInput input)
    {
        MovementState end = Enumerable.Range(0, 60).Aggregate(
            start, (state, _) => state with { Velocity = Rules.GetNextVelocity(state, input, Tick) });
        return new Vector2(end.Velocity.X, end.Velocity.Z).Length();
    }
}
