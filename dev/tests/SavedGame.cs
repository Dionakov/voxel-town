using System.Collections.Generic;
using Godot;

namespace VoxelTown;

/// <summary>
/// A new game with everything that a save keeps, connected like in Main but on flat ground. Call Free() at the end
/// of the test.
/// </summary>
public class SavedGame
{
    private static readonly Vector3I MinecartCell = new(5, 1, 5);
    private static readonly Vector3I SeedlingCell = new(8, 1, 8);

    public GameSaver Saver { get; }

    private readonly TestTown _testTown = new();
    /// <summary>It never loads a chunk. Only its seed and its changed blocks are saved.</summary>
    private readonly World _world = new() { LoadRadius = 0 };
    private readonly Player _player = new() { Inventory = new Inventory(TestContent.Items) };
    private readonly FirstPersonCamera _camera = new();
    private readonly TimeOfDay _timeOfDay = new();
    private readonly DesignBook _designs = new();
    private readonly Growth _growth;
    private readonly Progression _progression;
    private readonly OldMap _oldMap;
    private readonly FoundNodes _foundNodes;
    private readonly Raccoons _raccoons;
    private readonly Nights _nights;
    private readonly Settlers _settlers;

    private Town Town => _testTown.Town;

    public SavedGame(WorldSave save)
    {
        _growth = new Growth(_testTown.Blocks, _ => false, new SeededRandom(1));
        _progression = new Progression(Progression.LoadStages(), RecipeCatalog.Load().Better, _testTown.Town.CountFor);
        _oldMap = new OldMap(_ => [], _testTown.Blocks);
        _foundNodes = new FoundNodes(_testTown.Blocks, () => _player.Position);
        _raccoons = new Raccoons(_testTown.Blocks, Town.Chests, () => [], new SeededRandom(1));
        _nights = new Nights(Town, _raccoons, _timeOfDay, () => _player.Position);
        _settlers = new Settlers(
            Settlers.Load(),
            TestTown.CreateVillagers(_testTown.Blocks),
            Town,
            WalkGrid.Over(_testTown.Blocks),
            _ => [],
            TestContent.Items,
            new Wardrobe(),
            new SeededRandom(1));
        _testTown.Blocks.Set(MinecartCell, Rails.MinecartKey);
        _world.Start(new TerrainGenerator(1, TestContent.World), WorldEdits.None, Vector3I.Zero, Vector3.Forward);
        Saver = new GameSaver(save, _world, _player, _camera, _timeOfDay, _growth, _testTown.Town, _progression, _designs, _oldMap, _foundNodes, _nights, _settlers);
    }

    /// <summary>Gives every part of the game something new to save.</summary>
    public void Play()
    {
        ItemDefinition bread = TestContent.Items.Get("bread");
        _player.Restore(new PlayerState(new Vector3(1.5f, 2.0f, 3.5f), IsFlyMode: true, Food: 42.0));
        _player.Inventory.Add(bread, 3);
        _camera.HorizontalAngle = 1.25;
        _timeOfDay.Day = 4;
        _nights.ArePeaceful = true;
        VillagerState maud = new(new Vector3I(9, 1, 2), new Vector3I(9, 1, 2), WalkedDistanceTotal: 0.0, Person: new Person("Maud", "teacher", new Outfit("red_hoodie", "red_hoodie", "red_hoodie")));
        _settlers.Restore(new SettlersState(new VillagersState([maud]), Hired: ["teacher"]));
        _testTown.Blocks.Set(SeedlingCell, "apple_seedling");
        _growth.OnBlockChanged(SeedlingCell);
        _progression.FinishStage();
        _oldMap.Restore(new MapMark("Ruined house", new Vector3I(40, 1, 40)));
        _foundNodes.Restore(new Dictionary<Vector3I, string> { [new Vector3I(30, 1, 30)] = "node_iron_pure" });
        BuildingDesign design = new("Home 1", "bed", Vector3I.One, Depth: 0, new Dictionary<Vector3I, BlockType> { [Vector3I.Zero] = BlockRegistry.GetTurned(BlockRegistry.GetByKey("bed"), 1) });
        _designs.Add(design);
        _testTown.AddWorker("Miner");
        Town.Villagers.All[0].IsPinned = true;
        PlayTown(bread, design);
    }

    private void PlayTown(ItemDefinition bread, BuildingDesign design)
    {
        _testTown.Give("bread", 5);
        Town.Minecarts.Find(MinecartCell)!.Load.Add(TestContent.Items.Get("coal"), 7);
        Town.Goals.SetGoal(Town.Goals.Tasks[0], 990);
        Town.Priorities.SetOrder("Miner", [Town.Goals.Tasks[0].Id]);
        Town.Sites.Add(new ConstructionSite(new Vector3I(-10, 1, -10), design));
        Town.Production.AddMade(bread.Id, 8);
        Town.History.Tick(TimeOfDay.DefaultDayLengthSeconds);
        Town.Arrivals.SendAway();
        Town.Recruiter.PlayerBed = new Vector3I(1, 1, 1);
        Town.Casualties.Restore(new Dictionary<Vector3I, string> { [new Vector3I(6, 1, 6)] = "Here lies Tess" });
    }

    /// <summary>Loads a save into this game, in the same order as Main.</summary>
    public void Load(WorldState state)
    {
        Saver.Restore(state);
        Town.Restore(state.Town);
    }

    public void Free()
    {
        _settlers.Met.Free();
        _testTown.Free();
        _world.Free();
        _player.Free();
        _camera.Free();
        _nights.Free();
        _raccoons.Free();
        _timeOfDay.Free();
    }
}
