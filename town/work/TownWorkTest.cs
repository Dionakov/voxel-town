using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class TownWorkTest
{
    private static readonly Vector3I BenchCell = new(6, 1, 0);

    private static readonly Vector3I TreeOffset = new(5, 0, 5);

    private TestTown _town = null!;

    [BeforeTest]
    public void BeforeTest() => _town = new TestTown();

    [AfterTest]
    public void AfterTest() => _town.Free();

    [TestCase]
    public void EverybodyGetsATurnInABigTown()
    {
        List<Villager> crowd = Enumerable.Range(0, 180).Select(_ => _town.AddWorker(Jobs.Builder)).ToList();
        _town.TickFor(seconds: 4.0);
        AssertThat(crowd.Count(villager => villager.Worker.Status != "Nothing to build")).IsEqual(0);
    }

    [TestCase]
    public void NobodyClimbsOnAChestToReachTheBenchBesideIt()
    {
        _town.Blocks.Set(BenchCell, "carpentry_bench");
        _town.Blocks.Set(BenchCell + Vector3I.Left, Chests.BlockKey);
        _town.Give("log", 20);
        Villager carpenter = _town.AddWorker("Carpenter");
        bool hasClimbed = false;
        _town.TickUntil(() => (hasClimbed |= carpenter.Worker.Walker.Cell.Y > 1) || _town.CountStock("planks") > 0, maxSeconds: 60.0);
        AssertThat(hasClimbed).IsFalse();
        AssertThat(_town.CountStock("planks")).IsGreater(0);
    }

    [TestCase]
    public void AWoodcutterPlantsAnotherTreeOfTheSameKind()
    {
        Vector3I oak = new(10, 1, 3);
        Vector3I appleTree = oak + 8 * Vector3I.Right;
        PlantTree(oak);
        PlantTree(appleTree, leaves: "apple_leaves");
        Villager woodcutter = _town.AddWorker("Woodcutter");
        _town.TickFor(seconds: 90.0);
        AssertThat(_town.CountStock("log")).IsEqual(8);
        AssertThat(_town.Blocks.GetKey(oak)).IsEqual("oak_seedling");
        AssertThat(_town.Blocks.GetKey(appleTree)).IsEqual("apple_seedling");
        AssertThat(_town.Blocks.GetKey(oak + 4 * Vector3I.Up)).IsEqual("air");
        AssertThat(woodcutter.Worker.Status).IsEqual("Waiting for the trees to grow");
    }

    [TestCase]
    public void AWoodcutterReplantsEvenWhenTheChestsAreFullOfSeeds()
    {
        Vector3I log = new(10, 1, 3);
        PlantTree(log);
        _town.Give("tree_seeds", StockGoals.MaxByproducts);
        _town.AddWorker("Woodcutter");
        _town.TickFor(seconds: 60.0);
        AssertThat(_town.Blocks.GetKey(log)).IsEqual("oak_seedling");
        AssertThat(_town.CountStock("tree_seeds")).IsEqual(StockGoals.MaxByproducts);
    }

    [TestCase]
    public void TreesInAFieldHaveRoomBetweenThem()
    {
        _town.Blocks.Fill(new Vector3I(6, 0, -5), new Vector3I(12, 0, 5), "apple_farmland");
        _town.Give("apple_seeds", 20);
        _town.AddWorker("Gatherer");
        _town.TickFor(seconds: 90.0);
        Vector3I[] planted = BlockSketch.ListBox(new Vector3I(-25, 1, -25), new Vector3I(25, 1, 25)).Where(cell => _town.Blocks.GetKey(cell) == "apple_seedling").ToArray();
        AssertThat(planted.Length).IsGreater(2);
        AssertThat(planted.All(cell => planted.All(other => other == cell || (other - cell).LengthSquared() >= 25))).IsTrue();
        AssertThat(_town.CountStock("apple_seeds")).AppendFailureMessage("the other seeds go back").IsEqual(20 - planted.Length);
    }

    [TestCase]
    public void AFarmerFillsAFieldWithItsCrop()
    {
        Vector3I first = new(8, 0, -3);
        Vector3I last = new(11, 0, -1);
        _town.Blocks.Fill(first, last, "wheat_farmland");
        _town.Blocks.Set(new Vector3I(8, 0, 4), "farmland");
        _town.Blocks.Set(first + Vector3I.Up, "ripe_wheat");
        _town.Give("wheat_seeds", 20);
        _town.AddWorker("Farmer");
        _town.TickFor(seconds: 60.0);
        AssertThat(BlockSketch.ListBox(first + Vector3I.Up, last + Vector3I.Up).Select(cell => _town.Blocks.GetKey(cell).ToString()).Distinct()).ContainsExactly("sown_wheat");
        AssertThat(_town.CountStock("wheat")).IsEqual(1);
        AssertThat(_town.Blocks.GetKey(new Vector3I(8, 1, 4))).AppendFailureMessage("no crop chosen").IsEqual("air");
    }

    [TestCase]
    public void WheatIsNotSownAgainInAFieldWithAnotherCrop()
    {
        Vector3I plant = new(8, 1, -3);
        _town.Blocks.Set(plant + Vector3I.Down, "apple_farmland");
        _town.Blocks.Set(plant, "ripe_wheat");
        _town.AddWorker("Farmer");
        _town.TickFor(seconds: 30.0);
        AssertThat(_town.CountStock("wheat")).IsEqual(1);
        AssertThat(_town.Blocks.GetKey(plant)).IsEqual("air");
    }

    [TestCase]
    public void AMinerSaysWhereToPutAChest()
    {
        Villager miner = _town.AddWorker("Miner");
        _town.TickFor(seconds: 3.0);
        AssertThat(miner.Worker.Status).IsEqual("No stone node within 48 blocks of a chest. Put a chest beside one");
    }

    [TestCase]
    public void FiberDoesNotFillTheChests()
    {
        _town.Give("fiber", 100);
        Vector3I log = new(10, 1, 3);
        _town.Blocks.Fill(log, log + 3 * Vector3I.Up, "log");
        _town.Blocks.Fill(log + new Vector3I(-2, 4, -2), log + new Vector3I(2, 5, 2), "leaves");
        _town.AddWorker("Woodcutter");
        _town.TickFor(seconds: 60.0);
        AssertThat(_town.CountStock("log")).IsEqual(4);
        AssertThat(_town.CountStock("fiber")).IsEqual(100);
    }

    [TestCase]
    public void AGathererPicksApplesAndLeavesTheTree()
    {
        _town.Blocks.Fill(new Vector3I(8, 4, 1), new Vector3I(10, 4, 4), "apple_leaves");
        _town.AddWorker("Gatherer");
        _town.TickFor(seconds: 90.0);
        AssertThat(_town.CountStock("apple")).IsBetween(1, 12);
        AssertThat(_town.Blocks.GetKey(new Vector3I(9, 4, 3))).IsEqual("picked_apple_leaves");
    }

    [TestCase]
    public void AMinerFillsTheirHandsAtANode()
    {
        Vector3I node = new(9, 1, 3);
        foreach (Vector3I cell in NodeFootprint.GetCells(node))
        {
            _town.Blocks.Set(cell, cell == node ? "node_stone_normal" : "node_filler");
        }
        _town.AddWorker("Miner");
        _town.TickFor(seconds: 60.0);
        AssertThat(_town.CountStock("stone")).IsGreaterEqual(8);
    }

    [TestCase]
    public void SomebodyKnowsWhatTheyWorkOnAndWhyNotOnSomethingElse()
    {
        _town.Blocks.Set(new Vector3I(9, 4, 3), "apple_leaves");
        Villager helper = _town.AddWorker(Jobs.Any);
        _town.TickFor(seconds: 1.0);
        AssertThat(helper.Worker.DutyId).IsEqual("apples");
        AssertThat(helper.Worker.Obstacles["logs"]).IsEqual("No tree nearby. Plant tree seeds on grass or dirt");
        helper.Worker.ChangeJob("Carpenter");
        _town.TickFor(seconds: 1.0);
        AssertThat(helper.Worker.DutyId == null).IsTrue();
    }

    [TestCase]
    public void AChestFarAwayMakesAnOutpost()
    {
        Vector3I outpost = new(0, 1, 90);
        _town.Blocks.Fill(new Vector3I(-3, 0, 25), new Vector3I(3, 0, 95), "grass");
        _town.Blocks.Set(outpost, Chests.BlockKey);
        _town.Blocks.Fill(new Vector3I(1, 3, 86), new Vector3I(3, 3, 89), "apple_leaves");
        _town.AddWorker("Gatherer");
        _town.TickFor(seconds: 120.0);
        AssertThat(_town.Town.Chests.Find(outpost)!.CountOf(TestContent.Items.Get("apple"))).IsBetween(1, 12);
    }

    [TestCase]
    public void ACarrierWaitsForTheLandAroundTheChest()
    {
        Vector3I chest = new(20, 1, 2);
        Vector3I chunk = WorldCoords.BlockToChunk(chest);
        _town.Blocks.Set(TestTown.ChestCell, "air");
        _town.Blocks.Set(chest, Chests.BlockKey);
        Villager carrier = _town.AddWorker(Jobs.None);
        carrier.Worker.Load.Add(TestContent.Items.Get("log"), 2);
        _town.Blocks.UnloadedChunks.Add(chunk);
        _town.TickFor(seconds: 5.0);
        AssertThat(carrier.Worker.Status).IsEqual("Waiting for the land around the chest");

        _town.Blocks.UnloadedChunks.Remove(chunk);
        _town.TickFor(seconds: 20.0);
        AssertThat(_town.CountStock("log")).IsEqual(2);
    }

    [TestCase]
    public void ACarrierOnlyBringsWhatAChestAccepts()
    {
        Vector3I farChest = TestTown.ChestCell + new Vector3I(6, 0, 0);
        ItemDefinition log = TestContent.Items.Get("log");
        _town.Town.Chests.Find(TestTown.ChestCell)!.AcceptedKinds = [TestContent.Items.Get("wheat")];
        Villager carrier = _town.AddWorker(Jobs.None);
        carrier.Worker.Load.Add(log, 2);
        carrier.Worker.Load.Add(TestContent.Items.Get("wheat"), 2);
        _town.TickFor(seconds: 20.0);
        AssertThat(_town.CountStock("wheat")).IsEqual(2);
        AssertThat(_town.CountStock("log")).IsEqual(0);
        AssertThat(carrier.Worker.Status).IsEqual("No chest accepts log");
        _town.Blocks.Set(farChest, Chests.BlockKey);
        _town.TickFor(seconds: 20.0);
        AssertThat(_town.Town.Chests.Find(farChest)!.CountOf(log)).IsEqual(2);
    }

    [TestCase]
    public void ACarrierSaysWhyNoChestWillDo()
    {
        _town.Give("dirt", Chest.Capacity);
        Villager carrier = _town.AddWorker(Jobs.None);
        carrier.Worker.Load.Add(TestContent.Items.Get("log"), 2);
        _town.TickFor(seconds: 1.0);
        AssertThat(carrier.Worker.Status).IsEqual("Every chest is full");
        _town.Blocks.Set(TestTown.ChestCell, "air");
        _town.TickFor(seconds: 3.0);
        AssertThat(carrier.Worker.Status).IsEqual("Needs a chest to put things in");
    }

    [TestCase]
    public void ACarrierWhoFindsNoRoomStillEatsAndSleeps()
    {
        _town.Blocks.BuildHome(new Vector3I(-10, 1, 2));
        _town.Give("apple", 4);
        _town.Give("dirt", Chest.Capacity - 4);
        Villager carrier = _town.AddWorker(Jobs.None, bed: new Vector3I(-10, 1, 2));
        carrier.Worker.Needs.Restore(food: 30.0, rest: 30.0);
        carrier.Worker.Load.Add(TestContent.Items.Get("log"), 8);
        _town.TickFor(seconds: 90.0);
        AssertThat(carrier.Worker.Needs.Food).IsGreater(70.0);
        AssertThat(carrier.Worker.Needs.Rest).IsGreater(90.0);
    }

    [TestCase]
    public void ABetterRecipeIsUsedOnceItIsKnown()
    {
        _town.Blocks.Set(new Vector3I(3, 1, 0), "carpentry_bench");
        _town.Give("log", 1);
        _town.Town.Goals.IsRecipeUnlocked = _ => true;
        _town.AddWorker("Carpenter");
        _town.TickFor(30.0);
        AssertThat(_town.CountStock("planks")).IsEqual(10);
    }

    [TestCase]
    public void ACarpenterTurnsLogsIntoPlanksUpToTheGoal()
    {
        _town.Blocks.Set(BenchCell, "carpentry_bench");
        _town.Give("log", 30);
        _town.AddWorker("Carpenter");
        _town.TickFor(seconds: 120.0);
        AssertThat(_town.CountStock("planks")).IsEqual(40);
        AssertThat(_town.CountStock("log")).IsEqual(25);
    }

    [TestCase]
    public void WheatBecomesFlourThenBread()
    {
        BuildWorkshop(new Vector3I(-12, 1, 6), "millstone");
        BuildWorkshop(new Vector3I(-12, 1, -10), "oven");
        _town.Blocks.Fill(new Vector3I(8, 1, -3), new Vector3I(11, 1, -2), "ripe_wheat");
        foreach (string job in new[] { "Farmer", "Miller", "Baker" })
        {
            _town.AddWorker(job);
        }
        _town.TickFor(seconds: 330.0);
        AssertThat(_town.CountStock("bread")).IsEqual(8);
        AssertThat(_town.Blocks.GetKey(new Vector3I(8, 1, -3))).IsEqual("sown_wheat");
        AssertThat(_town.Town.Production.CountMade("bread")).IsEqual(8);
        AssertThat(_town.Town.Production.CountMade("wheat")).IsEqual(8);
        AssertThat(_town.Town.Production.CountUsed("wheat")).IsEqual(8);
    }

    [TestCase]
    public void ABakerWithACartOfFlourStopsToEat()
    {
        _town.Blocks.Set(new Vector3I(6, 1, 0), "oven");
        _town.Give("hand_cart", 1);
        _town.Give("flour", 100);
        _town.Give("bread", 10);
        _town.Town.Goals.SetGoal(_town.Town.Goals.Tasks.Single(task => task.Id == "bread"), 100);
        Villager baker = _town.AddWorker("Baker");
        baker.Worker.Needs.Restore(food: Needs.SeekLevel + 5.0, rest: Needs.Max);
        _town.TickUntil(() => baker.Worker.Needs.Food < Needs.SlowLevel, maxSeconds: 900.0);
        AssertThat(baker.Worker.Needs.Food).IsGreater(Needs.SlowLevel);
        AssertThat(_town.Town.Production.CountMade("bread")).IsGreater(20);
    }

    [TestCase]
    public void ASmithTurnsOreIntoIronThenAHammerForThemselves()
    {
        BuildWorkshop(new Vector3I(-12, 1, 6), "furnace");
        _town.Blocks.Set(new Vector3I(-11, 1, 8), "anvil");
        _town.Give("iron_ore", 40);
        _town.Give("coal", 20);
        _town.Give("planks", 8);
        _town.Town.Goals.SetGoal(_town.Town.Goals.Tasks.Single(task => task.Id == "iron_hammer"), 1);
        Villager smith = _town.AddWorker("Smith");
        _town.TickUntil(() => smith.Worker.Tool != null, maxSeconds: 300.0);
        AssertThat(smith.Worker.GetToolSpeed(ToolKind.Hammer)).IsEqual(2.0);
        AssertThat(_town.Town.Production.CountMade("iron")).IsGreater(0);
    }

    [TestCase]
    public void ASmithWithACartMakesOnlyTheToolThatIsMissing()
    {
        _town.Blocks.Set(new Vector3I(6, 1, 0), "furnace");
        _town.Blocks.Set(new Vector3I(8, 1, 0), "anvil");
        _town.Give("iron", 40);
        _town.Give("planks", 40);
        _town.Give("hand_cart", 1);
        _town.Give("iron_hammer", 1);
        _town.Town.Goals.SetGoal(_town.Town.Goals.Tasks.Single(task => task.Id == "iron_hoe"), 1);
        _town.AddWorker("Smith");
        _town.TickUntil(() => _town.CountStock("iron_hoe") > 0, maxSeconds: 120.0);
        AssertThat(_town.CountStock("iron_hoe")).IsEqual(1);
    }

    [TestCase]
    public void AFurnaceNeedsAnAnvilNearby()
    {
        Villager smith = _town.AddWorker("Smith");
        _town.TickFor(seconds: 1.0);
        AssertThat(smith.Worker.Status).IsEqual("No furnace");
        _town.Blocks.Set(BenchCell, "furnace");
        _town.TickFor(seconds: 10.0);
        AssertThat(smith.Worker.Status).IsEqual("The furnace isn't ready: use it to see what is missing");
    }

    [TestCase]
    public void AMillerWorksOutside()
    {
        _town.Blocks.Set(BenchCell, "millstone");
        _town.Give("wheat", 10);
        Villager miller = _town.AddWorker("Miller");
        _town.TickFor(seconds: 1.0);
        AssertThat(miller.Worker.Status).IsEqual("Making flour");
    }

    [TestCase]
    public void SomebodyWhoHelpsEverywhereDoesWhatIsMissing()
    {
        _town.Blocks.Set(BenchCell, "carpentry_bench");
        _town.Blocks.Fill(new Vector3I(8, 4, 1), new Vector3I(10, 4, 4), "apple_leaves");
        _town.Give("log", 4);
        _town.AddWorker(Jobs.Any);
        _town.TickFor(seconds: 150.0);
        AssertThat(_town.CountStock("planks")).IsEqual(32);
        AssertThat(_town.CountStock("apple")).IsBetween(1, 12);
    }

    [TestCase]
    public void OneVillagerDoesTheWholeBreadChain()
    {
        BuildWorkshop(new Vector3I(-12, 1, 6), "millstone");
        BuildWorkshop(new Vector3I(-12, 1, -10), "oven");
        _town.Blocks.Fill(new Vector3I(8, 1, -3), new Vector3I(9, 1, -2), "ripe_wheat");
        Worker worker = _town.AddWorker("Farmer").Worker;
        worker.SetJob("Miller", isOn: true);
        worker.SetJob("Baker", isOn: true);
        _town.TickUntil(() => _town.CountStock("bread") > 0, maxSeconds: 600.0);
        AssertThat(_town.CountStock("bread")).IsGreater(0);
        AssertThat(worker.Jobs).ContainsExactly("Farmer", "Miller", "Baker");
        AssertThat(worker.Job).IsEqual("Baker");
    }

    [TestCase]
    public void ABuilderWithoutASiteDoesTheirOtherJob()
    {
        _town.Blocks.Set(BenchCell, "carpentry_bench");
        _town.Give("log", 4);
        Worker worker = _town.AddWorker(Jobs.Builder).Worker;
        worker.SetJob("Carpenter", isOn: true);
        _town.TickUntil(() => _town.CountStock("planks") > 0, maxSeconds: 60.0);
        AssertThat(_town.CountStock("planks")).IsGreater(0);
    }

    [TestCase]
    public void HungryAndTiredVillagersEatAndSleep()
    {
        _town.Blocks.BuildHome(new Vector3I(-10, 1, 2));
        _town.Give("apple", 10);
        Villager villager = _town.AddWorker(Jobs.None, bed: new Vector3I(-10, 1, 2));
        villager.Worker.Needs.Restore(food: 30.0, rest: 30.0);
        _town.TickFor(seconds: 90.0);
        AssertThat(villager.Worker.Needs.Food).IsGreater(70.0);
        AssertThat(villager.Worker.Needs.Rest).IsGreater(90.0);
        AssertThat(_town.CountStock("apple")).IsEqual(6);
        AssertThat(_town.Town.Production.CountUsed("apple")).IsEqual(4);
    }

    [TestCase]
    public void NobodyFellsATreeWithoutAnAxe()
    {
        Vector3I trunk = new(10, 1, 3);
        PlantTree(trunk);
        Villager woodcutter = _town.AddWorker("Woodcutter", hasTool: false);
        _town.TickFor(seconds: 5.0);
        AssertThat(woodcutter.Worker.Status).IsEqual("No axe in the chests: make one at a carpentry bench");
        AssertThat(_town.Blocks.GetKey(trunk)).IsEqual("log");

        _town.Give("stone_axe", 1);
        _town.TickFor(seconds: 30.0);
        AssertThat(_town.CountStock("log")).IsGreater(0);
        AssertThat(_town.Town.CountFor(new Goal { Kind = GoalKind.VillagersWithTool })).AppendFailureMessage("a stone tool doesn't count").IsEqual(0);
    }

    [TestCase]
    public void AWorkerTakesTheToolOfTheirJobAndGivesItBack()
    {
        _town.Give("steel_pickaxe", 1);
        Villager miner = _town.AddWorker("Miner");
        _town.TickFor(seconds: 10.0);
        AssertThat(miner.Worker.Tool?.DisplayName).IsEqual(TestContent.Items.Get("steel_pickaxe").DisplayName);
        AssertThat(miner.Worker.GetToolSpeed(ToolKind.Pickaxe)).IsEqual(4.0);
        AssertThat(_town.CountStock("steel_pickaxe")).IsEqual(0);
        WorkerState saved = TestSave.Reload(miner.Worker.GetState());
        AssertThat(saved.ToolId).IsEqual("steel_pickaxe");

        miner.Worker.ChangeJob("Gatherer");
        _town.TickFor(seconds: 10.0);
        AssertThat(miner.Worker.Tool).IsNull();
        AssertThat(_town.CountStock("steel_pickaxe")).IsEqual(1);
    }

    [TestCase]
    public void ABedCanBeReachedBesideThePillow()
    {
        Vector3I bed = new(-10, 1, 2);
        foreach (Vector3I side in new[] { Vector3I.Left, Vector3I.Right, Vector3I.Back })
        {
            _town.Blocks.Fill(bed + side, bed + side + 2 * Vector3I.Up, "planks");
        }
        PairedBlocks.Place(_town.Blocks, bed, BlockRegistry.GetByKey("bed"));
        Villager villager = _town.AddWorker(Jobs.None, bed: bed);
        villager.Worker.Needs.Restore(food: 100.0, rest: 30.0);
        _town.TickFor(seconds: 80.0);
        AssertThat(villager.Worker.Needs.Rest).IsGreater(30.0);
    }

    [TestCase]
    public void SomebodyWithACartCarriesMore()
    {
        ItemDefinition cart = new() { Id = "test_cart", DisplayName = "Cart", CartCapacity = 16 };
        _town.Town.Chests.Find(TestTown.ChestCell)!.Add(cart, 1);
        _town.Blocks.Set(BenchCell, "carpentry_bench");
        _town.Give("log", 30);
        _town.Town.Goals.SetGoal(_town.Town.Goals.Tasks.Single(task => task.Id == "planks"), 200);
        Villager carpenter = _town.AddWorker("Carpenter");
        _town.TickUntil(() => _town.CountStock("log") == 6, maxSeconds: 30.0);
        AssertThat(carpenter.Worker.Load.Capacity).IsEqual(24);
        AssertThat(_town.CountStock("log")).IsEqual(6);

        carpenter.Worker.ChangeJob(Jobs.None);
        _town.TickFor(seconds: 10.0);
        AssertThat(carpenter.Worker.Load.Capacity).IsEqual(8);
        AssertThat(_town.Town.Chests.CountOf(cart)).IsEqual(1);
    }

    [TestCase]
    public void AVillagerWithoutAStockGoalSaysSo()
    {
        WorkTask logs = _town.Town.Goals.Tasks.Single(task => task.Id == "logs");
        _town.Town.Goals.SetGoal(logs, 0);
        Villager woodcutter = _town.AddWorker(logs.Job);
        _town.TickFor(seconds: 1.0);
        AssertThat(woodcutter.Worker.Status).IsEqual("No stock goal for this job");
    }

    [TestCase]
    public void NobodyMakesWhatIsNotUnlockedYet()
    {
        AssertThat(_town.Town.Goals.Jobs.Contains("Smith")).IsTrue();
        _town.Town.Goals.IsRecipeUnlocked = recipe => recipe.OutputItemId == "planks";
        AssertThat(_town.Town.Goals.Jobs.Contains("Smith")).IsFalse();
        AssertThat(_town.Town.Goals.Tasks.Any(task => task.Id == "planks")).IsTrue();
        AssertThat(_town.Town.Priorities.ListDuties().Where(duty => duty.Job == "Smith")).IsEmpty();
    }

    [TestCase]
    public void SaysWhyThereIsNothingToDo()
    {
        Villager woodcutter = _town.AddWorker("Woodcutter");
        Villager carpenter = _town.AddWorker("Carpenter");
        Villager jobless = _town.AddWorker(Jobs.None);
        _town.TickFor(seconds: 1.0);
        AssertThat(woodcutter.Worker.Status).IsEqual("No tree nearby. Plant tree seeds on grass or dirt");
        AssertThat(carpenter.Worker.Status).Contains("carpentry bench");
        AssertThat(jobless.Worker.Status).IsEqual("Waiting for a job");
    }

    [TestCase]
    public void WhatSomebodyMadeStaysInTheSave()
    {
        _town.Blocks.Set(BenchCell, "carpentry_bench");
        _town.Give("log", 2);
        Worker carpenter = _town.AddWorker("Carpenter").Worker;
        carpenter.AddBuilt();
        _town.TickUntil(() => _town.CountStock("planks") > 0, maxSeconds: 60.0);
        WorkerState saved = TestSave.Reload(carpenter.GetState());
        AssertThat(saved.Made!["planks"]).IsEqual(_town.CountStock("planks"));
        AssertThat(saved.BlocksBuilt).IsEqual(1);
    }

    [TestCase]
    public void AWoodcutterWaitsForSeedlings()
    {
        _town.Blocks.Set(new Vector3I(10, 1, 10), "oak_seedling");
        Villager woodcutter = _town.AddWorker("Woodcutter");
        _town.TickFor(seconds: 1.0);
        AssertThat(woodcutter.Worker.Status).IsEqual("Waiting for the trees to grow");
    }

    [TestCase]
    public void SaysWhichIngredientIsMissing()
    {
        BuildWorkshop(new Vector3I(-12, 1, 6), "furnace");
        _town.Blocks.Set(new Vector3I(-11, 1, 8), "anvil");
        foreach (WorkTask task in _town.Town.Goals.Tasks.Where(task => task.Job == "Smith" && task.Id != "iron"))
        {
            _town.Town.Goals.SetGoal(task, 0);
        }
        WorkTask mining = _town.Town.Goals.Tasks.Single(task => task.Id == "iron_ore");
        _town.Give("coal", 10);
        Worker smith = _town.AddWorker("Smith").Worker;
        _town.TickFor(seconds: 1.0);
        AssertThat(smith.Status).IsEqual("No iron ore (stock goal 0) in the chests");
        _town.Town.Goals.SetGoal(mining, 10);
        _town.TickFor(seconds: 3.0);
        AssertThat(smith.Status).IsEqual("No iron ore in the chests");
        _town.Give("iron_ore", 1);
        _town.TickFor(seconds: 3.0);
        AssertThat(smith.Status).IsEqual("Not enough iron ore in the chests");
    }

    [TestCase]
    public void GivesUpWhatCannotBeReached()
    {
        // The only leaves float above a pit.
        _town.Blocks.Fill(new Vector3I(12, -1, -5), new Vector3I(22, 0, 5), "air");
        _town.Blocks.Set(new Vector3I(17, 1, 0), "apple_leaves");
        Villager gatherer = _town.AddWorker("Gatherer");
        _town.TickFor(seconds: 5.0);
        AssertThat(gatherer.Worker.IsBusy).IsFalse();
        AssertThat(gatherer.Worker.Status).IsEqual("No ripe apples nearby");
    }

    [TestCase]
    public void AStuckVillagerIsBroughtHome()
    {
        Vector3I bed = new(-10, 1, 2);
        _town.Blocks.BuildHome(bed);
        foreach (int x in Enumerable.Range(5, 6))
        {
            _town.Blocks.Set(new Vector3I(x, 1, 5), Chests.BlockKey);
        }
        Villager villager = _town.AddWorker("Woodcutter", bed);
        villager.Worker.Load.Add(TestContent.Items.Get("log"), 3);
        // Four walls around them.
        foreach (Vector3I side in new[] { Vector3I.Left, Vector3I.Right, Vector3I.Forward, Vector3I.Back })
        {
            _town.Blocks.Fill(villager.Cell + side, villager.Cell + side + 2 * Vector3I.Up, "stone");
        }
        _town.TickFor(seconds: 60.0);
        AssertThat(_town.CountStock("log")).IsEqual(3);
    }

    [TestCase("Carpenter")]
    [TestCase(Jobs.Any)]
    public void OnlyTheWorkItselfIsPractice(string job)
    {
        _town.Blocks.Set(new Vector3I(10, 1, 0), "carpentry_bench");
        _town.Give("log", 1);
        Worker worker = _town.AddWorker(job).Worker;
        _town.TickUntil(() => _town.CountStock("planks") > 0, maxSeconds: 60.0);
        Recipe planks = RecipeCatalog.Load().All.First(recipe => recipe.OutputItemId == "planks");
        AssertThat(worker.Skills.GetState().Keys.ToArray()).ContainsExactly("Carpenter");
        AssertThat(worker.Skills.GetState()["Carpenter"]).AppendFailureMessage("without the walk and the chest").IsEqualApprox(planks.Seconds, 0.1);
    }

    [TestCase]
    public void TheTownHearsAboutANewMaster()
    {
        List<string> news = [];
        _town.Villagers.BecameMaster += (person, job) => news.Add($"{person.Name}: {job}");
        Villager carpenter = _town.AddWorker("Carpenter", stars: Skills.MaxStars - 1);
        AssertThat(carpenter.NameWithTitle).IsEqual("Ada");
        carpenter.Worker.Skills.Practice("Carpenter", Skills.SecondsPerStar);
        AssertThat(news.Single()).IsEqual("Ada: Carpenter");
        AssertThat(carpenter.NameWithTitle).IsEqual("Ada, master carpenter");
    }

    [TestCase]
    public void AMasterMakesMoreThanABeginner()
    {
        AssertThat(CountPlanksOf(stars: Skills.MaxStars)).IsGreater(CountPlanksOf(stars: 0));

        int CountPlanksOf(int stars)
        {
            TestTown town = new();
            town.Blocks.Set(new Vector3I(1, 1, 1), "carpentry_bench");
            town.Give("log", 40);
            Worker carpenter = town.AddWorker("Carpenter", stars: stars).Worker;
            town.TickFor(seconds: 6.0);
            town.Free();
            return carpenter.Made.Values.Sum();
        }
    }

    [TestCase]
    public void WorkGoesOnAfterASave()
    {
        _town.Town.Goals.SetGoal(_town.Town.Goals.Tasks.Single(task => task.Id == "logs"), 90);
        TownState saved = TestSave.Reload(_town.Town.GetState());
        AssertThat(saved.Goals.Goals["logs"]).IsEqual(90);

        _town.AddWorker("Miner");
        VillagersState villagers = TestSave.Reload(_town.Villagers.GetState());
        AssertThat(villagers.Villagers.Single().Worker!.Jobs).ContainsExactly("Miner");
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
    private void PlantTree(Vector3I log, string leaves = "leaves")
    {
        _town.Blocks.Fill(log, log + 3 * Vector3I.Up, "log");
        _town.Blocks.Fill(log + new Vector3I(-1, 4, -1), log + new Vector3I(1, 4, 1), leaves);
    }

    private void BuildWorkshop(Vector3I station, string key)
    {
        _town.Blocks.BuildHome(station, key);
    }

    [TestCase]
    public void EverybodyTakesTheBestWeaponAndBringsTheOldOneBack()
    {
        Villager villager = _town.AddWorker(Jobs.None);
        _town.Give("club", 1);
        _town.TickFor(10.0);
        AssertThat(villager.Worker.Weapon!.Id.ToString()).IsEqual("club");
        _town.Give("dagger", 1);
        _town.TickFor(20.0);
        AssertThat(villager.Worker.Weapon.Id.ToString()).IsEqual("dagger");
        AssertThat(_town.CountStock("club")).IsEqual(1);
        AssertThat(_town.CountStock("dagger")).IsEqual(0);
    }

    [TestCase]
    public void VillagersWorkNearTheirBedFirst()
    {
        // Two villages, 60 blocks from each other. Both have trees and a chest.
        Vector3I otherVillage = new(60, 1, 0);
        AddVillage(otherVillage);
        Vector3I tree = new(5, 1, 5);
        PlantTree(tree);
        _town.AddWorker("Woodcutter", bed: otherVillage);
        _town.TickUntil(() => _town.CountStock("log") > 0, maxSeconds: 90.0);
        AssertThat(_town.Blocks.GetKey(tree)).IsEqual("log");
        AssertThat(_town.Blocks.GetKey(otherVillage + TreeOffset)).IsNotEqual("log");
    }

    [TestCase]
    public void VillagersHelpFarFromTheirBedOnlyIfNothingElseIsLeft()
    {
        Vector3I otherVillage = new(60, 1, 0);
        AddVillage(otherVillage);
        _town.AddWorker("Woodcutter", bed: otherVillage);
        Worker helper = _town.AddWorker(Jobs.Any, bed: TestTown.ChestCell).Worker;
        _town.Blocks.Set(BenchCell, "carpentry_bench");
        // Logs come first because the town lacks them more than planks.
        _town.Give("log", 4);
        _town.Give("planks", 20);
        _town.Give("stone_axe", 1);
        AssertThat(_town.Villagers.Work!.FindErrand(helper).Errand!.Job).IsEqual("Carpenter");
        AssertThat(helper.Obstacles["logs"]).IsEqual("Left to the people who live there");

        _town.Blocks.RemoveBlock(BenchCell);
        AssertThat(_town.Villagers.Work!.FindErrand(helper).Errand!.Job).IsEqual("Woodcutter");
    }

    [TestCase(8, 2.0)]
    [TestCase(20, 1.0)]
    public void PeopleLearnFasterNearATeacher(int distance, double ratio)
    {
        _town.Blocks.Set(BenchCell, "carpentry_bench");
        _town.Give("log", 1);
        Worker carpenter = _town.AddWorker("Carpenter").Worker;
        Vector3I teacherCell = BenchCell + distance * Vector3I.Right;
        _town.Villagers.Add(new VillagerState(teacherCell, StrollCenter: teacherCell, Person: _town.Villagers.All[0].Person with { TraitId = "teacher" }, WalkedDistanceTotal: 0.0));
        _town.TickUntil(() => _town.CountStock("planks") > 0, maxSeconds: 60.0);
        Recipe planks = RecipeCatalog.Load().All.First(recipe => recipe.OutputItemId == "planks");
        AssertThat(carpenter.Skills.GetState()["Carpenter"]).IsEqualApprox(ratio * planks.Seconds, 0.1);
    }

    /// <summary>Adds land with a chest and a tree, and a way to walk there.</summary>
    private void AddVillage(Vector3I center)
    {
        _town.Blocks.FillNaturally(new Vector3I(26, -1, -10), center + new Vector3I(15, -1, 10), "grass");
        _town.Blocks.Set(center, Chests.BlockKey);
        PlantTree(center + TreeOffset);
    }
}
