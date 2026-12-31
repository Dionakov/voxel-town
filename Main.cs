using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace VoxelTown;

[GlobalClass]
public partial class Main : Node3D
{
    /// <summary>How far from a station the player can craft with it, in blocks.</summary>
    private const float CraftingReach = 6.0f;

    [Export]
    public World World { get; set; } = null!;
    [Export]
    public Player Player { get; set; } = null!;
    [Export]
    public RightHand RightHand { get; set; } = null!;
    [Export]
    public PackedScene VillagerScene { get; set; } = null!;
    [Export]
    public Vector2I SpawnColumn { get; set; } = Vector2I.Zero;
    [Export]
    public ItemDefinition[] StartingItems { get; set; } = [];
    [Export]
    public int RespawnBelowChunkY { get; set; } = -20;
    [Export]
    public WorldEnvironment? WorldEnvironment { get; set; }

    /// <summary>The settings that the player chose in the settings screen.</summary>
    public SettingsStore Settings { get; set; } = new();

    /// <summary>The title screen changes it. The value in the scene is for starting this scene directly.</summary>
    [ExportGroup("Save")]
    [Export]
    public string WorldName { get; set; } = "default"; // Folder in user://worlds/.
    /// <summary>Start a new world instead of loading the save. The next save overwrites the old world.</summary>
    [Export]
    public bool StartFresh { get; set; }
    /// <summary>The seed of a new world. 0 for a random one.</summary>
    [Export]
    public int NewWorldSeed { get; set; }
    /// <summary>Whether nothing comes to steal at night in a new world.</summary>
    [Export]
    public bool HasPeacefulNights { get; set; }
    /// <summary>The time between two automatic saves. The time in menus that pause the game doesn't count.</summary>
    [Export]
    public double AutosaveIntervalSeconds { get; set; } = 180.0;

    private Vector3I _spawnPosition;
    private GameSaver _saver = null!;
    private Growth _growth = null!;
    private Town _town = null!;
    private Settlers _settlers = null!;
    private Raccoons _raccoons = null!;
    private Nights _nights = null!;
    private Progression _progression = null!;
    private OldMap _oldMap = null!;
    private FoundNodes _foundNodes = null!;
    private Crafter _crafter = null!;
    private readonly DesignBook _designs = new();

    private TimeOfDay _timeOfDay = null!;
    private FirstPersonCamera _firstPersonCamera = null!;

    public override void _Ready()
    {
        if (!OS.IsDebugBuild())
        {
            RemoveTestingKeys();
        }
        AddChild(new ButtonSounds());
        _timeOfDay = GetNode<TimeOfDay>("TimeOfDay");
        _firstPersonCamera = GetNode<FirstPersonCamera>("FirstPersonCamera");
        ItemCatalog items = ItemCatalog.Load();
        _growth = new Growth(World, cell => Player.OverlapsBlock(cell) || _town.Villagers.OverlapsBlock(cell), new SeededRandom(GD.Randi()));
        World.BlockChanged += _growth.OnBlockChanged;
        // Godot calls _Ready() on the children before their parent. All of them exist here, but the game hasn't started.
        WireTargetChanged();
        SettingsApplier settingsApplier = new(Settings, World, _firstPersonCamera, GetWindow(), UpdateFog);
        UpdateFog();
        WorldContent content = WorldContent.Load();
        SetupInventory(items);
        StartGame(content, items);
        AddMenus(GetNode<Screens>("Screens"), settingsApplier.SceneViewDistance);
        GetNode<BiomeAir>("BiomeAir").PlayAllWhileLoading(content.Biomes.All);

        // Closing the window calls our own code, which saves the game before it quits.
        GetTree().AutoAcceptQuit = false;
        Timer autosaveTimer = new();
        autosaveTimer.WaitTime = AutosaveIntervalSeconds;
        autosaveTimer.Timeout += () => _saver.Save();
        AddChild(autosaveTimer);
        autosaveTimer.Start();
        _ = BakeItemIcons(items);
    }

    /// <summary>Keeps the keys that only help to test the game out of a released version.</summary>
    private static void RemoveTestingKeys()
    {
        foreach (StringName action in InputMap.GetActions().Where(action => action == "toggle_debug" || action.ToString().StartsWith("debug_")))
        {
            InputMap.ActionEraseEvents(action);
        }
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
        if (what == NotificationWMCloseRequest)
        {
            SaveAndQuit();
        }
    }

    private void SaveAndQuit()
    {
        _saver.Save();
        GetTree().Quit();
    }

    private void SaveAndLeave()
    {
        _saver.Save();
        GetTree().Paused = false;
        GetTree().AutoAcceptQuit = true;
        GetTree().ChangeSceneToFile(TitleScreen.ScenePath);
    }

    private void AddMenus(Screens screens, int sceneViewDistance)
    {
        SettingsScreen settings = new(Settings, sceneViewDistance);
        KeysScreen keys = new();
        screens.AddChild(settings);
        screens.AddChild(keys);
        screens.AddChild(new PauseScreen(settings, keys, _saver.Save, SaveAndLeave, SaveAndQuit));
    }

    private void SetupInventory(ItemCatalog items)
    {
        Player.Inventory = new Inventory(items);
        Player.Inventory.SelectedSlotChanged += RightHand.OnInventorySelectedSlotChanged;
        Player.Inventory.SlotChanged += RightHand.OnInventorySlotChanged;
        GetNode<Hotbar>("HUD/Hotbar").Bind(Player.Inventory);
        RightHand.OnInventorySelectedSlotChanged(0, 0);
    }

    /// <summary>
    /// Loads the save, or starts a new game. World.Start() comes last, because it loads the
    /// chunks around the player's position.
    /// </summary>
    private void StartGame(WorldContent content, ItemCatalog items)
    {
        WorldSave save = new(WorldName);
        bool hasSave = !StartFresh && save.Exists();
        WorldState? state = hasSave ? save.Read() : null;
        if (hasSave && state == null)
        {
            GD.PushError($"Couldn't load world '{WorldName}': playing a new world, saving disabled so the save isn't overwritten");
        }
        WorldEdits edits = state?.Edits ?? WorldEdits.None;
        CreateRules(edits, items);
        _saver = new GameSaver(
            save,
            World,
            Player,
            _firstPersonCamera,
            _timeOfDay,
            _growth,
            _town,
            _progression,
            _designs,
            _oldMap,
            _foundNodes,
            _nights,
            _settlers)
        {
            IsEnabled = !hasSave || state != null,
        };

        TerrainGenerator generator = new(state?.TerrainSeed ?? PickNewSeed(), content);
        _spawnPosition = generator.GetSpawnPosition(SpawnColumn);
        if (state == null)
        {
            Player.Respawn(_spawnPosition);
            GiveStartingItems();
            _nights.ArePeaceful = HasPeacefulNights;
            GD.Print($"New world '{WorldName}', seed {generator.Seed}");
        }
        else
        {
            _saver.Restore(state);
            GD.Print($"Loaded world '{WorldName}', seed {generator.Seed}, {edits.Chunks.Count} edited chunks");
        }

        World.AreaReady += OnFirstAreaReady;
        // The camera only updates its transform in _Process(), so compute the direction from the angle.
        Vector3 lookDirection = GetLookDirection();
        if (state != null)
        {
            _town.Restore(state.Town);
        }
        AddTownViews();
        Messages messages = AddPlayerActions(items);
        if (hasSave && state == null)
        {
            // The loading screen hides the messages until the area is ready.
            World.AreaReady += _ => messages.Say("Your world couldn't be loaded. This is a new one, and it won't be saved.");
        }
        World.Start(generator, edits, WorldCoords.WorldToBlock(Player.Position), lookDirection);
    }

    private void CreateRules(WorldEdits edits, ItemCatalog items)
    {
        _town = CreateTown(edits, items);
        World.BlockChanged += _town.OnBlockChanged;
        _raccoons = new Raccoons(World, _town.Chests, ListPeople, new SeededRandom(GD.Randi()));
        AddChild(_raccoons);
        _nights = new Nights(_town, _raccoons, _timeOfDay, () => Player.Position);
        AddChild(_nights);
        _progression = new Progression(Progression.LoadStages(), RecipeCatalog.Load().Better, _town.CountFor);
        _town.Goals.IsRecipeUnlocked = _progression.IsUnlocked;
        _settlers = CreateSettlers(items);
        // World.Start() creates the terrain generator later, so it can only be read when the map asks for ruins.
        _oldMap = new OldMap(around => World.TerrainGenerator.ListRuins(around, _settlers.MayLiveIn), World);
        _foundNodes = new FoundNodes(World, () => Player.Position);
        _crafter = new Crafter(Player.Inventory, items, RecipeCatalog.Load().All, _progression.IsUnlocked, station => _town.Fixtures.Find(station).Any(IsInReach));

        bool IsInReach(Vector3I station) => Player.Position.DistanceTo(station + Vector3.One / 2.0f) <= CraftingReach;
    }

    /// <summary>The people whom raccoons can attack. A player who flies is out of reach.</summary>
    private IEnumerable<IFighter> ListPeople()
    {
        IEnumerable<IFighter> villagers = _town.Villagers.All.Select(villager => villager.Worker);
        return Player.IsFlyMode ? villagers : villagers.Append(Player);
    }

    /// <summary>
    /// Adds the nodes that draw the moving and shining things of the town: doors, lamps,
    /// smoke, water wheels, rails, minecarts and scaffolding.
    /// </summary>
    private void AddTownViews()
    {
        GetNode<Doors>("Doors").Setup(_town, World, Player);
        AddChild(new Lamps(_town.Fixtures));
        AddChild(new Fires(_town.Fixtures, World, _town.Villagers.Claims.IsTaken));
        AddChild(new WaterWheels(_town.Fixtures, new Machines(Machines.LoadTypes(), _town.Fixtures, World), World));
        AddChild(new RailsView(_town.Fixtures, _town.Rails));
        AddChild(new MinecartsView(_town));
        AddChild(new ScaffoldingView(_town.Fixtures));
    }

    /// <summary>Connects what the player does with blocks and villagers to the screens that show it.</summary>
    /// <returns>The messages on the screen.</returns>
    private Messages AddPlayerActions(ItemCatalog items)
    {
        Screens layer = GetNode<Screens>("Screens");
        layer.IsUnlocked = _progression.IsScreenUnlocked;
        OldChests oldChests = new(
            World,
            OldChests.LoadLoot(),
            chest => World.TerrainGenerator.FindLandmarkOrNull(chest.X, chest.Z)?.Landmark.Treasures ?? [],
            items,
            Player.Inventory,
            _progression,
            _oldMap,
            new SeededRandom(GD.Randi()));
        UseScreens screens = new(layer, _town, oldChests, Player.Inventory, () => Player.Position, items, _progression, _crafter);
        BlockInteractor blockInteractor = GetNode<BlockInteractor>("Player/BlockInteractor");
        blockInteractor.Setup(items, _town, _settlers, _raccoons);
        AddChild(new PlayerSounds(Player, blockInteractor, World));
        Messages messages = AddHud(blockInteractor);
        AddChild(new DebugTown(World, _town, _progression, Player, items, messages));
        AddChild(new DebugVillagers(World, Player, _town, messages));
        AddChild(new DebugHome(World, Player, _town, items, messages));
        AddChild(new DebugTeleports(World, Player, _firstPersonCamera, messages));
        AddChild(new DebugTime(_timeOfDay, messages));
        screens.Said += messages.Say;
        _foundNodes.Found += node => messages.Say($"Found: {node.Describe().ToLower()}");
        new MiningNews(World, _town).Said += messages.Say;
        blockInteractor.BlockUsed += screens.OnBlockUsed;
        blockInteractor.VillagerUsed += screens.OnVillagerUsed;
        _settlers.Said += messages.Say;
        SettlerScreen settlerScreen = new(_settlers, _town, Player.Inventory, items);
        layer.AddChild(settlerScreen);
        blockInteractor.SettlerUsed += settler =>
        {
            settlerScreen.Choose(settler);
            settlerScreen.Open();
        };
        blockInteractor.TreeFelled += () => _progression.Report(Progression.FellTree);
        blockInteractor.Ate += () => _progression.Report(Progression.Eat);
        blockInteractor.Placed += type => _progression.Report(type.Key);
        AddScaffoldingPlacer(blockInteractor);
        Aim playerAim = Aim.Of(Player);
        DesignPlacer placer = new(World, playerAim, blockInteractor, _town);
        DesignScreens designScreens = new(
            layer,
            GetNode("HUD"),
            this,
            World,
            placer,
            new BuildingPicker(World, playerAim, blockInteractor, items),
            new ZonePlacer(World, playerAim, blockInteractor, _town),
            _town,
            _designs,
            Player,
            items,
            messages.Say);
        screens.MoveAsked += designScreens.Move;
        screens.SaveAsked += designScreens.Save;
        screens.TakeDownAsked += designScreens.TakeDown;
        FarPlaces farPlaces = new(_settlers, _town, around => World.TerrainGenerator.ListRuins(around));
        layer.AddChild(new MapScreen(_town, _designs, _foundNodes, farPlaces, placer, aim => new RoadPlacer(World, aim, _town), () => Player.Position));
        return messages;
    }

    private void AddScaffoldingPlacer(BlockInteractor blockInteractor)
    {
        ScaffoldingPlacer placer = new(World, Player, blockInteractor);
        PlacingHint hint = new();
        placer.HintChanged += hint.Say;
        blockInteractor.ScaffoldingStarted += placer.Start;
        AddChild(placer);
        GetNode("HUD").AddChild(hint);
    }

    private Town CreateTown(WorldEdits edits, ItemCatalog items)
    {
        Wardrobe wardrobe = new();
        Traits traits = Traits.Load();
        WalkGrid grid = WalkGrid.Over(World);
        Villagers villagers = CreateVillagers(grid, wardrobe, traits, items);
        return new Town(edits, World, grid, villagers, Player.OverlapsBlock, items, traits, new PeopleMaker(traits, wardrobe, new SeededRandom(GD.Randi())));
    }

    private Settlers CreateSettlers(ItemCatalog items)
    {
        Wardrobe wardrobe = new();
        WalkGrid grid = WalkGrid.Over(World);
        Villagers met = CreateVillagers(grid, wardrobe, Traits.Load(), items);
        return new Settlers(Settlers.Load(), met, _town, grid, around => World.TerrainGenerator.ListRuinsNear(around), items, wardrobe, new SeededRandom(GD.Randi()));
    }

    private Villagers CreateVillagers(WalkGrid grid, Wardrobe wardrobe, Traits traits, ItemCatalog items)
    {
        Villagers villagers = new() { VillagerScene = VillagerScene };
        villagers.Setup(grid, World.IsLoaded, wardrobe, traits, items);
        villagers.Added += villager => villager.AddChild(new VillagerSounds(villager, World));
        AddChild(villagers);
        return villagers;
    }

    private Messages AddHud(BlockInteractor blockInteractor)
    {
        CanvasLayer hud = GetNode<CanvasLayer>("HUD");
        Messages messages = new();
        Gains gains = new(Player.Inventory);
        hud.AddChild(messages);
        hud.AddChild(gains);
        hud.AddChild(CraftingBar.CreateForHud(_crafter));
        _crafter.Said += messages.Say;
        _nights.Said += messages.Say;
        _town.Casualties.Said += messages.Say;
        KnockOut knockOut = new(Player, _town, WalkGrid.Over(World), _raccoons, _timeOfDay);
        knockOut.Said += messages.Say;
        AddChild(knockOut);
        hud.AddChild(new HealthBar(Player));
        SiteAim siteAim = new(World, _town);
        hud.AddChild(new AimHintPanel(() => blockInteractor.GetAimHint() ?? (blockInteractor.IsPaused ? null : siteAim.Describe(Player.Camera.GlobalPosition, -Player.Camera.GlobalBasis.Z))));
        hud.AddChild(new GoalsPanel(_progression, _town, _timeOfDay, _nights.GetForecast));
        WaysPanel ways = new(_oldMap, new WaysHome(_town), ListDangers, () => Player.Position, GetLookDirection);
        VBoxContainer corner = new() { Theme = GD.Load<Theme>("res://ui/theme/game_theme.tres"), MouseFilter = Control.MouseFilterEnum.Ignore };
        corner.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopLeft, margin: 12);
        // A container grows with its content but doesn't shrink by itself.
        corner.MinimumSizeChanged += corner.ResetSize;
        hud.AddChild(corner.Row(ways, new PinnedVillagersPanel(_town.Villagers, () => Player.Position, GetLookDirection)));
        GetNode<DebugUi>("DebugUi").PanelAbove = corner;
        blockInteractor.Said += messages.Say;
        FlyingItems flyingItems = new(Player.Camera);
        AddChild(flyingItems);
        blockInteractor.Collected += (item, count, from) =>
        {
            gains.Show(item, count);
            flyingItems.Show(item, count, from);
        };
        _progression.StageFinished += stage => messages.Say($"{stage.Name}: done! {stage.Reward}");
        return messages;
    }

    /// <summary>The places that the player should know about right now: who needs help, and where the raccoons come from.</summary>
    private IEnumerable<Place> ListDangers()
    {
        IEnumerable<Place> down = _town.Casualties.Down.Select(villager => new Place($"{villager.Person.Name} needs help", villager.Cell));
        return _nights.Den is Vector3I den ? down.Append(new Place("Raccoons", den)) : down;
    }

    private Vector3 GetLookDirection() => Vector3.Forward.Rotated(Vector3.Up, (float)_firstPersonCamera.HorizontalAngle);

    private int PickNewSeed() => NewWorldSeed != 0 ? NewWorldSeed : (int)GD.Randi();

    private void GiveStartingItems()
    {
        foreach (ItemDefinition startingItem in StartingItems)
        {
            Player.Inventory.Add(startingItem, startingItem.MaxStack);
        }
    }

    /// <summary>
    /// Lifts the player out if they start inside a solid block. This normally means that one of their changes to the
    /// world was lost, so it logs a warning.
    /// </summary>
    private void OnFirstAreaReady(World world)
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

    public override void _Process(double delta)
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
            _settlers.Tick(Player.Position, delta);
            _foundNodes.Tick(delta);
            _crafter.Tick(delta);
            _progression.Tick(delta);
        }
    }

    private void OnPlayerChunkPositionChanged(Vector3I _, Vector3I @new)
    {
        if (@new.Y < RespawnBelowChunkY)
        {
            Player.Respawn(_spawnPosition);
            // Respawn() doesn't raise ChunkPositionChanged, so give the new chunk to the world here.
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
        Environment environment = WorldEnvironment.Environment;
        environment.FogDepthEnd = (float)(viewDistance * 0.95);
        environment.FogDepthBegin = environment.FogDepthEnd * 0.8f;
        Player.Camera.Far = (float)viewDistance;
    }

    public override void _Input(InputEvent @event)
    {
        if (@event.IsActionPressed("quicksave"))
        {
            _saver.Save();
        }
    }
}
