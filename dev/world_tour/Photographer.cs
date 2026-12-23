using System.Threading.Tasks;
using Godot;

namespace VoxelTown;

/// <summary>
/// Loads the game once per seed and saves pictures from chosen spots. Started by world_tour.sh photos.
/// Arguments: plan .json, output folder. Plan: {"load_radius": 10, "time_of_day": 0.4, "hud": false, "shots": [
/// {"name", "seed", "at": [x, z], "above_ground": 12, "yaw": degrees, "pitch": degrees}]}
/// "y" instead of "above_ground" gives an exact height, e.g. inside a cave.
/// </summary>
public partial class Photographer : SceneTree
{
    public const int FramesBeforePhoto = 6;
    public const int LoadingTimeoutUsec = (int)240_000_000;

    private Godot.Collections.Dictionary _plan = null!;
    private string _outputDir = null!;

    public override void _Initialize()
    {
        string[] arguments = OS.GetCmdlineUserArgs();
        _plan = (Godot.Collections.Dictionary)Json.ParseString(FileAccess.GetFileAsString(arguments[0]));
        _outputDir = arguments[1];
        _ = TakePhotos();
    }

    private async Task TakePhotos()
    {
        Main? game = null;
        foreach (Godot.Collections.Dictionary shot in _plan["shots"].AsGodotArray())
        {
            if (game == null || game.NewWorldSeed != (int)shot["seed"])
            {
                if (game != null)
                {
                    game.QueueFree();
                    await ToSignal(this, SignalName.ProcessFrame);
                }
                game = await StartGame((int)shot["seed"]);
            }
            await TakePhoto(game, shot);
        }
        // Not quit(): Godot often aborts on quit while chunk jobs are pending.
        OS.Kill(OS.GetProcessId());
    }

    private async Task<Main> StartGame(int worldSeed)
    {
        Main game = (GD.Load<PackedScene>("res://main.tscn")).Instantiate<Main>();
        game.NewWorldSeed = worldSeed;
        game.StartFresh = true;
        game.WorldName = "world_tour";
        // The pictures don't depend on what the player prefers.
        game.Settings = new SettingsStore("user://world_tour_settings.json");
        TimeOfDay timeOfDay = game.GetNode<TimeOfDay>("TimeOfDay");
        game.GetNode<World>("World").LoadRadius = _plan.GetValueOrDefault("load_radius", 10);
        timeOfDay.DayProgress = (double)_plan.GetValueOrDefault("time_of_day", 0.4);
        timeOfDay.IsFrozen = true;
        Root.AddChild(game);
        await ToSignal(this, SignalName.ProcessFrame);
        game.Player.IsFlyMode = true;
        game.GetNode<CanvasLayer>("HUD").Visible = _plan.GetValueOrDefault("hud", false);
        game.RightHand.Hide();
        return game;
    }

    private async Task TakePhoto(Main game, Godot.Collections.Dictionary shot)
    {
        Vector2I column = new Vector2I((int)shot["at"].AsGodotArray()[0], (int)shot["at"].AsGodotArray()[1]);
        double eyeY = shot.GetValueOrDefault("y", game.World.GetSpawnPosition(column).Y + (double)shot.GetValueOrDefault("above_ground", 2.0));
        double playerEyesY = game.GetNode<Node3D>("Player/PlayerEyes").Position.Y;
        game.Player.Respawn(new Vector3((float)(column.X + 0.5), (float)(eyeY - playerEyesY), (float)(column.Y + 0.5)));
        game.Player.SetPhysicsProcess(false);
        FirstPersonCamera camera = (FirstPersonCamera)game.GetNode("FirstPersonCamera");
        camera.HorizontalAngle = Mathf.DegToRad((double)shot.GetValueOrDefault("yaw", 0.0));
        camera.VerticalAngle = Mathf.DegToRad((double)shot.GetValueOrDefault("pitch", -10.0));
        await ToSignal(this, SignalName.ProcessFrame);
        game.World.SetFocusChunk(WorldCoords.WorldToChunk(game.Player.Position));

        // Chunks load much faster when nothing is drawn meanwhile.
        Root.Disable3D = true;
        long startUsec = (long)Time.GetTicksUsec();
        while ((long)Time.GetTicksUsec() - startUsec < LoadingTimeoutUsec)
        {
            await ToSignal(this, SignalName.ProcessFrame);
            if (game.World.GetQueueStats().IsIdle && !game.World.IsLoading)
                break;
        }
        Root.Disable3D = false;
        for (int frame = 0; frame < FramesBeforePhoto; frame++)
        {
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        }
        string path = _outputDir.PathJoin($"{shot["name"]}.png");
        Root.GetTexture().GetImage().SavePng(path);
        GD.Print($"PHOTO {path}, eye at y {eyeY:F0}, {game.World.GetBiome(new Vector3I(column.X, 0, column.Y)).Name}");
    }
}
