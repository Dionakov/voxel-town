using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>
/// Shows the name of the place that the player enters: a landmark the first time, or a
/// biome after a few seconds in it.
/// </summary>
[GlobalClass]
public partial class PlaceName : Label
{
    /// <summary>
    /// How long the player must stay in a biome before its name appears. Otherwise, names would
    /// flash while walking along a border.
    /// </summary>
    public const double StaySeconds = 2.0;
    public const double CheckSeconds = 0.5;
    public const double FadeSeconds = 0.6;
    public const double VisibleSeconds = 2.5;

    [Export]
    public World World { get; set; } = null!;
    [Export]
    public Player Player { get; set; } = null!;

    private string _shownBiome = "";
    private string _enteredBiome = "";
    private double _secondsInBiome;
    private double _secondsSinceCheck;
    private readonly HashSet<Vector3I> _foundLandmarks = [];
    private Tween? _fade;

    public override void _Ready()
    {
        Modulate = Modulate with { A = 0.0f };
    }

    public override void _Process(double delta)
    {
        _secondsSinceCheck += delta;
        if (World.IsLoading || _secondsSinceCheck < CheckSeconds)
            return;
        double elapsed = _secondsSinceCheck;
        _secondsSinceCheck = 0.0;
        Vector3I block = WorldCoords.WorldToBlock(Player.Position);
        LandmarkPlan? landmark = World.TerrainGenerator.FindLandmarkOrNull(block.X, block.Z);
        if (landmark != null && _foundLandmarks.Add(landmark.Origin))
        {
            ShowName(landmark.Landmark.Name);
            return;
        }
        string biome = World.GetBiome(block).Name;
        _secondsInBiome = biome == _enteredBiome ? _secondsInBiome + elapsed : 0.0;
        _enteredBiome = biome;
        bool isNameVisible = _fade != null && _fade.IsRunning();
        if (biome != _shownBiome && !isNameVisible && _secondsInBiome >= StaySeconds)
        {
            _shownBiome = biome;
            ShowName(biome);
        }
    }

    private void ShowName(string place)
    {
        Text = place;
        if (_fade != null)
        {
            _fade.Kill();
        }
        _fade = CreateTween();
        _fade.TweenProperty(this, "modulate:a", 1.0, FadeSeconds);
        _fade.TweenInterval(VisibleSeconds);
        _fade.TweenProperty(this, "modulate:a", 0.0, FadeSeconds);
    }
}
