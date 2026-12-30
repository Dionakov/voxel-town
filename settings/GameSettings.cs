namespace VoxelTown;

/// <summary>The player's settings, which are the same in every world.</summary>
public sealed record GameSettings
{
    public static readonly NumberRange MouseSpeedRange = new(0.2, 3.0, 0.1);
    public static readonly NumberRange FieldOfViewRange = new(60.0, 100.0, 5.0);
    public static readonly NumberRange ViewDistanceRange = new(8.0, 40.0, 4.0);
    public static readonly NumberRange InterfaceScaleRange = new(0.6, 1.2, 0.1);
    public static readonly NumberRange SoundVolumeRange = new(0.0, 1.0, 0.1);

    /// <summary>1 is the normal speed, 2 is twice as fast.</summary>
    public double MouseSpeed { get; init; } = 1.0;
    /// <summary>The vertical field of view, in degrees.</summary>
    public double FieldOfView { get; init; } = 75.0;
    /// <summary>How far the world is drawn, in chunks. Null to use the value set in the scene.</summary>
    public int? ViewDistance { get; init; }
    public double InterfaceScale { get; init; } = 1.0;
    /// <summary>0 is silent, 1 is the loudest.</summary>
    public double SoundVolume { get; init; } = 0.8;
    public bool IsFullscreen { get; init; }
    /// <summary>
    /// Whether the game waits for the screen between two frames, so that it never draws more
    /// frames than the screen can show.
    /// </summary>
    public bool IsVsyncOn { get; init; } = true;

    public Godot.Collections.Dictionary Export()
    {
        Godot.Collections.Dictionary data = new()
        {
            ["mouse_speed"] = MouseSpeed,
            ["field_of_view"] = FieldOfView,
            ["interface_scale"] = InterfaceScale,
            ["sound_volume"] = SoundVolume,
            ["is_fullscreen"] = IsFullscreen,
            ["is_vsync_on"] = IsVsyncOn,
        };
        if (ViewDistance is int viewDistance)
        {
            data["view_distance"] = viewDistance;
        }
        return data;
    }

    /// <summary>
    /// A setting that is missing or can't be read gets its default. A number outside its range
    /// gets the nearest allowed value.
    /// </summary>
    public static GameSettings Import(Godot.Collections.Dictionary data)
    {
        GameSettings defaults = new();
        return new GameSettings
        {
            MouseSpeed = MouseSpeedRange.Clamp(data.GetValueOrDefault("mouse_speed", defaults.MouseSpeed)),
            FieldOfView = FieldOfViewRange.Clamp(data.GetValueOrDefault("field_of_view", defaults.FieldOfView)),
            ViewDistance = data.ContainsKey("view_distance") ? (int)ViewDistanceRange.Clamp(data.GetValueOrDefault("view_distance", 0.0)) : null,
            InterfaceScale = InterfaceScaleRange.Clamp(data.GetValueOrDefault("interface_scale", defaults.InterfaceScale)),
            SoundVolume = SoundVolumeRange.Clamp(data.GetValueOrDefault("sound_volume", defaults.SoundVolume)),
            IsFullscreen = data.GetValueOrDefault("is_fullscreen", defaults.IsFullscreen),
            IsVsyncOn = data.GetValueOrDefault("is_vsync_on", defaults.IsVsyncOn),
        };
    }
}
