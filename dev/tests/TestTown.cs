using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VoxelTown;

/// <summary>A small town on flat ground with one chest and real villagers who walk. Call Free() at the end of the test.</summary>
public class TestTown
{
    public static readonly Vector3I ChestCell = new(0, 1, 0);
    private const double TickSeconds = 1.0 / 60.0;
    /// <summary>The stock goal of each task in Goods. The other tasks have none.</summary>
    private const int Goal = 40;
    private static readonly string[] Goods = ["logs", "planks", "sawn_planks", "apples", "wheat", "flour", "bread", "stone", "cut_stone", "iron", "nails"];

    public BlockSketch Blocks { get; } = new();
    public Town Town { get; }
    public Villagers Villagers => Town.Villagers;
    /// <summary>Whether the land of the town is loaded. Set it to false to act as if the player was far away.</summary>
    public bool IsLoaded { get; set; } = true;
    public Claims Claims => Villagers.Claims;

    public TestTown()
    {
        // The town takes its random seeds from Godot. With a fixed seed, a test does the same thing every time.
        GD.Seed(1);
        Blocks.FillNaturally(new Vector3I(-25, -1, -25), new Vector3I(25, 0, 25), "grass");
        WalkGrid grid = WalkGrid.Over(Blocks);
        Wardrobe wardrobe = new();
        Traits traits = Traits.Load();
        Villagers villagers = CreateVillagers(Blocks, _ => IsLoaded);
        Town = new Town(WorldEdits.None, Blocks, grid, villagers, _ => false, TestContent.Items, traits, new PeopleMaker(traits, wardrobe, new SeededRandom(1)));
        Blocks.BlockChanged += Town.OnBlockChanged;
        foreach (WorkTask task in StockGoals.LoadTasks().Where(task => Goods.Contains(task.Id)))
        {
            Town.Goals.SetGoal(task, Goal);
        }
        Blocks.Set(ChestCell, Chests.BlockKey);
    }

    public void Free() => Villagers.Free();

    /// <summary>An empty crowd of villagers. Call Free() on it at the end of the test.</summary>
    /// <param name="isLoaded">Whether the land around a cell is loaded. Null if it always is.</param>
    public static Villagers CreateVillagers(BlockSketch blocks, Func<Vector3I, bool>? isLoaded = null)
    {
        Villagers villagers = new() { VillagerScene = GD.Load<PackedScene>("res://villagers/villager.tscn") };
        villagers.Setup(WalkGrid.Over(blocks), isLoaded ?? (_ => true), new Wardrobe(), Traits.Load(), TestContent.Items);
        return villagers;
    }

    /// <param name="hasTool">Whether they come with the stone tool that their job needs.</param>
    /// <param name="stars">Their stars in that job.</param>
    public Villager AddWorker(string job, Vector3I? bed = null, bool hasTool = true, int stars = 0)
    {
        Villagers.Add(new VillagerState(
            new Vector3I(2 + Villagers.Count, 1, 2),
            StrollCenter: new Vector3I(2, 1, 2),
            Person: new Person("Ada", "ordinary", new Outfit("red_hoodie", "red_hoodie", "red_hoodie"), new Dictionary<string, int> { [job] = stars }),
            Bed: bed,
            Worker: new WorkerState([job], Needs.Max, Needs.Max, [], ToolId: hasTool ? FindBasicTool(job) : null),
            WalkedDistanceTotal: 0.0));
        return Villagers.All[^1];
    }

    private static string? FindBasicTool(string job) => job switch
    {
        "Woodcutter" => "stone_axe",
        "Miner" => "stone_pickaxe",
        _ => null,
    };

    public void Give(string itemId, int count) => Town.Chests.Find(ChestCell)!.Add(TestContent.Items.Get(itemId), count);

    public int CountStock(string itemId) => Town.Chests.CountOf(TestContent.Items.Get(itemId));

    public void TickFor(double seconds) => TickUntil(() => false, seconds);

    public void TickUntil(Func<bool> isDone, double maxSeconds)
    {
        for (int index = 0; index < maxSeconds / TickSeconds && !isDone(); index++)
        {
            Villagers.Tick(TickSeconds);
        }
    }
}
