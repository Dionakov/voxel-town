using System.Linq;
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

    /// <summary>From a station, in blocks.</summary>
    [Export]
    public double CraftingReach { get; set; } = 6.0;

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
    private Trade _trade = null!;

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
        WalkGrid grid = new(World.IsSolid, World.IsWater);
        villagers.Setup(grid, World.IsLoaded, skins, traits);
        GetNode<BlockInteractor>("Player/BlockInteractor").Setup(items, villagers);
        _growth = new Growth(World, cell => Player.OverlapsBlock(cell) || villagers.OverlapsBlock(cell), new SeededRandom(GD.Randi()));
        World.BlockChanged += _growth.OnBlockChanged;
        _trade = new Trade(new PriceBook(), new PeopleMaker(traits, skins, new SeededRandom(GD.Randi())));
        // Children are ready before their parent: everything exists, nothing has started.
        WireTargetChanged();
        UpdateFog();
        WorldContent content = WorldContent.Load();
        SetupInventory(items);
        StartGame(content, items, villagers, grid, traits);
        GetNode<BiomeAir>("BiomeAir").PlayAllWhileLoading(content.Biomes.All);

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

    private void SetupInventory(ItemCatalog items)
    {
        Player.Inventory = new Inventory(items);
        Player.Inventory.SelectedSlotChanged += RightHand.OnInventorySelectedSlotChanged;
        GetNode<Hotbar>("HUD/Hotbar").Bind(Player.Inventory);
        GetNode<BagScreen>("HUD/BagScreen").Bind(Player.Inventory);
        RightHand.OnInventorySelectedSlotChanged(0, 0);
    }

    /// <summary>Loads the save, or starts a new game. The world comes last: it loads around the player.</summary>
    private void StartGame(WorldContent content, ItemCatalog items, Villagers villagers, WalkGrid grid, Traits traits)
    {
        WorldSave save = new(WorldName);
        bool hasSave = !StartFresh && save.Exists();
        WorldState? state = hasSave ? save.Read() : null;
        if (hasSave && state == null)
        {
            GD.PushError($"Couldn't load world '{WorldName}': playing a new world, saving disabled so the save isn't overwritten");
        }
        _saver = new GameSaver(save, World, Player, _firstPersonCamera, _timeOfDay, villagers, _growth, _trade) { IsEnabled = !hasSave || state != null };

        TerrainGenerator generator = new(state?.TerrainSeed ?? PickNewSeed(), content);
        WorldEdits edits = state?.Edits ?? WorldEdits.None;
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
        Fixtures fixtures = new(edits, World.GetBlock);
        World.BlockChanged += fixtures.OnBlockChanged;
        GetNode<Doors>("Doors").Setup(fixtures, World, Player, villagers);
        BuildingInspector buildings = new(BuildingInspector.LoadTypes(), fixtures, World);
        World.BlockChanged += buildings.OnBlockChanged;
        _trade.FillForHire(villagers.All.Select(villager => villager.Person.Name));
        SetupScreens(fixtures, buildings, items, new Recruiter(_trade, traits, buildings, villagers, grid));
        World.Start(generator, edits, WorldCoords.WorldToBlock(Player.Position), lookDirection);
    }

    private void SetupScreens(Fixtures fixtures, BuildingInspector buildings, ItemCatalog items, Recruiter recruiter)
    {
        Crafter crafter = new(Player.Inventory, items, station => fixtures.Find(station).Any(IsInReach));
        BagScreen bagScreen = GetNode<BagScreen>("HUD/BagScreen");
        bagScreen.GetNode<CraftingPanel>("CraftingPanel").Setup(RecipeCatalog.Load(), crafter, Player.Inventory, items);
        BuildingScreen buildingScreen = new(buildings);
        TradeScreen tradeScreen = new(_trade, recruiter, Player.Inventory);
        GetNode("HUD").AddChild(buildingScreen);
        GetNode("HUD").AddChild(tradeScreen);
        GetNode<BlockInteractor>("Player/BlockInteractor").BlockUsed += OnBlockUsed;

        void OnBlockUsed(Vector3I position, BlockType type)
        {
            bool isValidBuilding = buildings.Inspect(position, type.Key)?.IsValid ?? false;
            if (type.Key == "trade_counter" && isValidBuilding)
            {
                tradeScreen.Show(position);
            }
            else if (buildings.FindType(type.Key) != null)
            {
                buildingScreen.Show(position, type.Key);
            }
            else
            {
                bagScreen.Open();
            }
        }

        bool IsInReach(Vector3I position) =>
            Player.Position.DistanceTo(position + Vector3.One / 2.0f) <= CraftingReach;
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
            _trade.Prices.Tick(delta);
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
