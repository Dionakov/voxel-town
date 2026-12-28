using System;
using System.Collections.Generic;
using Godot;

namespace VoxelTown;

[GlobalClass]
public partial class DebugUi : CanvasLayer
{
    private const float Margin = 12.0f;

    private int _day = 1;
    private string _time = "";
    private int _sunElevation;
    private int _fps = -1;
    private string _worstFrameTime = "?";
    private string _chunkJobs = "?";
    private string _averageJobDuration = "";
    private string _selectedItem = "Empty";
    private string _playerWorldPosition = "";
    private Vector3I _playerChunkPosition = Vector3I.Zero;
    private Vector3I _playerLocalPosition = Vector3I.Zero;
    private string _playerBiome = "Unknown";
    private string _playerTarget = "None";

    [Export]
    public Player? Player { get; set; }
    /// <summary>Null in the labs, which show chunks without a world.</summary>
    [Export]
    public World? World { get; set; }
    [Export]
    public TimeOfDay? TimeOfDay { get; set; }
    [Export]
    public SunAndMoon? SunAndMoon { get; set; }
    /// <summary>A panel in the same corner. The text starts below it while it is visible.</summary>
    public Control? PanelAbove { get; set; }

    /// <summary>The longest frame in the current window of 1 second, and how much of the window has passed.</summary>
    private double _worstFrameSecondsInWindow;
    private double _windowElapsedSeconds;

    public override void _Ready()
    {
        World?.JobStats += OnWorldJobStats;
        UpdateText();
    }

    public override void _Process(double delta)
    {
        TrackWorstFrame(delta);
        if (!Visible)
            return;
        _fps = Rounding.RoundToInt(Engine.GetFramesPerSecond());
        if (TimeOfDay != null)
        {
            _time = TimeOfDay.GetFormattedTime();
        }
        if (SunAndMoon != null)
        {
            _sunElevation = Rounding.RoundToInt(Mathf.RadToDeg(Mathf.Asin(SunAndMoon.GetSunElevation())));
        }
        if (World != null)
        {
            World.QueueStats queueStats = World.GetQueueStats();
            _chunkJobs = $"{queueStats.Pending} pending, {queueStats.Running} running, {queueStats.WaitingToApply} to apply";
        }
        _selectedItem = DescribeSelectedItem();
        UpdateText();
        MoveBelowPanel();
    }

    private void MoveBelowPanel()
    {
        Label label = GetNode<Label>("Label");
        label.Position = label.Position with { Y = PanelAbove is { Visible: true } panel ? panel.GetRect().End.Y + Margin : Margin };
    }

    /// <summary>Shows the slowest frame, because the FPS is an average and hides a single slow frame.</summary>
    private void TrackWorstFrame(double delta)
    {
        _worstFrameSecondsInWindow = Mathf.Max(_worstFrameSecondsInWindow, delta);
        _windowElapsedSeconds += delta;
        if (_windowElapsedSeconds >= 1.0)
        {
            _worstFrameTime = $"{_worstFrameSecondsInWindow * 1000.0:F1}";
            _worstFrameSecondsInWindow = 0.0;
            _windowElapsedSeconds = 0.0;
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (Player != null)
        {
            Vector3 worldPos = Player.GlobalPosition;
            _playerWorldPosition = $"({worldPos.X:F2}, {worldPos.Y:F2}, {worldPos.Z:F2})";
            _playerLocalPosition = WorldCoords.WorldToLocal(worldPos);
            _playerChunkPosition = WorldCoords.WorldToChunk(worldPos);
        }
    }

    private void UpdateText()
    {
        GetNode<Label>("Label").Text = $"""
            Day {_day}, {_time} (Sun {_sunElevation}°)
            	FPS: {_fps}
            	Worst frame (last 1 s): {_worstFrameTime}ms
            	Chunk jobs: {_chunkJobs}
            	Job stats (avg duration, measured rate):
            {_averageJobDuration}
            	Selected item: {_selectedItem}
            	World pos: {_playerWorldPosition}
            	Chunk pos: {_playerChunkPosition}
            	Local pos: {_playerLocalPosition}
            	Biome: {_playerBiome}
            	Target: {_playerTarget}
            """;
    }

    public override void _Input(InputEvent @event)
    {
        if (@event.IsActionPressed("toggle_debug"))
        {
            Visible = !Visible;
        }
        else if (@event.IsActionPressed("debug_print_chunks") && World != null)
        {
            PrintChunkCounts(World);
        }
    }

    /// <summary>Looks at every chunk entry, so it only runs when the player presses C.</summary>
    private static void PrintChunkCounts(World world)
    {
        World.ChunkCounts counts = world.CountChunks();
        GD.Print($"Chunk entries: {counts.Entries} (with data: {counts.WithData}, with a node: {counts.WithNode}), per state: {string.Join(", ", counts.CountByState)}");
        GD.Print($"Jobs: {world.GetQueueStats()}");
    }

    private string DescribeSelectedItem()
    {
        ItemStack? selectedStack = Player?.Inventory.GetSelected();
        if (selectedStack == null)
            return "Empty";
        return $"{selectedStack.Item.DisplayName} x{selectedStack.Count}";
    }

    public void OnBlockInteractorTargetChanged(VoxelRaycast.Hit? target)
    {
        if (target is not VoxelRaycast.Hit hit || World == null)
        {
            _playerTarget = "None";
            return;
        }
        _playerTarget = $"{BlockRegistry.GetType(World.GetBlock(hit.Position)).Name} at {hit.Position}, normal {hit.Normal}, distance {hit.Distance:F2}";
    }

    private void OnWorldJobStats(IReadOnlyDictionary<ChunkJobType, double> averageDurationUsPerType, IReadOnlyDictionary<ChunkJobType, double> completedPerSecondPerType)
    {
        _averageJobDuration = "";
        foreach (ChunkJobType type in Enum.GetValues<ChunkJobType>())
        {
            if (averageDurationUsPerType.TryGetValue(type, out double averageUs))
            {
                _averageJobDuration += $"\t  {type}: {averageUs / 1000.0:F2}ms, {completedPerSecondPerType[type]:F0}/s\n";
            }
        }
    }

    private void OnPlayerBiomeChanged(BiomeDefinition _, BiomeDefinition @new)
    {
        _playerBiome = @new.Name;
    }

    private void OnDayChanged(int _, int @new)
    {
        _day = @new;
    }
}
