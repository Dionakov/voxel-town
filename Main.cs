using System.Collections.Generic;
using System.Threading.Tasks;
using System;
using Godot;

namespace VoxelTown;

[GlobalClass]
public partial class Main : Node3D
{
    public ScreenshotTransform HillsideTransform { get; set; } = GD.Load<ScreenshotTransform>("res://debug/screenshot_hillside.tres");
    public ScreenshotTransform HorizonTransform { get; set; } = GD.Load<ScreenshotTransform>("res://debug/screenshot_horizon.tres");
    public ScreenshotTransform CornerTransform { get; set; } = GD.Load<ScreenshotTransform>("res://debug/screenshot_corner.tres");

    public static readonly int NodeViewDistance = NodeFootprint.Size.Z - 1 + TreePlacer.NodeClearance;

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

    private void TeleportHillside() => TeleportPlayer(HillsideTransform);
    private void TeleportHorizon() => TeleportPlayer(HorizonTransform);
    private void TeleportCorner() => TeleportPlayer(CornerTransform);

    private Vector3I _spawnPosition;
    private WorldSave _worldSave;
    /// <summary>False when a save exists but couldn't be read: never overwrite it with a new world.</summary>
    private bool _canSave = true;
    private int _savedEditRevision = -1;
    private int _savedInventoryRevision = -1;
    private Vector3 _savedPlayerPosition;

    private TimeOfDay _timeOfDay;
    private FirstPersonCamera _firstPersonCamera;

    public override async void _Ready()
    {
        _timeOfDay = GetNode<TimeOfDay>("TimeOfDay");
        _firstPersonCamera = GetNode<FirstPersonCamera>("FirstPersonCamera");
        ItemCatalog items = ItemCatalog.Load();
        GetNode<BlockInteractor>("Player/BlockInteractor").Setup(items);
        // Children are ready before their parent: everything exists, nothing has started.
        WireTargetChanged();
        UpdateFog();
        LoadOrCreateWorld(WorldContent.Load(), items);
        World.AreaReady += OnFirstAreaReady;
        // The camera's transform is only updated in its _Process: build the direction from the angle.
        World.SetFocusDirection(Vector3.Forward.Rotated(Vector3.Up, (float)_firstPersonCamera.HorizontalAngle));
        World.Start(WorldCoords.WorldToBlock(Player.Position));

        // Save on quit: we handle the close request ourselves.
        GetTree().AutoAcceptQuit = false;
        Timer autosaveTimer = new();
        autosaveTimer.WaitTime = AutosaveIntervalSeconds;
        autosaveTimer.Timeout += OnAutosaveTimeout;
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
            SaveWorld();
            GetTree().Quit();
        }
    }

    /// <summary>
    /// Order matters: the seed before the generator, the edits before the first chunk job, the
    /// player before the first scan (world.start(), in _Ready()).
    /// </summary>
    private void LoadOrCreateWorld(WorldContent content, ItemCatalog items)
    {
        _worldSave = new WorldSave(WorldName);
        WorldSave.State state = null;
        if (!StartFresh && _worldSave.Exists())
        {
            state = _worldSave.Read();
            if (state == null)
            {
                _canSave = false;
                GD.PushError($"Couldn't load world '{WorldName}': playing a new world, saving disabled so the save isn't overwritten");
            }
        }

        Player.Inventory = new Inventory(items);
        Player.Inventory.SelectedSlotChanged += RightHand.OnInventorySelectedSlotChanged;
        GetNode<Hotbar>("HUD/Hotbar").Bind(Player.Inventory);
        GetNode<BagScreen>("HUD/BagScreen").Bind(Player.Inventory);
        RightHand.OnInventorySelectedSlotChanged(0, 0);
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
        Dictionary<string, ISavedPart> savedParts = GetSavedParts();
        foreach (string sectionName in savedParts.Keys)
        {
            if (state.Sections.ContainsKey(sectionName))
            {
                savedParts[sectionName].ImportData(state.Sections[sectionName]);
            }
        }
        MarkSaved();
        GD.Print($"Loaded world '{WorldName}', seed {state.TerrainSeed}, {state.Edits.Count} edited chunks");
    }

    /// <summary>Each part saves its own section of the world file, with ExportData() and ImportData().</summary>
    private Dictionary<string, ISavedPart> GetSavedParts()
    {
        return new()
        {
            ["player"] = Player,
            ["camera"] = _firstPersonCamera,
            ["time"] = _timeOfDay,
            ["inventory"] = Player.Inventory,
        };
    }

    public bool SaveWorld()
    {
        if (!_canSave)
        {
            GD.PushWarning($"Saving disabled: world '{WorldName}' couldn't be loaded");
            return false;
        }
        WorldSave.State state = new();
        state.TerrainSeed = World.TerrainSeed;
        state.Edits = World.GetEdits();
        Dictionary<string, ISavedPart> savedParts = GetSavedParts();
        foreach (string sectionName in savedParts.Keys)
        {
            state.Sections[sectionName] = savedParts[sectionName].ExportData();
        }
        if (!_worldSave.Write(state))
            return false;
        MarkSaved();
        return true;
    }

    private void MarkSaved()
    {
        _savedEditRevision = World.GetEditRevision();
        _savedInventoryRevision = Player.Inventory.GetRevision();
        _savedPlayerPosition = Player.Position;
    }

    private void OnAutosaveTimeout()
    {
        bool hasMoved = Player.Position.DistanceTo(_savedPlayerPosition) > 1.0f;
        bool hasInventoryChanged = Player.Inventory.GetRevision() != _savedInventoryRevision;
        if (World.GetEditRevision() != _savedEditRevision || hasMoved || hasInventoryChanged)
        {
            SaveWorld();
        }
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

    private void TeleportPlayer(ScreenshotTransform screenshotTransform)
    {
        Player.Respawn(screenshotTransform.GlobalPosition);
        _firstPersonCamera.VerticalAngle = screenshotTransform.Rotation.X;
        _firstPersonCamera.HorizontalAngle = screenshotTransform.Rotation.Y;
        World.SetFocusChunk(WorldCoords.WorldToChunk(screenshotTransform.GlobalPosition));
    }

    private void TeleportInFrontOfNearestNode()
    {
        Vector3I anchor = World.FindNearestNodeAnchor(WorldCoords.WorldToBlock(Player.Position));
        Vector3I feet = World.GetSpawnPosition(new Vector2I(anchor.X + 1, anchor.Z + NodeViewDistance));
        Player.Respawn(feet);
        _firstPersonCamera.HorizontalAngle = 0.0;
        Vector3 eyesToBoulder = (Vector3)(anchor + NodeFootprint.Size / 2) - ((Vector3)feet + GetNode<Node3D>("Player/PlayerEyes").Position);
        _firstPersonCamera.VerticalAngle = Mathf.Atan2(eyesToBoulder.Y, NodeViewDistance);
        World.SetFocusChunk(WorldCoords.WorldToChunk(Player.Position));
    }

    public override void _Input(InputEvent @event)
    {
        if (@event.IsActionPressed("debug_teleport_hillside"))
        {
            TeleportHillside();
        }
        if (@event.IsActionPressed("debug_teleport_horizon"))
        {
            TeleportHorizon();
        }
        if (@event.IsActionPressed("debug_teleport_corner"))
        {
            TeleportCorner();
        }
        if (@event.IsActionPressed("debug_teleport_node"))
        {
            TeleportInFrontOfNearestNode();
        }
        if (@event.IsActionPressed("debug_quicksave"))
        {
            SaveWorld();
        }
    }
}
