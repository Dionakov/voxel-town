using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;

namespace VoxelTown;

[GlobalClass]
public partial class Main : Node3D
{
    [Export]
    public World World { get; set; }
    [Export]
    public Player Player { get; set; }
    [Export]
    public RightHand RightHand { get; set; }
    [Export]
    public Vector2I SpawnColumn { get; set; } = Vector2I.Zero;
    [Export]
    public ItemDefinition[] StartingItems { get; set; } = [];
    [Export]
    public int RespawnBelowChunkY { get; set; } = -20;
    [Export]
    public WorldEnvironment WorldEnvironment { get; set; }

    [ExportGroup("Save")]
    [Export]
    public string WorldName { get; set; } = "default"; // Folder in user://worlds/.
    /// <summary>Don't load the save: a new world, which the next save overwrites.</summary>
    [Export]
    public bool StartFresh { get; set; }
    /// <summary>Seed of a new world. 0 = random. (3293283 is the seed of the debug screenshot spots.)</summary>
    [Export]
    public int NewWorldSeed { get; set; }
    /// <summary>Autosave period. Only saves if something changed.</summary>
    [Export]
    public double AutosaveIntervalSeconds { get; set; } = 180.0;

    private Vector3I _spawnPosition;
    private GameSaver _saver;

    private TimeOfDay _timeOfDay;
    private FirstPersonCamera _firstPersonCamera;

    public override async void _Ready()
    {
        _timeOfDay = GetNode<TimeOfDay>("TimeOfDay");
        _firstPersonCamera = GetNode<FirstPersonCamera>("FirstPersonCamera");
        ItemCatalog items = ItemCatalog.Load();
        Villagers villagers = GetNode<Villagers>("Villagers");
        villagers.Setup(new WalkGrid(World.IsSolid, World.IsWater), World.IsLoaded);
        GetNode<BlockInteractor>("Player/BlockInteractor").Setup(items, villagers);
        // Children are ready before their parent: everything exists, nothing has started.
        WireTargetChanged();
        UpdateFog();
        WorldContent content = WorldContent.Load();
        LoadOrCreateWorld(content, items, villagers);
        GetNode<BiomeAir>("BiomeAir").PlayAllWhileLoading(content.Biomes.All);
        World.AreaReady += OnFirstAreaReady;
        // The camera's transform is only updated in its _Process: build the direction from the angle.
        World.SetFocusDirection(Vector3.Forward.Rotated(Vector3.Up, (float)_firstPersonCamera.HorizontalAngle));
        World.Start(WorldCoords.WorldToBlock(Player.Position));

        // Save on quit: we handle the close request ourselves.
        GetTree().AutoAcceptQuit = false;
        Timer autosaveTimer = new();
        autosaveTimer.WaitTime = AutosaveIntervalSeconds;
        autosaveTimer.Timeout += _saver.SaveIfChanged;
        AddChild(autosaveTimer);
        autosaveTimer.Start();
        _ = BakeItemIcons(items);
    }

    private void WireTargetChanged()
    {
        BlockInteractor blockInteractor = GetNode<BlockInteractor>("Player/BlockInteractor");
        blockInteractor.TargetChanged += GetNode<DebugUi>("DebugUi").OnBlockInteractorTargetChanged;
        blockInteractor.TargetChanged += GetNode<TargetBlockOutline>("TargetBlockOutline").OnBlockInteractorTargetChanged;
        blockInteractor.TargetChanged += GetNode<BreakCrack>("BreakCrack").OnBlockInteractorTargetChanged;
    }

    private async Task BakeItemIcons(ItemCatalog items)
    {
        await IconBaker.BakeBlockIcons(this, items);
        GetNode<Hotbar>("HUD/Hotbar").Redraw();
        GetNode<BagScreen>("HUD/BagScreen").Redraw();
    }

    public override void _Notification(int what)
    {
        if (what == Node.NotificationWMCloseRequest)
        {
            _saver.Save();
            GetTree().Quit();
        }
    }

    /// <summary>
    /// Order matters: the seed before the generator, the edits before the first chunk job, the
    /// player before the first scan (world.start(), in _Ready()).
    /// </summary>
    private void LoadOrCreateWorld(WorldContent content, ItemCatalog items, Villagers villagers)
    {
        WorldSave save = new(WorldName);
        bool hasSave = !StartFresh && save.Exists();
        WorldSave.State state = hasSave ? save.Read() : null;
        if (hasSave && state == null)
        {
            GD.PushError($"Couldn't load world '{WorldName}': playing a new world, saving disabled so the save isn't overwritten");
        }

        Player.Inventory = new Inventory(items);
        Player.Inventory.SelectedSlotChanged += RightHand.OnInventorySelectedSlotChanged;
        GetNode<Hotbar>("HUD/Hotbar").Bind(Player.Inventory);
        GetNode<BagScreen>("HUD/BagScreen").Bind(Player.Inventory);
        RightHand.OnInventorySelectedSlotChanged(0, 0);
        Dictionary<string, ISavedPart> savedParts = new()
        {
            ["player"] = Player,
            ["camera"] = _firstPersonCamera,
            ["time"] = _timeOfDay,
            ["inventory"] = Player.Inventory,
            ["villagers"] = villagers,
        };
        _saver = new GameSaver(save, World, Player, villagers, savedParts) { IsEnabled = !hasSave || state != null };
        if (state == null)
        {
            World.Setup(NewWorldSeed != 0 ? NewWorldSeed : (int)GD.Randi(), [], content);
            _spawnPosition = World.GetSpawnPosition(SpawnColumn);
            Player.Respawn(_spawnPosition);
            GD.Print($"New world '{WorldName}', seed {World.TerrainSeed}");
            foreach (ItemDefinition startingItem in StartingItems)
            {
                Player.Inventory.Add(startingItem, startingItem.MaxStack);
            }
            return;
        }

        World.Setup(state.TerrainSeed, state.Edits, content);
        _spawnPosition = World.GetSpawnPosition(SpawnColumn);
        _saver.Restore(state);
        GD.Print($"Loaded world '{WorldName}', seed {state.TerrainSeed}, {state.Edits.Count} edited chunks");
    }

    /// <summary>Standing inside a solid block means an edit didn't come back: say so, and lift the player.</summary>
    private void OnFirstAreaReady(World _world)
    {
        Vector3I feet = WorldCoords.WorldToBlock(Player.Position);
        if (!World.IsSolid(feet) && !World.IsSolid(feet + Vector3I.Up))
            return;
        GD.PushWarning($"Player loaded inside a solid block at {feet}: an edit didn't come back?");
        while (World.IsSolid(feet) || World.IsSolid(feet + Vector3I.Up))
        {
            feet += Vector3I.Up;
        }
        Player.Respawn(new Vector3(Player.Position.X, feet.Y, Player.Position.Z));
    }

    public override void _Process(double _delta)
    {
        Camera3D camera = GetViewport().GetCamera3D();
        if (camera != null)
        {
            World.SetFocusDirection(-camera.GlobalBasis.Z);
        }
    }

    private void OnPlayerChunkPositionChanged(Vector3I _old, Vector3I @new)
    {
        if (@new.Y < RespawnBelowChunkY)
        {
            Player.Respawn(_spawnPosition);
            // respawn() doesn't emit ChunkPositionChanged: give the world the new chunk ourselves.
            @new = WorldCoords.WorldToChunk(Player.Position);
        }
        World.SetFocusChunk(@new);
    }

    /// <summary>
    /// Chunks popping in at the horizon become mist: the fog ends a little before the view distance.
    /// The camera's far plane sits at the view distance too: aerial perspective samples the sky's
    /// radiance cubemap sharpest at Camera3D.far, so distant fogged chunks match the sky behind them.
    /// </summary>
    private void UpdateFog()
    {
        if (WorldEnvironment == null)
            return;
        double viewDistance = (World.LoadRadius + 1) * ChunkData.ChunkSize;
        Godot.Environment environment = WorldEnvironment.Environment;
        environment.FogDepthEnd = (float)(viewDistance * 0.95);
        environment.FogDepthBegin = environment.FogDepthEnd * 0.8f;
        if (Player != null && Player.Camera != null)
        {
            Player.Camera.Far = (float)viewDistance;
        }
    }

    public override void _Input(InputEvent @event)
    {
        if (@event.IsActionPressed("debug_quicksave"))
        {
            _saver.Save();
        }
    }
}
