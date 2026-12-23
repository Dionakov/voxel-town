using Godot;

namespace VoxelTown;

/// <summary>
/// Drives the procedural sky's colors from the clock. Sampled by time (not elevation)
/// so twilight colors can show while the sun is still below the horizon.
/// </summary>
[Tool]
[GlobalClass]
public partial class DaySky : Node
{
    [Export]
    public TimeOfDay Clock { get; set; }
    [Export]
    public WorldEnvironment Env { get; set; }
    [Export]
    public Gradient ZenithColors { get; set; }
    [Export]
    public Gradient HorizonColors { get; set; }

    public const double ZenithTintShare = 0.5;

    /// <summary>Set by the biome. The alpha says how much of it to mix in.</summary>
    public Color Tint { get; set; } = Colors.Transparent;

    public override void _Process(double _delta)
    {
        double timeOfDay = Clock.DayProgress;
        ShaderMaterial skyMaterial = Env.Environment.Sky.SkyMaterial as ShaderMaterial;
        Color horizonColor = ApplyTint(HorizonColors.Sample((float)timeOfDay), Tint.A);

        skyMaterial.SetShaderParameter("zenith_color", ApplyTint(ZenithColors.Sample((float)timeOfDay), Tint.A * ZenithTintShare));
        skyMaterial.SetShaderParameter("horizon_color", horizonColor);
        skyMaterial.SetShaderParameter("ground_bottom_color", horizonColor.Darkened(0.5f));
        skyMaterial.SetShaderParameter("ground_horizon_color", horizonColor);

        Vector3 sunDirection = GetNode<SunAndMoon>("SunPivot/SunAndMoon").GetSunDirection();
        skyMaterial.SetShaderParameter("sun_direction", sunDirection);
        skyMaterial.SetShaderParameter("moon_direction", GetNode<SunAndMoon>("SunPivot/SunAndMoon").GetMoonDirection());

        Basis sunBasis = new Basis(GetNode<Node3D>("SunPivot").GlobalBasis.X, (float)GetNode<SunAndMoon>("SunPivot/SunAndMoon").SunAngle);
        skyMaterial.SetShaderParameter("sky_rotation", sunBasis);
    }

    /// <summary>As bright as the color was, so that nights stay dark.</summary>
    internal Color ApplyTint(Color color, double strength)
    {
        double brightness = Mathf.Max(color.R, Mathf.Max(color.G, color.B));
        return color.Lerp(new Color((float)(Tint.R * brightness), (float)(Tint.G * brightness), (float)(Tint.B * brightness)), (float)strength);
    }
}
