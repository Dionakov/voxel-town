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
    public TimeOfDay Clock { get; set; } = null!;
    [Export]
    public WorldEnvironment Env { get; set; } = null!;
    [Export]
    public Gradient ZenithColors { get; set; } = null!;
    [Export]
    public Gradient HorizonColors { get; set; } = null!;

    public const double ZenithTintShare = 0.5;
    /// <summary>
    /// Each update makes the engine compute the light of the sky again, which costs about 1 ms. Counted in
    /// updates per day, so that a sped up clock still moves the shadows smoothly.
    /// </summary>
    public const double UpdatesPerDay = 5400.0; // Every half second, for a day of 45 minutes.

    /// <summary>The tint of the sky, set by the biome. Its alpha is the strength of the tint.</summary>
    public Color Tint { get; set; } = Colors.Transparent;

    private double _shownTime = double.NaN;
    private Color _shownTint;

    public override void _Process(double _delta)
    {
        // In the editor, the gradients can change too.
        if (!Engine.IsEditorHint() && !HasVisibleChange())
            return;
        RememberShown();
        UpdateSky();
    }

    internal void RememberShown()
    {
        _shownTime = Clock.DayProgress;
        _shownTint = Tint;
    }

    internal bool HasVisibleChange() =>
        double.IsNaN(_shownTime) || Mathf.Abs(Clock.DayProgress - _shownTime) >= 1.0 / UpdatesPerDay || !Tint.IsEqualApprox(_shownTint);

    private void UpdateSky()
    {
        SunAndMoon sunAndMoon = GetNode<SunAndMoon>("SunPivot/SunAndMoon");
        sunAndMoon.FollowClock();
        double timeOfDay = Clock.DayProgress;
        ShaderMaterial skyMaterial = (ShaderMaterial)Env.Environment.Sky.SkyMaterial;
        Color horizonColor = ApplyTint(HorizonColors.Sample((float)timeOfDay), Tint.A);

        skyMaterial.SetShaderParameter("zenith_color", ApplyTint(ZenithColors.Sample((float)timeOfDay), Tint.A * ZenithTintShare));
        skyMaterial.SetShaderParameter("horizon_color", horizonColor);
        skyMaterial.SetShaderParameter("ground_bottom_color", horizonColor.Darkened(0.5f));
        skyMaterial.SetShaderParameter("ground_horizon_color", horizonColor);

        skyMaterial.SetShaderParameter("sun_direction", sunAndMoon.GetSunDirection());
        skyMaterial.SetShaderParameter("moon_direction", sunAndMoon.GetMoonDirection());

        Basis sunBasis = new Basis(GetNode<Node3D>("SunPivot").GlobalBasis.X, (float)sunAndMoon.SunAngle);
        skyMaterial.SetShaderParameter("sky_rotation", sunBasis);
    }

    /// <summary>Mixes the tint into a color but keeps its brightness, so that nights stay dark.</summary>
    internal Color ApplyTint(Color color, double strength)
    {
        double brightness = Mathf.Max(color.R, Mathf.Max(color.G, color.B));
        return color.Lerp(new Color((float)(Tint.R * brightness), (float)(Tint.G * brightness), (float)(Tint.B * brightness)), (float)strength);
    }
}
