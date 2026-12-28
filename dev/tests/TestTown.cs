using System;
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
    private static readonly string[] Goods = ["logs", "planks", "sawn_planks", "apples", "wheat", "flour", "bread", "limestone", "cut_stone", "iron", "nails"];

    public BlockSketch Blocks { get; } = new();
    public Towns Towns { get; }
    public Town Town => Towns.First;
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
        VillagerSkins skins = VillagerSkins.Load();
        Traits traits = Traits.Load();
        Towns = new Towns(WorldEdits.None, Blocks, grid, CreateVillagers, _ => false, TestContent.Items, traits, new PeopleMaker(traits, skins, new SeededRandom(1)));
        Blocks.BlockChanged += Towns.OnBlockChanged;
        Town.Start(null);
        foreach (WorkTask task in StockGoals.LoadTasks().Where(task => Goods.Contains(task.Id)))
        {
            Town.Goals.SetGoal(task, Goal);
        }
        Blocks.Set(ChestCell, Chests.BlockKey);

        Villagers CreateVillagers()
        {
            Villagers villagers = new() { VillagerScene = GD.Load<PackedScene>("res://villagers/villager.tscn") };
            villagers.Setup(grid, _ => IsLoaded, skins, traits, TestContent.Items);
            return villagers;
        }
    }

    public void Free()
    {
        foreach (Town town in Towns.All)
        {
            town.Villagers.Free();
        }
    }

    public Villager AddWorker(string job, Vector3I? bed = null)
    {
        Villagers.Add(new VillagerState(
            new Vector3I(2 + Villagers.Count, 1, 2),
            StrollCenter: new Vector3I(2, 1, 2),
            Person: new Person("Ada", "ordinary", "red_hoodie"),
            Bed: bed,
            Worker: new WorkerState(job, Needs.Max, Needs.Max, []),
            WalkedDistanceTotal: 0.0));
        return Villagers.All[^1];
    }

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
