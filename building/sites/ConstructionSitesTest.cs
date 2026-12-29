using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace VoxelTown;

[TestSuite]
[RequireGodotRuntime]
public class ConstructionSitesTest
{
    private static readonly Vector3I Origin = new(20, 0, 0);

    private BlockSketch _blocks = null!;
    private ConstructionSites _sites = null!;
    private ConstructionSite _site = null!;

    [BeforeTest]
    public void BeforeTest()
    {
        _blocks = new BlockSketch();
        _blocks.FillNaturally(new Vector3I(-5, -1, -5), new Vector3I(40, 0, 20), "grass");
        _blocks.BuildHome(Vector3I.One);
        _site = new ConstructionSite(Origin, new DesignCopier(_blocks, TestContent.Items).CopyRoom(_blocks.FindBuilding(Vector3I.One)).Design);
        _sites = new ConstructionSites(_blocks, TestContent.Items);
        _blocks.BlockChanged += _sites.OnBlockChanged;
    }

    [TestCase]
    public void TheGroundMakesRoomForTheFloor()
    {
        AssertThat(_site.NeedsClearing(Origin, _blocks.GetBlock)).IsTrue();
        AssertThat(_site.NeedsClearing(Origin + Vector3I.Up, _blocks.GetBlock)).IsFalse();
        AssertThat(_site.NeedsBlock(Origin + Vector3I.Up, _blocks.GetBlock)).IsTrue();
    }

    [TestCase]
    public void PavingTakesThePlaceOfTheGround()
    {
        BlockType paving = BlockRegistry.GetByKey("paving");
        ConstructionSite path = new(Origin, new BuildingDesign("Path", "paving", Vector3I.One, Depth: 1, new Dictionary<Vector3I, BlockType> { [Vector3I.Zero] = paving }));
        AssertThat(path.NeedsClearing(Origin, _blocks.GetBlock)).IsFalse();
        AssertThat(path.NeedsBlock(Origin, _blocks.GetBlock)).IsTrue();
        _blocks.Set(Origin, "stone");
        AssertThat(path.NeedsClearing(Origin, _blocks.GetBlock)).IsTrue();
    }

    [TestCase]
    public void AChairInAnotherDirectionCountsAsPlaced()
    {
        Vector3I chair = Origin + new Vector3I(2, 1, 3);
        AssertThat(_site.NeedsBlock(chair, _blocks.GetBlock)).IsTrue();
        _blocks.SetBlock(chair, BlockRegistry.GetTurned(BlockRegistry.GetByKey("chair"), 2).Id);
        AssertThat(_site.NeedsBlock(chair, _blocks.GetBlock)).IsFalse();
        AssertThat(_site.NeedsClearing(chair, _blocks.GetBlock)).IsFalse();
    }

    [TestCase]
    public void ABedInAnotherDirectionMustGo()
    {
        Vector3I bed = Origin + Vector3I.One;
        BlockType wanted = _site.Find(bed)!;
        PairedBlocks.Place(_blocks, bed, BlockRegistry.GetTurned(wanted, 1));
        AssertThat(_site.NeedsClearing(bed, _blocks.GetBlock)).IsTrue();
        AssertThat(_site.NeedsClearing(bed + Vector3I.Right, _blocks.GetBlock)).IsTrue();
        PairedBlocks.Place(_blocks, bed, wanted);
        AssertThat(_site.NeedsClearing(bed, _blocks.GetBlock)).IsFalse();
        AssertThat(_site.NeedsBlock(bed, _blocks.GetBlock)).IsFalse();
        AssertThat(_site.NeedsBlock(bed + Vector3I.Back, _blocks.GetBlock)).IsFalse();
    }

    [TestCase]
    public void ARoadCanPassCloseToABuildingButNotUnderIt()
    {
        _sites.Add(_site);
        Vector3I size = new(8, 1, 8);
        AssertThat(_sites.ExplainProblem(CreateRoad(new Vector3I(7, 0, 0)))).IsNull();
        AssertThat(_sites.ExplainProblem(CreateRoad(new Vector3I(0, 0, 0)))).IsEqual("Another building is planned there");

        ConstructionSite CreateRoad(Vector3I cell) =>
            new(Origin, new BuildingDesign("Road", RoadKind.Paved.BlockKey, size, Depth: 1, new Dictionary<Vector3I, BlockType> { [cell] = BlockRegistry.GetByKey(RoadKind.Paved.BlockKey) }));
    }

    [TestCase]
    public void SitesThatShareABlockAreAllFinishedByIt()
    {
        BuildingDesign plank = new("Bridge", RoadKind.Paved.BlockKey, Vector3I.One, Depth: 1, new Dictionary<Vector3I, BlockType> { [Vector3I.Zero] = BlockRegistry.GetByKey("planks") });
        _sites.Add(new ConstructionSite(Origin, plank));
        _sites.Add(new ConstructionSite(Origin, plank));
        _blocks.Set(Origin, "planks");
        AssertThat(_sites.All.Count).IsEqual(0);
    }

    [TestCase]
    public void CountsWhatIsMissing()
    {
        _sites.Add(_site);
        Dictionary<string, int> missing = CountMissing();
        AssertThat(missing["planks"]).IsEqual(96);
        AssertThat(missing["door"]).IsEqual(1);
        AssertThat(missing["bed"]).IsEqual(1);
        _blocks.Set(Origin, "planks");
        AssertThat(CountMissing()["planks"]).IsEqual(95);
    }

    [TestCase]
    public void KnowsWhatIsLeftToDo()
    {
        _sites.Add(_site);
        SiteTodo todo = _sites.FindTodo(_site)!;
        Vector3I wall = Origin + Vector3I.Up;
        AssertThat(todo.ToClear.Count).IsEqual(25);
        AssertThat(todo.ToPlace).Contains(wall);
        _blocks.Set(wall, "stone");
        AssertThat(todo.ToClear).Contains(wall);
        _blocks.Set(wall, "planks");
        AssertThat(todo.ToClear).NotContains(wall);
        AssertThat(todo.ToPlace).NotContains(wall);
        _blocks.IsEverythingLoaded = false;
        AssertThat(_sites.FindTodo(_site) == null).IsTrue();
    }

    [TestCase]
    public void IsOverWhenNothingIsMissingWhoeverBuiltIt()
    {
        List<ConstructionSite> finished = [];
        _sites.Finished += finished.Add;
        _sites.Add(_site);
        foreach ((Vector3I cell, BlockType type) in _site.Cells.OrderByDescending(entry => entry.Value.Id == BlockId.Air))
        {
            AssertThat(finished).IsEmpty();
            _blocks.SetBlock(cell, type.Id);
        }
        AssertThat(finished).ContainsExactly(_site);
        AssertThat(_sites.All).IsEmpty();
    }

    [TestCase]
    public void GrassAndTreesCanGoButNotWhatPeopleBuilt()
    {
        AssertThat(_sites.ExplainProblem(_site)).IsNull();
        _blocks.Set(Origin + new Vector3I(1, 1, 1), "log");
        _blocks.FillNaturally(Origin + new Vector3I(2, 1, 1), Origin + new Vector3I(2, 1, 1), "stone");
        AssertThat(_sites.ExplainProblem(_site)).IsNull();
        _blocks.Set(Origin + new Vector3I(2, 1, 2), "chest");
        AssertThat(_sites.ExplainProblem(_site)).Contains("Chest");
    }

    [TestCase]
    public void RefusesWaterAirAndOtherSites()
    {
        AssertThat(_sites.ExplainProblem(_site with { Origin = Origin + 5 * Vector3I.Up })).IsEqual("There is no ground under it");
        _sites.Add(_site);
        AssertThat(_sites.ExplainProblem(_site with { Origin = Origin + new Vector3I(4, 0, 4) })).IsEqual("Another building is planned there");
        AssertThat(_sites.ExplainProblem(_site with { Origin = Origin + new Vector3I(5, 0, 0) })).IsNull();
        _blocks.Set(new Vector3I(26, 0, 1), "water");
        AssertThat(_sites.ExplainProblem(_site with { Origin = Origin + new Vector3I(5, 0, 0) })).IsEqual("There is water in the way");
    }

    [TestCase]
    public void OnlyTheCellsOfTheDesignNeedSpace()
    {
        Dictionary<Vector3I, BlockType> withoutOneCorner = _site.Design.Blocks
            .Where(entry => entry.Key.X < 3 || entry.Key.Z < 3)
            .ToDictionary(entry => entry.Key, entry => entry.Value);
        ConstructionSite site = _site with { Design = _site.Design with { Blocks = withoutOneCorner } };
        _blocks.Set(Origin + new Vector3I(4, 1, 4), "chest");
        AssertThat(_sites.ExplainProblem(_site)).Contains("Chest");
        AssertThat(_sites.ExplainProblem(site)).IsNull();
        _sites.Add(site);
        AssertThat(_sites.ExplainProblem(_site with { Origin = Origin + new Vector3I(3, 0, 3) })).Contains("Chest");
        _blocks.Set(Origin + new Vector3I(4, 1, 4), "air");
        AssertThat(_sites.ExplainProblem(_site with { Origin = Origin + new Vector3I(3, 0, 3) })).IsNull();
    }

    [TestCase]
    public void OnlyTheLowestBlocksNeedGround()
    {
        BlockType log = BlockRegistry.GetByKey("log");
        Dictionary<Vector3I, BlockType> roofOnAPost = new BlockBox(new Vector3I(0, 2, 0), new Vector3I(6, 2, 6)).Cells.Append(Vector3I.Zero).Append(Vector3I.Up)
            .ToDictionary(cell => cell, _ => log);
        _blocks.FillNaturally(Origin + new Vector3I(1, -1, 0), Origin + new Vector3I(6, 0, 6), "air");
        ConstructionSite site = new(Origin + Vector3I.Up, new BuildingDesign("Shelter", "bed", new Vector3I(7, 3, 7), Depth: 0, roofOnAPost));
        AssertThat(_sites.ExplainProblem(site)).IsNull();
        AssertThat(_sites.ExplainProblem(site with { Origin = site.Origin + Vector3I.Right })).IsEqual("There is no ground under it");
    }

    [TestCase]
    public void SitesComeBackFromASave()
    {
        ConstructionSite leaving = _site with { Origin = Vector3I.Zero };
        _sites.Add(_site with { TakesDown = leaving });
        ConstructionSitesState saved = TestSave.Reload(_sites.GetState());
        AssertThat(saved.Sites.Single().Origin).IsEqual(Origin);
        AssertThat(saved.Sites.Single().Design.CountBlocks().Count).IsEqual(_site.Design.CountBlocks().Count);
        AssertThat(saved.Sites.Single().TakesDown!.Origin).IsEqual(leaving.Origin);
    }

    private Dictionary<string, int> CountMissing() =>
        _sites.CountMissing([_site]).ToDictionary(entry => entry.Key.Id.ToString(), entry => entry.Value);
}
