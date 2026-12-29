using Godot;

namespace VoxelTown;

/// <summary>
/// The light of the sun by day and of the moon by night. Its sky mode is "Light Only": otherwise, the engine
/// computes the light of the sky again each time it turns.
/// </summary>
[Tool]
[GlobalClass]
public partial class SunAndMoon : DirectionalLight3D
{
    private static readonly double DayStartLightAngle = Mathf.DegToRad(0.0);
    private static readonly double DayEndLightAngle = Mathf.DegToRad(-180.0);

    [Export]
    public TimeOfDay TimeOfDay { get; set; } = null!;

    [Export]
    public Curve AngleCurve { get; set; } = null!;
    // The curves and gradients below are sampled by the elevation of the sun or moon.
    [Export]
    public Curve SunEnergy { get; set; } = null!;
    [Export]
    public Gradient SunColor { get; set; } = null!;
    [Export]
    public Curve MoonEnergy { get; set; } = null!;
    [Export]
    public Gradient MoonColor { get; set; } = null!;

    private bool IsDaytime { get; set; }
    public double SunAngle { get; private set; }

    /// <summary>Turns the light to match the time.</summary>
    public void FollowClock()
    {
        double time = TimeOfDay.DayProgress;
        SunAngle = Mathf.DegToRad(AngleCurve.Sample((float)time));

        IsDaytime = SunAngle == Mathf.Clamp(SunAngle, DayEndLightAngle, DayStartLightAngle);

        if (IsDaytime)
        {
            Rotation = Rotation with { X = (float)SunAngle };
            double elevation = GetSunElevation();
            LightEnergy = SunEnergy.Sample((float)elevation);
            LightColor = SunColor.Sample((float)elevation);
        }
        else
        {
            Rotation = Rotation with { X = (float)(SunAngle + DayEndLightAngle) };
            double elevation = GetMoonElevation();
            LightEnergy = MoonEnergy.Sample((float)elevation);
            LightColor = MoonColor.Sample((float)elevation);
        }
    }

    /// <summary>Unit vector from the ground toward the body the light follows (sun by day, moon by night).</summary>
    private Vector3 GetDirectionToLight() => GlobalBasis.Z;

    public Vector3 GetSunDirection() => IsDaytime ? GetDirectionToLight() : -GetDirectionToLight();

    /// <summary>Unit vector toward the moon, day or night (always opposite the sun).</summary>
    private Vector3 GetMoonDirection() => -GetSunDirection();

    /// <summary>Sine of the sun's elevation: 1 at the zenith, 0 on the horizon, negative below it.</summary>
    public double GetSunElevation() => GetSunDirection().Y;

    /// <summary>Sine of the moon's elevation: 1 at the zenith, 0 on the horizon, negative below it.</summary>
    private double GetMoonElevation() => GetMoonDirection().Y;
}
