using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

/// <summary>Tests in which real villagers build a copy of a home.</summary>
[TestSuite]
[RequireGodotRuntime]
public class BuildWorkTest
{
    private static readonly Vector3I SiteOrigin = new(6, 0, 4);
    private static readonly Vector3I ModelBed = new(-15, 1, -15);

    private TestTown _town = null!;

    [BeforeTest]
    public void BeforeTest() => _town = new TestTown();

    [AfterTest]
    public void AfterTest() => _town.Free();

    [TestCase]
    public void ABuilderBuildsAHomeInTheGround()
    {
        PlanHome();
        GiveMaterials();
        _town.AddWorker(Jobs.Builder);
        _town.TickUntil(IsBuilt, maxSeconds: 600.0);
        AssertThat(IsBuilt()).IsTrue();
        AssertThat(_town.Town.Buildings.ListValid("bed").Contains(SiteOrigin + Vector3I.One)).IsTrue();
        _town.TickFor(seconds: 30.0);
        AssertThat(_town.CountStock("planks")).IsEqual(4);
        AssertThat(_town.CountStock("dirt")).IsEqual(0);
    }

    [TestCase]
    public void BuildersWaitForAChestNearTheSite()
    {
        ConstructionSite site = PlanHome();
        AssertThat(BuildWork.IsChestNear(_town.Town.Chests, site)).IsTrue();
        _town.Blocks.RemoveBlock(TestTown.ChestCell);
        _town.Blocks.Set(new Vector3I(-TownWork.WorkDistance, 1, 0), Chests.BlockKey);
        AssertThat(BuildWork.IsChestNear(_town.Town.Chests, site)).IsFalse();
    }

    [TestCase]
    public void SeveralBuildersShareTheWork()
    {
        PlanHome();
        GiveMaterials();
        for (int count = 0; count < 4; count++)
        {
            _town.AddWorker(Jobs.Builder);
        }
        _town.TickUntil(IsBuilt, maxSeconds: 200.0);
        AssertThat(IsBuilt()).IsTrue();
    }

    [TestCase]
    public void AHillAndATreeMakeRoom()
    {
        _town.Blocks.FillNaturally(SiteOrigin + new Vector3I(0, 1, 0), SiteOrigin + new Vector3I(8, 1, 8), "dirt");
        _town.Blocks.FillNaturally(SiteOrigin + new Vector3I(2, 2, 0), SiteOrigin + new Vector3I(8, 2, 8), "stone");
        Vector3I log = SiteOrigin + new Vector3I(1, 2, 1);
        _town.Blocks.FillNaturally(log, log + 3 * Vector3I.Up, "log");
        _town.Blocks.FillNaturally(log + new Vector3I(-1, 4, -1), log + new Vector3I(1, 4, 1), "leaves");
        PlanHome();
        GiveMaterials();
        _town.AddWorker(Jobs.Builder);
        _town.TickUntil(IsBuilt, maxSeconds: 900.0);
        AssertThat(IsBuilt()).IsTrue();
        AssertThat(_town.Blocks.GetKey(log + 4 * Vector3I.Up)).IsEqual("air");
        _town.TickFor(seconds: 30.0);
        AssertThat(_town.CountStock("log")).IsEqual(4);
    }

    [TestCase]
    public void ABuilderFromAHillDoesNotTryToStandOnTheRoof()
    {
        for (int step = 0; step < 4; step++)
        {
            _town.Blocks.FillNaturally(new Vector3I(-12, 1 + step, -5), new Vector3I(-4 - step, 1 + step, 5), "grass");
        }
        PlanHome();
        Vector3I chestOnTheHill = new(-9, 5, 0);
        _town.Blocks.Set(chestOnTheHill, Chests.BlockKey);
        _town.Blocks.RemoveBlock(TestTown.ChestCell);
        GiveMaterials(chestOnTheHill);
        _town.AddWorker(Jobs.Builder);
        _town.TickUntil(IsBuilt, maxSeconds: 900.0);
        AssertThat(IsBuilt()).IsTrue();
    }

    [TestCase]
    public void ABuilderDoesNotTryToStandInAClosedCorner()
    {
        _town.Blocks.BuildHome(ModelBed);
        // The table and the chair close off the corner nearest to the chest. The low ceiling keeps people from climbing over them.
        _town.Blocks.Fill(ModelBed + new Vector3I(0, 2, 0), ModelBed + new Vector3I(2, 2, 2), "planks");
        _town.Blocks.RemoveBlock(ModelBed + new Vector3I(2, 0, 2));
        _town.Blocks.Set(ModelBed + new Vector3I(2, 0, 1), "table");
        PlanCopyOfModel();
        Vector3I chest = new(20, 1, 16);
        _town.Blocks.Set(chest, Chests.BlockKey);
        _town.Blocks.RemoveBlock(TestTown.ChestCell);
        GiveMaterials(chest);
        ItemDefinition bed = TestContent.Items.Get("bed");
        _town.Town.Chests.Find(chest)!.Take(bed, 1);
        _town.AddWorker(Jobs.Builder);
        _town.TickUntil(() => _town.CountStock("table") + _town.CountStock("chair") == 0, maxSeconds: 600.0);
        _town.TickFor(seconds: 30.0);
        _town.Town.Chests.Find(chest)!.Add(bed, 1);
        _town.TickUntil(IsBuilt, maxSeconds: 60.0);
        AssertThat(IsBuilt()).IsTrue();
    }

    [TestCase]
    public void ACarpenterMakesWhatTheSiteIsMissing()
    {
        _town.Blocks.Set(new Vector3I(-4, 1, 0), "carpentry_bench");
        PlanHome();
        _town.Give("log", 40);
        _town.Give("fiber", 10);
        _town.AddWorker(Jobs.Builder);
        _town.AddWorker("Carpenter");
        _town.TickUntil(IsBuilt, maxSeconds: 900.0);
        AssertThat(IsBuilt()).IsTrue();
        _town.TickFor(seconds: 60.0);
        AssertThat(_town.CountStock("bed")).IsEqual(0);
        AssertThat(_town.Town.Goals.Tasks.Any(task => task.Id == "bed")).IsFalse();
    }

    [TestCase]
    public void NobodyMakesAPieceTwice()
    {
        _town.Blocks.Set(new Vector3I(-4, 1, 0), "carpentry_bench");
        _town.Blocks.Set(new Vector3I(-4, 1, 4), "carpentry_bench");
        PlanWall("timber_wall", length: 10);
        _town.Give("log", 40);
        _town.Give("clay", 40);
        _town.AddWorker("Carpenter");
        _town.AddWorker("Carpenter");
        _town.TickFor(seconds: 120.0);
        // Each batch gives 4 walls, so 10 walls take 3 batches.
        AssertThat(_town.CountStock("timber_wall")).IsEqual(12);
        AssertThat(_town.CountStock("clay")).IsEqual(37);
    }

    [TestCase]
    public void ABuilderAloneMakesTheWalls()
    {
        _town.Blocks.Set(new Vector3I(-4, 1, 0), "carpentry_bench");
        PlanWall("timber_wall", length: 10);
        _town.Give("timber_wall", 2);
        _town.Give("log", 2);
        _town.Give("clay", 2);
        _town.AddWorker(Jobs.Builder);
        _town.TickUntil(IsBuilt, maxSeconds: 180.0);
        AssertThat(IsBuilt()).IsTrue();
        _town.TickFor(seconds: 30.0);
        AssertThat(_town.CountStock("log")).IsEqual(0);
        AssertThat(_town.CountStock("timber_wall")).IsEqual(0);
    }

    [TestCase]
    public void AWallOfFramedPlanksOnlyTakesLogs()
    {
        _town.Blocks.Set(new Vector3I(-4, 1, 0), "carpentry_bench");
        PlanWall("framed_planks", length: 8);
        _town.Give("log", 1);
        _town.AddWorker(Jobs.Builder);
        _town.TickUntil(IsBuilt, maxSeconds: 180.0);
        AssertThat(IsBuilt()).IsTrue();
        AssertThat(_town.CountStock("log")).IsEqual(0);
    }

    [TestCase]
    public void ABuilderAndACarpenterMakeNothingTwice()
    {
        _town.Blocks.Set(new Vector3I(-4, 1, 0), "carpentry_bench");
        _town.Blocks.Set(new Vector3I(-4, 1, 4), "carpentry_bench");
        PlanWall("timber_wall", length: 14);
        _town.Give("log", 20);
        _town.Give("clay", 20);
        _town.AddWorker(Jobs.Builder);
        _town.AddWorker("Carpenter");
        _town.TickUntil(IsBuilt, maxSeconds: 180.0);
        AssertThat(IsBuilt()).IsTrue();
        _town.TickFor(seconds: 30.0);
        AssertThat(_town.CountStock("timber_wall")).IsEqual(2);
        AssertThat(_town.CountStock("clay")).IsEqual(16);
    }

    [TestCase]
    public void ABuilderSaysWhyAWallCannotBeMade()
    {
        PlanWall("timber_wall", length: 4);
        _town.Give("log", 10);
        Villager builder = _town.AddWorker(Jobs.Builder);
        _town.TickFor(seconds: 5.0);
        AssertThat(builder.Worker.Status).IsEqual("No carpentry bench to make timber-framed wall for Wall");
        _town.Blocks.Set(new Vector3I(-4, 1, 0), "carpentry_bench");
        _town.TickFor(seconds: 5.0);
        AssertThat(builder.Worker.Status).IsEqual("No clay in the chests to make timber-framed wall for Wall");
    }

    [TestCase]
    public void BuildersMakeNothingForTheStock()
    {
        _town.Blocks.Set(new Vector3I(-4, 1, 0), "carpentry_bench");
        _town.Give("log", 40);
        Villager builder = _town.AddWorker(Jobs.Builder);
        _town.TickFor(seconds: 20.0);
        AssertThat(builder.Worker.Status).IsEqual("Nothing to build");
        AssertThat(_town.CountStock("planks")).IsEqual(0);
    }

    [TestCase]
    public void AnInterruptedPieceIsMadeAgain()
    {
        _town.Blocks.Set(new Vector3I(-4, 1, 0), "carpentry_bench");
        PlanWall("timber_wall", length: 4);
        _town.Give("log", 10);
        _town.Give("clay", 10);
        Villager carpenter = _town.AddWorker("Carpenter");
        ItemDefinition wall = TestContent.Items.Get("timber_wall");
        Making making = _town.Villagers.Work!.Building.Making;
        _town.TickUntil(() => making.CountOf(wall) > 0, maxSeconds: 60.0);
        AssertThat(making.CountOf(wall)).IsEqual(4);
        carpenter.Worker.Stop();
        AssertThat(making.CountOf(wall)).IsEqual(0);
        _town.TickFor(seconds: 60.0);
        AssertThat(_town.CountStock("timber_wall")).IsEqual(4);
    }

    [TestCase]
    public void SaysWhatIsMissing()
    {
        Villager builder = _town.AddWorker(Jobs.Builder);
        _town.TickFor(seconds: 1.0);
        AssertThat(builder.Worker.Status).IsEqual("Nothing to build");
        PlanHome();
        _town.TickFor(seconds: 60.0);
        AssertThat(builder.Worker.Status).IsEqual("No carpentry bench to make planks for Home");
    }

    [TestCase]
    public void ACancelledSiteGivesTheBlocksBack()
    {
        ConstructionSite site = PlanHome();
        GiveMaterials();
        Villager builder = _town.AddWorker(Jobs.Builder);
        _town.TickUntil(() => builder.Worker.Load.CountOf(TestContent.Items.Get("planks")) > 0, maxSeconds: 120.0);
        _town.Town.Sites.Cancel(site);
        _town.TickFor(seconds: 30.0);
        AssertThat(_town.CountStock("planks")).IsEqual(100);
        AssertThat(_town.Claims.IsTaken(SiteOrigin)).IsFalse();
    }

    [TestCase]
    public void BuildersBridgeARiver()
    {
        _town.Blocks.FillNaturally(new Vector3I(10, -1, -25), new Vector3I(18, 0, 25), "water");
        foreach (ConstructionSite part in new RoadPlanner(RoadKind.Railway, _town.Blocks, WalkGrid.Over(_town.Blocks)).Plan(TestTown.ChestCell, new Vector3I(24, 0, 0), [])!)
        {
            _town.Town.Sites.Add(part);
        }
        _town.Give("planks", 9);
        _town.Give("rail", 30);
        _town.AddWorker(Jobs.Builder);
        _town.AddWorker(Jobs.Builder);
        _town.TickUntil(IsBuilt, maxSeconds: 300.0);
        AssertThat(_town.Town.Sites.All.Count).IsEqual(0);
        AssertThat(_town.Blocks.GetKey(new Vector3I(14, 0, 0))).IsEqual("planks");
    }

    [TestCase]
    public void BuildersNeedNoItemsForTheGround()
    {
        Vector3I hole = new(8, 0, 8);
        _town.Blocks.Set(hole, "air");
        Dictionary<Vector3I, BlockType> ground = new() { [Vector3I.Zero] = BlockRegistry.GetByKey("dirt") };
        _town.Town.Sites.Add(new ConstructionSite(hole, new BuildingDesign("Hole", "dirt", Vector3I.One, Depth: 1, ground)));
        _town.AddWorker(Jobs.Builder);
        _town.TickUntil(IsBuilt, maxSeconds: 60.0);
        AssertThat(_town.Blocks.GetKey(hole)).IsEqual("dirt");
    }

    [TestCase]
    public void BuildersPaveARoadThatLeadsFarAway()
    {
        _town.Blocks.FillNaturally(new Vector3I(26, -1, -5), new Vector3I(90, 0, 5), "grass");
        _town.Blocks.FillNaturally(new Vector3I(50, 1, 0), new Vector3I(52, 1, 1), "tall_grass");
        Vector3I end = new(80, 0, 0);
        foreach (ConstructionSite part in new RoadPlanner(RoadKind.Paved, _town.Blocks, WalkGrid.Over(_town.Blocks)).Plan(new Vector3I(2, 0, 0), end, [])!)
        {
            _town.Town.Sites.Add(part);
        }
        _town.Give("paving", 200);
        _town.AddWorker(Jobs.Builder);
        _town.TickUntil(IsBuilt, maxSeconds: 900.0);
        AssertThat(IsBuilt()).IsTrue();
        AssertThat(_town.Blocks.GetKey(end)).IsEqual("paving");
        AssertThat(_town.Blocks.GetKey(new Vector3I(51, 1, 0))).IsEqual("air");
    }

    [TestCase]
    public void BuildersDigATunnelAndPaveIt()
    {
        _town.Blocks.FillNaturally(new Vector3I(26, -1, -5), new Vector3I(70, 0, 5), "grass");
        _town.Blocks.FillNaturally(new Vector3I(26, 0, -5), new Vector3I(58, 7, 5), "stone");
        Vector3I end = new(64, 0, 0);
        foreach (ConstructionSite part in new RoadPlanner(RoadKind.Paved, _town.Blocks, WalkGrid.Over(_town.Blocks)).Plan(new Vector3I(20, 0, 0), end, [])!)
        {
            _town.Town.Sites.Add(part);
        }
        _town.Give("paving", 200);
        _town.AddWorker(Jobs.Builder);
        _town.AddWorker(Jobs.Builder);
        _town.TickUntil(IsBuilt, maxSeconds: 3000.0);
        AssertThat(IsBuilt()).IsTrue();
        AssertThat(_town.Blocks.GetKey(new Vector3I(40, 0, 0))).IsEqual("paving");
        AssertThat(_town.Blocks.GetKey(new Vector3I(40, 1, 0))).IsEqual("air");
        AssertThat(_town.Blocks.GetKey(new Vector3I(40, 3, 0))).IsEqual("stone");
        AssertThat(_town.CountStock("stone")).AppendFailureMessage("the rock is thrown away").IsEqual(0);
    }

    private bool IsBuilt() => _town.Town.Sites.All.Count == 0;

    private ConstructionSite PlanHome()
    {
        _town.Blocks.BuildHome(ModelBed);
        return PlanCopyOfModel();
    }

    private ConstructionSite PlanCopyOfModel()
    {
        ConstructionSite site = new(SiteOrigin, new DesignCopier(_town.Blocks, TestContent.Items).CopyRoom(_town.Blocks.FindBuilding(ModelBed)).Design);
        AssertThat(_town.Town.Sites.ExplainProblem(site)).IsNull();
        _town.Town.Sites.Add(site);
        return site;
    }

    private void PlanWall(string blockKey, int length)
    {
        Dictionary<Vector3I, BlockType> wall = Enumerable.Range(0, length).ToDictionary(x => new Vector3I(x, 0, 0), _ => BlockRegistry.GetByKey(blockKey));
        _town.Town.Sites.Add(new ConstructionSite(SiteOrigin with { Y = 1 }, new BuildingDesign("Wall", blockKey, new Vector3I(length, 1, 1), Depth: 0, wall)));
    }

    private void GiveMaterials() => GiveMaterials(TestTown.ChestCell);

    private void GiveMaterials(Vector3I chest)
    {
        foreach ((string itemId, int count) in new Dictionary<string, int> { ["planks"] = 100, ["bed"] = 1, ["table"] = 1, ["chair"] = 1, ["door"] = 1 })
        {
            _town.Town.Chests.Find(chest)!.Add(TestContent.Items.Get(itemId), count);
        }
    }
}
