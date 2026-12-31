using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>
/// A small working town on flat ground, without a world. It is used to look at the
/// screens with realistic content.
/// </summary>
public class SampleTown
{
    public static readonly Vector3I TradeCounter = new(-10, 1, 0);
    public static readonly Vector3I Chest = new(0, 1, 0);
    public static readonly Vector3I Millstone = new(-10, 1, 10);
    /// <summary>The bed of a home that has no door.</summary>
    public static readonly Vector3I UnfinishedBed = new(-10, 1, 20);

    public static readonly Vector3I FinishedBed = GetBed(0);

    private const int HomeCount = 9;
    private const int MetersBetweenHomes = 8;
    private const int TasksWithGoal = 6;

    private static readonly Dictionary<string, int> Stock = new()
    {
        ["log"] = 34,
        ["birch_log"] = 12,
        ["planks"] = 18,
        ["apple"] = 26,
        ["stone"] = 40,
        ["wheat"] = 9,
        ["flour"] = 3,
    };

    private static readonly (string ItemId, int Made, int Used)[] LastDay =
    [
        ("log", 38, 12), ("planks", 48, 30), ("wheat", 24, 32), ("flour", 16, 16), ("bread", 8, 12), ("apple", 6, 9),
    ];

    private static readonly Dictionary<string, int> Bag = new()
    {
        ["stone_axe"] = 1,
        ["stone_pickaxe"] = 1,
        ["log"] = 24,
        ["planks"] = 160,
        ["apple"] = 6,
        ["fiber"] = 14,
        ["wheat_seeds"] = 11,
        ["stone"] = 100,
        ["door"] = 2,
        ["iron_ore"] = 37,
        ["coal"] = 12,
        ["dirt"] = 64,
    };

    public ItemCatalog Items { get; } = ItemCatalog.Load();
    public BlockSketch Blocks { get; } = new();
    public Inventory Inventory { get; }
    public Villagers Villagers { get; }
    public Town Town { get; }
    /// <summary>One settler who waits for their goods.</summary>
    public Settlers Settlers { get; }
    public Progression Progression { get; }

    private readonly PeopleMaker _peopleMaker;

    /// <param name="villagerCount">How many villagers live there. If there aren't enough beds, some of them have no home.</param>
    public SampleTown(int villagerCount)
    {
        BlockSketch blocks = Blocks;
        blocks.Fill(new Vector3I(-25, 0, -25), new Vector3I(75, 0, 30), "grass");
        WalkGrid grid = WalkGrid.Over(blocks);
        Wardrobe wardrobe = new();
        Traits traits = Traits.Load();
        _peopleMaker = new PeopleMaker(traits, wardrobe, new SeededRandom(1));
        Villagers = CreateVillagers();
        Town = new Town(WorldEdits.None, blocks, grid, Villagers, _ => false, Items, traits, _peopleMaker);
        blocks.BlockChanged += Town.OnBlockChanged;
        Progression = new Progression(Progression.LoadStages(), RecipeCatalog.Load().Better, Town.CountFor);
        Inventory = new Inventory(Items);

        Settlers = new Settlers(Settlers.Load(), CreateVillagers(), Town, grid, _ => [], Items, wardrobe, new SeededRandom(1));
        Person miller = _peopleMaker.Make(TraitKind.Ordinary, []) with { Name = "Berthe", TraitId = "old_miller" };
        Settlers.Met.Add(new VillagerState(new Vector3I(2, 1, -10), StrollCenter: new Vector3I(2, 1, -10), Person: miller, WalkedDistanceTotal: 0.0));

        Build(blocks);
        AddVillagers(villagerCount);
        foreach (Villager _ in Villagers.All)
        {
            Town.HomeLife.Tick();
        }
        foreach ((string itemId, int count) in Stock)
        {
            Town.Chests.Find(Chest)!.Add(Items.Get(itemId), count);
        }
        foreach ((string itemId, int made, int used) in LastDay)
        {
            Town.Production.AddMade(itemId, made);
            Town.Production.AddUsed(itemId, used);
        }
        foreach ((string itemId, int count) in Bag)
        {
            Inventory.Add(Items.Get(itemId), count);
        }

        Villagers CreateVillagers()
        {
            Villagers villagers = new() { VillagerScene = GD.Load<PackedScene>("res://villagers/villager.tscn") };
            villagers.Setup(grid, _ => true, wardrobe, traits, Items);
            return villagers;
        }
    }

    private static void Build(BlockSketch blocks)
    {
        blocks.Set(Chest, Chests.BlockKey);
        blocks.Set(new Vector3I(4, 1, 0), "carpentry_bench");
        foreach (int home in Enumerable.Range(0, HomeCount))
        {
            blocks.BuildHome(GetBed(home));
        }
        BuildWorkshop(blocks, TradeCounter, "trade_counter");
        BuildWorkshop(blocks, Millstone, "millstone");
        blocks.Set(Millstone + new Vector3I(1, 0, 1), "oven");
        BuildWorkshop(blocks, UnfinishedBed, "bed");
        blocks.Set(UnfinishedBed + new Vector3I(1, 0, -1), "planks");
        blocks.Set(UnfinishedBed + new Vector3I(1, 1, -1), "planks");
    }

    /// <summary>Builds a workshop, which is a home with another special block in place of the bed.</summary>
    private static void BuildWorkshop(BlockSketch blocks, Vector3I position, string specialBlock)
    {
        blocks.BuildHome(position, specialBlock);
    }

    private static Vector3I GetBed(int home) => new(home * MetersBetweenHomes, 1, 10);

    /// <summary>Makes up newcomers who wait for an answer at the trade counter.</summary>
    public IReadOnlyList<Person> MakeGroup(int size) => Enumerable.Range(0, size).Select(MakePerson).ToList();

    private Person MakePerson(int index) => _peopleMaker.Make((TraitKind)(index % 3), Villagers.All.Select(villager => villager.Person.Name));

    private void AddVillagers(int count)
    {
        foreach (WorkTask task in Town.Goals.Tasks.Take(TasksWithGoal))
        {
            Town.Goals.SetGoal(task, 40);
        }
        IReadOnlyList<string> jobs = Town.Goals.Jobs;
        foreach (int index in Enumerable.Range(0, count))
        {
            Person person = MakePerson(index);
            Vector3I? bed = index < HomeCount ? GetBed(index) : null;
            WorkerState worker = new([jobs[index % jobs.Count]], Food: 95.0 - 7 * index % 90, Rest: 30.0 + 11 * index % 70, Load: [], ToolId: index % 4 == 1 ? "iron_axe" : null, WeaponId: "club");
            Vector3I cell = new(index % 20, 1, 4);
            Villagers.Add(new VillagerState(cell, StrollCenter: cell, Person: person, Bed: bed, Worker: worker, WalkedDistanceTotal: 0.0));
        }
    }
}
