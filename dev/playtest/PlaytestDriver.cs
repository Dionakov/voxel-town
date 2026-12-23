using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System;
using Godot;

namespace VoxelTown;

/// <summary>
/// Plays a scene from a plan: timed inputs, screenshots, frame times. Started by playtest.sh,
/// which also explains the plan format.
/// </summary>
public partial class PlaytestDriver : SceneTree
{
    public const string ReportPrefix = "PLAYTEST";
    public const int LoadingTimeoutUsec = 30_000_000;
    public const double PressMs = 50.0;
    public const double SamplePeriodMs = 1000.0;
    /// <summary>Leaves time for the last messages to reach the profiler listener.</summary>
    public const double QuitDelaySeconds = 0.3;
    public const double SlowFrameMs = 1000.0 / 60.0;

    /// <summary>One moment of the plan: what to do, and when.</summary>
    public class TimedStep
    {
        public double AtMs { get; set; }
        public Action Run { get; set; }

        public TimedStep(double stepAtMs, Action step)
        {
            AtMs = stepAtMs;
            Run = step;
        }
    }

    private Godot.Collections.Dictionary _plan;
    private string _outputDir;
    private readonly List<PlaytestDriver.TimedStep> _steps = [];
    private Node _scene;
    private readonly List<double> _frameTimesMs = [];
    private long _launchUsec;
    private long _startUsec = -1;
    private long _previousFrameUsec;
    private bool _isDone;

    public override void _Initialize()
    {
        string[] arguments = OS.GetCmdlineUserArgs();
        Variant parsedPlan = Json.ParseString(FileAccess.GetFileAsString(arguments[0]));
        if (parsedPlan.VariantType != Variant.Type.Dictionary)
        {
            Fail($"can't read the plan {arguments[0]}");
            return;
        }
        _plan = (Godot.Collections.Dictionary)parsedPlan;
        _outputDir = arguments[1];

        string scenePath = _plan.GetValueOrDefault("scene", "res://main.tscn");
        PackedScene packedScene = GD.Load<PackedScene>(scenePath);
        if (packedScene == null)
        {
            Fail($"can't load the scene {scenePath}");
            return;
        }
        if (!_plan.GetValueOrDefault("vsync", true))
        {
            DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        }
        if (!ReadSteps())
            return;
        _scene = packedScene.Instantiate();
        // Before the scene enters the tree: _Ready() reads its exports.
        Godot.Collections.Dictionary properties = _plan.GetValueOrDefault("properties", new Godot.Collections.Dictionary());
        foreach (string propertyName in properties.Keys)
        {
            _scene.Set(propertyName, properties[propertyName]);
        }
        _launchUsec = (long)Time.GetTicksUsec();
        Root.AddChild(_scene);
        CurrentScene = _scene;
    }

    public override bool _Process(double _delta)
    {
        if (_isDone)
            return false;
        long nowUsec = (long)Time.GetTicksUsec();
        if (_startUsec < 0)
        {
            if (IsLoading() && nowUsec - _launchUsec < LoadingTimeoutUsec)
                return false;
            _startUsec = nowUsec;
            _previousFrameUsec = nowUsec;
            TellListener("start");
            return false;
        }

        _frameTimesMs.Add((nowUsec - _previousFrameUsec) / 1000.0);
        _previousFrameUsec = nowUsec;
        double elapsedMs = (nowUsec - _startUsec) / 1000.0;
        while (_steps.Count > 0 && _steps[0].AtMs <= elapsedMs)
        {
            PlaytestDriver.TimedStep step = _steps.PopFront();
            step.Run();
        }
        if (elapsedMs >= (double)_plan.GetValueOrDefault("duration_ms", 5000.0))
        {
            _isDone = true;
            _ = Finish();
        }
        return false;
    }

    /// <summary>The plan's clock starts when the first area of the world is ready, if the scene has a world.</summary>
    private bool IsLoading()
    {
        World world = _scene.Get("World").Obj as World;
        return world != null && world.IsLoading;
    }

    private bool ReadSteps()
    {
        foreach (Godot.Collections.Dictionary input in _plan.GetValueOrDefault("inputs", new Godot.Collections.Array()))
        {
            double atMs = (double)input["at_ms"];
            double releaseMs = atMs + (double)input.GetValueOrDefault("hold_ms", PressMs);
            if (input.ContainsKey("action"))
            {
                if (!InputMap.HasAction((StringName)input["action"]))
                {
                    Fail($"unknown input action '{input["action"]}'");
                    return false;
                }
                _steps.Add(new TimedStep(atMs, () => SendAction((string)input["action"], true)));
                _steps.Add(new TimedStep(releaseMs, () => SendAction((string)input["action"], false)));
            }
            else if (input.ContainsKey("look"))
            {
                _steps.Add(new TimedStep(atMs, () => SendLook(new Vector2((float)input["look"].AsGodotArray()[0], (float)input["look"].AsGodotArray()[1]))));
            }
            else if (input.ContainsKey("click"))
            {
                Vector2 clickPosition = new Vector2((float)input["click"].AsGodotArray()[0], (float)input["click"].AsGodotArray()[1]);
                _steps.Add(new TimedStep(atMs, () => SendClick(clickPosition, true)));
                _steps.Add(new TimedStep(releaseMs, () => SendClick(clickPosition, false)));
            }
            else
            {
                Fail($"an input needs 'action', 'look' or 'click': {input}");
                return false;
            }
        }
        foreach (Godot.Collections.Dictionary screenshot in _plan.GetValueOrDefault("screenshots", new Godot.Collections.Array()))
        {
            _steps.Add(new TimedStep((double)screenshot["at_ms"], () => _ = SaveScreenshot((string)screenshot["name"])));
        }
        for (int sample = 0; sample * SamplePeriodMs < (double)_plan.GetValueOrDefault("duration_ms", 5000.0); sample++)
        {
            double sampleMs = sample * SamplePeriodMs;
            _steps.Add(new TimedStep(sampleMs, () => PrintCounters(sampleMs)));
        }
        _steps.Sort((a, b) => a.AtMs.CompareTo(b.AtMs));
        return true;
    }

    private void SendAction(string action, bool isPressed)
    {
        InputEventAction @event = new();
        @event.Action = action;
        @event.Pressed = isPressed;
        Input.ParseInputEvent(@event);
    }

    private void SendLook(Vector2 motion)
    {
        InputEventMouseMotion @event = new();
        @event.Relative = motion;
        @event.ScreenRelative = motion;
        Input.ParseInputEvent(@event);
    }

    private void SendClick(Vector2 clickPosition, bool isPressed)
    {
        InputEventMouseButton @event = new();
        @event.ButtonIndex = MouseButton.Left;
        @event.Position = clickPosition;
        @event.GlobalPosition = clickPosition;
        @event.Pressed = isPressed;
        Input.ParseInputEvent(@event);
    }

    private async Task SaveScreenshot(string screenshotName)
    {
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        string path = _outputDir.PathJoin(screenshotName + ".png");
        Error error = Root.GetTexture().GetImage().SavePng(path);
        if (error != Error.Ok)
        {
            GD.PushError($"Can't save {path}: {error}");
            return;
        }
        GD.Print($"{ReportPrefix} screenshot {path}");
    }

    private void PrintCounters(double atMs)
    {
        GD.Print($"{ReportPrefix} at {atMs / 1000.0:F0} s: {(int)Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame)} draw calls, {(int)Performance.GetMonitor(Performance.Monitor.RenderTotalPrimitivesInFrame)} triangles, {(int)Performance.GetMonitor(Performance.Monitor.ObjectNodeCount)} nodes, {Performance.GetMonitor(Performance.Monitor.MemoryStatic) / 1048576.0:F0} MB memory, {Performance.GetMonitor(Performance.Monitor.RenderVideoMemUsed) / 1048576.0:F0} MB video memory");
    }

    private async Task Finish()
    {
        TellListener("stop");
        PrintFrameTimes();
        await ToSignal(CreateTimer(QuitDelaySeconds), SceneTreeTimer.SignalName.Timeout);
        // Not quit(): Godot often aborts on quit while chunk jobs are pending ("recursive_mutex lock
        // failed"), which opens a macOS crash window after every run.
        OS.Kill(OS.GetProcessId());
    }

    private void PrintFrameTimes()
    {
        double[] sortedTimes = [.. _frameTimesMs.Order()];
        int frameCount = sortedTimes.Length;
        double totalMs = 0.0;
        int slowCount = 0;
        foreach (double frameTimeMs in sortedTimes)
        {
            totalMs += frameTimeMs;
            if (frameTimeMs > SlowFrameMs)
            {
                slowCount += 1;
            }
        }
        GD.Print($"{ReportPrefix} frames: {frameCount}, average {totalMs / frameCount:F2} ms ({1000.0 * frameCount / totalMs:F0} FPS), median {sortedTimes[Mathf.FloorToInt(frameCount * 0.5)]:F2}, 99% under {sortedTimes[Mathf.FloorToInt(frameCount * 0.99)]:F2}, worst {sortedTimes[frameCount - 1]:F2}, slower than 60 FPS: {slowCount}");
    }

    private void TellListener(string message)
    {
        if (EngineDebugger.IsActive())
        {
            EngineDebugger.SendMessage("playtest:" + message, []);
        }
    }

    private void Fail(string reason)
    {
        _isDone = true;
        GD.PrintErr($"{ReportPrefix} failed: {reason}");
        Quit(1);
    }
}
