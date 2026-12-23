using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

/// <summary>A small town on flat ground, with real villagers who really walk.</summary>
[TestSuite]
[RequireGodotRuntime]
public class TownWorkTest
{
    private static readonly Vector3I ChestCell = new(0, 1, 0);
    private static readonly Vector3I BenchCell = new(6, 1, 0);

    private BlockSketch _blocks = null!;
    private Villagers _villagers = null!;
    private Town _town = null!;

    [BeforeTest]
    public void BeforeTest()
    {
        _blocks = new BlockSketch();
        _blocks.Fill(new Vector3I(-25, 0, -25), new Vector3I(25, 0, 25), "grass");
        WalkGrid grid = new(cell => BlockRegistry.GetType(_blocks.GetBlock(cell)).IsSolid, _ => false);
        VillagerSkins skins = VillagerSkins.Load();
        Traits traits = Traits.Load();
        _villagers = new Villagers { VillagerScene = GD.Load<PackedScene>("res://villagers/villager.tscn") };
        _villagers.Setup(grid, _ => true, skins, traits, TestContent.Items);
        _town = new Town(WorldEdits.None, _blocks, grid, _villagers, TestContent.Items, traits, new PeopleMaker(traits, skins, new SeededRandom(1)));
        _blocks.BlockChanged += _town.OnBlockChanged;
        _town.Start(null);
        _blocks.Set(ChestCell, Chests.BlockKey);
    }

    [AfterTest]
    public void AfterTest() => _villagers.Free();

    [TestCase]
    public void AWoodcutterFellsATreeAndPlantsAnother()
    {
        Vector3I log = new(10, 1, 3);
        _blocks.Fill(log, log + 3 * Vector3I.Up, "log");
        _blocks.Fill(log + new Vector3I(-1, 4, -1), log + new Vector3I(1, 4, 1), "leaves");
        AddWorker("Woodcutter");
        TickFor(seconds: 60.0);
        AssertThat(CountStock("log")).IsEqual(4);
        AssertThat(_blocks.GetKey(log)).IsEqual("oak_seedling");
        AssertThat(_blocks.GetKey(log + 4 * Vector3I.Up)).IsEqual("air");
    }

    [TestCase]
    public void AGathererPicksApplesAndLeavesTheTree()
    {
        _blocks.Fill(new Vector3I(8, 4, 3), new Vector3I(10, 4, 3), "apple_leaves");
        AddWorker("Gatherer");
        TickFor(seconds: 40.0);
        AssertThat(CountStock("apple")).IsEqual(3);
        AssertThat(_blocks.GetKey(new Vector3I(9, 4, 3))).IsEqual("picked_apple_leaves");
    }

    [TestCase]
    public void AMinerFillsTheirHandsAtANode()
    {
        Vector3I node = new(9, 1, 3);
        foreach (Vector3I cell in NodeFootprint.GetCells(node))
        {
            _blocks.Set(cell, cell == node ? "node_limestone_normal" : "node_filler");
        }
        AddWorker("Miner");
        TickFor(seconds: 60.0);
        AssertThat(CountStock("limestone")).IsGreaterEqual(8);
    }

    [TestCase]
    public void AChestFarAwayMakesAnOutpost()
    {
        Vector3I outpost = new(0, 1, 90);
        _blocks.Fill(new Vector3I(-3, 0, 25), new Vector3I(3, 0, 95), "grass");
        _blocks.Set(outpost, Chests.BlockKey);
        _blocks.Set(new Vector3I(2, 3, 88), "apple_leaves");
        AddWorker("Gatherer");
        TickFor(seconds: 60.0);
        AssertThat(_town.Chests.Find(outpost)!.CountOf(TestContent.Items.Get("apple"))).IsEqual(1);
    }

    [TestCase]
    public void ACarpenterTurnsLogsIntoPlanksUpToTheGoal()
    {
        _blocks.Set(BenchCell, "carpentry_bench");
        Give("log", 30);
        AddWorker("Carpenter");
        TickFor(seconds: 120.0);
        // Two trips of 8 logs: the first one ends just below the goal of 40.
        AssertThat(CountStock("planks")).IsEqual(64);
        AssertThat(CountStock("log")).IsEqual(14);
    }

    [TestCase]
    public void WheatBecomesFlourThenBread()
    {
        BuildWorkshop(new Vector3I(-12, 1, 6), "millstone");
        BuildWorkshop(new Vector3I(-12, 1, -10), "oven");
        _blocks.Fill(new Vector3I(8, 1, -3), new Vector3I(11, 1, -2), "ripe_wheat");
        foreach (string job in new[] { "Farmer", "Miller", "Baker" })
        {
            AddWorker(job);
        }
        TickFor(seconds: 150.0);
        AssertThat(CountStock("bread")).IsEqual(8);
        AssertThat(_blocks.GetKey(new Vector3I(8, 1, -3))).IsEqual("sown_wheat");
    }

    [TestCase]
    public void AStationNeedsItsBuilding()
    {
        _blocks.Set(BenchCell, "millstone");
        Give("wheat", 10);
        Villager miller = AddWorker("Miller");
        TickFor(seconds: 1.0);
        AssertThat(miller.Worker.Status).IsEqual("No valid mill with a millstone");
    }

    [TestCase]
    public void SomebodyWhoHelpsEverywhereDoesWhatIsMissing()
    {
        _blocks.Set(BenchCell, "carpentry_bench");
        _blocks.Fill(new Vector3I(8, 4, 3), new Vector3I(10, 4, 3), "apple_leaves");
        Give("log", 4);
        AddWorker(Jobs.Any);
        TickFor(seconds: 90.0);
        AssertThat(CountStock("planks")).IsEqual(16);
        AssertThat(CountStock("apple")).IsEqual(3);
    }

    [TestCase]
    public void HungryAndTiredVillagersEatAndSleep()
    {
        _blocks.BuildHome(new Vector3I(-10, 1, 2));
        Give("apple", 10);
        Villager villager = AddWorker(Jobs.None, bed: new Vector3I(-10, 1, 2));
        villager.Worker.Needs.Restore(food: 30.0, rest: 30.0);
        TickFor(seconds: 90.0);
        AssertThat(villager.Worker.Needs.Food).IsGreater(80.0);
        AssertThat(villager.Worker.Needs.Rest).IsGreater(90.0);
        AssertThat(CountStock("apple")).IsEqual(6);
    }

    [TestCase]
    public void SaysWhyThereIsNothingToDo()
    {
        Villager woodcutter = AddWorker("Woodcutter");
        Villager carpenter = AddWorker("Carpenter");
        Villager jobless = AddWorker(Jobs.None);
        TickFor(seconds: 1.0);
        AssertThat(woodcutter.Worker.Status).IsEqual("No tree nearby");
        AssertThat(carpenter.Worker.Status).Contains("carpentry bench");
        AssertThat(jobless.Worker.Status).IsEqual("Waiting for a job");
    }

    [TestCase]
    public void GivesUpWhatCannotBeReached()
    {
        // The only leaves float above a pit.
        _blocks.Fill(new Vector3I(12, 0, -5), new Vector3I(22, 0, 5), "air");
        _blocks.Set(new Vector3I(17, 1, 0), "apple_leaves");
        Villager gatherer = AddWorker("Gatherer");
        TickFor(seconds: 5.0);
        AssertThat(gatherer.Worker.IsBusy).IsFalse();
        AssertThat(gatherer.Worker.Status).IsEqual("No ripe apples nearby");
    }

    [TestCase]
    public void AStuckVillagerIsBroughtHome()
    {
        Vector3I bed = new(-10, 1, 2);
        _blocks.BuildHome(bed);
        foreach (int x in Enumerable.Range(5, 6))
        {
            _blocks.Set(new Vector3I(x, 1, 5), Chests.BlockKey);
        }
        Villager villager = AddWorker("Woodcutter", bed);
        villager.Worker.Load.Add(TestContent.Items.Get("log"), 3);
        // Four walls around them.
        foreach (Vector3I side in new[] { Vector3I.Left, Vector3I.Right, Vector3I.Forward, Vector3I.Back })
        {
            _blocks.Fill(villager.Cell + side, villager.Cell + side + 2 * Vector3I.Up, "stone");
        }
        TickFor(seconds: 60.0);
        AssertThat(CountStock("log")).IsEqual(3);
    }

    [TestCase]
    public void WorkGoesOnAfterASave()
    {
        _town.Goals.SetGoal(_town.Goals.Tasks.Single(task => task.Id == "logs"), 90);
        TownState saved = TownState.Import(Json.ParseString(Json.Stringify(_town.GetState().Export())).AsGodotDictionary());
        AssertThat(saved.Goals!.Goals["logs"]).IsEqual(90);

        AddWorker("Miner");
        VillagersState villagers = VillagersState.Import(Json.ParseString(Json.Stringify(_villagers.GetState().Export())).AsGodotDictionary());
        AssertThat(villagers.Villagers.Single().Worker!.Job).IsEqual("Miner");
    }

    [TestCase]
    public void EveryTaskNamesItemsAndStationsThatExist()
    {
        IReadOnlyList<WorkTask> tasks = StockGoals.LoadTasks();
        AssertThat(tasks.Count).IsGreater(0);
        foreach (WorkTask task in tasks)
        {
            AssertThat(task.OutputItemIds.Length).AppendFailureMessage(task.Id).IsGreater(0);
            AssertThat(task.OutputItemIds.All(itemId => TestContent.Items.Find(itemId) != null)).AppendFailureMessage(task.Id).IsTrue();
            if (task is CraftTask craft)
            {
                AssertThat(BlockRegistry.GetByKey(craft.Station).IsFixture).AppendFailureMessage(task.Id).IsTrue();
                AssertThat(craft.Recipes.All(recipe => task.OutputItemIds.Contains(recipe.OutputItemId))).AppendFailureMessage(task.Id).IsTrue();
            }
        }
    }

    /// <summary>A home with another block instead of its bed.</summary>
    private void BuildWorkshop(Vector3I station, string key)
    {
        _blocks.BuildHome(station);
        _blocks.Set(station, key);
    }

    private Villager AddWorker(string job, Vector3I? bed = null)
    {
        _villagers.Add(new VillagerState(
            new Vector3I(2 + _villagers.Count, 1, 2),
            StrollCenter: new Vector3I(2, 1, 2),
            Person: new Person("Ada", "ordinary", "red_hoodie"),
            Bed: bed,
            Worker: new WorkerState(job, Needs.Max, Needs.Max, [])));
        return _villagers.All[^1];
    }

    private void Give(string itemId, int count) => _town.Chests.Find(ChestCell)!.Add(TestContent.Items.Get(itemId), count);

    private int CountStock(string itemId) => _town.Chests.CountOf(TestContent.Items.Get(itemId));

    private void TickFor(double seconds)
    {
        const double tick = 1.0 / 60.0;
        for (int index = 0; index < seconds / tick; index++)
        {
            _villagers.Tick(tick);
        }
    }
}
