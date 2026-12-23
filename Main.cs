using System;
using System.Threading.Tasks;
using Godot;

namespace VoxelTown;

[GlobalClass]
public partial class Main : Node3D
{
    [Export]
    public World World { get; set; } = null!;
    [Export]
    public Player Player { get; set; } = null!;
    [Export]
    public RightHand RightHand { get; set; } = null!;
    [Export]
    public Vector2I SpawnColumn { get; set; } = Vector2I.Zero;
    [Export]
    public ItemDefinition[] StartingItems { get; set; } = [];
    [Export]
    public int RespawnBelowChunkY { get; set; } = -20;
    [Export]
    public WorldEnvironment? WorldEnvironment { get; set; }

    /// <summary>What the player prefers.</summary>
    public SettingsStore Settings { get; set; } = new();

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
    private GameSaver _saver = null!;
    private Growth _growth = null!;
    private readonly Purse _purse = new();
    private Town _town = null!;
    private Progression _progression = null!;
    private readonly DesignBook _designs = new();

    private TimeOfDay _timeOfDay = null!;
    private FirstPersonCamera _firstPersonCamera = null!;

    public override async void _Ready()
    {
        _timeOfDay = GetNode<TimeOfDay>("TimeOfDay");
        _firstPersonCamera = GetNode<FirstPersonCamera>("FirstPersonCamera");
        ItemCatalog items = ItemCatalog.Load();
        Villagers villagers = GetNode<Villagers>("Villagers");
        VillagerSkins skins = VillagerSkins.Load();
        Traits traits = Traits.Load();
        WalkGrid grid = WalkGrid.Over(World);
        villagers.Setup(grid, World.IsLoaded, skins, traits, items);
        GetNode<BlockInteractor>("Player/BlockInteractor").Setup(items, villagers);
        _growth = new Growth(World, IsOccupied, new SeededRandom(GD.Randi()));
        World.BlockChanged += _growth.OnBlockChanged;
        // Children are ready before their parent: everything exists, nothing has started.
        WireTargetChanged();
        SettingsApplier settingsApplier = new(Settings, World, _firstPersonCamera, GetWindow(), UpdateFog);
        UpdateFog();
        WorldContent content = WorldContent.Load();
        SetupInventory(items);
        StartGame(content, items, villagers, grid, IsOccupied, traits, new PeopleMaker(traits, skins, new SeededRandom(GD.Randi())));
        AddMenus(GetNode<Screens>("Screens"), settingsApplier.SceneViewDistance);
        GetNode<BiomeAir>("BiomeAir").PlayAllWhileLoading(content.Biomes.All);

        // Save on quit: we handle the close request ourselves.
        GetTree().AutoAcceptQuit = false;
        Timer autosaveTimer = new();
        autosaveTimer.WaitTime = AutosaveIntervalSeconds;
        autosaveTimer.Timeout += _saver.SaveIfChanged;
        AddChild(autosaveTimer);
        autosaveTimer.Start();
        _ = BakeItemIcons(items);

        bool IsOccupied(Vector3I cell) => Player.OverlapsBlock(cell) || villagers.OverlapsBlock(cell);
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
    }

    public override void _Notification(int what)
    {
        if (what == Node.NotificationWMCloseRequest)
        {
            SaveAndQuit();
        }
    }

    private void SaveAndQuit()
    {
        _saver.Save();
        GetTree().Quit();
    }

    private void AddMenus(Screens screens, int sceneViewDistance)
    {
        SettingsScreen settings = new(Settings, sceneViewDistance);
        KeysScreen keys = new();
        screens.AddChild(settings);
        screens.AddChild(keys);
        screens.AddChild(new PauseScreen(settings, keys, _saver.Save, SaveAndQuit));
    }

    private void SetupInventory(ItemCatalog items)
    {
        Player.Inventory = new Inventory(items);
        Player.Inventory.SelectedSlotChanged += RightHand.OnInventorySelectedSlotChanged;
        Player.Inventory.SlotChanged += RightHand.OnInventorySlotChanged;
        GetNode<Hotbar>("HUD/Hotbar").Bind(Player.Inventory);
        RightHand.OnInventorySelectedSlotChanged(0, 0);
    }

    /// <summary>Loads the save, or starts a new game. The world comes last: it loads around the player.</summary>
    private void StartGame(WorldContent content, ItemCatalog items, Villagers villagers, WalkGrid grid, Func<Vector3I, bool> isOccupied, Traits traits, PeopleMaker peopleMaker)
    {
        WorldSave save = new(WorldName);
        bool hasSave = !StartFresh && save.Exists();
        WorldState? state = hasSave ? save.Read() : null;
        if (hasSave && state == null)
        {
            GD.PushError($"Couldn't load world '{WorldName}': playing a new world, saving disabled so the save isn't overwritten");
        }
        WorldEdits edits = state?.Edits ?? WorldEdits.None;
        _town = new Town(edits, World, grid, isOccupied, villagers, items, traits, peopleMaker, _purse);
        World.BlockChanged += _town.OnBlockChanged;
        _progression = new Progression(Progression.LoadStages(), _town.CountFor);
        _town.Goals.IsRecipeUnlocked = _progression.IsUnlocked;
        _saver = new GameSaver(save, World, Player, _firstPersonCamera, _timeOfDay, villagers, _growth, _town, _progression, _designs) { IsEnabled = !hasSave || state != null };

        TerrainGenerator generator = new(state?.TerrainSeed ?? PickNewSeed(), content);
        _spawnPosition = generator.GetSpawnPosition(SpawnColumn);
        if (state == null)
        {
            Player.Respawn(_spawnPosition);
            GiveStartingItems();
            GD.Print($"New world '{WorldName}', seed {generator.Seed}");
        }
        else
        {
            _saver.Restore(state);
            GD.Print($"Loaded world '{WorldName}', seed {generator.Seed}, {edits.Chunks.Count} edited chunks");
        }

        World.AreaReady += OnFirstAreaReady;
        // The camera's transform is only updated in its _Process: build the direction from the angle.
        Vector3 lookDirection = Vector3.Forward.Rotated(Vector3.Up, (float)_firstPersonCamera.HorizontalAngle);
        _town.Start(state?.Town);
        GetNode<Doors>("Doors").Setup(_town.Fixtures, World, Player, villagers);
        AddChild(new Lamps(_town.Fixtures));
        AddChild(new WaterWheels(_town.Fixtures, _town.Machines, World));
        AddChild(new RailsView(_town.Fixtures, _town.Rails));
        AddChild(new MinecartsView(_town.Fixtures, _town.Minecarts));
        TownScreens screens = new(GetNode<Screens>("Screens"), _town, villagers, Player.Inventory, () => Player.Position, items, _progression);
        BlockInteractor blockInteractor = GetNode<BlockInteractor>("Player/BlockInteractor");
        Messages messages = AddHud(blockInteractor, villagers);
        AddChild(new DebugTown(_purse, _progression, Player.Inventory, items, messages));
        AddChild(new DebugHome(World, Player, _town.Chests, items, messages));
        screens.Said += messages.Say;
        blockInteractor.BlockUsed += screens.OnBlockUsed;
        blockInteractor.VillagerUsed += screens.OnVillagerUsed;
        blockInteractor.TreeFelled += () => _progression.Report(Progression.FellTree);
        blockInteractor.Ate += () => _progression.Report(Progression.Eat);
        blockInteractor.ExplainProtection = _town.ExplainProtection;
        DesignPlacer placer = new(World, Player, blockInteractor, _town.Sites);
        _ = new DesignScreens(GetNode<Screens>("Screens"), GetNode("HUD"), this, World, placer, _town, _designs, villagers, Player, items, messages.Say);
        World.Start(generator, edits, WorldCoords.WorldToBlock(Player.Position), lookDirection);
    }

    private Messages AddHud(BlockInteractor blockInteractor, Villagers villagers)
    {
        CanvasLayer hud = GetNode<CanvasLayer>("HUD");
        Messages messages = new();
        Gains gains = new(Player.Inventory);
        hud.AddChild(messages);
        hud.AddChild(gains);
        hud.AddChild(new AimHintPanel(blockInteractor.GetAimHint));
        hud.AddChild(new GoalsPanel(_progression, _town, villagers, _timeOfDay));
        blockInteractor.Said += messages.Say;
        blockInteractor.Collected += gains.Show;
        _progression.StageFinished += stage => messages.Say($"{stage.Name}: done! {stage.Reward}");
        return messages;
    }

    private int PickNewSeed() => NewWorldSeed != 0 ? NewWorldSeed : (int)GD.Randi();

    private void GiveStartingItems()
    {
        foreach (ItemDefinition startingItem in StartingItems)
        {
            Player.Inventory.Add(startingItem, startingItem.MaxStack);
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
        Camera3D? camera = GetViewport().GetCamera3D();
        if (camera != null)
        {
            World.SetFocusDirection(-camera.GlobalBasis.Z);
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!World.IsLoading)
        {
            _growth.Tick(delta);
            _town.Tick(delta);
            _progression.Tick(delta);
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
        Player.Camera.Far = (float)viewDistance;
    }

    public override void _Input(InputEvent @event)
    {
        if (@event.IsActionPressed("debug_quicksave"))
        {
            _saver.Save();
        }
    }
}
